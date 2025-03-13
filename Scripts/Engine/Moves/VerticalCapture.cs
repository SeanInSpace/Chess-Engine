using System.Collections.Generic;
using Godot;

public class VerticalCapture : IMove {
  public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece) {
    int currentX = (int) currentPosition.X;
    int currentY = (int) currentPosition.Y;
    int newX = (int) newPosition.X;
    int newY = (int) newPosition.Y;
    PlayerColor pieceColor = piece.GetColor();

    if (currentX != newX) return false; // Must be vertical move

    // Check for path obstruction and capture logic
    int stepY = newY > currentY ? 1 : -1;
    for (int y = currentY + stepY; y != newY; y += stepY) {
      if (bitboard.HasAnyPiece(currentX, y, PlayerColor.White) || bitboard.HasAnyPiece(currentX, y, PlayerColor.Black)) {
        return false; // Path is obstructed
      }
    }

    // Check if the target square has an opponent's piece for capture
    if (bitboard.HasAnyPiece(newX, newY, pieceColor == PlayerColor.White ? PlayerColor.Black : PlayerColor.White)) {
      return true; // Valid capture
    }

    return false; // Not a valid vertical capture
  }
      public List<Vector2> CalculateMoveOffsets()
    {
        return new List<Vector2>
        {
            new Vector2(0, 1), // Down capture
            new Vector2(0, -1) // Up capture
        };
    }
}
