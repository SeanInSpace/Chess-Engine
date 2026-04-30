// High-level game state for the side currently to move.
public enum GameStatus {
	// Standard chess
	Ongoing,
	Check,
	Checkmate,
	Stalemate,
	Resigned,
	DrawAgreed,
	FlagFall,

	// Variant-specific (start at 10 to avoid collisions)
	KingOfTheHill = 10,
	ThreeCheckWin = 11,
	AllPiecesCaptured = 12,
	RacingKingsWin = 13,
	AtomicKingExploded = 14,
}
