using System;
using System.Collections.Generic;
using Godot;

public class ForwardDiagonalCapture : IMove {
    private readonly int distance;

    public ForwardDiagonalCapture (int distance) {
        this.distance = distance;
    }

    public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece, ChessEngine engine) {
        if (currentPosition == newPosition) return false; // The positions are the same

        int currentX = (int) currentPosition.X;
        int currentY = (int) currentPosition.Y;
        int newX = (int) newPosition.X;
        int newY = (int) newPosition.Y;

        PlayerColor pieceColor = piece.GetColor (); // Use piece.GetColor()

        return currentPosition != newPosition &&
            IsMovingDiagonally (currentX, newX, currentY, newY) &&
            IsMovingWithinDistance (newY, currentY) &&
            IsMovingInCorrectDirection (newY, currentY, pieceColor) &&
            !IsPieceBlockingPath (currentX, newX, currentY, newY, bitboard) && // Modified to use Bitboard
            IsValidTarget (newX, newY, pieceColor, bitboard); // Modified to use Bitboard
    }

    private static bool IsMovingDiagonally (int currentX, int newX, int currentY, int newY) {
        // if |x1 - x2| == |y1 - y2| then the move is diagonal
        return Math.Abs (currentX - newX) == Math.Abs (currentY - newY);
    }

    private bool IsMovingWithinDistance (int newY, int currentY) {
        return Math.Abs (newY - currentY) <= distance;
    }

    private bool IsMovingInCorrectDirection (int newY, int currentY, PlayerColor pieceColor) {
        // Reverse the direction: White moves positive Y, Black moves negative Y
        int expectedYChange = pieceColor == PlayerColor.White ? -distance : distance;
        return (pieceColor == PlayerColor.White && (newY - currentY) == expectedYChange) || (pieceColor == PlayerColor.Black && (newY - currentY) == expectedYChange);
    }

    private static bool IsPieceBlockingPath (int currentX, int newX, int currentY, int newY, Bitboard bitboard) // Modified to use Bitboard
    {
        int xDirection = newX > currentX ? 1 : -1;
        int yDirection = newY > currentY ? 1 : -1;

        int x = currentX + xDirection;
        int y = currentY + yDirection;

        while (x != newX && y != newY) {
            // Modified to use Bitboard for occupancy check
            if (bitboard.HasAnyPiece (x, y, PlayerColor.White) || bitboard.HasAnyPiece (x, y, PlayerColor.Black)) return true;
            x += xDirection;
            y += yDirection;
        }

        return false;
    }

    private static bool IsValidTarget (int newX, int newY, PlayerColor pieceColor, Bitboard bitboard) // Modified to use Bitboard
    {
        // Modified to use Bitboard for target validation
        return bitboard.HasAnyPiece (newX, newY, pieceColor == PlayerColor.White ? PlayerColor.Black : PlayerColor.White);
    }

    public List<Vector2> CalculateMoveOffsets () {
        List<Vector2> moveOffsets = new List<Vector2> ();
        int direction = (distance > 0) ? -1 : 1; // Adjust direction based on distance, -1 for white, 1 for black
        moveOffsets.Add (new Vector2 (1, direction * Math.Abs (distance))); // Diagonal capture right
        moveOffsets.Add (new Vector2 (-1, direction * Math.Abs (distance))); // Diagonal capture left
        return moveOffsets;
    }
}