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
		["TeleportMove"] = new[] {
			new PropertySchema ("range", "int", 0, false), // 0 = unlimited
		},
		["RangedAttack"] = new[] {
			new PropertySchema ("range", "int", 2),
		},
		["SwapMove"] = new[] {
			new PropertySchema ("range", "int", 0, false),
			new PropertySchema ("withEnemies", "bool", false, false),
			new PropertySchema ("withFriendlies", "bool", true, false),
		},
	};

	public static PropertySchema[] For (string moveName) {
		return Schemas.TryGetValue (moveName, out var s) ? s : Array.Empty<PropertySchema> ();
	}

	// Plain-English descriptions for the move type dropdown tooltips.
	public static readonly Dictionary<string, string> Descriptions = new (StringComparer.OrdinalIgnoreCase) {
		["OrthogonalMove"] = "Slide horizontally/vertically (like a Rook). Quiet move only.",
		["OrthogonalCapture"] = "Capture along horizontal/vertical lines (like a Rook).",
		["DiagonalMove"] = "Slide diagonally (like a Bishop). Quiet move only.",
		["DiagonalCapture"] = "Capture along diagonal lines (like a Bishop).",
		["ForwardMove"] = "Move forward only, no capture (like a Pawn push).",
		["InitialForwardVerticalMove"] = "Double-push from starting rank (Pawn's first move).",
		["ForwardDiagonalCapture"] = "Capture diagonally forward (like a Pawn capture).",
		["LMove"] = "Jump in an L-shape to empty squares (like a Knight). Can't be blocked.",
		["LCapture"] = "Capture in an L-shape (like a Knight). Can't be blocked.",
		["EnPassantCapture"] = "En passant capture rule (Pawn-specific).",
		["PromotionMove"] = "Promote on reaching the back rank (Pawn-specific).",
		["CastlingMove"] = "Castle with a partner piece (King+Rook style).",
		["TeleportMove"] = "Jump to any empty square within range. Set range to 0 for unlimited.",
		["RangedAttack"] = "Capture enemy piece at distance without moving. Range = max chebyshev distance.",
		["SwapMove"] = "Swap positions with another piece. Configure range and friendly/enemy targets.",
	};

	public static string DescriptionFor (string moveName) {
		return Descriptions.TryGetValue (moveName, out var d) ? d : "";
	}
}
