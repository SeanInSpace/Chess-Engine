using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Drives the game loop, owns the authoritative BoardState, and synchronises
// a parallel dictionary of PieceView sprites for display. Phase 7 adds UI
// polish: legal-move highlights (toggle-able), promotion dialog, status
// banner, and algebraic-notation move log.
public partial class ChessEngine : Node2D {
	// --- core state ---
	private DebugMovePieces debugMovePieces;
	private BoardState board;
	private readonly Dictionary<PieceData, PieceView> views = new ();
	private string startingFEN;
	private Position? selectedPiecePosition;
	private bool whiteAtBottom = true;

	// --- UI: highlights ---
	private bool showLegalMoves = true;
	private readonly List<ColorRect> highlightNodes = new ();

	// --- UI: promotion dialog ---
	private bool awaitingPromotion;
	private Position pendingPromotionFrom;
	private Position pendingPromotionTo;
	private PieceData pendingPromotionPawn;
	private PieceData pendingPromotionCaptured;
	private Node2D promotionContainer;
	private readonly string[] promotionOptions = { "Queen", "Rook", "Bishop", "Knight" };
	private readonly List<Vector2> promotionSpritePositions = new ();

	// --- UI: status + notation ---
	private Label statusLabel;
	private RichTextLabel notationLabel;
	private readonly List<string> moveHistory = new ();
	private int moveNumber = 1;
	private bool gameOver;

	// --- constants ---
	private const int SquareSize = 34;
	private const int PieceOffset = 17;
	private const float PieceScale = .12f;
	private const int BoardLength = 8;

	public ChessEngine () {
		startingFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
		selectedPiecePosition = null;
	}

	public override void _Ready () {
		AddChild (new ChessBoard ());
		if (!PieceLibrary.IsInitialized) PieceLibrary.Initialize ();
		board = Fen.Parse (startingFEN);
		BuildPieceViews ();

		// --- wire toggle buttons ---
		debugMovePieces = (DebugMovePieces) GetNode ("Camera2D/CanvasLayer/GridContainer/CheckButton");

		var highlightToggle = GetNode<CheckButton> ("Camera2D/CanvasLayer/GridContainer/CheckButton2");
		highlightToggle.Text = "Hints";
		highlightToggle.ButtonPressed = true;
		highlightToggle.Toggled += pressed => showLegalMoves = pressed;

		// Label the debug button too (never had text).
		debugMovePieces.Text = "Debug";

		// --- status label (top of CanvasLayer) ---
		var canvasLayer = GetNode<CanvasLayer> ("Camera2D/CanvasLayer");
		statusLabel = new Label {
			Position = new Vector2 (20, 10),
		};
		statusLabel.AddThemeColorOverride ("font_color", Colors.White);
		statusLabel.AddThemeFontSizeOverride ("font_size", 20);
		canvasLayer.AddChild (statusLabel);

		// --- menu button ---
		var menuBtn = new Button {
			Text = "Menu",
			Position = new Vector2 (1078, 130),
		};
		menuBtn.Pressed += () => GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
		canvasLayer.AddChild (menuBtn);

		// --- notation panel (right side) ---
		var notationScroll = new ScrollContainer {
			Position = new Vector2 (1078, 160),
			Size = new Vector2 (200, 400),
		};
		notationLabel = new RichTextLabel {
			BbcodeEnabled = true,
			FitContent = true,
			CustomMinimumSize = new Vector2 (190, 0),
			ScrollFollowing = true,
		};
		notationLabel.AddThemeFontSizeOverride ("normal_font_size", 14);
		notationScroll.AddChild (notationLabel);
		canvasLayer.AddChild (notationScroll);

		UpdateStatusLabel ();
	}

	public override void _Input (InputEvent @event) {
		if (@event is InputEventMouseButton click && click.Pressed && click.ButtonIndex == MouseButton.Left) {
			HandleMouseClick ();
		}
		if (@event.IsActionPressed ("flipBoard")) {
			FlipBoard ();
		}
	}

	// ====================== CLICK HANDLING ======================

