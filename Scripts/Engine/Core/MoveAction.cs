using System.Collections.Generic;
using System.Linq;

// Concrete description of a move's *effect* on the board. Produced by
// IMove.GenerateMoves and consumed by ChessEngine.ApplyAction.
//
// Apply/Undo handle the en-passant-target bookkeeping automatically: Apply
// saves the previous EP target and clears it, then delegates to ApplyCore.
// Undo delegates to UndoCore and then restores the saved EP target. This
// means most subclasses only override ApplyCore/UndoCore without worrying
// about EP state. DoublePawnPushAction overrides ApplyCore to SET a new EP
// target after the automatic clear.
public abstract class MoveAction {
	public Position From { get; }
	public Position To { get; }

	// Saved by Apply so Undo can restore it.
	private Position? savedEnPassantTarget;

	protected MoveAction (Position from, Position to) {
		From = from;
		To = to;
	}

	public void Apply (BoardState board) {
		savedEnPassantTarget = board.EnPassantTarget;
		board.EnPassantTarget = null; // default: clear. DoublePawnPush sets a new one.
		ApplyCore (board);
	}

	public void Undo (BoardState board) {
		UndoCore (board);
		board.EnPassantTarget = savedEnPassantTarget;
	}

	protected abstract void ApplyCore (BoardState board);
	protected abstract void UndoCore (BoardState board);

	public abstract IEnumerable<(PieceData piece, Position newPosition)> Movements { get; }
	public abstract IEnumerable<PieceData> Removals { get; }
}

// Quiet move: relocate one piece to an empty square.
public sealed class SimpleMove : MoveAction {
	public PieceData Mover { get; }

	public SimpleMove (Position from, Position to, PieceData mover) : base (from, to) {
		Mover = mover;
	}

	protected override void ApplyCore (BoardState board) {
		board.SetPiece (From, null);
		board.SetPiece (To, Mover);
		Mover.IncrementMoveCount ();
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (To, null);
		board.SetPiece (From, Mover);
		Mover.DecrementMoveCount ();
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get { yield return (Mover, To); }
	}

	public override IEnumerable<PieceData> Removals => Enumerable.Empty<PieceData> ();
}

// Capture: relocate one piece, removing the enemy that occupied the
// destination square.
public sealed class CaptureMove : MoveAction {
	public PieceData Mover { get; }
	public PieceData Captured { get; }

	public CaptureMove (Position from, Position to, PieceData mover, PieceData captured) : base (from, to) {
		Mover = mover;
		Captured = captured;
	}

	protected override void ApplyCore (BoardState board) {
		board.SetPiece (From, null);
		board.SetPiece (To, Mover);
		Mover.IncrementMoveCount ();
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (From, Mover);
		board.SetPiece (To, Captured);
		Mover.DecrementMoveCount ();
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get { yield return (Mover, To); }
	}

	public override IEnumerable<PieceData> Removals {
		get { yield return Captured; }
	}
}
