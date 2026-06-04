// Ability is only available before the piece has moved.
// Pawns' double-push is the classical example.
public class FirstMoveOnlyCondition : IAbilityCondition {
	public bool IsMet (BoardState board, PieceData self) => !self.HasMoved;
}
