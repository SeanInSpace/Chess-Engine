// Records a piece that was captured during the game. Used by:
//  - Resurrection abilities (query for adjacent dead pieces)
//  - UI display (graveyard panel)
//  - Future stats (captured-piece value tracking)
//
// The piece reference is the same PieceData object that was on the board.
// Effects that restore a piece from the graveyard re-place this exact
// object on the board, preserving move counts and identity.
public class CapturedPieceRecord {
	public PieceData Piece { get; }
	public Position DiedAt { get; }
	public int TurnNumber { get; }
	public PieceColor CapturedBy { get; }

	public CapturedPieceRecord (PieceData piece, Position diedAt, int turnNumber, PieceColor capturedBy) {
		Piece = piece;
		DiedAt = diedAt;
		TurnNumber = turnNumber;
		CapturedBy = capturedBy;
	}
}
