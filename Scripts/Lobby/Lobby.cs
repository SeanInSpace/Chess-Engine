using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

public partial class Lobby : Control {

	private GameConfig config;

	// Scene references.
	private OptionButton transportDropdown;
	private HBoxContainer portRow;
	private SpinBox portField;
	private OptionButton colorDropdown;
	private OptionButton timeDropdown;
	private HBoxContainer customTimeRow;
	private SpinBox baseTimeField;
	private SpinBox incrementField;
	private OptionButton variantDropdown;
	private Button hostButton;
	private HBoxContainer codeRow;
	private Label codeLabel;
	private Button copyButton;
	private Button inviteButton;
	private LineEdit joinCodeField;
	private Button joinButton;
	private Label statusLabel;
	private HBoxContainer readySection;
	private Button readyButton;
	private Label readyStatus;
	private RichTextLabel chatHistory;
	private LineEdit chatInput;
	private Label eloLabel;

	private NetworkManager network;
	private bool handshakeComplete;
	private bool isExiting;
	private int pieceSyncCount;
	private bool pieceSyncDone;

	// Ready state.
	private bool localReady;
	private bool remoteReady;
	private bool isHost;

	private static readonly string[] VariantNames = {
		"Standard", "Horde", "KingOfTheHill", "ThreeCheck",
		"Antichess", "RacingKings", "Atomic", "Crazyhouse", "DuckChess", "ChaosChess",
	};

	public override void _Ready () {
		config = GetNode<GameConfig> ("/root/GameConfig");
		BindNodes ();
		PopulateDropdowns ();
		ConnectSignals ();

		eloLabel.Text = $"Rating: {EloRating.DefaultRating} (unranked — no database)";
	}

	public override void _Process (double delta) {
		network?.Poll ();
	}

	public override void _ExitTree () {
		isExiting = true;
	}

	// ==================== NODE BINDING ====================

	private void BindNodes () {
		transportDropdown = GetNode<OptionButton> ("%TransportDropdown");
		portRow = GetNode<HBoxContainer> ("%PortRow");
		portField = GetNode<SpinBox> ("%PortField");
		colorDropdown = GetNode<OptionButton> ("%ColorDropdown");
		timeDropdown = GetNode<OptionButton> ("%TimeDropdown");
		customTimeRow = GetNode<HBoxContainer> ("%CustomTimeRow");
		baseTimeField = GetNode<SpinBox> ("%BaseTimeField");
		incrementField = GetNode<SpinBox> ("%IncrementField");
		variantDropdown = GetNode<OptionButton> ("%VariantDropdown");
		hostButton = GetNode<Button> ("%HostButton");
		codeRow = GetNode<HBoxContainer> ("%CodeRow");
		codeLabel = GetNode<Label> ("%CodeLabel");
		copyButton = GetNode<Button> ("%CopyButton");
		inviteButton = GetNode<Button> ("%InviteButton");
		joinCodeField = GetNode<LineEdit> ("%JoinCodeField");
		joinButton = GetNode<Button> ("%JoinButton");
		statusLabel = GetNode<Label> ("%StatusLabel");
		readySection = GetNode<HBoxContainer> ("%ReadySection");
		readyButton = GetNode<Button> ("%ReadyButton");
		readyStatus = GetNode<Label> ("%ReadyStatus");
		chatHistory = GetNode<RichTextLabel> ("%ChatHistory");
		chatInput = GetNode<LineEdit> ("%ChatInput");
		eloLabel = GetNode<Label> ("%EloLabel");
	}

	private void PopulateDropdowns () {
		// Steam isn't initialized until the user tries to use it.
		transportDropdown.AddItem ("Steam", 0);
		transportDropdown.AddItem ("Direct Connect (ENet)", 1);
		transportDropdown.Selected = 0;

		colorDropdown.AddItem ("White", 0);
		colorDropdown.AddItem ("Black", 1);
		colorDropdown.AddItem ("Random", 2);
		colorDropdown.Selected = 0;

		timeDropdown.AddItem ("None", 0);
		timeDropdown.AddItem ("Bullet 1+0", 1);
		timeDropdown.AddItem ("Blitz 3+2", 2);
		timeDropdown.AddItem ("Blitz 5+3", 3);
		timeDropdown.AddItem ("Rapid 10+5", 4);
		timeDropdown.AddItem ("Classical 30+0", 5);
		timeDropdown.AddItem ("Custom", 6);
		timeDropdown.Selected = 3;

		for (int i = 0; i < VariantNames.Length; i++)
			variantDropdown.AddItem (VariantNames[i], i);
	}

