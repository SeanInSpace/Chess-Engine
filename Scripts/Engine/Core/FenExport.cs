using System.Linq;
using System.Text;

// Serializes a BoardState back to a FEN string. Inverse of Fen.Parse.
public static class FenExport {

	public static string ToFen (BoardState board) {
		var sb = new StringBuilder ();

		// Board layout (rank 8 down to rank 1).
		for (int y = board.Height - 1; y >= 0; y--) {
			int empty = 0;
			for (int x = 0; x < board.Width; x++) {
				var piece = board.GetPiece (x, y);
				if (piece == null) {
					empty++;
				} else {
					if (empty > 0) { sb.Append (empty); empty = 0; }
					sb.Append (PieceToFenChar (piece));
				}
			}
			if (empty > 0) sb.Append (empty);
			if (y > 0) sb.Append ('/');
		}

		// Side to move.
		sb.Append (board.SideToMove == PieceColor.White ? " w" : " b");

		// Castling rights.
		sb.Append (' ');
		sb.Append (CastlingRights (board));

		// En passant.
		sb.Append (' ');
		if (board.EnPassantTarget.HasValue) {
			var ep = board.EnPassantTarget.Value;
			sb.Append ((char) ('a' + ep.X));
			sb.Append (ep.Y + 1);
		} else {
			sb.Append ('-');
		}

		// Half-move clock and full move number.
		sb.Append (" 0 ");
		sb.Append (board.FullMoveCount);

		return sb.ToString ();
	}

	private static char PieceToFenChar (PieceData piece) {
		// Look up the definition's FEN char.
		foreach (var def in PieceLibrary.AllDefinitions) {
			if (string.Equals (def.Id, piece.Id, System.StringComparison.OrdinalIgnoreCase)
				&& !string.IsNullOrEmpty (def.FenChar)) {
				char c = def.FenChar[0];
				return piece.Color == PieceColor.White ? char.ToUpper (c) : char.ToLower (c);
			}
		}
		// Fallback: first char of ID.
		char fallback = piece.Id.Length > 0 ? piece.Id[0] : '?';
		return piece.Color == PieceColor.White ? char.ToUpper (fallback) : char.ToLower (fallback);
	}

	private static string CastlingRights (BoardState board) {
		var sb = new StringBuilder ();
		// White kingside (K): king on e1 and rook on h1 both unmoved.
		if (UnmovedAt (board, 4, 0, "royal") && UnmovedAt (board, 7, 0, "castle-partner"))
			sb.Append ('K');
		if (UnmovedAt (board, 4, 0, "royal") && UnmovedAt (board, 0, 0, "castle-partner"))
			sb.Append ('Q');
		if (UnmovedAt (board, 4, 7, "royal") && UnmovedAt (board, 7, 7, "castle-partner"))
			sb.Append ('k');
		if (UnmovedAt (board, 4, 7, "royal") && UnmovedAt (board, 0, 7, "castle-partner"))
			sb.Append ('q');
		return sb.Length > 0 ? sb.ToString () : "-";
	}

	private static bool UnmovedAt (BoardState board, int x, int y, string tag) {
		var piece = board.GetPiece (x, y);
		return piece != null && !piece.HasMoved && piece.HasTag (tag);
	}
}
