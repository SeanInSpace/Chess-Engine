using System;
using System.Runtime.InteropServices;
using Godot;
using Steamworks;

// Steam Networking Sockets + Steam Lobbies transport. Handles NAT traversal
// automatically via Valve's relay network — no port forwarding needed.
// Lobby codes are prefixed with "S-".
//
// Flow:
//   Host: CreateLobby → get lobby ID → encode as S-code → listen for P2P
//   Client: decode S-code → JoinLobby → read host SteamID → ConnectP2P
//
// Requires SteamManager.Initialized == true. If Steam isn't running, the
// lobby UI should disable this transport and show ENet-only.
public class SteamTransport : ITransport {
	private bool isHost;
	private bool isConnected;
	private bool isShutDown;
	private CSteamID lobbyId;
	private HSteamNetConnection connection = HSteamNetConnection.Invalid;
	private HSteamListenSocket listenSocket = HSteamListenSocket.Invalid;

	// Callbacks — created once per instance, disposed on Shutdown.
	private Callback<LobbyCreated_t> lobbyCreatedCb;
	private Callback<LobbyEnter_t> lobbyEnteredCb;
	private Callback<SteamNetConnectionStatusChangedCallback_t> connectionStatusCb;

	public bool IsHost => isHost;
	public bool IsConnected => isConnected;

	public event Action<int> PeerConnected;
	public event Action<int> PeerDisconnected;
	public event Action<int, byte[]> DataReceived;

	// Expose the lobby ID so the lobby UI can generate a code.
	public CSteamID LobbyId => lobbyId;

	private static bool IsSteamReady () {
		return SteamManager.Instance?.Initialized ?? false;
	}

	public void HostGame (int port) {
		if (!IsSteamReady ()) {
			GD.PrintErr ("SteamTransport: Steam not initialized");
			return;
		}

		isHost = true;
		isShutDown = false;

		// Register all callbacks once up-front.
		DisposeCallbacks ();
		lobbyCreatedCb = Callback<LobbyCreated_t>.Create (OnLobbyCreated);
		connectionStatusCb = Callback<SteamNetConnectionStatusChangedCallback_t>.Create (OnConnectionStatusChanged);

		// Create a private lobby (invite/code-only, max 2 players).
		SteamMatchmaking.CreateLobby (ELobbyType.k_ELobbyTypePrivate, 2);
		GD.Print ("SteamTransport: creating lobby...");
	}

	public void JoinGame (string address, int port) {
		// `address` is the raw lobby code; `port` is ignored for Steam.
		if (!IsSteamReady ()) {
			GD.PrintErr ("SteamTransport: Steam not initialized");
			return;
		}

		isHost = false;
		isShutDown = false;

		// Decode lobby ID from the code.
		ulong id = LobbyCode.DecodeSteam (address);
		lobbyId = new CSteamID (id);

		DisposeCallbacks ();
		lobbyEnteredCb = Callback<LobbyEnter_t>.Create (OnLobbyEntered);
		connectionStatusCb = Callback<SteamNetConnectionStatusChangedCallback_t>.Create (OnConnectionStatusChanged);

		SteamMatchmaking.JoinLobby (lobbyId);
		GD.Print ($"SteamTransport: joining lobby {id}...");
	}

	public void Shutdown () {
		isShutDown = true;

		if (connection != HSteamNetConnection.Invalid) {
			SteamNetworkingSockets.CloseConnection (connection, 0, "shutdown", false);
			connection = HSteamNetConnection.Invalid;
		}
		if (listenSocket != HSteamListenSocket.Invalid) {
			SteamNetworkingSockets.CloseListenSocket (listenSocket);
			listenSocket = HSteamListenSocket.Invalid;
		}
		if (lobbyId.IsValid ()) {
			SteamMatchmaking.LeaveLobby (lobbyId);
			lobbyId = CSteamID.Nil;
		}

		DisposeCallbacks ();
		isConnected = false;
		GD.Print ("SteamTransport: shut down");
	}

	public void SendReliable (byte[] data) {
		if (!isConnected || connection == HSteamNetConnection.Invalid) return;
		SendRaw (data, Constants.k_nSteamNetworkingSend_Reliable);
	}

	public void SendUnreliable (byte[] data) {
		if (!isConnected || connection == HSteamNetConnection.Invalid) return;
		SendRaw (data, Constants.k_nSteamNetworkingSend_Unreliable);
	}

	public void Poll () {
		if (connection == HSteamNetConnection.Invalid) return;
		ReceiveMessages ();
	}

	// ====================== INTERNALS ======================

