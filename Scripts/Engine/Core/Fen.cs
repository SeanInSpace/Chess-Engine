using System;

// Forsyth-Edwards Notation parser. Produces a fully-populated BoardState.
//
// Full FEN: "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"
//            board          side castling  ep  half full
//
// Fields 3-6 are optional; if omitted, defaults apply (all castling rights,
// no EP target, zero clocks).
public static class Fen {
	public static BoardState Parse (string fen) {
		if (string.IsNullOrWhiteSpace (fen))
			throw new ArgumentException ("FEN string is empty.", nameof (fen));

		var parts = fen.Split (' ');
		var boardPart = parts[0];

		var board = new BoardState (8, 8);
		int row = 7;
		int col = 0;

		foreach (char c in boardPart) {
			if (char.IsDigit (c)) {
				col += (int) char.GetNumericValue (c);
			} else if (c == '/') {
				row--;
				col = 0;
			} else {
				var piece = PieceLibrary.InstantiateFromFenChar (c, new Position (col, row));
				if (piece != null) board.SetPiece (piece.Position, piece);
				col++;
			}
		}

		// Side to move.
		if (parts.Length > 1) {
			board.SideToMove = parts[1] == "w" ? PieceColor.White : PieceColor.Black;
		}

		// Castling availability.
		if (parts.Length > 2) {
			ApplyCastlingRights (board, parts[2]);
		}

		// En-passant target square.
		if (parts.Length > 3 && parts[3] != "-") {
			board.EnPassantTarget = ParseSquare (parts[3]);
		}

		return board;
	}

	// Mark pieces that have lost castling rights as "moved" so the
	// CastlingMove primitive's requireNeitherMoved check rejects them.
	// Pieces start with MoveCount=0 (unmoved); we increment the ones
	// whose rights are absent in the FEN.
	private static void ApplyCastlingRights (BoardState board, string castling) {
		if (castling == "-") castling = "";

		// Standard positions: white king e1 (4,0), rooks a1 (0,0) / h1 (7,0)
		//                     black king e8 (4,7), rooks a8 (0,7) / h8 (7,7)
		if (!castling.Contains ('K')) MarkMoved (board, 7, 0);
		if (!castling.Contains ('Q')) MarkMoved (board, 0, 0);
		if (!castling.Contains ('k')) MarkMoved (board, 7, 7);
		if (!castling.Contains ('q')) MarkMoved (board, 0, 7);

		// If BOTH rights for a side are absent, the king has also moved.
		if (!castling.Contains ('K') && !castling.Contains ('Q'))
			MarkMoved (board, 4, 0);
		if (!castling.Contains ('k') && !castling.Contains ('q'))
			MarkMoved (board, 4, 7);
	}

	private static void MarkMoved (BoardState board, int x, int y) {
		var piece = board.GetPiece (x, y);
		if (piece != null && !piece.HasMoved) piece.IncrementMoveCount ();
	}

	private static Position ParseSquare (string sq) {
		if (sq.Length < 2) return new Position (0, 0);
		int file = sq[0] - 'a';       // a=0 … h=7
		int rank = sq[1] - '1';       // 1=0 … 8=7
		return new Position (file, rank);
	}
}
