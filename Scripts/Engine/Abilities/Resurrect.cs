using System.Collections.Generic;

// Bring a captured friendly piece back from the graveyard to an empty
// square within `range` of the caster. Consumes one "Resurrect" charge.
//
// Only restores friendly pieces. If `restoreLatest` is true, the most
// recently captured friendly piece is restored regardless of where it
// died; if false, the player picks any matching graveyard entry whose
// death square is within range of the target square.
//
// For simplicity, this implementation always restores the most recently
// captured friendly piece (restoreLatest semantics). A multi-target UI
// for picking a specific dead piece is a UI follow-up.
public class Resurrect : IAbility {
	public string Id => "Resurrect";
	public string Name => "Resurrect";
	public string Description => "Place a captured friendly piece on an adjacent empty square.";
	public TargetingMode Targeting => TargetingMode.SingleSquare;

	public int Range { get; }

	public Resurrect (int range) {
		Range = range;
	}

	private int FindLatestFriendlyIndex (BoardState board, PieceColor side) {
		for (int i = board.Graveyard.Count - 1; i >= 0; i--) {
			if (board.Graveyard[i].Piece.Color == side) return i;
		}
		return -1;
	}

	public IEnumerable<Position> ValidTargets (BoardState board, PieceData self, Position from) {
		if (FindLatestFriendlyIndex (board, self.Color) < 0) yield break;

		for (int dx = -Range; dx <= Range; dx++) {
			for (int dy = -Range; dy <= Range; dy++) {
				if (dx == 0 && dy == 0) continue;
				var target = from.Offset (dx, dy);
				if (!board.InBounds (target)) continue;
				if (board.GetPiece (target) != null) continue; // empty squares only
				yield return target;
			}
		}
	}

	public IEnumerable<Position> AffectedSquares (BoardState board, PieceData self, Position from, Position target) {
		yield return target;
	}

	public MoveAction CreateAction (BoardState board, PieceData self, Position from, Position target) {
		int idx = FindLatestFriendlyIndex (board, self.Color);
		if (idx < 0) return null;
		return new ComposedAction (from, target, new () {
			new RestoreFromGraveyardEffect (idx, target),
		});
	}
}

public class ResurrectFactory : IAbilityFactory {
	public string Name => "Resurrect";
	public IAbility Create (IReadOnlyDictionary<string, object> p) {
		int range = p.TryGetValue ("range", out var r) ? System.Convert.ToInt32 (r) : 1;
		return new Resurrect (range);
	}
}
