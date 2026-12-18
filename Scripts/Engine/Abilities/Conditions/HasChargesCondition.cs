// Ability is only available while the piece has at least one remaining
// charge of the named ability counter. Charges live in
// BoardState.AbilityCharges and are mutated by ChargeDeltaEffect.
public class HasChargesCondition : IAbilityCondition {
	public string ChargeKey { get; }
	public int Minimum { get; }

	public HasChargesCondition (string chargeKey, int minimum = 1) {
		ChargeKey = chargeKey;
		Minimum = minimum;
	}

	public bool IsMet (BoardState board, PieceData self) {
		board.AbilityCharges.TryGetValue ((self, ChargeKey), out int v);
		return v >= Minimum;
	}
}
