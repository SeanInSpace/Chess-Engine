using System;
using System.Collections.Generic;
using System.Linq;

// Static registry of all available drawback types. ChaosChessRules draws
// random subsets from here for the selection UI.
public static class DrawbackRegistry {
	private static readonly List<Func<int, Drawback>> factories = new () {
		timer => new OnlyPawnsDrawback { RemainingTurns = timer },
		timer => new NoCapturesDrawback { RemainingTurns = timer },
		timer => new OnlyForwardDrawback { RemainingTurns = timer },
		timer => new KingMustMoveDrawback { RemainingTurns = timer },
		_ => new NoCastlingDrawback { RemainingTurns = -1 },
		_ => new PawnsBackwardDrawback { RemainingTurns = -1 },
		timer => new KnightsMoveLikeBishopsDrawback { RemainingTurns = timer },
		_ => new BishopKnightSwapDrawback { RemainingTurns = 0 }, // instant
		timer => new AllPiecesGainKnightDrawback { RemainingTurns = timer },
		timer => new SquareColorRestrictionDrawback { RemainingTurns = timer },
	};

	public static List<Drawback> GetRandom (int count, int defaultTimer, Random rng = null) {
		rng ??= new Random ();
		return factories
			.OrderBy (_ => rng.Next ())
			.Take (count)
			.Select (f => f (defaultTimer))
			.ToList ();
	}

	public static Drawback CreateById (string id, int timer) {
		return id switch {
			"OnlyPawns" => new OnlyPawnsDrawback { RemainingTurns = timer },
			"NoCaptures" => new NoCapturesDrawback { RemainingTurns = timer },
			"OnlyForward" => new OnlyForwardDrawback { RemainingTurns = timer },
			"KingMustMove" => new KingMustMoveDrawback { RemainingTurns = timer },
			"NoCastling" => new NoCastlingDrawback { RemainingTurns = -1 },
			"PawnsBackward" => new PawnsBackwardDrawback { RemainingTurns = -1 },
			"KnightsLikeBishops" => new KnightsMoveLikeBishopsDrawback { RemainingTurns = timer },
			"BishopKnightSwap" => new BishopKnightSwapDrawback { RemainingTurns = 0 },
			"AllGainKnight" => new AllPiecesGainKnightDrawback { RemainingTurns = timer },
			"SquareColor" => new SquareColorRestrictionDrawback { RemainingTurns = timer },
			_ => new OnlyPawnsDrawback { RemainingTurns = timer },
		};
	}
}
