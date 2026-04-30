using System.Collections.Generic;
using System.Linq;

// Knights lose their L-shape movement and gain bishop-style diagonal sliding.
public class KnightsMoveLikeBishopsDrawback : Drawback {
	public override string Id => "KnightsLikeBishops";
	public override string Name => "Bishop Knights";
	public override string Description => "Knights move like bishops";

	private static readonly DiagonalMove diagMove = new DiagonalMove (8);
	private static readonly DiagonalCapture diagCapture = new DiagonalCapture (8);

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		// Remove knight L-moves, add diagonal moves from knight positions.
		var result = moves.Where (a => !IsKnightLMove (a)).ToList ();

		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side || piece.Id != "Knight") continue;
			foreach (var action in diagMove.GenerateMoves (board, piece.Position))
				result.Add (action);
			foreach (var action in diagCapture.GenerateMoves (board, piece.Position))
				result.Add (action);
		}
		return result;
	}

	private static bool IsKnightLMove (MoveAction a) {
		var mover = a switch {
			SimpleMove sm => sm.Mover,
			CaptureMove cm => cm.Mover,
			_ => null,
		};
		if (mover == null || mover.Id != "Knight") return false;
		int dx = System.Math.Abs (a.To.X - a.From.X);
		int dy = System.Math.Abs (a.To.Y - a.From.Y);
		return (dx == 2 && dy == 1) || (dx == 1 && dy == 2);
	}
}
