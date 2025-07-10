using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

public partial class ChessEngine : Node2D {
    #region Dependencies & State
    private Bitboard bitboard;
    private int boardWidth;
    private int boardHeight;
    private ChessPiece[][] board; // Logical board state: board[y][x]
    private PlayerColor currentPlayer;
    private ChessBoard chessBoard; // Reference to the visual board node
    #endregion

    #region Configuration
    private string startingFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    private const float PieceScale = 0.24f;
    #endregion

    #region UI & Debug
    private DebugMovePieces debugMovePieces;
    private ToggleWhiteAI toggleWhiteAI;
    private ToggleBlackAI toggleBlackAI;
    private Label currentPlayerLabel;
    #endregion

    #region AI
    private ChessAI whiteAI;
    private ChessAI blackAI;
    private bool isAIThinking = false;
    private bool aiMovedThisTurn = false;

    public override void _Process (double delta) {
        if (chessBoard == null || isAIThinking) return;

        bool isWhiteAITurn = currentPlayer == PlayerColor.White && whiteAI != null && (toggleWhiteAI?.IsToggled ?? false);
        bool isBlackAITurn = currentPlayer == PlayerColor.Black && blackAI != null && (toggleBlackAI?.IsToggled ?? false);

        if (isWhiteAITurn || isBlackAITurn) {
            if (!aiMovedThisTurn) {
                isAIThinking = true;
                aiMovedThisTurn = true;
                MoveAI ();
            }
        }
    }

    private async void MoveAI () {
        Move bestMove = null;
        ChessAI currentAI = (currentPlayer == PlayerColor.White) ? whiteAI : blackAI;

        if (currentAI != null) {
            bestMove = await Task.Run (() => currentAI.GetBestMove ());
        }

        isAIThinking = false;

        if (bestMove != null && IsValidBoardPosition ((int) bestMove.From.X, (int) bestMove.From.Y) && IsValidBoardPosition ((int) bestMove.To.X, (int) bestMove.To.Y)) {
            bool success = RequestMove ((int) bestMove.From.X, (int) bestMove.From.Y, (int) bestMove.To.X, (int) bestMove.To.Y);
            if (!success) {
                GD.PrintErr ($"ChessEngine: AI generated move {bestMove.From} to {bestMove.To} was rejected!");
            }
        } else if (bestMove == null) {
            // Game end is handled elsewhere
        } else {
            GD.PrintErr ($"ChessEngine: AI returned an invalid move: From {bestMove.From} To {bestMove.To}");
        }
    }

    /// <summary>
    /// Makes a move on the logical board state for AI simulation.
    /// Uses captured piece info from the passed Move object.
    /// </summary>
    public void MakeMove (Move move) {
        int fromX = (int) move.From.X;
        int fromY = (int) move.From.Y;
        int toX = (int) move.To.X;
        int toY = (int) move.To.Y;

        ChessPiece movingPiece = GetPiece (fromX, fromY);
        ChessPiece capturedPiece = move.CapturedPiece;

        if (movingPiece == null) {
            GD.PrintErr ($"MakeMove(Sim) Error: No piece found at {fromX},{fromY} for move {move.From}->{move.To}");
            return;
        }

        // Update Bitboard
        bitboard.ClearPosition (fromX, fromY, movingPiece.GetColor ());
        if (capturedPiece != null) bitboard.ClearPosition (toX, toY, capturedPiece.GetColor ());
        bitboard.SetPiece (toX, toY, movingPiece.GetPieceType (), movingPiece.GetColor ());

        // Update Board Array
        board[toY][toX] = movingPiece;
        board[fromY][fromX] = null;

        // Update Piece Internal State (Logical Position Only)
        movingPiece.UpdatePosition (new Vector2I (toX, toY));
    }

