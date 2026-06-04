using System.Collections.Generic;
using System.Linq;

// MoveAction built from a list of Effect building blocks. Effects apply in
// list order and undo in reverse order, so the action is fully reversible
// regardless of how many primitives it composes.
//
// Used by abilities (RangedLineAttack, Resurrect, Summon, etc.) and as a
// general-purpose alternative to writing one MoveAction subclass per move
// type. The legacy hand-written subclasses (SimpleMove, CaptureMove,
// CastleAction, etc.) continue to work — ComposedAction is additive.
public sealed class ComposedAction : MoveAction {
	public List<Effect> Effects { get; }

	public ComposedAction (Position from, Position to, List<Effect> effects)
		: base (from, to) {
		Effects = effects ?? new List<Effect> ();
	}

	protected override void ApplyCore (BoardState board) {
		foreach (var e in Effects) e.Apply (board);
	}

	protected override void UndoCore (BoardState board) {
		// Reverse order for symmetric Undo.
		for (int i = Effects.Count - 1; i >= 0; i--) Effects[i].Undo (board);
	}

	public override IEnumerable<(PieceData, Position)> Movements =>
		Effects.SelectMany (e => e.Placed);

	public override IEnumerable<PieceData> Removals =>
		Effects.SelectMany (e => e.Removed);
}
