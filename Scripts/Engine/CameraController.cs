using System;
using Godot; // Added for Exception handling if needed

public partial class CameraController : Camera2D {
  // Export a NodePath so you can link this to your ChessBoard node in the editor
  [Export] public NodePath ChessBoardNodePath { get; set; }

  // Remove the old hardcoded constants
  // private const int BoardSize = 8;
  // private const float SquareSize = 34.0f;

  private ChessBoard chessBoard; // Reference to the actual ChessBoard node
  private float targetZoom = 1.0f; // Start with a default zoom
  private Vector2 dragOrigin;

  public override void _Ready () {
    // Get the ChessBoard node using the exported NodePath
    if (ChessBoardNodePath != null && !ChessBoardNodePath.IsEmpty) {
      chessBoard = GetNode<ChessBoard> (ChessBoardNodePath);
    }

    // Check if the ChessBoard node was successfully obtained
    if (chessBoard == null) {
      GD.PrintErr ($"CameraController: ChessBoard node not found or not assigned at path: {ChessBoardNodePath}. Camera cannot be initialized properly.");
      // Optionally disable processing or set default values if ChessBoard is missing
      SetProcess (false); // Stop _Process and _Input if board isn't found
      SetPhysicsProcess (false);
      return;
    }

    // Initialize camera based on the actual ChessBoard dimensions
    UpdateZoom ();
    CenterCamera ();
    // FlipCameraView(); // Keep commented unless needed
  }

  /// <summary>
  /// Calculates and applies zoom to fit the board within the viewport.
  /// </summary>
  private void UpdateZoom () {
    // Ensure chessBoard reference is valid
    if (chessBoard == null) return;

    Vector2 screenSize = GetViewportRect ().Size; // Use GetViewportRect().Size for Camera2D viewport

    // Get actual dimensions and size from the ChessBoard node
    float boardPixelWidth = chessBoard.BoardWidth * chessBoard.SquarePixelSize;
    float boardPixelHeight = chessBoard.BoardHeight * chessBoard.SquarePixelSize;

    // Prevent division by zero if board size is invalid
    if (boardPixelWidth <= 0 || boardPixelHeight <= 0) {
      GD.PrintErr ("CameraController: Invalid board dimensions from ChessBoard node.");
      return;
    }

    // Calculate zoom needed to fit width and height
    float zoomX = screenSize.X / boardPixelWidth;
    float zoomY = screenSize.Y / boardPixelHeight;

    // Use the smaller zoom factor to ensure the entire board fits
    targetZoom = Mathf.Min (zoomX, zoomY);

    // Apply a small padding/margin by slightly reducing the zoom
    targetZoom *= 0.95f; // Zoom out slightly (95%) so the board isn't touching the edges

    // Apply the calculated zoom
    // Note: Camera2D Zoom property is inverse (smaller value = zoomed in)
    // So we need to calculate the scale factor based on the desired fit.
    // Let's rethink this. If we want the board to fit, the camera's view size
    // should match the board size at Zoom=(1,1). We adjust Zoom to make it fit.
    // If targetZoom = 0.5, it means the screen is half the size of the board,
    // so camera zoom should be (2,2) ? No, Camera2D zoom is different.
    // Zoom=(1,1) means 1 world pixel is 1 screen pixel.
    // Zoom=(2,2) means 1 world pixel is 2 screen pixels (Zoomed In).
    // Zoom=(0.5, 0.5) means 1 world pixel is 0.5 screen pixels (Zoomed Out).

    // Let's re-evaluate UpdateZoom logic for Camera2D:
    // We want the camera's effective view size to encompass the board + padding.
    // Effective view size = ViewportSize / Zoom
    // We want Effective view size >= boardPixelSize
    // ViewportSize / Zoom >= boardPixelSize
    // Zoom <= ViewportSize / boardPixelSize

    // So, the original calculation was correct for the zoom *value*.
    if (targetZoom <= 0) targetZoom = 0.1f; // Prevent zoom from being zero or negative

    Zoom = new Vector2 (targetZoom, targetZoom);
    GD.Print ($"CameraController: Updated zoom to {Zoom} based on screen {screenSize} and board ({boardPixelWidth}x{boardPixelHeight})");
  }

