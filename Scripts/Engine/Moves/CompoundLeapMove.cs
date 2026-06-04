using System.Collections.Generic;

// Catch-all leap primitive: arbitrary list of (dx, dy) offsets the piece
// can jump to. Used by the MovementSynthesizer as a fallback when the
// user clicks a non-standard pattern that doesn't reduce to LMove/Knight
// or sliding primitives.
//
// Each offset has independent flags for quiet movement and capture so the
// editor can produce, e.g., "move-only" or "capture-only" leaps. Jumps
// are never blocked by intervening pieces (this is a leap, not a slide).
public class CompoundLeapMove : IMove {
	public struct Hop {
		public int Dx;
		public int Dy;
		public bool Quiet;
		public bool Capture;
		public Hop (int dx, int dy, bool quiet, bool capture) {
			Dx = dx; Dy = dy; Quiet = quiet; Capture = capture;
		}
	}

	public IReadOnlyList<Hop> Hops { get; }

	public CompoundLeapMove (IReadOnlyList<Hop> hops) {
		Hops = hops;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		foreach (var hop in Hops) {
			var target = from.Offset (hop.Dx, hop.Dy);
			if (!board.InBounds (target)) continue;
			var occupant = board.GetPiece (target);
			if (occupant == null) {
				if (hop.Quiet) yield return new SimpleMove (from, target, mover);
			} else {
				if (hop.Capture && (occupant.Color != mover.Color || occupant.IsNeutral)) {
					yield return new CaptureMove (from, target, mover, occupant);
				}
			}
		}
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) {
		foreach (var hop in Hops) {
			if (!hop.Capture) continue;
			var target = from.Offset (hop.Dx, hop.Dy);
			if (board.InBounds (target)) yield return target;
		}
	}
}
