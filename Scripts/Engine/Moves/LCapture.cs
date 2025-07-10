using System;
using System.Collections.Generic; // Added using directive
using Godot;
public class LCapture : IMove {
  public IEnumerable<Vector2I> GenerateValidMoves (Vector2I startPos, ChessPiece piece, ChessEngine engine) {
    var offsets = new Vector2I[] {
      new Vector2I (1, 2), new Vector2I (1, -2), new Vector2I (-1, 2), new Vector2I (-1, -2),
      new Vector2I (2, 1), new Vector2I (2, -1), new Vector2I (-2, 1), new Vector2I (-2, -1)
    };

    foreach (var offset in offsets) {
      var targetPos = startPos + offset;
      if (engine.IsValidBoardPosition (targetPos.X, targetPos.Y)) {
        var targetPiece = engine.GetPiece (targetPos.X, targetPos.Y);
        if (targetPiece != null && targetPiece.GetColor () != piece.GetColor ()) {
          yield return targetPos;
        }
      }
    }
  }
}