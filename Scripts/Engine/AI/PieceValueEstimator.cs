using System;
using System.Collections.Generic;
using System.Linq;

// Estimates the material value of any piece (standard or custom) by measuring
// its mobility on synthetic boards and mapping to centipawns via interpolation
// against the 5 standard pieces with known values.
//
// Approach: compute a single composite "reach score" for each piece (moves +
// attacks on empty and crowded boards, penalised for color-boundness), then
// interpolate between the nearest calibration anchors. This avoids the
// overfitting that a regression with 5 points / 5 params caused.
public static class PieceValueEstimator {

	// Known anchors sorted by value.
	private static readonly (string id, int value)[] Anchors = {
		("Pawn", 100), ("Knight", 320), ("Bishop", 330),
		("Rook", 500), ("Queen", 900),
	};

	private static bool calibrated;
	private static readonly List<(double score, int value)> curve = new ();
	private static readonly Dictionary<string, int> cache = new (StringComparer.OrdinalIgnoreCase);

	// Move types that don't contribute to combat value.
	private static readonly HashSet<string> IgnoredMoveTypes = new (StringComparer.OrdinalIgnoreCase) {
		"CastlingMove", "EnPassantCapture", "PromotionMove", "InitialForwardVerticalMove",
	};

	public static int EstimateValue (string pieceId) {
		if (cache.TryGetValue (pieceId, out var cached)) return cached;
		if (!calibrated) Calibrate ();

		double score = ComputeReachScore (pieceId);
		int value = Interpolate (score);
		value = Math.Max (10, value);
		cache[pieceId] = value;
		return value;
	}

	public static float EstimateDisplayValue (string pieceId) => EstimateValue (pieceId) / 100f;

	public static void ResetCache () {
		cache.Clear ();
		calibrated = false;
		curve.Clear ();
	}

	private static void Calibrate () {
		curve.Clear ();
		foreach (var (id, value) in Anchors) {
			if (!PieceLibrary.Contains (id)) continue;
			double score = ComputeReachScore (id);
			curve.Add ((score, value));
			cache[id] = value;
		}
		curve.Sort ((a, b) => a.score.CompareTo (b.score));
		calibrated = true;
	}

	// Single composite number capturing a piece's overall capability.
	private static double ComputeReachScore (string pieceId) {
		double emptyMoves = MeasureEmptyBoardMobility (pieceId);
		double attacks = MeasureEmptyBoardAttacks (pieceId);
		double crowded = MeasureCrowdedMobility (pieceId, 15);
		double coverage = MeasureCoverage (pieceId);

		// Attacks are slightly more valuable than quiet moves.
		// Crowded mobility shows real-game usefulness.
		// Coverage penalty for color-bound pieces (bishop = ~0.5).
		return (emptyMoves + attacks * 1.2 + crowded * 0.8) * coverage;
	}

	// Piecewise-linear interpolation on the calibration curve.
	private static int Interpolate (double score) {
		if (curve.Count == 0) return (int) (score * 30);
		if (curve.Count == 1) {
			double ratio = curve[0].score > 0 ? score / curve[0].score : 1;
			return (int) (curve[0].value * ratio);
		}

		// Below the lowest anchor.
		if (score <= curve[0].score) {
			double ratio = curve[0].score > 0 ? score / curve[0].score : 0;
			return (int) (curve[0].value * ratio);
		}

		// Above the highest anchor — extrapolate linearly from the last segment.
		if (score >= curve[^1].score) {
			var (s1, v1) = curve[^2];
			var (s2, v2) = curve[^1];
			double slope = (s2 - s1) > 0.001 ? (double) (v2 - v1) / (s2 - s1) : 0;
			return (int) (v2 + slope * (score - s2));
		}

		// Between two anchors — linear interpolation.
		for (int i = 0; i < curve.Count - 1; i++) {
			if (score >= curve[i].score && score <= curve[i + 1].score) {
				var (s1, v1) = curve[i];
				var (s2, v2) = curve[i + 1];
				double t = (s2 - s1) > 0.001 ? (score - s1) / (s2 - s1) : 0;
				return (int) (v1 + t * (v2 - v1));
			}
		}

		return (int) (curve[^1].value);
	}

	// ==================== MEASUREMENTS ====================

