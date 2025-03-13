using System;
using System.Collections.Generic; // Added using directive
using Godot;
public class LCapture : IMove {
  private int forward;
  private int sideways;

  public LCapture (int forward, int sideways) {
    this.forward = forward;
    this.sideways = sideways;
  }

  public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece) {
    int currentX = (int) currentPosition.X;
    int currentY = (int) currentPosition.Y;
    int newX = (int) newPosition.X;
    int newY = (int) newPosition.Y;
    //ChessPiece currentPiece = engine.GetPiece (currentX, currentY); // No longer needed
    //ChessPiece targetPiece = engine.GetPiece (newX, newY); // No longer needed

    return currentPosition != newPosition &&
      IsMovingInLShape (currentX, newX, currentY, newY) && IsValidTarget (newX, newY, bitboard, piece.GetColor());
  }

  private bool IsMovingInLShape (int currentX, int newX, int currentY, int newY) {
    return (Math.Abs (newX - currentX) == forward && Math.Abs (newY - currentY) == sideways) ||
      (Math.Abs (newX - currentX) == sideways && Math.Abs (newY - currentY) == forward);
  }

  private bool IsValidTarget (int newX, int newY, Bitboard bitboard, PlayerColor pieceColor) {
  PlayerColor targetPieceColor = bitboard.GetPieceColor(newX, newY);
  return targetPieceColor != pieceColor;
 }

  public List<Vector2> CalculateMoveOffsets()
    {
        List<Vector2> moveOffsets = new List<Vector2>();
        moveOffsets.Add(new Vector2(1, 2));
        moveOffsets.Add(new Vector2(1, -2));
        moveOffsets.Add(new Vector2(-1, 2));
        moveOffsets.Add(new Vector2(-1, -2));
        moveOffsets.Add(new Vector2(2, 1));
        moveOffsets.Add(new Vector2(2, -1));
        moveOffsets.Add(new Vector2(-2, 1));
        moveOffsets.Add(new Vector2(-2, -1));
        return moveOffsets;
    }
}