	private void ConnectSignals () {
		GetNode<Button> ("%BackButton").Pressed += () => {
			network?.Shutdown ();
			config.Reset ();
			GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
		};

		hostButton.Pressed += OnHostPressed;
		joinButton.Pressed += OnJoinPressed;
		copyButton.Pressed += () => DisplayServer.ClipboardSet (config.LobbyCode);
		inviteButton.Pressed += OnSteamInvite;
		readyButton.Pressed += OnReadyToggle;

		timeDropdown.ItemSelected += _ => customTimeRow.Visible = timeDropdown.Selected == 6;
		transportDropdown.ItemSelected += _ => portRow.Visible = transportDropdown.Selected == 1;

		GetNode<Button> ("%ChatSendButton").Pressed += () => SendChat (chatInput.Text);
		chatInput.TextSubmitted += SendChat;
	}

	// ==================== HOST ====================

	private void OnHostPressed () {
		isHost = true;
		ApplyTimeControl ();
		ApplyColorChoice ();
		config.Variant = VariantNames[variantDropdown.Selected];

		bool useSteam = transportDropdown.Selected == 0;
		int port = (int) portField.Value;

		if (useSteam && !(SteamManager.Instance?.EnsureInitialized () ?? false)) {
			statusLabel.Text = "Steam is not available. Use Direct Connect instead.";
			return;
		}

		ITransport transport;
		if (useSteam) {
			var steam = new SteamTransport ();
			steam.HostGame (port);
			transport = steam;
			statusLabel.Text = "Creating Steam lobby...";
		} else {
			var enet = new ENetTransport (GetTree ());
			enet.HostGame (port);
			transport = enet;
			config.LobbyCode = LobbyCode.EncodeENet (GetLocalIp (), port);
			ShowLobbyCode ();
			statusLabel.Text = $"Hosting on port {port}. Waiting for opponent...";
		}

		config.Mode = GameConfig.GameMode.NetworkHost;
		config.Transport = useSteam ? GameConfig.TransportKind.Steam : GameConfig.TransportKind.ENet;
		config.Port = port;
		network = new NetworkManager (transport);
		config.Network = network;

		transport.PeerConnected += OnPeerConnected_Host;
		transport.PeerDisconnected += _ => {
			statusLabel.Text = "Opponent disconnected.";
			HideReadySection ();
		};
		network.MessageReceived += OnMessage_Host;

		hostButton.Disabled = true;
		joinButton.Disabled = true;

		if (useSteam) PollForSteamLobbyCode ();
	}

