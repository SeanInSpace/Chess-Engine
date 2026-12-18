using System.Collections.Generic;
using System.Linq;

// Handles pawn promotion: when a pawn is on the penultimate rank, this
// primitive generates one PromotionAction per promotion option for both the
// forward push and the diagonal captures to the back rank.
//
// ForwardMove and ForwardDiagonalCapture skip the back rank to avoid
// emitting non-promotion SimpleMoves there; this primitive fills that gap.
public class PromotionMove : IMove {
	private static readonly string[] DefaultOptions = { "Queen", "Rook", "Bishop", "Knight" };
	private readonly string[] promotionOptions;

	public PromotionMove (string[] options = null) {
		promotionOptions = options ?? DefaultOptions;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		int forward = mover.Color == PieceColor.White ? +1 : -1;
		int backRank = mover.Color == PieceColor.White ? board.Height - 1 : 0;

		// Must be on the penultimate rank.
		if (from.Y + forward != backRank) yield break;

		var pushTarget = from.Offset (0, forward);

		// Forward push to back rank (no capture).
		if (board.InBounds (pushTarget) && board.GetPiece (pushTarget) == null) {
			foreach (var id in promotionOptions) {
				yield return new PromotionAction (from, pushTarget, mover, null, id, mover.Color);
			}
		}

		// Diagonal captures to back rank.
		foreach (int dx in new[] { -1, +1 }) {
			var capTarget = from.Offset (dx, forward);
			if (!board.InBounds (capTarget)) continue;
			var victim = board.GetPiece (capTarget);
			if (victim == null || victim.Color == mover.Color) continue;
			foreach (var id in promotionOptions) {
				yield return new PromotionAction (from, capTarget, mover, victim, id, mover.Color);
			}
		}
	}

	// Attack squares are the same as ForwardDiagonalCapture on the back rank
	// — already covered by that primitive, so no duplication.
	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) =>
		Enumerable.Empty<Position> ();
}
