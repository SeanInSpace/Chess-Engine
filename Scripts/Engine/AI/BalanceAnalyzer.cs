using System.Collections.Generic;
using System.Linq;

// Rich balance report for a piece definition. Used by the piece editor
// to display:
//   - Estimated material value (centipawns)
//   - Mobility statistics (empty vs crowded boards)
//   - Coverage (color-bound detection)
//   - Warnings about unusual configurations
//   - Similar standard pieces for comparison
//   - Ability complexity score
//
// Replaces ad-hoc number display with a structured report so the editor
// can show actionable balance suggestions.
public class BalanceReport {
	public int CentipawnValue { get; set; }
	public double EmptyMobility { get; set; }
	public double CrowdedMobility { get; set; }
	public double Coverage { get; set; }   // 0..1, 1.0 = reaches all 64 squares
	public List<string> Warnings { get; } = new ();
	public List<string> SimilarPieces { get; } = new ();
	public int AbilityComplexity { get; set; }

	public float DisplayValue => CentipawnValue / 100f;
}

// Static service for analyzing piece definitions. Wraps the measurement
// functions in PieceValueEstimator with a public API and adds warnings
// + similar-piece suggestions.
public static class BalanceAnalyzer {

	// Standard pieces and their canonical values used for "similar to" hints.
	private static readonly (string id, int value)[] StandardPieces = {
		("Pawn", 100), ("Knight", 320), ("Bishop", 330),
		("Rook", 500), ("Queen", 900),
	};

	public static BalanceReport Analyze (PieceDefinition def) {
		// Stage the definition in the library so the sampler/estimator can
		// query it through the normal pipeline.
		var report = new BalanceReport ();
		bool registered = false;
		string id = def.Id;

		if (!PieceLibrary.Contains (id)) {
			PieceLibrary.Register (def);
			registered = true;
		}

		try {
			report.CentipawnValue = PieceValueEstimator.EstimateValue (id);
			var profile = MovementSampler.SampleDefinition (id);
			report.EmptyMobility = profile.Offsets.Count;
			report.Coverage = ComputeCoverage (profile);
			report.AbilityComplexity = ScoreAbilities (def);
			AddWarnings (def, profile, report);
			AddSimilarPieces (report);
		} finally {
			if (registered) PieceLibrary.Unregister (id);
			PieceValueEstimator.ResetCache ();
		}

		return report;
	}

	public static BalanceReport Analyze (string pieceId) {
		var report = new BalanceReport {
			CentipawnValue = PieceValueEstimator.EstimateValue (pieceId),
		};
		var profile = MovementSampler.SampleDefinition (pieceId);
		report.EmptyMobility = profile.Offsets.Count;
		report.Coverage = ComputeCoverage (profile);
		AddWarnings (null, profile, report);
		AddSimilarPieces (report);
		return report;
	}

	// ==================== HELPERS ====================

	// Approximate coverage by counting unique reachable offsets relative
	// to all 63 non-self offsets on an 8×8 board. A color-bound bishop
	// reaches ~30 of ~63 = ~0.48.
	private static double ComputeCoverage (MovementProfile profile) {
		int reached = profile.Offsets.Count;
		return System.Math.Min (1.0, reached / 63.0);
	}

	private static int ScoreAbilities (PieceDefinition def) {
		if (def.Abilities == null) return 0;
		// Naive: each ability counts as 1 point of complexity.
		// Resurrect and Summon weigh more because they create pieces.
		int score = 0;
		foreach (var spec in def.Abilities) {
			score += spec.Type switch {
				"Resurrect" => 3,
				"Summon" => 2,
				"RangedLineAttack" => 2,
				"AdjacentSwap" => 1,
				_ => 1,
			};
		}
		return score;
	}

	private static void AddWarnings (PieceDefinition def, MovementProfile profile, BalanceReport report) {
		if (profile.Offsets.Count == 0)
			report.Warnings.Add ("Piece has no movement (frozen).");

		// Capture-only detection: no quiet offsets.
		bool hasQuiet = false, hasCapture = false;
		foreach (var r in profile.Offsets.Values) {
			if (r == ReachType.Quiet || r == ReachType.Both) hasQuiet = true;
			if (r == ReachType.Capture || r == ReachType.Both) hasCapture = true;
		}
		if (!hasQuiet && profile.Offsets.Count > 0)
			report.Warnings.Add ("Piece cannot move quietly — capture-only.");
		if (!hasCapture && profile.Offsets.Count > 0)
			report.Warnings.Add ("Piece cannot capture anything.");

		// Color-bound (very rough): if all offsets share parity of dx+dy.
		if (profile.Offsets.Count >= 2) {
			int firstParity = -1;
			bool allSameParity = true;
			foreach (var key in profile.Offsets.Keys) {
				int p = System.Math.Abs ((key.Item1 + key.Item2)) % 2;
				if (firstParity == -1) firstParity = p;
				else if (p != firstParity) { allSameParity = false; break; }
			}
			if (allSameParity)
				report.Warnings.Add ("Color-bound: piece can only reach one square color.");
		}

		// High value warning.
		if (report.CentipawnValue > 1200)
			report.Warnings.Add ($"Very high value ({report.CentipawnValue / 100f:F1}) — likely overpowered.");
	}

	private static void AddSimilarPieces (BalanceReport report) {
		// Find the two standard pieces closest in centipawn value.
		var sorted = StandardPieces
			.OrderBy (p => System.Math.Abs (p.value - report.CentipawnValue))
			.Take (2)
			.ToList ();
		foreach (var (id, value) in sorted)
			report.SimilarPieces.Add ($"{id} ({value / 100f:F1})");
	}
}
