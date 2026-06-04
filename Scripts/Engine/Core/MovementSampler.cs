using System.Collections.Generic;

// Probes a piece's IMove primitives on an empty board to build a
// MovementProfile. The piece is placed at center (3,3) on an empty 8x8
// board; each primitive is asked for moves and attacked squares; offsets
// are recorded with their reach type.
//
// Special primitives that don't naturally fit (dx,dy,type) — castling,
// en passant, promotion, initial double-push — are listed in
// SpecialPrimitives by type name so the Synthesizer can pass them
// through unchanged.
public static class MovementSampler {

	private static readonly HashSet<string> SpecialNames = new () {
		"PromotionMove",
		"EnPassantCaptureMove",
		"EnPassantCapture",
		"CastlingMove",
		"InitialForwardVerticalMove",
	};

	private static readonly HashSet<string> LeapNames = new () {
		"LMove", "LCapture", "TeleportMove", "CompoundLeapMove",
	};

	// Probe a piece definition by instantiating it on a clean board.
	public static MovementProfile SampleDefinition (string pieceId, PieceColor color = PieceColor.White) {
		var center = new Position (3, 3);
		var piece = PieceLibrary.InstantiateRaw (pieceId, color, center);
		var board = new BoardState ();
		board.SetPiece (center, piece);
		return Sample (piece, board, center);
	}

	public static MovementProfile Sample (PieceData piece, BoardState board, Position from) {
		var profile = new MovementProfile ();
		profile.Symmetric = !IsAsymmetric (piece);

		foreach (var primitive in piece.Moves) {
			var typeName = primitive.GetType ().Name;

			if (SpecialNames.Contains (typeName)) {
				if (!profile.SpecialPrimitives.Contains (typeName))
					profile.SpecialPrimitives.Add (typeName);
				continue;
			}

			bool isLeap = LeapNames.Contains (typeName);

			// Quiet moves (where the piece can go to an empty square).
			foreach (var action in primitive.GenerateMoves (board, from)) {
				int dx = action.To.X - from.X;
				int dy = action.To.Y - from.Y;
				profile.AddReach (dx, dy, ReachType.Quiet, isLeap);
			}

			// Attacked squares (capture potential).
			foreach (var sq in primitive.GenerateAttackedSquares (board, from)) {
				int dx = sq.X - from.X;
				int dy = sq.Y - from.Y;
				if (dx == 0 && dy == 0) continue;
				profile.AddReach (dx, dy, ReachType.Capture, isLeap);
			}
		}

		return profile;
	}

	// Heuristic: pieces with ForwardMove / ForwardDiagonalCapture are
	// color-asymmetric. Anything else is symmetric.
	private static bool IsAsymmetric (PieceData piece) {
		foreach (var primitive in piece.Moves) {
			var name = primitive.GetType ().Name;
			if (name == "ForwardMove" || name == "ForwardDiagonalCapture"
				|| name == "InitialForwardVerticalMove") return true;
		}
		return false;
	}
}
