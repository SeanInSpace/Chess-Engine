using System.Collections.Generic;
using System.Linq;

// Pieces can only move to squares of one color (dark or light), chosen
// randomly when the drawback is created.
public class SquareColorRestrictionDrawback : Drawback {
	public override string Id => "SquareColor";
	public override string Name => "Color Lock";
	public override string Description => "Can only move to light (or dark) squares";

	// 0 = light squares (x+y even), 1 = dark squares (x+y odd).
	// Set randomly by DrawbackRegistry on creation.
	public int RequiredParity { get; set; } = new System.Random ().Next (2);

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		var filtered = moves.Where (a => (a.To.X + a.To.Y) % 2 == RequiredParity).ToList ();
		return filtered.Count > 0 ? filtered : moves;
	}
}
