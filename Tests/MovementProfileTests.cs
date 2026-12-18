using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class MovementProfileTests {

	public MovementProfileTests () {
		TestHelper.RegisterStandardPieces ();
		Rules.Variant = null;
	}

	// ==================== Sampling ====================

	[Fact]
	public void Sample_Knight_HasEightLOffsets () {
		var profile = MovementSampler.SampleDefinition ("Knight");
		var expected = new (int, int)[] {
			(2, 1), (2, -1), (-2, 1), (-2, -1),
			(1, 2), (1, -2), (-1, 2), (-1, -2),
		};
		foreach (var (dx, dy) in expected) {
			var reach = profile.GetReach (dx, dy);
			Assert.True (reach != ReachType.None, $"Knight should reach ({dx},{dy})");
			Assert.True (profile.Leaps.Contains ((dx, dy)), $"Knight ({dx},{dy}) should be a leap");
		}
	}

	[Fact]
	public void Sample_Rook_HasFourOrthogonalRays () {
		var profile = MovementSampler.SampleDefinition ("Rook");
		// Sampler places piece at center (3,3). Max distance reachable in
		// ALL 4 cardinal directions from (3,3) on an 8x8 board is 3 (the
		// minimum of {3,4,3,4} for the four directions).
		for (int step = 1; step <= 3; step++) {
			Assert.NotEqual (ReachType.None, profile.GetReach (step, 0));
			Assert.NotEqual (ReachType.None, profile.GetReach (-step, 0));
			Assert.NotEqual (ReachType.None, profile.GetReach (0, step));
			Assert.NotEqual (ReachType.None, profile.GetReach (0, -step));
			Assert.Equal (ReachType.None, profile.GetReach (step, step));
		}
	}

	[Fact]
	public void Sample_Bishop_HasFourDiagonalRays () {
		var profile = MovementSampler.SampleDefinition ("Bishop");
		Assert.NotEqual (ReachType.None, profile.GetReach (1, 1));
		Assert.NotEqual (ReachType.None, profile.GetReach (2, 2));
		Assert.NotEqual (ReachType.None, profile.GetReach (-1, 1));
		Assert.NotEqual (ReachType.None, profile.GetReach (1, -1));
		// No orthogonal reach.
		Assert.Equal (ReachType.None, profile.GetReach (1, 0));
		Assert.Equal (ReachType.None, profile.GetReach (0, 1));
	}

	[Fact]
	public void Sample_Queen_HasOrthogonalAndDiagonal () {
		var profile = MovementSampler.SampleDefinition ("Queen");
		Assert.NotEqual (ReachType.None, profile.GetReach (1, 0));
		Assert.NotEqual (ReachType.None, profile.GetReach (1, 1));
		Assert.NotEqual (ReachType.None, profile.GetReach (4, 0));
		Assert.NotEqual (ReachType.None, profile.GetReach (3, 3));
	}

	[Fact]
	public void Sample_Pawn_IsAsymmetric () {
		var profile = MovementSampler.SampleDefinition ("Pawn");
		Assert.False (profile.Symmetric);
		// White pawn at center can move forward (+Y).
		Assert.NotEqual (ReachType.None, profile.GetReach (0, 1));
		// Forward diagonal captures.
		Assert.True (profile.GetReach (1, 1) is ReachType.Capture or ReachType.Both);
		Assert.True (profile.GetReach (-1, 1) is ReachType.Capture or ReachType.Both);
	}

	[Fact]
	public void Sample_King_HasSpecialCastling () {
		var profile = MovementSampler.SampleDefinition ("King");
		Assert.Contains ("CastlingMove", profile.SpecialPrimitives);
		// All 8 adjacent squares.
		for (int dx = -1; dx <= 1; dx++) {
			for (int dy = -1; dy <= 1; dy++) {
				if (dx == 0 && dy == 0) continue;
				Assert.NotEqual (ReachType.None, profile.GetReach (dx, dy));
			}
		}
	}

	// ==================== Synthesis ====================

	[Fact]
	public void Synthesize_Rook_ProducesOrthogonalPrimitives () {
		var profile = MovementSampler.SampleDefinition ("Rook");
		var specs = MovementSynthesizer.Synthesize (profile);
		Assert.Contains (specs, s => s.Type == "OrthogonalMove");
		Assert.Contains (specs, s => s.Type == "OrthogonalCapture");
		Assert.DoesNotContain (specs, s => s.Type == "DiagonalMove");
	}

	[Fact]
	public void Synthesize_Knight_ProducesLPrimitives () {
		var profile = MovementSampler.SampleDefinition ("Knight");
		var specs = MovementSynthesizer.Synthesize (profile);
		Assert.Contains (specs, s => s.Type == "LMove");
		Assert.Contains (specs, s => s.Type == "LCapture");
	}

	[Fact]
	public void Synthesize_Queen_ProducesBothOrthoAndDiag () {
		var profile = MovementSampler.SampleDefinition ("Queen");
		var specs = MovementSynthesizer.Synthesize (profile);
		Assert.Contains (specs, s => s.Type == "OrthogonalMove");
		Assert.Contains (specs, s => s.Type == "DiagonalMove");
	}

	// ==================== Round-trip invariant ====================

	[Theory]
	[InlineData ("Rook")]
	[InlineData ("Bishop")]
	[InlineData ("Queen")]
	[InlineData ("Knight")]
	[InlineData ("King")]
	public void RoundTrip_StandardPieces_PreserveProfile (string pieceId) {
		// Sample → Synthesize → register → Sample again → compare.
		var original = MovementSampler.SampleDefinition (pieceId);
		var specs = MovementSynthesizer.Synthesize (original);

		// Build a new definition from synthesized specs.
		var def = new PieceDefinition {
			Id = "__rt_" + pieceId,
			FenChar = "Z",
			Tags = System.Array.Empty<string> (),
			Moves = specs.ToArray (),
		};
		PieceLibrary.Register (def);

		var resampled = MovementSampler.SampleDefinition ("__rt_" + pieceId);

		// Compare offsets (the core invariant).
		foreach (var kv in original.Offsets) {
			Assert.True (resampled.Offsets.ContainsKey (kv.Key),
				$"{pieceId}: lost offset {kv.Key}");
			Assert.Equal (kv.Value, resampled.Offsets[kv.Key]);
		}
		foreach (var kv in resampled.Offsets) {
			Assert.True (original.Offsets.ContainsKey (kv.Key),
				$"{pieceId}: extra offset {kv.Key} after round-trip");
		}

		PieceLibrary.Unregister ("__rt_" + pieceId);
	}

	[Fact]
	public void Synthesize_ArbitraryOffsets_FallsBackToCompoundLeap () {
		// Manually build a profile with non-standard offsets.
		var profile = new MovementProfile ();
		profile.AddReach (3, 4, ReachType.Both, isLeap: true);  // weird offset
		profile.AddReach (-1, 5, ReachType.Both, isLeap: true);

		var specs = MovementSynthesizer.Synthesize (profile);
		Assert.Contains (specs, s => s.Type == "CompoundLeapMove");
	}
}
