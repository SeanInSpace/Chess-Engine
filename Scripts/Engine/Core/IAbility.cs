using System.Collections.Generic;

// How the user picks a target for an ability. Used by the UI to decide
// what kind of input gesture to listen for.
public enum TargetingMode {
	// Pick one square. Ability fires on that square.
	SingleSquare,

	// Pick a direction; effect applies along it (e.g. ray attack).
	// The "target" passed to AffectedSquares/CreateAction is the
	// terminal square; the path is computed by the ability.
	DirectionalRay,

	// Pick a center; effect covers a fixed shape around it.
	AreaOfEffect,

	// No target picking; ability fires on the piece itself.
	// Targets list returns the piece's own position only.
	Self,
}

// Parallel to IMove for non-movement abilities (resurrect, ranged attack,
// summon, etc.). Abilities produce standard MoveAction objects so they flow
// through the existing legal-move pipeline, drawback filtering, AI search,
// and network sync without further engine changes.
//
// Unlike IMove (which describes "where can this piece go"), IAbility
// describes "what targets can this piece pick, with what targeting style,
// and what action does the choice produce."
public interface IAbility {
	string Id { get; }
	string Name { get; }
	string Description { get; }
	TargetingMode Targeting { get; }

	// Squares the player can pick as the target. Excludes targets where
	// preconditions fail (no charges, out of range, no valid victim, etc.).
	IEnumerable<Position> ValidTargets (BoardState board, PieceData self, Position from);

	// Squares this ability would affect if fired at `target` — used by the
	// UI to highlight the full splash area before the player commits.
	IEnumerable<Position> AffectedSquares (BoardState board, PieceData self, Position from, Position target);

	// Build the executable action. Returning null means the ability isn't
	// applicable in the current state (defensive — should not happen if
	// `target` came from ValidTargets).
	MoveAction CreateAction (BoardState board, PieceData self, Position from, Position target);
}
