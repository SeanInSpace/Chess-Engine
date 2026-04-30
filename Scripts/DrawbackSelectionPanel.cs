using System;
using System.Collections.Generic;
using Godot;

// UI panel shown during Chaos Chess when a player must pick a drawback
// to impose on both sides. Displays 3 random drawback options as buttons
// with descriptions. Fires DrawbackChosen when the player picks one.
public partial class DrawbackSelectionPanel : PanelContainer {

	public event Action<Drawback> DrawbackChosen;

	public void Build (List<Drawback> options) {
		Position = new Vector2 (300, 200);
		CustomMinimumSize = new Vector2 (400, 0);

		var vbox = new VBoxContainer ();
		vbox.AddThemeConstantOverride ("separation", 10);

		var header = new Label {
			Text = "Choose a Rule to Impose!",
			HorizontalAlignment = HorizontalAlignment.Center,
		};
		header.AddThemeFontSizeOverride ("font_size", 20);
		header.AddThemeColorOverride ("font_color", Colors.White);
		vbox.AddChild (header);

		var subtext = new Label {
			Text = "This rule applies to BOTH players.",
			HorizontalAlignment = HorizontalAlignment.Center,
		};
		subtext.AddThemeColorOverride ("font_color", new Color (0.8f, 0.8f, 0.3f));
		subtext.AddThemeFontSizeOverride ("font_size", 13);
		vbox.AddChild (subtext);

		vbox.AddChild (new HSeparator ());

		foreach (var drawback in options) {
			var row = new VBoxContainer ();

			var btn = new Button {
				Text = drawback.Name,
				CustomMinimumSize = new Vector2 (380, 35),
			};
			btn.AddThemeFontSizeOverride ("font_size", 16);
			var captured = drawback;
			btn.Pressed += () => DrawbackChosen?.Invoke (captured);
			row.AddChild (btn);

			var desc = new Label {
				Text = $"  {drawback.Description}" +
					   (drawback.IsPermanent ? " (permanent)" :
						drawback.RemainingTurns == 0 ? " (instant)" :
						$" ({drawback.RemainingTurns} turns)"),
			};
			desc.AddThemeColorOverride ("font_color", new Color (0.65f, 0.65f, 0.65f));
			desc.AddThemeFontSizeOverride ("font_size", 12);
			row.AddChild (desc);

			vbox.AddChild (row);
		}

		AddChild (vbox);
	}
}