	private void HandleMouseClick () {
		if (gameOver) return;

		// --- promotion dialog intercept ---
		if (awaitingPromotion) {
			HandlePromotionClick ();
			return;
		}

		Vector2I clicked = ScreenToBoard (GetGlobalMousePosition ());
		if (!board.InBounds (clicked.X, clicked.Y)) return;

		var pos = new Position (clicked.X, clicked.Y);
		if (selectedPiecePosition.HasValue) {
			HandleSelectedPieceMove (pos);
		} else {
			HandlePieceSelection (pos);
		}
	}

	private void HandlePieceSelection (Position pos) {
		var clicked = board.GetPiece (pos);
		if (clicked != null && clicked.Color == board.SideToMove) {
			selectedPiecePosition = pos;
			ShowHighlights (pos);
		}
	}

	private void HandleSelectedPieceMove (Position to) {
		var from = selectedPiecePosition.Value;
		var moving = board.GetPiece (from);
		if (moving == null) {
			Deselect ();
			return;
		}

		// Clicking on own piece → re-select.
		var occupant = board.GetPiece (to);
		if (occupant != null && occupant.Color == board.SideToMove && to != from) {
			selectedPiecePosition = to;
			ShowHighlights (to);
			return;
		}

		MoveAction action = FindMoveAction (moving, from, to);
		if (action == null && debugMovePieces.IsToggled) {
			action = SynthesiseDebugAction (from, to, moving);
		}

		if (action is PromotionAction) {
			// Show the dialog instead of applying immediately.
			ShowPromotionDialog (from, to, moving, board.GetPiece (to));
			return;
		}

		if (action != null) {
			ExecuteMove (action);
		}
		Deselect ();
	}

	private void Deselect () {
		ClearHighlights ();
		selectedPiecePosition = null;
	}

	// ====================== MOVE EXECUTION ======================

	private void ExecuteMove (MoveAction action) {
		ApplyAction (action);
		board.SwitchSide ();
		RecordNotation (action);
		UpdateStatusLabel ();
		ClearHighlights ();
		selectedPiecePosition = null;
	}

	private MoveAction FindMoveAction (PieceData piece, Position from, Position to) {
		foreach (var primitive in piece.Moves) {
			foreach (var action in Enumerable.ToList (primitive.GenerateMoves (board, from))) {
				if (action.To != to) continue;
				if (debugMovePieces.IsToggled) return action;
				if (Rules.IsLegal (board, action, piece.Color)) return action;
			}
		}
		return null;
	}

	private MoveAction SynthesiseDebugAction (Position from, Position to, PieceData moving) {
		var occupant = board.GetPiece (to);
		if (occupant == null || occupant == moving)
			return new SimpleMove (from, to, moving);
		return new CaptureMove (from, to, moving, occupant);
	}

	private void ApplyAction (MoveAction action) {
		action.Apply (board);

		foreach (var removed in action.Removals) {
			if (views.TryGetValue (removed, out var view)) {
				RemoveChild (view);
				view.QueueFree ();
				views.Remove (removed);
			}
		}

		foreach (var (piece, newPos) in action.Movements) {
			if (!views.TryGetValue (piece, out var view)) {
				view = new PieceView ();
				view.Bind (piece);
				view.Scale = new Vector2 (PieceScale, PieceScale);
				view.ZIndex = 2;
				AddChild (view);
				views[piece] = view;
			}
			view.Position = BoardToScreen (newPos.X, newPos.Y);
		}
	}

	// ====================== HIGHLIGHTS ======================

	private void ShowHighlights (Position from) {
		ClearHighlights ();
		if (!showLegalMoves) return;

		var piece = board.GetPiece (from);
		if (piece == null) return;

		// Selected square highlight.
		AddHighlightRect (from, new Color (0.95f, 0.85f, 0.25f, 0.35f));

		// Legal destination highlights.
		foreach (var primitive in piece.Moves) {
			foreach (var action in Enumerable.ToList (primitive.GenerateMoves (board, from))) {
				if (!Rules.IsLegal (board, action, piece.Color)) continue;
				bool isCapture = action is CaptureMove || action is EnPassantCaptureAction
								 || (action is PromotionAction pa && pa.Captured != null);
				var color = isCapture
					? new Color (0.85f, 0.25f, 0.25f, 0.35f)   // red tint for captures
					: new Color (0.25f, 0.80f, 0.30f, 0.35f);  // green tint for quiet moves
				AddHighlightRect (action.To, color);
			}
		}
	}

