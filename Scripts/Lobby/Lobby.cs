using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

// Lobby scene: Host/Join UI with lobby-code exchange, transport selection,
// color/time-control configuration, and the piece-library sync handshake.
// Built entirely in code (matching the project's existing UI pattern).
public partial class Lobby : Control {

	private GameConfig config;

	// --- host controls ---
	private OptionButton transportDropdown;
	private SpinBox portField;
	private OptionButton colorDropdown;
	private OptionButton timeDropdown;
	private HBoxContainer customTimeRow;
	private SpinBox baseTimeField;
	private SpinBox incrementField;
	private OptionButton variantDropdown;
	private Button hostButton;
	private Label lobbyCodeLabel;
	private Button copyCodeButton;

	// --- join controls ---
	private LineEdit joinCodeField;
	private Button joinButton;

	// --- shared ---
	private Label statusLabel;
	private NetworkManager network;
	private bool handshakeComplete;
	private bool isExiting; // cancellation flag for async polling
	private int pieceSyncCount;

	public override void _Ready () {
		config = GetNode<GameConfig> ("/root/GameConfig");
		BuildUI ();
	}

	public override void _Process (double delta) {
		network?.Poll ();
	}

	// ==================== UI BUILD ====================

	private void BuildUI () {
		var bg = new ColorRect {
			Color = new Color (0.10f, 0.10f, 0.12f),
			AnchorsPreset = (int) LayoutPreset.FullRect,
		};
		AddChild (bg);

		var scroll = new ScrollContainer { AnchorsPreset = (int) LayoutPreset.FullRect };
		scroll.OffsetLeft = 40; scroll.OffsetTop = 20;
		scroll.OffsetRight = -40; scroll.OffsetBottom = -20;
		AddChild (scroll);

		var root = new VBoxContainer { CustomMinimumSize = new Vector2 (700, 0) };
		root.AddThemeConstantOverride ("separation", 10);
		scroll.AddChild (root);

		// --- header ---
		var header = new HBoxContainer ();
		var title = new Label { Text = "Online Lobby" };
		title.AddThemeFontSizeOverride ("font_size", 28);
		header.AddChild (title);
		header.AddChild (HSpacer ());
		var backBtn = new Button { Text = "Back to Menu" };
		backBtn.Pressed += () => {
			network?.Shutdown ();
			config.Reset ();
			GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
		};
		header.AddChild (backBtn);
		root.AddChild (header);
		root.AddChild (new HSeparator ());

		// === HOST SECTION ===
		root.AddChild (SectionLabel ("Host a Game"));

		// Transport
		var transportRow = new HBoxContainer ();
		transportRow.AddChild (MakeLabel ("Transport:"));
		transportDropdown = new OptionButton { CustomMinimumSize = new Vector2 (200, 0) };
		bool steamOk = SteamManager.Instance?.Initialized ?? false;
		transportDropdown.AddItem ("Steam" + (steamOk ? "" : " (unavailable)"), 0);
		transportDropdown.AddItem ("Direct Connect (ENet)", 1);
		transportDropdown.Selected = steamOk ? 0 : 1;
		transportDropdown.SetItemDisabled (0, !steamOk);
		transportRow.AddChild (transportDropdown);
		root.AddChild (transportRow);

		// Port (ENet only)
		var portRow = new HBoxContainer ();
		portRow.AddChild (MakeLabel ("Port:"));
		portField = new SpinBox { MinValue = 1024, MaxValue = 65535, Value = 9050, CustomMinimumSize = new Vector2 (120, 0) };
		portRow.AddChild (portField);
		root.AddChild (portRow);

		// Color
		var colorRow = new HBoxContainer ();
		colorRow.AddChild (MakeLabel ("Your Color:"));
		colorDropdown = new OptionButton { CustomMinimumSize = new Vector2 (160, 0) };
		colorDropdown.AddItem ("White", 0);
		colorDropdown.AddItem ("Black", 1);
		colorDropdown.AddItem ("Random", 2);
		colorDropdown.Selected = 0;
		colorRow.AddChild (colorDropdown);
		root.AddChild (colorRow);

		// Time control
		var timeRow = new HBoxContainer ();
		timeRow.AddChild (MakeLabel ("Time Control:"));
		timeDropdown = new OptionButton { CustomMinimumSize = new Vector2 (200, 0) };
		timeDropdown.AddItem ("None", 0);
		timeDropdown.AddItem ("Bullet 1+0", 1);
		timeDropdown.AddItem ("Blitz 3+2", 2);
		timeDropdown.AddItem ("Blitz 5+3", 3);
		timeDropdown.AddItem ("Rapid 10+5", 4);
		timeDropdown.AddItem ("Classical 30+0", 5);
		timeDropdown.AddItem ("Custom", 6);
		timeDropdown.Selected = 3; // Blitz 5+3 default
		timeDropdown.ItemSelected += _ => customTimeRow.Visible = timeDropdown.Selected == 6;
		timeRow.AddChild (timeDropdown);
		root.AddChild (timeRow);

		customTimeRow = new HBoxContainer { Visible = false };
		customTimeRow.AddChild (MakeLabel ("  Base (s):"));
		baseTimeField = new SpinBox { MinValue = 10, MaxValue = 3600, Value = 300, CustomMinimumSize = new Vector2 (100, 0) };
		customTimeRow.AddChild (baseTimeField);
		customTimeRow.AddChild (MakeLabel ("  Inc (s):"));
		incrementField = new SpinBox { MinValue = 0, MaxValue = 60, Value = 3, CustomMinimumSize = new Vector2 (80, 0) };
		customTimeRow.AddChild (incrementField);
		root.AddChild (customTimeRow);

		// Variant
		var variantRow = new HBoxContainer ();
		variantRow.AddChild (MakeLabel ("Variant:"));
		variantDropdown = new OptionButton { CustomMinimumSize = new Vector2 (200, 0) };
		var variantNames = new[] { "Standard", "Horde", "KingOfTheHill", "ThreeCheck",
			"Antichess", "RacingKings", "Atomic", "Crazyhouse", "DuckChess", "ChaosChess" };
		for (int i = 0; i < variantNames.Length; i++) variantDropdown.AddItem (variantNames[i], i);
		variantRow.AddChild (variantDropdown);
		root.AddChild (variantRow);

		// Host button
		hostButton = new Button { Text = "Host Game", CustomMinimumSize = new Vector2 (200, 40) };
		hostButton.Pressed += OnHostPressed;
		root.AddChild (hostButton);

		// Lobby code display
		var codeRow = new HBoxContainer { Visible = false };
		lobbyCodeLabel = new Label { Text = "" };
		lobbyCodeLabel.AddThemeFontSizeOverride ("font_size", 22);
		lobbyCodeLabel.AddThemeColorOverride ("font_color", new Color (0.3f, 1f, 0.4f));
		codeRow.AddChild (lobbyCodeLabel);
		codeRow.AddChild (HSpacer ());
		copyCodeButton = new Button { Text = "Copy" };
		copyCodeButton.Pressed += () => DisplayServer.ClipboardSet (config.LobbyCode);
		codeRow.AddChild (copyCodeButton);
		root.AddChild (codeRow);

		root.AddChild (new HSeparator ());

		// === JOIN SECTION ===
		root.AddChild (SectionLabel ("Join a Game"));

		var joinRow = new HBoxContainer ();
		joinRow.AddChild (MakeLabel ("Lobby Code:"));
		joinCodeField = new LineEdit {
			PlaceholderText = "e.g. S-1A2B3C or E-XYZ123",
			CustomMinimumSize = new Vector2 (260, 0),
		};
		joinRow.AddChild (joinCodeField);
		joinButton = new Button { Text = "Join Game", CustomMinimumSize = new Vector2 (120, 0) };
		joinButton.Pressed += OnJoinPressed;
		joinRow.AddChild (joinButton);
		root.AddChild (joinRow);

		root.AddChild (new HSeparator ());

		// Status
		statusLabel = new Label { Text = "" };
		statusLabel.AddThemeColorOverride ("font_color", new Color (0.8f, 0.8f, 0.3f));
		root.AddChild (statusLabel);
	}

