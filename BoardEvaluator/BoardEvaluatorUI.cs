using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class BoardEvaluatorUI : Control {

	private LineEdit fenInput;
	private Label whiteEvalLabel;
	private Label blackEvalLabel;
	private Label statusLabel;
	private RichTextLabel materialLabel;
	private Label bestMoveLabel;
	private GridContainer boardGrid;
	private HBoxContainer paletteRow;
	private OptionButton sideDropdown;

	private BoardState board;
	private readonly Button[] squares = new Button[64];

	// Palette state: which piece type + color is selected for placement.
	private string selectedPieceId;
	private PieceColor selectedPieceColor;
	private bool eraserMode;

	// Drag state.
	private int dragFromIndex = -1;
	private TextureRect dragGhost;

	private Color lightColor = new Color (0.85f, 0.75f, 0.58f);
	private Color darkColor = new Color (0.55f, 0.44f, 0.34f);
	private Color highlightColor = new Color (0.4f, 0.7f, 0.9f, 0.5f);

	public override void _Ready () {
		if (!PieceLibrary.IsInitialized) PieceLibrary.Initialize ();
		Rules.Variant = null;

		var config = GetNodeOrNull<GameConfig> ("/root/GameConfig");
		if (config != null) {
			lightColor = config.LightSquareColor;
			darkColor = config.DarkSquareColor;
		}

		fenInput = GetNode<LineEdit> ("%FenInput");
		whiteEvalLabel = GetNode<Label> ("%WhiteEvalLabel");
		blackEvalLabel = GetNode<Label> ("%BlackEvalLabel");
		statusLabel = GetNode<Label> ("%StatusLabel");
		materialLabel = GetNode<RichTextLabel> ("%MaterialLabel");
		bestMoveLabel = GetNode<Label> ("%BestMoveLabel");
		boardGrid = GetNode<GridContainer> ("%BoardGrid");
		paletteRow = GetNode<HBoxContainer> ("%PaletteRow");
		sideDropdown = GetNode<OptionButton> ("%SideDropdown");

		GetNode<Button> ("%BackButton").Pressed += () =>
			GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
		GetNode<Button> ("%LoadButton").Pressed += OnLoad;
		GetNode<Button> ("%AnalyzeButton").Pressed += OnAnalyze;
		GetNode<Button> ("%VsHumanBtn").Pressed += () => StartGame (GameConfig.GameMode.LocalHuman);
		GetNode<Button> ("%VsAIBtn").Pressed += () => StartGame (GameConfig.GameMode.LocalAI);

		sideDropdown.AddItem ("White", 0);
		sideDropdown.AddItem ("Black", 1);
		sideDropdown.ItemSelected += idx => {
			if (board != null) {
				board.SideToMove = idx == 0 ? PieceColor.White : PieceColor.Black;
				SyncFenFromBoard ();
			}
		};

		BuildBoardGrid ();
		BuildPalette ();
		OnLoad ();
	}

	// ==================== BOARD GRID ====================

	private void BuildBoardGrid () {
		boardGrid.AddThemeConstantOverride ("h_separation", 0);
		boardGrid.AddThemeConstantOverride ("v_separation", 0);

		for (int rank = 7; rank >= 0; rank--) {
			for (int file = 0; file < 8; file++) {
				int idx = rank * 8 + file;
				var btn = new Button {
					CustomMinimumSize = new Vector2 (40, 40),
					SizeFlagsHorizontal = SizeFlags.ExpandFill,
					SizeFlagsVertical = SizeFlags.ExpandFill,
					ExpandIcon = true,
					IconAlignment = HorizontalAlignment.Center,
					Flat = false,
					FocusMode = FocusModeEnum.None,
				};
				// Theme overrides shrink the icon below the full button area
				// so pieces don't touch their square edges.
				btn.AddThemeConstantOverride ("icon_max_width", 32);

				var bgColor = ((file + rank) % 2 == 0) ? darkColor : lightColor;
				// The button keeps its own reference to each style, so release
				// ours here. Otherwise all 192 are left to the garbage
				// collector, which can crash the game while it is closing.
				using var normalStyle = new StyleBoxFlat {
					BgColor = bgColor,
					CornerRadiusTopLeft = 0, CornerRadiusTopRight = 0,
					CornerRadiusBottomLeft = 0, CornerRadiusBottomRight = 0,
				};
				using var hoverStyle = new StyleBoxFlat {
					BgColor = new Color (bgColor.R + 0.05f, bgColor.G + 0.05f, bgColor.B + 0.05f),
				};
				using var pressedStyle = new StyleBoxFlat {
					BgColor = new Color (bgColor.R - 0.05f, bgColor.G - 0.05f, bgColor.B - 0.05f),
				};
				btn.AddThemeStyleboxOverride ("normal", normalStyle);
				btn.AddThemeStyleboxOverride ("hover", hoverStyle);
				btn.AddThemeStyleboxOverride ("pressed", pressedStyle);
				btn.AddThemeStyleboxOverride ("focus", normalStyle);
				btn.AddThemeStyleboxOverride ("disabled", normalStyle);

				int capturedIdx = idx;
				btn.GuiInput += ev => OnSquareInput (ev, capturedIdx);

				boardGrid.AddChild (btn);
				squares[idx] = btn;
			}
		}
	}

	// ==================== PALETTE ====================

	private void BuildPalette () {
		var pieces = new[] { "King", "Queen", "Rook", "Bishop", "Knight", "Pawn" };

		foreach (var color in new[] { PieceColor.White, PieceColor.Black }) {
			foreach (var id in pieces) {
				var btn = new Button {
					CustomMinimumSize = new Vector2 (30, 30),
					SizeFlagsHorizontal = SizeFlags.ExpandFill,
					TooltipText = $"{color} {id}",
				};
				var texPath = $"res://Assets/Pieces/ChessPieces/{color}{id}.png";
				if (ResourceLoader.Exists (texPath)) {
					var icon = ResourceLoader.Load<Texture2D> (texPath);
					btn.Icon = icon;
					btn.ExpandIcon = true;
				} else {
					btn.Text = id[0].ToString ();
				}

				var capturedId = id;
				var capturedColor = color;
				btn.Pressed += () => {
					selectedPieceId = capturedId;
					selectedPieceColor = capturedColor;
					eraserMode = false;
				};
				paletteRow.AddChild (btn);
			}
			if (color == PieceColor.White) {
				var sep = new VSeparator ();
				paletteRow.AddChild (sep);
			}
		}

		paletteRow.AddChild (new VSeparator ());

		var eraserBtn = new Button { Text = "X", TooltipText = "Eraser", CustomMinimumSize = new Vector2 (30, 30) };
		eraserBtn.Pressed += () => { eraserMode = true; selectedPieceId = null; };
		paletteRow.AddChild (eraserBtn);

		var clearBtn = new Button { Text = "Clear", TooltipText = "Clear board", CustomMinimumSize = new Vector2 (50, 30) };
		clearBtn.Pressed += () => {
			board = new BoardState ();
			RefreshBoard ();
			SyncFenFromBoard ();
		};
		paletteRow.AddChild (clearBtn);

		var resetBtn = new Button { Text = "Reset", TooltipText = "Starting position", CustomMinimumSize = new Vector2 (50, 30) };
		resetBtn.Pressed += () => {
			fenInput.Text = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
			OnLoad ();
		};
		paletteRow.AddChild (resetBtn);
	}

	// ==================== SQUARE INPUT ====================

	private void OnSquareInput (InputEvent ev, int idx) {
		int file = idx % 8;
		int rank = idx / 8;
		var pos = new Position (file, rank);

		if (ev is InputEventMouseButton mb && mb.Pressed) {
			if (mb.ButtonIndex == MouseButton.Right) {
				// Right-click removes piece.
				board.SetPiece (pos, null);
				RefreshBoard ();
				SyncFenFromBoard ();
				return;
			}

			if (mb.ButtonIndex == MouseButton.Left) {
				var existing = board.GetPiece (pos);
				if (existing != null && !eraserMode && selectedPieceId == null) {
					// Start drag.
					dragFromIndex = idx;
					return;
				}

				// Place or erase.
				if (eraserMode) {
					board.SetPiece (pos, null);
				} else if (selectedPieceId != null) {
					var piece = PieceLibrary.Instantiate (selectedPieceId, selectedPieceColor, pos);
					board.SetPiece (pos, piece);
				}
				RefreshBoard ();
				SyncFenFromBoard ();
			}
		}

		if (ev is InputEventMouseButton mbUp && !mbUp.Pressed && mbUp.ButtonIndex == MouseButton.Left) {
			if (dragFromIndex >= 0) {
				int fromFile = dragFromIndex % 8;
				int fromRank = dragFromIndex / 8;
				var fromPos = new Position (fromFile, fromRank);

				// Godot's GuiInput captures release events on the SAME Control
				// that received the press — so `idx` here is always the source
				// square, never the drop target. Use global mouse position to
				// find the actual destination square the user released on.
				var dropIdx = FindSquareUnderMouse ();
				if (dropIdx >= 0 && dropIdx != dragFromIndex) {
					int toFile = dropIdx % 8;
					int toRank = dropIdx / 8;
					var dropPos = new Position (toFile, toRank);
					var piece = board.GetPiece (fromPos);
					if (piece != null) {
						board.SetPiece (fromPos, null);
						board.SetPiece (dropPos, null);
						var moved = PieceLibrary.Instantiate (piece.Id, piece.Color, dropPos);
						board.SetPiece (dropPos, moved);
					}
				}

				dragFromIndex = -1;
				RemoveDragGhost ();
				RefreshBoard ();
				SyncFenFromBoard ();
			}
		}

		if (ev is InputEventMouseMotion && dragFromIndex >= 0) {
			UpdateDragGhost (((InputEventMouseMotion) ev).GlobalPosition);
		}
	}

	private void UpdateDragGhost (Vector2 globalPos) {
		if (dragGhost == null) {
			int fromFile = dragFromIndex % 8;
			int fromRank = dragFromIndex / 8;
			var piece = board.GetPiece (new Position (fromFile, fromRank));
			if (piece == null) return;

			dragGhost = new TextureRect {
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				Size = new Vector2 (40, 40),
				MouseFilter = MouseFilterEnum.Ignore,
				ZIndex = 10,
			};
			var texPath = $"res://Assets/Pieces/ChessPieces/{piece.Color}{piece.Id}.png";
			if (ResourceLoader.Exists (texPath))
				dragGhost.Texture = ResourceLoader.Load<Texture2D> (texPath);
			AddChild (dragGhost);
		}
		dragGhost.GlobalPosition = globalPos - new Vector2 (20, 20);
	}

	private void RemoveDragGhost () {
		if (dragGhost != null) {
			RemoveChild (dragGhost);
			dragGhost.QueueFree ();
			dragGhost = null;
		}
	}

	// Returns the board-grid index (0..63) the global mouse is currently
	// over, or -1 if not over any square. Used by drag-release to find
	// the real drop target (GuiInput captures release on the source).
	private int FindSquareUnderMouse () {
		var globalMouse = GetGlobalMousePosition ();
		for (int i = 0; i < squares.Length; i++) {
			if (squares[i] == null) continue;
			var rect = squares[i].GetGlobalRect ();
			if (rect.HasPoint (globalMouse)) return i;
		}
		return -1;
	}

	// ==================== BOARD SYNC ====================

	private void OnLoad () {
		var fen = fenInput.Text.Trim ();
		if (string.IsNullOrEmpty (fen)) return;

		try {
			board = Fen.Parse (fen);
		} catch (Exception e) {
			statusLabel.Text = $"FEN error: {e.Message}";
			return;
		}

		sideDropdown.Selected = board.SideToMove == PieceColor.White ? 0 : 1;
		RefreshBoard ();
		UpdateEvaluation ();
		bestMoveLabel.Text = "—";
	}

	private void RefreshBoard () {
		for (int rank = 7; rank >= 0; rank--) {
			for (int file = 0; file < 8; file++) {
				int idx = rank * 8 + file;
				var piece = board?.GetPiece (file, rank);
				if (piece != null) {
					var texPath = $"res://Assets/Pieces/ChessPieces/{piece.Color}{piece.Id}.png";
					squares[idx].Icon = ResourceLoader.Exists (texPath)
						? ResourceLoader.Load<Texture2D> (texPath)
						: null;
				} else {
					squares[idx].Icon = null;
				}
			}
		}
	}

	private void SyncFenFromBoard () {
		if (board == null) return;
		fenInput.Text = FenExport.ToFen (board);
		UpdateEvaluation ();
	}

	// ==================== EVALUATION ====================

	private void UpdateEvaluation () {
		if (board == null) return;

		int whiteEval = Evaluator.Evaluate (board, PieceColor.White);
		int blackEval = Evaluator.Evaluate (board, PieceColor.Black);
		whiteEvalLabel.Text = $"White: {FormatEval (whiteEval)}";
		blackEvalLabel.Text = $"Black: {FormatEval (blackEval)}";

		var status = Rules.Status (board);
		statusLabel.Text = $"Status: {status}  |  {board.SideToMove} to move";

		UpdateMaterial ();
	}

	private void UpdateMaterial () {
		var whitePieces = new Dictionary<string, int> ();
		var blackPieces = new Dictionary<string, int> ();
		int whiteMat = 0, blackMat = 0;

		foreach (var piece in board.AllPieces ()) {
			var dict = piece.Color == PieceColor.White ? whitePieces : blackPieces;
			dict.TryGetValue (piece.Id, out int c);
			dict[piece.Id] = c + 1;
			if (piece.Color == PieceColor.White) whiteMat += piece.Value;
			else blackMat += piece.Value;
		}

		var text = $"[b]White[/b] ({whiteMat / 100f:F1}): ";
		text += string.Join (", ", whitePieces.Select (kv => $"{kv.Value}x {kv.Key}"));
		text += $"\n[b]Black[/b] ({blackMat / 100f:F1}): ";
		text += string.Join (", ", blackPieces.Select (kv => $"{kv.Value}x {kv.Key}"));
		int diff = whiteMat - blackMat;
		if (diff != 0)
			text += $"\n[b]Advantage:[/b] {(diff > 0 ? "White" : "Black")} +{Math.Abs (diff) / 100f:F1}";
		materialLabel.Text = text;
	}

	private void OnAnalyze () {
		if (board == null) return;
		bestMoveLabel.Text = "Thinking...";
		var (move, score) = Search.FindBest (board, board.SideToMove, 3);
		if (move == null) { bestMoveLabel.Text = "No legal moves."; return; }
		bestMoveLabel.Text = $"{SquareToAlg (move.From)}{SquareToAlg (move.To)}  ({FormatEval (score)})";
	}

	private void StartGame (GameConfig.GameMode mode) {
		var fen = fenInput.Text.Trim ();
		if (string.IsNullOrEmpty (fen)) return;
		var config = GetNode<GameConfig> ("/root/GameConfig");
		config.Reset ();
		config.Mode = mode;
		config.StartingFen = fen;
		config.LocalColor = PieceColor.White;
		config.Variant = "Standard";
		GetTree ().ChangeSceneToFile ("res://Main/Main.tscn");
	}

	private static string FormatEval (int cp) {
		float p = cp / 100f;
		return $"{(p >= 0 ? "+" : "")}{p:F2}";
	}

	private static string SquareToAlg (Position pos) =>
		$"{(char) ('a' + pos.X)}{pos.Y + 1}";
}
