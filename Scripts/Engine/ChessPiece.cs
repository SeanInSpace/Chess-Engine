using System;
using System.Collections.Generic;
using Godot;

public enum PlayerColor { White, Black }
public enum PieceType { Pawn, Rook, Knight, Bishop, Queen, King, Princess }

//================================================================================
// REFACTORED CHESSPIECE ABSTRACT CLASS
//================================================================================

public abstract partial class ChessPiece : Sprite2D {
	protected PieceType type;
	protected PlayerColor color;
	protected Vector2I position; // Changed to Vector2I for consistency with move logic
	protected ChessEngine engine;
	protected List<IMove> allowedMoves;
	protected int moveCount;

	public ChessPiece (PieceType type, PlayerColor color, Vector2I position, ChessEngine engine) {
		this.type = type;
		this.color = color;
		this.position = position;
		this.engine = engine;
		this.allowedMoves = new List<IMove> ();

		// Load textures and set initial visual properties
		Texture = ResourceLoader.Load<Texture2D> ($"res://Main/Pieces/ChessPieces/{color}{type}.png");
		Scale = new Vector2 (0.11f, 0.11f);
	}

	// --- Core Getters ---
	public PieceType GetPieceType () => type;
	public PlayerColor GetColor () => color;
	public Vector2I GetBoardPositionI () => position;
	public int GetMoveCount () => moveCount;

	// --- Core Setters & Updaters ---
	public void UpdatePosition (Vector2I newPosition) => this.position = newPosition;
	public void IncrementMoveCount () => moveCount++;
	public void DecrementMoveCount () {
		if (moveCount > 0) {
			moveCount--;
		}
	}

	// --- Move Management ---

	/// <summary>
	/// Adds a move strategy to the piece's repertoire. Used in constructors of simple pieces.
	/// </summary>
	protected void AddMove (IMove move) {
		allowedMoves.Add (move);
	}

	/// <summary>
	/// Gets the list of move strategies currently available to this piece.
	/// This is virtual so pieces with conditional moves (like Pawns or Kings for castling)
	/// can override it to provide moves based on their current state.
	/// </summary>
	public virtual List<IMove> GetAllowedMoves () {
		return allowedMoves;
	}

	/// <summary>
	/// Gets the X-FEN symbol for this piece. It is virtual to allow overrides
	/// for custom pieces like the Princess.
	/// </summary>
	/// <returns>A string representing the piece in FEN notation.</returns>
	public virtual string GetFENSymbol () {
		char symbol;
		switch (type) {
			case PieceType.Pawn:
				symbol = 'p';
				break;
			case PieceType.Rook:
				symbol = 'r';
				break;
			case PieceType.Knight:
				symbol = 'n';
				break;
			case PieceType.Bishop:
				symbol = 'b';
				break;
			case PieceType.Queen:
				symbol = 'q';
				break;
			case PieceType.King:
				symbol = 'k';
				break;
				// Note: Princess is handled by its own override.
			default:
				symbol = '?';
				break;
		}

		// Return uppercase for White, lowercase for Black.
		return (color == PlayerColor.White) ? char.ToUpper (symbol).ToString () : symbol.ToString ();
	}

	/// <summary>
	/// A static factory method to create a ChessPiece instance from an X-FEN token.
	/// This is the counterpart to GetFENSymbol.
	/// </summary>
	/// <param name="token">The token from the FEN string (e.g., "p", "R", "[S]").</param>
	public static ChessPiece FromFENToken (string token, Vector2I pos, ChessEngine eng) {
		if (string.IsNullOrEmpty (token)) return null;

		// Determine color from casing of the first letter.
		PlayerColor pieceColor = char.IsUpper (token[0]) ? PlayerColor.White : PlayerColor.Black;
		string lowerToken = token.ToLower ();

		// Handle bracketed custom pieces
		if (lowerToken.StartsWith ("[")) {
			switch (lowerToken) {
				case "[s]":
					return new Princess (pieceColor, pos, eng);
					// Add other custom pieces here, e.g., case "[e]": return new Empress(...)
				default:
					GD.PrintErr ($"Invalid FEN token: {token}");
					return null;
			}
		}

		// Handle standard pieces
		switch (lowerToken) {
			case "p":
				return new Pawn (pieceColor, pos, eng);
			case "r":
				return new Rook (pieceColor, pos, eng);
			case "n":
				return new Knight (pieceColor, pos, eng);
			case "b":
				return new Bishop (pieceColor, pos, eng);
			case "q":
				return new Queen (pieceColor, pos, eng);
			case "k":
				return new King (pieceColor, pos, eng);
			default:
				GD.PrintErr ($"Invalid FEN token: {token}");
				return null;
		}
	}

}