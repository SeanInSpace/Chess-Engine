using System;
using Godot;

// Startup menu. The game launches here instead of dropping straight into a
// match. Navigation targets:
//   Play vs Human → Main.tscn (standard game)
//   Play vs AI    → stub (shows "coming soon"; Main.tscn with AI flag in future)
//   Piece Creation → PieceCreation.tscn
//   Settings      → in-place panel (stub for now)
//   Exit          → quit
public partial class MainMenu : Control {

	private VBoxContainer buttonColumn;
	private Label messageLabel;
	private VBoxContainer settingsPanel;
	private bool settingsVisible;

	public override void _Ready () {
		BuildUI ();
	}

	private void BuildUI () {
		// Dark background.
		var bg = new ColorRect {
			Color = new Color (0.10f, 0.10f, 0.12f),
			AnchorsPreset = (int) LayoutPreset.FullRect,
		};
		AddChild (bg);

		// Center column.
		var center = new CenterContainer {
			AnchorsPreset = (int) LayoutPreset.FullRect,
		};
		AddChild (center);

		var root = new VBoxContainer ();
		root.AddThemeConstantOverride ("separation", 20);
		center.AddChild (root);

		// --- title ---
		var title = new Label { Text = "Chess Engine", HorizontalAlignment = HorizontalAlignment.Center };
		title.AddThemeFontSizeOverride ("font_size", 48);
		title.AddThemeColorOverride ("font_color", Colors.White);
		root.AddChild (title);

		var subtitle = new Label { Text = "A data-driven chess framework", HorizontalAlignment = HorizontalAlignment.Center };
		subtitle.AddThemeFontSizeOverride ("font_size", 16);
		subtitle.AddThemeColorOverride ("font_color", new Color (0.7f, 0.7f, 0.7f));
		root.AddChild (subtitle);

		root.AddChild (Spacer (20));

		// --- buttons ---
		buttonColumn = new VBoxContainer ();
		buttonColumn.AddThemeConstantOverride ("separation", 12);
		root.AddChild (buttonColumn);

		AddMenuButton ("Local Game", OnLocalGame);
		AddMenuButton ("Online Game", OnOnlineGame);
		AddMenuButton ("Play vs AI", OnPlayAI);
		AddMenuButton ("Piece Creation", OnPieceCreation);
		AddMenuButton ("Settings", OnSettings);
		AddMenuButton ("Exit", OnExit);

		// --- feedback label (below buttons, for stubs) ---
		messageLabel = new Label {
			HorizontalAlignment = HorizontalAlignment.Center,
			CustomMinimumSize = new Vector2 (300, 30),
		};
		messageLabel.AddThemeColorOverride ("font_color", new Color (1f, 0.85f, 0.3f));
		messageLabel.AddThemeFontSizeOverride ("font_size", 14);
		root.AddChild (messageLabel);

		// --- settings panel (hidden by default) ---
		BuildSettingsPanel (root);
	}

	private void AddMenuButton (string text, Action callback) {
		var btn = new Button {
			Text = text,
			CustomMinimumSize = new Vector2 (300, 50),
		};
		btn.AddThemeFontSizeOverride ("font_size", 20);
		btn.Pressed += callback;
		buttonColumn.AddChild (btn);
	}

	// ==================== CALLBACKS ====================

	private void OnLocalGame () {
		var config = GetNode<GameConfig> ("/root/GameConfig");
		config.Reset ();
		config.Mode = GameConfig.GameMode.LocalHuman;
		GetTree ().ChangeSceneToFile ("res://Main/Main.tscn");
	}

	private void OnOnlineGame () {
		GetTree ().ChangeSceneToFile ("res://Lobby/Lobby.tscn");
	}

	private void OnPlayAI () {
		messageLabel.Text = "AI opponent is not yet implemented — coming soon!";
	}

	private void OnPieceCreation () {
		GetTree ().ChangeSceneToFile ("res://PieceCreation/PieceCreation.tscn");
	}

	private void OnSettings () {
		settingsVisible = !settingsVisible;
		settingsPanel.Visible = settingsVisible;
		messageLabel.Text = "";
	}

	private void OnExit () {
		GetTree ().Quit ();
	}

	// ==================== SETTINGS PANEL ====================

	private void BuildSettingsPanel (VBoxContainer parent) {
		settingsPanel = new VBoxContainer { Visible = false };
		settingsPanel.AddThemeConstantOverride ("separation", 8);

		var header = new Label {
			Text = "Settings",
			HorizontalAlignment = HorizontalAlignment.Center,
		};
		header.AddThemeFontSizeOverride ("font_size", 22);
		header.AddThemeColorOverride ("font_color", Colors.White);
		settingsPanel.AddChild (header);

		settingsPanel.AddChild (new HSeparator ());

		var placeholder = new Label {
			Text = "No configurable settings yet.\nBoard themes, audio, and AI difficulty\nwill appear here in future updates.",
			HorizontalAlignment = HorizontalAlignment.Center,
		};
		placeholder.AddThemeColorOverride ("font_color", new Color (0.6f, 0.6f, 0.6f));
		settingsPanel.AddChild (placeholder);

		parent.AddChild (settingsPanel);
	}

	// ==================== HELPERS ====================

	private static Control Spacer (float height) {
		return new Control { CustomMinimumSize = new Vector2 (0, height) };
	}
}