    // Updated UndoMove with simplified bitboard restoration
    public void UndoMove () {
        if (moveHistory.Count == 0) return;

        Move lastMove = moveHistory.Pop ();
        int fromX = (int) lastMove.From.X;
        int fromY = (int) lastMove.From.Y;
        int toX = (int) lastMove.To.X;
        int toY = (int) lastMove.To.Y;

        ChessPiece movingPiece = GetPiece (toX, toY);
        ChessPiece capturedPiece = lastMove.CapturedPiece;

        string capturedStr = capturedPiece == null ? "null" : capturedPiece.GetPieceType ().ToString ();
        GD.Print ($"UndoMove: Restoring {movingPiece?.GetPieceType()} to {fromX},{fromY}. Restoring {capturedStr} to {toX},{toY}");

        if (movingPiece == null) {
            GD.PrintErr ($"UndoMove CRITICAL ERROR: State inconsistency. No piece found at destination {toX},{toY} to undo. Move was {fromX},{fromY} -> {toX},{toY}");
            //GD.Print (VisualizeBitboard (bitboard));
            return;
        }

        // Reverse Board Array Update
        board[fromY][fromX] = movingPiece;
        board[toY][toX] = capturedPiece;

        // Reverse Bitboard Update
        bitboard.ClearPosition (toX, toY, movingPiece.GetColor ());
        bitboard.SetPiece (fromX, fromY, movingPiece.GetPieceType (), movingPiece.GetColor ());
        if (capturedPiece != null) {
            bitboard.SetPiece (toX, toY, capturedPiece.GetPieceType (), capturedPiece.GetColor ());
        }

        // Reverse Piece Internal State
        movingPiece.UpdatePosition (new Vector2I (fromX, fromY));
        movingPiece.DecrementMoveCount ();
    }

    public int EvaluateBoard (PlayerColor aiPlayer) {
        int score = 0;
        for (int x = 0; x < boardWidth; x++) {
            for (int y = 0; y < boardHeight; y++) {
                ChessPiece piece = GetPiece (x, y);
                if (piece != null) {
                    int pieceValue = GetPieceValue (piece.GetPieceType ());
                    if (piece.GetColor () == aiPlayer) score += pieceValue;
                    else score -= pieceValue;
                }
            }
        }
        return score;
    }

    private int GetPieceValue (PieceType pieceType) {
        return pieceType
        switch {
            PieceType.Pawn => 100,
                PieceType.Knight => 320,
                PieceType.Bishop => 330,
                PieceType.Rook => 500,
                PieceType.Queen => 900,
                PieceType.King => 20000,
                _ => 0,
        };
    }
    #endregion

    #region Move History
    private Stack<Move> moveHistory = new Stack<Move> ();
    #endregion

    public ChessEngine () {
        ParseFENDimensions (startingFEN);
    }

    #region Getters
    public Bitboard GetBitboard () => bitboard;
    public PlayerColor GetCurrentPlayer () => currentPlayer;
    public bool IsAIThinking () => isAIThinking;
    public int BoardWidth => boardWidth;
    public int BoardHeight => boardHeight;

    public ChessPiece GetPiece (int x, int y) {
        if (IsValidBoardPosition (x, y)) {
            return board[y][x];
        }
        return null;
    }
    #endregion

    #region Godot Lifecycle
    public override void _Ready () {
        chessBoard = GetNode<ChessBoard> ("ChessBoard");
        if (chessBoard != null) {
            chessBoard.InitializeBoard (boardWidth, boardHeight);
            chessBoard.SetChessEngine (this);
        } else {
            GD.PrintErr ("ChessEngine: ChessBoard node not found!");
            SetProcess (false);
            return;
        }

        CreateStartingLayout ();
        CreatePieceSprites ();

        try {
            var uiContainer = GetNodeOrNull<GridContainer> ("Camera2D/CanvasLayer/GridContainer");
            if (uiContainer != null) {
                debugMovePieces = uiContainer.GetNodeOrNull<DebugMovePieces> ("DebugMovePieces");
                toggleWhiteAI = uiContainer.GetNodeOrNull<ToggleWhiteAI> ("WhiteAI");
                toggleBlackAI = uiContainer.GetNodeOrNull<ToggleBlackAI> ("BlackAI");
            } else {
                GD.PrintErr ("ChessEngine: UI Container not found.");
            }
        } catch (Exception ex) {
            GD.PrintErr ($"ChessEngine: Error getting UI nodes: {ex.Message}");
        }

        whiteAI = new ChessAI (this, PlayerColor.White, 3);
        blackAI = new ChessAI (this, PlayerColor.Black, 3);
    }
    #endregion

