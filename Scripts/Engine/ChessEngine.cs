using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class ChessEngine : Node2D {
	private Bitboard bitboard;
	private int boardWidth;
	private int boardHeight;
	private DebugMovePieces debugMovePieces;
	private ToggleWhiteAI toggleWhiteAI;
	private ToggleBlackAI toggleBlackAI;
	private ChessPiece[][] board;
	private PlayerColor currentPlayer;
	private string startingFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
	private Label currentPlayerLabel;

	private const int SquareSize = 34; //in px
	private const int PieceOffset = 17; //in px
	private const float PieceScale = .12f;
	private bool isAIThinking = false;
	private bool aiMovedThisTurn = false;
	private ChessAI whiteAI;
	private ChessAI blackAI;

	public ChessEngine () {
		ParseFENDimensions (startingFEN);
	}

	public Bitboard GetBitboard () {
		return bitboard;
	}

	public override void _Ready () {
		ChessBoard chessBoard = new ChessBoard ();
		chessBoard.Initialize (boardWidth, boardHeight);
		AddChild (chessBoard);
		CreateStartingLayout ();
		CreatePieceSprites ();
		debugMovePieces = GetNode<DebugMovePieces> ("Camera2D/CanvasLayer/GridContainer/DebugMovePieces");
		toggleWhiteAI = GetNode<ToggleWhiteAI> ("Camera2D/CanvasLayer/GridContainer/WhiteAI");
		toggleBlackAI = GetNode<ToggleBlackAI> ("Camera2D/CanvasLayer/GridContainer/BlackAI");
	}

	private void ParseFENDimensions (string fen) {
		string[] fenParts = fen.Split (' ');
		string[] rows = fenParts[0].Split ('/');
		boardHeight = rows.Length;
		boardWidth = rows.Max (row => row.Sum (c => char.IsDigit (c) ? int.Parse (c.ToString ()) : 1));
	}

	public void CreateStartingLayout () {
		string[] fenParts = startingFEN.Split (' ');
		string boardFEN = fenParts[0];
		int row = 0, col = 0;
		bitboard = new Bitboard (boardWidth, boardHeight);
		board = new ChessPiece[8][];
		for (int i = 0; i < 8; i++) {
			board[i] = new ChessPiece[8];
		}
		currentPlayer = PlayerColor.White;

		whiteAI = new ChessAI (this, PlayerColor.White, 3);
		blackAI = new ChessAI (this, PlayerColor.Black, 3);

		foreach (char c in boardFEN) {
			if (c == '/') {
				row++;
				col = 0;
			} else if (char.IsDigit (c)) {
				col += int.Parse (c.ToString ());
			} else {
				var piece = ChessPiece.FromFENChar (c, new Vector2 (col, row), this);
				bitboard.SetPiece (col, row, piece.GetPieceType (), piece.GetColor ());
				col++;
			}
		}
	}

	private void CreatePieceSprites () {
		for (int y = 0; y < bitboard.Height; y++) {
			for (int x = 0; x < bitboard.Width; x++) {
				foreach (PlayerColor player in Enum.GetValues (typeof (PlayerColor))) {
					foreach (PieceType type in Enum.GetValues (typeof (PieceType))) {
						if (bitboard.HasPiece (x, y, type, player)) {
							CreatePieceSprite (x, y, type, player);
						}
					}
				}
			}
		}
	}
	private void CreatePieceSprite (int x, int y, PieceType type, PlayerColor color) {
		var piece = ChessPiece.FromFENChar (GetFENSymbol (type, color), new Vector2 (x, y), this);
		piece.Position = new Vector2 (x * SquareSize + PieceOffset, y * SquareSize + PieceOffset);
		AddChild (piece);
		board[x][y] = piece;
	}
	private char GetFENSymbol (PieceType type, PlayerColor color) {
		char symbol = type
		switch {
			PieceType.Pawn => 'p',
				PieceType.Rook => 'r',
				PieceType.Knight => 'n',
				PieceType.Bishop => 'b',
				PieceType.Queen => 'q',
				PieceType.King => 'k',
				_ => ' '
		};
		return color == PlayerColor.White ? char.ToUpper (symbol) : symbol;
	}
	public void FlipPieces () {
		for (int x = 0; x < 8; x++) {
			for (int y = 0; y < 8; y++) {
				var piece = GetPiece (x, y);
				if (piece != null) {
					piece.Flip ();
				}
			}
		}
	}

	public PlayerColor GetCurrentPlayer () {
		return currentPlayer;
	}

	public ChessPiece GetPiece (int x, int y) {
		if (x >= 0 && x < boardWidth && y >= 0 && y < boardHeight) {
			return board[x][y];
		}
		return null;
	}

	public void SwitchPlayer () {
		currentPlayer = currentPlayer == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
	}

	public void HighlightPiece (ChessPiece piece) {
		Color whiteColor = new Color (1, 1, 1, 1);
		piece.Modulate = whiteColor;
	}

	public void UnhighlightPiece (ChessPiece piece) {
		piece.Modulate = new Color (1, 1, 1, 0.5f);
	}

	public void MovePiece (int fromX, int fromY, int toX, int toY) {
		ChessPiece pieceToMove = GetPiece (fromX, fromY);
		if (pieceToMove == null) {
			GD.PrintErr ($"No piece found at {fromX}, {fromY}");
			return;
		}

		board[toX][toY] = pieceToMove;
		board[fromX][fromY] = null;

		pieceToMove.Position = new Vector2 (toX * SquareSize + PieceOffset, toY * SquareSize + PieceOffset);
		pieceToMove.UpdatePosition (new Vector2 (toX, toY));

		isAIThinking = false;
	}

	public void HandleSquareClick (Vector2 boardPosition) {
		// Get the piece at the clicked position
		ChessPiece piece = GetPiece ((int) boardPosition.X, (int) boardPosition.Y);
		if (piece != null && piece.GetColor () == currentPlayer) {
			// Highlight the selected piece
			HighlightPiece (piece);
			// Get possible moves for the selected piece
			List<Vector2> possibleMoves = GetPossiblePieceMoves (piece);
			foreach (var move in possibleMoves) {
				HighlightSquareAtPosition (move);
			}
		} else {
			// Unhighlight all pieces and squares
			ResetSquareHighlights ();
			UnhighlightPiece (selectedPiece);
			selectedPiece = null;
		}
	}

	////////////////////////////////////////////////////////////////////////
	/////////////////////////////// Chess AI ///////////////////////////////
	////////////////////////////////////////////////////////////////////////

	public override void _Process (double delta) {
		if (isAIThinking) return;

		aiMovedThisTurn = false;

		bool whiteAIEnabled = toggleWhiteAI != null && toggleWhiteAI.IsToggled;
		bool blackAIEnabled = toggleBlackAI != null && toggleBlackAI.IsToggled;

		if ((currentPlayer == PlayerColor.White && whiteAI != null && whiteAIEnabled) ||
			(currentPlayer == PlayerColor.Black && blackAI != null && blackAIEnabled)) {
			isAIThinking = true;
			MoveAI ();
			SwitchPlayer (); // Always switch player after AI move
		} else if (!aiMovedThisTurn && !whiteAIEnabled && !blackAIEnabled) {
			SwitchPlayer ();
		}
	}

	private async void MoveAI () {
		Move bestMove = null;
		if (currentPlayer == PlayerColor.White && whiteAI != null && toggleWhiteAI.IsToggled) {
			GD.Print ("White AI is thinking...");
			bestMove = whiteAI.GetBestMove ();
		} else if (currentPlayer == PlayerColor.Black && blackAI != null && toggleBlackAI.IsToggled) {
			GD.Print ("Black AI is thinking...");
			bestMove = blackAI.GetBestMove ();
		}

		if (bestMove != null) {
			MovePiece ((int) bestMove.From.X, (int) bestMove.From.Y, (int) bestMove.To.X, (int) bestMove.To.Y);
			GD.Print ($"AI moved from {bestMove.From} to {bestMove.To}");
			aiMovedThisTurn = true;
		}
		isAIThinking = false;
	}

	public bool IsGameOver () {
		return false;
	}

	private Stack<Move> moveHistory = new Stack<Move> ();

	public void MakeMove (Move move) {
		ChessPiece movingPiece = GetPiece ((int) move.From.X, (int) move.From.Y);
		ChessPiece targetPiece = GetPiece ((int) move.To.X, (int) move.To.Y);

		moveHistory.Push (new Move (move.From, move.To, targetPiece));

		board[(int) move.To.X][(int) move.To.Y] = movingPiece;
		board[(int) move.From.X][(int) move.From.Y] = null;
		movingPiece.Position = new Vector2 (move.To.X * SquareSize + PieceOffset, move.To.Y * SquareSize + PieceOffset);
		movingPiece.UpdatePosition (new Vector2 (move.To.X, move.To.Y));
	}

	public void UndoMove (Move move) {
		if (moveHistory.Count == 0) return;

		Move lastMove = moveHistory.Pop ();
		ChessPiece movingPiece = GetPiece ((int) lastMove.To.X, (int) lastMove.To.Y);

		board[(int) lastMove.From.X][(int) lastMove.From.Y] = movingPiece;
		board[(int) lastMove.To.X][(int) lastMove.To.Y] = lastMove.CapturedPiece;

		movingPiece.Position = new Vector2 (lastMove.From.X * SquareSize + PieceOffset, lastMove.From.Y * SquareSize + PieceOffset);
		movingPiece.UpdatePosition (new Vector2 (lastMove.From.X, lastMove.From.Y));

		if (lastMove.CapturedPiece != null) {
			AddChild (lastMove.CapturedPiece);
		}
	}
	public List<Vector2> GetPossiblePieceMoves (ChessPiece piece) {
		List<Vector2> possibleMoves = new List<Vector2> ();
		if (piece != null) {
			Bitboard currentBitboard = GetBitboard ();
			List<IMove> pieceMoves = piece.GetPossibleMoves (this, piece.GetBoardPosition ());
			foreach (var move in pieceMoves) {
				if (move is IMoveWithTargets moveLogic) { // Check for IMoveWithTargets
					if (moveLogic != null) { // Null check for moveLogic
						foreach (Vector2 targetPosition in GetValidMoveTargets (piece.GetBoardPosition (), moveLogic, currentBitboard, piece)) {
							possibleMoves.Add (targetPosition);
						}
					}
				} else {
					// For moves without explicit targets (like King's moves), assume current position + offset is the target if valid
					foreach (Vector2 offset in move.CalculateMoveOffsets ()) {
						Vector2 targetPosition = piece.GetBoardPosition () + offset;
						if (move.IsValidMove (piece.GetBoardPosition (), targetPosition, currentBitboard, piece)) {
							possibleMoves.Add (targetPosition);
						}
					}
				}
			}
		}
		return possibleMoves;
	}

	private List<Vector2> GetValidMoveTargets (Vector2 piecePosition, IMoveWithTargets moveLogic, Bitboard currentBitboard, ChessPiece piece) {
		List<Vector2> targetPositions = new List<Vector2> ();
		if (moveLogic != null) {
			foreach (Vector2 targetPosition in moveLogic.CalculateMoveTargets (piecePosition, currentBitboard)) {
				if (moveLogic.IsValidMove (piecePosition, targetPosition, currentBitboard, piece)) {
					targetPositions.Add (targetPosition);
				}
			}
		}
		return targetPositions;
	}

	public List<Move> GenerateAllLegalMoves (PlayerColor player) {
		List<Move> legalMoves = new List<Move> ();
		for (int x = 0; x < 8; x++) {
			for (int y = 0; y < 8; y++) {
				ChessPiece piece = GetPiece (x, y);
				if (piece != null && piece.GetColor () == (player == PlayerColor.White ? PlayerColor.White : PlayerColor.Black)) {
					List<IMove> possibleMoves = piece.GetPossibleMoves (this, new Vector2 (x, y));
					foreach (var moveDefinition in possibleMoves) {
						foreach (Vector2 target in GetPossiblePieceMoves (piece)) {
							legalMoves.Add (new Move (new Vector2 (x, y), target));
						}
					}
				}
			}
		}

		return legalMoves;
	}

	public int EvaluateBoard (PlayerColor aiPlayer) {
		int score = 0;
		PlayerColor aiColor = aiPlayer == PlayerColor.White ? PlayerColor.White : PlayerColor.Black;
		PlayerColor opponentColor = aiPlayer == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;

		for (int x = 0; x < 8; x++) {
			for (int y = 0; y < 8; y++) {
				ChessPiece piece = GetPiece (x, y);
				if (piece != null) {
					int pieceValue = GetPieceValue (piece);
					if (piece.GetColor () == aiColor) {
						score += pieceValue;
					} else if (piece.GetColor () == opponentColor) {
						score -= pieceValue;
					}
				}
			}
		}

		return score;
	}

	private int GetPieceValue (ChessPiece piece) {
		switch (piece.GetType ().Name) {
			case "Pawn":
				return 1;
			case "Knight":
				return 3;
			case "Bishop":
				return 3;
			case "Rook":
				return 5;
			case "Queen":
				return 9;
			case "King":
				return 1000;
			default:
				return 0;
		}
	}
}