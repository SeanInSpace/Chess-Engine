using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot; // Added for AI Task

public partial class ChessEngine : Node2D {
	// --- Dependencies & State ---
	private Bitboard bitboard;
	private int boardWidth;
	private int boardHeight;
	private ChessPiece[][] board; // Logical board state: board[y][x]
	private PlayerColor currentPlayer;
	private ChessBoard chessBoard; // Reference to the visual board node
	private ChessAI whiteAI;
	private ChessAI blackAI;

	// --- Configuration ---
	private string startingFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
	// *** Make sure this matches the setting in ChessBoard Inspector ***
	private const float PieceScale = 0.24f; // Adjust if piece assets change size relative to square

	// --- UI/Debug References (Ensure paths are correct in your scene) ---
	private DebugMovePieces debugMovePieces;
	private ToggleWhiteAI toggleWhiteAI;
	private ToggleBlackAI toggleBlackAI;
	private Label currentPlayerLabel; // Assign in editor or via GetNode if needed

	// --- AI State ---
	private bool isAIThinking = false;
	private bool aiMovedThisTurn = false;

	// --- Move History ---
	private Stack<Move> moveHistory = new Stack<Move> ();
	// --- Zobrist Hashing (Optional but good for Transposition Tables) ---
	// private ZobristHashing zobristHashing; // Requires implementation

	public ChessEngine () {
		ParseFENDimensions (startingFEN);
		// zobristHashing = new ZobristHashing(boardWidth, boardHeight); // Initialize if using
	}

	// --- Getters ---
	public Bitboard GetBitboard () => bitboard;
	public PlayerColor GetCurrentPlayer () => currentPlayer;
	public bool IsAIThinking () => isAIThinking;
	public int BoardWidth => boardWidth;
	public int BoardHeight => boardHeight;

	public ChessPiece GetPiece (int x, int y) {
		if (IsValidBoardPosition (x, y)) {
			// Ensure board array indexing matches initialization (y, x)
			return board[y][x];
		}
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
		chessBoard = GetNode<ChessBoard> ("ChessBoard");

		if (chessBoard != null) {
			chessBoard.InitializeBoard (boardWidth, boardHeight);
			chessBoard.SetChessEngine (this);
		} else {
			GD.PrintErr ("ChessEngine: ChessBoard node named 'ChessBoard' not found as a child! Engine cannot function correctly.");
			SetProcess (false);
			return;
		}

		// Setup logical board and pieces
		CreateStartingLayout (); // Initializes bitboard and board[][] array
		CreatePieceSprites (); // Creates visual piece nodes

		// Get UI references (adjust paths as needed)
		try {
			// Assuming UI is under Camera2D/CanvasLayer/GridContainer
			var uiContainer = GetNodeOrNull<GridContainer> ("Camera2D/CanvasLayer/GridContainer");
			if (uiContainer != null) {
				debugMovePieces = uiContainer.GetNodeOrNull<DebugMovePieces> ("DebugMovePieces");
				toggleWhiteAI = uiContainer.GetNodeOrNull<ToggleWhiteAI> ("WhiteAI");
				toggleBlackAI = uiContainer.GetNodeOrNull<ToggleBlackAI> ("BlackAI");
				// currentPlayerLabel = uiContainer.GetNodeOrNull<Label>("CurrentPlayerLabel"); // Example
			} else { GD.PrintErr ("ChessEngine: UI Container not found at Camera2D/CanvasLayer/GridContainer"); }

		} catch (Exception ex) {
			GD.PrintErr ($"ChessEngine: Error getting UI/Debug nodes. Check paths. Error: {ex.Message}");
		}

		// Initialize AI
		whiteAI = new ChessAI (this, PlayerColor.White, 3); // Adjust difficulty as needed
		blackAI = new ChessAI (this, PlayerColor.Black, 3);
	}

