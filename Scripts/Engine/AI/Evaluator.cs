using System;
using System.Linq;

// Evaluates a board position in centipawns from a given side's perspective.
// Positive = the evaluated side is winning.
//
// Works with any piece type — reads piece.Value (auto-estimated or declared)
// for material, uses generic positional heuristics for everything else.
public static class Evaluator {

	public static int Evaluate (BoardState board, PieceColor side) {
		var opponent = Rules.Opponent (side);

		// Variant-specific inversion: in Antichess, less material = better.
		bool invertMaterial = Rules.Variant != null && Rules.Variant.Id == "Antichess";

		int material = MaterialScore (board, side, opponent);
		if (invertMaterial) material = -material;

		int positional = PositionalScore (board, side, opponent);

		return material + positional;
	}

	private static int MaterialScore (BoardState board, PieceColor side, PieceColor opponent) {
		int score = 0;
		foreach (var piece in board.AllPieces ()) {
			if (piece.Color == side)
				score += piece.Value;
			else if (piece.Color == opponent)
				score -= piece.Value;
		}
		return score;
	}

	private static int PositionalScore (BoardState board, PieceColor side, PieceColor opponent) {
		int score = 0;

		foreach (var piece in board.AllPieces ()) {
			int sign = piece.Color == side ? 1 : -1;

			// Center proximity bonus (generic — works for any piece).
			score += sign * CenterBonus (piece.Position, board);

			// Advancement bonus for non-royal pieces.
			if (!piece.HasTag ("royal"))
				score += sign * AdvancementBonus (piece.Position, piece.Color, board);

			// King safety penalty for royal pieces.
			if (piece.HasTag ("royal"))
				score += sign * KingSafety (board, piece);
		}

		// Variant-specific positional bonuses.
		score += VariantBonus (board, side, opponent);

		return score;
	}

	private static int CenterBonus (Position pos, BoardState board) {
		float cx = (board.Width - 1) / 2f;
		float cy = (board.Height - 1) / 2f;
		float dist = Math.Abs (pos.X - cx) + Math.Abs (pos.Y - cy);
		float maxDist = cx + cy;
		// 0-8 bonus: closer to center = higher.
		return (int) (8 * (1 - dist / maxDist));
	}

	private static int AdvancementBonus (Position pos, PieceColor color, BoardState board) {
		float progress = color == PieceColor.White
			? (float) pos.Y / (board.Height - 1)
			: (float) (board.Height - 1 - pos.Y) / (board.Height - 1);
		return (int) (5 * progress);
	}

	private static int KingSafety (BoardState board, PieceData king) {
		var enemy = Rules.Opponent (king.Color);
		int threats = 0;

		for (int dx = -1; dx <= 1; dx++) {
			for (int dy = -1; dy <= 1; dy++) {
				var adj = king.Position.Offset (dx, dy);
				if (board.InBounds (adj) && Rules.IsSquareAttackedBy (board, adj, enemy))
					threats++;
			}
		}

		return -threats * 5;
	}

	private static int VariantBonus (BoardState board, PieceColor side, PieceColor opponent) {
		if (Rules.Variant == null) return 0;

		switch (Rules.Variant.Id) {
			case "KingOfTheHill":
				return KothBonus (board, side) - KothBonus (board, opponent);
			case "RacingKings":
				return RacingBonus (board, side) - RacingBonus (board, opponent);
			default:
				return 0;
		}
	}

	private static int KothBonus (BoardState board, PieceColor side) {
		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side || !piece.HasTag ("royal")) continue;
			int x = piece.Position.X, y = piece.Position.Y;
			if ((x == 3 || x == 4) && (y == 3 || y == 4))
				return 500;
			float cx = 3.5f, cy = 3.5f;
			float dist = Math.Abs (x - cx) + Math.Abs (y - cy);
			return (int) (50 / (1 + dist));
		}
		return 0;
	}

	private static int RacingBonus (BoardState board, PieceColor side) {
		foreach (var piece in board.AllPieces ()) {
			if (piece.Color != side || !piece.HasTag ("royal")) continue;
			int rank = piece.Position.Y;
			return rank * 30;
		}
		return 0;
	}
}
