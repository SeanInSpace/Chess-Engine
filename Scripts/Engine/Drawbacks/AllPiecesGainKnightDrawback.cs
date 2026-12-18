using System.Collections.Generic;

// All non-knight, non-pawn pieces gain knight L-shape movement in addition
// to their normal moves.
public class AllPiecesGainKnightDrawback : Drawback {
	public override string Id => "AllGainKnight";
	public override string Name => "Knight Boost";
	public override string Description => "All major pieces also move like knights";

	private static readonly LMove knightMove = new LMove (2, 1);
	private static readonly LCapture knightCapture = new LCapture (2, 1);

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		var extras = new List<MoveAction> ();

		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side) continue;
			if (piece.Id == "Pawn" || piece.Id == "Knight") continue;

			foreach (var action in knightMove.GenerateMoves (board, piece.Position))
				extras.Add (action);
			foreach (var action in knightCapture.GenerateMoves (board, piece.Position))
				extras.Add (action);
		}

		if (extras.Count == 0) return moves;
		var combined = new List<MoveAction> (moves);
		combined.AddRange (extras);
		return combined;
	}
}
