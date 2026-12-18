// Boolean gate on whether an ability is available right now. Wrapped
// around an inner IAbility via ConditionalAbility.
public interface IAbilityCondition {
	bool IsMet (BoardState board, PieceData self);
}
