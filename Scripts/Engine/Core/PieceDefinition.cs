using System;

// Declarative piece description — the data shape on disk for the JSON
// definitions in res://data/pieces/ and (later) user://pieces/.
//
// PieceLibrary turns this into a runtime PieceData by instantiating each
// MoveSpec via MoveRegistry.
public class PieceDefinition {
	// Free-form identifier; doubles as the sprite-name suffix
	// ({Color}{Id}.png by convention).
	public string Id { get; set; }

	// Single character used in FEN strings. Upper-case = white in the FEN
	// itself; the definition just declares the letter.
	public string FenChar { get; set; }

	// Arbitrary labels the rules layer queries against. Standard chess uses
	// "royal" (King) and "castle-partner" (Rook).
	public string[] Tags { get; set; } = Array.Empty<string> ();

	// Composable IMove primitives this piece carries.
	public MoveSpec[] Moves { get; set; } = Array.Empty<MoveSpec> ();

	// RPG-style abilities (resurrect, ranged attack, summon walls, etc.).
	// Parallel to Moves — abilities produce MoveAction objects too, so they
	// flow through the same legal-move pipeline.
	public AbilitySpec[] Abilities { get; set; } = Array.Empty<AbilitySpec> ();

	// Material value in centipawns (100 = 1 pawn). When 0 (the default),
	// PieceLibrary auto-estimates the value from the moveset via
	// PieceValueEstimator. Set explicitly in JSON to override the estimate.
	public int Value { get; set; } = 0;
}
