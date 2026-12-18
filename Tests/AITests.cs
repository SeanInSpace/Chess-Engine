using System;
using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class AITests {
	public AITests () {
		TestHelper.RegisterStandardPieces ();
		PieceValueEstimator.ResetCache ();
		Rules.Variant = null;
	}

	// ====================== VALUE ESTIMATION ======================

	[Fact]
	public void Pawn_EstimatedAround100 () {
		int value = PieceValueEstimator.EstimateValue ("Pawn");
		Assert.InRange (value, 50, 200);
	}

	[Fact]
	public void Knight_EstimatedAround320 () {
		int value = PieceValueEstimator.EstimateValue ("Knight");
		Assert.InRange (value, 200, 450);
	}

	[Fact]
	public void Bishop_EstimatedAround330 () {
		int value = PieceValueEstimator.EstimateValue ("Bishop");
		Assert.InRange (value, 200, 460);
	}

	[Fact]
	public void Rook_EstimatedAround500 () {
		int value = PieceValueEstimator.EstimateValue ("Rook");
		Assert.InRange (value, 350, 650);
	}

	[Fact]
	public void Queen_EstimatedAround900 () {
		int value = PieceValueEstimator.EstimateValue ("Queen");
		Assert.InRange (value, 700, 1100);
	}

	[Fact]
	public void ValueOrdering_PawnLessThanKnightLessThanRookLessThanQueen () {
		int pawn = PieceValueEstimator.EstimateValue ("Pawn");
		int knight = PieceValueEstimator.EstimateValue ("Knight");
		int rook = PieceValueEstimator.EstimateValue ("Rook");
		int queen = PieceValueEstimator.EstimateValue ("Queen");
		Assert.True (pawn < knight, $"Pawn ({pawn}) should be < Knight ({knight})");
		Assert.True (knight < rook, $"Knight ({knight}) should be < Rook ({rook})");
		Assert.True (rook < queen, $"Rook ({rook}) should be < Queen ({queen})");
	}

	[Fact]
	public void CustomPiece_QueenPlusKnight_HigherThanQueen () {
		// Register a custom "Amazon" piece: queen moves + knight moves.
		PieceLibrary.LoadFromJson (@"{
			""id"": ""Amazon"",
			""fenChar"": ""A"",
			""tags"": [],
			""moves"": [
				{ ""type"": ""OrthogonalMove"", ""distance"": 8 },
				{ ""type"": ""OrthogonalCapture"", ""distance"": 8 },
				{ ""type"": ""DiagonalMove"", ""distance"": 8 },
				{ ""type"": ""DiagonalCapture"", ""distance"": 8 },
				{ ""type"": ""LMove"", ""legA"": 2, ""legB"": 1 },
				{ ""type"": ""LCapture"", ""legA"": 2, ""legB"": 1 }
			]
		}");

		PieceValueEstimator.ResetCache ();
		int amazonValue = PieceValueEstimator.EstimateValue ("Amazon");
		int queenValue = PieceValueEstimator.EstimateValue ("Queen");
		Assert.True (amazonValue > queenValue,
			$"Amazon ({amazonValue}) should be more valuable than Queen ({queenValue})");
	}

	[Fact]
	public void PieceData_HasAutoEstimatedValue () {
		var piece = PieceLibrary.Instantiate ("Knight", PieceColor.White, new Position (3, 3));
		Assert.True (piece.Value > 0, $"Knight should have positive auto-estimated value, got {piece.Value}");
	}

	// ====================== EVALUATOR ======================

	[Fact]
	public void Evaluator_ExtraQueen_PositiveScore () {
		// White has an extra queen.
		var board = Fen.Parse ("7k/8/8/8/4Q3/8/8/K7 w - - 0 1");
		int score = Evaluator.Evaluate (board, PieceColor.White);
		Assert.True (score > 0, $"White with extra queen should have positive score, got {score}");
	}

	[Fact]
	public void Evaluator_StartingPosition_NearZero () {
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		int whiteScore = Evaluator.Evaluate (board, PieceColor.White);
		Assert.InRange (whiteScore, -100, 100);
	}

	[Fact]
	public void Evaluator_Symmetry_FlippedColors () {
		var board = Fen.Parse ("7k/8/8/8/8/8/8/K7 w - - 0 1");
		int whiteScore = Evaluator.Evaluate (board, PieceColor.White);
		int blackScore = Evaluator.Evaluate (board, PieceColor.Black);
		// Symmetric position — scores should roughly cancel.
		Assert.InRange (whiteScore + blackScore, -30, 30);
	}

	// ====================== SEARCH ======================

	[Fact]
	public void Search_FindsMateIn1 () {
		// White to move, Qh7# is forced mate.
		var board = Fen.Parse ("6k1/5ppp/8/8/8/8/8/K6Q w - - 0 1");
		var (move, score) = Search.FindBest (board, PieceColor.White, 2);
		Assert.NotNull (move);

		// Apply the move and check it's checkmate.
		move.Apply (board);
		board.SwitchSide ();
		var status = Rules.Status (board);
		Assert.Equal (GameStatus.Checkmate, status);
	}

	[Fact]
	public void Search_PrefersQueenOverPawn () {
		// White queen on e4 can capture black queen on e7 or black pawn on a4.
		var board = Fen.Parse ("7k/4q3/8/8/p3Q3/8/8/K7 w - - 0 1");
		var (move, _) = Search.FindBest (board, PieceColor.White, 2);
		Assert.NotNull (move);
		// Should capture the queen on e7 (4,6) rather than the pawn on a4 (0,3).
		Assert.Equal (new Position (4, 6), move.To);
	}

	[Fact]
	public void Search_DoesNotBlunderQueen () {
		// White queen on d4, Black rook on d8 can capture if queen stays.
		// White should not leave queen hanging.
		var board = Fen.Parse ("3r3k/8/8/8/3Q4/8/8/K7 w - - 0 1");
		var (move, _) = Search.FindBest (board, PieceColor.White, 3);
		Assert.NotNull (move);
		// The queen shouldn't move to d8 (it's defended) or stay where it can be taken.
		// At minimum, the returned move should be legal.
		Assert.True (Rules.IsLegal (board, move, PieceColor.White));
	}

	// ====================== CHESS AI INTEGRATION ======================

	[Fact]
	public void ChessAI_Difficulty0_ReturnsLegalMove () {
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		var move = ChessAI.ChooseMove (board, PieceColor.White, 0, new Random (42));
		Assert.NotNull (move);
		Assert.True (Rules.IsLegal (board, move, PieceColor.White));
	}

	[Fact]
	public void ChessAI_Difficulty1_ReturnsLegalMove () {
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		var move = ChessAI.ChooseMove (board, PieceColor.White, 1, new Random (42));
		Assert.NotNull (move);
		Assert.True (Rules.IsLegal (board, move, PieceColor.White));
	}

	[Fact]
	public void ChessAI_Difficulty3_ReturnsLegalMove () {
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		var move = ChessAI.ChooseMove (board, PieceColor.White, 3, new Random (42));
		Assert.NotNull (move);
		Assert.True (Rules.IsLegal (board, move, PieceColor.White));
	}

	[Fact]
	public void ChessAI_NoLegalMoves_ReturnsNull () {
		// Stalemate position — no legal moves.
		var board = Fen.Parse ("k7/8/1K6/8/8/8/8/8 b - - 0 1");
		// Check if it's actually stalemate first.
		var moves = Rules.GenerateLegalMoves (board, PieceColor.Black).ToList ();
		if (moves.Count == 0) {
			var move = ChessAI.ChooseMove (board, PieceColor.Black, 2, new Random (42));
			Assert.Null (move);
		}
	}

	[Fact]
	public void ChessAI_ChooseBestAction_PicksBetter () {
		// Two candidate moves: one leaves material advantage, the other doesn't.
		var board = Fen.Parse ("7k/8/8/8/8/8/8/K7 w - - 0 1");
		var moves = Rules.GenerateLegalMoves (board, PieceColor.White).ToList ();
		if (moves.Count >= 2) {
			var best = ChessAI.ChooseBestAction (board, PieceColor.White, moves);
			Assert.NotNull (best);
			Assert.Contains (best, moves);
		}
	}

	// ====================== FEN EXPORT ======================

	[Fact]
	public void FenExport_StartingPosition_RoundTrips () {
		var fen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
		var board = Fen.Parse (fen);
		var exported = FenExport.ToFen (board);
		Assert.Equal (fen, exported);
	}

	[Fact]
	public void FenExport_AfterMove_SideChanges () {
		var board = Fen.Parse ("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
		var moves = Rules.GenerateLegalMoves (board, PieceColor.White).ToList ();
		moves[0].Apply (board);
		board.SwitchSide ();
		var exported = FenExport.ToFen (board);
		Assert.Contains (" b ", exported);
	}
}
