using System;

// Maps variant ID strings (from GameConfig) to IVariantRules instances.
// New variants register here — one line per variant.
public static class VariantFactory {
	public static IVariantRules Create (string id) {
		return (id ?? "Standard").ToLowerInvariant () switch {
			"standard" => new StandardRules (),
			// Phase 2
			"horde" => new HordeRules (),
			"kingofthehill" or "koth" => new KingOfTheHillRules (),
			"threecheck" or "3check" => new ThreeCheckRules (),
			// Phase 3
			"antichess" => new AntichessRules (),
			"racingkings" => new RacingKingsRules (),
			// Phase 5-8 (stubs until implemented)
			"atomic" => new AtomicRules (),
			"crazyhouse" => new CrazyhouseRules (),
			"duckchess" or "duck" => new DuckChessRules (),
			"chaoschess" or "chaos" => new ChaosChessRules (),
			"fogofwar" or "fog" or "darkchess" => new FogOfWarRules (),
			_ => new StandardRules (),
		};
	}
}
