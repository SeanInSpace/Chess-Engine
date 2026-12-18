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
	// Snapshot of captured pieces and the graveyard index they were
	// inserted at, so Undo restores the graveyard exactly.
	private List<int> graveyardInsertIndices;

	protected MoveAction (Position from, Position to) {
		From = from;
		To = to;
	}

	public void Apply (BoardState board) {
		savedEnPassantTarget = board.EnPassantTarget;
		board.EnPassantTarget = null; // default: clear. DoublePawnPush sets a new one.
		ApplyCore (board);

		// Centralised graveyard logging: every captured piece (from any
		// MoveAction subclass) is recorded here in chronological order.
		// Each piece's .Position field reflects where it died because
		// SetPiece(null) doesn't mutate the Position field of the removed
		// piece — only the placed piece's Position is updated.
		graveyardInsertIndices = null;
		foreach (var captured in Removals) {
			if (captured == null) continue;
			graveyardInsertIndices ??= new List<int> ();
			int insertAt = board.Graveyard.Count;
			graveyardInsertIndices.Add (insertAt);
			board.Graveyard.Add (new CapturedPieceRecord (
				captured,
				captured.Position,
				board.FullMoveCount,
				captured.Color == PieceColor.White ? PieceColor.Black : PieceColor.White));
		}
	}

	public void Undo (BoardState board) {
		// Pop graveyard entries in reverse order (LIFO) before UndoCore
		// puts the pieces back on the board.
		if (graveyardInsertIndices != null) {
			for (int i = graveyardInsertIndices.Count - 1; i >= 0; i--) {
				int idx = graveyardInsertIndices[i];
				if (idx < board.Graveyard.Count)
					board.Graveyard.RemoveAt (idx);
			}
			graveyardInsertIndices = null;
		}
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
