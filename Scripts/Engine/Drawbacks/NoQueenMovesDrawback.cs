using System.Collections.Generic;
using System.Linq;

// The queen is grounded and cannot move.
public class NoQueenMovesDrawback : Drawback {
	public override string Id => "NoQueenMoves";
	public override string Name => "Frozen Queen";
	public override string Description => "Queens cannot move";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		return moves.Where (a => GetMoverId (a) != "Queen").ToList ();
	}

	private static string GetMoverId (MoveAction a) => a switch {
		SimpleMove sm => sm.Mover?.Id,
		CaptureMove cm => cm.Mover?.Id,
		_ => null,
	};
}
