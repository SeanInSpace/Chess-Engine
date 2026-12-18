using System.Collections.Generic;

// Slides up to `distance` squares along a single axis to capture an enemy
// piece. The first non-empty square in each direction is the only capture
// candidate; pieces beyond it are blocked.
//
// Attacks every square on each ray up to and including the first piece
// encountered (own or enemy). Friendly pieces are still "defended" by the
// attack relation — important for "can the king capture this attacker"
// queries during check evasion.
public class OrthogonalCapture : IMove {
	private static readonly (int dx, int dy)[] Directions = {
		(1, 0), (-1, 0), (0, 1), (0, -1)
	};

	private readonly int distance;

	public OrthogonalCapture (int distance) {
		this.distance = distance;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		foreach (var (dx, dy) in Directions) {
			for (int step = 1; step <= distance; step++) {
				var target = from.Offset (dx * step, dy * step);
				if (!board.InBounds (target)) break;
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
		foreach (var (dx, dy) in Directions) {
			for (int step = 1; step <= distance; step++) {
				var target = from.Offset (dx * step, dy * step);
				if (!board.InBounds (target)) break;
				yield return target;
				if (board.GetPiece (target) != null) break; // ray ends at first piece
			}
		}
	}
}
