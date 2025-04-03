using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class ChessBoard : Node2D {
  // --- Configuration ---
  [Export] public PackedScene SquareTileScene { get; set; } // Assign SquareTile.tscn in the Godot Editor

  // Ensure these values are set correctly in the Godot Inspector for your ChessBoard node
  [Export] public int BoardWidth { get; private set; } = 8;
  [Export] public int BoardHeight { get; private set; } = 8;
  // *** IMPORTANT: Change this value to 64 in the Godot Inspector ***
  [Export] public int SquarePixelSize { get; private set; } = 64; // Default set to 64, but Inspector overrides

  // --- State ---
  private ChessPiece selectedPiece = null;
  private ChessEngine chessEngine;
  private SquareTile[, ] squareTiles; // 2D array holds references

  // Public property (optional, can use SquarePixelSize directly)
  public int SquareSizeProp => SquarePixelSize;

  public void InitializeBoard (int width, int height) {
    // This method could potentially override Inspector values if needed,
    // but currently relies on Inspector settings via the properties.
    BoardWidth = width;
    BoardHeight = height;
    // Ensure the array matches the potentially updated dimensions
    if (squareTiles == null || squareTiles.GetLength (0) != BoardWidth || squareTiles.GetLength (1) != BoardHeight) {
      squareTiles = new SquareTile[BoardWidth, BoardHeight];
    }
    CreateBoardSquares ();
  }

  public void SetChessEngine (ChessEngine engine) {
    chessEngine = engine;
  }

  protected virtual void CreateBoardSquares () {
    if (SquareTileScene == null) {
      GD.PrintErr ("SquareTileScene is not assigned in ChessBoard inspector!");
      return;
    }

    // Clear existing squares if any
    foreach (Node child in GetChildren ()) {
      if (child is SquareTile) {
        child.QueueFree ();
      }
    }

    // Ensure the array is initialized using the current BoardWidth and BoardHeight
    if (squareTiles == null || squareTiles.GetLength (0) != BoardWidth || squareTiles.GetLength (1) != BoardHeight) {
      squareTiles = new SquareTile[BoardWidth, BoardHeight];
    }

    // Loops correctly use BoardWidth and BoardHeight from Inspector/Properties
    for (int y = 0; y < BoardHeight; y++) {
      for (int x = 0; x < BoardWidth; x++) {
        SquareTile squareInstance = SquareTileScene.Instantiate<SquareTile> ();
        Vector2I gridPos = new Vector2I (x, y);
        bool isLight = (x + y) % 2 == 0;
        // If (0,0) needs to be dark (e.g., A1), use: bool isLight = (x + y) % 2 != 0;

        // --- REORDERED OPERATIONS ---
        AddChild (squareInstance);

        // Position uses the SquarePixelSize (should be 64 from Inspector)
        squareInstance.Position = new Vector2 (x * SquarePixelSize, y * SquarePixelSize);

        squareInstance.SetGridPosition (gridPos);
        // SetSize uses the SquarePixelSize (should be 64 from Inspector)
        squareInstance.SetSize (new Vector2 (SquarePixelSize, SquarePixelSize));
        squareInstance.SetTileType (isLight);

        // Connect signals.
        squareInstance.TileClicked += OnTileClicked;
        squareInstance.TileHovered += OnTileHovered;
        squareInstance.TileUnhovered += OnTileUnhovered;
        squareInstance.TileRightClicked += OnTileRightClicked;

        // Store reference in the array.
        squareTiles[x, y] = squareInstance;
      }
    }
    GD.Print ($"Finished creating board squares ({BoardWidth}x{BoardHeight}) with size {SquarePixelSize}px.");
  }

  // --- Signal Handlers from SquareTile ---
  // (Rest of the methods: OnTileClicked, OnTileHovered, etc. remain the same)
  // ...
  private void OnTileClicked (Vector2I gridPosition) {
    int clickedX = gridPosition.X;
    int clickedY = gridPosition.Y;
    GD.Print ($"Tile clicked at grid ({clickedX}, {clickedY})");

    if (chessEngine == null) {
      GD.PrintErr ("ChessEngine is not set in ChessBoard");
      return;
    }
    if (chessEngine.IsAIThinking ()) // Prevent clicks during AI turn
    {
      GD.Print ("Ignoring click, AI is thinking.");
      return;
    }

    if (selectedPiece == null) {
      // --- First Click: Try to Select a Piece ---
      ChessPiece clickedPiece = chessEngine.GetPiece (clickedX, clickedY);

      // Check if a piece exists and belongs to the current player
      if (clickedPiece != null && clickedPiece.GetColor () == chessEngine.GetCurrentPlayer ()) {
        selectedPiece = clickedPiece;
        ResetAllTileHighlights (); // Clear previous highlights
        squareTiles[clickedX, clickedY].Select (); // Visually select the tile
        HighlightPossibleMoves (selectedPiece);
        GD.Print ($"Selected piece {selectedPiece.GetPieceType()} at ({clickedX}, {clickedY})");
      } else {
        GD.Print ($"No selectable piece for {chessEngine.GetCurrentPlayer()} at ({clickedX}, {clickedY})");
      }
    } else {
      // --- Second Click: Attempt Move or Deselect ---
      Vector2I fromPos = selectedPiece.GetBoardPositionI ();
      Vector2I toPos = gridPosition;

      if (fromPos == toPos) {
        // Clicked the same square again: Deselect
        squareTiles[fromPos.X, fromPos.Y].Deselect ();
        ResetAllTileHighlights (); // Clear possible move highlights too
        selectedPiece = null;
        GD.Print ("Deselected piece.");
      } else {
        // Clicked a different square: Attempt move
        List<Vector2I> possibleMoves = chessEngine.GetPossiblePieceMovesI (selectedPiece);

        if (possibleMoves.Contains (toPos)) {
          // --- Valid Move ---
          GD.Print ($"Attempting move from {fromPos} to {toPos}");
          bool moveSuccessful = chessEngine.RequestMove (fromPos.X, fromPos.Y, toPos.X, toPos.Y);

          if (moveSuccessful) {
            squareTiles[fromPos.X, fromPos.Y].Deselect ();
            ResetAllTileHighlights ();
            selectedPiece = null;
            GD.Print ($"Move successful.");
          } else {
            GD.Print ($"Move from {fromPos} to {toPos} rejected by engine.");
            squareTiles[fromPos.X, fromPos.Y].Deselect ();
            ResetAllTileHighlights ();
            selectedPiece = null;
          }
        } else {
          // --- Invalid Move Clicked ---
          GD.Print ($"Invalid move target ({toPos.X}, {toPos.Y}) for selected piece at {fromPos}");
          squareTiles[fromPos.X, fromPos.Y].Deselect ();
          ResetAllTileHighlights ();
          selectedPiece = null;
        }
      }
    }
  }

  private void OnTileHovered (Vector2I gridPosition) {
    // Logic remains the same
  }

  private void OnTileUnhovered (Vector2I gridPosition) {
    // Logic remains the same
  }

  private void OnTileRightClicked (Vector2I gridPosition) {
    GD.Print ($"Right-clicked tile ({gridPosition.X}, {gridPosition.Y})");
    if (selectedPiece != null) {
      Vector2I selectedPos = selectedPiece.GetBoardPositionI ();
      squareTiles[selectedPos.X, selectedPos.Y].Deselect ();
      ResetAllTileHighlights ();
      selectedPiece = null;
      GD.Print ("Deselected piece via right-click.");
    }
  }

  // --- Highlighting Logic ---
  private void HighlightPossibleMoves (ChessPiece piece) {
    if (piece == null || squareTiles == null) return;
    List<Vector2I> moves = chessEngine.GetPossiblePieceMovesI (piece);
    GD.Print ($"Highlighting {moves.Count} possible moves for piece at {piece.GetBoardPositionI()}");
    foreach (Vector2I move in moves) {
      if (IsValidBoardPosition (move)) {
        squareTiles[move.X, move.Y].SetPossibleMoveTarget (true);
      } else {
        GD.Print ($"Warning: Possible move {move} is outside board bounds.");
      }
    }
  }

  private void ResetAllTileHighlights () {
    if (squareTiles == null) return;
    for (int y = 0; y < BoardHeight; y++) {
      for (int x = 0; x < BoardWidth; x++) {
        if (squareTiles[x, y] != null) // Add null check for safety
        {
          squareTiles[x, y].Deselect ();
          squareTiles[x, y].SetPossibleMoveTarget (false);
        }
      }
    }
  }

  // --- Utility Functions ---
  private bool IsValidBoardPosition (Vector2I position) {
    return position.X >= 0 && position.X < BoardWidth &&
      position.Y >= 0 && position.Y < BoardHeight;
  }
}