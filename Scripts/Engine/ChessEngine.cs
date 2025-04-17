using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public partial class ChessEngine : Node2D
{
    // --- Dependencies & State ---
    private Bitboard bitboard;
    private int boardWidth;
    private int boardHeight;
    private ChessPiece[][] board; // Logical board state: board[y][x]
    private PlayerColor currentPlayer;
    private ChessBoard chessBoard; // Reference to the visual board node
    private ChessAI whiteAI;
    private ChessAI blackAI;

    // --- Configuration ---
    private string startingFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    private const float PieceScale = 0.24f;

    // --- UI/Debug References ---
    private DebugMovePieces debugMovePieces;
    private ToggleWhiteAI toggleWhiteAI;
    private ToggleBlackAI toggleBlackAI;
    private Label currentPlayerLabel;

    // --- AI State ---
    private bool isAIThinking = false;
    private bool aiMovedThisTurn = false;

    // --- Move History ---
    private Stack<Move> moveHistory = new Stack<Move>();

    public ChessEngine()
    {
        ParseFENDimensions(startingFEN);
    }

    // --- Getters ---
    public Bitboard GetBitboard() => bitboard;
    public PlayerColor GetCurrentPlayer() => currentPlayer;
    public bool IsAIThinking() => isAIThinking;
    public int BoardWidth => boardWidth;
    public int BoardHeight => boardHeight;


    public ChessPiece GetPiece(int x, int y)
    {
        if (IsValidBoardPosition(x, y))
        {
            // Ensure board array indexing matches initialization (y, x)
            return board[y][x];
        }
        return null;
    }

    // --- Player Switching ---
    public void SwitchPlayer()
    {
        currentPlayer = (currentPlayer == PlayerColor.White) ? PlayerColor.Black : PlayerColor.White;
        // GD.Print($"Player switched to {currentPlayer}"); // Reduced verbosity
        aiMovedThisTurn = false;
    }

    public override void _Ready()
    {
        chessBoard = GetNode<ChessBoard>("ChessBoard");
        if (chessBoard != null)
        {
            chessBoard.InitializeBoard(boardWidth, boardHeight);
            chessBoard.SetChessEngine(this);
        }
        else
        {
            GD.PrintErr("ChessEngine: ChessBoard node not found!"); SetProcess(false); return;
        }

        CreateStartingLayout();
        CreatePieceSprites();

        try {
            var uiContainer = GetNodeOrNull<GridContainer>("Camera2D/CanvasLayer/GridContainer");
            if (uiContainer != null) {
                debugMovePieces = uiContainer.GetNodeOrNull<DebugMovePieces>("DebugMovePieces");
                toggleWhiteAI = uiContainer.GetNodeOrNull<ToggleWhiteAI>("WhiteAI");
                toggleBlackAI = uiContainer.GetNodeOrNull<ToggleBlackAI>("BlackAI");
            } else { GD.PrintErr("ChessEngine: UI Container not found."); }
        } catch (Exception ex) { GD.PrintErr($"ChessEngine: Error getting UI nodes: {ex.Message}"); }

        whiteAI = new ChessAI(this, PlayerColor.White, 3);
        blackAI = new ChessAI(this, PlayerColor.Black, 3);
    }

    public bool RequestMove(int fromX, int fromY, int toX, int toY)
    {
        if (chessBoard == null) return false;
        ChessPiece pieceToMove = GetPiece(fromX, fromY);
        Vector2I fromPos = new Vector2I(fromX, fromY);
        Vector2I toPos = new Vector2I(toX, toY);

        if (pieceToMove == null) { GD.PrintErr($"RequestMove: No piece found at {fromX},{fromY}"); return false; }
        if (pieceToMove.GetColor() != currentPlayer) { /* GD.Print($"RequestMove: Not current player's piece."); */ return false; } // Less verbose

        List<Vector2I> possibleMoves = GetPossiblePieceMovesI(pieceToMove);
        if (!possibleMoves.Contains(toPos))
        {
            // GD.Print($"RequestMove: Move {fromPos} to {toPos} is invalid/illegal."); // Less verbose
            return false;
        }

        ExecuteMove(fromX, fromY, toX, toY, pieceToMove);

        PlayerColor opponent = GetOpponent(currentPlayer);
        bool isCheck = IsInCheck(opponent);
        List<Move> opponentLegalMoves = GenerateAllLegalMoves(opponent);

        if (opponentLegalMoves.Count == 0) {
            if (isCheck) GD.Print($"CHECKMATE! {currentPlayer} wins.");
            else GD.Print("STALEMATE! Draw.");
            // Handle game over
        } else if (isCheck) {
            GD.Print($"{opponent} is in CHECK!");
        }

        SwitchPlayer();
        return true;
    }

    private void ExecuteMove(int fromX, int fromY, int toX, int toY, ChessPiece pieceToMove)
    {
        // GD.Print($"ExecuteMove: Moving {pieceToMove?.GetPieceType()} from ({fromX},{fromY}) to ({toX},{toY})"); // Check pieceToMove null
        if (pieceToMove == null) {
             GD.PrintErr($"ExecuteMove ERROR: pieceToMove is null! Origin: ({fromX},{fromY})");
             return;
        }
        ChessPiece capturedPiece = GetPiece(toX, toY);

        Move move = new Move(new Vector2I(fromX, fromY), new Vector2I(toX, toY), capturedPiece);
        moveHistory.Push(move); // Push the *actual* move to history

        bitboard.ClearPosition(fromX, fromY, pieceToMove.GetColor());
        if (capturedPiece != null) {
            bitboard.ClearPosition(toX, toY, capturedPiece.GetColor());
            // GD.Print($"Captured {capturedPiece.GetPieceType()} at ({toX},{toY})"); // Less verbose
            capturedPiece.QueueFree();
        }

        board[toY][toX] = pieceToMove;
        board[fromY][fromX] = null;

        int sqSize = chessBoard.SquarePixelSize;
        if (sqSize <= 0) { GD.PrintErr("ExecuteMove: Invalid SquarePixelSize!"); sqSize = 64; }
        Vector2 targetVisualPosition = new Vector2(toX * sqSize, toY * sqSize); // Assumes top-left origin

        // --- Debugging AI Sprite Sync ---
        bool isPlayerAI = (pieceToMove.GetColor() == PlayerColor.White && (toggleWhiteAI?.IsToggled ?? false)) ||
                          (pieceToMove.GetColor() == PlayerColor.Black && (toggleBlackAI?.IsToggled ?? false));
        if (isPlayerAI) {
             GD.Print($"AI ExecuteMove: Attempting to set position of {pieceToMove.Name} (Path: {pieceToMove.GetPath()}) to {targetVisualPosition}");
        }
        // --- End Debugging ---

        pieceToMove.Position = targetVisualPosition;
        pieceToMove.UpdatePosition(new Vector2I(toX, toY));
        pieceToMove.IncrementMoveCount();
    }


    // ======================================================================
    // MOVE GENERATION AND VALIDATION
    // ======================================================================

    private List<Vector2I> GetPseudoLegalMovesI(ChessPiece piece)
    {
        if (piece == null) return new List<Vector2I>();

        List<Vector2I> pseudoLegalMoves = new List<Vector2I>();
        Vector2 currentPosF = piece.GetBoardPosition();
        Bitboard currentBitboard = GetBitboard();

        foreach (IMove moveLogic in piece.GetAllowedMoves())
        {
            // Determine if the move is sliding based on type or properties
            // Note: This inference might need adjustment based on specific IMove implementations.
            bool isSliding = moveLogic is DiagonalMove dm && dm.distance >= Math.Max(BoardWidth, BoardHeight) || // Use Math.Max for non-square boards
                             moveLogic is OrthogonalMove om && om.distance >= Math.Max(BoardWidth, BoardHeight) ||
                             moveLogic is DiagonalCapture dc && dc.distance >= Math.Max(BoardWidth, BoardHeight) ||
                             moveLogic is OrthogonalCapture oc && oc.distance >= Math.Max(BoardWidth, BoardHeight) ||
                             moveLogic is VerticalMove || moveLogic is HorizontalMove ||
                             moveLogic is VerticalCapture || moveLogic is HorizontalCapture;

            // Special case: Pawn initial move is not sliding despite distance > 1
            if (moveLogic is InitialForwardVerticalMove) isSliding = false;


            List<Vector2> offsets = moveLogic.CalculateMoveOffsets();

            foreach (Vector2 offset in offsets)
            {
                if (isSliding)
                {
                    Vector2 nextPosF = currentPosF + offset;
                    while (IsValidBoardPosition((int)nextPosF.X, (int)nextPosF.Y))
                    {
                        // Pass 'this' (ChessEngine instance) to IsValidMove
                        if (moveLogic.IsValidMove(currentPosF, nextPosF, currentBitboard, piece, this))
                        {
                            pseudoLegalMoves.Add(new Vector2I((int)nextPosF.X, (int)nextPosF.Y));
                            ChessPiece pieceAtTarget = GetPiece((int)nextPosF.X, (int)nextPosF.Y);
                            if (pieceAtTarget != null) break; // Stop sliding if hit any piece
                        }
                        else break; // Stop sliding if move becomes invalid

                        nextPosF += offset;
                    }
                }
                else // Fixed Move Logic
                {
                    Vector2 targetPosF = currentPosF + offset;
                    if (IsValidBoardPosition((int)targetPosF.X, (int)targetPosF.Y))
                    {
                        // Pass 'this' (ChessEngine instance) to IsValidMove
                        if (moveLogic.IsValidMove(currentPosF, targetPosF, currentBitboard, piece, this))
                        {
                            pseudoLegalMoves.Add(new Vector2I((int)targetPosF.X, (int)targetPosF.Y));
                        }
                    }
                }
            }
        }
        return pseudoLegalMoves;
    }

    public bool IsInCheck(PlayerColor player)
    {
        Vector2I kingPos = FindKing(player);
        if (kingPos == new Vector2I(-1, -1)) {
             GD.PrintErr($"IsInCheck CRITICAL ERROR: King not found for player {player}! Check simulation/restoration logic.");
             // GD.Print(VisualizeBitboard(bitboard)); // Uncomment to dump board state on error
             return false;
        }

        PlayerColor opponentColor = GetOpponent(player);
        List<ChessPiece> opponentPieces = GetAllPiecesOfColor(opponentColor);

        foreach (ChessPiece opponentPiece in opponentPieces)
        {
            List<Vector2I> pseudoMoves = GetPseudoLegalMovesI(opponentPiece);
            if (pseudoMoves.Contains(kingPos)) return true;
        }
        return false;
    }

    // Updated IsMoveLegal with simplified restoration
    private bool IsMoveLegal(ChessPiece piece, Vector2I targetPos)
    {
        Vector2I originalPos = piece.GetBoardPositionI();
        ChessPiece capturedPiece = GetPiece(targetPos.X, targetPos.Y); // Piece at target before move
        PlayerColor movingPlayer = piece.GetColor();

        // Store state carefully (only need captured piece info for restoration)
        bool wasTargetOccupied = capturedPiece != null;
        PieceType capturedPieceType = capturedPiece?.GetPieceType() ?? PieceType.Pawn; // Default if null
        PlayerColor capturedPieceColor = capturedPiece?.GetColor() ?? PlayerColor.White; // Default if null

        // --- Simulate Move Logically ---
        board[targetPos.Y][targetPos.X] = piece; // Update board array
        board[originalPos.Y][originalPos.X] = null;
        bitboard.ClearPosition(originalPos.X, originalPos.Y, movingPlayer); // Update bitboard
        if (capturedPiece != null) bitboard.ClearPosition(targetPos.X, targetPos.Y, capturedPiece.GetColor());
        bitboard.SetPiece(targetPos.X, targetPos.Y, piece.GetPieceType(), movingPlayer);
        piece.UpdatePosition(targetPos); // Temporarily update piece's logical position

        // --- Check if king is safe ---
        bool leavesKingInCheck = IsInCheck(movingPlayer);

        // --- Restore Original State ---
        piece.UpdatePosition(originalPos); // Restore piece logical position first
        board[originalPos.Y][originalPos.X] = piece; // Restore board array
        board[targetPos.Y][targetPos.X] = capturedPiece; // Use the capturedPiece reference directly

        // Restore bitboard (Simplified Logic)
        // 1. Clear the bit where the moving piece temporarily landed
        bitboard.ClearPosition(targetPos.X, targetPos.Y, movingPlayer);
        // 2. Restore the bit for the moving piece at its original position
        bitboard.SetPiece(originalPos.X, originalPos.Y, piece.GetPieceType(), movingPlayer);
        // 3. If a piece was captured (target was occupied), restore its bit at the target position
        if (wasTargetOccupied) {
            // Ensure capturedPiece reference is still valid if needed, otherwise use stored type/color
            bitboard.SetPiece(targetPos.X, targetPos.Y, capturedPieceType, capturedPieceColor);
        }

        return !leavesKingInCheck;
    }

    public List<Vector2I> GetPossiblePieceMovesI(ChessPiece piece)
    {
        if (piece == null) return new List<Vector2I>();
        List<Vector2I> pseudoMoves = GetPseudoLegalMovesI(piece);
        List<Vector2I> legalMoves = new List<Vector2I>();
        foreach (Vector2I targetPos in pseudoMoves) {
            if (IsMoveLegal(piece, targetPos)) {
                legalMoves.Add(targetPos);
            }
        }
        return legalMoves;
    }

    public List<Vector2> GetPossiblePieceMoves(ChessPiece piece)
    {
        List<Vector2I> intMoves = GetPossiblePieceMovesI(piece);
        return intMoves.Select(m => new Vector2(m.X, m.Y)).ToList();
    }

    public List<Move> GenerateAllLegalMoves(PlayerColor player)
    {
        List<Move> allLegalMoves = new List<Move>();
        List<ChessPiece> playerPieces = GetAllPiecesOfColor(player);

        foreach (ChessPiece piece in playerPieces)
        {
            Vector2I fromPos = piece.GetBoardPositionI();
            List<Vector2I> legalTargets = GetPossiblePieceMovesI(piece);

            foreach (Vector2I targetPos in legalTargets)
            {
                ChessPiece captured = GetPiece(targetPos.X, targetPos.Y);
                allLegalMoves.Add(new Move(fromPos, targetPos, captured)); // Include captured piece
            }
        }
        return allLegalMoves;
    }

    // ======================================================================
    // UTILITY, AI SIMULATION, AND BOARD SETUP
    // ======================================================================

    private bool IsValidBoardPosition(int x, int y) => x >= 0 && x < boardWidth && y >= 0 && y < boardHeight;

    private char GetFENSymbol(PieceType type, PlayerColor color) {
        char symbol = type switch {
            PieceType.Pawn => 'p', PieceType.Rook => 'r', PieceType.Knight => 'n',
            PieceType.Bishop => 'b', PieceType.Queen => 'q', PieceType.King => 'k',
            _ => ' '
        };
        return color == PlayerColor.White ? char.ToUpper(symbol) : symbol;
     }
    private void ParseFENDimensions(string fen) {
        try {
            string[] fenParts = fen.Split(' ');
            string[] rows = fenParts[0].Split('/');
            boardHeight = rows.Length;
            boardWidth = 0;
            if (rows.Length > 0) {
                foreach (char c in rows[0]) {
                    if (char.IsDigit(c)) boardWidth += int.Parse(c.ToString());
                    else boardWidth++;
                }
            }
            if (boardWidth <= 0 || boardHeight <= 0) throw new Exception($"Invalid calculated dimensions: {boardWidth}x{boardHeight}");
        } catch (Exception e) {
            GD.PrintErr($"Error parsing FEN dimensions: {e.Message}. Defaulting to 8x8.");
            boardWidth = 8; boardHeight = 8;
        }
     }
    public void CreateStartingLayout() {
        string[] fenParts = startingFEN.Split(' ');
        string boardFEN = fenParts[0];
        int row = 0, col = 0;

        bitboard = new Bitboard(boardWidth, boardHeight);
        board = new ChessPiece[boardHeight][];
        for (int i = 0; i < boardHeight; i++) { board[i] = new ChessPiece[boardWidth]; }
        currentPlayer = (fenParts.Length > 1 && fenParts[1] == "b") ? PlayerColor.Black : PlayerColor.White;

        foreach (char c in boardFEN) {
            if (c == '/') { row++; col = 0; }
            else if (char.IsDigit(c)) { col += int.Parse(c.ToString()); }
            else {
                // Use Vector2I for position consistency
                var pieceInfo = ChessPiece.FromFENChar(c, new Vector2I(col, row), this);
                if (pieceInfo != null && IsValidBoardPosition(col, row)) {
                    bitboard.SetPiece(col, row, pieceInfo.GetPieceType(), pieceInfo.GetColor());
                    // Store the logical piece reference (will be replaced by sprite node in CreatePieceSprites)
                    board[row][col] = pieceInfo; // Use row, col indexing for board array
                }
                else if (pieceInfo == null) { GD.PrintErr($"Invalid FEN character: {c}"); }
                col++;
            }
        }
        // GD.Print("Finished creating starting layout (logical).");
     }
    private void CreatePieceSprites() {
        if (chessBoard == null) { GD.PrintErr("CreatePieceSprites: ChessBoard is null!"); return; }

        // Clear existing visual pieces if any
        foreach (Node child in GetChildren()) { if (child is ChessPiece) { child.QueueFree(); } }

        int sqSize = chessBoard.SquarePixelSize;
         if (sqSize <= 0) { GD.PrintErr("CreatePieceSprites: Invalid SquarePixelSize!"); sqSize = 64; }

        for (int y = 0; y < boardHeight; y++) {
            for (int x = 0; x < boardWidth; x++) {
                // Find piece info from bitboard
                PieceType type = PieceType.Pawn; PlayerColor color = PlayerColor.White; bool pieceFound = false;
                 foreach (PlayerColor pCol in Enum.GetValues(typeof(PlayerColor))) {
                    foreach (PieceType pType in Enum.GetValues(typeof(PieceType))) {
                        if (bitboard.HasPiece(x, y, pType, pCol)) {
                            type = pType; color = pCol; pieceFound = true; break;
                        }
                    }
                    if (pieceFound) break;
                }

                if (pieceFound) {
                    var pieceSprite = ChessPiece.FromFENChar(GetFENSymbol(type, color), new Vector2I(x, y), this);
                    if (pieceSprite != null) {
                        pieceSprite.Position = new Vector2(x * sqSize, y * sqSize); // Assumes top-left origin
                        pieceSprite.Scale = new Vector2(PieceScale, PieceScale);
                        AddChild(pieceSprite);
                        // Update the logical board to hold the reference to the sprite node
                        board[y][x] = pieceSprite; // Use y, x indexing consistent with GetPiece
                    } else { GD.PrintErr($"Failed to create sprite for {type} at ({x},{y})"); }
                } else {
                     board[y][x] = null; // Ensure empty squares are null in the logical board
                }
            }
        }
        // GD.Print("Finished creating piece sprites.");
     }
    public override void _Process(double delta) {
        if (chessBoard == null || isAIThinking) return;
        bool isWhiteAITurn = currentPlayer == PlayerColor.White && whiteAI != null && (toggleWhiteAI?.IsToggled ?? false);
        bool isBlackAITurn = currentPlayer == PlayerColor.Black && blackAI != null && (toggleBlackAI?.IsToggled ?? false);
        if (isWhiteAITurn || isBlackAITurn) {
            if (!aiMovedThisTurn) { isAIThinking = true; aiMovedThisTurn = true; MoveAI(); }
        }
     }
    private async void MoveAI() {
        // GD.Print($"ChessEngine: {currentPlayer} AI is thinking..."); // Less verbose
        Move bestMove = null;
        ChessAI currentAI = (currentPlayer == PlayerColor.White) ? whiteAI : blackAI;
        if (currentAI != null) { bestMove = await Task.Run(() => currentAI.GetBestMove()); }
        isAIThinking = false;
        if (bestMove != null && IsValidBoardPosition((int)bestMove.From.X, (int)bestMove.From.Y) && IsValidBoardPosition((int)bestMove.To.X, (int)bestMove.To.Y)) {
            // GD.Print($"ChessEngine: AI found best move: {bestMove.From} to {bestMove.To}"); // Less verbose
            bool success = RequestMove((int)bestMove.From.X, (int)bestMove.From.Y, (int)bestMove.To.X, (int)bestMove.To.Y);
            if (!success) { GD.PrintErr($"ChessEngine: AI generated move {bestMove.From} to {bestMove.To} was rejected!"); }
        } else if (bestMove == null) { /* GD.PrintErr($"ChessEngine: AI ({currentPlayer}) failed to find a valid move!"); */ } // Game end handled elsewhere
        else { GD.PrintErr($"ChessEngine: AI returned an invalid move: From {bestMove.From} To {bestMove.To}"); }
     }

    /// <summary>
    /// Makes a move on the logical board state for AI simulation.
    /// Uses captured piece info from the passed Move object.
    /// </summary>
    public void MakeMove(Move move)
    {
        int fromX = (int)move.From.X; int fromY = (int)move.From.Y;
        int toX = (int)move.To.X; int toY = (int)move.To.Y;

        // --- Debug Print ---
        // GD.Print($"MakeMove(Sim): Attempting {move.From} -> {move.To}");

        ChessPiece movingPiece = GetPiece(fromX, fromY);
        ChessPiece capturedPiece = move.CapturedPiece; // Use captured piece from Move object

        if (movingPiece == null) {
            // --- More Detailed Debug Print ---
            GD.PrintErr($"MakeMove(Sim) Error: No piece found at {fromX},{fromY} for move {move.From}->{move.To}");
            // GD.Print(VisualizeBitboard(bitboard)); // Optional: Dump board state
            return;
         }

        // Update Bitboard
        bitboard.ClearPosition(fromX, fromY, movingPiece.GetColor());
        if (capturedPiece != null) bitboard.ClearPosition(toX, toY, capturedPiece.GetColor());
        bitboard.SetPiece(toX, toY, movingPiece.GetPieceType(), movingPiece.GetColor());

        // Update Board Array
        board[toY][toX] = movingPiece;
        board[fromY][fromX] = null;

        // Update Piece Internal State (Logical Position Only)
        movingPiece.UpdatePosition(new Vector2I(toX, toY));
    }

    // Updated UndoMove with simplified bitboard restoration
    public void UndoMove()
    {
        if (moveHistory.Count == 0) return; // Expected during initial calculations

        Move lastMove = moveHistory.Pop();
        int fromX = (int)lastMove.From.X; int fromY = (int)lastMove.From.Y;
        int toX = (int)lastMove.To.X; int toY = (int)lastMove.To.Y;

        ChessPiece movingPiece = GetPiece(toX, toY);
        ChessPiece capturedPiece = lastMove.CapturedPiece;

        // --- Debug Print ---
        string capturedStr = capturedPiece == null ? "null" : capturedPiece.GetPieceType().ToString();
        GD.Print($"UndoMove: Restoring {movingPiece?.GetPieceType()} to {fromX},{fromY}. Restoring {capturedStr} to {toX},{toY}");


        if (movingPiece == null) {
             GD.PrintErr($"UndoMove CRITICAL ERROR: State inconsistency. No piece found at destination {toX},{toY} to undo. Move was {fromX},{fromY} -> {toX},{toY}");
             GD.Print(VisualizeBitboard(bitboard)); // Optional: Dump board state
             // Attempt to recover history? Risky. Best to fix the root cause.
             return;
        }

        // Reverse Board Array Update
        board[fromY][fromX] = movingPiece;
        board[toY][toX] = capturedPiece;

        // Reverse Bitboard Update (Simplified Logic)
        // 1. Clear the bit where the moving piece landed
        bitboard.ClearPosition(toX, toY, movingPiece.GetColor());
        // 2. Restore the bit for the moving piece at its original position
        bitboard.SetPiece(fromX, fromY, movingPiece.GetPieceType(), movingPiece.GetColor());
        // 3. If a piece was captured, restore its bit at the target position
        if (capturedPiece != null) {
            bitboard.SetPiece(toX, toY, capturedPiece.GetPieceType(), capturedPiece.GetColor());
        }

        // Reverse Piece Internal State
        movingPiece.UpdatePosition(new Vector2I(fromX, fromY));
        movingPiece.DecrementMoveCount();
    }

    public int EvaluateBoard(PlayerColor aiPlayer) {
        int score = 0;
        for (int x = 0; x < boardWidth; x++) {
            for (int y = 0; y < boardHeight; y++) {
                ChessPiece piece = GetPiece(x, y);
                if (piece != null) {
                    int pieceValue = GetPieceValue(piece.GetPieceType());
                    if (piece.GetColor() == aiPlayer) score += pieceValue;
                    else score -= pieceValue;
                }
            }
        }
        return score;
     }
    private int GetPieceValue(PieceType pieceType) {
        return pieceType switch {
            PieceType.Pawn => 100, PieceType.Knight => 320, PieceType.Bishop => 330,
            PieceType.Rook => 500, PieceType.Queen => 900, PieceType.King => 20000,
            _ => 0
        };
     }
    private PlayerColor GetOpponent(PlayerColor player) => player == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
    private Vector2I FindKing(PlayerColor player) {
        for (int y = 0; y < boardHeight; y++) {
            for (int x = 0; x < boardWidth; x++) {
                ChessPiece piece = GetPiece(x, y);
                if (piece != null && piece.GetPieceType() == PieceType.King && piece.GetColor() == player) {
                    return new Vector2I(x, y);
                }
            }
        }
        // Returning (-1, -1) is handled by IsInCheck, but log error here too
        // GD.PrintErr($"FindKing ERROR: King not found for player {player}!");
        return new Vector2I(-1, -1);
     }
    private List<ChessPiece> GetAllPiecesOfColor(PlayerColor color) {
        List<ChessPiece> pieces = new List<ChessPiece>();
        for (int y = 0; y < boardHeight; y++) {
            for (int x = 0; x < boardWidth; x++) {
                ChessPiece piece = GetPiece(x, y);
                if (piece != null && piece.GetColor() == color) {
                    pieces.Add(piece);
                }
            }
        }
        return pieces;
     }

     // Helper to visualize board state for debugging
    public string VisualizeBitboard(Bitboard bb) {
        System.Text.StringBuilder boardString = new System.Text.StringBuilder("Bitboard:\n  ");
        for(int x=0; x<bb.Width; x++) boardString.Append(x).Append(' ');
        boardString.Append('\n');
        for (int y = 0; y < bb.Height; y++) {
            boardString.Append(y).Append(' ');
            for (int x = 0; x < bb.Width; x++) {
                bool pieceFound = false;
                foreach (PlayerColor player in Enum.GetValues(typeof(PlayerColor))) {
                    foreach (PieceType type in Enum.GetValues(typeof(PieceType))) {
                        if (bb.HasPiece(x, y, type, player)) {
                            boardString.Append(GetFENSymbol(type, player)).Append(' ');
                            pieceFound = true;
                            break;
                        }
                    }
                    if (pieceFound) break;
                }
                if (!pieceFound) boardString.Append(". ");
            }
            boardString.Append("\n");
        }
        return boardString.ToString();
    }
		/// <summary>
    /// Compares the board[][] array state with the bitboard state for consistency.
    /// Prints errors if mismatches are found.
    /// </summary>
    /// <param name="context">String description for logging (e.g., "Before MakeMove")</param>
    /// <returns>True if consistent, False otherwise.</returns>
    public bool ValidateBoardState(string context = "") {
        bool consistent = true;
        for (int y = 0; y < boardHeight; y++) {
            for (int x = 0; x < boardWidth; x++) {
                ChessPiece pieceFromArray = board[y][x]; // Piece reference from the array
                bool pieceFoundOnBitboard = false;
                PlayerColor bbColor = PlayerColor.White; // Default values
                PieceType bbType = PieceType.Pawn;     // Default values

                // Check bitboard state for this square
                foreach (PlayerColor pCol in Enum.GetValues(typeof(PlayerColor))) {
                    foreach (PieceType pType in Enum.GetValues(typeof(PieceType))) {
                        if (bitboard.HasPiece(x, y, pType, pCol)) {
                            pieceFoundOnBitboard = true;
                            bbColor = pCol;
                            bbType = pType;
                            break;
                        }
                    }
                    if (pieceFoundOnBitboard) break;
                }

                // Compare array state vs bitboard state
                if (pieceFromArray == null && pieceFoundOnBitboard) {
                    GD.PrintErr($"VALIDATION FAIL ({context}): Square ({x},{y}) is NULL in board[][] but bitboard has {bbColor} {bbType}");
                    consistent = false;
                    // Optionally break early on first error: return false;
                }
                else if (pieceFromArray != null && !pieceFoundOnBitboard) {
                    GD.PrintErr($"VALIDATION FAIL ({context}): Square ({x},{y}) has {pieceFromArray.GetColor()} {pieceFromArray.GetPieceType()} in board[][] but bitboard is EMPTY");
                    consistent = false;
                    // Optionally break early: return false;
                }
                else if (pieceFromArray != null && pieceFoundOnBitboard) {
                    // Both have a piece, check if they match
                    if (pieceFromArray.GetColor() != bbColor || pieceFromArray.GetPieceType() != bbType) {
                         GD.PrintErr($"VALIDATION FAIL ({context}): Square ({x},{y}) mismatch. Array: {pieceFromArray.GetColor()} {pieceFromArray.GetPieceType()}, Bitboard: {bbColor} {bbType}");
                         consistent = false;
                         // Optionally break early: return false;
                    }
                }
                // If pieceFromArray == null && !pieceFoundOnBitboard, it's consistent (empty square)
            }
        }
        if (!consistent) {
             // Optionally dump the full board state on validation failure
             // GD.Print($"--- Board state dump on validation failure ({context}) ---");
             // GD.Print(VisualizeBitboard(bitboard));
             // TODO: Add visualization for board[][] array if needed
        }
        // else { GD.Print($"Validation OK ({context})"); } // Optional success message

        return consistent;
    }
}
