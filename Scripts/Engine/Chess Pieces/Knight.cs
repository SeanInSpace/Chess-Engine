using System;
using Godot;

public partial class Knight : ChessPiece {
	public Knight (PlayerColor color, Vector2I position, ChessEngine engine) : base (PieceType.Knight, color, position, engine) {
		AddMove (new LMove ());
		AddMove (new LCapture ());
	}
}