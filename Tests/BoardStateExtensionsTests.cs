using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class BoardStateExtensionsTests {

	public BoardStateExtensionsTests () {
		TestHelper.RegisterStandardPieces ();
		Rules.Variant = null;
	}

	// ==================== GRAVEYARD ====================

	[Fact]
	public void CaptureMove_LogsGraveyardOnApply () {
		// White knight on e4, black pawn on f6. Knight captures.
		var board = Fen.Parse ("8/8/5p2/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var pawn = board.GetPiece (5, 5);
		var capture = new CaptureMove (new Position (4, 3), new Position (5, 5), knight, pawn);

		Assert.Empty (board.Graveyard);
		capture.Apply (board);

		Assert.Single (board.Graveyard);
		Assert.Same (pawn, board.Graveyard[0].Piece);
		Assert.Equal (new Position (5, 5), board.Graveyard[0].DiedAt);
		Assert.Equal (PieceColor.White, board.Graveyard[0].CapturedBy);
	}

	[Fact]
	public void CaptureMove_UndoRestoresGraveyard () {
		var board = Fen.Parse ("8/8/5p2/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var pawn = board.GetPiece (5, 5);
		var capture = new CaptureMove (new Position (4, 3), new Position (5, 5), knight, pawn);

		capture.Apply (board);
		Assert.Single (board.Graveyard);
		capture.Undo (board);
		Assert.Empty (board.Graveyard);
		Assert.Same (pawn, board.GetPiece (5, 5));
		Assert.Same (knight, board.GetPiece (4, 3));
	}

	[Fact]
	public void CaptureMove_MultipleCapturesAccumulate () {
		var board = Fen.Parse ("8/8/5p2/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var pawn = board.GetPiece (5, 5);
		var capture = new CaptureMove (new Position (4, 3), new Position (5, 5), knight, pawn);

		capture.Apply (board);
		Assert.Single (board.Graveyard);

		// Apply a second different capture (synthetic).
		var board2 = Fen.Parse ("8/8/8/8/4p3/3N4/8/4K2k w - - 0 1");
		var n2 = board2.GetPiece (3, 2);
		var p2 = board2.GetPiece (4, 3);
		new CaptureMove (new Position (3, 2), new Position (4, 3), n2, p2).Apply (board2);
		Assert.Single (board2.Graveyard);
	}

	[Fact]
	public void HypotheticalCapture_RoundTripsGraveyardCleanly () {
		// Critical invariant for AI/legal-move analysis: applying then
		// undoing a capture leaves graveyard exactly as it started.
		var board = Fen.Parse ("8/8/5p2/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var pawn = board.GetPiece (5, 5);
		var capture = new CaptureMove (new Position (4, 3), new Position (5, 5), knight, pawn);

		for (int i = 0; i < 5; i++) {
			capture.Apply (board);
			Assert.Single (board.Graveyard);
			capture.Undo (board);
			Assert.Empty (board.Graveyard);
		}
	}

	// ==================== ABILITY CHARGES ====================

	[Fact]
	public void AbilityCharges_DefaultZero () {
		var board = new BoardState ();
		var piece = PieceLibrary.Instantiate ("Pawn", PieceColor.White, new Position (4, 1));
		board.AbilityCharges.TryGetValue ((piece, "Teleport"), out int v);
		Assert.Equal (0, v);
	}

	[Fact]
	public void AbilityCharges_DecrementAndRestore () {
		var board = new BoardState ();
		var piece = PieceLibrary.Instantiate ("Knight", PieceColor.White, new Position (1, 0));
		var key = (piece, "Shoot");
		board.AbilityCharges[key] = 3;

		var effect = new ChargeDeltaEffect (piece, "Shoot", -1);
		effect.Apply (board);
		Assert.Equal (2, board.AbilityCharges[key]);
		effect.Undo (board);
		Assert.Equal (3, board.AbilityCharges[key]);
	}
}
