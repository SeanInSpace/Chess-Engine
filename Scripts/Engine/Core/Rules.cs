using System.Collections.Generic;
using System.Linq;

// Pure-logic rules layer. Delegates to the active IVariantRules at four
// decision points: candidate filtering, legality, extra moves, and status.
//
// StandardRules (the default) returns null from every method, causing every
// code path to fall through to existing standard-chess logic. The 16 perft
// tests never set a variant, so they exercise the unmodified path.
public static class Rules {

	// The active variant. Set by ChessEngine._Ready from GameConfig.
	// Null means standard chess (all delegation calls use ?. and fall through).
	public static IVariantRules Variant { get; set; }

	public static PieceColor Opponent (PieceColor color) =>
		color == PieceColor.White ? PieceColor.Black : PieceColor.White;

	public static bool IsSquareAttackedBy (BoardState board, Position square, PieceColor attacker) {
		// Neutral pieces (walls, ducks, summons) never threaten — they block
		// movement but don't put kings in check.
		var pieces = board.AllPieces ()
			.Where (p => p.Color == attacker && !p.IsNeutral)
			.ToList ();
		bool variantActive = Variant != null && VariantModifiesMoves ();

		if (!variantActive) {
			// Standard fast path: check piece primitives' attack squares.
			foreach (var piece in pieces) {
				foreach (var primitive in piece.Moves) {
					foreach (var attacked in primitive.GenerateAttackedSquares (board, piece.Position)) {
						if (attacked == square) return true;
					}
				}
			}
			return false;
		}

		// Variant with active movement modifiers: use drawback-filtered moves
		// as the source of truth so removed attack patterns don't cause false
		// checks and added patterns DO cause real checks.
		var allCandidates = new List<MoveAction> ();
		foreach (var piece in pieces) {
			foreach (var primitive in piece.Moves) {
				if (primitive is CastlingMove) continue;
				allCandidates.AddRange (primitive.GenerateMoves (board, piece.Position));
			}
		}
		var filtered = Variant.FilterCandidates (board, attacker, allCandidates) ?? allCandidates;
		foreach (var move in filtered) {
			if (move.To == square) return true;
		}

		// For EMPTY target squares only, also check standard attack squares.
		// Capture-style primitives (pawn diagonal, knight L) don't generate
		// moves on empty squares, but their attacks are still valid (covers
		// "this square is threatened" queries used by castling-through-check).
		if (board.GetPiece (square) == null) {
			foreach (var piece in pieces) {
				foreach (var primitive in piece.Moves) {
					foreach (var attacked in primitive.GenerateAttackedSquares (board, piece.Position)) {
						if (attacked == square) return true;
					}
				}
			}
		}

		return false;
	}

	// Returns true only if the active variant currently has movement-altering
	// state (e.g., active drawbacks in Chaos Chess). Avoids the cost of path 2
	// for variants that don't modify moves.
	private static bool VariantModifiesMoves () {
		if (Variant is ChaosChessRules chaos) return chaos.ActiveDrawbacks.Count > 0;
		return false;
	}

	public static bool IsInCheck (BoardState board, PieceColor side) {
		if (Variant != null && !Variant.CheckDetectionEnabled) return false;

		var enemy = Opponent (side);
		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side) continue;
			if (!piece.HasTag ("royal")) continue;
			if (IsSquareAttackedBy (board, piece.Position, enemy)) return true;
		}
		return false;
	}

	// Standard self-check test: apply, check own royal, undo.
	private static bool IsInSelfCheck (BoardState board, MoveAction action, PieceColor side) {
		action.Apply (board);
		Variant?.OnMoveApplied (board, action, side);
		bool selfCheck = IsInCheck (board, side);
		Variant?.OnMoveUndoing (board, action, side);
		action.Undo (board);
		return selfCheck;
	}

	public static bool IsLegal (BoardState board, MoveAction action, PieceColor side) {
		var variantLegal = Variant?.IsLegal (board, action, side);
		if (variantLegal.HasValue) return variantLegal.Value;

		// Variants where the king can be captured (Fog of War, Antichess)
		// skip the self-check filter — every pseudo-legal move is legal.
		if (Variant != null && Variant.AllowKingCapture) return true;

		// Standard: not legal if it leaves own royal in check.
		return !IsInSelfCheck (board, action, side);
	}

	public static IEnumerable<MoveAction> GenerateCandidateMoves (BoardState board, PieceColor side) {
		// Neutral pieces don't move on their own — they're placed/managed by
		// abilities and variant rules.
		var pieces = board.AllPieces ()
			.Where (p => p.Color == side && !p.IsNeutral)
			.ToList ();
		foreach (var piece in pieces) {
			// Traditional move primitives.
			foreach (var primitive in piece.Moves) {
				foreach (var action in primitive.GenerateMoves (board, piece.Position)) {
					yield return action;
				}
			}
			// RPG-style abilities. Each ability enumerates its own targets
			// and creates a MoveAction per target, feeding into the same
			// IsLegal / drawback / AI pipeline.
			foreach (var ability in piece.Abilities) {
				foreach (var target in ability.ValidTargets (board, piece, piece.Position)) {
					var action = ability.CreateAction (board, piece, piece.Position, target);
					if (action != null) yield return action;
				}
			}
		}
	}

	public static IEnumerable<MoveAction> GenerateLegalMoves (BoardState board, PieceColor side) {
		var candidates = GenerateCandidateMoves (board, side).ToList ();

		var filtered = Variant?.FilterCandidates (board, side, candidates);
		var source = filtered != null ? filtered.ToList () : candidates;

		var legalMoves = new List<MoveAction> ();
		foreach (var action in source) {
			if (IsLegal (board, action, side)) legalMoves.Add (action);
		}

		// If drawback filtering left 0 legal moves but unfiltered candidates
		// have legal moves, relax the drawback — it must never cause false
		// checkmate or stalemate on its own.
		if (legalMoves.Count == 0 && filtered != null) {
			foreach (var action in candidates) {
				if (IsLegal (board, action, side)) legalMoves.Add (action);
			}
		}

		foreach (var action in legalMoves) yield return action;

		if (Variant != null) {
			foreach (var extra in Variant.ExtraMoves (board, side)) {
				if (IsLegal (board, extra, side)) yield return extra;
			}
		}
	}

	public static GameStatus Status (BoardState board) {
		var variantStatus = Variant?.CheckStatus (board);
		if (variantStatus.HasValue) return variantStatus.Value;

		// Standard checkmate/stalemate.
		var side = board.SideToMove;
		bool inCheck = IsInCheck (board, side);
		bool hasMoves = GenerateLegalMoves (board, side).Any ();
		if (!hasMoves) return inCheck ? GameStatus.Checkmate : GameStatus.Stalemate;
		return inCheck ? GameStatus.Check : GameStatus.Ongoing;
	}
}
