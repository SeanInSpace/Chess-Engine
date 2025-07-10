using System;
using System.Collections.Generic;
using Godot;

public partial class Pawn : ChessPiece {
	// Store static instances of all possible move strategies for a pawn.
	private static readonly ForwardMove NormalForwardMove = new ForwardMove (1);
	private static readonly InitialForwardVerticalMove InitialTwoSquareMove = new InitialForwardVerticalMove ();
	private static readonly ForwardDiagonalCapture DiagonalCaptureMove = new ForwardDiagonalCapture ();

	public Pawn (PlayerColor color, Vector2I position, ChessEngine engine) : base (PieceType.Pawn, color, position, engine) {
		// Constructor is empty. Moves are provided dynamically by GetAllowedMoves().
	}

	/// <summary>
	/// Overrides the base method to provide a list of valid moves based on the pawn's current state.
	/// </summary>
	public override List<IMove> GetAllowedMoves () {
		var currentMoves = new List<IMove> ();

		// A pawn can always attempt its standard forward move and diagonal captures.
		currentMoves.Add (NormalForwardMove);
		currentMoves.Add (DiagonalCaptureMove);

		// The initial two-square move is only available if the pawn has never moved.
		if (GetMoveCount () == 0) {
			currentMoves.Add (InitialTwoSquareMove);
		}

		// Future logic for special moves like en passant would also be added here,
		// checking the game state via the 'engine' reference.

		return currentMoves;
	}
}