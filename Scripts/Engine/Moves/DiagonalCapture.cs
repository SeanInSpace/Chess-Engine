using System;
using System.Collections.Generic;
using Godot;

public class DiagonalCapture : IMove {
	private readonly int distance;

	public DiagonalCapture (int distance) {
		this.distance = distance;
	}

	public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece) {
		int currentX = (int) currentPosition.X;
		int currentY = (int) currentPosition.Y;
		int newX = (int) newPosition.X;
		int newY = (int) newPosition.Y;
		PlayerColor pieceColor = piece.GetColor(); // Use piece.GetColor()

		return currentPosition != newPosition &&
			IsMovingDiagonally (currentX, newX, currentY, newY) &&
			IsMovingWithinDistance (newY, currentY) &&
			!IsPieceBlockingPath (currentX, newX, currentY, newY, bitboard) && // Modified for Bitboard
			IsValidTarget (newX, newY, bitboard, pieceColor); // Modified for Bitboard
	}

	private static bool IsMovingDiagonally (int currentX, int newX, int currentY, int newY) {
		return Math.Abs (currentX - newX) == Math.Abs (currentY - newY);
	}

	private bool IsMovingWithinDistance (int newY, int currentY) {
		return Math.Abs (newY - currentY) <= distance;
	}

	private static bool IsPieceBlockingPath (int currentX, int newX, int currentY, int newY, Bitboard bitboard) // Modified for Bitboard
	{
		int xDirection = newX > currentX ? 1 : -1;
		int yDirection = newY > currentY ? 1 : -1;

		int x = currentX + xDirection;
		int y = currentY + yDirection;

		while (x != newX && y != newY) {
			if (bitboard.HasAnyPiece (x, y, PlayerColor.White) || bitboard.HasAnyPiece (x, y, PlayerColor.Black)) return true; // Modified for Bitboard
			x += xDirection;
			y += yDirection;
		}
		return false; // No piece blocking path
	}

	private bool IsValidTarget (int newX, int newY, Bitboard bitboard, PlayerColor pieceColor) // Modified for Bitboard
	{
		// Modified for Bitboard target validation
		PlayerColor targetPieceColor = bitboard.GetPieceColor(newX, newY);
		return targetPieceColor != pieceColor;
	}
    public List<Vector2> CalculateMoveOffsets()
    {
        return new List<Vector2>
        {
            new Vector2(-1, -1), // Down-left
            new Vector2(-1, 1),  // Up-left
            new Vector2(1, -1),  // Down-right
            new Vector2(1, 1)   // Up-right
        };
    }
}
