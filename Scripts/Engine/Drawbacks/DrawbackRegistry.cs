using System;
using System.Collections.Generic;
using System.Linq;

// Static registry of all available drawback types. ChaosChessRules draws
// random subsets from here for the selection UI.
//
// Each entry has its own timer formula based on how restrictive it is:
// - Severe restrictions (King Must Move) get short timers
// - Mild buffs/swaps may be permanent or longer-lived
// - Instant effects (piece swaps) have RemainingTurns = 0
public static class DrawbackRegistry {

	// (factory, timer-multiplier-on-base): final timer = max(1, round(base * mult)).
	// Use mult <= 0 for permanent (-1) or instant (0).
	private static readonly List<(Func<int, Drawback> factory, double multiplier)> entries = new () {
		// Severe restrictions — short
		(t => new OnlyPawnsDrawback { RemainingTurns = ScaleTimer (t, 0.6) }, 0.6),
		(t => new KingMustMoveDrawback { RemainingTurns = ScaleTimer (t, 0.5) }, 0.5),
		(t => new NoQueenMovesDrawback { RemainingTurns = ScaleTimer (t, 0.5) }, 0.5),
		(t => new KnightFreezeDrawback { RemainingTurns = ScaleTimer (t, 0.7) }, 0.7),
		// Moderate restrictions — medium
		(t => new NoCapturesDrawback { RemainingTurns = ScaleTimer (t, 0.8) }, 0.8),
		(t => new OnlyForwardDrawback { RemainingTurns = ScaleTimer (t, 1.0) }, 1.0),
		(t => new SquareColorRestrictionDrawback { RemainingTurns = ScaleTimer (t, 0.9) }, 0.9),
		(t => new NoCenterDrawback { RemainingTurns = ScaleTimer (t, 1.2) }, 1.2),
		(t => new NoEdgeDrawback { RemainingTurns = ScaleTimer (t, 1.0) }, 1.0),
		(t => new MaxThreeSquaresDrawback { RemainingTurns = ScaleTimer (t, 1.1) }, 1.1),
		(t => new MustCaptureDrawback { RemainingTurns = ScaleTimer (t, 1.0) }, 1.0),
		// Movement transformations — longer
		(t => new KnightsMoveLikeBishopsDrawback { RemainingTurns = ScaleTimer (t, 1.5) }, 1.5),
		(t => new BishopsLikeRooksDrawback { RemainingTurns = ScaleTimer (t, 1.5) }, 1.5),
		(t => new RooksLikeBishopsDrawback { RemainingTurns = ScaleTimer (t, 1.5) }, 1.5),
		(t => new AllPiecesGainKnightDrawback { RemainingTurns = ScaleTimer (t, 1.3) }, 1.3),
		(t => new KingsCanLeapDrawback { RemainingTurns = ScaleTimer (t, 1.4) }, 1.4),
		// Permanent or instant effects
		(_ => new NoCastlingDrawback { RemainingTurns = -1 }, -1),
		(_ => new PawnsBackwardDrawback { RemainingTurns = -1 }, -1),
		(_ => new BishopKnightSwapDrawback { RemainingTurns = 0 }, 0),
	};

	private static int ScaleTimer (int baseTimer, double multiplier) {
		return System.Math.Max (1, (int) System.Math.Round (baseTimer * multiplier));
	}

	public static List<Drawback> GetRandom (int count, int defaultTimer, Random rng = null) {
		rng ??= new Random ();
		return entries
			.OrderBy (_ => rng.Next ())
			.Take (count)
			.Select (e => e.factory (defaultTimer))
			.ToList ();
	}

	public static Drawback CreateById (string id, int timer) {
		return id switch {
			"OnlyPawns" => new OnlyPawnsDrawback { RemainingTurns = ScaleTimer (timer, 0.6) },
			"NoCaptures" => new NoCapturesDrawback { RemainingTurns = ScaleTimer (timer, 0.8) },
			"OnlyForward" => new OnlyForwardDrawback { RemainingTurns = timer },
			"KingMustMove" => new KingMustMoveDrawback { RemainingTurns = ScaleTimer (timer, 0.5) },
			"NoCastling" => new NoCastlingDrawback { RemainingTurns = -1 },
			"PawnsBackward" => new PawnsBackwardDrawback { RemainingTurns = -1 },
			"KnightsLikeBishops" => new KnightsMoveLikeBishopsDrawback { RemainingTurns = ScaleTimer (timer, 1.5) },
			"BishopKnightSwap" => new BishopKnightSwapDrawback { RemainingTurns = 0 },
			"AllGainKnight" => new AllPiecesGainKnightDrawback { RemainingTurns = ScaleTimer (timer, 1.3) },
			"SquareColor" => new SquareColorRestrictionDrawback { RemainingTurns = ScaleTimer (timer, 0.9) },
			"BishopsLikeRooks" => new BishopsLikeRooksDrawback { RemainingTurns = ScaleTimer (timer, 1.5) },
			"RooksLikeBishops" => new RooksLikeBishopsDrawback { RemainingTurns = ScaleTimer (timer, 1.5) },
			"NoCenter" => new NoCenterDrawback { RemainingTurns = ScaleTimer (timer, 1.2) },
			"NoEdge" => new NoEdgeDrawback { RemainingTurns = timer },
			"MaxThreeSquares" => new MaxThreeSquaresDrawback { RemainingTurns = ScaleTimer (timer, 1.1) },
			"MustCapture" => new MustCaptureDrawback { RemainingTurns = timer },
			"NoQueenMoves" => new NoQueenMovesDrawback { RemainingTurns = ScaleTimer (timer, 0.5) },
			"KnightFreeze" => new KnightFreezeDrawback { RemainingTurns = ScaleTimer (timer, 0.7) },
			"KingsCanLeap" => new KingsCanLeapDrawback { RemainingTurns = ScaleTimer (timer, 1.4) },
			_ => new OnlyPawnsDrawback { RemainingTurns = timer },
		};
	}
}
