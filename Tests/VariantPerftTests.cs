using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class VariantPerftTests {
	public VariantPerftTests () {
		TestHelper.RegisterStandardPieces ();
	}

	// --- Three-Check uses standard rules for move gen (only win condition differs) ---

	[Fact]
	public void ThreeCheck_StartingPosition_Depth1 () {
		// Same as standard — 20 moves.
		var rules = new ThreeCheckRules ();
		Rules.Variant = rules;
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		Assert.Equal (20, Perft (board, 1));
		Rules.Variant = null;
	}

	// --- King of the Hill uses standard move gen ---

	[Fact]
	public void KingOfTheHill_StartingPosition_Depth1 () {
		var rules = new KingOfTheHillRules ();
		Rules.Variant = rules;
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		Assert.Equal (20, Perft (board, 1));
		Rules.Variant = null;
	}

	// --- Antichess: same depth-1 count (no captures available on move 1) ---

	[Fact]
	public void Antichess_StartingPosition_Depth1 () {
		var rules = new AntichessRules ();
		Rules.Variant = rules;
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		// No captures available at depth 1, so all 20 moves are legal.
		Assert.Equal (20, Perft (board, 1));
		Rules.Variant = null;
	}

	[Fact]
	public void Antichess_StartingPosition_Depth2 () {
		var rules = new AntichessRules ();
		Rules.Variant = rules;
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		// Same as standard at depth 2 (no captures yet).
		Assert.Equal (400, Perft (board, 2));
		Rules.Variant = null;
	}

	// --- Antichess with forced capture ---

	[Fact]
	public void Antichess_ForcedCapture () {
		var rules = new AntichessRules ();
		Rules.Variant = rules;
		// White pawn on d4, black pawn on e5. White must capture.
		var board = Fen.Parse ("k7/8/8/4p3/3P4/8/8/K7 w - - 0 1");
		var moves = Rules.GenerateLegalMoves (board, PieceColor.White).ToList ();
		// Only dxe5 should be legal (forced capture). King moves are not captures.
		Assert.Single (moves);
		Assert.Equal (new Position (4, 4), moves[0].To); // e5
		Rules.Variant = null;
	}

	// --- Racing Kings: no checks allowed ---

	[Fact]
	public void RacingKings_StartingPosition_Depth1 () {
		var rules = new RacingKingsRules ();
		Rules.Variant = rules;
		var board = Fen.Parse ("8/8/8/8/8/8/krbnNBRK/qrbnNBRQ w - - 0 1");
		long depth1 = Perft (board, 1);
		// Exact count depends on which moves don't give check.
		// Just verify it's positive and less than unconstrained.
		Assert.True (depth1 > 0, "Racing Kings should have at least one legal move");
		Assert.True (depth1 < 40, $"Racing Kings depth 1 should be constrained, got {depth1}");
		Rules.Variant = null;
	}

	// --- Horde: custom starting position ---

	[Fact]
	public void Horde_StartingPosition_Depth1 () {
		var rules = new HordeRules ();
		Rules.Variant = rules;
		var board = Fen.Parse (rules.StartingFen);
		long depth1 = Perft (board, 1);
		// White (pawns only) should have many pawn moves.
		Assert.True (depth1 > 0, "Horde should have legal moves for White");
		Rules.Variant = null;
	}

	// --- Standard chess is unaffected by variant framework ---

	[Fact]
	public void StandardVariant_IdenticalToNoVariant () {
		Rules.Variant = new StandardRules ();
		var board1 = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		long withVariant = Perft (board1, 3);

		Rules.Variant = null;
		var board2 = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		long withoutVariant = Perft (board2, 3);

		Assert.Equal (withoutVariant, withVariant);
		Assert.Equal (8902, withVariant);
	}

	// The perft engine.
	private static long Perft (BoardState board, int depth) {
		if (depth == 0) return 1;

		long nodes = 0;
		var moves = Rules.GenerateLegalMoves (board, board.SideToMove).ToList ();
		foreach (var move in moves) {
			move.Apply (board);
			Rules.Variant?.OnMoveApplied (board, move, board.SideToMove);
			board.SwitchSide ();
			nodes += Perft (board, depth - 1);
			board.SwitchSide ();
			Rules.Variant?.OnMoveUndoing (board, move, board.SideToMove);
			move.Undo (board);
		}
		return nodes;
	}
}
