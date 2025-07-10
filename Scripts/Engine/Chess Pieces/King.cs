using System;
using Godot;

public partial class King : ChessPiece {
	public King (PlayerColor color, Vector2I position, ChessEngine engine) : base (PieceType.King, color, position, engine) {
		// A king's move is just a distance-limited version of a queen's move.
		AddMove (new OrthogonalMove (1));
		AddMove (new OrthogonalCapture (1));
		AddMove (new DiagonalMove (1));
		AddMove (new DiagonalCapture (1));
		// Note: Castling logic would be handled by overriding GetAllowedMoves()
		// to conditionally add a special "CastleMove" strategy.
	}
}