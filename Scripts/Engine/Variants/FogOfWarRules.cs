using System.Collections.Generic;
using System.Linq;

// Fog of War (Dark Chess): each player can only see squares their own
// pieces occupy or could move to. You don't know if you're in check —
// so kings can be captured outright and the game ends when one dies.
//
// Engine responsibilities:
//   - AllowKingCapture = true so self-check filtering is disabled
//   - CheckDetectionEnabled = false so legal-move generation isn't
//     constrained by king safety
//   - CheckStatus returns a win when either king is missing from the board
//   - VisibleSquares() exposes per-side visibility for the UI to render fog
//
// UI responsibilities (out of engine scope):
//   - Mask non-visible squares (render as fog or dim them)
//   - Hide opponent pieces on non-visible squares
//   - Show only the moving side's perspective during their turn
public class FogOfWarRules : IVariantRules {
	public string Id => "FogOfWar";
	public string DisplayName => "Fog of War";
	public string StartingFen => null;
	public bool CheckDetectionEnabled => false; // can't see check, so don't enforce
	public bool AllowKingCapture => true;       // kings die outright
	public bool UsesReserves => false;
	public bool RequiresSecondPhase (BoardState board) => false;

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) => null;

	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) {
		// All pseudo-legal moves are legal; the king is just a piece.
		return true;
	}

	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> ();

	public GameStatus? CheckStatus (BoardState board) {
		// Game ends when a king is captured. The side WITH a king wins.
		bool whiteHasKing = HasRoyal (board, PieceColor.White);
		bool blackHasKing = HasRoyal (board, PieceColor.Black);
		if (!whiteHasKing) return GameStatus.Checkmate; // black wins
		if (!blackHasKing) return GameStatus.Checkmate; // white wins
		return GameStatus.Ongoing;
	}

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) { }

	private static bool HasRoyal (BoardState board, PieceColor side) {
		foreach (var p in board.AllPieces ()) {
			if (p.Color == side && p.HasTag ("royal")) return true;
		}
		return false;
	}

	// ====================== VISIBILITY ======================

	// Returns every square `side` can currently see. A square is visible if:
	//   1. `side` owns a piece there, OR
	//   2. `side` could move a piece there (any pseudo-legal destination)
	// The UI uses this set to dim/mask non-visible squares.
	public HashSet<Position> VisibleSquares (BoardState board, PieceColor side) {
		var visible = new HashSet<Position> ();
		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side) continue;
			visible.Add (piece.Position);
			foreach (var primitive in piece.Moves) {
				foreach (var action in primitive.GenerateMoves (board, piece.Position))
					visible.Add (action.To);
				foreach (var sq in primitive.GenerateAttackedSquares (board, piece.Position))
					visible.Add (sq);
			}
		}
		return visible;
	}
}
