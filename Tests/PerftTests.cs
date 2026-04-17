using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

// Perft (PERFormance Test) counts leaf nodes at a given depth in the legal
// move tree. Known-correct values for standard positions are compared
// against our move generator to catch bugs.

public class PerftTests {
	public PerftTests () {
		TestHelper.RegisterStandardPieces ();
	}

	// ---- Starting position (no special rules at depth ≤ 4) ----

	[Theory]
	[InlineData (1, 20)]
	[InlineData (2, 400)]
	[InlineData (3, 8_902)]
	[InlineData (4, 197_281)]
	public void StartingPosition (int depth, long expected) {
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		Assert.Equal (expected, Perft (board, depth));
	}

	// ---- Simple positions ----

	[Fact]
	public void LoneKingCenter_Has8Moves () {
		var board = Fen.Parse ("8/8/8/8/4K3/8/8/8 w - - 0 1");
		Assert.Equal (8, Perft (board, 1));
	}

	[Fact]
	public void LoneKingCorner_Has3Moves () {
		var board = Fen.Parse ("K7/8/8/8/8/8/8/8 w - - 0 1");
		Assert.Equal (3, Perft (board, 1));
	}

	[Fact]
	public void KingVsKing_KingsCantApproach () {
		var board = Fen.Parse ("8/8/8/3k4/8/3K4/8/8 w - - 0 1");
		Assert.Equal (5, Perft (board, 1));
	}

	// ---- Castling ----

	[Fact]
	public void CastlingBothSides_Depth1 () {
		// White can castle both sides; black pieces cleared.
		// King e1 + rooks a1/h1 + 2 pawns for structure.
		var board = Fen.Parse ("8/8/8/8/8/8/8/R3K2R w KQ - 0 1");
		// King: 5 normal + 2 castling = 7. Rook a1: 7 moves. Rook h1: 7 moves.
		// But some overlap (king moves vs rook moves share squares — they don't
		// conflict, different pieces). Count with perft.
		long depth1 = Perft (board, 1);
		// King has 5 normal moves (d1,d2,e2,f2,f1) + 2 castling (g1, c1) = 7
		// Rook a1: a2-a8(7) + b1,c1,d1 (3, but d1 is blocked by... no, king on e1)
		// a1 rook: a2..a8 = 7, b1 c1 d1 = 3 → total 10
		// h1 rook: h2..h8 = 7, g1 f1 = 2 → total 9
		// But king's normal moves include d1, f1 — which overlap with rook destinations?
		// No, they don't overlap. Each piece generates independently.
		// Total: 7 (king) + 10 (a-rook) + 9 (h-rook) = 26
		Assert.Equal (26, depth1);
	}

	[Fact]
	public void CastlingBlocked_ByPiece () {
		// Bishop on f1 blocks kingside castling.
		var board = Fen.Parse ("8/8/8/8/8/8/8/R3KB1R w KQ - 0 1");
		// King: d1,d2,e2,f2 + queenside castle c1 = 5
		// Rook a1: a2..a8(7) + b1 c1 d1(3) = 10
		// Rook h1: h2..h8(7) + g1(1) = 8
		// Bishop f1: e2,d3,c4,b5,a6 + g2,h3 = 7
		// Total = 30. More than the no-bishop position (26) because the
		// bishop's own moves compensate for the lost kingside castle.
		Assert.Equal (30, Perft (board, 1));
	}

	// ---- En passant ----

	[Fact]
	public void EnPassant_WhiteCaptures () {
		// White pawn e5, black pawn just double-pushed d7-d5. EP target = d6.
		var board = Fen.Parse ("8/8/8/3pP3/8/8/8/4K2k w - d6 0 1");
		// White pawn on e5: forward to e6 (1 move) + EP capture d6 (1 move) = 2 pawn moves.
		// White king on e1: 5 moves (d1,d2,e2,f2,f1). Wait, king is on e1?
		// FEN: "4K2k" = king on e1 (x=4,y=0) and black king on h1 (x=7,y=0).
		// Actually kings on same rank could be in mutual check range. Let me fix.
		// Use: white king a1, black king h8.
		var board2 = Fen.Parse ("7k/8/8/3pP3/8/8/8/K7 w - d6 0 1");
		// White pawn e5 (4,4): e6 forward (4,5) + d6 EP capture (3,5) = 2 pawn moves.
		// White king a1 (0,0): 3 moves (a2, b1, b2).
		// Total = 5.
		Assert.Equal (5, Perft (board2, 1));
	}

	[Fact]
	public void EnPassant_BlackCaptures () {
		// Black pawn d4, white pawn just double-pushed e2-e4. EP target = e3.
		var board = Fen.Parse ("7k/8/8/8/3pP3/8/8/K7 b - e3 0 1");
		// Black pawn d4 (3,3): d3 forward (3,2) + e3 EP capture (4,2) = 2 pawn moves.
		// Black king h8 (7,7): 3 moves (g8, g7, h7).
		// Total = 5.
		Assert.Equal (5, Perft (board, 1));
	}

	// ---- Promotion ----

	[Fact]
	public void Promotion_WhitePushes () {
		// White pawn on e7, no enemy piece ahead. Promotes on e8.
		var board = Fen.Parse ("7k/4P3/8/8/8/8/8/K7 w - - 0 1");
		// Pawn e7→e8 promotes to Q/R/B/N = 4 moves.
		// King a1: 3 moves.
		// Total = 7.
		Assert.Equal (7, Perft (board, 1));
	}

	[Fact]
	public void Promotion_WhiteCapturePromotes () {
		// White pawn on e7, black rook on d8. Pawn can push e8 OR capture d8.
		var board = Fen.Parse ("3r3k/4P3/8/8/8/8/8/K7 w - - 0 1");
		// Pawn: e8 push (4 promotions) + d8 capture (4 promotions) = 8 moves.
		// King: 3 moves.
		// Total = 11.
		Assert.Equal (11, Perft (board, 1));
	}

	// ---- Kiwipete: the classic perft-debugging position ----
	// "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq -"
	// Exercises castling, en passant (after d5 captures), pins, etc.

	[Theory]
	[InlineData (1, 48)]
	[InlineData (2, 2_039)]
	[InlineData (3, 97_862)]
	public void Kiwipete (int depth, long expected) {
		var board = Fen.Parse ("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
		Assert.Equal (expected, Perft (board, depth));
	}

	// The perft engine.
	private static long Perft (BoardState board, int depth) {
		if (depth == 0) return 1;

		long nodes = 0;
		var moves = Rules.GenerateLegalMoves (board, board.SideToMove).ToList ();
		foreach (var move in moves) {
			move.Apply (board);
			board.SwitchSide ();
			nodes += Perft (board, depth - 1);
			board.SwitchSide ();
			move.Undo (board);
		}
		return nodes;
	}
}
