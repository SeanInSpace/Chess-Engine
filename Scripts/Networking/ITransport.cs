using System;

// Transport abstraction. ENet and Steam both implement this interface so
// game logic never knows which transport is active. Uses byte[] rather than
// Godot Variant to keep the boundary clean for Steam's raw buffer API.
public interface ITransport {
	void HostGame (int port);
	void JoinGame (string address, int port);
	void Shutdown ();

	bool IsHost { get; }
	bool IsConnected { get; }

	void SendReliable (byte[] data);
	void SendUnreliable (byte[] data);

	// Called every frame to pump transport events.
	void Poll ();

	event Action<int> PeerConnected;
	event Action<int> PeerDisconnected;
	event Action<int, byte[]> DataReceived;
}
