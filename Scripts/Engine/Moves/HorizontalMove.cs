using System;
using System.Collections.Generic;
using Godot;

public class HorizontalMove : BaseSlidingMove, IMove {
    public HorizontalMove (int distance) : base (distance) { }

    public IEnumerable<Vector2I> GenerateValidMoves (Vector2I startPos, ChessPiece piece, ChessEngine engine) {
        var directions = new Vector2I[] { new Vector2I (1, 0), new Vector2I (-1, 0) };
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