using System;
using System.Linq;
using Godot;

public partial class ChessBoard : Node2D {
  private static int clickCounter = 0;
  public int Width { get; private set; }
  public int Height { get; private set; }
  private readonly Color darkSquareColor = new Color (0.58f, 0.48f, 0.37f);
  private readonly Color lightSquareColor = new Color (.95f, 0.84f, 0.67f);
  private const int SquareSize = 34; // Square sprite size should stay 34

  public void Initialize (int width, int height) {
    Width = width;
    Height = height;
    CreateSquares ();
  }

  protected virtual void CreateSquares () {
    for (int i = 0; i < Width; i++) {
      for (int j = 0; j < Height; j++) {
        var square = new ColorRect {
          Size = new Vector2 (SquareSize, SquareSize),
          Color = ((i + j) % 2 == 0) ? lightSquareColor : darkSquareColor,
          GlobalPosition = new Vector2 (i * SquareSize, j * SquareSize)
        };
        square.MouseFilter = Control.MouseFilterEnum.Stop;
        square.MouseFilter = Control.MouseFilterEnum.Pass;
        square.Name = $"Square_{i}_{j}";
        square.GuiInput += HandleSquareInput;
        AddChild (square);
      }
    }
  }

  private void HandleSquareInput (InputEvent @event) {
    if (@event is InputEventMouseButton mouseEvent && mouseEvent.Pressed && mouseEvent.ButtonIndex == MouseButton.Left) {
      Vector2 mousePosition = GetViewport ().GetMousePosition ();
      int clickCount = ChessBoard.clickCounter++;
      GD.Print ("MousePOS: " + mousePosition + " Count: " + clickCount);
      // Convert mouse position to board position
      Vector2 boardPosition = new Vector2 ((int) (mousePosition.X / SquareSize), (int) (mousePosition.Y / SquareSize));
      // Call ChessEngine to handle the move
      var chessEngine = GetNode<ChessEngine> ("../ChessEngine");
      chessEngine.HandleSquareClick (boardPosition);
    }
  }

  private void HighlightSquareAtPosition (Vector2 boardPosition) {
    foreach (ColorRect square in GetChildren ().OfType<ColorRect> ()) {
      Vector2 squarePos = GetBoardPositionFromSquare (square);
      if (squarePos == boardPosition) {
        HighlightSquare (square);
        break;
      }
    }
  }

  private Vector2 GetBoardPositionFromSquare (ColorRect square) {
    return new Vector2 (square.GlobalPosition.X / SquareSize, square.GlobalPosition.Y / SquareSize);
  }

  private void HighlightSquare (ColorRect square) {
    ResetSquareHighlights ();
    square.Color = new Color (1f, 1f, 0f);
  }

  private void ResetSquareHighlights () {
    foreach (ColorRect rect in GetChildren ().OfType<ColorRect> ()) {
      if (rect is ColorRect colorRect && colorRect.Name.ToString ().StartsWith ("Square_")) {
        int x = int.Parse (colorRect.Name.ToString ().Split ('_') [1]);
        int y = int.Parse (colorRect.Name.ToString ().Split ('_') [2]);
        colorRect.Color = ((x + y) % 2 == 0) ? lightSquareColor : darkSquareColor;
      }
    }
  }
}