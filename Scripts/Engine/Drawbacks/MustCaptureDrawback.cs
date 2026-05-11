using System.Collections.Generic;
using System.Linq;

// If a capture is available, the player must make a capture (Antichess-style).
public class MustCaptureDrawback : Drawback {
	public override string Id => "MustCapture";
	public override string Name => "Must Capture";
	public override string Description => "If you can capture, you must";

	public override IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
		List<MoveAction> moves) {
		return moves.Where (a => a.Removals.Any ()).ToList ();
	}
}
