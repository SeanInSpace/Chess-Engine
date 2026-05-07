using System.Collections.Generic;
using System.Linq;

// Minimax search with alpha-beta pruning and quiescence search.
// Uses Rules.GenerateLegalMoves (variant-aware) and Evaluator for scoring.
public static class Search {
	private const int Infinity = 999999;
	private const int MaxQuiescenceDepth = 4;

	public static (MoveAction move, int score) FindBest (
			BoardState board, PieceColor side, int depth) {
		var moves = Rules.GenerateLegalMoves (board, side).ToList ();
		if (moves.Count == 0)
			return (null, IsTerminalScore (board, side));

		OrderMoves (moves);

		MoveAction bestMove = moves[0];
		int bestScore = -Infinity;
		int alpha = -Infinity;
		int beta = Infinity;

		foreach (var move in moves) {
			ApplyMove (board, move, side);
			board.SwitchSide ();

			int score = -Negamax (board, Rules.Opponent (side), depth - 1, -beta, -alpha);

			board.SwitchSide ();
			UndoMove (board, move, side);

			if (score > bestScore) {
				bestScore = score;
				bestMove = move;
			}
			if (score > alpha) alpha = score;
			if (alpha >= beta) break;
		}

		return (bestMove, bestScore);
	}

	private static int Negamax (BoardState board, PieceColor side, int depth, int alpha, int beta) {
		var status = Rules.Status (board);
		if (status == GameStatus.Checkmate) return -Infinity + 1;
		if (status == GameStatus.Stalemate) return 0;
		if (IsVariantTerminal (status, board, side)) return VariantTerminalScore (status, side);

		if (depth <= 0)
			return Quiescence (board, side, alpha, beta, MaxQuiescenceDepth);

		var moves = Rules.GenerateLegalMoves (board, side).ToList ();
		if (moves.Count == 0)
			return IsTerminalScore (board, side);

		OrderMoves (moves);

		foreach (var move in moves) {
			ApplyMove (board, move, side);
			board.SwitchSide ();

			int score = -Negamax (board, Rules.Opponent (side), depth - 1, -beta, -alpha);

			board.SwitchSide ();
			UndoMove (board, move, side);

			if (score > alpha) alpha = score;
			if (alpha >= beta) break;
		}

		return alpha;
	}

	private static int Quiescence (BoardState board, PieceColor side,
			int alpha, int beta, int depthLeft) {
		int standPat = Evaluator.Evaluate (board, side);
		if (standPat >= beta) return beta;
		if (standPat > alpha) alpha = standPat;
		if (depthLeft <= 0) return alpha;

		var captures = Rules.GenerateLegalMoves (board, side)
			.Where (m => m.Removals.Any ())
			.ToList ();

		OrderMoves (captures);

		foreach (var move in captures) {
			ApplyMove (board, move, side);
			board.SwitchSide ();

			int score = -Quiescence (board, Rules.Opponent (side), -beta, -alpha, depthLeft - 1);

			board.SwitchSide ();
			UndoMove (board, move, side);

			if (score > alpha) alpha = score;
			if (alpha >= beta) break;
		}

		return alpha;
	}

	// MVV-LVA ordering: captures first (most valuable victim, least valuable attacker),
	// then quiet moves. Improves alpha-beta pruning efficiency.
	private static void OrderMoves (List<MoveAction> moves) {
		moves.Sort ((a, b) => MoveScore (b) - MoveScore (a));
	}

	private static int MoveScore (MoveAction move) {
		int score = 0;
		foreach (var captured in move.Removals)
			score += 10 * captured.Value;
		if (move is CaptureMove cm)
			score -= cm.Mover.Value;
		return score;
	}

	private static void ApplyMove (BoardState board, MoveAction move, PieceColor side) {
		move.Apply (board);
		Rules.Variant?.OnMoveApplied (board, move, side);
	}

	private static void UndoMove (BoardState board, MoveAction move, PieceColor side) {
		Rules.Variant?.OnMoveUndoing (board, move, side);
		move.Undo (board);
	}

	private static int IsTerminalScore (BoardState board, PieceColor side) {
		bool inCheck = Rules.IsInCheck (board, side);
		return inCheck ? -Infinity + 1 : 0;
	}

	private static bool IsVariantTerminal (GameStatus status, BoardState board, PieceColor side) {
		return status == GameStatus.KingOfTheHill
			|| status == GameStatus.ThreeCheckWin
			|| status == GameStatus.AllPiecesCaptured
			|| status == GameStatus.RacingKingsWin
			|| status == GameStatus.AtomicKingExploded;
	}

	private static int VariantTerminalScore (GameStatus status, PieceColor side) {
		// Variant terminal statuses are from the perspective of the side that just won.
		// The current side to move lost (the previous side triggered the win condition).
		return -Infinity + 1;
	}
}
