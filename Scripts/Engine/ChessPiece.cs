//ChessPiece.cs
using System;
using System.Collections.Generic;
using Godot;

public enum PlayerColor { White, Black }
public enum PieceType { Pawn, Rook, Knight, Bishop, Queen, King }

public abstract partial class ChessPiece : Sprite2D {
	// Member Variables
	protected PieceType type;
	protected PlayerColor color;
	protected Vector2 position;
	protected ChessEngine engine;
	private bool isFlipped;
	protected List<IMove> allowedMoves;
	protected int moveCount;

	public ChessPiece (PieceType type, PlayerColor color, Vector2 position, ChessEngine engine) {
		this.type = type;
		this.color = color;
		this.position = position;
		this.engine = engine;
		allowedMoves = new List<IMove> ();
		Texture = ResourceLoader.Load<Texture2D> ($"res://Main/Pieces/ChessPieces/{color}{type}.png");
		Scale = new Vector2 (0.11f, 0.11f); // Reduce size by a factor of 50
	}

	public PieceType GetPieceType () {
		return type;
	}

	public PlayerColor GetColor () {
		return color;
	}

	public Vector2 GetBoardPosition () {
		return position;
	}

	public void UpdatePosition (Vector2 newPosition) {
		this.position = newPosition;
	}

	public virtual bool CanMoveTo (Vector2 newPosition) {
		Bitboard bitboard = engine.GetBitboard (); // Assuming ChessEngine has a GetBitboard method
		if (allowedMoves.Exists (move => move.IsValidMove (this.position, newPosition, bitboard, this, engine))) {
			return true;
		}
		return false;
	}

	public void AddMove (IMove move) {
		allowedMoves.Add (move);
	}

	public void RemoveMove (Type moveType) {
		allowedMoves.RemoveAll (move => move.GetType () == moveType);
	}

	public void ClearAllMoves () {
		allowedMoves.Clear ();
	}

	public void Flip () {
		isFlipped = !isFlipped;
		FlipV = isFlipped;
	}

	// Static Methods
	public static ChessPiece FromFENChar (char c, Vector2 position, ChessEngine engine) {
		PlayerColor color = char.IsUpper (c) ? PlayerColor.White : PlayerColor.Black;
		c = char.ToLower (c);

		switch (c) {
			case 'p':
				return new Pawn (color, position, engine);
			case 'k':
				return new King (color, position, engine);
			case 'q':
				return new Queen (color, position, engine);
			case 'b':
				return new Bishop (color, position, engine);
			case 'n':
				return new Knight (color, position, engine);
			case 'r':
				return new Rook (color, position, engine);
			default:
				return null;
		}
	}
	public List<IMove> GetAllowedMoves () // Add this getter
	{
		return allowedMoves;
	}

	public void DecrementMoveCount () // Add this method for UndoMove
	{
		if (moveCount > 0) {
			moveCount--;
		}
	}
	public int GetMoveCount () {
		return moveCount;
	}
	public void IncrementMoveCount () {
		moveCount++;
	}

	public virtual List<IMove> GetPossibleMoves (ChessEngine engine, Vector2 currentPosition) {
		return new List<IMove> (); // Default implementation: no moves
	}

	// In ChessPiece.cs
	public Vector2I GetBoardPositionI () {
		// Assuming 'position' is currently Vector2 storing grid coords
		return new Vector2I ((int) position.X, (int) position.Y);
	}

	// Ensure UpdatePosition can take Vector2I or handle conversion
	public void UpdatePosition (Vector2I newPosition) // Add this overload or modify existing
	{
		this.position = new Vector2 (newPosition.X, newPosition.Y); // Store as Vector2 if needed internally
		// Or change internal 'position' to be Vector2I
	}
}