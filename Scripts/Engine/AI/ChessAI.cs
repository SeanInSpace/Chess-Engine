using System;
using System.Collections.Generic;
using System.Linq;

// Entry point for AI move selection. Maps difficulty levels to search depth
// and delegates to the Search engine.
public static class ChessAI {

	// Difficulty → search depth mapping.
	// 0 = random, 1 = depth 2, 2 = depth 3, 3 = depth 4.
	public static MoveAction ChooseMove (BoardState board, PieceColor side, int difficulty, Random rng) {
		var legalMoves = Rules.GenerateLegalMoves (board, side).ToList ();
		if (legalMoves.Count == 0) return null;

		if (difficulty <= 0)
			return legalMoves[rng.Next (legalMoves.Count)];

		int depth = difficulty switch {
			1 => 2,
			2 => 3,
			_ => 4,
		};

		var (bestMove, _) = Search.FindBest (board, side, depth);
		return bestMove ?? legalMoves[rng.Next (legalMoves.Count)];
	}

	// Evaluates each candidate action and picks the one with the best resulting
	// position. Used for duck placement and similar second-phase decisions.
	public static MoveAction ChooseBestAction (BoardState board, PieceColor side,
			List<MoveAction> candidates) {
		if (candidates.Count == 0) return null;
		if (candidates.Count == 1) return candidates[0];

		MoveAction best = candidates[0];
		int bestScore = int.MinValue;

		foreach (var action in candidates) {
			action.Apply (board);
			Rules.Variant?.OnMoveApplied (board, action, side);

			int score = Evaluator.Evaluate (board, side);

			Rules.Variant?.OnMoveUndoing (board, action, side);
			action.Undo (board);

			if (score > bestScore) {
				bestScore = score;
				best = action;
			}
		}

		return best;
	}
}
