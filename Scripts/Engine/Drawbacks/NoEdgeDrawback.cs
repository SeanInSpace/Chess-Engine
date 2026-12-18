using System.Collections.Generic;
using System.Linq;

// Pieces cannot move to the outermost ring of the board.
public class NoEdgeDrawback : Drawback {
	public override string Id => "NoEdge";
	public override string Name => "Avoid Edges";
	public override string Description => "Pieces cannot move to the edge ring";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		return moves.Where (a =>
			a.To.X != 0 && a.To.X != 7 && a.To.Y != 0 && a.To.Y != 7).ToList ();
	}
}
