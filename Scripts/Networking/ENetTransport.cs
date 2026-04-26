using System;
using System.Threading.Tasks;
using Godot;

// ENet-based transport using Godot's built-in ENetMultiplayerPeer. Suitable
// for LAN play and internet play when UPnP or manual port-forwarding is
// available. Lobby codes are prefixed with "E-".
public class ENetTransport : ITransport {
	private ENetMultiplayerPeer peer;
	private SceneTree tree;
	private bool isHost;
	private bool isConnected;
	private int remotePeerId;

	public bool IsHost => isHost;
	public bool IsConnected => isConnected;

	public event Action<int> PeerConnected;
	public event Action<int> PeerDisconnected;
	public event Action<int, byte[]> DataReceived;

	public ENetTransport (SceneTree sceneTree) {
		tree = sceneTree;
	}

	public void HostGame (int port) {
		isHost = true;
		peer = new ENetMultiplayerPeer ();
		var err = peer.CreateServer (port, 1); // max 1 client for chess
		if (err != Error.Ok) {
			GD.PrintErr ($"ENetTransport: failed to create server on port {port}: {err}");
			return;
		}
		tree.GetMultiplayer ().MultiplayerPeer = peer;
		SubscribeSignals ();

		// Attempt UPnP port opening in background (non-blocking).
		TryUpnpOpenAsync (port);

		GD.Print ($"ENetTransport: hosting on port {port}");
	}

	public void JoinGame (string address, int port) {
		isHost = false;
		peer = new ENetMultiplayerPeer ();
		var err = peer.CreateClient (address, port);
		if (err != Error.Ok) {
			GD.PrintErr ($"ENetTransport: failed to connect to {address}:{port}: {err}");
			return;
		}
		tree.GetMultiplayer ().MultiplayerPeer = peer;
		SubscribeSignals ();
		GD.Print ($"ENetTransport: connecting to {address}:{port}");
	}

	public void Shutdown () {
		if (peer != null) {
			peer.Close ();
			tree.GetMultiplayer ().MultiplayerPeer = null;
			peer = null;
		}
		isConnected = false;
		GD.Print ("ENetTransport: shut down");
	}

	public void SendReliable (byte[] data) {
		if (!isConnected || peer == null) return;
		var sm = tree.GetMultiplayer () as SceneMultiplayer;
		sm?.SendBytes (data, remotePeerId,
			MultiplayerPeer.TransferModeEnum.Reliable, 0);
	}

	public void SendUnreliable (byte[] data) {
		if (!isConnected || peer == null) return;
		var sm = tree.GetMultiplayer () as SceneMultiplayer;
		sm?.SendBytes (data, remotePeerId,
			MultiplayerPeer.TransferModeEnum.Unreliable, 0);
	}

	public void Poll () {
		// Godot's SceneMultiplayer processes packets internally each frame.
		// No manual polling needed — signals fire automatically.
	}

	private void SubscribeSignals () {
		var mp = tree.GetMultiplayer ();
		mp.PeerConnected += OnPeerConnected;
		mp.PeerDisconnected += OnPeerDisconnected;

		// SceneMultiplayer (the concrete impl) provides the PeerPacket signal
		// for raw byte reception.
		if (mp is SceneMultiplayer sm) {
			sm.PeerPacket += OnPeerPacket;
		}

		if (!isHost) {
			mp.ConnectedToServer += OnConnectedToServer;
			mp.ConnectionFailed += OnConnectionFailed;
		}
	}

	private void OnPeerConnected (long id) {
		remotePeerId = (int) id;
		isConnected = true;
		GD.Print ($"ENetTransport: peer connected (id {id})");
		PeerConnected?.Invoke ((int) id);
	}

	private void OnPeerDisconnected (long id) {
		isConnected = false;
		GD.Print ($"ENetTransport: peer disconnected (id {id})");
		PeerDisconnected?.Invoke ((int) id);
	}

	private void OnConnectedToServer () {
		isConnected = true;
		remotePeerId = 1; // server is always peer 1
		GD.Print ("ENetTransport: connected to server");
		PeerConnected?.Invoke (1);
	}

	private void OnConnectionFailed () {
		isConnected = false;
		GD.PrintErr ("ENetTransport: connection failed");
		PeerDisconnected?.Invoke (0);
	}

	private void OnPeerPacket (long id, byte[] data) {
		DataReceived?.Invoke ((int) id, data);
	}

	// --- UPnP ---

	private static async void TryUpnpOpenAsync (int port) {
		await Task.Run (() => {
			try {
				var upnp = new Upnp ();
				var discoverResult = upnp.Discover ();
				if (discoverResult == (int) Upnp.UpnpResult.Success) {
					var mapResult = upnp.AddPortMapping (port, port, "ChessEngine", "UDP");
					GD.Print (mapResult == (int) Upnp.UpnpResult.Success
						? $"UPnP: port {port} opened"
						: $"UPnP: port mapping failed (code {mapResult})");
				} else {
					GD.Print ($"UPnP: discovery failed (code {discoverResult}), manual port-forward may be needed");
				}
			} catch (Exception e) {
				GD.Print ($"UPnP: exception — {e.Message}");
			}
		});
	}
}
