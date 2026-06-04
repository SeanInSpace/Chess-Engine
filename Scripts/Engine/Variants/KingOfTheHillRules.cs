using System.Collections.Generic;
using System.Linq;

public class KingOfTheHillRules : IVariantRules {
	public string Id => "KingOfTheHill";
	public string DisplayName => "King of the Hill";
	public string StartingFen => null;
	public bool CheckDetectionEnabled => true;
	public bool AllowKingCapture => false;
	public bool UsesReserves => false;
	public bool RequiresSecondPhase (BoardState board) => false;

	// Center squares: d4(3,3), e4(4,3), d5(3,4), e5(4,4)
	private static readonly HashSet<Position> Hill = new () {
		new Position (3, 3), new Position (4, 3),
		new Position (3, 4), new Position (4, 4),
	};

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) => null;
	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) => null;
	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> ();

	public GameStatus? CheckStatus (BoardState board) {
		foreach (var piece in board.AllPieces ()) {
			if (piece.HasTag ("royal") && Hill.Contains (piece.Position))
				return GameStatus.KingOfTheHill;
		}
		return null;
	}

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
}
