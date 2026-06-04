using System;
using Godot;

// Variant selection overlay. Shown after clicking Local Game / Play vs AI.
// Selecting a variant sets GameConfig.Variant and transitions to the game scene.
// For Chaos Chess, extra config fields (interval + timer) appear.
public partial class VariantSelectPanel : VBoxContainer {

	public event Action<string> VariantSelected;

	private GameConfig config;
	private HBoxContainer chaosOptions;

	public void Build (GameConfig cfg) {
		config = cfg;
		AddThemeConstantOverride ("separation", 8);

		var header = new Label { Text = "Select Game Mode", HorizontalAlignment = HorizontalAlignment.Center };
		header.AddThemeFontSizeOverride ("font_size", 24);
		header.AddThemeColorOverride ("font_color", Colors.White);
		AddChild (header);
		AddChild (new HSeparator ());

		var variants = new (string id, string label, string desc)[] {
			("Standard", "Standard Chess", "Classic chess rules"),
			("Horde", "Horde", "White has 36 pawns, no king. Capture them all!"),
			("KingOfTheHill", "King of the Hill", "Move your king to the center to win"),
			("ThreeCheck", "Three-Check", "Give check 3 times to win"),
			("Antichess", "Antichess", "Must capture. Win by losing all pieces"),
			("RacingKings", "Racing Kings", "Race your king to rank 8. No checks allowed"),
			("Atomic", "Atomic Chess", "Captures cause explosions!"),
			("Crazyhouse", "Crazyhouse", "Drop captured pieces back onto the board"),
			("DuckChess", "Duck Chess", "Place a blocking duck after each move"),
			("ChaosChess", "Chaos Chess", "Players impose zany rules on each other"),
			("FogOfWar", "Fog of War", "Only see squares your pieces can reach; kings can be captured"),
		};

		var grid = new GridContainer { Columns = 1 };
		grid.AddThemeConstantOverride ("v_separation", 4);

		foreach (var (id, label, desc) in variants) {
			var row = new HBoxContainer ();

			var btn = new Button {
				Text = label,
				CustomMinimumSize = new Vector2 (200, 35),
			};
			btn.AddThemeFontSizeOverride ("font_size", 16);
			var capturedId = id;
			btn.Pressed += () => OnVariantPicked (capturedId);
			row.AddChild (btn);

			var descLabel = new Label {
				Text = $"  {desc}",
				VerticalAlignment = VerticalAlignment.Center,
			};
			descLabel.AddThemeColorOverride ("font_color", new Color (0.7f, 0.7f, 0.7f));
			descLabel.AddThemeFontSizeOverride ("font_size", 13);
			row.AddChild (descLabel);

			grid.AddChild (row);
		}
		AddChild (grid);

		// Chaos Chess extra options (hidden until Chaos is selected).
		AddChild (new HSeparator ());
		chaosOptions = new HBoxContainer { Visible = false };
		chaosOptions.AddChild (MakeLabel ("Turns between rules:"));
		var intervalSpin = new SpinBox { MinValue = 2, MaxValue = 20, Value = config.ChaosInterval,
			CustomMinimumSize = new Vector2 (80, 0) };
		intervalSpin.ValueChanged += v => config.ChaosInterval = (int) v;
		chaosOptions.AddChild (intervalSpin);
		chaosOptions.AddChild (MakeLabel ("  Timer length:"));
		var timerSpin = new SpinBox { MinValue = 1, MaxValue = 30, Value = config.ChaosTimerLength,
			CustomMinimumSize = new Vector2 (80, 0) };
		timerSpin.ValueChanged += v => config.ChaosTimerLength = (int) v;
		chaosOptions.AddChild (timerSpin);
		AddChild (chaosOptions);
	}

	private void OnVariantPicked (string id) {
		config.Variant = id;
		chaosOptions.Visible = id == "ChaosChess";
		if (id != "ChaosChess") {
			VariantSelected?.Invoke (id);
		}
		// For Chaos Chess, the user adjusts options then we need a confirm button.
		// Add one dynamically if not already present.
		if (id == "ChaosChess" && !chaosOptions.Visible) return;
		if (id == "ChaosChess") {
			// Remove old confirm if exists, add fresh.
			var existing = chaosOptions.GetNodeOrNull<Button> ("ConfirmChaos");
			if (existing == null) {
				var confirm = new Button { Text = "Start Chaos!", Name = "ConfirmChaos",
					CustomMinimumSize = new Vector2 (120, 30) };
				confirm.Pressed += () => VariantSelected?.Invoke ("ChaosChess");
				chaosOptions.AddChild (confirm);
			}
		}
	}

	private static Label MakeLabel (string text) => new Label { Text = text };
}
