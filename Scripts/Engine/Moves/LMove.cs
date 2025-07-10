using System;
using System.Collections.Generic;
using Godot;
public class LMove : IMove {
  public IEnumerable<Vector2I> GenerateValidMoves (Vector2I startPos, ChessPiece piece, ChessEngine engine) {
    var offsets = new Vector2I[] {
      new Vector2I (1, 2), new Vector2I (1, -2), new Vector2I (-1, 2), new Vector2I (-1, -2),
      new Vector2I (2, 1), new Vector2I (2, -1), new Vector2I (-2, 1), new Vector2I (-2, -1)
    };

    foreach (var offset in offsets) {
      var targetPos = startPos + offset;
      if (engine.IsValidBoardPosition (targetPos.X, targetPos.Y) && engine.GetPiece (targetPos.X, targetPos.Y) == null) {
        yield return targetPos;
      }
    }
  }
}