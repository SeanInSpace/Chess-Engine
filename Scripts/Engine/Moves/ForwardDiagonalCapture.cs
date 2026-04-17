using System.Collections.Generic;

// Pawn-style diagonal capture: up to `distance` squares forward and the same
// distance sideways onto an enemy piece. (For standard pawns, distance == 1.)
//
// Skips back-rank captures — those require promotion and are handled by
// PromotionMove.
//
// Attacks both forward diagonals up to `distance` regardless of occupancy
// — this is what makes a pawn's diagonal squares "attacked" even when empty.
public class ForwardDiagonalCapture : IMove {
	private readonly int distance;

	public ForwardDiagonalCapture (int distance) {
		this.distance = distance;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		int forward = mover.Color == PieceColor.White ? +1 : -1;
		int backRank = mover.Color == PieceColor.White ? board.Height - 1 : 0;

		foreach (int sideways in new[] { -1, +1 }) {
			for (int step = 1; step <= distance; step++) {
				var target = from.Offset (sideways * step, forward * step);
				if (!board.InBounds (target)) break;
				if (target.Y == backRank) break; // promotion territory
				var occupant = board.GetPiece (target);
				if (occupant == null) continue;
				if (occupant.Color != mover.Color) {
					yield return new CaptureMove (from, target, mover, occupant);
				}
				break;
			}
		}
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		int forward = mover.Color == PieceColor.White ? +1 : -1;

		foreach (int sideways in new[] { -1, +1 }) {
			for (int step = 1; step <= distance; step++) {
				var target = from.Offset (sideways * step, forward * step);
				if (!board.InBounds (target)) break;
				yield return target; // attack squares include back rank
				if (board.GetPiece (target) != null) break;
			}
		}
	}
}