	// ==================== HOST ====================

	private void OnHostPressed () {
		ApplyTimeControl ();
		ApplyColorChoice ();

		// Set variant from dropdown.
		var variantNames = new[] { "Standard", "Horde", "KingOfTheHill", "ThreeCheck",
			"Antichess", "RacingKings", "Atomic", "Crazyhouse", "DuckChess", "ChaosChess" };
		config.Variant = variantNames[variantDropdown.Selected];

		bool useSteam = transportDropdown.Selected == 0;
		int port = (int) portField.Value;

		ITransport transport;
		if (useSteam) {
			var steam = new SteamTransport ();
			steam.HostGame (port);
			transport = steam;
			// The lobby code is generated asynchronously after the Steam lobby
			// is created. We poll for it in _Process via a callback.
			statusLabel.Text = "Creating Steam lobby...";
		} else {
			var enet = new ENetTransport (GetTree ());
			enet.HostGame (port);
			transport = enet;

			// For ENet, we need the public IP. Use the local IP as fallback.
			string ip = GetLocalIp ();
			config.LobbyCode = LobbyCode.EncodeENet (ip, port);
			ShowLobbyCode ();
			statusLabel.Text = $"Hosting on port {port}. Waiting for opponent...";
		}

		config.Mode = GameConfig.GameMode.NetworkHost;
		config.Transport = useSteam ? GameConfig.TransportKind.Steam : GameConfig.TransportKind.ENet;
		config.Port = port;
		network = new NetworkManager (transport);
		config.Network = network;

		transport.PeerConnected += OnPeerConnected_Host;
		transport.PeerDisconnected += _ => statusLabel.Text = "Opponent disconnected.";
		network.MessageReceived += OnMessageReceived_Host;

		hostButton.Disabled = true;
		joinButton.Disabled = true;

		// For Steam, poll for lobby creation callback to get the code.
		if (useSteam) {
			PollForSteamLobbyCode ();
		}
	}

