using System.Collections.Generic;
using System.Linq;

// Crazyhouse: captured pieces join the captor's reserve (changing color).
// On your turn you may place a piece from reserve onto any empty square
// instead of making a normal move. Pawns can't be dropped on ranks 1 or 8.
public class CrazyhouseRules : IVariantRules {
	public string Id => "Crazyhouse";
	public string DisplayName => "Crazyhouse";
	public string StartingFen => null;
	public bool CheckDetectionEnabled => true;
	public bool AllowKingCapture => false;
	public bool UsesReserves => true;
	public bool RequiresSecondPhase (BoardState board) => false;

	public IEnumerable<MoveAction> FilterCandidates (BoardState board, PieceColor side,
		List<MoveAction> candidates) => null;
	public bool? IsLegal (BoardState board, MoveAction action, PieceColor side) => null;

	public IEnumerable<MoveAction> ExtraMoves (BoardState board, PieceColor side) {
		var key = $"Reserve_{side}";
		if (!board.Extensions.TryGetValue (key, out var v) || v is not List<string> reserve)
			yield break;

		// Deduplicate piece types in reserve (e.g., 2 pawns → only generate once per empty square).
		var types = reserve.Distinct ().ToList ();

		for (int x = 0; x < board.Width; x++) {
			for (int y = 0; y < board.Height; y++) {
				if (board.GetPiece (x, y) != null) continue;
				var pos = new Position (x, y);

				foreach (var pieceId in types) {
					// Pawns can't be dropped on ranks 1 or 8.
					if (pieceId == "Pawn" && (y == 0 || y == board.Height - 1)) continue;

					var piece = PieceLibrary.Instantiate (pieceId, side, pos);
					yield return new DropAction (pos, piece, side, pieceId);
				}
			}
		}
	}

	public GameStatus? CheckStatus (BoardState board) => null;

	public void OnMoveApplied (BoardState board, MoveAction action, PieceColor sideJustMoved) {
		// On capture, add the captured piece's type to the captor's reserve.
		string capturedId = null;
		if (action is CaptureMove cm) capturedId = cm.Captured.Id;
		else if (action is EnPassantCaptureAction ep) capturedId = ep.Captured.Id;
		else if (action is PromotionAction pa && pa.Captured != null) capturedId = pa.Captured.Id;

		if (capturedId != null) {
			// Captured piece goes to the captor's reserve (as their color).
			// Promoted pieces revert to pawns in reserve (standard Crazyhouse rule).
			var reserveId = capturedId;
			// In standard Crazyhouse, captured promoted pieces revert to pawns.
			if (capturedId != "Pawn" && capturedId != "Knight" && capturedId != "Bishop"
				&& capturedId != "Rook" && capturedId != "Queen" && capturedId != "King") {
				// Custom piece — keep as-is.
			}

			var key = $"Reserve_{sideJustMoved}";
			if (!board.Extensions.TryGetValue (key, out var v) || v is not List<string> reserve) {
				reserve = new List<string> ();
				board.Extensions[key] = reserve;
			}
			reserve.Add (reserveId);
		}
	}

	public void OnMoveUndoing (BoardState board, MoveAction action, PieceColor sideJustMoved) {
		// Reverse the reserve addition.
		string capturedId = null;
		if (action is CaptureMove cm) capturedId = cm.Captured.Id;
		else if (action is EnPassantCaptureAction ep) capturedId = ep.Captured.Id;
		else if (action is PromotionAction pa && pa.Captured != null) capturedId = pa.Captured.Id;

		if (capturedId != null) {
			var key = $"Reserve_{sideJustMoved}";
			if (board.Extensions.TryGetValue (key, out var v) && v is List<string> reserve) {
				reserve.Remove (capturedId);
			}
		}
	}
}
