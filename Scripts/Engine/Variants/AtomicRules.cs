using System.Collections.Generic;
using System.Linq;

// Atomic Chess: captures cause explosions that destroy the capturer, the
// captured piece, and all adjacent non-pawn pieces. If a king is caught
// in the blast, that side loses.
//
// Special legality rules:
// - A move that explodes the opponent's king is legal even if it would
//   leave your own king in check (because the opponent loses first).
// - Kings can never capture (they would die in their own explosion).
public class AtomicRules : IVariantRules {
	public string Id => "Atomic";
	public string DisplayName => "Atomic Chess";
	public string StartingFen => null;
	public bool CheckDetectionEnabled => true;
	public bool AllowKingCapture => false;
	public bool UsesReserves => false;
	public bool RequiresSecondPhase (BoardState board) => false;

	private static readonly (int dx, int dy)[] Adjacent = {
		(-1, -1), (-1, 0), (-1, 1),
		(0, -1),           (0, 1),
		(1, -1),  (1, 0),  (1, 1),
	};

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) {
		var result = new List<MoveAction> (candidates.Count);
		foreach (var action in candidates) {
			if (action is CaptureMove cm) {
				// Kings can't capture in Atomic (they'd die in the explosion).
				if (cm.Mover.HasTag ("royal")) continue;
				// Replace CaptureMove with ExplosionAction.
				var exploded = ComputeExplosion (board, action.To, cm.Mover);
				result.Add (new ExplosionAction (action.From, action.To, cm.Mover, cm.Captured, exploded));
			} else if (action is PromotionAction pa && pa.Captured != null) {
				// Capture-promotions also explode. The pawn promotes then explodes.
				// For simplicity, treat as explosion (no promotion survives).
				if (pa.OriginalPawn.HasTag ("royal")) continue;
				var exploded = ComputeExplosion (board, action.To, pa.OriginalPawn);
				result.Add (new ExplosionAction (action.From, action.To, pa.OriginalPawn, pa.Captured, exploded));
			} else {
				result.Add (action);
			}
		}
		return result;
	}

	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) {
		if (action is ExplosionAction ea) {
			// Check if the explosion kills the opponent's king.
			bool killsOpponentKing = ea.Captured.HasTag ("royal")
				|| ea.Exploded.Any (e => e.piece.HasTag ("royal")
					&& e.piece.Color == Rules.Opponent (side));

			if (killsOpponentKing) {
				// Legal even if own king would be "in check" after — opponent loses first.
				return true;
			}

			// Otherwise, standard check: does the explosion leave own king in check?
			action.Apply (board);
			bool selfCheck = Rules.IsInCheck (board, side);
			action.Undo (board);
			return !selfCheck;
		}
		return null; // non-capture moves use standard legality
	}

	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> ();

	public GameStatus? CheckStatus (BoardState board) {
		// If a king is missing from the board, that side lost.
		bool whiteKing = board.AllPieces ().Any (p => p.Color == PieceColor.White && p.HasTag ("royal"));
		bool blackKing = board.AllPieces ().Any (p => p.Color == PieceColor.Black && p.HasTag ("royal"));
		if (!whiteKing && !blackKing) return GameStatus.AtomicKingExploded; // shouldn't happen but handle
		if (!whiteKing) return GameStatus.AtomicKingExploded;
		if (!blackKing) return GameStatus.AtomicKingExploded;
		return null;
	}

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) { }

	private static List<(PieceData piece, Position pos)> ComputeExplosion (
		BoardState board, Position captureSquare, PieceData mover) {
		var result = new List<(PieceData, Position)> ();
		foreach (var (dx, dy) in Adjacent) {
			var adj = captureSquare.Offset (dx, dy);
			if (!board.InBounds (adj)) continue;
			var piece = board.GetPiece (adj);
			if (piece == null) continue;
			if (piece == mover) continue; // mover is handled separately
			if (piece.Id == "Pawn") continue; // pawns survive explosions
			result.Add ((piece, adj));
		}
		return result;
	}
}
