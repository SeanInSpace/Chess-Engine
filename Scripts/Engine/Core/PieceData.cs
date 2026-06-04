using System;
using System.Collections.Generic;

// Logical state of a piece. Lives independently of any Godot view node so
// BoardState can be cloned for hypothetical-move analysis (Phase 4).
//
// `Id` is a free-form string ("Pawn", "King", "Champion") so user-defined
// pieces sit alongside built-ins without enum surgery. `Tags` are arbitrary
// labels the rules layer queries — Phase 4 looks for "royal", Phase 6's
// generic CastlingMove looks for "castle-partner".
public class PieceData {
	public string Id { get; }
	public PieceColor Color { get; }
	public Position Position { get; set; }
	public int MoveCount { get; private set; }
	public bool HasMoved => MoveCount > 0;

	// Neutral pieces (walls, traps, ducks, summons) belong to no side
	// for tactical purposes. They cannot put kings in check, and either
	// color can capture them. Stored with one of the two Colors for
	// rendering convenience but treated specially by the rules layer.
	public bool IsNeutral => HasTag ("neutral");

	// Material value in centipawns. Auto-estimated from moveset when not
	// explicitly declared in the piece JSON definition.
	public int Value { get; }

	public HashSet<string> Tags { get; } = new (StringComparer.OrdinalIgnoreCase);

	public List<IMove> Moves { get; } = new ();

	// RPG-style abilities (fireball, resurrect, summon, etc.) attached to
	// this piece. Empty for traditional chess pieces.
	public List<IAbility> Abilities { get; } = new ();

	public PieceData (string id, PieceColor color, Position position, int value = 0) {
		if (string.IsNullOrWhiteSpace (id))
			throw new ArgumentException ("Piece Id cannot be empty.", nameof (id));
		Id = id;
		Color = color;
		Position = position;
		Value = value;
		MoveCount = 0;
	}

	public void AddMove (IMove move) => Moves.Add (move);
	public void IncrementMoveCount () => MoveCount++;

	// Reverses a prior IncrementMoveCount. Required for MoveAction.Undo so
	// hypothetical-move analysis (Phase 4) leaves no residue on the piece.
	public void DecrementMoveCount () {
		if (MoveCount > 0) MoveCount--;
	}

	public bool HasTag (string tag) => Tags.Contains (tag);
}
