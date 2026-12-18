using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

// One entry in a piece definition's `abilities` array. Mirrors MoveSpec
// for the ability subsystem.
//
// Example JSON:
//     { "type": "RangedLineAttack", "range": 3, "forward": true }
//   →  Type = "RangedLineAttack",
//      Properties = { "range": 3, "forward": true }
public class AbilitySpec {
	public string Type { get; set; }

	[JsonExtensionData]
	public Dictionary<string, JsonElement> Properties { get; set; } = new ();

	public IAbility Build () {
		var props = new Dictionary<string, object> (StringComparer.OrdinalIgnoreCase);
		foreach (var kv in Properties) {
			props[kv.Key] = JsonElementToObject (kv.Value);
		}
		return AbilityRegistry.Build (Type, props);
	}

	private static object JsonElementToObject (JsonElement e) {
		switch (e.ValueKind) {
			case JsonValueKind.Number:
				if (e.TryGetInt32 (out var i)) return i;
				return e.GetDouble ();
			case JsonValueKind.String: return e.GetString ();
			case JsonValueKind.True: return true;
			case JsonValueKind.False: return false;
			case JsonValueKind.Array:
				return e.EnumerateArray ().Select (JsonElementToObject).ToArray ();
			default: return e.ToString ();
		}
	}
}

public interface IAbilityFactory {
	string Name { get; }
	IAbility Create (IReadOnlyDictionary<string, object> properties);
}
