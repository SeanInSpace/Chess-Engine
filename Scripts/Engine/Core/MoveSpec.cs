using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

// One entry in a piece definition's `moves` array. The `type` field names
// a registered IMoveFactory; everything else is captured into Properties
// via JsonExtensionData and handed to the factory as a property bag.
//
// Example JSON:
//     { "type": "OrthogonalMove", "distance": 8 }
//   →  Type = "OrthogonalMove", Properties = { "distance": 8 }
public class MoveSpec {
	public string Type { get; set; }

	[JsonExtensionData]
	public Dictionary<string, JsonElement> Properties { get; set; } = new ();

	public IMove Build () {
		var props = new Dictionary<string, object> (StringComparer.OrdinalIgnoreCase);
		foreach (var kv in Properties) {
			props[kv.Key] = JsonElementToObject (kv.Value);
		}
		return MoveRegistry.Build (Type, props);
	}

	// Conservative converter — the move factories only need ints, strings,
	// bools and string arrays today. Extend when a future primitive needs more.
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
