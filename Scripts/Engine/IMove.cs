using System.Collections.Generic;
using Godot;

// 1. The New IMove Interface
public interface IMove {
  /// <summary>
  /// Generates all valid moves from a given starting position according to this move's rules.
  /// </summary>
  IEnumerable<Vector2I> GenerateValidMoves (Vector2I startPos, ChessPiece piece, ChessEngine engine);
}