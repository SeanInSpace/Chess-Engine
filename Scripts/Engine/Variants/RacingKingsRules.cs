using System.Collections.Generic;
using System.Linq;

public class RacingKingsRules : IVariantRules {
	public string Id => "RacingKings";
	public string DisplayName => "Racing Kings";
	public string StartingFen => "8/8/8/8/8/8/krbnNBRK/qrbnNBRQ w - - 0 1";
	public bool CheckDetectionEnabled => true;
	public bool AllowKingCapture => false;
	public bool UsesReserves => false;
	public bool RequiresSecondPhase (BoardState board) => false;

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) => null;

	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) {
		// A move is illegal if it puts EITHER side in check.
		action.Apply (board);
		bool selfCheck = Rules.IsInCheck (board, side);
		bool opponentCheck = Rules.IsInCheck (board, Rules.Opponent (side));
		action.Undo (board);
		return !selfCheck && !opponentCheck;
	}

	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> ();

	public GameStatus? CheckStatus (BoardState board) {
		// A king on rank 8 (y=7) wins.
		foreach (var piece in board.AllPieces ()) {
			if (piece.HasTag ("royal") && piece.Position.Y == 7) {
				return GameStatus.RacingKingsWin;
			}
		}
		return null;
	}

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
}
