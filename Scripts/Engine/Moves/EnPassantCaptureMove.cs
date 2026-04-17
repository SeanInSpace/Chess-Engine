using System.Collections.Generic;
using System.Linq;

// Pawn en-passant capture. Checks if board.EnPassantTarget is set and is
// diagonally forward from the mover. Emits an EnPassantCaptureAction whose
// captured pawn is on the same rank as the mover (not on the target square).
public class EnPassantCaptureMove : IMove {

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		if (board.EnPassantTarget == null) yield break;

		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		int forward = mover.Color == PieceColor.White ? +1 : -1;
		var epTarget = board.EnPassantTarget.Value;

		// The EP target must be exactly one step forward-diagonal from the pawn.
		int dx = epTarget.X - from.X;
		int dy = epTarget.Y - from.Y;
		if (dy != forward || (dx != 1 && dx != -1)) yield break;

		// The captured pawn is on the same file as the EP target, same rank as the mover.
		var capturedPos = new Position (epTarget.X, from.Y);
		var captured = board.GetPiece (capturedPos);
		if (captured == null || captured.Color == mover.Color) yield break;

		yield return new EnPassantCaptureAction (from, epTarget, mover, capturedPos, captured);
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) =>
		Enumerable.Empty<Position> (); // EP attack squares are already covered by ForwardDiagonalCapture.
}
