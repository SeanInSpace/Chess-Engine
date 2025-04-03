using System;
using Godot;

/// <summary>
/// Represents a single square on the chessboard.
/// Handles visual appearance (normal, hover, selected, possible move)
/// and emits signals for user interactions (click, hover, right-click).
/// </summary>
public partial class SquareTile : Area2D {
  #region Signals
  /// <summary>
  /// Emitted when the tile is left-clicked.
  /// </summary>
  [Signal] public delegate void TileClickedEventHandler (Vector2I gridPosition);

  /// <summary>
  /// Emitted when the mouse cursor enters the tile's area.
  /// </summary>
  [Signal] public delegate void TileHoveredEventHandler (Vector2I gridPosition);

  /// <summary>
  /// Emitted when the mouse cursor exits the tile's area.
  /// </summary>
  [Signal] public delegate void TileUnhoveredEventHandler (Vector2I gridPosition);

  /// <summary>
  /// Emitted when the tile is right-clicked.
  /// </summary>
  [Signal] public delegate void TileRightClickedEventHandler (Vector2I gridPosition);
  #endregion

  #region Exported Variables (Configurable in Godot Editor)
  [ExportGroup ("Textures")]
  [Export] public Texture2D NormalTextureLight { get; set; }

  [Export] public Texture2D NormalTextureDark { get; set; }

  // Optional: Assign specific textures/colors for highlights in the editor,
  // or rely purely on Modulate/AnimationPlayer.
  [ExportGroup ("Highlight Appearance (Optional)")]
  [Export] public Texture2D SelectHighlightTexture { get; set; }

  [Export] public Texture2D PossibleMoveHighlightTexture { get; set; }

  [Export] public Texture2D HoverHighlightTexture { get; set; }

  [Export] public Color SelectModulateColor { get; set; } = new Color (0.7f, 1.0f, 0.7f, 0.8f); // Semi-transparent green
  [Export] public Color PossibleMoveModulateColor { get; set; } = new Color (1.0f, 1.0f, 0.7f, 0.8f); // Semi-transparent yellow
  [Export] public Color HoverModulateColor { get; set; } = new Color (0.8f, 0.8f, 1.0f, 0.6f); // Semi-transparent blue
  #endregion

  #region Private State Variables
  private Vector2I gridPosition;
  private bool isLightSquare;
  private bool isHovered = false;
  private bool isSelected = false;
  private bool isPossibleMoveTarget = false;
  // Future: Add tileType string if more than light/dark needed (e.g., "obstacle")
  #endregion

  #region Node References (Cached in _Ready)
  private Sprite2D mainSprite;
  private Sprite2D highlightSprite; // Used for overlay highlights
  private AnimationPlayer animationPlayer;
  private CollisionShape2D collisionShape;
  private Label debugLabel; // Optional: For debugging
  #endregion

  public override void _Ready () {
    // --- Add this block for debugging ---
    GD.Print ($"--- Children of {Name} ({this.GetType().Name}) ---");
    foreach (Node child in GetChildren ()) {
      GD.Print ($"- Child Name: '{child.Name}' Type: {child.GetType().Name}");
    }
    GD.Print ("---------------------------------------");
    // --- End of debug block ---

    // --- Get Node References ---
    // Use GetNodeOrNull to avoid errors if optional nodes aren't present
    mainSprite = GetNode<Sprite2D> ("MainSprite"); // Ensure this name matches a printed child name above!
    highlightSprite = GetNodeOrNull<Sprite2D> ("HighlightSprite");
    animationPlayer = GetNodeOrNull<AnimationPlayer> ("AnimationPlayer");
    collisionShape = GetNode<CollisionShape2D> ("CollisionShape2D");
    debugLabel = GetNodeOrNull<Label> ("DebugLabel");

    // Check if mainSprite was found *after* trying to get it
    if (mainSprite == null) {
      // This error will now print *after* you've seen the list of children
      GD.PrintErr ($"SquareTile ({Name}): Failed to find child node named 'MainSprite'. Check scene tree and script node path.");
      // Optionally return early if mainSprite is essential
      // return;
    }
    if (collisionShape == null) {
      GD.PrintErr ($"SquareTile ({Name}) is missing required child node 'CollisionShape2D'.");
      return;
    }

    // --- Connect Signals for Input ---
    MouseEntered += OnMouseEntered;
    MouseExited += OnMouseExited;
    InputEvent += OnInputEvent;
    InputPickable = true;

    // --- Initial Setup ---
    UpdateAppearance ();
  }

