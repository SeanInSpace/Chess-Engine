using System.Collections.Generic;
using System.Linq;

// Composable building block for ComposedAction. Each Effect describes one
// atomic mutation to BoardState with a reversible Apply/Undo pair.
//
// Effects are the foundation of the ability system: abilities (resurrect,
// summon, ranged attack, etc.) produce a list of effects that ComposedAction
// applies atomically. Pure movement also fits this model — RelocateEffect
// alone equals SimpleMove, [RelocateEffect, RemoveEffect] equals CaptureMove.
//
// Invariant: Apply followed by Undo must return BoardState (and all piece
// MoveCount fields) to byte-identical state. Tested in EffectTests.
public abstract class Effect {
	public abstract void Apply (BoardState board);
	public abstract void Undo (BoardState board);

	// Squares this effect touches. Used for UI highlighting and AI.
	public abstract IEnumerable<Position> AffectedSquares { get; }

	// Pieces removed from the board (captured, resurrected-from, exploded).
	public abstract IEnumerable<PieceData> Removed { get; }

	// Pieces placed on the board after Apply (with their new positions).
	public abstract IEnumerable<(PieceData piece, Position pos)> Placed { get; }
}

// Move a piece from one square to another. The mover's MoveCount is
// incremented and the source square is cleared.
public sealed class RelocateEffect : Effect {
	public PieceData Piece { get; }
	public Position From { get; }
	public Position To { get; }

	public RelocateEffect (PieceData piece, Position from, Position to) {
		Piece = piece;
		From = from;
		To = to;
	}

	public override void Apply (BoardState board) {
		board.SetPiece (From, null);
		board.SetPiece (To, Piece);
		Piece.IncrementMoveCount ();
	}

	public override void Undo (BoardState board) {
		board.SetPiece (To, null);
		board.SetPiece (From, Piece);
		Piece.DecrementMoveCount ();
	}

	public override IEnumerable<Position> AffectedSquares {
		get { yield return From; yield return To; }
	}
	public override IEnumerable<PieceData> Removed { get { yield break; } }
	public override IEnumerable<(PieceData, Position)> Placed {
		get { yield return (Piece, To); }
	}
}

// Remove a piece from the board (capture). The graveyard is updated
// centrally by MoveAction.Apply/Undo iterating Removals, so this effect
// only clears/restores the board square. CapturedBy is metadata used by
// MoveAction when logging.
public sealed class RemoveEffect : Effect {
	public PieceData Piece { get; }
	public Position At { get; }
	public PieceColor CapturedBy { get; }

	public RemoveEffect (PieceData piece, Position at, PieceColor capturedBy) {
		Piece = piece;
		At = at;
		CapturedBy = capturedBy;
	}

	public override void Apply (BoardState board) {
		board.SetPiece (At, null);
	}

	public override void Undo (BoardState board) {
		board.SetPiece (At, Piece);
	}

	public override IEnumerable<Position> AffectedSquares { get { yield return At; } }
	public override IEnumerable<PieceData> Removed { get { yield return Piece; } }
	public override IEnumerable<(PieceData, Position)> Placed { get { yield break; } }
}

// Place a freshly-instantiated piece on the board. Used by summoning
// abilities (walls, traps, minions). The piece must not already exist
// on the board.
public sealed class PlaceEffect : Effect {
	public PieceData NewPiece { get; }
	public Position At { get; }

	public PlaceEffect (PieceData newPiece, Position at) {
		NewPiece = newPiece;
		At = at;
	}

	public override void Apply (BoardState board) {
		board.SetPiece (At, NewPiece);
	}

	public override void Undo (BoardState board) {
		board.SetPiece (At, null);
	}

	public override IEnumerable<Position> AffectedSquares { get { yield return At; } }
	public override IEnumerable<PieceData> Removed { get { yield break; } }
	public override IEnumerable<(PieceData, Position)> Placed {
		get { yield return (NewPiece, At); }
	}
}

// Restore a captured piece from the graveyard. The graveyard entry is
// identified by index at construction time so Undo can put it back at
// the exact same index.
public sealed class RestoreFromGraveyardEffect : Effect {
	public int GraveyardIndex { get; }
	public Position At { get; }

	private CapturedPieceRecord savedRecord;

	public RestoreFromGraveyardEffect (int graveyardIndex, Position at) {
		GraveyardIndex = graveyardIndex;
		At = at;
	}

	public override void Apply (BoardState board) {
		if (GraveyardIndex < 0 || GraveyardIndex >= board.Graveyard.Count) return;
		savedRecord = board.Graveyard[GraveyardIndex];
		board.Graveyard.RemoveAt (GraveyardIndex);
		board.SetPiece (At, savedRecord.Piece);
	}

	public override void Undo (BoardState board) {
		if (savedRecord == null) return;
		board.SetPiece (At, null);
		board.Graveyard.Insert (GraveyardIndex, savedRecord);
	}

	public override IEnumerable<Position> AffectedSquares { get { yield return At; } }
	public override IEnumerable<PieceData> Removed { get { yield break; } }
	public override IEnumerable<(PieceData, Position)> Placed {
		get { if (savedRecord != null) yield return (savedRecord.Piece, At); }
	}
}

// Write a key to BoardState.Extensions, preserving the old value for Undo.
// Used by state-tracking abilities (counters, flags).
public sealed class StateMutateEffect : Effect {
	public string Key { get; }
	public object NewValue { get; }

	private bool hadOldValue;
	private object oldValue;

	public StateMutateEffect (string key, object newValue) {
		Key = key;
		NewValue = newValue;
	}

	public override void Apply (BoardState board) {
		hadOldValue = board.Extensions.TryGetValue (Key, out oldValue);
		board.Extensions[Key] = NewValue;
	}

	public override void Undo (BoardState board) {
		if (hadOldValue) board.Extensions[Key] = oldValue;
		else board.Extensions.Remove (Key);
	}

	public override IEnumerable<Position> AffectedSquares { get { yield break; } }
	public override IEnumerable<PieceData> Removed { get { yield break; } }
	public override IEnumerable<(PieceData, Position)> Placed { get { yield break; } }
}

// Modify a per-piece ability charge counter. Used by limited-use abilities
// (e.g. once-per-game resurrect). Delta of -1 consumes a charge; +1 restores.
public sealed class ChargeDeltaEffect : Effect {
	public PieceData Piece { get; }
	public string ChargeKey { get; }
	public int Delta { get; }

	public ChargeDeltaEffect (PieceData piece, string chargeKey, int delta) {
		Piece = piece;
		ChargeKey = chargeKey;
		Delta = delta;
	}

	public override void Apply (BoardState board) {
		var key = (Piece, ChargeKey);
		board.AbilityCharges.TryGetValue (key, out int v);
		board.AbilityCharges[key] = v + Delta;
	}

	public override void Undo (BoardState board) {
		var key = (Piece, ChargeKey);
		board.AbilityCharges.TryGetValue (key, out int v);
		board.AbilityCharges[key] = v - Delta;
	}

	public override IEnumerable<Position> AffectedSquares { get { yield break; } }
	public override IEnumerable<PieceData> Removed { get { yield break; } }
	public override IEnumerable<(PieceData, Position)> Placed { get { yield break; } }
}