	/// <summary>
	/// Handles a move request from the ChessBoard (player input) or AI.
	/// Performs validation, updates state, moves sprites, handles captures.
	/// </summary>
	public bool RequestMove (int fromX, int fromY, int toX, int toY) {
		if (chessBoard == null) return false;
		ChessPiece pieceToMove = GetPiece (fromX, fromY);
		Vector2I fromPos = new Vector2I (fromX, fromY);
		Vector2I toPos = new Vector2I (toX, toY);

		// --- Basic Validation ---
		if (pieceToMove == null) { GD.PrintErr ($"RequestMove: No piece found at {fromX},{fromY}"); return false; }
		if (pieceToMove.GetColor () != currentPlayer) { GD.Print ($"RequestMove: Piece at {fromX},{fromY} ({pieceToMove.GetColor()}) is not the current player ({currentPlayer})"); return false; }

		// --- Use Legal Move Generation ---
		List<Vector2I> possibleMoves = GetPossiblePieceMovesI (pieceToMove); // Use the method that checks IsMoveLegal
		if (!possibleMoves.Contains (toPos)) {
			GD.Print ($"RequestMove: Move from {fromX},{fromY} to {toX},{toY} is invalid or illegal.");
			// Optionally print pseudo-legal moves for debugging:
			// List<Vector2I> pseudo = GetPseudoLegalMovesI(pieceToMove);
			// GD.Print($"Pseudo-legal moves for {pieceToMove.GetPieceType()}: {string.Join(", ", pseudo)}");
			return false;
		}

		// --- Execute Move ---
		// This method handles both logical and visual updates for the actual move
		ExecuteMove (fromX, fromY, toX, toY, pieceToMove);

		// --- Update Game State (Checkmate/Stalemate) ---
		PlayerColor opponent = GetOpponent (currentPlayer); // Opponent's turn is next
		bool isCheck = IsInCheck (opponent);
		List<Move> opponentLegalMoves = GenerateAllLegalMoves (opponent); // Generate opponent's legal moves

		if (opponentLegalMoves.Count == 0) {
			if (isCheck) {
				GD.Print ($"CHECKMATE! {currentPlayer} wins.");
				// Handle game over (e.g., display message, disable input)
				// SetProcess(false); // Example: Stop further processing
			} else {
				GD.Print ("STALEMATE! Draw.");
				// Handle game over
				// SetProcess(false);
			}
			// Consider adding a signal or event for game over states
		} else if (isCheck) {
			GD.Print ($"{opponent} is in CHECK!");
			// Optionally highlight the king or provide feedback
		}

		// --- Switch Player ---
		SwitchPlayer ();
		return true;
	}

