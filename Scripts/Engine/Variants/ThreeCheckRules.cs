using System.Collections.Generic;
using System.Linq;

public class ThreeCheckRules : IVariantRules {
	public string Id => "ThreeCheck";
	public string DisplayName => "Three-Check";
	public string StartingFen => null;
	public bool CheckDetectionEnabled => true;
	public bool AllowKingCapture => false;
	public bool UsesReserves => false;
	public bool RequiresSecondPhase (BoardState board) => false;

	private const string WhiteChecks = "CheckCount_White";
	private const string BlackChecks = "CheckCount_Black";

	private static int GetChecks (BoardState board, PieceColor color) {
		var key = color == PieceColor.White ? WhiteChecks : BlackChecks;
		return board.Extensions.TryGetValue (key, out var v) ? (int) v : 0;
	}

	private static void SetChecks (BoardState board, PieceColor color, int count) {
		var key = color == PieceColor.White ? WhiteChecks : BlackChecks;
		board.Extensions[key] = count;
	}

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) => null;
	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) => null;
	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> ();

	public GameStatus? CheckStatus (BoardState board) {
		if (GetChecks (board, PieceColor.White) >= 3) return GameStatus.ThreeCheckWin;
		if (GetChecks (board, PieceColor.Black) >= 3) return GameStatus.ThreeCheckWin;
		return null;
	}

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) {
		var opponent = Rules.Opponent (sideJustMoved);
		if (Rules.IsInCheck (board, opponent)) {
			SetChecks (board, sideJustMoved, GetChecks (board, sideJustMoved) + 1);
		}
	}

	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) {
		var opponent = Rules.Opponent (sideJustMoved);
		if (Rules.IsInCheck (board, opponent)) {
			SetChecks (board, sideJustMoved, GetChecks (board, sideJustMoved) - 1);
		}
	}
}
