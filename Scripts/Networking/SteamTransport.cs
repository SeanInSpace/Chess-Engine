using System;
using System.Runtime.InteropServices;
using Godot;

// Steam Networking Sockets + Lobbies transport using direct P/Invoke to
// SDK 1.64's flat API (via SteamNative.cs). Zero third-party dependencies.
//
// Subscribes to SteamManager's manual-dispatch callback events to handle
// lobby creation/join and connection status changes asynchronously.
public class SteamTransport : ITransport {
	private bool isHost;
	private bool isConnected;
	private bool isShutDown;

	private ulong lobbyId;
	private uint connection; // HSteamNetConnection (0 = invalid)
	private uint listenSocket; // HSteamListenSocket (0 = invalid)
	private ulong pendingCallResult; // SteamAPICall_t for lobby create/join

	public bool IsHost => isHost;
	public bool IsConnected => isConnected;
	public ulong LobbyIdRaw => lobbyId;

	public event Action<int> PeerConnected;
	public event Action<int> PeerDisconnected;
	public event Action<int, byte[]> DataReceived;

	public void HostGame (int port) {
		var sm = SteamManager.Instance;
		if (sm == null || !sm.Initialized) {
			GD.PrintErr ("SteamTransport: Steam not initialized");
			return;
		}

		isHost = true;
		isShutDown = false;
		sm.OnCallback += OnSteamCallback;

		// Create a private lobby (type 0 = private, max 2 members).
		pendingCallResult = SteamNative.ISteamMatchmaking_CreateLobby (
			sm.Matchmaking, SteamNative.k_ELobbyTypePrivate, 2);
		GD.Print ("SteamTransport: creating lobby...");
	}

	public void JoinGame (string address, int port) {
		var sm = SteamManager.Instance;
		if (sm == null || !sm.Initialized) {
			GD.PrintErr ("SteamTransport: Steam not initialized");
			return;
		}

		isHost = false;
		isShutDown = false;
		sm.OnCallback += OnSteamCallback;

		ulong id = LobbyCode.DecodeSteam (address);
		pendingCallResult = SteamNative.ISteamMatchmaking_JoinLobby (sm.Matchmaking, id);
		GD.Print ($"SteamTransport: joining lobby {id}...");
	}

	public void Shutdown () {
		isShutDown = true;
		var sm = SteamManager.Instance;

		if (connection != 0 && sm?.NetworkingSockets != IntPtr.Zero) {
			SteamNative.ISteamNetworkingSockets_CloseConnection (
				sm.NetworkingSockets, connection, 0, "shutdown", false);
			connection = 0;
		}
		if (listenSocket != 0 && sm?.NetworkingSockets != IntPtr.Zero) {
			SteamNative.ISteamNetworkingSockets_CloseListenSocket (
				sm.NetworkingSockets, listenSocket);
			listenSocket = 0;
		}
		if (lobbyId != 0 && sm?.Matchmaking != IntPtr.Zero) {
			SteamNative.ISteamMatchmaking_LeaveLobby (sm.Matchmaking, lobbyId);
			lobbyId = 0;
		}

		if (sm != null) sm.OnCallback -= OnSteamCallback;
		isConnected = false;
		GD.Print ("SteamTransport: shut down");
	}

	public void SendReliable (byte[] data) {
		if (!isConnected || connection == 0) return;
		SendRaw (data, SteamNative.k_nSteamNetworkingSend_Reliable);
	}

	public void SendUnreliable (byte[] data) {
		if (!isConnected || connection == 0) return;
		SendRaw (data, SteamNative.k_nSteamNetworkingSend_Unreliable);
	}

	public void Poll () {
		if (connection == 0) return;
		ReceiveMessages ();
	}

	// ====================== SEND / RECEIVE ======================

	private void SendRaw (byte[] data, int flags) {
		var sm = SteamManager.Instance;
		if (sm == null) return;
		var pinned = GCHandle.Alloc (data, GCHandleType.Pinned);
		try {
			SteamNative.ISteamNetworkingSockets_SendMessageToConnection (
				sm.NetworkingSockets, connection,
				pinned.AddrOfPinnedObject (), (uint) data.Length,
				flags, out _);
		} finally {
			pinned.Free ();
		}
	}

	private void ReceiveMessages () {
		var sm = SteamManager.Instance;
		if (sm == null) return;

		var ptrs = new IntPtr[16];
		int count = SteamNative.ISteamNetworkingSockets_ReceiveMessagesOnConnection (
			sm.NetworkingSockets, connection, ptrs, 16);

		for (int i = 0; i < count; i++) {
			if (ptrs[i] == IntPtr.Zero) continue;
			// Read header (pData + cbSize are the first two fields).
			var header = Marshal.PtrToStructure<SteamNative.SteamNetworkingMessage_Header> (ptrs[i]);
			if (header.m_cbSize > 0 && header.m_pData != IntPtr.Zero) {
				var bytes = new byte[header.m_cbSize];
				Marshal.Copy (header.m_pData, bytes, 0, header.m_cbSize);
				DataReceived?.Invoke (0, bytes);
			}
			SteamNative.SteamNetworkingMessage_Release (ptrs[i]);
		}
	}

