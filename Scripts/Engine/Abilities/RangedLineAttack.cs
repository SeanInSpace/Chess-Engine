using System.Collections.Generic;

// Directional or omnidirectional ranged attack: capture an enemy piece up
// to `range` squares away without the attacker moving. When
// `requireLineOfSight` is true, the attack stops at the first piece (so
// it can only hit the closest enemy in each direction). When false, it
// can target any enemy within chebyshev range regardless of blockers.
//
// `forward` restricts the ray to only the piece's forward direction(s).
// For pawns, that means one direction (+Y for white, -Y for black).
// For omnidirectional pieces, set `forward = false` to attack any
// ortho/diagonal direction.
public class RangedLineAttack : IAbility {
	public string Id => "RangedLineAttack";
	public string Name => "Ranged Attack";
	public string Description => "Capture a piece at distance without moving.";
	public TargetingMode Targeting => TargetingMode.SingleSquare;

	public int Range { get; }
	public bool Forward { get; }
	public bool RequireLineOfSight { get; }

	public RangedLineAttack (int range, bool forward, bool requireLineOfSight) {
		Range = range;
		Forward = forward;
		RequireLineOfSight = requireLineOfSight;
	}

	// Eight directions: cardinals + diagonals.
	private static readonly (int dx, int dy)[] AllDirs = {
		(1, 0), (-1, 0), (0, 1), (0, -1),
		(1, 1), (1, -1), (-1, 1), (-1, -1),
	};

	private IEnumerable<(int dx, int dy)> Directions (PieceColor side) {
		if (!Forward) return AllDirs;
		int fy = side == PieceColor.White ? 1 : -1;
		// Forward = +Y for white, -Y for black; only the four directions
		// with that y component (incl. straight forward and forward diagonals).
		return new (int dx, int dy)[] {
			(0, fy), (1, fy), (-1, fy),
		};
	}

	public IEnumerable<Position> ValidTargets (BoardState board, PieceData self, Position from) {
		foreach (var (dx, dy) in Directions (self.Color)) {
			for (int step = 1; step <= Range; step++) {
				var target = from.Offset (dx * step, dy * step);
				if (!board.InBounds (target)) break;
				var occupant = board.GetPiece (target);
				if (occupant == null) {
					if (RequireLineOfSight) continue; // keep scanning to find first enemy
					continue;
				}
				// Hit the first non-empty square — return it if it's a valid victim.
				if (occupant.Color != self.Color && !occupant.IsNeutral) {
					yield return target;
				}
				// With LOS, stop at first piece (friendly or enemy).
				if (RequireLineOfSight) break;
			}
		}
	}

	public IEnumerable<Position> AffectedSquares (BoardState board, PieceData self, Position from, Position target) {
		yield return target;
	}

	public MoveAction CreateAction (BoardState board, PieceData self, Position from, Position target) {
		var victim = board.GetPiece (target);
		if (victim == null) return null;
		return new ComposedAction (from, target, new () {
			new RemoveEffect (victim, target, self.Color),
		});
	}
}

public class RangedLineAttackFactory : IAbilityFactory {
	public string Name => "RangedLineAttack";
	public IAbility Create (System.Collections.Generic.IReadOnlyDictionary<string, object> p) {
		int range = p.TryGetValue ("range", out var r) ? System.Convert.ToInt32 (r) : 3;
		bool forward = p.TryGetValue ("forward", out var f) && System.Convert.ToBoolean (f);
		bool los = !p.TryGetValue ("requireLineOfSight", out var l) || System.Convert.ToBoolean (l);
		return new RangedLineAttack (range, forward, los);
	}
}
