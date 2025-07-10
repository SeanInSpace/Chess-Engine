using System;
using Godot;

public partial class Rook : ChessPiece {
	public Rook (PlayerColor color, Vector2I position, ChessEngine engine) : base (PieceType.Rook, color, position, engine) {
		// Simple pieces like the Rook can just add their moves once in the constructor.
		// They don't need to override GetAllowedMoves().
		AddMove (new OrthogonalMove (0)); // 0 = infinite distance
		AddMove (new OrthogonalCapture (0));
	}
}