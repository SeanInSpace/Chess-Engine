using System.Collections.Generic;
using System.Linq;

// Pieces can only move at most 3 squares in any direction.
public class MaxThreeSquaresDrawback : Drawback {
	public override string Id => "MaxThreeSquares";
	public override string Name => "Short Range";
	public override string Description => "Pieces can move at most 3 squares";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		return moves.Where (a => {
			int dx = System.Math.Abs (a.To.X - a.From.X);
			int dy = System.Math.Abs (a.To.Y - a.From.Y);
			return System.Math.Max (dx, dy) <= 3;
		}).ToList ();
	}
}
