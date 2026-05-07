using System;
using Godot;

// Startup menu with functional content for every button.
public partial class MainMenu : Control {

	private VBoxContainer buttonColumn;
	private Label messageLabel;
	private VBoxContainer settingsPanel;
	private bool settingsVisible;
	private GameConfig config;

	// Variant selector state.
	private VariantSelectPanel variantPanel;
	private string pendingScene; // which scene to go to after variant is picked

	public override void _Ready () {
		config = GetNode<GameConfig> ("/root/GameConfig");
		BuildUI ();
	}

	private void BuildUI () {
		var bg = new ColorRect {
			Color = new Color (0.10f, 0.10f, 0.12f),
			AnchorsPreset = (int) LayoutPreset.FullRect,
		};
		AddChild (bg);

		var center = new CenterContainer {
			AnchorsPreset = (int) LayoutPreset.FullRect,
		};
		AddChild (center);

		var root = new VBoxContainer ();
		root.AddThemeConstantOverride ("separation", 16);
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

		root.AddChild (Spacer (10));

		// --- buttons ---
		buttonColumn = new VBoxContainer ();
		buttonColumn.AddThemeConstantOverride ("separation", 10);
		root.AddChild (buttonColumn);

		AddMenuButton ("Local Game", OnLocalGame);
		AddMenuButton ("Online Game", OnOnlineGame);
		AddMenuButton ("Play vs AI", OnPlayAI);
		AddMenuButton ("Piece Creation", OnPieceCreation);
		AddMenuButton ("Board Evaluator", OnBoardEvaluator);
		AddMenuButton ("Settings", OnSettings);
		AddMenuButton ("Exit", OnExit);

		// --- feedback label ---
		messageLabel = new Label {
			HorizontalAlignment = HorizontalAlignment.Center,
			CustomMinimumSize = new Vector2 (400, 20),
		};
		messageLabel.AddThemeColorOverride ("font_color", new Color (0.4f, 1f, 0.5f));
		messageLabel.AddThemeFontSizeOverride ("font_size", 14);
		root.AddChild (messageLabel);

		// --- settings panel (hidden) ---
		BuildSettingsPanel (root);
	}

	private void AddMenuButton (string text, Action callback) {
		var btn = new Button {
			Text = text,
			CustomMinimumSize = new Vector2 (300, 45),
		};
		btn.AddThemeFontSizeOverride ("font_size", 20);
		btn.Pressed += callback;
		buttonColumn.AddChild (btn);
	}

	// ==================== CALLBACKS ====================

	private void OnLocalGame () {
		config.Reset ();
		config.Mode = GameConfig.GameMode.LocalHuman;
		ShowVariantSelector ("res://Main/Main.tscn");
	}

	private void OnOnlineGame () {
		GetTree ().ChangeSceneToFile ("res://Lobby/Lobby.tscn");
	}

	private void OnPlayAI () {
		config.Reset ();
		config.Mode = GameConfig.GameMode.LocalAI;
		config.LocalColor = PieceColor.White;
		ShowVariantSelector ("res://Main/Main.tscn");
	}

	private void ShowVariantSelector (string targetScene) {
		pendingScene = targetScene;

		// Hide main buttons, show variant picker.
		buttonColumn.Visible = false;
		settingsPanel.Visible = false;
		messageLabel.Text = "";

		if (variantPanel != null) {
			variantPanel.GetParent ()?.RemoveChild (variantPanel);
			variantPanel.QueueFree ();
		}

		variantPanel = new VariantSelectPanel ();
		variantPanel.Build (config);
		variantPanel.VariantSelected += OnVariantChosen;

		// Add a Back button to return to main menu.
		var backBtn = new Button { Text = "Back", CustomMinimumSize = new Vector2 (120, 35) };
		backBtn.Pressed += () => {
			variantPanel.GetParent ()?.RemoveChild (variantPanel);
			variantPanel.QueueFree ();
			variantPanel = null;
			buttonColumn.Visible = true;
		};
		variantPanel.AddChild (backBtn);

		// Insert into the center column (parent of buttonColumn).
		buttonColumn.GetParent ().AddChild (variantPanel);
	}

