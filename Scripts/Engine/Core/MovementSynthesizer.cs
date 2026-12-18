using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

// Inverse of MovementSampler: turn a MovementProfile back into the
// minimum set of MoveSpec entries that reproduce it.
//
// Pattern detection runs most-specific to least-specific:
//   1. Orthogonal rays at distance N (rook-like)
//   2. Diagonal rays at distance N (bishop-like)
//   3. Forward-only patterns (pawn-like, for asymmetric profiles)
//   4. Knight L-shape leaps (a,b) for any a,b
//   5. Anything left over → CompoundLeapMove with explicit offsets
//
// Specials (Castling, EnPassant, Promotion) are emitted from the
// profile's SpecialPrimitives list — they pass through verbatim.
public static class MovementSynthesizer {

	public static List<MoveSpec> Synthesize (MovementProfile profile) {
		var unconsumed = new Dictionary<(int, int), ReachType> (profile.Offsets);
		var unconsumedLeaps = new HashSet<(int, int)> (profile.Leaps);
		var specs = new List<MoveSpec> ();

		// --- Specials pass through (only the ones safe to emit bare) ---
		// CastlingMove etc. require parameters the profile doesn't carry;
		// the UI configures them through a separate form and adds them to
		// the spec list manually. Synthesizer only emits parameterless specials.
		foreach (var name in profile.SpecialPrimitives.Distinct ()) {
			if (IsParameterlessSpecial (name)) specs.Add (MakeSpec (name));
		}

		if (profile.Symmetric) {
			// --- Sliding rays first (consume slide offsets) ---
			RecognizeOrthogonalSlide (unconsumed, unconsumedLeaps, specs);
			RecognizeDiagonalSlide (unconsumed, unconsumedLeaps, specs);
		} else {
			// Asymmetric (pawn-style): forward moves and forward diagonal captures.
			RecognizeForwardSlide (unconsumed, specs);
			RecognizeForwardDiagonalCapture (unconsumed, specs);
		}

		// --- Knight-style L leaps ---
		RecognizeLLeaps (unconsumed, unconsumedLeaps, specs);

		// --- Anything left becomes a CompoundLeapMove ---
		if (unconsumed.Count > 0) {
			var hops = new List<object[]> ();
			foreach (var kv in unconsumed.OrderBy (k => k.Key.Item1).ThenBy (k => k.Key.Item2)) {
				bool quiet = kv.Value == ReachType.Quiet || kv.Value == ReachType.Both;
				bool capture = kv.Value == ReachType.Capture || kv.Value == ReachType.Both;
				hops.Add (new object[] { kv.Key.Item1, kv.Key.Item2, quiet, capture });
			}
			specs.Add (MakeSpec ("CompoundLeapMove", new Dictionary<string, object> {
				["hops"] = hops.ToArray (),
			}));
		}

		return specs;
	}

	// ==================== Orthogonal ray detection ====================

	private static readonly (int dx, int dy)[] OrthoDirs = {
		(1, 0), (-1, 0), (0, 1), (0, -1),
	};

	private static readonly (int dx, int dy)[] DiagDirs = {
		(1, 1), (1, -1), (-1, 1), (-1, -1),
	};

	private static void RecognizeOrthogonalSlide (Dictionary<(int, int), ReachType> reach,
			HashSet<(int, int)> leaps, List<MoveSpec> specs) {
		// Find the longest distance N such that ALL 4 cardinal directions
		// have reach for steps 1..N, none of which are leaps. The shared
		// distance is the rook's range.
		int distance = LongestRayInAllDirections (reach, leaps, OrthoDirs, out var quiet, out var capture);
		if (distance == 0) return;

		// Consume the offsets we used.
		foreach (var (dx, dy) in OrthoDirs) {
			for (int step = 1; step <= distance; step++) {
				reach.Remove ((dx * step, dy * step));
			}
		}

		if (quiet)
			specs.Add (MakeSpec ("OrthogonalMove", new Dictionary<string, object> { ["distance"] = distance }));
		if (capture)
			specs.Add (MakeSpec ("OrthogonalCapture", new Dictionary<string, object> { ["distance"] = distance }));
	}

	private static void RecognizeDiagonalSlide (Dictionary<(int, int), ReachType> reach,
			HashSet<(int, int)> leaps, List<MoveSpec> specs) {
		int distance = LongestRayInAllDirections (reach, leaps, DiagDirs, out var quiet, out var capture);
		if (distance == 0) return;

		foreach (var (dx, dy) in DiagDirs) {
			for (int step = 1; step <= distance; step++) {
				reach.Remove ((dx * step, dy * step));
			}
		}

		if (quiet)
			specs.Add (MakeSpec ("DiagonalMove", new Dictionary<string, object> { ["distance"] = distance }));
		if (capture)
			specs.Add (MakeSpec ("DiagonalCapture", new Dictionary<string, object> { ["distance"] = distance }));
	}

