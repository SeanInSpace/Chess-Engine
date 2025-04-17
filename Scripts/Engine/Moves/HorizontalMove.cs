using System;
using System.Collections.Generic;
using Godot;

public class HorizontalMove : IMove {
    private int distance;
    public HorizontalMove (int distance) {
        this.distance = distance;
    }

    public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece, ChessEngine engine) {
        if (currentPosition == newPosition) return false; // The positions are the same

        int currentX = (int) currentPosition.X;
        int currentY = (int) currentPosition.Y;
        int newX = (int) newPosition.X;
        int newY = (int) newPosition.Y;
        //if (engine.GetPiece (newX, newY) != null) return false; // No longer needed
        if (bitboard.HasAnyPiece (newX, newY, PlayerColor.White) || bitboard.HasAnyPiece (newX, newY, PlayerColor.Black)) return false; // Modified for Bitboard
        if (Math.Abs (newX - currentX) > distance) return false;

        if (currentY != newY) return false;
        if (IsPieceBlockingPath (currentX, currentY, newX, bitboard)) return false; // Modified for Bitboard

        return true;
    }

    private static bool IsPieceBlockingPath (int currentX, int currentY, int newX, Bitboard bitboard) // Modified for Bitboard
    {
        int start = Math.Min (currentX, newX) + 1;
        int end = Math.Max (currentX, newX);
        //GD.Print ("start: " + start + ", end: " + end); // Debug print

        for (int i = start; i < end; i++) {
            if (bitboard.HasAnyPiece (i, currentY, PlayerColor.White) || bitboard.HasAnyPiece (i, currentY, PlayerColor.Black)) return true; // Modified for Bitboard
        }
        return false;
    }

    public List<Vector2> CalculateMoveOffsets () {
        return new List<Vector2> {
            new Vector2 (-1, 0), // Left
            new Vector2 (1, 0) // Right
        };
    }
}