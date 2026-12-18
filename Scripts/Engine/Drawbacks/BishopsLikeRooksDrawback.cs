using System.Collections.Generic;
using System.Linq;

// Bishops gain rook movement (slide orthogonally) and lose diagonal moves.
public class BishopsLikeRooksDrawback : Drawback {
	public override string Id => "BishopsLikeRooks";
	public override string Name => "Rook Bishops";
	public override string Description => "Bishops move like rooks";

	private static readonly OrthogonalMove orthoMove = new OrthogonalMove (8);
	private static readonly OrthogonalCapture orthoCapture = new OrthogonalCapture (8);

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		var result = moves.Where (a => !IsBishopDiagonal (a)).ToList ();
		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side || piece.Id != "Bishop") continue;
			foreach (var action in orthoMove.GenerateMoves (board, piece.Position))
				result.Add (action);
			foreach (var action in orthoCapture.GenerateMoves (board, piece.Position))
				result.Add (action);
		}
		return result;
	}

	private static bool IsBishopDiagonal (MoveAction a) {
		var mover = a switch {
			SimpleMove sm => sm.Mover,
			CaptureMove cm => cm.Mover,
			_ => null,
		};
		if (mover == null || mover.Id != "Bishop") return false;
		int dx = System.Math.Abs (a.To.X - a.From.X);
		int dy = System.Math.Abs (a.To.Y - a.From.Y);
		return dx == dy && dx > 0;
	}
}
