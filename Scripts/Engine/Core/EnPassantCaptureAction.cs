using System.Collections.Generic;

// En-passant capture: the pawn moves diagonally to the EP target square, but
// the captured pawn sits on a DIFFERENT square (same file as target, same
// rank as the capturing pawn).
public sealed class EnPassantCaptureAction : MoveAction {
	public PieceData Mover { get; }
	public PieceData Captured { get; }
	public Position CapturedPosition { get; }

	public EnPassantCaptureAction (Position from, Position to, PieceData mover,
								  Position capturedPos, PieceData captured)
		: base (from, to) {
		Mover = mover;
		Captured = captured;
		CapturedPosition = capturedPos;
	}

	protected override void ApplyCore (BoardState board) {
		board.SetPiece (From, null);
		board.SetPiece (CapturedPosition, null); // remove the captured pawn
		board.SetPiece (To, Mover);
		Mover.IncrementMoveCount ();
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (To, null);
		board.SetPiece (From, Mover);
		board.SetPiece (CapturedPosition, Captured);
		Mover.DecrementMoveCount ();
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get { yield return (Mover, To); }
	}

	public override IEnumerable<PieceData> Removals {
		get { yield return Captured; }
	}
}