  // --- Input Event Handling ---

  private void OnMouseEntered () {
    isHovered = true;
    EmitSignal (SignalName.TileHovered, gridPosition);
    UpdateAppearance (); // Update visual state based on hover
    PlayAnimation ("hover_on"); // Optional: Play hover animation
  }

  private void OnMouseExited () {
    isHovered = false;
    EmitSignal (SignalName.TileUnhovered, gridPosition);
    UpdateAppearance (); // Update visual state
    PlayAnimation ("hover_off"); // Optional: Play hover animation
  }

  /// <summary>
  /// Handles mouse button presses within the tile's collision shape.
  /// </summary>
  private void OnInputEvent (Node viewport, InputEvent @event, long shapeIdx) {
    if (@event is InputEventMouseButton mouseButtonEvent && mouseButtonEvent.Pressed) {
      if (mouseButtonEvent.ButtonIndex == MouseButton.Left) {
        EmitSignal (SignalName.TileClicked, gridPosition);
        PlayAnimation ("click"); // Optional: Play click feedback animation
        GetViewport ().SetInputAsHandled (); // Prevent event from propagating further
      } else if (mouseButtonEvent.ButtonIndex == MouseButton.Right) {
        EmitSignal (SignalName.TileRightClicked, gridPosition);
        GetViewport ().SetInputAsHandled ();
      }
    }
  }

  // --- Public Methods (Called by ChessBoard) ---

  /// <summary>
  /// Sets the grid coordinates for this tile and updates its name/debug label.
  /// </summary>
  public void SetGridPosition (Vector2I pos) {
    gridPosition = pos;
    Name = $"Tile_{pos.X}_{pos.Y}"; // Useful for debugging in the scene tree
    if (debugLabel != null) {
      debugLabel.Text = $"{pos.X},{pos.Y}";
      debugLabel.Visible = true; // Make visible if debugging
    }
  }

  /// <summary>
  /// Configures the tile as light or dark and sets its base texture.
  /// </summary>
  public void SetTileType (bool isLight) {
    isLightSquare = isLight;
    if (mainSprite != null) {
      mainSprite.Texture = isLight ? NormalTextureLight : NormalTextureDark;
    } else {
      GD.PrintErr ($"SquareTile ({Name}): MainSprite is null, cannot set texture.");
    }
    UpdateAppearance (); // Ensure appearance reflects the new base texture
  }

  /// <summary>
  /// Visually marks this tile as selected.
  /// </summary>
  public void Select () {
    if (!isSelected) {
      isSelected = true;
      isPossibleMoveTarget = false; // Selection takes priority over possible move highlight
      UpdateAppearance ();
      PlayAnimation ("select");
      ZIndex = 10; // Render above other tiles/highlights
    }
  }

  /// <summary>
  /// Removes the visual selection marker from this tile.
  /// </summary>
  public void Deselect () {
    if (isSelected) {
      isSelected = false;
      UpdateAppearance ();
      PlayAnimation ("deselect");
      ZIndex = 0; // Reset render order
    }
  }

  /// <summary>
  /// Visually marks (or unmarks) this tile as a possible move target.
  /// </summary>
  public void SetPossibleMoveTarget (bool isTarget) {
    if (isPossibleMoveTarget != isTarget) {
      isPossibleMoveTarget = isTarget;
      // Only update appearance if not currently selected (selection overrides)
      if (!isSelected) {
        UpdateAppearance ();
        PlayAnimation (isTarget ? "possible_move_on" : "possible_move_off");
        ZIndex = isTarget ? 5 : 0; // Render possible moves above normal tiles but below selected
      }
    }
  }

  // --- Internal Visual Logic ---

