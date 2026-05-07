using System.Collections.Generic;
using Godot;

// Cross-scene singleton that persists game configuration between the menu,
// lobby, and game scenes. Registered as an autoload in project.godot.
//
// The NetworkManager reference is stored here (not on a scene node) so it
// survives scene transitions — the underlying transport peer stays alive
// while the scene tree is rebuilt.
public partial class GameConfig : Node {

	private const string SettingsPath = "user://settings.cfg";

	public override void _Ready () {
		LoadSettings ();
		CallDeferred (nameof (ApplySettings));
	}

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

	// --- display / audio (persist, not reset) ---
	public bool Fullscreen { get; set; } = false;
	public Vector2I Resolution { get; set; } = new Vector2I (1280, 720);
	public float MasterVolume { get; set; } = 80f;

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

	// ==================== SETTINGS PERSISTENCE ====================

	public void SaveSettings () {
		var cfg = new ConfigFile ();
		cfg.SetValue ("display", "fullscreen", Fullscreen);
		cfg.SetValue ("display", "resolution_x", Resolution.X);
		cfg.SetValue ("display", "resolution_y", Resolution.Y);
		cfg.SetValue ("audio", "master_volume", MasterVolume);
		cfg.SetValue ("gameplay", "show_legal_moves", ShowLegalMoves);
		cfg.SetValue ("gameplay", "auto_flip_board", AutoFlipBoard);
		cfg.SetValue ("gameplay", "ai_difficulty", AiDifficulty);
		cfg.SetValue ("board", "light_r", LightSquareColor.R);
		cfg.SetValue ("board", "light_g", LightSquareColor.G);
		cfg.SetValue ("board", "light_b", LightSquareColor.B);
		cfg.SetValue ("board", "dark_r", DarkSquareColor.R);
		cfg.SetValue ("board", "dark_g", DarkSquareColor.G);
		cfg.SetValue ("board", "dark_b", DarkSquareColor.B);
		cfg.Save (SettingsPath);
	}

	public void LoadSettings () {
		var cfg = new ConfigFile ();
		if (cfg.Load (SettingsPath) != Error.Ok) return;

		Fullscreen = cfg.GetValue ("display", "fullscreen", false).AsBool ();
		int rx = cfg.GetValue ("display", "resolution_x", 1280).AsInt32 ();
		int ry = cfg.GetValue ("display", "resolution_y", 720).AsInt32 ();
		Resolution = new Vector2I (rx, ry);
		MasterVolume = cfg.GetValue ("audio", "master_volume", 80.0f).AsSingle ();
		ShowLegalMoves = cfg.GetValue ("gameplay", "show_legal_moves", true).AsBool ();
		AutoFlipBoard = cfg.GetValue ("gameplay", "auto_flip_board", false).AsBool ();
		AiDifficulty = cfg.GetValue ("gameplay", "ai_difficulty", 1).AsInt32 ();

		float lr = cfg.GetValue ("board", "light_r", 0.95f).AsSingle ();
		float lg = cfg.GetValue ("board", "light_g", 0.84f).AsSingle ();
		float lb = cfg.GetValue ("board", "light_b", 0.67f).AsSingle ();
		LightSquareColor = new Color (lr, lg, lb);
		float dr = cfg.GetValue ("board", "dark_r", 0.58f).AsSingle ();
		float dg = cfg.GetValue ("board", "dark_g", 0.48f).AsSingle ();
		float db = cfg.GetValue ("board", "dark_b", 0.37f).AsSingle ();
		DarkSquareColor = new Color (dr, dg, db);
	}

	public void ApplySettings () {
		var win = GetTree ()?.Root;
		if (win != null) {
			win.Mode = Fullscreen
				? Window.ModeEnum.Fullscreen
				: Window.ModeEnum.Windowed;

			if (!Fullscreen) {
				win.Size = Resolution;
				win.MoveToCenter ();
			}
		}

		float volDb = MasterVolume > 0 ? Mathf.LinearToDb (MasterVolume / 100f) : -80f;
		AudioServer.SetBusVolumeDb (0, volDb);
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