  /// <summary>
  /// Centers the camera view on the middle of the chessboard.
  /// </summary>
  private void CenterCamera () {
    // Ensure chessBoard reference is valid
    if (chessBoard == null) return;

    // Get actual dimensions and size from the ChessBoard node
    float boardPixelWidth = chessBoard.BoardWidth * chessBoard.SquarePixelSize;
    float boardPixelHeight = chessBoard.BoardHeight * chessBoard.SquarePixelSize;

    // Set the camera's global position to the center of the board
    // Assuming the ChessBoard node itself is positioned at (0,0) or its top-left corner is the reference
    GlobalPosition = new Vector2 (boardPixelWidth / 2.0f, boardPixelHeight / 2.0f);
    GD.Print ($"CameraController: Centered camera at {GlobalPosition}");
  }

  // --- Zoom Controls --- (Consider smoothing/limits)
  private void IncreaseZoom () {
    // Zooming in means *increasing* the Zoom value for Camera2D
    targetZoom *= 1.2f; // Increase zoom by 20%
    // Add limits if desired: targetZoom = Mathf.Min(targetZoom, MAX_ZOOM_VALUE);
    Zoom = new Vector2 (targetZoom, targetZoom);
    // GD.Print ($"CameraController: Increased zoom to {Zoom}");
  }
  private void DecreaseZoom () {
    // Zooming out means *decreasing* the Zoom value for Camera2D
    targetZoom /= 1.2f; // Decrease zoom by ~17% (inverse of 1.2)
    // Add limits if desired: targetZoom = Mathf.Max(targetZoom, MIN_ZOOM_VALUE);
    if (targetZoom <= 0.01f) targetZoom = 0.01f; // Prevent extreme zoom out
    Zoom = new Vector2 (targetZoom, targetZoom);
    // GD.Print ($"CameraController: Decreased zoom to {Zoom}");
  }

  // --- Camera Flip --- (Use with caution, can be disorienting)
  private void FlipCameraView () {
    // This flips the view vertically. Might need adjustments depending on desired effect.
    // It might be better to rotate the Camera node by 180 degrees or
    // apply a negative Y scale to the parent node containing the board if you want to flip the board itself.
    Zoom = new Vector2 (Zoom.X, -Zoom.Y); // Invert Y zoom
    GD.Print ($"CameraController: Flipped camera view (Y Zoom: {Zoom.Y})");
  }

  public override void _Input (InputEvent @event) {
    // Ensure chessBoard is available before processing input
    if (chessBoard == null) return;

    // --- Action Inputs ---
    if (@event.IsActionPressed ("center_camera")) // Use snake_case for action names (Godot standard)
    {
      CenterCamera ();
      UpdateZoom (); // Recalculate zoom after centering maybe? Or just center.
    }
    if (@event.IsActionPressed ("flip_camera")) // Use snake_case
    {
      FlipCameraView ();
    }
    if (@event.IsActionPressed ("zoom_in")) // Use snake_case and descriptive names
    {
      IncreaseZoom ();
    }
    if (@event.IsActionPressed ("zoom_out")) // Use snake_case and descriptive names
    {
      DecreaseZoom ();
    }

    // --- Mouse Drag Panning --- (Optional)
    // Middle mouse button is often used for panning
    if (@event is InputEventMouseButton mouseButtonEvent) {
      if (mouseButtonEvent.ButtonIndex == MouseButton.Middle && mouseButtonEvent.Pressed) {
        dragOrigin = GetGlobalMousePosition ();
      }
    }

    if (@event is InputEventMouseMotion motionEvent && Input.IsMouseButtonPressed (MouseButton.Middle)) {
      // Calculate difference in world coordinates (affected by zoom)
      Vector2 difference = dragOrigin - GetGlobalMousePosition ();
      // Move the camera's position
      GlobalPosition += difference;
      // Note: dragOrigin doesn't need updating here because the difference calculation handles it.
    }

    // --- Mouse Wheel Zoom --- (Common alternative/addition to button zoom)
    if (@event is InputEventMouseButton wheelEvent) {
      if (wheelEvent.ButtonIndex == MouseButton.WheelUp && wheelEvent.Pressed) {
        IncreaseZoom ();
      } else if (wheelEvent.ButtonIndex == MouseButton.WheelDown && wheelEvent.Pressed) {
        DecreaseZoom ();
      }
    }
  }
}