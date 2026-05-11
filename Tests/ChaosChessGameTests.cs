using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

// Self-play game tests for Chaos Chess. Runs full games with AI vs AI
// and asserts core invariants:
//   - No king is ever captured (game must end at checkmate first)
//   - Every move chosen by the AI is in GenerateLegalMoves
//   - Drawback ticking is correct (counter doesn't explode during search)
//   - Active drawbacks expire on schedule
//
// This is the kind of test that would have caught the king-capture bug
// from the "Bishop Knights" + check detection mismatch.
[Collection ("Sequential")]
public class ChaosChessGameTests {

	public ChaosChessGameTests () {
		TestHelper.RegisterStandardPieces ();
	}

	[Fact]
	public void SelfPlay_StandardChess_NoKingCapture () {
		Rules.Variant = null;
		PlayAndAssertSafe (maxPlies: 200, seed: 42);
		Rules.Variant = null;
	}

	[Fact]
	public void SelfPlay_ChaosChess_NoKingCapture () {
		var chaos = new ChaosChessRules { Interval = 3, DefaultTimer = 5 };
		Rules.Variant = chaos;
		PlayAndAssertSafe (maxPlies: 100, seed: 123, advanceChaos: true);
		Rules.Variant = null;
	}

	[Fact]
	public void SelfPlay_ChaosChess_RandomDrawbacks_NoKingCapture () {
		var chaos = new ChaosChessRules { Interval = 2, DefaultTimer = 4 };
		Rules.Variant = chaos;
		PlayAndAssertSafe (maxPlies: 60, seed: 7, advanceChaos: true,
			applyRandomDrawbacks: true);
		Rules.Variant = null;
	}

	[Fact]
	public void SelfPlay_ChaosChess_TurnCounterStaysSane () {
		var chaos = new ChaosChessRules { Interval = 5, DefaultTimer = 7 };
		Rules.Variant = chaos;

		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		var rng = new Random (99);
		int plyCount = 0;

		while (plyCount < 30) {
			// Each ply, run GenerateLegalMoves + IsLegal many times (simulating
			// real engine + AI search). The counter must not increment during
			// hypothetical analysis.
			var beforeCount = chaos.TurnsSinceLastSelection;
			var moves = Rules.GenerateLegalMoves (board, board.SideToMove).ToList ();
			Assert.Equal (beforeCount, chaos.TurnsSinceLastSelection);

			// AI search also calls OnMoveApplied/OnMoveUndoing many times.
			ChessAI.ChooseMove (board, board.SideToMove, 1, rng);
			Assert.Equal (beforeCount, chaos.TurnsSinceLastSelection);

			if (moves.Count == 0) break;
			var move = moves[rng.Next (moves.Count)];
			move.Apply (board);
			var sideJustMoved = board.SideToMove;
			board.SwitchSide ();
			if (sideJustMoved == PieceColor.Black) chaos.AdvanceTurn ();
			plyCount++;
		}

		// Counter incremented once per full turn (Black move), not per legality check.
		Assert.True (chaos.TurnsSinceLastSelection <= plyCount / 2 + 1,
			$"Counter exploded: {chaos.TurnsSinceLastSelection} after {plyCount} plies");
		Rules.Variant = null;
	}

	[Theory]
	[InlineData ("OnlyPawns")]
	[InlineData ("NoCaptures")]
	[InlineData ("OnlyForward")]
	[InlineData ("KingMustMove")]
	[InlineData ("KnightsLikeBishops")]
	[InlineData ("BishopsLikeRooks")]
	[InlineData ("RooksLikeBishops")]
	[InlineData ("AllGainKnight")]
	[InlineData ("KingsCanLeap")]
	[InlineData ("MaxThreeSquares")]
	[InlineData ("MustCapture")]
	[InlineData ("NoCenter")]
	[InlineData ("NoEdge")]
	[InlineData ("NoQueenMoves")]
	[InlineData ("KnightFreeze")]
	[InlineData ("SquareColor")]
	public void Drawback_AppliedFromStart_NoKingCapture (string drawbackId) {
		var chaos = new ChaosChessRules { Interval = 999, DefaultTimer = 50 };
		var drawback = DrawbackRegistry.CreateById (drawbackId, 50);
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		chaos.ApplyDrawback (drawback, board);
		Rules.Variant = chaos;

		PlayAndAssertSafe (maxPlies: 50, seed: 11, board: board);
		Rules.Variant = null;
	}

	[Fact]
	public void Drawback_OnlyPawns_DoesNotCauseFalseCheckmate () {
		// Position where only the king can resolve check, but "Only Pawns" is active.
		// The fallback in GenerateLegalMoves should kick in and allow king moves.
		var chaos = new ChaosChessRules ();
		var drawback = DrawbackRegistry.CreateById ("OnlyPawns", 10);
		var board = Fen.Parse ("4k3/8/4Q3/8/8/8/8/4K3 b - - 0 1");
		chaos.ApplyDrawback (drawback, board);
		Rules.Variant = chaos;

		// Black king is in check from white queen. With OnlyPawns active and
		// no pawns on the board, the fallback must allow king moves.
		var moves = Rules.GenerateLegalMoves (board, PieceColor.Black).ToList ();
		Assert.NotEmpty (moves);
		// Ensure status is not Checkmate.
		Assert.NotEqual (GameStatus.Checkmate, Rules.Status (board));
		Rules.Variant = null;
	}

	// ==================== HELPERS ====================

	private void PlayAndAssertSafe (int maxPlies, int seed, BoardState board = null,
			bool advanceChaos = false, bool applyRandomDrawbacks = false) {
		board ??= Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		var rng = new Random (seed);
		var chaos = Rules.Variant as ChaosChessRules;

		int initialKings = board.AllPieces ().Count (p => p.HasTag ("royal"));
		Assert.Equal (2, initialKings);

		for (int ply = 0; ply < maxPlies; ply++) {
			var status = Rules.Status (board);
			if (IsTerminal (status)) return;

			var move = ChessAI.ChooseMove (board, board.SideToMove, 1, rng);
			if (move == null) return;

			Assert.True (Rules.IsLegal (board, move, board.SideToMove),
				$"Ply {ply}: AI chose illegal move {move.From}->{move.To}");

			// CRITICAL: this move must not capture a king.
			foreach (var removed in move.Removals) {
				Assert.False (removed.HasTag ("royal"),
					$"Ply {ply}: King captured! {move.From}->{move.To} by {board.SideToMove}. " +
					$"Status before move: {status}. " +
					$"Active drawbacks: {(chaos == null ? "n/a" : string.Join (", ", chaos.ActiveDrawbacks.Select (d => d.Name)))}");
			}

			move.Apply (board);
			var sideJustMoved = board.SideToMove;
			board.SwitchSide ();
			if (advanceChaos && chaos != null && sideJustMoved == PieceColor.Black) {
				chaos.AdvanceTurn ();
				if (applyRandomDrawbacks && chaos.SelectionDue) {
					var options = DrawbackRegistry.GetRandom (3, chaos.DefaultTimer, rng);
					if (options.Count > 0)
						chaos.ApplyDrawback (options[rng.Next (options.Count)], board);
				}
			}

			// Both kings should still exist after every move.
			int kings = board.AllPieces ().Count (p => p.HasTag ("royal"));
			Assert.Equal (initialKings, kings);
		}
	}

	private static bool IsTerminal (GameStatus status) {
		return status == GameStatus.Checkmate
			|| status == GameStatus.Stalemate
			|| (int) status >= 10; // variant-specific endings
	}
}
