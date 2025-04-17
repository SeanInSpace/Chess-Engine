    using System.Collections.Generic;
    using System;
    using Godot;

    public class DiagonalCapture : IMove {
    	// Note: Renamed internal field to avoid conflict with parameter name
    	private readonly int maxDistance;
    	public readonly int distance;
    	public DiagonalCapture (int distance) {
    		// Ensure distance is at least 1
    		this.maxDistance = Math.Max (1, distance);
    	}

    	// Updated signature to include engine
    	public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece, ChessEngine engine) {
    		int currentX = (int) currentPosition.X;
    		int currentY = (int) currentPosition.Y;
    		int newX = (int) newPosition.X;
    		int newY = (int) newPosition.Y;
    		PlayerColor pieceColor = piece.GetColor ();

    		return currentPosition != newPosition &&
    			IsMovingDiagonally (currentX, newX, currentY, newY) &&
    			IsMovingWithinDistance (currentX, newX, currentY, newY) && // Pass X coords too
    			!IsPieceBlockingPath (currentX, newX, currentY, newY, bitboard) &&
    			IsValidTarget (newX, newY, pieceColor, engine); // Pass engine
    	}

    	private static bool IsMovingDiagonally (int currentX, int newX, int currentY, int newY) {
    		return Math.Abs (currentX - newX) == Math.Abs (currentY - newY);
    	}

    	// Updated to check both axes for distance limit
    	private bool IsMovingWithinDistance (int currentX, int newX, int currentY, int newY) {
    		int deltaX = Math.Abs (newX - currentX);
    		int deltaY = Math.Abs (newY - currentY);
    		// For diagonal moves, deltaX == deltaY, so checking one is enough
    		return deltaX <= maxDistance;
    	}

    	private static bool IsPieceBlockingPath (int currentX, int newX, int currentY, int newY, Bitboard bitboard) {
    		int xDirection = newX > currentX ? 1 : -1;
    		int yDirection = newY > currentY ? 1 : -1;

    		int x = currentX + xDirection;
    		int y = currentY + yDirection;

    		while (x != newX) { // Loop until the target square is reached (exclusive)
    			if (bitboard.HasAnyPiece (x, y, PlayerColor.White) || bitboard.HasAnyPiece (x, y, PlayerColor.Black)) return true;
    			x += xDirection;
    			y += yDirection;
    		}
    		return false; // No piece blocking path
    	}

    	// Updated to use engine.GetPiece
    	private bool IsValidTarget (int newX, int newY, PlayerColor pieceColor, ChessEngine engine) {
    		ChessPiece targetPiece = engine.GetPiece (newX, newY);
    		// Target must have an opponent's piece
    		return targetPiece != null && targetPiece.GetColor () != pieceColor;
    	}
    	public List<Vector2> CalculateMoveOffsets () {
    		// These are just directions for sliding moves
    		return new List<Vector2> {
    			new Vector2 (-1, -1), // Down-left
    			new Vector2 (-1, 1), // Up-left
    			new Vector2 (1, -1), // Down-right
    			new Vector2 (1, 1) // Up-right
    		};
    	}
    }