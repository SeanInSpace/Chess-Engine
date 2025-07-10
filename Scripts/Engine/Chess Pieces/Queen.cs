using System;
using Godot;

public partial class Queen : ChessPiece {
	public Queen (PlayerColor color, Vector2I position, ChessEngine engine) : base (PieceType.Queen, color, position, engine) {
		AddMove (new OrthogonalMove (0));
		AddMove (new OrthogonalCapture (0));
		AddMove (new DiagonalMove (0));
		AddMove (new DiagonalCapture (0));
	}
}