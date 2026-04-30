using System.Collections.Generic;
using System.Linq;

public class KingMustMoveDrawback : Drawback {
	public override string Id => "KingMustMove";
	public override string Name => "King First";
	public override string Description => "The king must move if possible";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		var kingMoves = moves.Where (a => GetMover (a)?.HasTag ("royal") == true).ToList ();
		return kingMoves.Count > 0 ? kingMoves : moves;
	}

	private static PieceData GetMover (MoveAction a) => a switch {
		SimpleMove sm => sm.Mover,
		CaptureMove cm => cm.Mover,
		CastleAction ca => ca.King,
		_ => null,
	};
}
