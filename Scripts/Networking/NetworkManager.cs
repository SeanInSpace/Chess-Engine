using System;
using System.Text.Json;

// Higher-level message layer over ITransport. Owns the active transport,
// serializes/deserializes NetMessages, and dispatches typed events.
//
// Phase 0: minimal stub so GameConfig compiles.
// Phase 1: fully implemented.
public class NetworkManager {
	public ITransport Transport { get; }

	public event Action<int, NetMessage> MessageReceived;

	public NetworkManager (ITransport transport) {
		Transport = transport;
		transport.DataReceived += OnDataReceived;
	}

	public void Send (NetMessage message) {
		Transport.SendReliable (message.Serialize ());
	}

	public void Poll () {
		Transport.Poll ();
	}

	public void Shutdown () {
		Transport.Shutdown ();
	}

	private void OnDataReceived (int peerId, byte[] data) {
		var msg = NetMessage.Deserialize (data);
		if (msg != null) MessageReceived?.Invoke (peerId, msg);
	}
}
