using System;
using Godot;

public partial class ChessBoard : Node2D {
	public const int BoardSize = 8;
	public const int SquareSize = 34;

	public override void _Ready () {
		// Read colors from GameConfig if available, otherwise use defaults.
		Color light = new Color (0.95f, 0.84f, 0.67f);
		Color dark = new Color (0.58f, 0.48f, 0.37f);

		var config = GetNodeOrNull<GameConfig> ("/root/GameConfig");
		if (config != null) {
			light = config.LightSquareColor;
			dark = config.DarkSquareColor;
		}

		for (int i = 0; i < BoardSize; i++) {
			for (int j = 0; j < BoardSize; j++) {
				var square = new ColorRect {
					Size = new Vector2 (SquareSize, SquareSize),
					Color = ((i + j) % 2 == 0) ? light : dark,
					GlobalPosition = new Vector2 (i * SquareSize, j * SquareSize)
				};
				AddChild (square);
			}
		}
	}
}
