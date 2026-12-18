using System.Collections.Generic;

// Pure-logic board representation. No Godot dependencies so it can be
// cloned cheaply for check / checkmate analysis and unit-tested headlessly.
public class BoardState {
	public int Width { get; }
	public int Height { get; }
	public PieceColor SideToMove { get; set; }

	// Set by DoublePawnPushAction to the square behind a pawn that just
	// double-jumped. Cleared to null by every other action's Apply (via
	// the MoveAction base class). Valid for exactly one ply.
	public Position? EnPassantTarget { get; set; }

	// Variant-specific state bag. Each variant reads/writes its own keys
	// (e.g., "CheckCount_White", "Reserve_Black", "DuckPosition").
	// Standard chess never touches this — zero cost when unused.
	public Dictionary<string, object> Extensions { get; } = new ();

	// Incremented after Black's move. Used by Chaos Chess to time drawback triggers.
	public int FullMoveCount { get; set; } = 1;

	// Chronological log of every captured piece. Resurrection effects pop
	// from this list; the original capture's Undo pushes back. Each entry
	// is added by RemoveEffect.Apply and popped by RemoveEffect.Undo.
	public List<CapturedPieceRecord> Graveyard { get; } = new ();

	// Per-piece "uses remaining" counter for abilities like
	// once-per-game teleport. Keyed by (piece, abilityId).
	public Dictionary<(PieceData piece, string key), int> AbilityCharges { get; } = new ();

	// Chronological list of all applied actions. Conditional abilities
	// (e.g. "if you captured last turn") read this. ChessEngine appends
	// after each real game move; AI search does NOT touch this list.
	public List<MoveAction> History { get; } = new ();

	private readonly PieceData[,] grid;

	public BoardState (int width = 8, int height = 8) {
		Width = width;
		Height = height;
		grid = new PieceData[width, height];
		SideToMove = PieceColor.White;
	}

	public bool InBounds (Position p) =>
		p.X >= 0 && p.X < Width && p.Y >= 0 && p.Y < Height;

	public bool InBounds (int x, int y) =>
		x >= 0 && x < Width && y >= 0 && y < Height;

	public PieceData GetPiece (Position p) => InBounds (p) ? grid[p.X, p.Y] : null;
	public PieceData GetPiece (int x, int y) => InBounds (x, y) ? grid[x, y] : null;

	// Places a piece on the board and keeps the piece's own Position field
	// in sync. Pass null to clear a square.
	public void SetPiece (Position p, PieceData piece) {
		if (!InBounds (p)) return;
		grid[p.X, p.Y] = piece;
		if (piece != null) piece.Position = p;
	}

	public void SwitchSide () {
		SideToMove = SideToMove == PieceColor.White ? PieceColor.Black : PieceColor.White;
	}

	public IEnumerable<PieceData> AllPieces () {
		for (int x = 0; x < Width; x++) {
			for (int y = 0; y < Height; y++) {
				if (grid[x, y] != null) yield return grid[x, y];
			}
		}
	}
}
