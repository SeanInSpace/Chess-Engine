using System;
using System.Collections.Generic;
using System.Linq;

// Chaos Chess: standard chess with dynamic rule modifiers ("drawbacks")
// that players impose on each other during the game.
//
// Every ChaosInterval full turns, the active player picks a drawback from
// 3 random options. The drawback applies to BOTH players and has a timer.
// Multiple drawbacks stack. Expired drawbacks are automatically removed.
public class ChaosChessRules : IVariantRules {
	public string Id => "ChaosChess";
	public string DisplayName => "Chaos Chess";
	public string StartingFen => null;
	public bool CheckDetectionEnabled => true;
	public bool AllowKingCapture => false;
	public bool UsesReserves => false;
	public bool RequiresSecondPhase (BoardState board) => false;

	public readonly List<Drawback> ActiveDrawbacks = new ();
	public int TurnsSinceLastSelection { get; set; }
	public int Interval { get; set; } = 5;
	public int DefaultTimer { get; set; } = 7;

	// Set to true by OnMoveApplied when it's time for the player to pick.
	// ChessEngine checks this after ExecuteMove and shows the selection UI.
	public bool SelectionDue { get; set; }

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) {
		if (ActiveDrawbacks.Count == 0) return null;

		IEnumerable<MoveAction> result = candidates;
		foreach (var db in ActiveDrawbacks) {
			if (db.IsExpired) continue;
			result = db.FilterMoves (board, side, result.ToList ()).ToList ();
		}
		return result;
	}

	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) => null;

	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) =>
		Enumerable.Empty<MoveAction> ();

	public GameStatus? CheckStatus (BoardState board) => null;

	// NOTE: OnMoveApplied/OnMoveUndoing run during hypothetical analysis
	// (legal move checks, AI search). Turn counting and drawback ticking
	// must NOT happen here — they're handled by AdvanceTurn() which
	// ChessEngine calls only for real game moves.
	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) { }
	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) { }

	// Called by ChessEngine.CompleteMove for real game moves only.
	public void AdvanceTurn () {
		foreach (var db in ActiveDrawbacks) db.Tick ();
		ActiveDrawbacks.RemoveAll (db => db.IsExpired);
		TurnsSinceLastSelection++;
		if (TurnsSinceLastSelection >= Interval) SelectionDue = true;
	}

	public void ApplyDrawback (Drawback drawback, BoardState board) {
		drawback.OnApplied (board);
		if (!drawback.IsExpired) ActiveDrawbacks.Add (drawback);
		SelectionDue = false;
		TurnsSinceLastSelection = 0;
	}
}