    #region Public API & Core Logic
    public void SwitchPlayer () {
        currentPlayer = (currentPlayer == PlayerColor.White) ? PlayerColor.Black : PlayerColor.White;
        aiMovedThisTurn = false;
    }

    public bool RequestMove (int fromX, int fromY, int toX, int toY) {
        if (chessBoard == null) return false;

        ChessPiece pieceToMove = GetPiece (fromX, fromY);
        Vector2I fromPos = new Vector2I (fromX, fromY);
        Vector2I toPos = new Vector2I (toX, toY);

        if (pieceToMove == null) {
            GD.PrintErr ($"RequestMove: No piece found at {fromX},{fromY}");
            return false;
        }
        if (pieceToMove.GetColor () != currentPlayer) {
            return false;
        }

        List<Vector2I> possibleMoves = GetPossiblePieceMovesI (pieceToMove);
        if (!possibleMoves.Contains (toPos)) {
            return false;
        }

        ExecuteMove (fromX, fromY, toX, toY, pieceToMove);

        PlayerColor opponent = GetOpponent (currentPlayer);
        bool isCheck = IsInCheck (opponent);
        List<Move> opponentLegalMoves = GenerateAllLegalMoves (opponent);

        if (opponentLegalMoves.Count == 0) {
            if (isCheck) GD.Print ($"CHECKMATE! {currentPlayer} wins.");
            else GD.Print ("STALEMATE! Draw.");
            // Handle game over
        } else if (isCheck) {
            GD.Print ($"{opponent} is in CHECK!");
        }

        SwitchPlayer ();
        return true;
    }

    private void ExecuteMove (int fromX, int fromY, int toX, int toY, ChessPiece pieceToMove) {
        if (pieceToMove == null) {
            GD.PrintErr ($"ExecuteMove ERROR: pieceToMove is null! Origin: ({fromX},{fromY})");
            return;
        }

        ChessPiece capturedPiece = GetPiece (toX, toY);
        Move move = new Move (new Vector2I (fromX, fromY), new Vector2I (toX, toY), capturedPiece);
        moveHistory.Push (move);

        bitboard.ClearPosition (fromX, fromY, pieceToMove.GetColor ());
        if (capturedPiece != null) {
            bitboard.ClearPosition (toX, toY, capturedPiece.GetColor ());
            capturedPiece.QueueFree ();
        }

        board[toY][toX] = pieceToMove;
        board[fromY][fromX] = null;

        int sqSize = chessBoard.SquarePixelSize;
        if (sqSize <= 0) {
            GD.PrintErr ("ExecuteMove: Invalid SquarePixelSize!");
            sqSize = 64;
        }
        Vector2 targetVisualPosition = new Vector2 (toX * sqSize, toY * sqSize);

        bool isPlayerAI = (pieceToMove.GetColor () == PlayerColor.White && (toggleWhiteAI?.IsToggled ?? false)) ||
            (pieceToMove.GetColor () == PlayerColor.Black && (toggleBlackAI?.IsToggled ?? false));
        if (isPlayerAI) {
            GD.Print ($"AI ExecuteMove: Attempting to set position of {pieceToMove.Name} (Path: {pieceToMove.GetPath()}) to {targetVisualPosition}");
        }

        pieceToMove.Position = targetVisualPosition;
        pieceToMove.UpdatePosition (new Vector2I (toX, toY));
        pieceToMove.IncrementMoveCount ();
    }
    #endregion

    #region Move Generation & Validation
    private List<Vector2I> GetPseudoLegalMovesI (ChessPiece piece) {
        if (piece == null) return new List<Vector2I> ();

        var pseudoLegalMoves = new List<Vector2I> ();
        var currentPos = piece.GetBoardPositionI ();

        foreach (IMove moveLogic in piece.GetAllowedMoves ()) {
            pseudoLegalMoves.AddRange (moveLogic.GenerateValidMoves (currentPos, piece, this));
        }

        return pseudoLegalMoves;
    }

