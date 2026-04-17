using Godot;

// Pure presentation node. Renders a single PieceData as a sprite. The view
// holds no rules and no authoritative state — BoardState owns the truth and
// ChessEngine drives the view.
public partial class PieceView : Sprite2D {
	public PieceData Data { get; private set; }

	public void Bind (PieceData data) {
		Data = data;
		// Convention: sprite path is {Color}{Id}.png. Built-in piece IDs
		// match the existing asset filenames; custom user pieces are
		// expected to follow the same convention (Phase 8 will let the
		// PieceCreation tool override per piece).
		Texture = ResourceLoader.Load<Texture2D> ($"res://Assets/Pieces/ChessPieces/{data.Color}{data.Id}.png");
	}
}
