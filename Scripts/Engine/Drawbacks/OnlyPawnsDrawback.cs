using System.Collections.Generic;
using System.Linq;

public class OnlyPawnsDrawback : Drawback {
	public override string Id => "OnlyPawns";
	public override string Name => "Pawns Only";
	public override string Description => "Only pawns can move";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		var pawnMoves = moves.Where (IsPawnMove).ToList ();
		return pawnMoves.Count > 0 ? pawnMoves : moves; // if no pawn moves, allow anything
	}

	private static bool IsPawnMove (MoveAction a) {
		var piece = GetMover (a);
		return piece != null && piece.Id == "Pawn";
	}

	private static PieceData GetMover (MoveAction a) => a switch {
		SimpleMove sm => sm.Mover,
		CaptureMove cm => cm.Mover,
		DoublePawnPushAction dp => dp.Mover,
		EnPassantCaptureAction ep => ep.Mover,
		PromotionAction pa => pa.OriginalPawn,
		CastleAction ca => ca.King,
		_ => null,
	};
}