	/// <summary>
	/// Performs the mechanics of an actual move (logical state + visual update).
	/// Updates bitboard, board array, handles captures, moves sprite visually.
	/// Pushes the move to the main history stack.
	/// </summary>
	private void ExecuteMove (int fromX, int fromY, int toX, int toY, ChessPiece pieceToMove) {
		GD.Print ($"ExecuteMove: Moving {pieceToMove.GetPieceType()} from ({fromX},{fromY}) to ({toX},{toY})");
		ChessPiece capturedPiece = GetPiece (toX, toY); // Get piece at target *before* overwriting board

		// --- Create Move Object for History ---
		Move move = new Move (new Vector2I (fromX, fromY), new Vector2I (toX, toY), capturedPiece);
		moveHistory.Push (move); // Push the *actual* move to history

		// 1. Update Bitboard
		bitboard.ClearPosition (fromX, fromY, pieceToMove.GetColor ());
		if (capturedPiece != null) {
			bitboard.ClearPosition (toX, toY, capturedPiece.GetColor ());
		}
		bitboard.SetPiece (toX, toY, pieceToMove.GetPieceType (), pieceToMove.GetColor ());

		// 2. Handle Captures (Visual)
		if (capturedPiece != null) {
			GD.Print ($"Captured {capturedPiece.GetPieceType()} at ({toX},{toY})");
			capturedPiece.QueueFree (); // Remove captured piece's node from the scene
		}

		// 3. Update logical board array
		board[toY][toX] = pieceToMove;
		board[fromY][fromX] = null;

		// 4. Move the ChessPiece sprite node visually
		int sqSize = chessBoard.SquarePixelSize;
		if (sqSize <= 0) {
			GD.PrintErr ("ExecuteMove: Invalid SquarePixelSize obtained from ChessBoard!");
			sqSize = 64; // Fallback size
		}
		Vector2 targetVisualPosition = new Vector2 (toX * sqSize, toY * sqSize); // Assumes top-left origin
		GD.Print ($"ExecuteMove: Setting visual position of {pieceToMove.Name} to {targetVisualPosition}");
		pieceToMove.Position = targetVisualPosition;

		// 5. Update ChessPiece internal logical position and move count
		pieceToMove.UpdatePosition (new Vector2I (toX, toY));
		pieceToMove.IncrementMoveCount (); // Increment move count *after* successful move

		// 6. Update Game State (e.g., castling rights, en passant square) - Add logic here if needed

		// 7. Update Zobrist Hash (if implemented)
		// zobristHashing.UpdateHash(move);
	}

	// ======================================================================
	// MOVE GENERATION AND VALIDATION
	// ======================================================================

	/// <summary>
	/// Generates all pseudo-legal moves for a piece (ignores check safety).
	/// Uses the piece's allowedMoves list and the IMove implementations.
	/// </summary>
	private List<Vector2I> GetPseudoLegalMovesI (ChessPiece piece) {
		if (piece == null) return new List<Vector2I> ();

		List<Vector2I> pseudoLegalMoves = new List<Vector2I> ();
		Vector2 currentPosF = piece.GetBoardPosition (); // Keep float version for IsValidMove
		Bitboard currentBitboard = GetBitboard ();

		foreach (IMove moveLogic in piece.GetAllowedMoves ()) {
			// Determine if the move is sliding based on type or properties
			// Note: This inference might need adjustment based on specific IMove implementations.
			// A more robust approach would be an `IsSliding` property or method on IMove.
			bool isSliding = moveLogic is DiagonalMove dm && dm.distance >= BoardWidth ||
				moveLogic is OrthogonalMove om && om.distance >= BoardWidth ||
				moveLogic is DiagonalCapture dc && dc.distance >= BoardWidth ||
				moveLogic is OrthogonalCapture oc && oc.distance >= BoardWidth ||
				// Explicitly treat base Vertical/Horizontal moves/captures as sliding
				moveLogic is VerticalMove || moveLogic is HorizontalMove ||
				moveLogic is VerticalCapture || moveLogic is HorizontalCapture;

			// Special case: Pawn initial move is not sliding despite distance > 1
			if (moveLogic is InitialForwardVerticalMove) isSliding = false;

			List<Vector2> offsets = moveLogic.CalculateMoveOffsets ();

			foreach (Vector2 offset in offsets) {
				if (isSliding) {
					// --- Sliding Move Logic ---
					Vector2 nextPosF = currentPosF + offset;
					while (IsValidBoardPosition ((int) nextPosF.X, (int) nextPosF.Y)) {
						// Check validity using the specific move logic's rules
						if (moveLogic.IsValidMove (currentPosF, nextPosF, currentBitboard, piece)) {
							pseudoLegalMoves.Add (new Vector2I ((int) nextPosF.X, (int) nextPosF.Y));

							// Stop sliding if we hit *any* piece (capture or block)
							// IsValidMove should ideally handle capture logic, but we must stop sliding past.
							ChessPiece pieceAtTarget = GetPiece ((int) nextPosF.X, (int) nextPosF.Y);
							if (pieceAtTarget != null) {
								break; // Stop further sliding in this direction
							}
						} else {
							// If IsValidMove returns false, it means the path is blocked or invalid for other reasons
							break; // Stop sliding in this direction
						}
						nextPosF += offset; // Continue in the same direction
					}
				} else {
					// --- Fixed Move Logic (Knights, Kings, Pawns) ---
					Vector2 targetPosF = currentPosF + offset;
					if (IsValidBoardPosition ((int) targetPosF.X, (int) targetPosF.Y)) {
						// Check validity using the specific move logic's rules
						if (moveLogic.IsValidMove (currentPosF, targetPosF, currentBitboard, piece)) {
							pseudoLegalMoves.Add (new Vector2I ((int) targetPosF.X, (int) targetPosF.Y));
						}
					}
				}
			}
		}
		return pseudoLegalMoves;
	}

