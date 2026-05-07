using System.Collections.Generic;
using Godot;

// Cross-scene singleton that persists game configuration between the menu,
// lobby, and game scenes. Registered as an autoload in project.godot.
//
// The NetworkManager reference is stored here (not on a scene node) so it
// survives scene transitions — the underlying transport peer stays alive
// while the scene tree is rebuilt.
public partial class GameConfig : Node {

	// --- game mode ---
	public enum GameMode { LocalHuman, LocalAI, NetworkHost, NetworkClient }
	public GameMode Mode { get; set; } = GameMode.LocalHuman;

	// --- transport ---
	public enum TransportKind { Steam, ENet }
	public TransportKind Transport { get; set; } = TransportKind.Steam;

	// --- color ---
	public PieceColor LocalColor { get; set; } = PieceColor.White;

	// --- network connection ---
	public string ConnectAddress { get; set; } = "127.0.0.1";
	public int Port { get; set; } = 9050;
	public string LobbyCode { get; set; } = "";
	public ulong SteamLobbyId { get; set; } = 0;

	// --- time control ---
	public TimeControlPreset TimePreset { get; set; } = TimeControlPreset.None;
	public int BaseTimeSeconds { get; set; } = 300;
	public int IncrementSeconds { get; set; } = 3;

	// --- starting position ---
	public string StartingFen { get; set; } =
		"rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

	// --- custom piece sync (host → client) ---
	public List<string> CustomPieceJsons { get; set; } = new ();

	// --- settings (persist across games, not reset) ---
	public bool ShowLegalMoves { get; set; } = true;
	public Color LightSquareColor { get; set; } = new Color (0.95f, 0.84f, 0.67f);
	public Color DarkSquareColor { get; set; } = new Color (0.58f, 0.48f, 0.37f);
	public bool AutoFlipBoard { get; set; } = false;

	// --- variant ---
	public string Variant { get; set; } = "Standard";
	public int ChaosInterval { get; set; } = 5;
	public int ChaosTimerLength { get; set; } = 7;

	// --- AI ---
	public int AiDifficulty { get; set; } = 1; // 0 = random, 1 = easy, 2 = medium, 3 = hard

	// --- network manager (persists across scene changes) ---
	public NetworkManager Network { get; set; }

	public void Reset () {
		Mode = GameMode.LocalHuman;
		Transport = TransportKind.Steam;
		LocalColor = PieceColor.White;
		ConnectAddress = "127.0.0.1";
		Port = 9050;
		LobbyCode = "";
		SteamLobbyId = 0;
		TimePreset = TimeControlPreset.None;
		BaseTimeSeconds = 300;
		IncrementSeconds = 3;
		StartingFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
		CustomPieceJsons.Clear ();
		Network = null;
	}
}

public enum TimeControlPreset {
	None,
	Bullet1_0,
	Blitz3_2,
	Blitz5_3,
	Rapid10_5,
	Classical30_0,
	Custom,
}
