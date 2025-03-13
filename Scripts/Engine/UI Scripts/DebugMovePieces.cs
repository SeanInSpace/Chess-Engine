using System;
using Godot;

public partial class DebugMovePieces : CheckButton {
  private bool isToggled;
  private ChessEngine chessEngine;

  public bool IsToggled {
    get { return isToggled; }
  }

  public override void _Ready () {
    chessEngine = GetNode<ChessEngine> ("/root/Main"); // Corrected path to ChessEngine
  }

  public void OnToggled (bool buttonState) {
    isToggled = buttonState;
    GD.Print ("DebugMovePieces toggled: " + buttonState);
    if (buttonState) {
      VisualizeCurrentBitboard ();
    }
  }

  private void VisualizeCurrentBitboard () {
    if (chessEngine != null) {
      Bitboard bitboard = chessEngine.GetBitboard ();
      if (bitboard != null) {
        GD.Print (VisualizeBitboard (bitboard));
      } else {
        GD.PrintErr ("Bitboard is null in ChessEngine.");
      }
    } else {
      GD.PrintErr ("ChessEngine is null in DebugMovePieces.");
    }
  }

  private string VisualizeBitboard (Bitboard bitboard) {
    string boardString = "Bitboard Visualization:\n";
    for (int y = 0; y < bitboard.Height; y++) {
      for (int x = 0; x < bitboard.Width; x++) {
        bool pieceFound = false;
        foreach (PlayerColor player in Enum.GetValues (typeof (PlayerColor))) {
          foreach (PieceType type in Enum.GetValues (typeof (PieceType))) {
            if (bitboard.HasPiece (x, y, type, player)) {
              boardString += GetPieceSymbol (type, player);
              pieceFound = true;
              break;
            }
          }
          if (pieceFound) break;
        }
        if (!pieceFound) {
          boardString += "."; // Empty square
        }
      }
      boardString += "\n"; // New row
    }
    return boardString;
  }

  private string GetPieceSymbol (PieceType type, PlayerColor color) {
    char symbol = type
    switch {
      PieceType.Pawn => 'P',
      PieceType.Rook => 'R',
      PieceType.Knight => 'N',
      PieceType.Bishop => 'B',
      PieceType.Queen => 'Q',
      PieceType.King => 'K',
      _ => '?'
    };
    return color == PlayerColor.White ? Char.ToUpper (symbol).ToString () : Char.ToLower (symbol).ToString ();
  }
}