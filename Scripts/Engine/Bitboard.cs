//BitBoard.cs
using System;
using System.Collections.Generic;
using System.Linq;

public class Bitboard {
  public int Width { get; }
  public int Height { get; }
  private Dictionary<PlayerColor, Dictionary<PieceType, ulong>> pieces;

  public Bitboard (int width, int height) {
    Width = width;
    Height = height;
    pieces = new Dictionary<PlayerColor, Dictionary<PieceType, ulong>> ();
    foreach (PlayerColor player in Enum.GetValues (typeof (PlayerColor))) {
      var playerPieces = new Dictionary<PieceType, ulong> ();
      foreach (PieceType type in Enum.GetValues (typeof (PieceType))) {
        playerPieces[type] = 0UL; // Initialize bitboards to 0
      }
      pieces[player] = playerPieces;
    }
  }

  // Check if any piece of the given player occupies the specified square
  public bool HasAnyPiece (int x, int y, PlayerColor player) {
    int index = y * Width + x;
    ulong mask = 1UL << index;
    return pieces[player].Values.Any (bitboard => (bitboard & mask) != 0);
  }

  // Set a piece of the given type and player at the specified square
  public void SetPiece (int x, int y, PieceType type, PlayerColor player) {
    ClearPosition (x, y, player); // Clear any existing piece at the position
    int index = y * Width + x;
    ulong mask = 1UL << index;
    pieces[player][type] |= mask; // Set the bit for the specified piece
  }

  // Clear any piece at the specified square for the given player
  public void ClearPosition (int x, int y, PlayerColor player) {
    int index = y * Width + x;
    ulong mask = ~(1UL << index); // Invert the mask to clear the bit
    foreach (var pieceType in pieces[player].Keys) {
      pieces[player][pieceType] &= mask; // Clear the bit for all piece types
    }
  }

  // Check if a specific piece type of the given player occupies the specified square
  public bool HasPiece (int x, int y, PieceType type, PlayerColor player) {
    int index = y * Width + x;
    ulong mask = 1UL << index;
    return (pieces[player][type] & mask) != 0;
  }

  // Add methods for moving pieces, checking occupancy, etc.

  public PlayerColor GetPieceColor (int x, int y) {
    foreach (PlayerColor player in Enum.GetValues (typeof (PlayerColor))) {
      foreach (PieceType type in Enum.GetValues (typeof (PieceType))) {
        if (HasPiece (x, y, type, player)) {
          return player;
        }
      }
    }
    return PlayerColor.White; // Should not happen, but default to white for safety
  }
}