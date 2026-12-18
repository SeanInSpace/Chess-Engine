using System.Collections.Generic;
using System.Linq;

// Pawn-style forward push. Direction is determined by the moving piece's
// color (white = +Y, black = -Y) since white starts at low Y. Stops at the
// first occupied square (no capture). Pure movement — no attacks.
//
// Skips the back rank — reaching the back rank requires promotion, which is
// handled by PromotionMove.
public class ForwardMove : IMove {
	private readonly int distance;

	public ForwardMove (int distance) {
		this.distance = distance;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		int forward = mover.Color == PieceColor.White ? +1 : -1;
		int backRank = mover.Color == PieceColor.White ? board.Height - 1 : 0;

		for (int step = 1; step <= distance; step++) {
			var target = from.Offset (0, forward * step);
			if (!board.InBounds (target)) yield break;
			if (target.Y == backRank) yield break; // promotion territory
			if (board.GetPiece (target) != null) yield break;
			yield return new SimpleMove (from, target, mover);
		}
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) =>
		Enumerable.Empty<Position> ();
}
