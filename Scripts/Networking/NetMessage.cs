using System;
using System.Text;
using System.Text.Json;

// All network messages are serialized as a 1-byte type tag followed by a
// UTF-8 JSON payload. The JSON overhead is negligible for a chess game and
// keeps the protocol human-debuggable.
public enum NetMessageType : byte {
	// Lobby phase
	LobbyConfig    = 0x01,
	PieceSync      = 0x02,
	PieceSyncDone  = 0x03,
	ClientReady    = 0x04,
	GameStart      = 0x05,
	ReadyUp        = 0x06,
	ReadyCancel    = 0x07,
	LobbyChat      = 0x08,

	// Game phase
	Move           = 0x10,
	Resign         = 0x11,
	DrawOffer      = 0x12,
	DrawAccept     = 0x13,
	DrawDecline    = 0x14,

	// Clock
	ClockSync      = 0x20,

	// Chat
	Chat           = 0x30,
}

public class NetMessage {
	public NetMessageType Type { get; set; }
	public string Payload { get; set; } = "";

	public byte[] Serialize () {
		var payloadBytes = Encoding.UTF8.GetBytes (Payload ?? "");
		var result = new byte[1 + payloadBytes.Length];
		result[0] = (byte) Type;
		Buffer.BlockCopy (payloadBytes, 0, result, 1, payloadBytes.Length);
		return result;
	}

	public static NetMessage Deserialize (byte[] data) {
		if (data == null || data.Length < 1) return null;
		return new NetMessage {
			Type = (NetMessageType) data[0],
			Payload = data.Length > 1 ? Encoding.UTF8.GetString (data, 1, data.Length - 1) : "",
		};
	}
}

// --- payload types for specific messages ---

public class LobbyConfigPayload {
	public string AssignedColor { get; set; }    // "White" or "Black"
	public string TimePreset { get; set; }
	public int BaseTimeSeconds { get; set; }
	public int IncrementSeconds { get; set; }
	public string Fen { get; set; }
	public string Variant { get; set; }          // variant ID string
	public int ChaosInterval { get; set; }
	public int ChaosTimerLength { get; set; }
}

public class MovePayload {
	public int FromX { get; set; }
	public int FromY { get; set; }
	public int ToX { get; set; }
	public int ToY { get; set; }
	public string PromotionChoice { get; set; }  // null unless promotion
}

public class ClockSyncPayload {
	public double WhiteTime { get; set; }
	public double BlackTime { get; set; }
	public string ActiveSide { get; set; }       // "White" or "Black"
}

public class ChatPayload {
	public string Sender { get; set; }
	public string Text { get; set; }
}
