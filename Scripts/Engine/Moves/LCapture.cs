using System.Collections.Generic;

// Knight-style L-shape jump capturing an enemy piece. Pairs with LMove.
//
// Attacks every in-bounds L-shape square regardless of occupancy — like the
// pawn capture, knight diagonals are threatened squares even when empty.
public class LCapture : IMove {
	private readonly int legA;
	private readonly int legB;

	public LCapture (int legA, int legB) {
		this.legA = legA;
		this.legB = legB;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		foreach (var (dx, dy) in LMove.LShapeOffsets (legA, legB)) {
			var target = from.Offset (dx, dy);
			if (!board.InBounds (target)) continue;
			var occupant = board.GetPiece (target);
			if (occupant == null) continue;
			if (occupant.Color != mover.Color) {
				yield return new CaptureMove (from, target, mover, occupant);
			}
		}
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) {
		foreach (var (dx, dy) in LMove.LShapeOffsets (legA, legB)) {
			var target = from.Offset (dx, dy);
			if (board.InBounds (target)) yield return target;
		}
	}
}
