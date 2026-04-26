// High-level game state for the side currently to move.
//
// Ongoing    — at least one legal move, royal piece(s) not under attack.
// Check      — at least one legal move, but a royal is under attack.
// Checkmate  — no legal move, royal is under attack.
// Stalemate  — no legal move, royal not under attack (draw in standard chess).
// Resigned   — a player resigned via the network UI.
// DrawAgreed — both players agreed to a draw.
// FlagFall   — a player's clock ran out.
//
// Royal-piece detection is tag-based ("royal") rather than King-specific so
// variants with multiple kings, no king, or a non-King royal slot in.
public enum GameStatus {
	Ongoing,
	Check,
	Checkmate,
	Stalemate,
	Resigned,
	DrawAgreed,
	FlagFall,
}
