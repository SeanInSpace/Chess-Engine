using System;
using System.Net;

// Encodes/decodes connection info into human-readable lobby codes.
//
// Two formats, distinguished by prefix:
//   "E-XXXXXXXX"  — ENet direct-connect (IP:port encoded as base36)
//   "S-XXXXXXXX"  — Steam lobby ID encoded as base36
//
// The Join UI auto-detects the prefix and creates the matching transport.
public static class LobbyCode {
	private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
	private const string ENetPrefix = "E-";
	private const string SteamPrefix = "S-";

	// --- ENet: IP:port → code ---

	public static string EncodeENet (string ip, int port) {
		if (!IPAddress.TryParse (ip, out var addr))
			throw new ArgumentException ($"Invalid IP address: {ip}");
		var bytes = addr.GetAddressBytes (); // 4 bytes for IPv4
		// Pack IP (4 bytes) + port (2 bytes) into a 6-byte value → base36.
		ulong value = 0;
		for (int i = 0; i < 4; i++) value = (value << 8) | bytes[i];
		value = (value << 16) | (ushort) port;
		return ENetPrefix + ToBase36 (value);
	}

	public static (string ip, int port) DecodeENet (string code) {
		if (!code.StartsWith (ENetPrefix, StringComparison.OrdinalIgnoreCase))
			throw new ArgumentException ("Not an ENet lobby code");
		ulong value = FromBase36 (code.Substring (ENetPrefix.Length));
		int port = (int) (value & 0xFFFF);
		value >>= 16;
		byte[] bytes = new byte[4];
		for (int i = 3; i >= 0; i--) { bytes[i] = (byte) (value & 0xFF); value >>= 8; }
		string ip = new IPAddress (bytes).ToString ();
		return (ip, port);
	}

	// --- Steam: lobby ID → code ---

	public static string EncodeSteam (ulong lobbyId) {
		return SteamPrefix + ToBase36 (lobbyId);
	}

	public static ulong DecodeSteam (string code) {
		if (!code.StartsWith (SteamPrefix, StringComparison.OrdinalIgnoreCase))
			throw new ArgumentException ("Not a Steam lobby code");
		return FromBase36 (code.Substring (SteamPrefix.Length));
	}

	// --- Detection ---

	public static bool IsSteamCode (string code) =>
		code != null && code.StartsWith (SteamPrefix, StringComparison.OrdinalIgnoreCase);

	public static bool IsENetCode (string code) =>
		code != null && code.StartsWith (ENetPrefix, StringComparison.OrdinalIgnoreCase);

	// --- Base36 ---

	private static string ToBase36 (ulong value) {
		if (value == 0) return "0";
		var chars = new char[16];
		int i = chars.Length;
		while (value > 0) {
			chars[--i] = Alphabet[(int) (value % 36)];
			value /= 36;
		}
		return new string (chars, i, chars.Length - i);
	}

	private static ulong FromBase36 (string s) {
		ulong result = 0;
		foreach (char c in s.ToUpperInvariant ()) {
			int digit = Alphabet.IndexOf (c);
			if (digit < 0) continue; // skip separators/spaces
			result = result * 36 + (ulong) digit;
		}
		return result;
	}
}
