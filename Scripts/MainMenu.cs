using System;
using Godot;

public partial class MainMenu : Control {

	private VBoxContainer buttonColumn;
	private Label messageLabel;
	private GameConfig config;

	private VariantSelectPanel variantPanel;
	private string pendingScene;

	public override void _Ready () {
		config = GetNode<GameConfig> ("/root/GameConfig");

		buttonColumn = GetNode<VBoxContainer> ("%ButtonColumn");
		messageLabel = GetNode<Label> ("%MessageLabel");

		GetNode<Button> ("%LocalGameBtn").Pressed += OnLocalGame;
		GetNode<Button> ("%OnlineGameBtn").Pressed += OnOnlineGame;
		GetNode<Button> ("%PlayAIBtn").Pressed += OnPlayAI;
		GetNode<Button> ("%PieceCreationBtn").Pressed += OnPieceCreation;
		GetNode<Button> ("%BoardEvalBtn").Pressed += OnBoardEvaluator;
		GetNode<Button> ("%SettingsBtn").Pressed += OnSettings;
		GetNode<Button> ("%ExitBtn").Pressed += OnExit;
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

		buttonColumn.Visible = false;
		messageLabel.Text = "";

		if (variantPanel != null) {
			variantPanel.GetParent ()?.RemoveChild (variantPanel);
			variantPanel.QueueFree ();
		}

		variantPanel = new VariantSelectPanel ();
		variantPanel.Build (config);
		variantPanel.VariantSelected += OnVariantChosen;

		var backBtn = new Button { Text = "Back", CustomMinimumSize = new Vector2 (120, 35) };
		backBtn.Pressed += () => {
			variantPanel.GetParent ()?.RemoveChild (variantPanel);
			variantPanel.QueueFree ();
			variantPanel = null;
			buttonColumn.Visible = true;
		};
		variantPanel.AddChild (backBtn);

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
		GetTree ().ChangeSceneToFile ("res://Settings/Settings.tscn");
	}

	private void OnExit () {
		GetTree ().Quit ();
	}
}
