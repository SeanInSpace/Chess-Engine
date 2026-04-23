using System;
using System.Collections.Generic;

// Describes the expected properties of each built-in IMove factory so the
// PieceCreation editor can dynamically generate input fields. A factory
// that isn't listed here gets a "no properties" fallback in the editor.
public class PropertySchema {
	public string Name { get; }
	public string Type { get; }   // "int", "string", "bool"
	public object Default { get; }
	public bool Required { get; }

	public PropertySchema (string name, string type, object defaultValue, bool required = true) {
		Name = name;
		Type = type;
		Default = defaultValue;
		Required = required;
	}
}

public static class MoveSchemas {
	public static readonly Dictionary<string, PropertySchema[]> Schemas = new (StringComparer.OrdinalIgnoreCase) {
		["OrthogonalMove"] = new[] { new PropertySchema ("distance", "int", 8) },
		["OrthogonalCapture"] = new[] { new PropertySchema ("distance", "int", 8) },
		["DiagonalMove"] = new[] { new PropertySchema ("distance", "int", 8) },
		["DiagonalCapture"] = new[] { new PropertySchema ("distance", "int", 8) },
		["ForwardMove"] = new[] { new PropertySchema ("distance", "int", 1) },
		["InitialForwardVerticalMove"] = new[] { new PropertySchema ("distance", "int", 2) },
		["ForwardDiagonalCapture"] = new[] { new PropertySchema ("distance", "int", 1) },
		["LMove"] = new[] {
			new PropertySchema ("legA", "int", 2),
			new PropertySchema ("legB", "int", 1),
		},
		["LCapture"] = new[] {
			new PropertySchema ("legA", "int", 2),
			new PropertySchema ("legB", "int", 1),
		},
		["EnPassantCapture"] = Array.Empty<PropertySchema> (),
		["PromotionMove"] = Array.Empty<PropertySchema> (),
		["CastlingMove"] = new[] {
			new PropertySchema ("partnerTag", "string", "castle-partner"),
			new PropertySchema ("selfDistance", "int", 2),
			new PropertySchema ("requirePathClear", "bool", true, false),
			new PropertySchema ("requireSelfPathSafe", "bool", true, false),
			new PropertySchema ("requireNeitherMoved", "bool", true, false),
		},
	};

	public static PropertySchema[] For (string moveName) {
		return Schemas.TryGetValue (moveName, out var s) ? s : Array.Empty<PropertySchema> ();
	}
}
