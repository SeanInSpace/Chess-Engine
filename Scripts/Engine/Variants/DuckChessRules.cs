using System.Collections.Generic;
using System.Linq;

// Duck Chess: after each normal move, the player must place a neutral duck
// on any empty square. The duck blocks movement for both sides and cannot
// be captured. RequiresSecondPhase returns true so ChessEngine enters a
// duck-placement phase after each move.
public class DuckChessRules : IVariantRules {
	public string Id => "DuckChess";
	public string DisplayName => "Duck Chess";
	public string StartingFen => null;
	public bool CheckDetectionEnabled => true;
	public bool AllowKingCapture => false;
	public bool UsesReserves => false;

	// The duck piece is created lazily and stored here.
	private PieceData duckPiece;

	public bool RequiresSecondPhase (BoardState board) => true;

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) {
		// Filter out moves that try to capture the duck.
		var duckPos = GetDuckPosition (board);
		if (duckPos == null) return null;
		return candidates.Where (a => a.To != duckPos.Value).ToList ();
	}

	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) => null;

	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> (); // duck placement is handled in second phase

	// Generate the duck placement options (called by ChessEngine during second phase).
	public IEnumerable<DuckPlacementAction> GenerateDuckPlacements (BoardState board) {
		EnsureDuck ();
		var currentPos = GetDuckPosition (board);
		for (int x = 0; x < board.Width; x++) {
			for (int y = 0; y < board.Height; y++) {
				var pos = new Position (x, y);
				if (board.GetPiece (pos) != null) continue; // must be empty
				if (currentPos.HasValue && pos == currentPos.Value) continue; // can't stay in place
				yield return new DuckPlacementAction (pos, duckPiece, currentPos);
			}
		}
	}

	public GameStatus? CheckStatus (BoardState board) => null;

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) { }

	private Position? GetDuckPosition (BoardState board) {
		if (board.Extensions.TryGetValue ("DuckPosition", out var v) && v is Position pos)
			return pos;
		return null;
	}

	private void EnsureDuck () {
		if (duckPiece != null) return;
		// Create a minimal piece that just blocks movement. Color is irrelevant.
		// "neutral" tag means it never attacks/checks. "duck" tag is preserved
		// for backward compatibility and DuckChess-specific filtering.
		duckPiece = new PieceData ("Duck", PieceColor.White, new Position (0, 0));
		duckPiece.Tags.Add ("duck");
		duckPiece.Tags.Add ("neutral");
	}
}