	private void AddHighlightRect (Position boardPos, Color color) {
		var screenCenter = BoardToScreen (boardPos.X, boardPos.Y);
		var rect = new ColorRect {
			Size = new Vector2 (SquareSize, SquareSize),
			Position = new Vector2 (screenCenter.X - PieceOffset, screenCenter.Y - PieceOffset),
			Color = color,
			ZIndex = 1,
		};
		AddChild (rect);
		highlightNodes.Add (rect);
	}

	private void ClearHighlights () {
		foreach (var node in highlightNodes) {
			RemoveChild (node);
			node.QueueFree ();
		}
		highlightNodes.Clear ();
	}

	// ====================== PROMOTION DIALOG ======================

	private void ShowPromotionDialog (Position from, Position to, PieceData pawn, PieceData captured) {
		awaitingPromotion = true;
		pendingPromotionFrom = from;
		pendingPromotionTo = to;
		pendingPromotionPawn = pawn;
		pendingPromotionCaptured = captured;

		ClearPromotionDialog ();
		promotionContainer = new Node2D { ZIndex = 10 };
		AddChild (promotionContainer);
		promotionSpritePositions.Clear ();

		// Stack the four piece sprites vertically from the promotion square,
		// going inward (white promotes upward on screen, black downward).
		int screenDir = whiteAtBottom ? 0 : 0; // always stack downward in screen coords
		var baseScreen = BoardToScreen (to.X, to.Y);

		for (int i = 0; i < promotionOptions.Length; i++) {
			var id = promotionOptions[i];

			// Background square.
			var bg = new ColorRect {
				Size = new Vector2 (SquareSize, SquareSize),
				Color = i == 0 ? new Color (0.3f, 0.7f, 0.3f, 0.9f)
						: new Color (0.25f, 0.25f, 0.25f, 0.9f),
			};
			var spriteCenter = new Vector2 (
				baseScreen.X,
				baseScreen.Y + i * SquareSize
			);
			bg.Position = new Vector2 (spriteCenter.X - PieceOffset, spriteCenter.Y - PieceOffset);
			promotionContainer.AddChild (bg);

			// Piece sprite.
			var sprite = new Sprite2D {
				Texture = ResourceLoader.Load<Texture2D> (
					$"res://Assets/Pieces/ChessPieces/{pawn.Color}{id}.png"),
				Scale = new Vector2 (PieceScale, PieceScale),
				Position = spriteCenter,
			};
			promotionContainer.AddChild (sprite);
			promotionSpritePositions.Add (spriteCenter);
		}
	}

	private void HandlePromotionClick () {
		var mousePos = GetGlobalMousePosition ();
		for (int i = 0; i < promotionSpritePositions.Count; i++) {
			var center = promotionSpritePositions[i];
			if (Math.Abs (mousePos.X - center.X) <= PieceOffset &&
				Math.Abs (mousePos.Y - center.Y) <= PieceOffset) {
				// User chose this promotion.
				var action = new PromotionAction (
					pendingPromotionFrom, pendingPromotionTo,
					pendingPromotionPawn, pendingPromotionCaptured,
					promotionOptions[i], pendingPromotionPawn.Color);
				ClearPromotionDialog ();
				awaitingPromotion = false;
				ExecuteMove (action);
				return;
			}
		}
		// Clicked elsewhere → cancel.
		ClearPromotionDialog ();
		awaitingPromotion = false;
		Deselect ();
	}

	private void ClearPromotionDialog () {
		if (promotionContainer != null) {
			RemoveChild (promotionContainer);
			promotionContainer.QueueFree ();
			promotionContainer = null;
		}
		promotionSpritePositions.Clear ();
	}

	// ====================== STATUS DISPLAY ======================

	private void UpdateStatusLabel () {
		var status = Rules.Status (board);
		var side = board.SideToMove;
		statusLabel.Text = status switch {
			GameStatus.Checkmate => $"Checkmate! {Rules.Opponent (side)} wins.",
			GameStatus.Stalemate => "Stalemate — draw.",
			GameStatus.Check => $"{side} to move (in check)",
			_ => $"{side} to move",
		};

		if (status == GameStatus.Checkmate || status == GameStatus.Stalemate) {
			gameOver = true;
		}
	}

