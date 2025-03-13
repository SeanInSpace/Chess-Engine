using System.Collections.Generic; // Added using directive
using Godot;

public class HorizontalCapture : IMove {
	public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece) {
		int currentX = (int) currentPosition.X;
		int currentY = (int) currentPosition.Y;
		int newX = (int) newPosition.X;
		int newY = (int) newPosition.Y;
		PlayerColor pieceColor = piece.GetColor();

		if (currentY != newY) return false; // Must be horizontal move

		// Check for path obstruction and capture logic
		int stepX = newX > currentX ? 1 : -1;
		for (int x = currentX + stepX; x != newX; x += stepX) {
			if (bitboard.HasAnyPiece(x, currentY, PlayerColor.White) || bitboard.HasAnyPiece(x, currentY, PlayerColor.Black)) {
				return false; // Path is obstructed
			}
		}

		// Check if the target square has an opponent's piece for capture
		if (bitboard.HasAnyPiece(newX, newY, pieceColor == PlayerColor.White ? PlayerColor.Black : PlayerColor.White)) {
			return true; // Valid capture
		}

		return false; // Not a valid horizontal capture
	}
	    public List<Vector2> CalculateMoveOffsets()
	   {
	       List<Vector2> moveOffsets = new List<Vector2>();
	       moveOffsets.Add(new Vector2(1, 0)); // Right capture
	       moveOffsets.Add(new Vector2(-1, 0)); // Left capture
	       return moveOffsets;
	   }
}