	private static double MeasureEmptyBoardMobility (string pieceId) {
		var board = new BoardState ();
		int total = 0;
		int squares = 0;

		for (int x = 0; x < 8; x++) {
			for (int y = 0; y < 8; y++) {
				var pos = new Position (x, y);
				var piece = PieceLibrary.InstantiateRaw (pieceId, PieceColor.White, pos);
				board.SetPiece (pos, piece);
				foreach (var m in piece.Moves) {
					if (ShouldIgnoreMove (m)) continue;
					total += m.GenerateMoves (board, pos).Count ();
				}
				squares++;
				board.SetPiece (pos, null);
			}
		}

		return squares > 0 ? (double) total / squares : 0;
	}

	private static double MeasureEmptyBoardAttacks (string pieceId) {
		var board = new BoardState ();
		int total = 0;
		int squares = 0;

		for (int x = 0; x < 8; x++) {
			for (int y = 0; y < 8; y++) {
				var pos = new Position (x, y);
				var piece = PieceLibrary.InstantiateRaw (pieceId, PieceColor.White, pos);
				board.SetPiece (pos, piece);
				foreach (var m in piece.Moves) {
					if (ShouldIgnoreMove (m)) continue;
					total += m.GenerateAttackedSquares (board, pos).Count ();
				}
				squares++;
				board.SetPiece (pos, null);
			}
		}

		return squares > 0 ? (double) total / squares : 0;
	}

	private static double MeasureCrowdedMobility (string pieceId, int trials) {
		int totalMoves = 0;
		int placements = 0;
		var localRng = new Random (123);

		for (int t = 0; t < trials; t++) {
			var board = new BoardState ();
			PlaceRandomPieces (board, 16, localRng);

			var emptySquares = new List<Position> ();
			for (int x = 0; x < 8; x++)
				for (int y = 0; y < 8; y++)
					if (board.GetPiece (x, y) == null)
						emptySquares.Add (new Position (x, y));

			int count = Math.Min (8, emptySquares.Count);
			for (int i = 0; i < count; i++) {
				int idx = localRng.Next (emptySquares.Count);
				var pos = emptySquares[idx];
				emptySquares.RemoveAt (idx);

				var piece = PieceLibrary.InstantiateRaw (pieceId, PieceColor.White, pos);
				board.SetPiece (pos, piece);
				foreach (var m in piece.Moves) {
					if (ShouldIgnoreMove (m)) continue;
					totalMoves += m.GenerateMoves (board, pos).Count ();
				}
				placements++;
				board.SetPiece (pos, null);
			}
		}

		return placements > 0 ? (double) totalMoves / placements : 0;
	}

	private static double MeasureCoverage (string pieceId) {
		var starts = new[] {
			new Position (3, 3), new Position (4, 4),
			new Position (0, 0), new Position (7, 7),
		};

		int totalReachable = 0;
		int tests = 0;

		foreach (var start in starts) {
			var reachable = new HashSet<Position> { start };
			var frontier = new Queue<Position> ();
			frontier.Enqueue (start);
			var board = new BoardState ();

			while (frontier.Count > 0 && reachable.Count < 64) {
				var current = frontier.Dequeue ();
				var piece = PieceLibrary.InstantiateRaw (pieceId, PieceColor.White, current);
				board.SetPiece (current, piece);
				foreach (var m in piece.Moves) {
					if (ShouldIgnoreMove (m)) continue;
					foreach (var action in m.GenerateMoves (board, current)) {
						if (reachable.Add (action.To))
							frontier.Enqueue (action.To);
					}
				}
				board.SetPiece (current, null);
			}

			totalReachable += reachable.Count;
			tests++;
		}

		return tests > 0 ? (double) totalReachable / tests / 64.0 : 0;
	}

	// ==================== HELPERS ====================

	private static bool ShouldIgnoreMove (IMove m) {
		var typeName = m.GetType ().Name;
		return IgnoredMoveTypes.Contains (typeName);
	}

	private static void PlaceRandomPieces (BoardState board, int count, Random r) {
		var all = new List<Position> ();
		for (int x = 0; x < 8; x++)
			for (int y = 0; y < 8; y++)
				all.Add (new Position (x, y));

		for (int i = all.Count - 1; i > 0; i--) {
			int j = r.Next (i + 1);
			(all[i], all[j]) = (all[j], all[i]);
		}

		string[] fillers = { "Pawn", "Knight", "Bishop", "Rook" };
		for (int i = 0; i < count && i < all.Count; i++) {
			var pos = all[i];
			var color = i < count / 2 ? PieceColor.White : PieceColor.Black;
			var id = fillers[r.Next (fillers.Length)];
			if (!PieceLibrary.Contains (id)) continue;
			board.SetPiece (pos, new PieceData (id, color, pos));
		}
	}
}
