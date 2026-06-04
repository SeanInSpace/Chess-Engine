using System.Collections.Generic;
using Godot;

// Unified 8×8 board renderer Control. Replaces three independent grid
// implementations (ChessBoard, BoardEvaluatorUI.BuildBoardGrid,
// PieceCreator.BuildPreviewGrid) so future UI work has one place to change.
//
// Usage:
//   var renderer = new BoardRenderer();
//   AddChild(renderer);
//   renderer.SetPiece(new Vector2I(0, 0), kingPiece);
//   renderer.HighlightSquare(new Vector2I(3, 3), new Color(0, 1, 0, 0.4f));
//   renderer.SquareClicked += (sq, btn) => GD.Print($"Clicked {sq}");
//
// Set ReadOnly = true to disable input signals (for static thumbnails).
public partial class BoardRenderer : Control {

	[Export] public int CellSize { get; set; } = 40;
	[Export] public bool ReadOnly { get; set; } = false;
	[Export] public bool ShowCoordinates { get; set; } = false;

	private Color lightColor = new (0.95f, 0.84f, 0.67f);
	private Color darkColor = new (0.58f, 0.48f, 0.37f);

	private readonly Panel[] cells = new Panel[64];
	private readonly TextureRect[] sprites = new TextureRect[64];
	private readonly ColorRect[] highlights = new ColorRect[64];
	private readonly Dictionary<int, PieceData> piecesByIndex = new ();

	[Signal] public delegate void SquareClickedEventHandler (Vector2I square, int button);
	[Signal] public delegate void SquareHoveredEventHandler (Vector2I square);
	[Signal] public delegate void DragEndedEventHandler (Vector2I from, Vector2I to);

	private int dragFromIndex = -1;

	public override void _Ready () {
		// Read theme colors from GameConfig if available.
		var config = GetNodeOrNull<GameConfig> ("/root/GameConfig");
		if (config != null) {
			lightColor = config.LightSquareColor;
			darkColor = config.DarkSquareColor;
		}

		BuildGrid ();
	}

	// ==================== GRID CONSTRUCTION ====================

	private void BuildGrid () {
		var grid = new GridContainer { Columns = 8 };
		grid.AddThemeConstantOverride ("h_separation", 0);
		grid.AddThemeConstantOverride ("v_separation", 0);
		grid.AnchorsPreset = (int) LayoutPreset.FullRect;
		AddChild (grid);

		// Build top-down (rank 7 = visual row 0, rank 0 = visual row 7).
		for (int rank = 7; rank >= 0; rank--) {
			for (int file = 0; file < 8; file++) {
				int idx = rank * 8 + file;
				var panel = new Panel {
					CustomMinimumSize = new Vector2 (CellSize, CellSize),
					SizeFlagsHorizontal = SizeFlags.ExpandFill,
					SizeFlagsVertical = SizeFlags.ExpandFill,
				};
				var bg = ((file + rank) % 2 == 0) ? darkColor : lightColor;
				var style = new StyleBoxFlat { BgColor = bg };
				panel.AddThemeStyleboxOverride ("panel", style);

				// Highlight overlay (alpha tint).
				var hl = new ColorRect {
					Color = Colors.Transparent,
					MouseFilter = MouseFilterEnum.Ignore,
					AnchorsPreset = (int) LayoutPreset.FullRect,
				};
				panel.AddChild (hl);

				// Sprite layer.
				var sprite = new TextureRect {
					ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
					StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
					MouseFilter = MouseFilterEnum.Ignore,
					AnchorsPreset = (int) LayoutPreset.FullRect,
				};
				panel.AddChild (sprite);

				if (!ReadOnly) {
					int capturedIdx = idx;
					panel.GuiInput += ev => OnCellInput (ev, capturedIdx);
				}

				grid.AddChild (panel);
				cells[idx] = panel;
				highlights[idx] = hl;
				sprites[idx] = sprite;
			}
		}
	}

	// ==================== PUBLIC API ====================

	public void SetPiece (Vector2I square, PieceData piece) {
		int idx = IndexOf (square);
		if (idx < 0) return;
		piecesByIndex[idx] = piece;
		var path = $"res://Assets/Pieces/ChessPieces/{piece.Color}{piece.Id}.png";
		if (ResourceLoader.Exists (path))
			sprites[idx].Texture = ResourceLoader.Load<Texture2D> (path);
		else
			sprites[idx].Texture = null;
	}

	public void ClearPiece (Vector2I square) {
		int idx = IndexOf (square);
		if (idx < 0) return;
		piecesByIndex.Remove (idx);
		sprites[idx].Texture = null;
	}

	public void ClearAllPieces () {
		piecesByIndex.Clear ();
		for (int i = 0; i < 64; i++) sprites[i].Texture = null;
	}

	public void HighlightSquare (Vector2I square, Color tint) {
		int idx = IndexOf (square);
		if (idx >= 0) highlights[idx].Color = tint;
	}

	public void ClearHighlights () {
		for (int i = 0; i < 64; i++) highlights[i].Color = Colors.Transparent;
	}

	// Highlight every square in a MovementProfile from the given origin.
	// Quiet = green, Capture = red, Both = yellow. Origin = blue.
	public void ApplyMovementProfile (MovementProfile profile, Vector2I origin) {
		ClearHighlights ();
		HighlightSquare (origin, new Color (0.2f, 0.5f, 0.9f, 0.45f));
		foreach (var kv in profile.Offsets) {
			var sq = origin + new Vector2I (kv.Key.Item1, kv.Key.Item2);
			if (sq.X < 0 || sq.X > 7 || sq.Y < 0 || sq.Y > 7) continue;
			Color tint = kv.Value switch {
				ReachType.Quiet => new Color (0.25f, 0.80f, 0.30f, 0.45f),
				ReachType.Capture => new Color (0.85f, 0.25f, 0.25f, 0.45f),
				ReachType.Both => new Color (0.95f, 0.85f, 0.25f, 0.45f),
				_ => Colors.Transparent,
			};
			HighlightSquare (sq, tint);
		}
	}

	// Load every piece from a BoardState in one shot.
	public void SyncFromBoard (BoardState board) {
		ClearAllPieces ();
		foreach (var piece in board.AllPieces ())
			SetPiece (new Vector2I (piece.Position.X, piece.Position.Y), piece);
	}

	// ==================== INPUT ====================

	private void OnCellInput (InputEvent ev, int idx) {
		if (ReadOnly) return;
		var square = SquareOf (idx);

		if (ev is InputEventMouseButton mb) {
			if (mb.Pressed) {
				EmitSignal (SignalName.SquareClicked, square, (int) mb.ButtonIndex);
				if (mb.ButtonIndex == MouseButton.Left && piecesByIndex.ContainsKey (idx))
					dragFromIndex = idx;
			} else if (mb.ButtonIndex == MouseButton.Left && dragFromIndex >= 0) {
				EmitSignal (SignalName.DragEnded, SquareOf (dragFromIndex), square);
				dragFromIndex = -1;
			}
		}
		if (ev is InputEventMouseMotion) {
			EmitSignal (SignalName.SquareHovered, square);
		}
	}

	private static int IndexOf (Vector2I sq) {
		if (sq.X < 0 || sq.X > 7 || sq.Y < 0 || sq.Y > 7) return -1;
		return sq.Y * 8 + sq.X;
	}

	private static Vector2I SquareOf (int idx) =>
		new (idx % 8, idx / 8);
}
