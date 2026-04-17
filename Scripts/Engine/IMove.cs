using System.Collections.Generic;

// A composable movement rule. Two responsibilities:
//
// 1. GenerateMoves — what concrete MoveActions the piece can perform from
//    `from` against the current board (used by selection / move execution).
//
// 2. GenerateAttackedSquares — what squares the primitive *threatens*
//    regardless of current occupancy (used by check detection, legal-move
//    filtering, castling-through-check). Pure-movement primitives (e.g.
//    a rook's slide-to-empty) threaten nothing — only capture-style
//    primitives produce attack squares. Pawn diagonal squares are attacked
//    even when empty, which is why this is a separate question from
//    GenerateMoves.
//
// Both operate on BoardState (pure C#) so they can be evaluated against
// cloned hypothetical positions.
public interface IMove {
	IEnumerable<MoveAction> GenerateMoves (BoardState board, Position from);
	IEnumerable<Position> GenerateAttackedSquares (BoardState board, Position from);
}