	private async void PollForSteamLobbyCode () {
		try {
			if (network?.Transport is not SteamTransport steam) return;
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

	private void ShowLobbyCode () {
		codeLabel.Text = $"Code: {config.LobbyCode}";
		codeRow.Visible = true;
		inviteButton.Visible = config.Transport == GameConfig.TransportKind.Steam;
	}

	private void OnSteamInvite () {
		if (network?.Transport is SteamTransport steam && steam.LobbyIdRaw != 0) {
			var mgr = SteamManager.Instance;
			if (mgr?.Friends != IntPtr.Zero)
				SteamNative.ISteamFriends_ActivateGameOverlayInviteDialog (mgr.Friends, steam.LobbyIdRaw);
		}
	}

	private void OnPeerConnected_Host (int peerId) {
		statusLabel.Text = "Opponent connected! Syncing...";
		AddChatSystem ("Opponent joined the lobby.");

		var lobbyConfig = new LobbyConfigPayload {
			AssignedColor = config.LocalColor == PieceColor.White ? "Black" : "White",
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

		if (!PieceLibrary.IsInitialized) PieceLibrary.Initialize ();
		foreach (var def in PieceLibrary.AllDefinitions) {
			var json = JsonSerializer.Serialize (def, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
			network.Send (new NetMessage { Type = NetMessageType.PieceSync, Payload = json });
		}
		network.Send (new NetMessage { Type = NetMessageType.PieceSyncDone, Payload = "" });
	}

	private void OnMessage_Host (int peerId, NetMessage msg) {
		switch (msg.Type) {
			case NetMessageType.ClientReady:
				pieceSyncDone = true;
				statusLabel.Text = "Sync complete. Both players ready up to start.";
				ShowReadySection ();
				break;
			case NetMessageType.ReadyUp:
				remoteReady = true;
				UpdateReadyDisplay ();
				TryStartGame ();
				break;
			case NetMessageType.ReadyCancel:
				remoteReady = false;
				UpdateReadyDisplay ();
				break;
			case NetMessageType.LobbyChat:
				var chat = JsonSerializer.Deserialize<ChatPayload> (msg.Payload,
					new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
				if (chat != null) AddChatMessage (chat.Sender, chat.Text);
				break;
		}
	}

	// ==================== JOIN ====================

	private void OnJoinPressed () {
		var code = joinCodeField.Text.Trim ().ToUpperInvariant ();
		if (string.IsNullOrEmpty (code)) {
			statusLabel.Text = "Enter a lobby code.";
			return;
		}

		isHost = false;
		ITransport transport;

		if (LobbyCode.IsSteamCode (code)) {
			if (!(SteamManager.Instance?.EnsureInitialized () ?? false)) {
				statusLabel.Text = "Steam not available. Use an E- code.";
				return;
			}
			var steam = new SteamTransport ();
			steam.JoinGame (code, 0);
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
			statusLabel.Text = "Invalid code format (S- for Steam, E- for ENet).";
			return;
		}

		config.Mode = GameConfig.GameMode.NetworkClient;
		config.LobbyCode = code;
		network = new NetworkManager (transport);
		config.Network = network;

		transport.PeerConnected += _ => statusLabel.Text = "Connected! Receiving config...";
		transport.PeerDisconnected += _ => {
			statusLabel.Text = "Connection lost.";
			HideReadySection ();
		};
		network.MessageReceived += OnMessage_Client;

		hostButton.Disabled = true;
		joinButton.Disabled = true;
	}

	private void OnMessage_Client (int peerId, NetMessage msg) {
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
				PieceLibrary.Reset ();
				config.CustomPieceJsons.Clear ();
				pieceSyncCount = 0;
				AddChatSystem ("Joined the lobby.");
				break;

			case NetMessageType.PieceSync:
				PieceLibrary.LoadFromJson (msg.Payload);
				config.CustomPieceJsons.Add (msg.Payload);
				pieceSyncCount++;
				break;

			case NetMessageType.PieceSyncDone:
				statusLabel.Text = $"Received {pieceSyncCount} pieces. Ready up to start!";
				network.Send (new NetMessage { Type = NetMessageType.ClientReady, Payload = "" });
				pieceSyncDone = true;
				ShowReadySection ();
				break;

			case NetMessageType.ReadyUp:
				remoteReady = true;
				UpdateReadyDisplay ();
				break;

			case NetMessageType.ReadyCancel:
				remoteReady = false;
				UpdateReadyDisplay ();
				break;

			case NetMessageType.GameStart:
				if (!handshakeComplete) {
					handshakeComplete = true;
					statusLabel.Text = "Starting game!";
					CallDeferred (nameof (TransitionToGame));
				}
				break;

			case NetMessageType.LobbyChat:
				var chat = JsonSerializer.Deserialize<ChatPayload> (msg.Payload,
					new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
				if (chat != null) AddChatMessage (chat.Sender, chat.Text);
				break;
		}
	}

	// ==================== READY ====================

	private void ShowReadySection () {
		readySection.Visible = true;
		localReady = false;
		remoteReady = false;
		readyButton.Text = "Ready";
		UpdateReadyDisplay ();
	}

	private void HideReadySection () {
		readySection.Visible = false;
		localReady = false;
		remoteReady = false;
	}

	private void OnReadyToggle () {
		localReady = !localReady;
		readyButton.Text = localReady ? "Cancel Ready" : "Ready";
		network?.Send (new NetMessage {
			Type = localReady ? NetMessageType.ReadyUp : NetMessageType.ReadyCancel,
			Payload = "",
		});
		UpdateReadyDisplay ();
		TryStartGame ();
	}

	private void UpdateReadyDisplay () {
		string local = localReady ? "[color=green]You: Ready[/color]" : "You: Not Ready";
		string remote = remoteReady ? "[color=green]Opponent: Ready[/color]" : "Opponent: Not Ready";
		readyStatus.Text = $"{(localReady ? "You: Ready" : "You: Not Ready")}  |  {(remoteReady ? "Opponent: Ready" : "Opponent: Not Ready")}";
	}

	private void TryStartGame () {
		if (!localReady || !remoteReady || handshakeComplete) return;
		if (isHost) {
			handshakeComplete = true;
			network.Send (new NetMessage { Type = NetMessageType.GameStart, Payload = "" });
			statusLabel.Text = "Starting game!";
			CallDeferred (nameof (TransitionToGame));
		}
	}

	// ==================== CHAT ====================

	private void SendChat (string text) {
		if (string.IsNullOrWhiteSpace (text) || network == null) return;
		chatInput.Text = "";
		string sender = isHost ? "Host" : "Client";
		AddChatMessage (sender, text);
		network.Send (new NetMessage {
			Type = NetMessageType.LobbyChat,
			Payload = JsonSerializer.Serialize (new ChatPayload { Sender = sender, Text = text }),
		});
	}

	private void AddChatMessage (string sender, string text) {
		chatHistory.AppendText ($"[b]{sender}:[/b] {text}\n");
	}

	private void AddChatSystem (string text) {
		chatHistory.AppendText ($"[color=gray][i]{text}[/i][/color]\n");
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
		foreach (var addr in System.Net.Dns.GetHostAddresses (System.Net.Dns.GetHostName ()))
			if (addr.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
				return addr.ToString ();
		return "127.0.0.1";
	}
}
