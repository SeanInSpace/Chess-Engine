using System.Collections.Generic;
using System.Linq;

// Knights are grounded and cannot move.
public class KnightFreezeDrawback : Drawback {
	public override string Id => "KnightFreeze";
	public override string Name => "Frozen Knights";
	public override string Description => "Knights cannot move";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		return moves.Where (a => GetMoverId (a) != "Knight").ToList ();
	}

	private static string GetMoverId (MoveAction a) => a switch {
		SimpleMove sm => sm.Mover?.Id,
		CaptureMove cm => cm.Mover?.Id,
		_ => null,
	};
}
