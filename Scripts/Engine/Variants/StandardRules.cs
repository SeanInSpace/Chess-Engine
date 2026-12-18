using System.Collections.Generic;
using System.Linq;

// Default variant: standard chess. Every method returns null/empty so
// Rules falls through to existing logic. This guarantees zero behavioral
// change when no variant is selected — all 16 perft tests pass unchanged.
public class StandardRules : IVariantRules {
	public string Id => "Standard";
	public string DisplayName => "Standard Chess";
	public string StartingFen => null;
	public bool CheckDetectionEnabled => true;
	public bool AllowKingCapture => false;
	public bool UsesReserves => false;

	public bool RequiresSecondPhase (BoardState board) => false;

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
													 List<MoveAction> candidates) => null;

	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) => null;

	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> ();

	public GameStatus? CheckStatus (BoardState board) => null;

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
}
