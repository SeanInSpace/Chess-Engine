    using System.Collections.Generic;
    using System;
    using Godot;

    public class InitialForwardVerticalMove : IMove {
    	private readonly int distance; // Should be 2 for standard chess

    	public InitialForwardVerticalMove (int distance) {
    		this.distance = distance; // Store the specific distance (e.g., 2)
    	}

    	// Updated signature to include engine
    	public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece, ChessEngine engine) {
    		int currentX = (int) currentPosition.X;
    		int currentY = (int) currentPosition.Y;
    		int newX = (int) newPosition.X;
    		int newY = (int) newPosition.Y;
    		PlayerColor pieceColor = piece.GetColor ();

    		// Debugging specific issue for Black Pawns
    		// if (pieceColor == PlayerColor.Black && piece.GetBoardPositionI() == new Vector2I(currentX, 1)) { // Assuming black starts at row 1
    		//     GD.Print($"Checking Initial Move for Black Pawn at ({currentX},{currentY}) to ({newX},{newY}):");
    		//     GD.Print($"  IsFirstMove: {IsFirstMove(piece)} (MoveCount: {piece.GetMoveCount()})");
    		//     GD.Print($"  IsMovingInCorrectDirection: {IsMovingInCorrectDirection(newY, currentY, pieceColor)}");
    		//     GD.Print($"  IsMovingCorrectDistance: {IsMovingCorrectDistance(newY, currentY)}"); // Added specific distance check
    		//     GD.Print($"  IsPieceBlockingPath: {IsPieceBlockingPath(currentX, currentY, newY, bitboard)}");
    		//     GD.Print($"  IsValidTarget: {IsValidTarget(newX, newY, bitboard)}");
    		// }

    		return currentPosition != newPosition &&
    			currentX == newX && // Must be vertical
    			IsFirstMove (piece) &&
    			IsMovingInCorrectDirection (newY, currentY, pieceColor) &&
    			IsMovingCorrectDistance (newY, currentY) && // Check if it moved exactly 'distance' squares
    			!IsPieceBlockingPath (currentX, currentY, newY, bitboard) &&
    			IsValidTarget (newX, newY, bitboard); // Target must be empty

    	}
    	private static bool IsFirstMove (ChessPiece piece) {
    		return piece.GetMoveCount () == 0;
    	}

    	private bool IsMovingInCorrectDirection (int newY, int currentY, PlayerColor pieceColor) {
    		// White moves negative Y, Black moves positive Y in typical Godot coords
    		int direction = pieceColor == PlayerColor.White ? -1 : 1;
    		return (newY - currentY) * direction > 0; // Check if moving in the correct general direction
    	}

    	// Added check for exact distance
    	private bool IsMovingCorrectDistance (int newY, int currentY) {
    		return Math.Abs (newY - currentY) == distance;
    	}

    	private static bool IsPieceBlockingPath (int currentX, int currentY, int newY, Bitboard bitboard) {
    		int yDirection = newY > currentY ? 1 : -1;
    		// Check the square(s) *between* current and new
    		for (int y = currentY + yDirection; y != newY; y += yDirection) {
    			if (bitboard.HasAnyPiece (currentX, y, PlayerColor.White) || bitboard.HasAnyPiece (currentX, y, PlayerColor.Black)) return true;
    		}
    		return false;
    	}
    	private static bool IsValidTarget (int newX, int newY, Bitboard bitboard) {
    		// Target square must be empty for this move
    		return !(bitboard.HasAnyPiece (newX, newY, PlayerColor.White) || bitboard.HasAnyPiece (newX, newY, PlayerColor.Black));
    	}

    	public List<Vector2> CalculateMoveOffsets () {
    		// This move *only* represents the initial two-step option.
    		// Return offsets for moving 'distance' squares in both Y directions.
    		// IsValidMove will filter based on color, first move status, path blocking, etc.
    		return new List<Vector2> {
    			new Vector2 (0, distance), // e.g., (0, 2) for Black
    			new Vector2 (0, -distance) // e.g., (0, -2) for White
    		};
    	}
    }