using System.Collections.Generic;

// Base class for dynamic rule modifiers in Chaos Chess. Each drawback is a
// composable filter that constrains or transforms the legal move list.
// Drawbacks have timers (in full turns, not plies) and expire when the
// counter reaches zero. RemainingTurns = -1 means permanent.
public abstract class Drawback {
	public abstract string Id { get; }
	public abstract string Name { get; }
	public abstract string Description { get; }
	public int RemainingTurns { get; set; }
	public bool IsExpired => RemainingTurns == 0;
	public bool IsPermanent => RemainingTurns == -1;

	// Filter the legal move list. Return the filtered list.
	// Default: no filtering (pass through).
	public virtual IEnumerable<MoveAction> FilterMoves (BoardState board, PieceColor side,
														List<MoveAction> moves) => moves;

	// Called when the drawback is first applied. For instant effects
	// (e.g., swapping pieces on the board).
	public virtual void OnApplied (BoardState board) { }

	// Called each full move (after Black's turn) to decrement the timer.
	public void Tick () {
		if (RemainingTurns > 0) RemainingTurns--;
	}
}
