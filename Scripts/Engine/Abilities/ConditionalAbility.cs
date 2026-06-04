using System.Collections.Generic;
using System.Linq;

// Wraps another IAbility with a list of preconditions. If ANY condition
// fails, ValidTargets returns empty (the ability is unavailable). All
// other queries delegate to the inner ability when conditions are met.
public class ConditionalAbility : IAbility {
	public IAbility Inner { get; }
	public List<IAbilityCondition> Conditions { get; }

	public ConditionalAbility (IAbility inner, params IAbilityCondition[] conditions) {
		Inner = inner;
		Conditions = new List<IAbilityCondition> (conditions);
	}

	public string Id => Inner.Id;
	public string Name => Inner.Name;
	public string Description => Inner.Description;
	public TargetingMode Targeting => Inner.Targeting;

	private bool ConditionsMet (BoardState board, PieceData self) {
		foreach (var c in Conditions) {
			if (!c.IsMet (board, self)) return false;
		}
		return true;
	}

	public IEnumerable<Position> ValidTargets (BoardState board, PieceData self, Position from) {
		if (!ConditionsMet (board, self)) return Enumerable.Empty<Position> ();
		return Inner.ValidTargets (board, self, from);
	}

	public IEnumerable<Position> AffectedSquares (BoardState board, PieceData self, Position from, Position target) =>
		Inner.AffectedSquares (board, self, from, target);

	public MoveAction CreateAction (BoardState board, PieceData self, Position from, Position target) {
		if (!ConditionsMet (board, self)) return null;
		return Inner.CreateAction (board, self, from, target);
	}
}
