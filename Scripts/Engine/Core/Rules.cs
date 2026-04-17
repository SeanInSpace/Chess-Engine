using System.Collections.Generic;
using System.Linq;

// Pure-logic rules layer. All methods take a BoardState and return derived
// information without mutating it (apart from temporary Apply/Undo in
// IsLegal, which is fully reversed before returning).
//
// Why a static class instead of methods on BoardState: BoardState is a data
// structure; Rules are interpretation. Keeping them separate means a future
// variant could swap Rules implementations without subclassing BoardState.
//
// All royal-piece queries are tag-driven (`"royal"`), so the moment a piece
// JSON declares that tag, check / checkmate detection includes it.
public static class Rules {

	public static PieceColor Opponent (PieceColor color) =>
		color == PieceColor.White ? PieceColor.Black : PieceColor.White;

	// True iff at least one of `attacker`'s pieces threatens `square`.
	// Note: defended friendly squares count as "attacked" by their defender,
	// which matters for "can the king capture this attacker" queries.
	public static bool IsSquareAttackedBy (BoardState board, Position square, PieceColor attacker) {
		// Materialize so we don't enumerate against a mutating board if the
		// caller wraps this in a try/Apply/Undo loop later.
		var pieces = board.AllPieces ().Where (p => p.Color == attacker).ToList ();
		foreach (var piece in pieces) {
			foreach (var primitive in piece.Moves) {
				foreach (var attacked in primitive.GenerateAttackedSquares (board, piece.Position)) {
					if (attacked == square) return true;
				}
			}
		}
		return false;
	}

	// True iff any piece tagged "royal" of `side` is currently attacked by
	// the opponent. A side with zero royal pieces is never in check (variant-
	// friendly: capture-the-flag chess just has no royals).
	public static bool IsInCheck (BoardState board, PieceColor side) {
		var enemy = Opponent (side);
		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side) continue;
			if (!piece.HasTag ("royal")) continue;
			if (IsSquareAttackedBy (board, piece.Position, enemy)) return true;
		}
		return false;
	}

	// Tries `action` on the board, asks whether `side`'s royal is in check
	// after, then undoes. action.Apply / Undo are perfectly reversible so
	// the board ends in the original state.
	public static bool IsLegal (BoardState board, MoveAction action, PieceColor side) {
		action.Apply (board);
		bool selfCheck = IsInCheck (board, side);
		action.Undo (board);
		return !selfCheck;
	}

	// Every action `side` *could* make ignoring self-check. Useful for
	// performance / debugging; production callers want GenerateLegalMoves.
	public static IEnumerable<MoveAction> GenerateCandidateMoves (BoardState board, PieceColor side) {
		var pieces = board.AllPieces ().Where (p => p.Color == side).ToList ();
		foreach (var piece in pieces) {
			foreach (var primitive in piece.Moves) {
				foreach (var action in primitive.GenerateMoves (board, piece.Position)) {
					yield return action;
				}
			}
		}
	}

	// All legal moves for `side` — candidate moves filtered by IsLegal so
	// no result leaves the moving side's royal in check. This is the core
	// of checkmate detection (Status returns Checkmate when this is empty
	// and IsInCheck is true).
	public static IEnumerable<MoveAction> GenerateLegalMoves (BoardState board, PieceColor side) {
		// Materialise candidates first because IsLegal mutates the board
		// during Apply/Undo, which would invalidate a lazy enumerator.
		var candidates = GenerateCandidateMoves (board, side).ToList ();
		foreach (var action in candidates) {
			if (IsLegal (board, action, side)) yield return action;
		}
	}

	// High-level status of the side to move. Phase 6 will extend this with
	// 50-move rule, threefold repetition, and insufficient material draws.
	public static GameStatus Status (BoardState board) {
		var side = board.SideToMove;
		bool inCheck = IsInCheck (board, side);
		bool hasMoves = GenerateLegalMoves (board, side).Any ();
		if (!hasMoves) return inCheck ? GameStatus.Checkmate : GameStatus.Stalemate;
		return inCheck ? GameStatus.Check : GameStatus.Ongoing;
	}
}
