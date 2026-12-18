using System.Collections.Generic;
using System.Linq;

// Slides any number of squares (up to `distance`) along a single axis to an
// empty square. No capture — pair with OrthogonalCapture.
//
// Pure movement primitive: threatens no squares (attack/defense is the
// capture primitive's job).
public class OrthogonalMove : IMove {
	private static readonly (int dx, int dy)[] Directions = {
		(1, 0), (-1, 0), (0, 1), (0, -1)
	};

	private readonly int distance;

	public OrthogonalMove (int distance) {
		this.distance = distance;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		foreach (var (dx, dy) in Directions) {
			for (int step = 1; step <= distance; step++) {
				var target = from.Offset (dx * step, dy * step);
				if (!board.InBounds (target)) break;
				if (board.GetPiece (target) != null) break; // blocked
				yield return new SimpleMove (from, target, mover);
			}
		}
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) =>
		Enumerable.Empty<Position> ();
}
