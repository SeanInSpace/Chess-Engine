using System;
using System.Collections.Generic; // Added using directive
using Godot;

public class InitialForwardVerticalMove : IMove {
	private int distance;

	public InitialForwardVerticalMove (int distance) {
		this.distance = distance;
	}

	public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece) {
		int currentX = (int) currentPosition.X;
		int currentY = (int) currentPosition.Y;
		int newX = (int) newPosition.X;
		int newY = (int) newPosition.Y;
		//ChessPiece currentPiece = engine.GetPiece (currentX, currentY); // No longer needed
		PlayerColor pieceColor = piece.GetColor();

		return currentPosition != newPosition &&
			IsFirstMove (piece) && // Pass ChessPiece instance
			IsMovingInCorrectDirection (newY, currentY, pieceColor) &&
			IsMovingWithinDistance (newY, currentY) &&
			!IsPieceBlockingPath (currentX, currentY, newY, bitboard) && // Modified for Bitboard
			IsValidTarget (newX, newY, bitboard); // Modified for Bitboard

	}
	private static bool IsFirstMove (ChessPiece piece) { // Receive ChessPiece parameter
		return piece.GetMoveCount () == 0; // Check move count using piece parameter
		//return true; // Placeholder: always true for now
	}

	private bool IsMovingInCorrectDirection (int newY, int currentY, PlayerColor pieceColor) {
		int expectedYChange = pieceColor == PlayerColor.White ? -distance : distance;
		return (pieceColor == PlayerColor.White && (newY - currentY) == expectedYChange) || (pieceColor == PlayerColor.Black && (newY - currentY) == expectedYChange);
	}
	private bool IsMovingWithinDistance (int newY, int currentY) {
		return Math.Abs (newY - currentY) <= distance;
	}
	private static bool IsPieceBlockingPath (int currentX, int currentY, int newY, Bitboard bitboard) // Modified for Bitboard
	{
		int yDirection = newY > currentY ? 1 : -1;

		int y = currentY + yDirection;

		while (y != newY) {
			if (bitboard.HasAnyPiece (currentX, y, PlayerColor.White) || bitboard.HasAnyPiece (currentX, y, PlayerColor.Black)) return true; // Modified for Bitboard
			y += yDirection;
		}

		return false;
	}
		private static bool IsValidTarget (int newX, int newY, Bitboard bitboard) // Modified for Bitboard
		{
			// Modified for Bitboard target validation
			return !(bitboard.HasAnyPiece (newX, newY, PlayerColor.White) || bitboard.HasAnyPiece (newX, newY, PlayerColor.Black));
		}

   public List<Vector2> CalculateMoveOffsets()
    {
        List<Vector2> moveOffsets = new List<Vector2>();
        int direction = (distance > 0) ? -1 : 1; // Adjust direction based on distance, -1 for white, 1 for black
        moveOffsets.Add(new Vector2(0, direction * Math.Abs(distance))); // Forward move
        moveOffsets.Add(new Vector2(0, direction * Math.Abs(distance) * 2)); // Initial double move
        return moveOffsets;
    }
}
