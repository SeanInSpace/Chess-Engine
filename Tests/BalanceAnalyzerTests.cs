using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class BalanceAnalyzerTests {

	public BalanceAnalyzerTests () {
		TestHelper.RegisterStandardPieces ();
		Rules.Variant = null;
	}

	[Fact]
	public void Analyze_Knight_GivesReasonableValue () {
		var report = BalanceAnalyzer.Analyze ("Knight");
		Assert.InRange (report.CentipawnValue, 200, 500);
		Assert.True (report.EmptyMobility > 0);
		Assert.NotEmpty (report.SimilarPieces);
	}

	[Fact]
	public void Analyze_FrozenPiece_GeneratesWarning () {
		// Piece with no moves at all.
		PieceLibrary.LoadFromJson (@"{
			""id"": ""__Frozen"",
			""fenChar"": ""F"",
			""tags"": [],
			""moves"": []
		}");
		var def = new PieceDefinition {
			Id = "__Frozen",
			FenChar = "F",
			Tags = System.Array.Empty<string> (),
			Moves = System.Array.Empty<MoveSpec> (),
		};
		var report = BalanceAnalyzer.Analyze (def);
		Assert.Contains (report.Warnings, w => w.Contains ("no movement"));
		PieceLibrary.Unregister ("__Frozen");
	}

	[Fact]
	public void Analyze_SimilarPieces_PicksNearestStandards () {
		// Knight is close to 320 cp. Should suggest Knight or Bishop.
		var report = BalanceAnalyzer.Analyze ("Knight");
		Assert.Contains (report.SimilarPieces, s => s.StartsWith ("Knight"));
	}

	[Fact]
	public void Analyze_PieceValueEstimator_StillMatches () {
		// The new BalanceAnalyzer is in addition to PieceValueEstimator;
		// they should agree on centipawn value for standard pieces.
		int viaEstimator = PieceValueEstimator.EstimateValue ("Queen");
		var report = BalanceAnalyzer.Analyze ("Queen");
		// Estimator caches per-piece, so should be exact match.
		Assert.Equal (viaEstimator, report.CentipawnValue);
	}
}
