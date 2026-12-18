using System.Collections.Generic;

// Slides up to `distance` squares along a diagonal to capture an enemy piece.
public class DiagonalCapture : IMove {
	private static readonly (int dx, int dy)[] Directions = {
		(1, 1), (1, -1), (-1, 1), (-1, -1)
	};

	private readonly int distance;

	public DiagonalCapture (int distance) {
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
				if (board.GetPiece (target) != null) break;
			}
		}
	}
}
