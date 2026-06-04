using System.Collections.Generic;
using System.Linq;

public class HordeRules : IVariantRules {
	public string Id => "Horde";
	public string DisplayName => "Horde Chess";
	public string StartingFen => "rnbqkbnr/pppppppp/8/1PP2PP1/PPPPPPPP/PPPPPPPP/PPPPPPPP/PPPPPPPP w kq - 0 1";
	public bool CheckDetectionEnabled => true;
	public bool AllowKingCapture => false;
	public bool UsesReserves => false;
	public bool RequiresSecondPhase (BoardState board) => false;

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) => null;
	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) => null;
	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> ();

	public GameStatus? CheckStatus (BoardState board) {
		bool whiteHasPieces = board.AllPieces ().Any (p => p.Color == PieceColor.White);
		if (!whiteHasPieces) return GameStatus.AllPiecesCaptured;
		return null; // fall through to standard checkmate for Black
	}

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
}
