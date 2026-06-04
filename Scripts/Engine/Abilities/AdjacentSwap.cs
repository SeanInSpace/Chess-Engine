using System.Collections.Generic;

// Swap positions with another piece within `range`. Kings are never
// swappable (would let you teleport the king around).
//
// This is the ability-system version of the existing SwapMove primitive,
// expressed in terms of Effects so it benefits from atomic Apply/Undo
// and graveyard hooks. Unlike SwapMove, it can be wrapped in
// ConditionalAbility for charges and other gating.
public class AdjacentSwap : IAbility {
	public string Id => "AdjacentSwap";
	public string Name => "Swap";
	public string Description => "Swap places with a nearby piece.";
	public TargetingMode Targeting => TargetingMode.SingleSquare;

	public int Range { get; }
	public bool WithEnemies { get; }
	public bool WithFriendlies { get; }

	public AdjacentSwap (int range, bool withEnemies, bool withFriendlies) {
		Range = range;
		WithEnemies = withEnemies;
		WithFriendlies = withFriendlies;
	}

	public IEnumerable<Position> ValidTargets (BoardState board, PieceData self, Position from) {
		int r = Range == 0 ? System.Math.Max (board.Width, board.Height) : Range;
		for (int dx = -r; dx <= r; dx++) {
			for (int dy = -r; dy <= r; dy++) {
				if (dx == 0 && dy == 0) continue;
				var target = from.Offset (dx, dy);
				if (!board.InBounds (target)) continue;
				var other = board.GetPiece (target);
				if (other == null) continue;
				if (other.HasTag ("royal")) continue;
				bool friend = other.Color == self.Color;
				if (friend && !WithFriendlies) continue;
				if (!friend && !WithEnemies) continue;
				yield return target;
			}
		}
	}

	public IEnumerable<Position> AffectedSquares (BoardState board, PieceData self, Position from, Position target) {
		yield return from;
		yield return target;
	}

	public MoveAction CreateAction (BoardState board, PieceData self, Position from, Position target) {
		var other = board.GetPiece (target);
		if (other == null) return null;
		// Use the existing SwapAction for atomic, correct swap semantics.
		// Composing two RelocateEffects doesn't work because the second
		// effect's SetPiece(from, null) would erase the relocated `other`.
		return new SwapAction (from, target, self, other);
	}
}

public class AdjacentSwapFactory : IAbilityFactory {
	public string Name => "AdjacentSwap";
	public IAbility Create (IReadOnlyDictionary<string, object> p) {
		int range = p.TryGetValue ("range", out var r) ? System.Convert.ToInt32 (r) : 1;
		bool enemies = p.TryGetValue ("withEnemies", out var e) && System.Convert.ToBoolean (e);
		bool friends = !p.TryGetValue ("withFriendlies", out var f) || System.Convert.ToBoolean (f);
		return new AdjacentSwap (range, enemies, friends);
	}
}
