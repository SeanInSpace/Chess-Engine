using System.Collections.Generic;
using System.Linq;

// Atomic capture: the capturer moves to the target, then BOTH the capturer
// and captured piece are destroyed, along with all non-pawn pieces on the
// 8 squares adjacent to the capture. Pawns survive explosions.
//
// The capturer is also removed (unlike a normal capture where the capturer
// stays). Movements is empty — no piece ends up on the capture square.
// Removals yields all destroyed pieces.
public sealed class ExplosionAction : MoveAction {
	public PieceData Mover { get; }
	public PieceData Captured { get; }
	public List<(PieceData piece, Position pos)> Exploded { get; }

	public ExplosionAction (Position from, Position to, PieceData mover, PieceData captured,
							List<(PieceData piece, Position pos)> exploded)
		: base (from, to) {
		Mover = mover;
		Captured = captured;
		Exploded = exploded;
	}

	protected override void ApplyCore (BoardState board) {
		// Remove the mover from its origin.
		board.SetPiece (From, null);
		// Remove the captured piece.
		board.SetPiece (To, null);
		// Remove all adjacent non-pawn pieces caught in the blast.
		foreach (var (piece, pos) in Exploded) {
			board.SetPiece (pos, null);
		}
		Mover.IncrementMoveCount ();
	}

	protected override void UndoCore (BoardState board) {
		// Restore all exploded pieces.
		foreach (var (piece, pos) in Exploded) {
			board.SetPiece (pos, piece);
		}
		// Restore the captured piece.
		board.SetPiece (To, Captured);
		// Restore the mover.
		board.SetPiece (From, Mover);
		Mover.DecrementMoveCount ();
	}

	// No piece ends up on the capture square — the capturer also dies.
	public override IEnumerable<(PieceData, Position)> Movements =>
		Enumerable.Empty<(PieceData, Position)> ();

	public override IEnumerable<PieceData> Removals {
		get {
			yield return Mover;
			yield return Captured;
			foreach (var (piece, _) in Exploded) yield return piece;
		}
	}
}
