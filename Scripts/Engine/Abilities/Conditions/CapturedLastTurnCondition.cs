// Ability is only available if the side just made a capture on the
// previous ply. Reads BoardState.History; if History is empty, the
// condition fails (no previous move at all).
public class CapturedLastTurnCondition : IAbilityCondition {
	public bool IsMet (BoardState board, PieceData self) {
		if (board.History.Count == 0) return false;
		var last = board.History[^1];
		foreach (var r in last.Removals)
			if (r != null) return true;
		return false;
	}
}
