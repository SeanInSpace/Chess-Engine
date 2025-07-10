using System;
using Godot;

public partial class Bishop : ChessPiece {
	public Bishop (PlayerColor color, Vector2I position, ChessEngine engine) : base (PieceType.Bishop, color, position, engine) {
		AddMove (new DiagonalMove (0));
		AddMove (new DiagonalCapture (0));
	}
}