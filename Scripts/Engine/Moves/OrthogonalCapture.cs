    using System.Collections.Generic;
    using System;
    using Godot;

    public class OrthogonalCapture : IMove {
        // Note: Renamed internal field to avoid conflict with parameter name
        private readonly int maxDistance;
        public readonly int distance;

        public OrthogonalCapture (int distance) {
            this.maxDistance = Math.Max (1, distance);
        }

        // Updated signature to include engine
        public bool IsValidMove (Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece, ChessEngine engine) {
            if (currentPosition == newPosition) return false;

            int currentX = (int) currentPosition.X;
            int currentY = (int) currentPosition.Y;
            int newX = (int) newPosition.X;
            int newY = (int) newPosition.Y;
            PlayerColor pieceColor = piece.GetColor ();

            return IsMovingOrthogonally (currentX, newX, currentY, newY) &&
                IsMovingWithinDistance (currentX, newX, currentY, newY) &&
                !IsPieceBlockingPath (currentX, newX, currentY, newY, bitboard) &&
                IsValidTarget (newX, newY, pieceColor, engine); // Pass engine
        }

        private static bool IsMovingOrthogonally (int currentX, int newX, int currentY, int newY) {
            return currentX == newX || currentY == newY; // Must be one or the other, not both (checked by IsPieceBlockingPath implicitly)
        }

        private bool IsMovingWithinDistance (int currentX, int newX, int currentY, int newY) {
            if (currentX == newX) {
                return Math.Abs (newY - currentY) <= maxDistance;
            } else { // currentY == newY
                return Math.Abs (newX - currentX) <= maxDistance;
            }
        }

        private static bool IsPieceBlockingPath (int currentX, int newX, int currentY, int newY, Bitboard bitboard) {
            if (currentY == newY) { // Horizontal move
                int step = newX > currentX ? 1 : -1;
                for (int x = currentX + step; x != newX; x += step) {
                    if (bitboard.HasAnyPiece (x, currentY, PlayerColor.White) || bitboard.HasAnyPiece (x, currentY, PlayerColor.Black)) return true;
                }
            } else { // Vertical move (currentX == newX)
                int step = newY > currentY ? 1 : -1;
                for (int y = currentY + step; y != newY; y += step) {
                    if (bitboard.HasAnyPiece (currentX, y, PlayerColor.White) || bitboard.HasAnyPiece (currentX, y, PlayerColor.Black)) return true;
                }
            }
            return false; // Path is clear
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
                new Vector2 (0, -1), // Down
                new Vector2 (0, 1), // Up
                new Vector2 (-1, 0), // Left
                new Vector2 (1, 0) // Right
            };
        }
    }