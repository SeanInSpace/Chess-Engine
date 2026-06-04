using System.Collections.Generic;

// Strategy interface for variant-specific chess rules. The static Rules
// class delegates to the active IVariantRules instance at four decision
// points: candidate filtering, legality, extra moves, and game status.
//
// StandardRules returns null/empty from every method, causing Rules to
// fall through to standard chess logic — zero behavioral change.
//
// Each variant is a single class implementing this interface. Variants
// that only need a custom win condition override just CheckStatus; ones
// that need custom move generation override ExtraMoves; etc.
public interface IVariantRules {
	string Id { get; }
	string DisplayName { get; }

	// Custom starting position. Return null to use the default FEN.
	string StartingFen { get; }

	// Is standard check detection enabled? False for Antichess.
	bool CheckDetectionEnabled { get; }

	// May a king be captured outright (instead of the game ending at
	// checkmate)? True for Fog of War (you can't see if you're in check)
	// and Antichess (kings have no special status). When true:
	//   - Moves that leave the own king in check are still LEGAL.
	//   - Losing your king ends the game (handled by CheckStatus).
	//   - The king-capture safety guard in ChessEngine is bypassed.
	bool AllowKingCapture { get; }

	// Does this variant use piece reserves? (Crazyhouse)
	bool UsesReserves { get; }

	// Does a turn have a mandatory second phase? (Duck Chess)
	bool RequiresSecondPhase (BoardState board);

	// Called after GenerateCandidateMoves, before IsLegal filter.
	// Return null to use the unfiltered candidates.
	IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
											  List<MoveAction> candidates);

	// Override legality check for a single action.
	// Return null to fall through to standard self-check test.
	bool? IsLegal (BoardState board, MoveAction action, PieceColor side);

	// Generate extra moves beyond standard piece movement (drops, duck placement).
	IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side);

	// Override game status. Return null to fall through to standard checkmate/stalemate.
	GameStatus? CheckStatus (BoardState board);

	// Called after a move is applied to the board (for side effects like
	// counter increments, reserve additions, explosion cleanup).
	void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved);

	// Called before Undo to reverse side effects. Must be the exact inverse
	// of OnMoveApplied for Apply/Undo symmetry during hypothetical analysis.
	void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved);
}