	// ====================== CALLBACK DISPATCH ======================

	private void OnSteamCallback (int iCallback, IntPtr data, int size) {
		if (isShutDown) return;

		switch (iCallback) {
			case SteamNative.k_iCallback_LobbyCreated:
				OnLobbyCreated (data);
				break;
			case SteamNative.k_iCallback_LobbyEnter:
				OnLobbyEntered (data);
				break;
			case SteamNative.k_iCallback_SteamNetConnectionStatusChanged:
				OnConnectionStatusChanged (data);
				break;
		}
	}

	private void OnLobbyCreated (IntPtr data) {
		if (!isHost) return;
		var cb = Marshal.PtrToStructure<SteamNative.LobbyCreated_t> (data);
		if (cb.m_eResult != 1) { // k_EResultOK = 1
			GD.PrintErr ($"SteamTransport: lobby creation failed (result {cb.m_eResult})");
			return;
		}

		lobbyId = cb.m_ulSteamIDLobby;
		var sm = SteamManager.Instance;

		// Set lobby to private and store host info.
		SteamNative.ISteamMatchmaking_SetLobbyType (
			sm.Matchmaking, lobbyId, SteamNative.k_ELobbyTypePrivate);
		SteamNative.ISteamMatchmaking_SetLobbyData (
			sm.Matchmaking, lobbyId, "host_steam_id", sm.SteamId.ToString ());
		SteamNative.ISteamMatchmaking_SetLobbyData (
			sm.Matchmaking, lobbyId, "game", "ChessEngine");

		// Start listening for P2P connections.
		listenSocket = SteamNative.ISteamNetworkingSockets_CreateListenSocketP2P (
			sm.NetworkingSockets, 0, 0, IntPtr.Zero);

		var code = LobbyCode.EncodeSteam (lobbyId);
		GD.Print ($"SteamTransport: lobby created. Code: {code}");
	}

	private void OnLobbyEntered (IntPtr data) {
		if (isHost) return;
		var cb = Marshal.PtrToStructure<SteamNative.LobbyEnter_t> (data);
		if (cb.m_EChatRoomEnterResponse != 1) { // k_EChatRoomEnterResponseSuccess = 1
			GD.PrintErr ($"SteamTransport: failed to enter lobby (response {cb.m_EChatRoomEnterResponse})");
			PeerDisconnected?.Invoke (0);
			return;
		}

		lobbyId = cb.m_ulSteamIDLobby;
		var sm = SteamManager.Instance;

		// Read host's Steam ID.
		var hostIdPtr = SteamNative.ISteamMatchmaking_GetLobbyData (
			sm.Matchmaking, lobbyId, "host_steam_id");
		var hostIdStr = hostIdPtr != IntPtr.Zero ? Marshal.PtrToStringUTF8 (hostIdPtr) : null;
		if (!ulong.TryParse (hostIdStr, out var hostIdNum)) {
			GD.PrintErr ("SteamTransport: couldn't read host Steam ID from lobby");
			PeerDisconnected?.Invoke (0);
			return;
		}

		// Connect P2P to the host.
		var identity = SteamNative.MakeSteamIDIdentity (hostIdNum);
		connection = SteamNative.ISteamNetworkingSockets_ConnectP2P (
			sm.NetworkingSockets, ref identity, 0, 0, IntPtr.Zero);
		GD.Print ($"SteamTransport: connecting P2P to host {hostIdNum}...");
	}

	private void OnConnectionStatusChanged (IntPtr data) {
		var cb = Marshal.PtrToStructure<SteamNative.SteamNetConnectionStatusChangedCallback_t> (data);
		int state = cb.m_info.m_eState;
		var sm = SteamManager.Instance;

		switch (state) {
			case SteamNative.k_ESteamNetworkingConnectionState_Connecting:
				if (isHost && listenSocket != 0) {
					int acceptResult = SteamNative.ISteamNetworkingSockets_AcceptConnection (
						sm.NetworkingSockets, cb.m_hConn);
					if (acceptResult == 1) { // k_EResultOK
						connection = cb.m_hConn;
						GD.Print ("SteamTransport: accepted incoming P2P connection");
					} else {
						GD.PrintErr ($"SteamTransport: AcceptConnection failed ({acceptResult})");
					}
				}
				break;

			case SteamNative.k_ESteamNetworkingConnectionState_Connected:
				connection = cb.m_hConn;
				isConnected = true;
				GD.Print ("SteamTransport: P2P connected");
				PeerConnected?.Invoke (isHost ? 2 : 1);
				break;

			case SteamNative.k_ESteamNetworkingConnectionState_ClosedByPeer:
			case SteamNative.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
				isConnected = false;
				GD.Print ($"SteamTransport: connection lost (state {state})");
				if (sm?.NetworkingSockets != IntPtr.Zero) {
					SteamNative.ISteamNetworkingSockets_CloseConnection (
						sm.NetworkingSockets, cb.m_hConn, 0, null, false);
				}
				if (cb.m_hConn == connection) connection = 0;
				PeerDisconnected?.Invoke (isHost ? 2 : 1);
				break;
		}
	}
}
