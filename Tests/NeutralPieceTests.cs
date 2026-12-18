using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class NeutralPieceTests {

	public NeutralPieceTests () {
		TestHelper.RegisterStandardPieces ();
		Rules.Variant = null;
	}

	private static PieceData MakeWall (Position at) {
		// Synthesize a neutral wall piece: blocks movement, threatens nothing.
		// Uses Pawn ID for sprite/render fallback; tags it as neutral.
		var wall = new PieceData ("Pawn", PieceColor.White, at);
		wall.Tags.Add ("neutral");
		return wall;
	}

	[Fact]
	public void NeutralPiece_DoesNotAttack () {
		// Wall placed between kings. Without the neutral tag, the pawn
		// "wall" would attack diagonally and put the black king in check.
		var board = Fen.Parse ("8/8/8/8/8/8/8/k6K w - - 0 1");
		var wall = MakeWall (new Position (1, 1));
		board.SetPiece (wall.Position, wall);

		Assert.True (wall.IsNeutral);
		Assert.False (Rules.IsInCheck (board, PieceColor.Black));
		Assert.False (Rules.IsSquareAttackedBy (board, new Position (0, 0), PieceColor.White));
	}

	[Fact]
	public void NeutralPiece_BlocksMovement () {
		// White rook on a1, neutral wall on a4, kings out of the way.
		// Rook should slide to a2/a3 but be blocked at a4.
		var board = Fen.Parse ("k7/8/8/8/8/8/8/R6K w - - 0 1");
		var wall = MakeWall (new Position (0, 3));
		board.SetPiece (wall.Position, wall);

		var rook = board.GetPiece (0, 0);
		var moves = rook.Moves
			.SelectMany (m => m.GenerateMoves (board, rook.Position))
			.Where (a => a.To.X == 0)
			.Select (a => a.To)
			.ToList ();
		Assert.Contains (new Position (0, 1), moves);
		Assert.Contains (new Position (0, 2), moves);
		Assert.DoesNotContain (new Position (0, 3), moves);
		Assert.DoesNotContain (new Position (0, 4), moves);
	}

	[Fact]
	public void DuckChessDuck_IsNeutral () {
		var rules = new DuckChessRules ();
		Rules.Variant = rules;
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");

		// Place duck via the duck-placement action.
		var placements = rules.GenerateDuckPlacements (board).ToList ();
		Assert.NotEmpty (placements);
		var firstPlacement = placements.First ();
		firstPlacement.Apply (board);

		var duck = board.GetPiece (firstPlacement.To);
		Assert.NotNull (duck);
		Assert.True (duck.IsNeutral);
		Rules.Variant = null;
	}
}