    public bool IsInCheck (PlayerColor player) {
        Vector2I kingPos = FindKing (player);
        if (kingPos == new Vector2I (-1, -1)) {
            GD.PrintErr ($"IsInCheck CRITICAL ERROR: King not found for player {player}! Check simulation/restoration logic.");
            //GD.Print (VisualizeBitboard (bitboard));
            return false;
        }

        PlayerColor opponentColor = GetOpponent (player);
        List<ChessPiece> opponentPieces = GetAllPiecesOfColor (opponentColor);

        foreach (ChessPiece opponentPiece in opponentPieces) {
            List<Vector2I> pseudoMoves = GetPseudoLegalMovesI (opponentPiece);
            if (pseudoMoves.Contains (kingPos)) return true;
        }
        return false;
    }

    private bool IsMoveLegal (ChessPiece piece, Vector2I targetPos) {
        Vector2I originalPos = piece.GetBoardPositionI ();
        ChessPiece capturedPiece = GetPiece (targetPos.X, targetPos.Y);
        PlayerColor movingPlayer = piece.GetColor ();

        bool wasTargetOccupied = capturedPiece != null;
        PieceType capturedPieceType = capturedPiece?.GetPieceType () ?? PieceType.Pawn;
        PlayerColor capturedPieceColor = capturedPiece?.GetColor () ?? PlayerColor.White;

        // Simulate Move
        board[targetPos.Y][targetPos.X] = piece;
        board[originalPos.Y][originalPos.X] = null;
        bitboard.ClearPosition (originalPos.X, originalPos.Y, movingPlayer);
        if (capturedPiece != null) bitboard.ClearPosition (targetPos.X, targetPos.Y, capturedPiece.GetColor ());
        bitboard.SetPiece (targetPos.X, targetPos.Y, piece.GetPieceType (), movingPlayer);
        piece.UpdatePosition (targetPos);

        bool leavesKingInCheck = IsInCheck (movingPlayer);

        // Restore State
        piece.UpdatePosition (originalPos);
        board[originalPos.Y][originalPos.X] = piece;
        board[targetPos.Y][targetPos.X] = capturedPiece;

        bitboard.ClearPosition (targetPos.X, targetPos.Y, movingPlayer);
        bitboard.SetPiece (originalPos.X, originalPos.Y, piece.GetPieceType (), movingPlayer);
        if (wasTargetOccupied) {
            bitboard.SetPiece (targetPos.X, targetPos.Y, capturedPieceType, capturedPieceColor);
        }

        return !leavesKingInCheck;
    }

    public List<Vector2I> GetPossiblePieceMovesI (ChessPiece piece) {
        if (piece == null) return new List<Vector2I> ();
        List<Vector2I> pseudoMoves = GetPseudoLegalMovesI (piece);
        List<Vector2I> legalMoves = new List<Vector2I> ();
        foreach (Vector2I targetPos in pseudoMoves) {
            if (IsMoveLegal (piece, targetPos)) {
                legalMoves.Add (targetPos);
            }
        }
        return legalMoves;
    }

    public List<Vector2> GetPossiblePieceMoves (ChessPiece piece) {
        List<Vector2I> intMoves = GetPossiblePieceMovesI (piece);
        return intMoves.Select (m => new Vector2 (m.X, m.Y)).ToList ();
    }

    public List<Move> GenerateAllLegalMoves (PlayerColor player) {
        List<Move> allLegalMoves = new List<Move> ();
        List<ChessPiece> playerPieces = GetAllPiecesOfColor (player);

        foreach (ChessPiece piece in playerPieces) {
            Vector2I fromPos = piece.GetBoardPositionI ();
            List<Vector2I> legalTargets = GetPossiblePieceMovesI (piece);

            foreach (Vector2I targetPos in legalTargets) {
                ChessPiece captured = GetPiece (targetPos.X, targetPos.Y);
                allLegalMoves.Add (new Move (fromPos, targetPos, captured));
            }
        }
        return allLegalMoves;
    }
    #endregion