	/// <summary>
	/// Checks if the given player's king is currently in check.
	/// </summary>
	public bool IsInCheck (PlayerColor player) {
		Vector2I kingPos = FindKing (player);
		if (kingPos == new Vector2I (-1, -1)) return false; // King not found

		PlayerColor opponentColor = GetOpponent (player);
		List<ChessPiece> opponentPieces = GetAllPiecesOfColor (opponentColor);

		foreach (ChessPiece opponentPiece in opponentPieces) {
			// Get pseudo-legal moves for the opponent piece
			List<Vector2I> pseudoMoves = GetPseudoLegalMovesI (opponentPiece);
			// Check if any of these moves target the king's square
			if (pseudoMoves.Contains (kingPos)) {
				// GD.Print($"{player} King at {kingPos} is attacked by {opponentPiece.GetPieceType()} at {opponentPiece.GetBoardPositionI()}");
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Determines if a specific pseudo-legal move is actually legal
	/// by simulating it and checking if it leaves the king in check.
	/// Uses manual state restoration, does NOT use main move history stack.
	/// </summary>
	private bool IsMoveLegal (ChessPiece piece, Vector2I targetPos) {
		Vector2I originalPos = piece.GetBoardPositionI ();
		ChessPiece capturedPiece = GetPiece (targetPos.X, targetPos.Y); // Piece at target before move
		PlayerColor movingPlayer = piece.GetColor ();

		// --- Store Original State (Bitboard relevant bits) ---
		// We need to store enough info to revert the bitboard changes
		bool wasOriginOccupied = bitboard.HasPiece (originalPos.X, originalPos.Y, piece.GetPieceType (), movingPlayer);
		bool wasTargetOccupied = capturedPiece != null;
		PieceType targetPieceType = capturedPiece?.GetPieceType () ?? PieceType.Pawn; // Default if null
		PlayerColor targetPieceColor = capturedPiece?.GetColor () ?? PlayerColor.White; // Default if null

		// --- Simulate Move Logically (Manual Update) ---
		// Update board array (simple reference swap)
		board[targetPos.Y][targetPos.X] = piece;
		board[originalPos.Y][originalPos.X] = null;
		// Update bitboard
		bitboard.ClearPosition (originalPos.X, originalPos.Y, movingPlayer);
		if (capturedPiece != null) {
			bitboard.ClearPosition (targetPos.X, targetPos.Y, capturedPiece.GetColor ());
		}
		bitboard.SetPiece (targetPos.X, targetPos.Y, piece.GetPieceType (), movingPlayer);
		// Update piece's internal position temporarily for IsInCheck logic
		piece.UpdatePosition (targetPos);

		// --- Check if the king is safe AFTER the simulated move ---
		bool leavesKingInCheck = IsInCheck (movingPlayer);

		// --- Restore Original State (Manual) ---
		// Restore piece's internal position
		piece.UpdatePosition (originalPos);
		// Restore board array
		board[originalPos.Y][originalPos.X] = piece; // Put moving piece back
		board[targetPos.Y][targetPos.X] = capturedPiece; // Put captured piece (or null) back
		// Restore bitboard
		bitboard.ClearPosition (targetPos.X, targetPos.Y, movingPlayer); // Clear where it moved to
		if (wasTargetOccupied && capturedPiece != null) // Check if target was occupied before restoring
		{
			// Use stored type/color because capturedPiece reference might be invalid if it was QueueFree'd elsewhere
			bitboard.SetPiece (targetPos.X, targetPos.Y, targetPieceType, targetPieceColor);
		}
		// Ensure the origin piece is put back correctly
		if (wasOriginOccupied) {
			bitboard.SetPiece (originalPos.X, originalPos.Y, piece.GetPieceType (), movingPlayer);
		}

		// The move is legal if it does NOT leave the king in check
		return !leavesKingInCheck;
	}

	/// <summary>
	/// Gets all strictly legal moves for a given piece, considering check safety.
	/// </summary>
	public List<Vector2I> GetPossiblePieceMovesI (ChessPiece piece) {
		if (piece == null) return new List<Vector2I> ();

		List<Vector2I> pseudoMoves = GetPseudoLegalMovesI (piece);
		List<Vector2I> legalMoves = new List<Vector2I> ();

		foreach (Vector2I targetPos in pseudoMoves) {
			// Check if the move is legal (doesn't leave king in check)
			if (IsMoveLegal (piece, targetPos)) {
				legalMoves.Add (targetPos);
			}
			// else { GD.Print($"Move {piece.GetBoardPositionI()}->{targetPos} ignored (leaves king in check)"); } // Debugging
		}
		// GD.Print($"Legal moves for {piece.GetPieceType()} at {piece.GetBoardPositionI()}: {string.Join(", ", legalMoves)}");
		return legalMoves;
	}

	/// <summary>
	/// Gets all strictly legal moves for a given piece, returning List<Vector2>.
	/// </summary>
	public List<Vector2> GetPossiblePieceMoves (ChessPiece piece) {
		List<Vector2I> intMoves = GetPossiblePieceMovesI (piece);
		List<Vector2> floatMoves = new List<Vector2> (intMoves.Count);
		foreach (Vector2I move in intMoves) {
			floatMoves.Add (new Vector2 (move.X, move.Y));
		}
		return floatMoves;
	}

	/// <summary>
	/// Generates all legal moves available for the specified player.
	/// </summary>
	public List<Move> GenerateAllLegalMoves (PlayerColor player) {
		List<Move> allLegalMoves = new List<Move> ();
		List<ChessPiece> playerPieces = GetAllPiecesOfColor (player);

		foreach (ChessPiece piece in playerPieces) {
			Vector2I fromPos = piece.GetBoardPositionI ();
			List<Vector2I> legalTargets = GetPossiblePieceMovesI (piece); // Gets only fully legal moves

			foreach (Vector2I targetPos in legalTargets) {
				// Determine captured piece for the Move object if needed by AI, otherwise can be null
				ChessPiece captured = GetPiece (targetPos.X, targetPos.Y);
				allLegalMoves.Add (new Move (fromPos, targetPos, captured));
			}
		}
		// if (allLegalMoves.Count == 0) GD.Print($"GenerateAllLegalMoves: No legal moves found for {player}. (Checkmate/Stalemate?)");
		return allLegalMoves;
	}

	// ======================================================================
	// UTILITY, AI SIMULATION, AND BOARD SETUP
	// ======================================================================

	private bool IsValidBoardPosition (int x, int y) {
		return x >= 0 && x < boardWidth && y >= 0 && y < boardHeight;
	}

	private char GetFENSymbol (PieceType type, PlayerColor color) {
		char symbol = type
		switch {
			PieceType.Pawn => 'p', PieceType.Rook => 'r', PieceType.Knight => 'n',
				PieceType.Bishop => 'b', PieceType.Queen => 'q', PieceType.King => 'k',
				_ => ' '
		};
		return color == PlayerColor.White ? char.ToUpper (symbol) : symbol;
	}
	private void ParseFENDimensions (string fen) {
		try {
			string[] fenParts = fen.Split (' ');
			string[] rows = fenParts[0].Split ('/');
			boardHeight = rows.Length;
			boardWidth = 0;
			if (rows.Length > 0) {
				foreach (char c in rows[0]) {
					if (char.IsDigit (c)) boardWidth += int.Parse (c.ToString ());
					else boardWidth++;
				}
			}
			if (boardWidth == 0 || boardHeight == 0) throw new Exception ("Invalid FEN dimensions");
		} catch (Exception e) {
			GD.PrintErr ($"Error parsing FEN dimensions: {e.Message}. Defaulting to 8x8.");
			boardWidth = 8;
			boardHeight = 8;
		}
	}

	public void CreateStartingLayout () {
		string[] fenParts = startingFEN.Split (' ');
		string boardFEN = fenParts[0];
		int row = 0, col = 0;

		bitboard = new Bitboard (boardWidth, boardHeight);
		board = new ChessPiece[boardHeight][];
		for (int i = 0; i < boardHeight; i++) { board[i] = new ChessPiece[boardWidth]; }
		currentPlayer = (fenParts.Length > 1 && fenParts[1] == "b") ? PlayerColor.Black : PlayerColor.White;

		foreach (char c in boardFEN) {
			if (c == '/') { row++; col = 0; } else if (char.IsDigit (c)) { col += int.Parse (c.ToString ()); } else {
				var pieceInfo = ChessPiece.FromFENChar (c, new Vector2I (col, row), this);
				if (pieceInfo != null && IsValidBoardPosition (col, row)) {
					bitboard.SetPiece (col, row, pieceInfo.GetPieceType (), pieceInfo.GetColor ());
					// Store the logical piece reference (will be replaced by sprite node in CreatePieceSprites)
					board[row][col] = pieceInfo;
				} else if (pieceInfo == null) { GD.PrintErr ($"Invalid FEN character: {c}"); }
				col++;
			}
		}
		GD.Print ("Finished creating starting layout (logical).");
	}

	private void CreatePieceSprites () {
		if (chessBoard == null) { GD.PrintErr ("CreatePieceSprites: ChessBoard is null!"); return; }

		// Clear existing visual pieces if any
		foreach (Node child in GetChildren ()) { if (child is ChessPiece) { child.QueueFree (); } }

		int sqSize = chessBoard.SquarePixelSize;
		if (sqSize <= 0) {
			GD.PrintErr ("CreatePieceSprites: Invalid SquarePixelSize obtained from ChessBoard!");
			sqSize = 64; // Fallback size
		}

		for (int y = 0; y < boardHeight; y++) {
			for (int x = 0; x < boardWidth; x++) {
				// Find piece info from bitboard (more reliable than initial logical board)
				PieceType type = PieceType.Pawn; // Default
				PlayerColor color = PlayerColor.White; // Default
				bool pieceFound = false;
				foreach (PlayerColor pCol in Enum.GetValues (typeof (PlayerColor))) {
					foreach (PieceType pType in Enum.GetValues (typeof (PieceType))) {
						if (bitboard.HasPiece (x, y, pType, pCol)) {
							type = pType;
							color = pCol;
							pieceFound = true;
							break;
						}
					}
					if (pieceFound) break;
				}

				if (pieceFound) {
					var pieceSprite = ChessPiece.FromFENChar (GetFENSymbol (type, color), new Vector2I (x, y), this);
					if (pieceSprite != null) {
						pieceSprite.Position = new Vector2 (x * sqSize, y * sqSize); // Assumes top-left origin
						pieceSprite.Scale = new Vector2 (PieceScale, PieceScale);
						AddChild (pieceSprite);
						// IMPORTANT: Update the logical board to hold the reference to the sprite node
						board[y][x] = pieceSprite;
					} else { GD.PrintErr ($"Failed to create sprite for {type} at ({x},{y})"); }
				} else {
					board[y][x] = null; // Ensure empty squares are null in the logical board
				}
			}
		}
		GD.Print ("Finished creating piece sprites.");
	}

	// --- AI Logic ---
	public override void _Process (double delta) {
		if (chessBoard == null || isAIThinking) return;

		bool isWhiteAITurn = currentPlayer == PlayerColor.White && whiteAI != null && (toggleWhiteAI?.IsToggled ?? false);
		bool isBlackAITurn = currentPlayer == PlayerColor.Black && blackAI != null && (toggleBlackAI?.IsToggled ?? false);

		if (isWhiteAITurn || isBlackAITurn) {
			if (!aiMovedThisTurn) {
				isAIThinking = true;
				aiMovedThisTurn = true;
				MoveAI ();
			}
		}
	}

	private async void MoveAI () {
		GD.Print ($"ChessEngine: {currentPlayer} AI is thinking...");
		Move bestMove = null;
		ChessAI currentAI = (currentPlayer == PlayerColor.White) ? whiteAI : blackAI;

		if (currentAI != null) {
			bestMove = await Task.Run (() => currentAI.GetBestMove ());
		}

		isAIThinking = false;

		if (bestMove != null && IsValidBoardPosition ((int) bestMove.From.X, (int) bestMove.From.Y) && IsValidBoardPosition ((int) bestMove.To.X, (int) bestMove.To.Y)) {
			GD.Print ($"ChessEngine: AI found best move: {bestMove.From} to {bestMove.To}");
			bool success = RequestMove ((int) bestMove.From.X, (int) bestMove.From.Y, (int) bestMove.To.X, (int) bestMove.To.Y);
			if (!success) {
				GD.PrintErr ($"ChessEngine: AI generated move from {bestMove.From} to {bestMove.To} was rejected by RequestMove!");
			}
		} else if (bestMove == null) { GD.PrintErr ($"ChessEngine: AI ({currentPlayer}) failed to find a valid move!"); } else { GD.PrintErr ($"ChessEngine: AI returned an invalid move: From {bestMove.From} To {bestMove.To}"); }
	}

	/// <summary>
	/// Makes a move on the logical board state for AI simulation.
	/// Does NOT affect visuals or main move history.
	/// Needs careful state management if used outside IsMoveLegal.
	/// </summary>
	public void MakeMove (Move move) {
		int fromX = (int) move.From.X;
		int fromY = (int) move.From.Y;
		int toX = (int) move.To.X;
		int toY = (int) move.To.Y;

		ChessPiece movingPiece = GetPiece (fromX, fromY);
		ChessPiece capturedPiece = move.CapturedPiece; // Use captured piece from Move object

		if (movingPiece == null) return; // Should not happen in valid simulation

		// Update Bitboard
		bitboard.ClearPosition (fromX, fromY, movingPiece.GetColor ());
		if (capturedPiece != null) bitboard.ClearPosition (toX, toY, capturedPiece.GetColor ());
		bitboard.SetPiece (toX, toY, movingPiece.GetPieceType (), movingPiece.GetColor ());

		// Update Board Array
		board[toY][toX] = movingPiece;
		board[fromY][fromX] = null;

		// Update Piece Internal State (Logical Position Only)
		movingPiece.UpdatePosition (new Vector2I (toX, toY));
	}

	/// <summary>
	/// Undoes the last move from the main move history stack.
	/// Reverses logical state changes and potentially visual changes (needs enhancement for visuals).
	/// </summary>
	public void UndoMove () {
		if (moveHistory.Count == 0) {
			// GD.Print("UndoMove: No move in history! (This is expected during initial move calculation)"); // Less alarming message
			return;
		}

		Move lastMove = moveHistory.Pop ();
		int fromX = (int) lastMove.From.X;
		int fromY = (int) lastMove.From.Y;
		int toX = (int) lastMove.To.X;
		int toY = (int) lastMove.To.Y;

		ChessPiece movingPiece = GetPiece (toX, toY); // Piece that moved TO the target square
		ChessPiece capturedPiece = lastMove.CapturedPiece; // Get the actual captured piece from history

		if (movingPiece == null) {
			GD.PrintErr ($"UndoMove: State inconsistency. No piece found at destination {toX},{toY} to undo. Move was {fromX},{fromY} -> {toX},{toY}");
			// Consider adding board state visualization here for debug
			return;
		}

		// --- Reverse Board Array Update ---
		board[fromY][fromX] = movingPiece;
		board[toY][toX] = capturedPiece; // Put captured piece back (can be null)

		// --- Reverse Bitboard Update ---
		bitboard.ClearPosition (toX, toY, movingPiece.GetColor ());
		bitboard.SetPiece (fromX, fromY, movingPiece.GetPieceType (), movingPiece.GetColor ());
		if (capturedPiece != null) {
			bitboard.SetPiece (toX, toY, capturedPiece.GetPieceType (), capturedPiece.GetColor ());
		}

		// --- Reverse Piece Internal State ---
		movingPiece.UpdatePosition (new Vector2I (fromX, fromY));
		movingPiece.DecrementMoveCount (); // Decrement move count

		// --- Restore Visuals (Needs Implementation for full undo) ---
		// 1. Move the 'movingPiece' sprite back visually
		// int sqSize = chessBoard.SquarePixelSize;
		// movingPiece.Position = new Vector2(fromX * sqSize, fromY * sqSize);
		// 2. If a piece was captured, need to re-add its node to the scene
		// if (capturedPiece != null) { AddChild(capturedPiece); capturedPiece.Position = new Vector2(toX * sqSize, toY * sqSize); }
		// For now, this UndoMove primarily supports AI simulation state reversal.

		// --- Restore Game State (castling rights, en passant) ---
	}

	// --- Evaluation (Simplified) ---
	public int EvaluateBoard (PlayerColor aiPlayer) {
		int score = 0;
		for (int x = 0; x < boardWidth; x++) {
			for (int y = 0; y < boardHeight; y++) {
				ChessPiece piece = GetPiece (x, y);
				if (piece != null) {
					int pieceValue = GetPieceValue (piece.GetPieceType ());
					if (piece.GetColor () == aiPlayer) score += pieceValue;
					else score -= pieceValue;
				}
			}
		}
		return score;
	}

	private int GetPieceValue (PieceType pieceType) {
		return pieceType
		switch {
			PieceType.Pawn => 100, PieceType.Knight => 320, PieceType.Bishop => 330,
				PieceType.Rook => 500, PieceType.Queen => 900, PieceType.King => 20000,
				_ => 0
		};
	}

	// --- Helper Methods ---
	private PlayerColor GetOpponent (PlayerColor player) => player == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;

	private Vector2I FindKing (PlayerColor player) {
		for (int y = 0; y < boardHeight; y++) {
			for (int x = 0; x < boardWidth; x++) {
				ChessPiece piece = GetPiece (x, y);
				if (piece != null && piece.GetPieceType () == PieceType.King && piece.GetColor () == player) {
					return new Vector2I (x, y);
				}
			}
		}
		GD.PrintErr ($"King not found for player {player}!");
		return new Vector2I (-1, -1);
	}

	private List<ChessPiece> GetAllPiecesOfColor (PlayerColor color) {
		List<ChessPiece> pieces = new List<ChessPiece> ();
		for (int y = 0; y < boardHeight; y++) {
			for (int x = 0; x < boardWidth; x++) {
				ChessPiece piece = GetPiece (x, y);
				if (piece != null && piece.GetColor () == color) {
					pieces.Add (piece);
				}
			}
		}
		return pieces;
	}
}