	private void SendRaw (byte[] data, int sendFlags) {
		// SendMessageToConnection copies data synchronously in Steamworks.NET,
		// so pinning for the duration of the call is sufficient.
		var pinned = GCHandle.Alloc (data, GCHandleType.Pinned);
		try {
			SteamNetworkingSockets.SendMessageToConnection (
				connection, pinned.AddrOfPinnedObject (), (uint) data.Length,
				sendFlags, out _);
		} finally {
			pinned.Free ();
		}
	}

	private void ReceiveMessages () {
		var msgs = new IntPtr[16];
		int count = SteamNetworkingSockets.ReceiveMessagesOnConnection (connection, msgs, 16);
		for (int i = 0; i < count; i++) {
			var steamMsg = SteamNetworkingMessage_t.FromIntPtr (msgs[i]);
			var data = new byte[steamMsg.m_cbSize];
			Marshal.Copy (steamMsg.m_pData, data, 0, steamMsg.m_cbSize);
			SteamNetworkingMessage_t.Release (msgs[i]);
			DataReceived?.Invoke (0, data);
		}
	}

	private void DisposeCallbacks () {
		if (lobbyCreatedCb != null) { lobbyCreatedCb.Dispose (); lobbyCreatedCb = null; }
		if (lobbyEnteredCb != null) { lobbyEnteredCb.Dispose (); lobbyEnteredCb = null; }
		if (connectionStatusCb != null) { connectionStatusCb.Dispose (); connectionStatusCb = null; }
	}

	// ====================== CALLBACKS ======================

	private void OnLobbyCreated (LobbyCreated_t result) {
		if (isShutDown) return;

		if (result.m_eResult != EResult.k_EResultOK) {
			GD.PrintErr ($"SteamTransport: lobby creation failed ({result.m_eResult})");
			return;
		}
		lobbyId = new CSteamID (result.m_ulSteamIDLobby);

		// Store our Steam ID in the lobby metadata so the client can find us.
		SteamMatchmaking.SetLobbyData (lobbyId, "host_steam_id",
			SteamUser.GetSteamID ().m_SteamID.ToString ());
		SteamMatchmaking.SetLobbyData (lobbyId, "game", "ChessEngine");

		// Start listening for P2P connections.
		listenSocket = SteamNetworkingSockets.CreateListenSocketP2P (0, 0, null);

		var code = LobbyCode.EncodeSteam (lobbyId.m_SteamID);
		GD.Print ($"SteamTransport: lobby created. Listen socket ready. Code: {code}");
	}

	private void OnLobbyEntered (LobbyEnter_t result) {
		if (isShutDown) return;

		if (result.m_EChatRoomEnterResponse != (uint) EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess) {
			GD.PrintErr ("SteamTransport: failed to enter lobby");
			PeerDisconnected?.Invoke (0);
			return;
		}
		lobbyId = new CSteamID (result.m_ulSteamIDLobby);

		// Read host's Steam ID from lobby data.
		var hostIdStr = SteamMatchmaking.GetLobbyData (lobbyId, "host_steam_id");
		if (!ulong.TryParse (hostIdStr, out var hostIdNum)) {
			GD.PrintErr ("SteamTransport: couldn't read host Steam ID from lobby");
			PeerDisconnected?.Invoke (0);
			return;
		}

		// Connect P2P to the host.
		var hostIdentity = new SteamNetworkingIdentity ();
		hostIdentity.SetSteamID (new CSteamID (hostIdNum));
		connection = SteamNetworkingSockets.ConnectP2P (ref hostIdentity, 0, 0, null);
		GD.Print ($"SteamTransport: connecting P2P to host {hostIdNum}...");
	}

	private void OnConnectionStatusChanged (SteamNetConnectionStatusChangedCallback_t info) {
		if (isShutDown) return;

		switch (info.m_info.m_eState) {
			case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting:
				if (isHost && listenSocket != HSteamListenSocket.Invalid) {
					// Accept incoming connection on the host side.
					var acceptResult = SteamNetworkingSockets.AcceptConnection (info.m_hConn);
					if (acceptResult == EResult.k_EResultOK) {
						connection = info.m_hConn;
						GD.Print ("SteamTransport: accepted incoming P2P connection");
					} else {
						GD.PrintErr ($"SteamTransport: AcceptConnection failed ({acceptResult})");
					}
				}
				break;

			case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
				isConnected = true;
				connection = info.m_hConn;
				GD.Print ("SteamTransport: P2P connected");
				PeerConnected?.Invoke (isHost ? 2 : 1);
				break;

			case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
			case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
				isConnected = false;
				GD.Print ($"SteamTransport: connection lost ({info.m_info.m_eState})");
				SteamNetworkingSockets.CloseConnection (info.m_hConn, 0, null, false);
				if (info.m_hConn == connection) connection = HSteamNetConnection.Invalid;
				PeerDisconnected?.Invoke (isHost ? 2 : 1);
				break;
		}
	}
}
