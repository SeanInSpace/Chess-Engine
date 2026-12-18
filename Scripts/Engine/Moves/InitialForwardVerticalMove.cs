using System.Collections.Generic;
using System.Linq;

// First-move-only multi-square forward push (the pawn's two-square jump).
// Emits a DoublePawnPushAction instead of a SimpleMove so the en-passant
// target is set on the board.
public class InitialForwardVerticalMove : IMove {
	private readonly int distance;

	public InitialForwardVerticalMove (int distance) {
		this.distance = distance;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;
		if (mover.MoveCount > 0) yield break;

		// Must be on the home rank for the piece's color. This prevents
		// FEN-placed pawns on non-starting ranks from double-jumping (they
		// have MoveCount=0 but aren't actually unmoved).
		int startRank = mover.Color == PieceColor.White ? 1 : board.Height - 2;
		if (from.Y != startRank) yield break;

		int forward = mover.Color == PieceColor.White ? +1 : -1;

		// Path including destination must be entirely empty.
		for (int step = 1; step <= distance; step++) {
			var sq = from.Offset (0, forward * step);
			if (!board.InBounds (sq)) yield break;
			if (board.GetPiece (sq) != null) yield break;
		}

		var target = from.Offset (0, forward * distance);
		// The skipped square is one step forward from origin (where the pawn
		// "passed through"). This becomes the en-passant target.
		var skipped = from.Offset (0, forward);

		yield return new DoublePawnPushAction (from, target, mover, skipped);
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) =>
		Enumerable.Empty<Position> ();
}
