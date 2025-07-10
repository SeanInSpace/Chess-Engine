using System;
using System.Collections.Generic; // Added using directive
using Godot;

public class OrthogonalMove : BaseSlidingMove, IMove {
  public OrthogonalMove (int distance) : base (distance) { }

  public IEnumerable<Vector2I> GenerateValidMoves (Vector2I startPos, ChessPiece piece, ChessEngine engine) {
    var directions = new Vector2I[] { new Vector2I (0, 1), new Vector2I (0, -1), new Vector2I (1, 0), new Vector2I (-1, 0) };
    foreach (var direction in directions) {
      for (int i = 1; i <= _maxDistance; i++) {
        var targetPos = startPos + direction * i;
        if (!engine.IsValidBoardPosition (targetPos.X, targetPos.Y)) break;
        if (engine.GetPiece (targetPos.X, targetPos.Y) != null) break;
        yield return targetPos;
      }
    }
  }
}