    #region FEN & Board Setup
    private void ParseFENDimensions (string fen) {
        try {
            string[] fenParts = fen.Split (' ');
            string[] rows = fenParts[0].Split ('/');
            boardHeight = rows.Length;
            boardWidth = 0;
            if (rows.Length > 0) {
                int i = 0;
                while (i < rows[0].Length) {
                    char c = rows[0][i];
                    if (char.IsDigit (c)) {
                        boardWidth += int.Parse (c.ToString ());
                        i++;
                    } else if (c == '[') {
                        boardWidth++;
                        i = rows[0].IndexOf (']', i) + 1;
                    } else {
                        boardWidth++;
                        i++;
                    }
                }
            }
            if (boardWidth <= 0 || boardHeight <= 0) throw new Exception ($"Invalid calculated dimensions: {boardWidth}x{boardHeight}");
        } catch (Exception e) {
            GD.PrintErr ($"Error parsing FEN dimensions: {e.Message}. Defaulting to 8x8.");
            boardWidth = 8;
            boardHeight = 8;
        }
    }

    public string GenerateFEN () {
        string fen = "";
        for (int y = 0; y < boardHeight; y++) {
            int emptySquares = 0;
            for (int x = 0; x < boardWidth; x++) {
                ChessPiece piece = GetPiece (x, y);
                if (piece == null) {
                    emptySquares++;
                } else {
                    if (emptySquares > 0) {
                        fen += emptySquares;
                        emptySquares = 0;
                    }
                    fen += piece.GetFENSymbol ();
                }
            }
            if (emptySquares > 0) {
                fen += emptySquares;
            }
            if (y < boardHeight - 1) {
                fen += "/";
            }
        }
        return fen;
    }

    public void CreateStartingLayout () {
        string[] fenParts = startingFEN.Split (' ');
        string boardFEN = fenParts[0];
        int row = 0, col = 0;

        bitboard = new Bitboard (boardWidth, boardHeight);
        board = new ChessPiece[boardHeight][];
        for (int i = 0; i < boardHeight; i++) {
            board[i] = new ChessPiece[boardWidth];
        }
        currentPlayer = (fenParts.Length > 1 && fenParts[1] == "b") ? PlayerColor.Black : PlayerColor.White;

        int x = 0;
        while (x < boardFEN.Length) {
            char c = boardFEN[x];
            string token = "";

            if (c == '/') {
                row++;
                col = 0;
                x++;
                continue;
            }

            if (char.IsDigit (c)) {
                col += int.Parse (c.ToString ());
                x++;
                continue;
            }

            if (c == '[') {
                int endIndex = boardFEN.IndexOf (']', x);
                if (endIndex > x) {
                    token = boardFEN.Substring (x, endIndex - x + 1);
                    x = endIndex + 1;
                }
            } else {
                token = c.ToString ();
                x++;
            }

            if (!string.IsNullOrEmpty (token)) {
                var piece = ChessPiece.FromFENToken (token, new Vector2I (col, row), this);
                if (piece != null && IsValidBoardPosition (col, row)) {
                    bitboard.SetPiece (col, row, piece.GetPieceType (), piece.GetColor ());
                    board[row][col] = piece;
                    col++;
                }
            }
        }
    }

    private void CreatePieceSprites () {
        if (chessBoard == null) {
            GD.PrintErr ("CreatePieceSprites: ChessBoard is null!");
            return;
        }

        foreach (Node child in GetChildren ()) {
            if (child is ChessPiece) {
                child.QueueFree ();
            }
        }

        int sqSize = chessBoard.SquarePixelSize;
        if (sqSize <= 0) {
            GD.PrintErr ("CreatePieceSprites: Invalid SquarePixelSize!");
            sqSize = 64;
        }

        for (int y = 0; y < boardHeight; y++) {
            for (int x = 0; x < boardWidth; x++) {
                ChessPiece piece = board[y][x];
                if (piece != null) {
                    piece.Position = new Vector2 (x * sqSize, y * sqSize);
                    piece.Scale = new Vector2 (PieceScale, PieceScale);
                    AddChild (piece);
                }
            }
        }
    }
    #endregion

