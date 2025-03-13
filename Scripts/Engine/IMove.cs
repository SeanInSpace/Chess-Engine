using System;
using System.Collections.Generic;
using Godot;

public interface IMove {
	bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece);
  List<Vector2> CalculateMoveOffsets();
}

public interface IMoveWithTargets : IMove {
    List<Vector2> CalculateMoveTargets(Vector2 piecePosition, Bitboard bitboard);
}
