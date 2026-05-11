using System.Collections.Generic;

// Ranged attack: capture an enemy piece at distance without moving the
// attacker. The attacker stays on its square; the target is removed.
// The capture range is a chebyshev distance (max of dx, dy). Set 0 for
// unlimited. Cannot capture friendly or royal-tagged pieces? Royal can
// be captured if the rules allow it (handled by IsLegal).
public class RangedAttack : IMove {
	private readonly int range;

	public RangedAttack (int range = 2) {
		this.range = range;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		int r = range == 0 ? System.Math.Max (board.Width, board.Height) : range;

		for (int dx = -r; dx <= r; dx++) {
			for (int dy = -r; dy <= r; dy++) {
				if (dx == 0 && dy == 0) continue;
				var target = from.Offset (dx, dy);
				if (!board.InBounds (target)) continue;
				var occupant = board.GetPiece (target);
				if (occupant == null || occupant.Color == mover.Color) continue;
				yield return new RangedCaptureAction (from, target, mover, occupant);
			}
		}
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		int r = range == 0 ? System.Math.Max (board.Width, board.Height) : range;
		for (int dx = -r; dx <= r; dx++) {
			for (int dy = -r; dy <= r; dy++) {
				if (dx == 0 && dy == 0) continue;
				var target = from.Offset (dx, dy);
				if (board.InBounds (target)) yield return target;
			}
		}
	}
}

// MoveAction for ranged attack: removes target without moving the attacker.
public sealed class RangedCaptureAction : MoveAction {
	public PieceData Mover { get; }
	public PieceData Captured { get; }

	public RangedCaptureAction (Position from, Position to, PieceData mover, PieceData captured)
		: base (from, to) {
		Mover = mover;
		Captured = captured;
	}

	protected override void ApplyCore (BoardState board) {
		board.SetPiece (To, null);
		Mover.IncrementMoveCount ();
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (To, Captured);
		Mover.DecrementMoveCount ();
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get { yield break; }  // Mover stays in place
	}

	public override IEnumerable<PieceData> Removals {
		get { yield return Captured; }
	}
}
