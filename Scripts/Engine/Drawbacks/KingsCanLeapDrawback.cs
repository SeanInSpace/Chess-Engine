using System.Collections.Generic;

// Kings gain knight-like leap moves in addition to their standard movement.
public class KingsCanLeapDrawback : Drawback {
	public override string Id => "KingsCanLeap";
	public override string Name => "Leaping Kings";
	public override string Description => "Kings can also leap like knights";

	private static readonly LMove leapMove = new LMove (2, 1);
	private static readonly LCapture leapCapture = new LCapture (2, 1);

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		var extras = new List<MoveAction> ();
		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side || !piece.HasTag ("royal")) continue;
			foreach (var action in leapMove.GenerateMoves (board, piece.Position))
				extras.Add (action);
			foreach (var action in leapCapture.GenerateMoves (board, piece.Position))
				extras.Add (action);
		}
		if (extras.Count == 0) return moves;
		var combined = new List<MoveAction> (moves);
		combined.AddRange (extras);
		return combined;
	}
}
