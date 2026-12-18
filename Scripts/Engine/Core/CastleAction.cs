using System.Collections.Generic;
using System.Linq;

// Castling: both the initiating piece ("king") and the partner ("rook") move
// atomically. Neither is captured. Both get their MoveCount incremented.
public sealed class CastleAction : MoveAction {
	public PieceData King { get; }
	public PieceData Partner { get; }
	public Position PartnerFrom { get; }
	public Position PartnerTo { get; }

	public CastleAction (Position kingFrom, Position kingTo, PieceData king,
						 Position partnerFrom, Position partnerTo, PieceData partner)
		: base (kingFrom, kingTo) {
		King = king;
		Partner = partner;
		PartnerFrom = partnerFrom;
		PartnerTo = partnerTo;
	}

	protected override void ApplyCore (BoardState board) {
		board.SetPiece (From, null);
		board.SetPiece (PartnerFrom, null);
		board.SetPiece (To, King);
		board.SetPiece (PartnerTo, Partner);
		King.IncrementMoveCount ();
		Partner.IncrementMoveCount ();
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (To, null);
		board.SetPiece (PartnerTo, null);
		board.SetPiece (From, King);
		board.SetPiece (PartnerFrom, Partner);
		King.DecrementMoveCount ();
		Partner.DecrementMoveCount ();
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get {
			yield return (King, To);
			yield return (Partner, PartnerTo);
		}
	}

	public override IEnumerable<PieceData> Removals => Enumerable.Empty<PieceData> ();
}