	// ====================== MOVE NOTATION ======================

	private void RecordNotation (MoveAction action) {
		string note = ActionToNotation (action);

		// White's move starts a new numbered line.
		if (board.SideToMove == PieceColor.Black) {
			// The side just switched, so the move was by White.
			moveHistory.Add ($"{moveNumber}. {note}");
		} else {
			// Black's move — append to the current line.
			if (moveHistory.Count > 0) {
				moveHistory[^1] += $"  {note}";
			} else {
				moveHistory.Add ($"1... {note}");
			}
			moveNumber++;
		}

		RefreshNotationLabel ();
	}

	private string ActionToNotation (MoveAction action) {
		if (action is CastleAction ca) {
			return ca.To.X > ca.From.X ? "O-O" : "O-O-O";
		}

		string piece = "";
		string capture = "";
		string dest = SquareToAlg (action.To);
		string promo = "";

		switch (action) {
			case PromotionAction pa:
				if (pa.Captured != null) {
					piece = FileChar (pa.From.X).ToString ();
					capture = "x";
				}
				promo = "=" + PieceNotationChar (pa.PromotedToId);
				break;
			case EnPassantCaptureAction ep:
				piece = FileChar (ep.From.X).ToString ();
				capture = "x";
				break;
			case CaptureMove cm:
				piece = PieceNotationChar (cm.Mover.Id);
				if (cm.Mover.Id == "Pawn") piece = FileChar (cm.From.X).ToString ();
				capture = "x";
				break;
			case SimpleMove sm:
				piece = PieceNotationChar (sm.Mover.Id);
				break;
			case DoublePawnPushAction:
				piece = "";
				break;
		}

		// Post-move status (board already reflects the new position).
		var status = Rules.Status (board);
		string suffix = status == GameStatus.Checkmate ? "#"
					  : status == GameStatus.Check ? "+"
					  : "";

		return piece + capture + dest + promo + suffix;
	}

	private static string SquareToAlg (Position p) => $"{FileChar (p.X)}{p.Y + 1}";
	private static char FileChar (int x) => (char) ('a' + x);
	private static string PieceNotationChar (string id) => id switch {
		"Knight" => "N",
		"Bishop" => "B",
		"Rook" => "R",
		"Queen" => "Q",
		"King" => "K",
		_ => "",
	};

	private void RefreshNotationLabel () {
		notationLabel.Clear ();
		notationLabel.AppendText (string.Join ("\n", moveHistory));
	}

	// ====================== VIEWS ======================

	private void BuildPieceViews () {
		foreach (var piece in board.AllPieces ()) {
			var view = new PieceView ();
			view.Bind (piece);
			view.Position = BoardToScreen (piece.Position.X, piece.Position.Y);
			view.Scale = new Vector2 (PieceScale, PieceScale);
			view.ZIndex = 2;
			AddChild (view);
			views[piece] = view;
		}
	}

	// ====================== COORDINATE MAPPING ======================

	public Vector2 BoardToScreen (int x, int y) {
		int screenX = whiteAtBottom ? x : (BoardLength - 1 - x);
		int screenY = whiteAtBottom ? (BoardLength - 1 - y) : y;
		return new Vector2 (screenX * SquareSize + PieceOffset, screenY * SquareSize + PieceOffset);
	}

	public Vector2I ScreenToBoard (Vector2 screen) {
		Vector2 local = (screen - this.GlobalPosition) / SquareSize;
		int rawX = (int) Math.Floor (local.X);
		int rawY = (int) Math.Floor (local.Y);
		int boardX = whiteAtBottom ? rawX : (BoardLength - 1 - rawX);
		int boardY = whiteAtBottom ? (BoardLength - 1 - rawY) : rawY;
		return new Vector2I (boardX, boardY);
	}

	public void FlipBoard () {
		whiteAtBottom = !whiteAtBottom;
		foreach (var (piece, view) in views) {
			view.Position = BoardToScreen (piece.Position.X, piece.Position.Y);
		}
		ClearHighlights ();
		if (selectedPiecePosition.HasValue) {
			ShowHighlights (selectedPiecePosition.Value);
		}
	}

	public PieceColor GetCurrentPlayer () => board.SideToMove;
}
