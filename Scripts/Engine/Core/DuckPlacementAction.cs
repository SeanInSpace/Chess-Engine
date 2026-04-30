using System.Collections.Generic;
using System.Linq;

// Duck Chess: moves the neutral duck piece to a new empty square.
// The duck blocks all movement and cannot be captured.
public sealed class DuckPlacementAction : MoveAction {
	public PieceData Duck { get; }
	public Position? PreviousPosition { get; }

	public DuckPlacementAction (Position to, PieceData duck, Position? previousPos)
		: base (previousPos ?? to, to) {
		Duck = duck;
		PreviousPosition = previousPos;
	}

	protected override void ApplyCore (BoardState board) {
		if (PreviousPosition.HasValue) {
			board.SetPiece (PreviousPosition.Value, null);
		}
		board.SetPiece (To, Duck);
		board.Extensions["DuckPosition"] = To;
	}

	protected override void UndoCore (BoardState board) {
		board.SetPiece (To, null);
		if (PreviousPosition.HasValue) {
			board.SetPiece (PreviousPosition.Value, Duck);
			board.Extensions["DuckPosition"] = PreviousPosition.Value;
		} else {
			board.Extensions.Remove ("DuckPosition");
		}
	}

	public override IEnumerable<(PieceData, Position)> Movements {
		get { yield return (Duck, To); }
	}

	public override IEnumerable<PieceData> Removals => Enumerable.Empty<PieceData> ();
}
