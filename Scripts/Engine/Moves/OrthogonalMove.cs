using System;
using System.Collections.Generic; // Added using directive
using Godot;

public class OrthogonalMove : IMove {
  private readonly int distance;

  public OrthogonalMove (int distance) {
    this.distance = distance;
  }

  public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece) {
    if (currentPosition == newPosition) return false; // The positions are the same

    int currentX = (int) currentPosition.X;
    int currentY = (int) currentPosition.Y;
    int newX = (int) newPosition.X;
    int newY = (int) newPosition.Y;

    return currentPosition != newPosition &&
      IsMovingOrthogonally (currentX, newX, currentY, newY) &&
      IsMovingWithinDistance (newY, currentY) &&
      !IsPieceBlockingPath (currentX, newX, currentY, newY, bitboard) && // Modified for Bitboard
      IsValidTarget (newX, newY, bitboard); // Modified for Bitboard
  }

  private static bool IsMovingOrthogonally (int currentX, int newX, int currentY, int newY) {
    return currentX == newX || currentY == newY;
  }

  private bool IsMovingWithinDistance (int newY, int currentY) {
    return Math.Abs (newY - currentY) <= distance;
  }

  private static bool IsPieceBlockingPath (int currentX, int newX, int currentY, int newY, Bitboard bitboard) // Modified for Bitboard
  {
    int xDirection = newX > currentX ? 1 : -1;
    int yDirection = newY > currentY ? 1 : -1;

    // If moving along the x-axis
    if (currentY == newY) {
      for (int x = currentX + xDirection; x != newX; x += xDirection) {
        if (bitboard.HasAnyPiece (x, currentY, PlayerColor.White) || bitboard.HasAnyPiece (x, currentY, PlayerColor.Black)) { // Modified for Bitboard
          return true;
        }
      }
    }
    // If moving along the y-axis
    else if (currentX == newX) {
      for (int y = currentY + yDirection; y != newY; y += yDirection) {
        if (bitboard.HasAnyPiece (currentX, y, PlayerColor.White) || bitboard.HasAnyPiece (currentX, y, PlayerColor.Black)) { // Modified for Bitboard
          return true;
        }
      }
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
        return new List<Vector2>
        {
            new Vector2(0, -1), // Down
            new Vector2(0, 1),  // Up
            new Vector2(-1, 0), // Left
            new Vector2(1, 0)   // Right
        };
    }
}
