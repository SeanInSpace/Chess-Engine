using System;
using System.Collections.Generic;
using Godot;

public class OrthogonalCapture : IMove {
    private readonly int distance;

    public OrthogonalCapture (int distance) {
        this.distance = distance;
    }

    public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece) {
        if (currentPosition == newPosition) return false; // Same position

        int currentX = (int) currentPosition.X;
        int currentY = (int) currentPosition.Y;
        int newX = (int) newPosition.X;
        int newY = (int) newPosition.Y;

        //ChessPiece currentPiece = engine.GetPiece (currentX, currentY); // No longer needed
        //if (currentPiece == null) return false; // No piece to move // No longer needed

        PlayerColor pieceColor = piece.GetColor(); // Use piece.GetColor()

        return IsMovingOrthogonally (currentX, newX, currentY, newY) &&
            IsMovingWithinDistance (currentX, newX, currentY, newY) &&
            !IsPieceBlockingPath (currentX, newX, currentY, newY, bitboard) && // Modified for Bitboard
            IsValidTarget (newX, newY, bitboard, pieceColor); // Modified for Bitboard
    }

    private static bool IsMovingOrthogonally (int currentX, int newX, int currentY, int newY) {
        return currentX == newX || currentY == newY;
    }

    private bool IsMovingWithinDistance (int currentX, int newX, int currentY, int newY) {
        if (currentX == newX) {
            // Moving along Y-axis
            return Math.Abs (newY - currentY) <= distance;
        } else if (currentY == newY) {
            // Moving along X-axis
            return Math.Abs (newX - currentX) <= distance;
        }
        return false;
    }

    private static bool IsPieceBlockingPath (int currentX, int newX, int currentY, int newY, Bitboard bitboard) // Modified for Bitboard
    {
        int xDirection = newX > currentX ? 1 : (newX < currentX ? -1 : 0);
        int yDirection = newY > currentY ? 1 : (newY < currentY ? -1 : 0);

        int x = currentX + xDirection;
        int y = currentY + yDirection;

        while (x != newX || y != newY) {
            if (bitboard.HasAnyPiece (x, y, PlayerColor.White) || bitboard.HasAnyPiece (x, y, PlayerColor.Black)) { // Modified for Bitboard
                return true; // Path is blocked
            }
            x += xDirection;
            y += yDirection;
        }

        return false; // Path is clear
    }

    private bool IsValidTarget (int newX, int newY, Bitboard bitboard, PlayerColor pieceColor) // Modified for Bitboard
    {
        // Modified for Bitboard target validation
        PlayerColor targetPieceColor = bitboard.GetPieceColor(newX, newY);
        return targetPieceColor != pieceColor;
    }

    public List<Vector2> CalculateMoveOffsets()
    {
        return new List<Vector2>
        {
            new Vector2(0, -1), // Down
            new Vector2(0, 1),  // Up
            new Vector2(-1, 0), // Left
            new Vector2(1, 0)   // Right
        };
    }
}
