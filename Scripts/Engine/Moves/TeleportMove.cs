using System.Collections.Generic;

// Teleport: jump to any empty square on the board within `range`.
// `range` of 0 means unlimited (any empty square anywhere).
// Cannot land on occupied squares (use TeleportCapture for that).
public class TeleportMove : IMove {
	private readonly int range;

	public TeleportMove (int range = 0) {
		this.range = range;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		for (int x = 0; x < board.Width; x++) {
			for (int y = 0; y < board.Height; y++) {
				if (x == from.X && y == from.Y) continue;
				var target = new Position (x, y);
				if (range > 0) {
					int dx = System.Math.Abs (x - from.X);
					int dy = System.Math.Abs (y - from.Y);
					if (System.Math.Max (dx, dy) > range) continue;
				}
				if (board.GetPiece (target) != null) continue;
				yield return new SimpleMove (from, target, mover);
			}
		}
	}

	// Teleport doesn't threaten squares (it moves but doesn't attack).
	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) {
		yield break;
	}
}
