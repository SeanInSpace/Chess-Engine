using System;
using System.Collections.Generic;
using Godot;

public class VerticalMove : IMove {
  public VerticalMove () { }

  public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece) {
    if (currentPosition == newPosition) return false; // The positions are the same

    int currentX = (int) currentPosition.X;
    int currentY = (int) currentPosition.Y;
    int newX = (int) newPosition.X;
    int newY = (int) newPosition.Y;

    // Check if the new location has a piece, if so return false
    //if (engine.GetPiece (newX, newY) != null) return false; // No longer needed
    if (bitboard.HasAnyPiece (newX, newY, PlayerColor.White) || bitboard.HasAnyPiece (newX, newY, PlayerColor.Black)) return false; // Modified for Bitboard

    if (currentX != newX) return false; // Not moving vertically
    if (IsPieceBlockingPath (currentX, currentY, newY, bitboard)) return false; // There is a piece blocking the path // Modified for Bitboard

    return true;
  }

  private static bool IsPieceBlockingPath (int currentX, int currentY, int newY, Bitboard bitboard) // Modified for Bitboard
  {
    int start = Math.Min (currentY, newY) + 1;
    int end = Math.Max (currentY, newY);
    //GD.Print ("start: " + start + ", end: " + end); // Debug print

    for (int i = start; i < end; i++) {
      if (bitboard.HasAnyPiece (currentX, i, PlayerColor.White) || bitboard.HasAnyPiece (currentX, i, PlayerColor.Black)) return true; // Modified for Bitboard
    }
    return false;
  }

    public List<Vector2> CalculateMoveOffsets()
    {
        return new List<Vector2>
        {
            new Vector2(0, -1), // Down
            new Vector2(0, 1)  // Up
        };
    }
}
