using System.Collections.Generic;
using System.Linq;

// Slides up to `distance` squares along a diagonal to an empty square.
// Pure movement — see OrthogonalMove for the rationale on no attacks.
public class DiagonalMove : IMove {
	private static readonly (int dx, int dy)[] Directions = {
		(1, 1), (1, -1), (-1, 1), (-1, -1)
	};

	private readonly int distance;

	public DiagonalMove (int distance) {
		this.distance = distance;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		foreach (var (dx, dy) in Directions) {
			for (int step = 1; step <= distance; step++) {
				var target = from.Offset (dx * step, dy * step);
				if (!board.InBounds (target)) break;
				if (board.GetPiece (target) != null) break;
				yield return new SimpleMove (from, target, mover);
			}
		}
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) =>
		Enumerable.Empty<Position> ();
}
