extends Area2D

# Signal emitted when this specific tile is clicked.
# The parent node will listen to this.
signal tile_clicked(tile_position)

# Optional: Textures for different states if not purely relying on animation
# Export variables allow you to set these in the Godot editor's Inspector
@export var normal_texture : Texture2D
@export var selected_texture : Texture2D # Assign if you want texture change on select

# Internal state
var is_currently_selected: bool = false
var grid_position: Vector2i = Vector2i.ZERO # Store the tile's position in the grid

# Node references (set in _ready)
@onready var sprite: Sprite2D = $Sprite2D
@onready var animation_player: AnimationPlayer = $AnimationPlayer
@onready var collision_shape: CollisionShape2D = $CollisionShape2D
func _ready():
	# Ensure input signals are processed
	input_pickable = true
	# Connect the input_event signal from this Area2D to our handler function
	input_event.connect(_on_input_event)

	# Optional: Set initial texture
	if normal_texture:
		sprite.texture = normal_texture
func _on_input_event(viewport: Viewport, event: InputEvent, shape_idx: int):
	# Check if it's a left mouse button click that was just pressed
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and event.pressed:
		# Emit the signal, passing this tile's grid position
		# The parent (Board/GridManager) will receive this.
		tile_clicked.emit(grid_position)
		# Accept the event so it doesn't propagate further if needed
		get_viewport().set_input_as_handled()
