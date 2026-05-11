using System.Collections.Generic;
using System.Linq;

public class NoCapturesDrawback : Drawback {
	public override string Id => "NoCaptures";
	public override string Name => "No Captures";
	public override string Description => "Capturing is forbidden";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		return moves.Where (a => a is not CaptureMove && a is not EnPassantCaptureAction
			&& (a is not PromotionAction pa || pa.Captured == null)).ToList ();
	}
}
