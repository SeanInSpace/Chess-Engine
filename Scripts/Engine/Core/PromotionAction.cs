using System.Collections.Generic;

// Promotion: the pawn is removed and replaced by a new piece of the chosen
// type. Optionally captures an enemy on the destination square.
public sealed class PromotionAction : MoveAction {
	public PieceData OriginalPawn { get; }
	public PieceData Captured { get; }      // null for push-promotion
	public string PromotedToId { get; }
	public PieceColor Color { get; }
	public PieceData PromotedPiece { get; private set; }

	public PromotionAction (Position from, Position to, PieceData pawn,
							PieceData captured, string promotedToId, PieceColor color)
		: base (from, to) {
		OriginalPawn = pawn;
		Captured = captured;
		PromotedToId = promotedToId;
		Color = color;
	}

	protected override void ApplyCore (BoardState board) {
		board.SetPiece (From, null);
		PromotedPiece = PieceLibrary.Instantiate (PromotedToId, Color, To);
		PromotedPiece.IncrementMoveCount (); // mark as having moved
		board.SetPiece (To, PromotedPiece);
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (To, Captured); // restore captured piece or null
		board.SetPiece (From, OriginalPawn);
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get { yield return (PromotedPiece, To); }
	}

	public override IEnumerable<PieceData> Removals {
		get {
			yield return OriginalPawn;
			if (Captured != null) yield return Captured;
		}
	}
}
