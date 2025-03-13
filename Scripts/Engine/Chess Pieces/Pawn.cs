using System;
using System.Collections.Generic;
using Godot;

public partial class Pawn : ChessPiece {

	public Pawn (PlayerColor color, Vector2 position, ChessEngine engine) : base (PieceType.Pawn, color, position, engine) {
		AddMove (new ForwardMove (1));
		AddMove (new InitialForwardVerticalMove (2));
		AddMove (new ForwardDiagonalCapture (1));
	}

	public override List<IMove> GetPossibleMoves (ChessEngine engine, Vector2 currentPosition) {
		return allowedMoves;
	}
}