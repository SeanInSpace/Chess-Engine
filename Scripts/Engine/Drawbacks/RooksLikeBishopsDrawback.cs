using System.Collections.Generic;
using System.Linq;

// Rooks lose orthogonal movement and gain diagonal slides.
public class RooksLikeBishopsDrawback : Drawback {
	public override string Id => "RooksLikeBishops";
	public override string Name => "Bishop Rooks";
	public override string Description => "Rooks move like bishops";

	private static readonly DiagonalMove diagMove = new DiagonalMove (8);
	private static readonly DiagonalCapture diagCapture = new DiagonalCapture (8);

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		var result = moves.Where (a => !IsRookOrthogonal (a)).ToList ();
		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side || piece.Id != "Rook") continue;
			foreach (var action in diagMove.GenerateMoves (board, piece.Position))
				result.Add (action);
			foreach (var action in diagCapture.GenerateMoves (board, piece.Position))
				result.Add (action);
		}
		return result;
	}

	private static bool IsRookOrthogonal (MoveAction a) {
		var mover = a switch {
			SimpleMove sm => sm.Mover,
			CaptureMove cm => cm.Mover,
			_ => null,
		};
		if (mover == null || mover.Id != "Rook") return false;
		int dx = System.Math.Abs (a.To.X - a.From.X);
		int dy = System.Math.Abs (a.To.Y - a.From.Y);
		return (dx == 0 && dy > 0) || (dy == 0 && dx > 0);
	}
}
