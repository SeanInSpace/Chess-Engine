using System.Collections.Generic;
using System.Linq;

// Like SimpleMove but additionally sets the en-passant target on the board
// to the square the pawn skipped over. The MoveAction base class clears the
// EP target before calling ApplyCore, so we just set the new one.
public sealed class DoublePawnPushAction : MoveAction {
	public PieceData Mover { get; }
	public Position SkippedSquare { get; }

	public DoublePawnPushAction (Position from, Position to, PieceData mover, Position skippedSquare)
		: base (from, to) {
		Mover = mover;
		SkippedSquare = skippedSquare;
	}

	protected override void ApplyCore (BoardState board) {
		board.SetPiece (From, null);
		board.SetPiece (To, Mover);
		Mover.IncrementMoveCount ();
		board.EnPassantTarget = SkippedSquare;
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (To, null);
		board.SetPiece (From, Mover);
		Mover.DecrementMoveCount ();
		// EP target restored by MoveAction.Undo (savedEnPassantTarget).
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get { yield return (Mover, To); }
	}

	public override IEnumerable<PieceData> Removals => Enumerable.Empty<PieceData> ();
}
