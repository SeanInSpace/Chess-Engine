using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class FogOfWarTests {

	public FogOfWarTests () {
		TestHelper.RegisterStandardPieces ();
		Rules.Variant = null;
	}

	[Fact]
	public void FogOfWar_AllowsKingCapture () {
		Rules.Variant = new FogOfWarRules ();
		// Black king on h8, white queen on h7. In standard chess, Qxh8
		// would be checkmate. In Fog of War, the queen just captures.
		var board = Fen.Parse ("7k/7Q/8/8/8/8/8/K7 w - - 0 1");
		var moves = Rules.GenerateLegalMoves (board, PieceColor.White).ToList ();
		var captureKing = moves.FirstOrDefault (m => m.To == new Position (7, 7));
		Assert.NotNull (captureKing);
		Assert.True (Rules.IsLegal (board, captureKing, PieceColor.White));
		Rules.Variant = null;
	}

	[Fact]
	public void FogOfWar_LosingKingEndsGame () {
		Rules.Variant = new FogOfWarRules ();
		// White king captured — black has won.
		var board = Fen.Parse ("7k/8/8/8/8/8/8/8 b - - 0 1");
		var status = Rules.Status (board);
		Assert.Equal (GameStatus.Checkmate, status);
		Rules.Variant = null;
	}

	[Fact]
	public void FogOfWar_BothKingsPresent_GameContinues () {
		Rules.Variant = new FogOfWarRules ();
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		var status = Rules.Status (board);
		Assert.Equal (GameStatus.Ongoing, status);
		Rules.Variant = null;
	}

	[Fact]
	public void FogOfWar_VisibleSquares_IncludesOwnPiecesAndMoves () {
		var rules = new FogOfWarRules ();
		Rules.Variant = rules;
		// White knight on b1. Visible squares should include b1 and all
		// its knight destinations.
		var board = Fen.Parse ("4k3/8/8/8/8/8/8/1N2K3 w - - 0 1");
		var visible = rules.VisibleSquares (board, PieceColor.White);
		Assert.Contains (new Position (1, 0), visible); // knight's square
		Assert.Contains (new Position (4, 0), visible); // king's square
		Assert.Contains (new Position (0, 2), visible); // knight to a3
		Assert.Contains (new Position (2, 2), visible); // knight to c3
		Assert.DoesNotContain (new Position (4, 7), visible); // enemy king e8
		Rules.Variant = null;
	}

	[Fact]
	public void FogOfWar_MoveLeavingKingInCheckIsLegal () {
		Rules.Variant = new FogOfWarRules ();
		// White king on e1, white bishop on e2 pinned by black rook on e8.
		// In standard chess, moving the bishop is illegal (exposes king).
		// In Fog of War, the move is legal (player can't see the threat).
		var board = Fen.Parse ("4r3/8/8/8/8/8/4B3/4K3 w - - 0 1");
		var bishop = board.GetPiece (4, 1);
		var moves = Rules.GenerateLegalMoves (board, PieceColor.White).ToList ();
		// Bishop has diagonal moves; at least one should be present.
		Assert.Contains (moves, m => m.From == bishop.Position);
		Rules.Variant = null;
	}

	[Fact]
	public void FogOfWar_StandardPiecesUnchanged () {
		Rules.Variant = new FogOfWarRules ();
		// Knight should still generate 8 L-shape moves from center.
		var board = Fen.Parse ("4k3/8/8/8/4N3/8/8/4K3 w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var knightMoves = Rules.GenerateLegalMoves (board, PieceColor.White)
			.Where (m => m.From == knight.Position).ToList ();
		Assert.Equal (8, knightMoves.Count);
		Rules.Variant = null;
	}
}
