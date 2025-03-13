using System;
using System.Collections.Generic;
using Godot;
public class LMove : IMove {
  private int forward;
  private int sideways;

  public LMove (int forward, int sideways) {
    this.forward = forward;
    this.sideways = sideways;
  }

  public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece) {
    if (currentPosition == newPosition) return false;

    int currentX = (int) currentPosition.X;
    int currentY = (int) currentPosition.Y;
    int newX = (int) newPosition.X;
    int newY = (int) newPosition.Y;

    return IsValidLMove (currentX, currentY, newX, newY) && IsValidTarget (newX, newY, bitboard, piece.GetColor());
  }

  private bool IsValidLMove (int currentX, int currentY, int newX, int newY) {
    int deltaX = Math.Abs (newX - currentX);
    int deltaY = Math.Abs (newY - currentY);

    return (deltaX == 1 && deltaY == 2) || (deltaX == 2 && deltaY == 1);
  }

  private bool IsValidTarget (int newX, int newY, Bitboard bitboard, PlayerColor pieceColor) {
    return !(bitboard.HasAnyPiece (newX, newY, PlayerColor.White) || bitboard.HasAnyPiece (newX, newY, PlayerColor.Black));
  }
    public List<Vector2> CalculateMoveOffsets()
    {
        return new List<Vector2>
        {
            new Vector2(-2, -1), // Down 2, Left 1
            new Vector2(-2, 1),  // Down 2, Right 1
            new Vector2(-1, -2), // Down 1, Left 2
            new Vector2(-1, 2),  // Down 1, Right 2
            new Vector2(1, -2),  // Up 1, Left 2
            new Vector2(1, 2),   // Up 1, Right 2
            new Vector2(2, -1),  // Up 2, Left 1
            new Vector2(2, 1)    // Up 2, Right 1
        };
    }
}
