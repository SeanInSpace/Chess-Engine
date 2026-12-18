using System.Collections.Generic;
using System.Linq;

// Crazyhouse drop: places a piece from the player's reserve onto an
// empty board square. No From position (the piece wasn't on the board).
public sealed class DropAction : MoveAction {
	public PieceData Dropped { get; }
	public PieceColor Owner { get; }
	public string PieceId { get; }

	public DropAction (Position to, PieceData dropped, PieceColor owner, string pieceId)
		: base (to, to) {
		Dropped = dropped;
		Owner = owner;
		PieceId = pieceId;
	}

	protected override void ApplyCore (BoardState board) {
		board.SetPiece (To, Dropped);
		Dropped.IncrementMoveCount ();
		// Remove from reserve.
		var key = $"Reserve_{Owner}";
		if (board.Extensions.TryGetValue (key, out var v) && v is List<string> reserve) {
			reserve.Remove (PieceId);
		}
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (To, null);
		Dropped.DecrementMoveCount ();
		// Return to reserve.
		var key = $"Reserve_{Owner}";
		if (!board.Extensions.TryGetValue (key, out var v) || v is not List<string> reserve) {
			reserve = new List<string> ();
			board.Extensions[key] = reserve;
		}
		reserve.Add (PieceId);
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get { yield return (Dropped, To); }
	}

	public override IEnumerable<PieceData> Removals => Enumerable.Empty<PieceData> ();
}