	private void OnVariantChosen (string variantId) {
		config.Variant = variantId;
		GetTree ().ChangeSceneToFile (pendingScene);
	}

	private void OnPieceCreation () {
		GetTree ().ChangeSceneToFile ("res://PieceCreation/PieceCreation.tscn");
	}

	private void OnBoardEvaluator () {
		GetTree ().ChangeSceneToFile ("res://BoardEvaluator/BoardEvaluator.tscn");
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
		settingsPanel.AddThemeConstantOverride ("separation", 10);

		var header = new Label {
			Text = "Settings",
			HorizontalAlignment = HorizontalAlignment.Center,
		};
		header.AddThemeFontSizeOverride ("font_size", 22);
		header.AddThemeColorOverride ("font_color", Colors.White);
		settingsPanel.AddChild (header);
		settingsPanel.AddChild (new HSeparator ());

		// --- Show legal moves ---
		var hintsCheck = new CheckBox {
			Text = "Show legal-move highlights",
			ButtonPressed = config.ShowLegalMoves,
		};
		hintsCheck.Toggled += on => config.ShowLegalMoves = on;
		settingsPanel.AddChild (hintsCheck);

		// --- Auto-flip board ---
		var flipCheck = new CheckBox {
			Text = "Auto-flip board per turn (local games)",
			ButtonPressed = config.AutoFlipBoard,
		};
		flipCheck.Toggled += on => config.AutoFlipBoard = on;
		settingsPanel.AddChild (flipCheck);

		// --- Board colors ---
		settingsPanel.AddChild (Spacer (5));
		var colorHeader = new Label { Text = "Board Colors" };
		colorHeader.AddThemeColorOverride ("font_color", new Color (0.8f, 0.8f, 0.8f));
		settingsPanel.AddChild (colorHeader);

		var lightRow = new HBoxContainer ();
		lightRow.AddChild (new Label { Text = "Light squares:" });
		var lightPicker = new ColorPickerButton {
			Color = config.LightSquareColor,
			CustomMinimumSize = new Vector2 (60, 30),
		};
		lightPicker.ColorChanged += c => config.LightSquareColor = c;
		lightRow.AddChild (lightPicker);
		settingsPanel.AddChild (lightRow);

		var darkRow = new HBoxContainer ();
		darkRow.AddChild (new Label { Text = "Dark squares: " });
		var darkPicker = new ColorPickerButton {
			Color = config.DarkSquareColor,
			CustomMinimumSize = new Vector2 (60, 30),
		};
		darkPicker.ColorChanged += c => config.DarkSquareColor = c;
		darkRow.AddChild (darkPicker);
		settingsPanel.AddChild (darkRow);

		var resetBtn = new Button { Text = "Reset to Defaults", CustomMinimumSize = new Vector2 (200, 30) };
		resetBtn.Pressed += () => {
			config.ShowLegalMoves = true;
			config.AutoFlipBoard = false;
			config.LightSquareColor = new Color (0.95f, 0.84f, 0.67f);
			config.DarkSquareColor = new Color (0.58f, 0.48f, 0.37f);
			// Rebuild to refresh UI
			settingsPanel.GetParent ().RemoveChild (settingsPanel);
			settingsPanel.QueueFree ();
			BuildSettingsPanel ((VBoxContainer) parent);
			settingsPanel.Visible = true;
			messageLabel.Text = "Settings reset to defaults.";
		};
		settingsPanel.AddChild (Spacer (5));
		settingsPanel.AddChild (resetBtn);

		parent.AddChild (settingsPanel);
	}

	private static Control Spacer (float height) {
		return new Control { CustomMinimumSize = new Vector2 (0, height) };
	}
}
