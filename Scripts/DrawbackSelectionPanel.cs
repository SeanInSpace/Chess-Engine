using System;
using System.Collections.Generic;
using Godot;

// Compact drawback selection UI for the side panel. Shows 3 options
// as stacked cards with a countdown timer. Auto-picks randomly if
// the timer expires.
public partial class DrawbackSelectionPanel : VBoxContainer {

	public event Action<Drawback> DrawbackChosen;

	private Label timerLabel;
	private double timeRemaining;
	private List<Drawback> options;
	private readonly Random rng = new ();

	public void Build (List<Drawback> drawbackOptions, double timerSeconds = 15.0,
			PieceColor? chooser = null) {
		options = drawbackOptions;
		timeRemaining = timerSeconds;

		AddThemeConstantOverride ("separation", 4);

		var headerText = chooser.HasValue
			? $"{chooser.Value} chooses a Rule!"
			: "Choose a Rule!";
		var header = new Label {
			Text = headerText,
			HorizontalAlignment = HorizontalAlignment.Center,
		};
		header.AddThemeFontSizeOverride ("font_size", 15);
		var headerColor = chooser == PieceColor.Black
			? new Color (0.9f, 0.7f, 1f)
			: new Color (1f, 0.85f, 0.3f);
		header.AddThemeColorOverride ("font_color", headerColor);
		AddChild (header);

		if (chooser.HasValue) {
			var subtext = new Label {
				Text = "(Applies to BOTH players)",
				HorizontalAlignment = HorizontalAlignment.Center,
			};
			subtext.AddThemeFontSizeOverride ("font_size", 11);
			subtext.AddThemeColorOverride ("font_color", new Color (0.65f, 0.65f, 0.65f));
			AddChild (subtext);
		}

		timerLabel = new Label {
			HorizontalAlignment = HorizontalAlignment.Center,
		};
		timerLabel.AddThemeFontSizeOverride ("font_size", 13);
		timerLabel.AddThemeColorOverride ("font_color", new Color (0.9f, 0.4f, 0.4f));
		UpdateTimerText ();
		AddChild (timerLabel);

		foreach (var drawback in drawbackOptions) {
			var card = new PanelContainer ();
			var style = new StyleBoxFlat {
				BgColor = new Color (0.18f, 0.18f, 0.22f),
				CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4,
				CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
				ContentMarginLeft = 6, ContentMarginRight = 6,
				ContentMarginTop = 4, ContentMarginBottom = 4,
			};
			card.AddThemeStyleboxOverride ("panel", style);

			var content = new VBoxContainer ();
			content.AddThemeConstantOverride ("separation", 2);

			var btn = new Button { Text = drawback.Name };
			btn.AddThemeFontSizeOverride ("font_size", 13);
			var captured = drawback;
			btn.Pressed += () => DrawbackChosen?.Invoke (captured);
			content.AddChild (btn);

			string duration = drawback.IsPermanent ? "permanent"
				: drawback.RemainingTurns == 0 ? "instant"
				: $"{drawback.RemainingTurns} turns";
			var desc = new Label {
				Text = $"{drawback.Description} ({duration})",
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
			};
			desc.AddThemeColorOverride ("font_color", new Color (0.6f, 0.6f, 0.6f));
			desc.AddThemeFontSizeOverride ("font_size", 11);
			content.AddChild (desc);

			card.AddChild (content);
			AddChild (card);
		}
	}

	public override void _Process (double delta) {
		if (timeRemaining <= 0) return;
		timeRemaining -= delta;
		UpdateTimerText ();

		if (timeRemaining <= 0 && options != null && options.Count > 0) {
			var pick = options[rng.Next (options.Count)];
			DrawbackChosen?.Invoke (pick);
		}
	}

	private void UpdateTimerText () {
		int secs = Math.Max (0, (int) Math.Ceiling (timeRemaining));
		timerLabel.Text = $"Time: {secs}s";
	}
}
