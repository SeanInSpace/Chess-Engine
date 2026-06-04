using System.Collections.Generic;
using System.Linq;

public class AntichessRules : IVariantRules {
	public string Id => "Antichess";
	public string DisplayName => "Antichess";
	public string StartingFen => null; // standard position, but kings lose royal tag
	public bool CheckDetectionEnabled => false; // no check concept
	public bool AllowKingCapture => true; // kings have no special status
	public bool UsesReserves => false;
	public bool RequiresSecondPhase (BoardState board) => false;

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) {
		// Forced capture: if any capture is available, only captures are legal.
		var captures = candidates.Where (IsCapture).ToList ();
		return captures.Count > 0 ? captures : null; // null = use all
	}

	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) {
		return true; // no self-check in Antichess — everything that passes FilterCandidates is legal
	}

	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> ();

	public GameStatus? CheckStatus (BoardState board) {
		var side = board.SideToMove;
		bool hasPieces = board.AllPieces ().Any (p => p.Color == side);
		if (!hasPieces) return GameStatus.AllPiecesCaptured; // losing all pieces = WIN in Antichess

		bool hasMoves = Rules.GenerateLegalMoves (board, side).Any ();
		if (!hasMoves) return GameStatus.Stalemate; // stalemate = also a win for the side with no moves

		return null;
	}

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) { }

	private static bool IsCapture (MoveAction a) =>
		a is CaptureMove || a is EnPassantCaptureAction
		|| (a is PromotionAction pa && pa.Captured != null);
}
