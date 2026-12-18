// Game-wide enums used by both the logical layer (BoardState, PieceData,
// IMove) and the view layer (PieceView, ChessEngine).
//
// PieceType was previously here — Phase 3 dropped it in favour of a string
// `Id` on PieceData so user-defined pieces can name themselves freely
// without enum surgery. The fixed concept of "color/side" remains finite.

public enum PieceColor { White, Black }