	private async void PollForSteamLobbyCode () {
		try {
			if (network?.Transport is not SteamTransport steam) return;
			// Wait up to 5 seconds for lobby creation.
			for (int i = 0; i < 50; i++) {
				if (isExiting || !IsInsideTree ()) return;
				await ToSignal (GetTree ().CreateTimer (0.1), "timeout");
				if (isExiting || !IsInsideTree ()) return;
				if (steam.LobbyIdRaw != 0) {
					config.LobbyCode = LobbyCode.EncodeSteam (steam.LobbyIdRaw);
					ShowLobbyCode ();
					statusLabel.Text = "Waiting for opponent...";
					return;
				}
			}
			if (IsInsideTree ()) statusLabel.Text = "Steam lobby creation timed out.";
		} catch (Exception e) {
			GD.PrintErr ($"Lobby: Steam poll error — {e.Message}");
		}
	}

	public override void _ExitTree () {
		isExiting = true;
	}

	private void ShowLobbyCode () {
		lobbyCodeLabel.Text = $"Code: {config.LobbyCode}";
		lobbyCodeLabel.GetParent<HBoxContainer> ().Visible = true;
	}

	private void OnPeerConnected_Host (int peerId) {
		statusLabel.Text = "Opponent connected! Syncing...";

		// 1. Send lobby config
		var lobbyConfig = new LobbyConfigPayload {
			AssignedColor = (config.LocalColor == PieceColor.White ? "Black" : "White"),
			TimePreset = config.TimePreset.ToString (),
			BaseTimeSeconds = config.BaseTimeSeconds,
			IncrementSeconds = config.IncrementSeconds,
			Fen = config.StartingFen,
			Variant = config.Variant,
			ChaosInterval = config.ChaosInterval,
			ChaosTimerLength = config.ChaosTimerLength,
		};
		network.Send (new NetMessage {
			Type = NetMessageType.LobbyConfig,
			Payload = JsonSerializer.Serialize (lobbyConfig),
		});

		// 2. Sync piece library
		if (!PieceLibrary.IsInitialized) PieceLibrary.Initialize ();
		foreach (var def in PieceLibrary.AllDefinitions) {
			var json = JsonSerializer.Serialize (def, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
			network.Send (new NetMessage { Type = NetMessageType.PieceSync, Payload = json });
		}
		network.Send (new NetMessage { Type = NetMessageType.PieceSyncDone, Payload = "" });

		statusLabel.Text = "Pieces synced. Waiting for client ready...";
	}

	private void OnMessageReceived_Host (int peerId, NetMessage msg) {
		if (msg.Type == NetMessageType.ClientReady && !handshakeComplete) {
			handshakeComplete = true;
			network.Send (new NetMessage { Type = NetMessageType.GameStart, Payload = "" });
			statusLabel.Text = "Starting game!";
			CallDeferred (nameof (TransitionToGame));
		}
	}

	// ==================== JOIN ====================

	private void OnJoinPressed () {
		var code = joinCodeField.Text.Trim ().ToUpperInvariant ();
		if (string.IsNullOrEmpty (code)) {
			statusLabel.Text = "Enter a lobby code.";
			return;
		}

		ITransport transport;
		if (LobbyCode.IsSteamCode (code)) {
			if (!(SteamManager.Instance?.Initialized ?? false)) {
				statusLabel.Text = "Steam is not available. Use an E- code for Direct Connect.";
				return;
			}
			var steam = new SteamTransport ();
			steam.JoinGame (code, 0); // port unused for Steam
			transport = steam;
			config.Transport = GameConfig.TransportKind.Steam;
			statusLabel.Text = "Joining Steam lobby...";
		} else if (LobbyCode.IsENetCode (code)) {
			var (ip, port) = LobbyCode.DecodeENet (code);
			var enet = new ENetTransport (GetTree ());
			enet.JoinGame (ip, port);
			transport = enet;
			config.Transport = GameConfig.TransportKind.ENet;
			statusLabel.Text = $"Connecting to {ip}:{port}...";
		} else {
			statusLabel.Text = "Invalid code. Codes start with S- (Steam) or E- (Direct).";
			return;
		}

		config.Mode = GameConfig.GameMode.NetworkClient;
		config.LobbyCode = code;
		network = new NetworkManager (transport);
		config.Network = network;

		transport.PeerConnected += _ => statusLabel.Text = "Connected! Waiting for game config...";
		transport.PeerDisconnected += _ => statusLabel.Text = "Connection lost.";
		network.MessageReceived += OnMessageReceived_Client;

		hostButton.Disabled = true;
		joinButton.Disabled = true;
	}

	private void OnMessageReceived_Client (int peerId, NetMessage msg) {
		switch (msg.Type) {
			case NetMessageType.LobbyConfig:
				var cfg = JsonSerializer.Deserialize<LobbyConfigPayload> (msg.Payload,
					new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
				config.LocalColor = cfg.AssignedColor == "White" ? PieceColor.White : PieceColor.Black;
				if (Enum.TryParse<TimeControlPreset> (cfg.TimePreset, out var preset))
					config.TimePreset = preset;
				config.BaseTimeSeconds = cfg.BaseTimeSeconds;
				config.IncrementSeconds = cfg.IncrementSeconds;
				config.StartingFen = cfg.Fen;
				config.Variant = cfg.Variant ?? "Standard";
				config.ChaosInterval = cfg.ChaosInterval;
				config.ChaosTimerLength = cfg.ChaosTimerLength;
				statusLabel.Text = $"You are {config.LocalColor} ({config.Variant}). Receiving pieces...";
				// Reset library for incoming pieces.
				PieceLibrary.Reset ();
				config.CustomPieceJsons.Clear ();
				pieceSyncCount = 0;
				break;

			case NetMessageType.PieceSync:
				PieceLibrary.LoadFromJson (msg.Payload);
				config.CustomPieceJsons.Add (msg.Payload);
				pieceSyncCount++;
				break;

			case NetMessageType.PieceSyncDone:
				statusLabel.Text = $"Received {pieceSyncCount} piece definitions. Ready!";
				network.Send (new NetMessage { Type = NetMessageType.ClientReady, Payload = "" });
				break;

			case NetMessageType.GameStart:
				if (!handshakeComplete) {
					handshakeComplete = true;
					statusLabel.Text = "Starting game!";
					CallDeferred (nameof (TransitionToGame));
				}
				break;
		}
	}

	// ==================== TRANSITION ====================

	private void TransitionToGame () {
		GetTree ().ChangeSceneToFile ("res://Main/Main.tscn");
	}

	// ==================== HELPERS ====================

	private void ApplyTimeControl () {
		int sel = timeDropdown.Selected;
		(config.TimePreset, config.BaseTimeSeconds, config.IncrementSeconds) = sel switch {
			1 => (TimeControlPreset.Bullet1_0, 60, 0),
			2 => (TimeControlPreset.Blitz3_2, 180, 2),
			3 => (TimeControlPreset.Blitz5_3, 300, 3),
			4 => (TimeControlPreset.Rapid10_5, 600, 5),
			5 => (TimeControlPreset.Classical30_0, 1800, 0),
			6 => (TimeControlPreset.Custom, (int) baseTimeField.Value, (int) incrementField.Value),
			_ => (TimeControlPreset.None, 0, 0),
		};
	}

	private void ApplyColorChoice () {
		config.LocalColor = colorDropdown.Selected switch {
			1 => PieceColor.Black,
			2 => new Random ().Next (2) == 0 ? PieceColor.White : PieceColor.Black,
			_ => PieceColor.White,
		};
	}

	private static string GetLocalIp () {
		foreach (var addr in System.Net.Dns.GetHostAddresses (System.Net.Dns.GetHostName ())) {
			if (addr.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
				return addr.ToString ();
		}
		return "127.0.0.1";
	}

	private static Label MakeLabel (string text) => new Label { Text = text };
	private static Control HSpacer () => new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };
	private static Label SectionLabel (string text) {
		var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
		l.AddThemeFontSizeOverride ("font_size", 22);
		l.AddThemeColorOverride ("font_color", Colors.White);
		return l;
	}
}
