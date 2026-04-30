using System.Collections.Generic;

// Permanent drawback: pawns can also move backward (one square, non-capture).
// This doesn't modify the IMove list — instead it adds extra moves during filtering.
public class PawnsBackwardDrawback : Drawback {
	public override string Id => "PawnsBackward";
	public override string Name => "Retreat Pawns";
	public override string Description => "Pawns can move backward (permanent)";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		var extras = new List<MoveAction> ();
		int backward = side == PieceColor.White ? -1 : +1;

		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side || piece.Id != "Pawn") continue;
			var target = piece.Position.Offset (0, backward);
			if (!board.InBounds (target)) continue;
			if (board.GetPiece (target) != null) continue;
			if (target.Y == 0 || target.Y == board.Height - 1) continue; // no back-rank
			extras.Add (new SimpleMove (piece.Position, target, piece));
		}

		if (extras.Count == 0) return moves;
		var combined = new List<MoveAction> (moves);
		combined.AddRange (extras);
		return combined;
	}
}
