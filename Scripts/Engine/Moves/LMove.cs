using System.Collections.Generic;
using System.Linq;

// Knight-style L-shape jump to an empty square. Parameters are the two leg
// lengths, so the same primitive serves variants (camels = (3,1), zebras =
// (3,2), etc.). Pure movement — no attacks (LCapture is the attack twin).
public class LMove : IMove {
	private readonly int legA;
	private readonly int legB;

	public LMove (int legA, int legB) {
		this.legA = legA;
		this.legB = legB;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;

		foreach (var (dx, dy) in LShapeOffsets (legA, legB)) {
			var target = from.Offset (dx, dy);
			if (!board.InBounds (target)) continue;
			if (board.GetPiece (target) != null) continue;
			yield return new SimpleMove (from, target, mover);
		}
	}

	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) =>
		Enumerable.Empty<Position> ();

	internal static IEnumerable<(int dx, int dy)> LShapeOffsets (int a, int b) {
		yield return (+a, +b);
		yield return (+a, -b);
		yield return (-a, +b);
		yield return (-a, -b);
		if (a != b) {
			yield return (+b, +a);
			yield return (+b, -a);
			yield return (-b, +a);
			yield return (-b, -a);
		}
	}
}
