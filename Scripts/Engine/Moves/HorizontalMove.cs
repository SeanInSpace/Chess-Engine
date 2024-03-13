using System;
using Godot;

public class HorizontalMove : IMove {
    private int distance;
    public HorizontalMove (int distance) {
        this.distance = distance;
    }

    public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, ChessEngine engine) {
        if (currentPosition == newPosition) return false; // The positions are the same

        int currentX = (int) currentPosition.X;
        int currentY = (int) currentPosition.Y;
        int newX = (int) newPosition.X;
        int newY = (int) newPosition.Y;
        if (engine.GetPiece (newX, newY) != null) return false;
        if (Math.Abs (newX - currentX) > distance) return false;

        if (currentY != newY) return false;
        if (IsPieceBlockingPath (currentX, currentY, newX, engine)) return false;

        return true;
    }

    private static bool IsPieceBlockingPath (int currentX, int currentY, int newX, ChessEngine engine) {
        int start = Math.Min (currentX, newX) + 1;
        int end = Math.Max (currentX, newX);
        GD.Print ("start: " + start + ", end: " + end);

        for (int i = start; i < end; i++) {
            if (engine.GetPiece (i, currentY) != null) return true;
        }
        return false;
    }
}