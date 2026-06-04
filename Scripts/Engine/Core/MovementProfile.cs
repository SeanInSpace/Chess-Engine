using System.Collections.Generic;
using System.Linq;

// Canonical "what can this piece do from a square" representation,
// independent of which IMove primitives produced it.
//
// Each entry is an (dx, dy) offset from a reference position (the piece
// at center 3,3 by convention) with a ReachType describing whether the
// piece can quietly move there, capture there, or both. The IsLeap flag
// distinguishes jump-style moves (Knight) from slide-style (Rook/Bishop)
// — both can reach the same offsets but have different blocking rules.
//
// MovementProfile is the data type the visual movement editor uses:
//   - The piece creator's grid converts user clicks into a profile.
//   - MovementSampler converts a PieceData's IMove list into a profile.
//   - MovementSynthesizer converts a profile back into MoveSpec entries.
//
// Round-trip invariant: Sample → Synthesize → Sample is identity for
// every standard piece (tested in MovementProfileTests).

public enum ReachType {
	None,    // unreachable
	Quiet,   // can move to empty square only
	Capture, // can attack enemy piece only
	Both,    // can move OR capture
}

public class MovementProfile {
	// Per-offset reach type. Missing entries imply ReachType.None.
	public Dictionary<(int dx, int dy), ReachType> Offsets { get; } = new ();

	// Offsets that are leaps (jumps over intervening pieces) vs slides.
	// Knight = all entries are leaps. Bishop = all entries are slides.
	public HashSet<(int dx, int dy)> Leaps { get; } = new ();

	// True if the moveset is the same for both colors (rook, knight).
	// False for asymmetric pieces (pawn, where forward direction depends
	// on color). The Synthesizer uses this to choose between symmetric
	// primitives (OrthogonalMove) and directional ones (ForwardMove).
	public bool Symmetric { get; set; } = true;

	// IDs of special primitives that don't fit the (dx,dy,reach) shape:
	// PromotionMove, EnPassantCapture, CastlingMove, InitialForwardVerticalMove.
	// These pass through Sample → Synthesize unchanged.
	public List<string> SpecialPrimitives { get; } = new ();

	public ReachType GetReach (int dx, int dy) {
		return Offsets.TryGetValue ((dx, dy), out var r) ? r : ReachType.None;
	}

	public void AddReach (int dx, int dy, ReachType type, bool isLeap = false) {
		var key = (dx, dy);
		if (Offsets.TryGetValue (key, out var existing))
			Offsets[key] = MergeReach (existing, type);
		else
			Offsets[key] = type;
		if (isLeap) Leaps.Add (key);
	}

	private static ReachType MergeReach (ReachType a, ReachType b) {
		if (a == b) return a;
		if (a == ReachType.None) return b;
		if (b == ReachType.None) return a;
		// Quiet + Capture = Both. Both + anything = Both.
		return ReachType.Both;
	}

	public override bool Equals (object obj) {
		if (obj is not MovementProfile other) return false;
		if (Symmetric != other.Symmetric) return false;
		if (Offsets.Count != other.Offsets.Count) return false;
		foreach (var kv in Offsets) {
			if (!other.Offsets.TryGetValue (kv.Key, out var v)) return false;
			if (v != kv.Value) return false;
		}
		if (!Leaps.SetEquals (other.Leaps)) return false;
		if (!SpecialPrimitives.OrderBy (s => s).SequenceEqual (other.SpecialPrimitives.OrderBy (s => s))) return false;
		return true;
	}

	public override int GetHashCode () => Offsets.Count;
}
