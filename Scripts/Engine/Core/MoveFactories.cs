using System;
using System.Collections.Generic;
using System.Linq;

// Factories for all built-in IMove primitives. Each is registered with
// MoveRegistry on first use so that PieceData.Moves can be populated from
// a JSON definition by name.
//
// Adding a new built-in primitive: write the IMove class, add a factory
// here, add a Register(...) call in RegisterBuiltins. That's it.
public static class MoveFactories {
	internal static void RegisterBuiltins () {
		MoveRegistry.Register (new OrthogonalMoveFactory ());
		MoveRegistry.Register (new OrthogonalCaptureFactory ());
		MoveRegistry.Register (new DiagonalMoveFactory ());
		MoveRegistry.Register (new DiagonalCaptureFactory ());
		MoveRegistry.Register (new ForwardMoveFactory ());
		MoveRegistry.Register (new InitialForwardVerticalMoveFactory ());
		MoveRegistry.Register (new ForwardDiagonalCaptureFactory ());
		MoveRegistry.Register (new LMoveFactory ());
		MoveRegistry.Register (new LCaptureFactory ());
		MoveRegistry.Register (new EnPassantCaptureMoveFactory ());
		MoveRegistry.Register (new PromotionMoveFactory ());
		MoveRegistry.Register (new CastlingMoveFactory ());
	}

	private static int Int (IReadOnlyDictionary<string, object> p, string key) {
		if (!p.TryGetValue (key, out var v))
			throw new ArgumentException ($"Missing required integer property '{key}'.");
		return Convert.ToInt32 (v);
	}

	private static string Str (IReadOnlyDictionary<string, object> p, string key, string fallback = null) {
		if (p.TryGetValue (key, out var v)) return v?.ToString () ?? fallback;
		return fallback;
	}

	private static bool Bool (IReadOnlyDictionary<string, object> p, string key, bool fallback = true) {
		if (p.TryGetValue (key, out var v)) return Convert.ToBoolean (v);
		return fallback;
	}

	// ---------- original primitives ----------

	public class OrthogonalMoveFactory : IMoveFactory {
		public string Name => "OrthogonalMove";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new OrthogonalMove (Int (p, "distance"));
	}

	public class OrthogonalCaptureFactory : IMoveFactory {
		public string Name => "OrthogonalCapture";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new OrthogonalCapture (Int (p, "distance"));
	}

	public class DiagonalMoveFactory : IMoveFactory {
		public string Name => "DiagonalMove";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new DiagonalMove (Int (p, "distance"));
	}

	public class DiagonalCaptureFactory : IMoveFactory {
		public string Name => "DiagonalCapture";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new DiagonalCapture (Int (p, "distance"));
	}

	public class ForwardMoveFactory : IMoveFactory {
		public string Name => "ForwardMove";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new ForwardMove (Int (p, "distance"));
	}

	public class InitialForwardVerticalMoveFactory : IMoveFactory {
		public string Name => "InitialForwardVerticalMove";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new InitialForwardVerticalMove (Int (p, "distance"));
	}

	public class ForwardDiagonalCaptureFactory : IMoveFactory {
		public string Name => "ForwardDiagonalCapture";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new ForwardDiagonalCapture (Int (p, "distance"));
	}

	public class LMoveFactory : IMoveFactory {
		public string Name => "LMove";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new LMove (Int (p, "legA"), Int (p, "legB"));
	}

	public class LCaptureFactory : IMoveFactory {
		public string Name => "LCapture";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new LCapture (Int (p, "legA"), Int (p, "legB"));
	}

	// ---------- Phase 6 primitives ----------

	public class EnPassantCaptureMoveFactory : IMoveFactory {
		public string Name => "EnPassantCapture";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new EnPassantCaptureMove ();
	}

	public class PromotionMoveFactory : IMoveFactory {
		public string Name => "PromotionMove";
		public IMove Create (IReadOnlyDictionary<string, object> p) {
			string[] options = null;
			if (p.TryGetValue ("promotionOptions", out var v) && v is object[] arr) {
				options = arr.Select (o => o.ToString ()).ToArray ();
			}
			return new PromotionMove (options);
		}
	}

	public class CastlingMoveFactory : IMoveFactory {
		public string Name => "CastlingMove";
		public IMove Create (IReadOnlyDictionary<string, object> p) =>
			new CastlingMove (
				partnerTag: Str (p, "partnerTag", "castle-partner"),
				selfDistance: Int (p, "selfDistance"),
				requirePathClear: Bool (p, "requirePathClear", true),
				requireSelfPathSafe: Bool (p, "requireSelfPathSafe", true),
				requireNeitherMoved: Bool (p, "requireNeitherMoved", true)
			);
	}
}