	// Walk each direction outward; longest distance where ALL directions
	// still have reach. Out flags say whether the rays support quiet or
	// capture (we emit primitives for whichever are populated). Returns 0
	// if any direction lacks even step 1.
	private static int LongestRayInAllDirections (Dictionary<(int, int), ReachType> reach,
			HashSet<(int, int)> leaps, (int dx, int dy)[] dirs,
			out bool quiet, out bool capture) {
		quiet = capture = false;
		int distance = 0;
		for (int step = 1; step <= 8; step++) {
			bool allPresent = true;
			foreach (var (dx, dy) in dirs) {
				var key = (dx * step, dy * step);
				if (!reach.TryGetValue (key, out var r) || r == ReachType.None) {
					allPresent = false; break;
				}
				if (leaps.Contains (key)) {
					allPresent = false; break;
				}
				if (r == ReachType.Quiet || r == ReachType.Both) quiet = true;
				if (r == ReachType.Capture || r == ReachType.Both) capture = true;
			}
			if (!allPresent) break;
			distance = step;
		}
		// If the candidate distance has mismatched quiet/capture across
		// rays, that's fine — we keep both flags from any direction.
		return distance;
	}

	// ==================== Forward (pawn-style) ====================

	// White pawn = +Y forward. We sample white pieces by convention.
	private static void RecognizeForwardSlide (Dictionary<(int, int), ReachType> reach,
			List<MoveSpec> specs) {
		int distance = 0;
		for (int step = 1; step <= 8; step++) {
			if (!reach.TryGetValue ((0, step), out var r) || r == ReachType.None) break;
			if (r != ReachType.Quiet && r != ReachType.Both) break;
			distance = step;
		}
		if (distance == 0) return;
		for (int step = 1; step <= distance; step++) reach.Remove ((0, step));
		specs.Add (MakeSpec ("ForwardMove", new Dictionary<string, object> { ["distance"] = distance }));
	}

	private static void RecognizeForwardDiagonalCapture (Dictionary<(int, int), ReachType> reach,
			List<MoveSpec> specs) {
		int distance = 0;
		for (int step = 1; step <= 8; step++) {
			bool ok = true;
			foreach (int sx in new[] { -1, 1 }) {
				if (!reach.TryGetValue ((sx * step, step), out var r)) { ok = false; break; }
				if (r != ReachType.Capture && r != ReachType.Both) { ok = false; break; }
			}
			if (!ok) break;
			distance = step;
		}
		if (distance == 0) return;
		for (int step = 1; step <= distance; step++) {
			reach.Remove ((-step, step));
			reach.Remove ((step, step));
		}
		specs.Add (MakeSpec ("ForwardDiagonalCapture", new Dictionary<string, object> { ["distance"] = distance }));
	}

	// ==================== L-shape leaps ====================

	private static void RecognizeLLeaps (Dictionary<(int, int), ReachType> reach,
			HashSet<(int, int)> leaps, List<MoveSpec> specs) {
		// Group leap offsets by (|dx|, |dy|) reduced to legA >= legB.
		var groups = new Dictionary<(int a, int b), List<(int dx, int dy)>> ();
		foreach (var key in reach.Keys.ToList ()) {
			if (!leaps.Contains (key)) continue;
			int dx = key.Item1, dy = key.Item2;
			int a = Math.Max (Math.Abs (dx), Math.Abs (dy));
			int b = Math.Min (Math.Abs (dx), Math.Abs (dy));
			if (a == 0 || a == b) continue; // not an L
			var g = (a, b);
			if (!groups.TryGetValue (g, out var list)) {
				list = new List<(int, int)> ();
				groups[g] = list;
			}
			list.Add (key);
		}

		foreach (var (g, list) in groups) {
			// Expected L-shape offsets are the 8 permutations of (±a, ±b)
			// and (±b, ±a), but only if a != b.
			var expected = ExpectedLOffsets (g.a, g.b).ToHashSet ();
			if (!expected.IsSubsetOf (list)) continue;

			// All 8 covered → emit LMove and/or LCapture.
			bool quiet = false, capture = false;
			foreach (var p in expected) {
				if (!reach.TryGetValue (p, out var r)) continue;
				if (r == ReachType.Quiet || r == ReachType.Both) quiet = true;
				if (r == ReachType.Capture || r == ReachType.Both) capture = true;
			}
			foreach (var p in expected) reach.Remove (p);

			if (quiet)
				specs.Add (MakeSpec ("LMove", new Dictionary<string, object> { ["legA"] = g.a, ["legB"] = g.b }));
			if (capture)
				specs.Add (MakeSpec ("LCapture", new Dictionary<string, object> { ["legA"] = g.a, ["legB"] = g.b }));
		}
	}

	private static IEnumerable<(int, int)> ExpectedLOffsets (int a, int b) {
		yield return (+a, +b);
		yield return (+a, -b);
		yield return (-a, +b);
		yield return (-a, -b);
		if (a != b) {
			yield return (+b, +a);
			yield return (+b, -a);
			yield return (-b, +a);
			yield return (-b, -a);
		}
	}

	private static bool IsParameterlessSpecial (string name) {
		return name == "EnPassantCaptureMove"
			|| name == "EnPassantCapture"
			|| name == "PromotionMove";
	}

	// ==================== Helpers ====================

	private static MoveSpec MakeSpec (string type, Dictionary<string, object> props = null) {
		var spec = new MoveSpec { Type = type };
		if (props == null) return spec;
		foreach (var kv in props) {
			spec.Properties[kv.Key] = JsonSerializer.SerializeToElement (kv.Value);
		}
		return spec;
	}
}
