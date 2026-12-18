using System;
using System.Collections.Generic;
using System.Linq;

// Generic castling primitive. Any piece can declare this in its JSON
// definition. At runtime it searches for a partner piece (by tag) on the
// same rank, validates path-clear / path-safe / neither-moved constraints,
// and emits a CastleAction.
//
// Standard chess: King's JSON adds
//   { "type": "CastlingMove", "partnerTag": "castle-partner", "selfDistance": 2 }
//
// The requirement from the design doc: a user-created piece can add this
// primitive via the PieceCreation tool (Phase 8) and castle without touching
// source code.
public class CastlingMove : IMove {
	private readonly string partnerTag;
	private readonly int selfDistance;
	private readonly bool requirePathClear;
	private readonly bool requireSelfPathSafe;
	private readonly bool requireNeitherMoved;

	public CastlingMove (string partnerTag, int selfDistance,
						 bool requirePathClear = true,
						 bool requireSelfPathSafe = true,
						 bool requireNeitherMoved = true) {
		this.partnerTag = partnerTag;
		this.selfDistance = selfDistance;
		this.requirePathClear = requirePathClear;
		this.requireSelfPathSafe = requireSelfPathSafe;
		this.requireNeitherMoved = requireNeitherMoved;
	}

	public IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from) {
		var mover = board.GetPiece (from);
		if (mover == null) yield break;
		if (requireNeitherMoved && mover.HasMoved) yield break;

		var enemy = mover.Color == PieceColor.White ? PieceColor.Black : PieceColor.White;

		// Can't castle while in check.
		if (requireSelfPathSafe && Rules.IsSquareAttackedBy (board, from, enemy))
			yield break;

		// Find partner pieces on the same rank, same color, with the right tag.
		var partners = board.AllPieces ()
			.Where (p => p.Color == mover.Color && p.HasTag (partnerTag) && p.Position.Y == from.Y)
			.ToList ();

		foreach (var partner in partners) {
			if (requireNeitherMoved && partner.HasMoved) continue;

			int direction = partner.Position.X > from.X ? +1 : -1;
			var kingTo = from.Offset (selfDistance * direction, 0);
			var partnerTo = from.Offset ((selfDistance - 1) * direction, 0);

			if (!board.InBounds (kingTo) || !board.InBounds (partnerTo)) continue;

			// Path between mover and partner must be clear (exclusive of both).
			if (requirePathClear && !IsPathClear (board, from, partner.Position)) continue;

			// Transit squares for the mover must not be attacked.
			if (requireSelfPathSafe && !IsTransitSafe (board, from, kingTo, direction, enemy)) continue;

			yield return new CastleAction (from, kingTo, mover, partner.Position, partnerTo, partner);
		}
	}

	private static bool IsPathClear (BoardState board, Position a, Position b) {
		int dir = b.X > a.X ? +1 : -1;
		for (int x = a.X + dir; x != b.X; x += dir) {
			if (board.GetPiece (x, a.Y) != null) return false;
		}
		return true;
	}

	private static bool IsTransitSafe (BoardState board, Position from, Position to,
									   int direction, PieceColor enemy) {
		// Check every square the mover passes through AND the destination.
		for (int x = from.X + direction; ; x += direction) {
			if (Rules.IsSquareAttackedBy (board, new Position (x, from.Y), enemy))
				return false;
			if (x == to.X) break;
		}
		return true;
	}

	// Castling doesn't attack any squares.
	public IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from) =>
		Enumerable.Empty<Position> ();
}