    #region Board & Piece Utilities
    public bool IsValidBoardPosition (int x, int y) => x >= 0 && x < boardWidth && y >= 0 && y < boardHeight;

    private PlayerColor GetOpponent (PlayerColor player) => player == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;

    private Vector2I FindKing (PlayerColor player) {
        for (int y = 0; y < boardHeight; y++) {
            for (int x = 0; x < boardWidth; x++) {
                ChessPiece piece = GetPiece (x, y);
                if (piece != null && piece.GetPieceType () == PieceType.King && piece.GetColor () == player) {
                    return new Vector2I (x, y);
                }
            }
        }
        return new Vector2I (-1, -1);
    }

    private List<ChessPiece> GetAllPiecesOfColor (PlayerColor color) {
        List<ChessPiece> pieces = new List<ChessPiece> ();
        for (int y = 0; y < boardHeight; y++) {
            for (int x = 0; x < boardWidth; x++) {
                ChessPiece piece = GetPiece (x, y);
                if (piece != null && piece.GetColor () == color) {
                    pieces.Add (piece);
                }
            }
        }
        return pieces;
    }
    #endregion

    #region Validation and Visualization
    public string VisualizeBitboard (Bitboard bb) {
        System.Text.StringBuilder boardString = new System.Text.StringBuilder ("Bitboard:\n   ");
        for (int x = 0; x < bb.Width; x++) boardString.Append (x).Append (' ');
        boardString.Append ('\n');

        for (int y = 0; y < bb.Height; y++) {
            boardString.Append (y).Append (' ');
            for (int x = 0; x < bb.Width; x++) {
                ChessPiece piece = GetPiece (x, y);
                if (piece != null) {
                    boardString.Append (piece.GetFENSymbol ()).Append (' ');
                } else {
                    boardString.Append (". ");
                }
            }
            boardString.Append ("\n");
        }
        return boardString.ToString ();
    }

    public bool ValidateBoardState (string context = "") {
        bool consistent = true;
        for (int y = 0; y < boardHeight; y++) {
            for (int x = 0; x < boardWidth; x++) {
                ChessPiece pieceFromArray = board[y][x];
                bool pieceFoundOnBitboard = false;
                PlayerColor bbColor = PlayerColor.White;
                PieceType bbType = PieceType.Pawn;

                foreach (PlayerColor pCol in Enum.GetValues (typeof (PlayerColor))) {
                    foreach (PieceType pType in Enum.GetValues (typeof (PieceType))) {
                        if (bitboard.HasPiece (x, y, pType, pCol)) {
                            pieceFoundOnBitboard = true;
                            bbColor = pCol;
                            bbType = pType;
                            break;
                        }
                    }
                    if (pieceFoundOnBitboard) break;
                }

                if (pieceFromArray == null && pieceFoundOnBitboard) {
                    GD.PrintErr ($"VALIDATION FAIL ({context}): Square ({x},{y}) is NULL in board[][] but bitboard has {bbColor} {bbType}");
                    consistent = false;
                } else if (pieceFromArray != null && !pieceFoundOnBitboard) {
                    GD.PrintErr ($"VALIDATION FAIL ({context}): Square ({x},{y}) has {pieceFromArray.GetColor()} {pieceFromArray.GetPieceType()} in board[][] but bitboard is EMPTY");
                    consistent = false;
                } else if (pieceFromArray != null && pieceFoundOnBitboard) {
                    if (pieceFromArray.GetColor () != bbColor || pieceFromArray.GetPieceType () != bbType) {
                        GD.PrintErr ($"VALIDATION FAIL ({context}): Square ({x},{y}) mismatch. Array: {pieceFromArray.GetColor()} {pieceFromArray.GetPieceType()}, Bitboard: {bbColor} {bbType}");
                        consistent = false;
                    }
                }
            }
        }
        return consistent;
    }
    #endregion
}