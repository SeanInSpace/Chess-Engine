using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Implements a pawn's forward diagonal capture. This is a non-sliding move.
/// </summary>
public class ForwardDiagonalCapture : IMove {
    public IEnumerable<Vector2I> GenerateValidMoves (Vector2I startPos, ChessPiece piece, ChessEngine engine) {
        PlayerColor pieceColor = piece.GetColor ();
        int forwardDirection = (pieceColor == PlayerColor.White) ? -1 : 1;

        var directions = new Vector2I[] { new Vector2I (-1, forwardDirection), new Vector2I (1, forwardDirection) };

        foreach (var direction in directions) {
            var targetPos = startPos + direction;
            if (engine.IsValidBoardPosition (targetPos.X, targetPos.Y)) {
                ChessPiece targetPiece = engine.GetPiece (targetPos.X, targetPos.Y);
                if (targetPiece != null && targetPiece.GetColor () != pieceColor) {
                    yield return targetPos;
                }
            }
        }
    }
}