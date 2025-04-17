using System;
using System.Collections.Generic;
using Godot;

public class ForwardMove : IMove {
	private int distance;

	public ForwardMove (int distance) {
		this.distance = distance;
	}

	public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece, ChessEngine engine) {
		if (currentPosition == newPosition) return false; // The positions are the same
		int currentX = (int) currentPosition.X;
		int currentY = (int) currentPosition.Y;
		int newX = (int) newPosition.X;
		int newY = (int) newPosition.Y;

		// Must move on the same file (column)
		if (currentX != newX) return false;

		PlayerColor pieceColor = piece.GetColor ();
		int direction = (pieceColor == PlayerColor.White) ? -1 : 1; // -1 for white (up), 1 for black (down)
		int expectedYChange = direction * distance;

		// Move must be exactly the expected distance in the correct direction
		if ((newY - currentY) != expectedYChange) return false;

		// Cannot move to a square occupied by any piece
		if (bitboard.HasAnyPiece (newX, newY, PlayerColor.White) || bitboard.HasAnyPiece (newX, newY, PlayerColor.Black)) return false;

		return true;
	}

	public List<Vector2> CalculateMoveOffsets () {
		List<Vector2> moveOffsets = new List<Vector2> ();

		// This method needs to return offsets for both colors
		// The actual direction is determined in IsValidMove based on the piece color
		moveOffsets.Add (new Vector2 (0, -distance)); // White direction
		moveOffsets.Add (new Vector2 (0, distance)); // Black direction

		return moveOffsets;
	}
}