  /// <summary>
  /// Updates the tile's visual appearance based on its current state
  /// (hovered, selected, possible move). Uses modulation or highlight sprite.
  /// </summary>
  private void UpdateAppearance () {
    if (mainSprite == null) return; // Safety check

    // --- Option 1: Using Modulate on the Main Sprite ---
    // Color currentModulate = Colors.White; // Default: No tint
    // if (isSelected) {
    //     currentModulate = SelectModulateColor;
    // } else if (isPossibleMoveTarget) {
    //     currentModulate = PossibleMoveModulateColor;
    // } else if (isHovered) {
    //     currentModulate = HoverModulateColor;
    // }
    // mainSprite.Modulate = currentModulate;

    // --- Option 2: Using a Separate Highlight Sprite (Recommended for flexibility) ---
    if (highlightSprite != null) {
      highlightSprite.Visible = true; // Assume visible unless turned off
      if (isSelected) {
        highlightSprite.Texture = SelectHighlightTexture; // Assign specific texture if available
        highlightSprite.Modulate = SelectModulateColor; // Use color if texture not set
      } else if (isPossibleMoveTarget) {
        highlightSprite.Texture = PossibleMoveHighlightTexture;
        highlightSprite.Modulate = PossibleMoveModulateColor;
      } else if (isHovered) {
        highlightSprite.Texture = HoverHighlightTexture;
        highlightSprite.Modulate = HoverModulateColor;
      } else {
        highlightSprite.Visible = false; // Hide highlight if no state applies
      }

      // Ensure texture takes precedence if assigned
      if (highlightSprite.Texture != null) {
        highlightSprite.Modulate = Colors.White; // Don't tint if texture provides visuals
      }
    } else // Fallback to modulating main sprite if highlight sprite doesn't exist
    {
      Color currentModulate = Colors.White;
      if (isSelected) currentModulate = SelectModulateColor;
      else if (isPossibleMoveTarget) currentModulate = PossibleMoveModulateColor;
      else if (isHovered) currentModulate = HoverModulateColor;
      mainSprite.Modulate = currentModulate;
    }

    // Ensure base texture is set if it wasn't previously
    if (mainSprite.Texture == null) {
      mainSprite.Texture = isLightSquare ? NormalTextureLight : NormalTextureDark;
    }
  }

  /// <summary>
  /// Plays an animation from the AnimationPlayer if it exists.
  /// </summary>
  private void PlayAnimation (string animName) {
    // Don't play if currently selected and trying to play a lower-priority animation
    if (isSelected && (animName.StartsWith ("hover") || animName.StartsWith ("possible"))) {
      return;
    }
    // Don't play hover if it's a possible move target
    if (isPossibleMoveTarget && animName.StartsWith ("hover")) {
      return;
    }

    if (animationPlayer != null && !string.IsNullOrEmpty (animName) && animationPlayer.HasAnimation (animName)) {
      animationPlayer.Play (animName);
    }
    // No else needed - UpdateAppearance handles the static visual state
  }

  /// <summary>
  /// Resizes the visual elements and collision shape of the tile.
  /// </summary>
  /// <param name="pixelSize">The desired size in pixels (width and height).</param>
  public void SetSize (Vector2 pixelSize) {
    // Resize the main sprite
    if (mainSprite != null) {
      // Assuming the texture itself is square, scaling might distort if not.
      // Alternatively, if using sprites designed for the size, just ensure they are centered.
      // For resizing via code, adjusting scale based on texture size might be needed,
      // but setting the size directly on CollisionShape is crucial.
      // Let's assume the sprites might scale okay or are designed for a base size.
      // If distortion occurs, you might need to adjust sprite scale instead,
      // e.g., mainSprite.Scale = pixelSize / mainSprite.Texture.GetSize();
    }

    // Resize the highlight sprite (if used)
    if (highlightSprite != null) {
      // Similar scaling considerations as mainSprite
    }

    // Resize the collision shape - THIS IS IMPORTANT for input detection
    if (collisionShape != null && collisionShape.Shape is RectangleShape2D rectShape) {
      // Godot 4.x uses Size property directly on RectangleShape2D
      rectShape.Size = pixelSize;
      // For Godot 3.x, it was extents (half-size): rectShape.Extents = pixelSize / 2f;

      // Center the collision shape if needed (usually origin is center for RectangleShape2D)
      // No position change needed if the shape's origin aligns with the Area2D's origin.
    } else if (collisionShape != null) {
      GD.PrintErr ($"SquareTile ({Name}): CollisionShape is not a RectangleShape2D, cannot resize.");
    }
  }
}