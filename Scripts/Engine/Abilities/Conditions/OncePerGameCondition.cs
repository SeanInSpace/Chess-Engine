// Ability can be used exactly once per piece per game. Uses a charge
// counter under the hood with initial value 1; abilities that include
// this condition should also include a ChargeDeltaEffect(-1) on use.
//
// The piece's "OncePerGame_<id>" charge starts unset (treated as 1) and
// becomes 0 after the first use.
public class OncePerGameCondition : IAbilityCondition {
	public string AbilityId { get; }

	public OncePerGameCondition (string abilityId) {
		AbilityId = abilityId;
	}

	public bool IsMet (BoardState board, PieceData self) {
		var key = (self, $"OncePerGame_{AbilityId}");
		if (!board.AbilityCharges.TryGetValue (key, out int v)) return true; // never used
		return v > 0;
	}
}
