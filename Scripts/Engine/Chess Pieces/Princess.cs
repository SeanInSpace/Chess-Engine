using System;
using System.Collections.Generic;
using Godot;
/// <summary>
/// The Princess combines the moves of the Bishop and the Knight.
/// It inherits from ChessPiece and provides its own unique FEN symbol.
/// </summary>
public partial class Princess : ChessPiece {
  public Princess (PlayerColor color, Vector2I position, ChessEngine engine) : base (PieceType.Princess, color, position, engine) {
    // Add Bishop-like move strategies
    AddMove (new DiagonalMove (0)); // 0 = infinite distance
    AddMove (new DiagonalCapture (0));

    // Add Knight-like move strategies
    AddMove (new LMove ());
    AddMove (new LCapture ());
  }

  /// <summary>
  /// Overrides the base method to provide the custom X-FEN symbol for a Princess.
  /// </summary>
  /// <returns>A bracketed string "[S]" or "[s]" representing the Princess.</returns>
  public override string GetFENSymbol () {
    return (color == PlayerColor.White) ? "[S]" : "[s]";
  }
}