using System.Collections.Generic;

// Swap: exchange positions with another piece. Default swaps with friendly
// pieces only; set `withEnemies = true` to allow swapping with enemy pieces
// (acts like a capture-trade). `range` 0 means unlimited.
public class SwapMove : IMove {
	private readonly int range;
	private readonly bool withEnemies;
	private readonly bool withFriendlies;

	public SwapMove (int range = 0, bool withEnemies = false, bool withFriendlies = true) {
		this.range = range;
		this.withEnemies = withEnemies;
		this.withFriendlies = withFriendlies;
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
				var other = board.GetPiece (target);
				if (other == null) continue;
				bool isFriend = other.Color == mover.Color;
				if (isFriend && !withFriendlies) continue;
				if (!isFriend && !withEnemies) continue;
				if (other.HasTag ("royal")) continue; // never swap with kings
				yield return new SwapAction (from, target, mover, other);
			}
		}
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) {
		yield break; // swap doesn't attack
	}
}

// Swap action: two pieces trade positions atomically.
public sealed class SwapAction : MoveAction {
	public PieceData Mover { get; }
	public PieceData Partner { get; }

	public SwapAction (Position from, Position to, PieceData mover, PieceData partner)
		: base (from, to) {
		Mover = mover;
		Partner = partner;
	}

	protected override void ApplyCore (BoardState board) {
		board.SetPiece (From, null);
		board.SetPiece (To, null);
		board.SetPiece (To, Mover);
		board.SetPiece (From, Partner);
		Mover.IncrementMoveCount ();
		Partner.IncrementMoveCount ();
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (From, null);
		board.SetPiece (To, null);
		board.SetPiece (From, Mover);
		board.SetPiece (To, Partner);
		Mover.DecrementMoveCount ();
		Partner.DecrementMoveCount ();
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get {
			yield return (Mover, To);
			yield return (Partner, From);
		}
	}

	public override IEnumerable<PieceData> Removals {
		get { yield break; }
	}
}
