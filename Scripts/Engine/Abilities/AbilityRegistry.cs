using System;
using System.Collections.Generic;

// Central name → IAbilityFactory map. Mirrors MoveRegistry but for the
// ability subsystem. Built-in abilities register themselves via a static
// constructor on AbilityFactories (added in Phase 5).
public static class AbilityRegistry {
	private static readonly Dictionary<string, IAbilityFactory> factories =
		new (StringComparer.OrdinalIgnoreCase);

	static AbilityRegistry () {
		AbilityFactories.RegisterBuiltins ();
	}

	public static void Register (IAbilityFactory factory) {
		factories[factory.Name] = factory;
	}

	public static IAbility Build (string name, IReadOnlyDictionary<string, object> properties) {
		if (!factories.TryGetValue (name, out var f))
			throw new ArgumentException ($"Unknown ability: '{name}'. Registered: {string.Join (", ", factories.Keys)}");
		return f.Create (properties);
	}

	public static bool IsRegistered (string name) => factories.ContainsKey (name);

	public static IEnumerable<string> RegisteredNames => factories.Keys;
}

// Registers all built-in abilities. Custom abilities can be added by
// calling AbilityRegistry.Register from elsewhere.
public static class AbilityFactories {
	internal static void RegisterBuiltins () {
		AbilityRegistry.Register (new RangedLineAttackFactory ());
		AbilityRegistry.Register (new ResurrectFactory ());
		AbilityRegistry.Register (new SummonFactory ());
		AbilityRegistry.Register (new AdjacentSwapFactory ());
	}
}
