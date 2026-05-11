using System.Collections.Generic;
using System.Linq;

// Pieces cannot move to the central 4 squares.
public class NoCenterDrawback : Drawback {
	public override string Id => "NoCenter";
	public override string Name => "Avoid Center";
	public override string Description => "Pieces cannot move to d4, d5, e4, e5";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		return moves.Where (a => !IsCenter (a.To)).ToList ();
	}

	private static bool IsCenter (Position p) =>
		(p.X == 3 || p.X == 4) && (p.Y == 3 || p.Y == 4);
}
