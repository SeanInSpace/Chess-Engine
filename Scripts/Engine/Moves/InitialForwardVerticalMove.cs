using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Implements a pawn's initial two-square move. This is a non-sliding move.
/// </summary>
public class InitialForwardVerticalMove : IMove {
	public IEnumerable<Vector2I> GenerateValidMoves (Vector2I startPos, ChessPiece piece, ChessEngine engine) {
		PlayerColor pieceColor = piece.GetColor ();
		int forwardDirection = (pieceColor == PlayerColor.White) ? -1 : 1;

		var pathPos = new Vector2I (startPos.X, startPos.Y + forwardDirection);
		var targetPos = new Vector2I (startPos.X, startPos.Y + (forwardDirection * 2));

		if (engine.IsValidBoardPosition (targetPos.X, targetPos.Y) &&
			engine.GetPiece (pathPos.X, pathPos.Y) == null &&
			engine.GetPiece (targetPos.X, targetPos.Y) == null) {
			yield return targetPos;
		}
	}
}