using System;
using System.Collections.Generic;
using Godot;

public interface IMove {
  // Added ChessEngine parameter
  bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece, ChessEngine engine);
  List<Vector2> CalculateMoveOffsets ();
}

// Interface for moves that might have specific target calculation logic (optional)
public interface IMoveWithTargets : IMove {
  List<Vector2> CalculateMoveTargets (Vector2 piecePosition, Bitboard bitboard);
}