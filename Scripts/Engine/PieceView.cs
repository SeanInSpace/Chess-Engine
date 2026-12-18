using Godot;

// Renders a single PieceData as a sprite. Tries in order:
// 1. User-provided sprite in user://pieces/{Color}{Id}.png
// 2. Built-in sprite in res://Assets/Pieces/ChessPieces/{Color}{Id}.png
// 3. Fallback: a colored circle with the FEN character drawn on it.
public partial class PieceView : Sprite2D {
	public PieceData Data { get; private set; }

	public void Bind (PieceData data) {
		Data = data;

		// Try user sprite first.
		var userPath = $"user://pieces/{data.Color}{data.Id}.png";
		if (FileAccess.FileExists (userPath)) {
			var img = Image.LoadFromFile (ProjectSettings.GlobalizePath (userPath));
			if (img != null) {
				Texture = ImageTexture.CreateFromImage (img);
				return;
			}
		}

		// Try built-in sprite.
		var builtInPath = $"res://Assets/Pieces/ChessPieces/{data.Color}{data.Id}.png";
		if (ResourceLoader.Exists (builtInPath)) {
			Texture = ResourceLoader.Load<Texture2D> (builtInPath);
			return;
		}

		// Fallback: generate a letter-on-circle texture.
		Texture = GenerateFallbackTexture (data);
	}

	private static ImageTexture GenerateFallbackTexture (PieceData data) {
		int size = 256;
		var img = Image.CreateEmpty (size, size, false, Image.Format.Rgba8);
		var bgColor = data.Color == PieceColor.White
			? new Color (0.95f, 0.92f, 0.85f)
			: new Color (0.2f, 0.2f, 0.25f);
		var borderColor = data.Color == PieceColor.White
			? new Color (0.4f, 0.4f, 0.4f)
			: new Color (0.6f, 0.6f, 0.6f);

		float cx = size / 2f, cy = size / 2f, radius = size * 0.42f;
		for (int y = 0; y < size; y++) {
			for (int x = 0; x < size; x++) {
				float dx = x - cx, dy = y - cy;
				float dist = Mathf.Sqrt (dx * dx + dy * dy);
				if (dist <= radius - 2)
					img.SetPixel (x, y, bgColor);
				else if (dist <= radius + 2)
					img.SetPixel (x, y, borderColor);
				else
					img.SetPixel (x, y, Colors.Transparent);
			}
		}

		// Draw a letter in the center using a simple 5x7 bitmap font.
		char letter = GetFenChar (data);
		DrawLetter (img, letter, size / 2 - 20, size / 2 - 28,
			data.Color == PieceColor.White
				? new Color (0.1f, 0.1f, 0.15f)
				: new Color (0.9f, 0.9f, 0.85f));

		return ImageTexture.CreateFromImage (img);
	}

	private static char GetFenChar (PieceData data) {
		foreach (var def in PieceLibrary.AllDefinitions) {
			if (string.Equals (def.Id, data.Id, System.StringComparison.OrdinalIgnoreCase)
				&& !string.IsNullOrEmpty (def.FenChar))
				return char.ToUpper (def.FenChar[0]);
		}
		return data.Id.Length > 0 ? char.ToUpper (data.Id[0]) : '?';
	}

	// Minimal 5x7 pixel font for A-Z and 0-9. Each char is a ulong bitmask.
	private static void DrawLetter (Image img, char ch, int ox, int oy, Color color) {
		int scale = 8;
		var glyph = GetGlyph (ch);
		for (int row = 0; row < 7; row++) {
			for (int col = 0; col < 5; col++) {
				int bit = row * 5 + col;
				if ((glyph & (1UL << bit)) != 0) {
					for (int sy = 0; sy < scale; sy++)
						for (int sx = 0; sx < scale; sx++) {
							int px = ox + col * scale + sx;
							int py = oy + row * scale + sy;
							if (px >= 0 && px < img.GetWidth () && py >= 0 && py < img.GetHeight ())
								img.SetPixel (px, py, color);
						}
				}
			}
		}
	}

	private static ulong GetGlyph (char ch) {
		ch = char.ToUpper (ch);
		return ch switch {
			'A' => 0b_01110_10001_10001_11111_10001_10001_10001UL,
			'B' => 0b_11110_10001_10001_11110_10001_10001_11110UL,
			'C' => 0b_01110_10001_10000_10000_10000_10001_01110UL,
			'D' => 0b_11110_10001_10001_10001_10001_10001_11110UL,
			'E' => 0b_11111_10000_10000_11110_10000_10000_11111UL,
			'F' => 0b_11111_10000_10000_11110_10000_10000_10000UL,
			'G' => 0b_01110_10001_10000_10111_10001_10001_01110UL,
			'H' => 0b_10001_10001_10001_11111_10001_10001_10001UL,
			'I' => 0b_01110_00100_00100_00100_00100_00100_01110UL,
			'K' => 0b_10001_10010_10100_11000_10100_10010_10001UL,
			'L' => 0b_10000_10000_10000_10000_10000_10000_11111UL,
			'M' => 0b_10001_11011_10101_10101_10001_10001_10001UL,
			'N' => 0b_10001_11001_10101_10011_10001_10001_10001UL,
			'P' => 0b_11110_10001_10001_11110_10000_10000_10000UL,
			'Q' => 0b_01110_10001_10001_10001_10101_10010_01101UL,
			'R' => 0b_11110_10001_10001_11110_10100_10010_10001UL,
			'S' => 0b_01110_10001_10000_01110_00001_10001_01110UL,
			'T' => 0b_11111_00100_00100_00100_00100_00100_00100UL,
			'W' => 0b_10001_10001_10001_10101_10101_11011_10001UL,
			'X' => 0b_10001_10001_01010_00100_01010_10001_10001UL,
			'Z' => 0b_11111_00001_00010_00100_01000_10000_11111UL,
			_ =>   0b_01110_10001_10001_10001_10001_10001_01110UL,  // 'O' as default
		};
	}
}
