using System.Collections.Generic;
using System.Linq;

public class OnlyForwardDrawback : Drawback {
	public override string Id => "OnlyForward";
	public override string Name => "Forward March";
	public override string Description => "Pieces can only move forward";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		int forward = side == PieceColor.White ? 1 : -1;
		var filtered = moves.Where (a => (a.To.Y - a.From.Y) * forward > 0
			|| a is CastleAction).ToList (); // castling exempted
		return filtered.Count > 0 ? filtered : moves;
	}
}
