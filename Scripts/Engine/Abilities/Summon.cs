using System.Collections.Generic;

// Place one or more new pieces on the board centred at the target square.
// `pieceId` is the piece definition to instantiate (e.g. "Wall", "Pawn").
// `pattern` is a list of (dx, dy) offsets relative to the target square —
// every offset becomes a placed piece. The classic 1x3 ice-wall is
// `pattern = [(0,0), (1,0), (-1,0)]` with target 2 squares ahead of the
// caster.
//
// `neutralOwnership` adds the "neutral" tag to each summoned piece so it
// belongs to neither side. When false, summons inherit the caster's color.
//
// All target squares must fit on the board and be empty for the ability
// to be available at that target.
public class Summon : IAbility {
	public string Id => "Summon";
	public string Name => "Summon";
	public string Description => "Place a piece or wall on the board.";
	public TargetingMode Targeting => TargetingMode.AreaOfEffect;

	public string PieceId { get; }
	public bool NeutralOwnership { get; }
	public (int dx, int dy)[] Pattern { get; }
	public int Range { get; }
	public bool ForwardOnly { get; }

	public Summon (string pieceId, bool neutralOwnership, (int dx, int dy)[] pattern,
			int range, bool forwardOnly) {
		PieceId = pieceId;
		NeutralOwnership = neutralOwnership;
		Pattern = pattern;
		Range = range;
		ForwardOnly = forwardOnly;
	}

	private IEnumerable<Position> CandidateTargets (BoardState board, PieceData self, Position from) {
		int r = Range == 0 ? System.Math.Max (board.Width, board.Height) : Range;
		int fySign = self.Color == PieceColor.White ? 1 : -1;

		for (int dx = -r; dx <= r; dx++) {
			for (int dy = -r; dy <= r; dy++) {
				if (dx == 0 && dy == 0) continue;
				if (ForwardOnly && dy * fySign <= 0) continue;
				var target = from.Offset (dx, dy);
				if (!board.InBounds (target)) continue;
				yield return target;
			}
		}
	}

	private bool PatternFits (BoardState board, Position target) {
		foreach (var (dx, dy) in Pattern) {
			var sq = target.Offset (dx, dy);
			if (!board.InBounds (sq)) return false;
			if (board.GetPiece (sq) != null) return false;
		}
		return true;
	}

	public IEnumerable<Position> ValidTargets (BoardState board, PieceData self, Position from) {
		// PieceLibrary lookup is needed at action creation time, so just
		// validate the geometry here.
		foreach (var target in CandidateTargets (board, self, from)) {
			if (PatternFits (board, target)) yield return target;
		}
	}

	public IEnumerable<Position> AffectedSquares (BoardState board, PieceData self, Position from, Position target) {
		foreach (var (dx, dy) in Pattern) {
			var sq = target.Offset (dx, dy);
			if (board.InBounds (sq)) yield return sq;
		}
	}

	public MoveAction CreateAction (BoardState board, PieceData self, Position from, Position target) {
		if (!PatternFits (board, target)) return null;
		var effects = new List<Effect> ();
		foreach (var (dx, dy) in Pattern) {
			var sq = target.Offset (dx, dy);
			if (!PieceLibrary.Contains (PieceId)) return null;
			var piece = PieceLibrary.InstantiateRaw (PieceId, self.Color, sq);
			if (NeutralOwnership) piece.Tags.Add ("neutral");
			effects.Add (new PlaceEffect (piece, sq));
		}
		return new ComposedAction (from, target, effects);
	}
}

public class SummonFactory : IAbilityFactory {
	public string Name => "Summon";
	public IAbility Create (IReadOnlyDictionary<string, object> p) {
		string pieceId = p.TryGetValue ("pieceId", out var i) ? i?.ToString () ?? "Pawn" : "Pawn";
		bool neutral = !p.TryGetValue ("neutralOwnership", out var n) || System.Convert.ToBoolean (n);
		int range = p.TryGetValue ("range", out var r) ? System.Convert.ToInt32 (r) : 2;
		bool forwardOnly = p.TryGetValue ("forwardOnly", out var f) && System.Convert.ToBoolean (f);

		// Pattern as object[] of object[] each [dx, dy].
		var pattern = new List<(int, int)> ();
		if (p.TryGetValue ("pattern", out var pat) && pat is object[] arr) {
			foreach (var entry in arr) {
				if (entry is object[] pair && pair.Length >= 2) {
					int dx = System.Convert.ToInt32 (pair[0]);
					int dy = System.Convert.ToInt32 (pair[1]);
					pattern.Add ((dx, dy));
				}
			}
		}
		if (pattern.Count == 0) pattern.Add ((0, 0)); // default: place at the target
		return new Summon (pieceId, neutral, pattern.ToArray (), range, forwardOnly);
	}
}
