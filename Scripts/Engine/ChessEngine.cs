//ChessEngine.cs
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class ChessEngine : Node2D {
	// --- Dependencies & State ---
	private Bitboard bitboard;
	private int boardWidth;
	private int boardHeight;
	private ChessPiece[][] board; // Logical board state
	private PlayerColor currentPlayer;
	private ChessBoard chessBoard; // Reference to the visual board node
	private ChessAI whiteAI;
	private ChessAI blackAI;

	// --- Configuration ---
	private string startingFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
	private const float PieceScale = 0.24f; // Keep scale if needed, or adjust based on new asset size

	// --- UI/Debug References (Ensure paths are correct in your scene) ---
	private DebugMovePieces debugMovePieces;
	private ToggleWhiteAI toggleWhiteAI;
	private ToggleBlackAI toggleBlackAI;
	private Label currentPlayerLabel; // Assign in editor or via GetNode if needed

	// --- AI State ---
	private bool isAIThinking = false;
	private bool aiMovedThisTurn = false; // This might need refinement in _Process logic

	// --- Move History ---
	private Stack<Move> moveHistory = new Stack<Move> ();

	public ChessEngine () {
		ParseFENDimensions (startingFEN);
	}

	// --- Getters ---
	public Bitboard GetBitboard () => bitboard;
	public PlayerColor GetCurrentPlayer () => currentPlayer;
	public bool IsAIThinking () => isAIThinking;

	public ChessPiece GetPiece (int x, int y) {
		if (IsValidBoardPosition (x, y)) { return board[y][x]; } // Assuming board is [y][x]
		return null;
	}

	// --- Player Switching ---
	public void SwitchPlayer () {
		currentPlayer = (currentPlayer == PlayerColor.White) ? PlayerColor.Black : PlayerColor.White;
		GD.Print ($"Player switched to {currentPlayer}");
		// UpdateCurrentPlayerLabel(); // Update UI if label exists
		aiMovedThisTurn = false; // Reset for next turn's _Process check
	}

	public override void _Ready () {
		// Get reference to the visual ChessBoard node
		// Consider using [Export] NodePath for more robustness if scene structure changes
		chessBoard = GetNode<ChessBoard> ("ChessBoard");

		if (chessBoard != null) {
			// Initialize the visual board with dimensions parsed from FEN
			chessBoard.InitializeBoard (boardWidth, boardHeight);
			chessBoard.SetChessEngine (this); // Pass the engine reference back to the board
		} else {
			GD.PrintErr ("ChessEngine: ChessBoard node named 'ChessBoard' not found as a child! Engine cannot function correctly.");
			SetProcess (false); // Stop processing if board is missing
			return;
		}

		// Setup logical board and pieces
		CreateStartingLayout (); // Initializes bitboard and board[][] array
		CreatePieceSprites (); // Creates visual piece nodes

		// Get references to UI/Debug elements (ensure paths are correct)
		try {
			// Example: Assuming Camera2D is a direct child with the UI structure nested under it
			debugMovePieces = GetNode<DebugMovePieces> ("Camera2D/CanvasLayer/GridContainer/DebugMovePieces");
			toggleWhiteAI = GetNode<ToggleWhiteAI> ("Camera2D/CanvasLayer/GridContainer/WhiteAI");
			toggleBlackAI = GetNode<ToggleBlackAI> ("Camera2D/CanvasLayer/GridContainer/BlackAI");
			// currentPlayerLabel = GetNode<Label>("Path/To/CurrentPlayerLabel"); // Get label if needed
		} catch (Exception ex) {
			GD.PrintErr ($"ChessEngine: Error getting UI/Debug nodes. Check paths. Error: {ex.Message}");
			// Handle missing UI elements gracefully if possible
		}

		// Initialize AI
		whiteAI = new ChessAI (this, PlayerColor.White, 3); // Adjust difficulty as needed
		blackAI = new ChessAI (this, PlayerColor.Black, 3);
	}

	/// <summary>
	/// Handles a move request from the ChessBoard (player input) or AI.
	/// Performs validation, updates state (bitboard, board array), moves sprites, handles captures.
	/// </summary>
	public bool RequestMove (int fromX, int fromY, int toX, int toY) {
		// This method handles external move requests (player/AI) and includes validation.
		if (chessBoard == null) return false;
		ChessPiece pieceToMove = GetPiece (fromX, fromY);

		// --- Basic Validation ---
		if (pieceToMove == null) { GD.PrintErr ($"RequestMove: No piece found at {fromX},{fromY}"); return false; }
		if (pieceToMove.GetColor () != currentPlayer) { GD.PrintErr ($"RequestMove: Piece at {fromX},{fromY} ({pieceToMove.GetColor()}) is not the current player ({currentPlayer})"); return false; }
		List<Vector2I> possibleMoves = GetPossiblePieceMovesI (pieceToMove);
		if (!possibleMoves.Contains (new Vector2I (toX, toY))) { GD.Print ($"RequestMove: Move from {fromX},{fromY} to {toX},{toY} is invalid."); return false; }
		// --- Advanced Validation (Check, etc.) ---
		// ... (Implement check validation here) ...

		// --- Execute Move ---
		ExecuteMove (fromX, fromY, toX, toY, pieceToMove);

		// --- Switch Player ---
		SwitchPlayer ();
		return true;
	}

	/// <summary>
	/// Internal helper to perform the mechanics of a move after validation.
	/// Updates bitboard, board array, handles captures, moves sprite.
	/// Called by RequestMove.
	/// </summary>
	private void ExecuteMove (int fromX, int fromY, int toX, int toY, ChessPiece pieceToMove) {
		GD.Print ($"Executing move: {pieceToMove.GetPieceType()} from ({fromX},{fromY}) to ({toX},{toY})");
		ChessPiece capturedPiece = GetPiece (toX, toY);

		// 1. Update Bitboard
		bitboard.ClearPosition (fromX, fromY, pieceToMove.GetColor ());
		if (capturedPiece != null) {
			bitboard.ClearPosition (toX, toY, capturedPiece.GetColor ());
		}
		bitboard.SetPiece (toX, toY, pieceToMove.GetPieceType (), pieceToMove.GetColor ());

		// 2. Handle Captures
		if (capturedPiece != null) {
			GD.Print ($"Captured {capturedPiece.GetPieceType()} at ({toX},{toY})");
			board[toY][toX] = null;
			capturedPiece.QueueFree (); // Remove captured piece's node
		}

		// 3. Update logical board array
		board[toY][toX] = pieceToMove;
		board[fromX][fromY] = null;

		// 4. Move the ChessPiece sprite node visually
		int sqSize = chessBoard.SquarePixelSize;
		int offset = sqSize / 2;
		pieceToMove.Position = new Vector2 (toX * sqSize + offset, toY * sqSize + offset);

		// 5. Update ChessPiece internal position
		pieceToMove.UpdatePosition (new Vector2I (toX, toY));

		// 6. Update Game State (move counts, etc.) - Add logic here
		// moveHistory.Push(new Move(new Vector2I(fromX, fromY), new Vector2I(toX, toY), capturedPiece)); // Add to history AFTER execution
	}

	// Ensure GetPossiblePieceMoves returns List<Vector2I> if possible, or convert
	public List<Vector2I> GetPossiblePieceMovesI (ChessPiece piece) {
		// This needs to contain your actual move generation logic
		// based on piece type, current position, and board state (bitboard).
		// The example conversion below assumes you have a method returning Vector2.
		List<Vector2> floatMoves = GetPossiblePieceMoves (piece); // Replace with your actual logic
		List<Vector2I> intMoves = new List<Vector2I> (floatMoves.Count);
		foreach (Vector2 move in floatMoves) {
			intMoves.Add (new Vector2I ((int) move.X, (int) move.Y));
		}
		// Filter out moves that are off-board or invalid (e.g., moving onto own piece, check state)
		// Example filter (basic):
		intMoves.RemoveAll (move => !IsValidBoardPosition (move.X, move.Y) ||
			(GetPiece (move.X, move.Y) != null && GetPiece (move.X, move.Y).GetColor () == piece.GetColor ()));

		// Add advanced filtering here (check validation, etc.)

		return intMoves;
	}
	// Placeholder for the Vector2 version - replace with real logic
	public List<Vector2> GetPossiblePieceMoves (ChessPiece piece) {
		// *** Replace this with your actual move generation logic ***
		// This should query the piece's move rules (from Pawn.cs, Knight.cs etc.)
		// and validate them against the current board state (bitboard).
		GD.Print ($"Warning: GetPossiblePieceMoves returning empty list. Implement actual move logic.");
		return new List<Vector2> ();
	}

	// --- Utility Functions ---
	private bool IsValidBoardPosition (int x, int y) {
		return x >= 0 && x < boardWidth && y >= 0 && y < boardHeight;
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
				_ => ' ' // Should not happen
		};
		return color == PlayerColor.White ? char.ToUpper (symbol) : symbol;
	}
	private void ParseFENDimensions (string fen) {
		string[] fenParts = fen.Split (' ');
		string[] rows = fenParts[0].Split ('/');
		boardHeight = rows.Length;
		boardWidth = rows.Max (row => row.Sum (c => char.IsDigit (c) ? int.Parse (c.ToString ()) : 1));
	}

	/// <summary>
	/// Initializes the logical board representation (bitboard, board array) based on FEN.
	/// </summary>
	public void CreateStartingLayout () {
		string[] fenParts = startingFEN.Split (' ');
		string boardFEN = fenParts[0];
		int row = 0, col = 0;

		bitboard = new Bitboard (boardWidth, boardHeight);
		// Initialize the board array based on parsed dimensions
		board = new ChessPiece[boardHeight][]; // Typically [row][col] or [y][x]
		for (int i = 0; i < boardHeight; i++) {
			board[i] = new ChessPiece[boardWidth];
		}
		// Set current player from FEN (optional, defaults to White if not parsed)
		currentPlayer = (fenParts.Length > 1 && fenParts[1] == "b") ? PlayerColor.Black : PlayerColor.White;
		// UpdateCurrentPlayerLabel(); // Update UI if label exists

		// Populate bitboard and logical board array from FEN
		foreach (char c in boardFEN) {
			if (c == '/') { row++; col = 0; } else if (char.IsDigit (c)) { col += int.Parse (c.ToString ()); } else {
				var pieceInfo = ChessPiece.FromFENChar (c, new Vector2 (col, row), this);
				if (pieceInfo != null && IsValidBoardPosition (col, row)) {
					bitboard.SetPiece (col, row, pieceInfo.GetPieceType (), pieceInfo.GetColor ());
				} else if (pieceInfo == null) { GD.PrintErr ($"Invalid FEN character: {c}"); }
				col++;
			}
		}
		GD.Print ("Finished creating starting layout (logical).");
	}
	/// <summary>
	/// Creates the visual ChessPiece nodes based on the populated bitboard.
	/// </summary>
	private void CreatePieceSprites () {
		if (chessBoard == null) return;

		foreach (Node child in GetChildren ()) { if (child is ChessPiece) { child.QueueFree (); } }

		int sqSize = chessBoard.SquarePixelSize;
		int offset = sqSize / 2;

		for (int y = 0; y < boardHeight; y++) {
			for (int x = 0; x < boardWidth; x++) {
				PieceType type = PieceType.Pawn;
				PlayerColor color = PlayerColor.White;
				bool pieceFound = false;
				foreach (PlayerColor player in Enum.GetValues (typeof (PlayerColor))) {
					foreach (PieceType pType in Enum.GetValues (typeof (PieceType))) {
						if (bitboard.HasPiece (x, y, pType, player)) {
							type = pType;
							color = player;
							pieceFound = true;
							break;
						}
					}
					if (pieceFound) break;
				}
				if (pieceFound) { CreatePieceSprite (x, y, type, color, sqSize, offset); }
			}
		}
		GD.Print ("Finished creating piece sprites.");
	}

	private void CreatePieceSprite (int x, int y, PieceType type, PlayerColor color, int squareSize, int pieceOffset) {
		if (!IsValidBoardPosition (x, y)) return;
		var piece = ChessPiece.FromFENChar (GetFENSymbol (type, color), new Vector2I (x, y), this);
		if (piece != null) {
			piece.Position = new Vector2 (x * squareSize + pieceOffset, y * squareSize + pieceOffset);
			piece.Scale = new Vector2 (PieceScale, PieceScale); // Apply scale if needed
			AddChild (piece);
			board[y][x] = piece;
		}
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

	public void HighlightPiece (ChessPiece piece) {
		Color whiteColor = new Color (1, 1, 1, 1);
		piece.Modulate = whiteColor;
	}

	public void UnhighlightPiece (ChessPiece piece) {
		piece.Modulate = new Color (1, 1, 1, 0.5f);
	}

	// --- AI Logic --- (Keep as is for now, but ensure MovePiece is not called directly by AI)
	public override void _Process (double delta) {
		if (chessBoard == null || isAIThinking) return; // Don't run if board missing or AI busy

		// Determine if AI should move for the current player
		bool isWhiteAITurn = currentPlayer == PlayerColor.White && whiteAI != null && (toggleWhiteAI?.IsToggled ?? false);
		bool isBlackAITurn = currentPlayer == PlayerColor.Black && blackAI != null && (toggleBlackAI?.IsToggled ?? false);

		if (isWhiteAITurn || isBlackAITurn) {
			if (!aiMovedThisTurn) // Ensure AI only moves once per turn trigger
			{
				isAIThinking = true; // Set flag before starting async operation
				aiMovedThisTurn = true; // Mark that AI is attempting move this turn
				MoveAI (); // Call the async method
			}
		}
		// Removed redundant SwitchPlayer() call from here - should only happen after a move completes.
	}

	private async void MoveAI () {
		GD.Print ($"ChessEngine: {currentPlayer} AI is thinking...");
		Move bestMove = null;
		ChessAI currentAI = (currentPlayer == PlayerColor.White) ? whiteAI : blackAI;

		if (currentAI != null) {
			// Consider running AI calculation on a separate thread in the future
			// For now, await the result (will block _Process slightly depending on complexity)
			bestMove = await System.Threading.Tasks.Task.Run (() => currentAI.GetBestMove ()); // Example async call
		}

		isAIThinking = false; // Thinking finished

		if (bestMove != null) {
			GD.Print ($"ChessEngine: AI found best move: {bestMove.From} to {bestMove.To}");
			// Use RequestMove for AI moves as well to ensure validation and state updates
			bool success = RequestMove ((int) bestMove.From.X, (int) bestMove.From.Y, (int) bestMove.To.X, (int) bestMove.To.Y);
			if (!success) {
				GD.PrintErr ($"ChessEngine: AI generated move from {bestMove.From} to {bestMove.To} was rejected by RequestMove!");
				// Handle AI move failure? Maybe pick the next best move? For now, just log error.
				// Potentially need to forcefully switch player if AI fails to prevent deadlock
				// SwitchPlayer(); // Risky - might skip player turn if AI continuously fails
			}
			// Player switching is now handled inside RequestMove upon success
		} else {
			GD.PrintErr ($"ChessEngine: AI ({currentPlayer}) failed to find a valid move!");
			// Handle game end condition (stalemate/checkmate) or error
			// Check for stalemate/checkmate here based on GenerateAllLegalMoves result
			// if (IsCheckmate(currentPlayer)) { ... } else if (IsStalemate(currentPlayer)) { ... }
			// If no moves and not checkmate -> stalemate.
		}
		// aiMovedThisTurn = true; // Set inside _Process now
	}

	public bool IsGameOver () {
		return false;
	}
	/// <summary>
	/// Makes a move on the board *without* validation or player switching.
	/// Used internally by the AI for search simulation.
	/// CRITICAL: Must keep the board state (especially bitboard) consistent.
	/// </summary>
	public void MakeMove (Move move) {
		if (chessBoard == null) { GD.PrintErr ("MakeMove: ChessBoard reference missing!"); return; }

		// Convert move coordinates (assuming Move class uses Vector2)
		int fromX = (int) move.From.X;
		int fromY = (int) move.From.Y;
		int toX = (int) move.To.X;
		int toY = (int) move.To.Y;

		ChessPiece movingPiece = GetPiece (fromX, fromY);
		// Note: move.CapturedPiece might be stale if generated earlier. Get current piece at target.
		ChessPiece targetPiece = GetPiece (toX, toY);

		if (movingPiece == null) { GD.PrintErr ($"MakeMove: No piece found at {fromX},{fromY}"); return; }

		// --- Update Bitboard ---
		bitboard.ClearPosition (fromX, fromY, movingPiece.GetColor ());
		if (targetPiece != null) {
			bitboard.ClearPosition (toX, toY, targetPiece.GetColor ());
		}
		bitboard.SetPiece (toX, toY, movingPiece.GetPieceType (), movingPiece.GetColor ());

		// --- Update Board Array ---
		board[toY][toX] = movingPiece;
		board[fromY][fromX] = null;

		// --- Update Piece Internal State ---
		// We DON'T move the visual sprite or QueueFree during simulation.
		// The AI only needs the logical state change.
		movingPiece.UpdatePosition (new Vector2I (toX, toY)); // Update logical position

		// --- Store Move for Undo ---
		// Pass the actual captured piece at this moment for accurate undo
		moveHistory.Push (new Move (move.From, move.To, targetPiece));
	}

	/// <summary>
	/// Undoes the last move made via MakeMove. Used internally by the AI.
	/// CRITICAL: Must perfectly reverse the state changes made by MakeMove.
	/// </summary>
	public void UndoMove () // Changed signature - uses internal history
	{
		if (moveHistory.Count == 0) { GD.PrintErr ("UndoMove: No move in history!"); return; }
		if (chessBoard == null) { GD.PrintErr ("UndoMove: ChessBoard reference missing!"); return; }

		Move lastMove = moveHistory.Pop ();
		// Convert move coordinates
		int fromX = (int) lastMove.From.X;
		int fromY = (int) lastMove.From.Y;
		int toX = (int) lastMove.To.X;
		int toY = (int) lastMove.To.Y;

		ChessPiece movingPiece = GetPiece (toX, toY); // Piece that moved TO the target square
		ChessPiece capturedPiece = lastMove.CapturedPiece; // Get the piece that was captured

		if (movingPiece == null) { GD.PrintErr ($"UndoMove: No piece found at destination {toX},{toY} to undo."); return; }

		// --- Reverse Board Array Update ---
		board[fromY][fromX] = movingPiece; // Put moving piece back
		board[toY][toX] = capturedPiece; // Put captured piece back (can be null)

		// --- Reverse Bitboard Update ---
		bitboard.ClearPosition (toX, toY, movingPiece.GetColor ()); // Clear the spot it moved to
		bitboard.SetPiece (fromX, fromY, movingPiece.GetPieceType (), movingPiece.GetColor ()); // Put moving piece back
		if (capturedPiece != null) {
			bitboard.SetPiece (toX, toY, capturedPiece.GetPieceType (), capturedPiece.GetColor ()); // Put captured piece back
		}

		// --- Reverse Piece Internal State ---
		movingPiece.UpdatePosition (new Vector2I (fromX, fromY)); // Restore logical position
		// We DON'T touch visual position or AddChild captured pieces during simulation undo.

		// Note: Other state like castling rights, en passant square, move counts
		// would also need to be restored here if they were updated in MakeMove.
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
		// *** CRITICAL: This method's correctness depends on GetPossiblePieceMovesI ***
		List<Move> legalMoves = new List<Move> ();
		for (int y = 0; y < boardHeight; y++) {
			for (int x = 0; x < boardWidth; x++) {
				ChessPiece piece = GetPiece (x, y);
				if (piece != null && piece.GetColor () == player) {
					List<Vector2I> possibleDestinations = GetPossiblePieceMovesI (piece); // Use the Vector2I version
					foreach (Vector2I targetPos in possibleDestinations) {
						// Add move validation here if not done in GetPossiblePieceMovesI (e.g., check)
						// bool movePutsSelfInCheck = DoesMoveCauseCheck(piece, x, y, targetPos.X, targetPos.Y);
						// if (!movePutsSelfInCheck) {
						legalMoves.Add (new Move (new Vector2I (x, y), targetPos)); // Use Vector2I constructor for Move
						// }
					}
				}
			}
		}
		if (legalMoves.Count == 0) { GD.Print ($"GenerateAllLegalMoves: No legal moves found for {player}. (Check/Stalemate?)"); }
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