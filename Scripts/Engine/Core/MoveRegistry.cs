using System;
using System.Collections.Generic;

// Central name → factory map. The data-driven piece loader (Phase 3) will
// turn YAML stanzas like
//
//     - type: OrthogonalMove
//       distance: 8
//
// into IMove instances by calling MoveRegistry.Build("OrthogonalMove", props).
//
// Built-ins self-register via the static constructor so callers don't need
// to remember a bootstrap step. Custom user-defined primitives register
// themselves the same way (Register(new MyMoveFactory())).
public static class MoveRegistry {
	private static readonly Dictionary<string, IMoveFactory> factories =
		new (StringComparer.OrdinalIgnoreCase);

	static MoveRegistry () {
		MoveFactories.RegisterBuiltins ();
	}

	public static void Register (IMoveFactory factory) {
		factories[factory.Name] = factory;
	}

	public static IMove Build (string name, IReadOnlyDictionary<string, object> properties) {
		if (!factories.TryGetValue (name, out var f))
			throw new ArgumentException ($"Unknown move primitive: '{name}'. Registered: {string.Join (", ", factories.Keys)}");
		return f.Create (properties);
	}

	public static bool IsRegistered (string name) => factories.ContainsKey (name);

	public static IEnumerable<string> RegisteredNames => factories.Keys;
}
