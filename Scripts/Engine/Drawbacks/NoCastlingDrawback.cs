using System.Collections.Generic;
using System.Linq;

public class NoCastlingDrawback : Drawback {
	public override string Id => "NoCastling";
	public override string Name => "No Castling";
	public override string Description => "Castling is forbidden (permanent)";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		return moves.Where (a => a is not CastleAction).ToList ();
	}
}
