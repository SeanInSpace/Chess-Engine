using System.Collections.Generic;
using System.Linq;

// Instant effect: swaps the positions of all bishops and knights on the board.
// RemainingTurns is set to 0 (expires immediately after application).
public class BishopKnightSwapDrawback : Drawback {
	public override string Id => "BishopKnightSwap";
	public override string Name => "Swap B & N";
	public override string Description => "Bishops and knights swap positions (instant)";

	public override void OnApplied (BoardState board) {
		var bishops = board.AllPieces ().Where (p => p.Id == "Bishop").ToList ();
		var knights = board.AllPieces ().Where (p => p.Id == "Knight").ToList ();

		// Pair bishops and knights by color, swap positions.
		foreach (var color in new[] { PieceColor.White, PieceColor.Black }) {
			var cBishops = bishops.Where (p => p.Color == color).ToList ();
			var cKnights = knights.Where (p => p.Color == color).ToList ();

			int pairs = System.Math.Min (cBishops.Count, cKnights.Count);
			for (int i = 0; i < pairs; i++) {
				var bPos = cBishops[i].Position;
				var nPos = cKnights[i].Position;
				board.SetPiece (bPos, null);
				board.SetPiece (nPos, null);
				board.SetPiece (bPos, cKnights[i]);
				board.SetPiece (nPos, cBishops[i]);
			}
		}
	}
}
