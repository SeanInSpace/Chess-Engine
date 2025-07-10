using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Implements a non-sliding forward move (e.g., for a Pawn's initial two-square move).
/// The piece moves a fixed distance forward to an empty square.
/// </summary>
public class ForwardMove : IMove {
	private readonly int _distance;

	public ForwardMove (int distance) {
		// We can keep this simple, as a forward move will always be at least 1.
		_distance = distance;
	}

	/// <summary>
	/// Generates the valid forward move from a given starting position.
	/// </summary>
	public IEnumerable<Vector2I> GenerateValidMoves (Vector2I startPos, ChessPiece piece, ChessEngine engine) {
		// 1. Determine the forward direction based on the piece's color.
		PlayerColor pieceColor = piece.GetColor ();
		int direction = (pieceColor == PlayerColor.White) ? -1 : 1; // White moves towards lower Y, Black towards higher Y.

		// 2. Calculate the single potential target square.
		var targetPos = new Vector2I (startPos.X, startPos.Y + (direction * _distance));

		// 3. Validate the target position.
		// Is the target on the board?
		if (engine.IsValidBoardPosition (targetPos.X, targetPos.Y)) {
			// Is the target square empty?
			if (engine.GetPiece (targetPos.X, targetPos.Y) == null) {
				// 4. If all checks pass, this is a valid move.
				yield return targetPos;
			}
		}
	}
}