using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public class ChessAI {
  private readonly ChessEngine engine;
  private readonly PlayerColor aiPlayer;
  private int maxDepth;
  private int nodesSearched;
  private Dictionary<long, TranspositionEntry> transpositionTable;
  private const int MAX_TABLE_SIZE = 1000000; // Limit table size to prevent memory issues
  private Move[] killerMoves; // Store killer moves for each ply
  private readonly int[] pieceValues = { 0, 100, 320, 330, 500, 900, 10000 }; // None, Pawn, Knight, Bishop, Rook, Queen, King
  private int[, ] historyHeuristic; // For move ordering

  // Position evaluation tables - piece square tables
  // Higher values for better positions (center control, development, etc.)
  private static readonly int[, ] PawnTable = { { 0, 0, 0, 0, 0, 0, 0, 0 },
    { 50, 50, 50, 50, 50, 50, 50, 50 },
    { 10, 10, 20, 30, 30, 20, 10, 10 },
    { 5, 5, 10, 25, 25, 10, 5, 5 },
    { 0, 0, 0, 20, 20, 0, 0, 0 },
    { 5, -5, -10, 0, 0, -10, -5, 5 },
    { 5, 10, 10, -20, -20, 10, 10, 5 },
    { 0, 0, 0, 0, 0, 0, 0, 0 }
  };

  private static readonly int[, ] KnightTable = { {-50, -40, -30, -30, -30, -30, -40, -50 },
    {-40, -20, 0, 0, 0, 0, -20, -40 },
    {-30, 0, 10, 15, 15, 10, 0, -30 },
    {-30, 5, 15, 20, 20, 15, 5, -30 },
    {-30, 0, 15, 20, 20, 15, 0, -30 },
    {-30, 5, 10, 15, 15, 10, 5, -30 },
    {-40, -20, 0, 5, 5, 0, -20, -40 },
    {-50, -40, -30, -30, -30, -30, -40, -50 }
  };

  private static readonly int[, ] BishopTable = { {-20, -10, -10, -10, -10, -10, -10, -20 },
    {-10, 0, 0, 0, 0, 0, 0, -10 },
    {-10, 0, 10, 10, 10, 10, 0, -10 },
    {-10, 5, 5, 10, 10, 5, 5, -10 },
    {-10, 0, 5, 10, 10, 5, 0, -10 },
    {-10, 5, 5, 5, 5, 5, 5, -10 },
    {-10, 0, 5, 0, 0, 5, 0, -10 },
    {-20, -10, -10, -10, -10, -10, -10, -20 }
  };

  private static readonly int[, ] RookTable = { { 0, 0, 0, 0, 0, 0, 0, 0 },
    { 5, 10, 10, 10, 10, 10, 10, 5 },
    {-5, 0, 0, 0, 0, 0, 0, -5 },
    {-5, 0, 0, 0, 0, 0, 0, -5 },
    {-5, 0, 0, 0, 0, 0, 0, -5 },
    {-5, 0, 0, 0, 0, 0, 0, -5 },
    {-5, 0, 0, 0, 0, 0, 0, -5 },
    { 0, 0, 0, 5, 5, 0, 0, 0 }
  };

  private static readonly int[, ] QueenTable = { {-20, -10, -10, -5, -5, -10, -10, -20 },
    {-10, 0, 0, 0, 0, 0, 0, -10 },
    {-10, 0, 5, 5, 5, 5, 0, -10 },
    {-5, 0, 5, 5, 5, 5, 0, -5 },
    { 0, 0, 5, 5, 5, 5, 0, -5 },
    {-10, 5, 5, 5, 5, 5, 0, -10 },
    {-10, 0, 5, 0, 0, 0, 0, -10 },
    {-20, -10, -10, -5, -5, -10, -10, -20 }
  };

  private static readonly int[, ] KingMiddleGameTable = { {-30, -40, -40, -50, -50, -40, -40, -30 },
    {-30, -40, -40, -50, -50, -40, -40, -30 },
    {-30, -40, -40, -50, -50, -40, -40, -30 },
    {-30, -40, -40, -50, -50, -40, -40, -30 },
    {-20, -30, -30, -40, -40, -30, -30, -20 },
    {-10, -20, -20, -20, -20, -20, -20, -10 },
    { 20, 20, 0, 0, 0, 0, 20, 20 },
    { 20, 30, 10, 0, 0, 10, 30, 20 }
  };

  private static readonly int[, ] KingEndGameTable = { {-50, -40, -30, -20, -20, -30, -40, -50 },
    {-30, -20, -10, 0, 0, -10, -20, -30 },
    {-30, -10, 20, 30, 30, 20, -10, -30 },
    {-30, -10, 30, 40, 40, 30, -10, -30 },
    {-30, -10, 30, 40, 40, 30, -10, -30 },
    {-30, -10, 20, 30, 30, 20, -10, -30 },
    {-30, -30, 0, 0, 0, 0, -30, -30 },
    {-50, -30, -30, -30, -30, -30, -30, -50 }
  };

  // Enum to represent the types of transposition table entries
  private enum TranspositionFlag {
    Exact, // Exact score
    LowerBound, // Alpha cutoff (fail-low)
    UpperBound // Beta cutoff (fail-high)
  }

  // Structure for transposition table entries
  private class TranspositionEntry {
    public int Score { get; set; }
    public int Depth { get; set; }
    public TranspositionFlag Flag { get; set; }
    public Move BestMove { get; set; }

    public TranspositionEntry (int score, int depth, TranspositionFlag flag, Move bestMove) {
      Score = score;
      Depth = depth;
      Flag = flag;
      BestMove = bestMove;
    }
  }

  // Helper class for move ordering
  private class MoveScore {
    public Move Move { get; set; }
    public int Score { get; set; }

    public MoveScore (Move move, int score) {
      Move = move;
      Score = score;
    }
  }

  // Constructor with configuration options
  public ChessAI (ChessEngine engine, PlayerColor aiPlayer, int maxDepth = 3) {
    this.engine = engine;
    this.aiPlayer = aiPlayer;
    this.maxDepth = maxDepth;
    this.transpositionTable = new Dictionary<long, TranspositionEntry> ();
    this.killerMoves = new Move[maxDepth * 2]; // 2 killer moves per ply
    this.historyHeuristic = new int[8, 8]; // Track successful quiet moves
  }

  // Settings for the AI, allowing for runtime configuration
  public void SetSearchDepth (int depth) {
    this.maxDepth = Math.Max (1, depth);
    this.killerMoves = new Move[maxDepth * 2];
  }

    // In Scripts/Engine/ChessAI.cs

  // Main method to get the best move
  public Move GetBestMove () {
    // Clear search statistics
    transpositionTable.Clear ();
    killerMoves = new Move[maxDepth * 2]; // Reinitialize based on current maxDepth
    historyHeuristic = new int[engine.BoardWidth, engine.BoardHeight]; // Use engine dimensions
    nodesSearched = 0;

    // Use iterative deepening to get better move ordering
    Move bestMove = null;
    int bestScore = int.MinValue;

    // Start with a shallow search, then go deeper
    for (int currentDepth = 1; currentDepth <= maxDepth; currentDepth++) {
      List<Move> legalMoves = engine.GenerateAllLegalMoves (aiPlayer);
      if (legalMoves.Count == 0) {
        return null; // No legal moves (Checkmate or Stalemate)
      }

      Move pvMove = bestMove; // Previous best move becomes PV move for ordering
      List<Move> orderedMoves = OrderMoves (legalMoves, pvMove, 0); // Depth 0 for root moves

      int alpha = int.MinValue + 1; // Avoid overflow issues
      int beta = int.MaxValue;
      int highestScore = int.MinValue;
      Move currentBestMove = null;

      // --- Loop through moves at the root (depth 0) ---
      foreach (var move in orderedMoves) {

        // === VALIDATION BEFORE MakeMove ===
        if (!engine.ValidateBoardState($"GetBestMove: Before MakeMove {move.From}->{move.To} (Depth {currentDepth})")) {
             GD.PrintErr($"AI GetBestMove: Board state invalid BEFORE MakeMove. Skipping move.");
             continue; // Skip this move if state is bad
        }
        // =================================

        engine.MakeMove (move); // Use the main MakeMove for the actual search start

        // === VALIDATION AFTER MakeMove ===
        // if (!engine.ValidateBoardState($"GetBestMove: After MakeMove {move.From}->{move.To} (Depth {currentDepth})")) {
        //      GD.PrintErr($"AI GetBestMove: Board state invalid AFTER MakeMove. MakeMove likely bugged.");
        // }
        // ================================

        // Call Negamax for the next level down
        int score = -Negamax (currentDepth - 1, -beta, -alpha, GetOpponent (aiPlayer));

        // === VALIDATION BEFORE UndoMove ===
        // if (!engine.ValidateBoardState($"GetBestMove: Before UndoMove {move.From}->{move.To} (Depth {currentDepth})")) {
        //      GD.PrintErr($"AI GetBestMove: Board state invalid BEFORE UndoMove. Negamax call likely corrupted state.");
        // }
        // =================================

        engine.UndoMove (); // Use the main UndoMove, relies on engine's history stack

        // === VALIDATION AFTER UndoMove ===
        if (!engine.ValidateBoardState($"GetBestMove: After UndoMove {move.From}->{move.To} (Depth {currentDepth})")) {
             GD.PrintErr($"AI GetBestMove: Board state invalid AFTER UndoMove. UndoMove likely bugged.");
             // If state is invalid here, subsequent moves in this loop might fail
        }
        // ===============================


        if (score > highestScore) {
          highestScore = score;
          currentBestMove = move;

          // Update history heuristic for good quiet moves
          if (move.CapturedPiece == null) {
             // Ensure indices are within bounds
             if (move.From.X >= 0 && move.From.X < engine.BoardWidth && move.From.Y >= 0 && move.From.Y < engine.BoardHeight) {
                 historyHeuristic[(int) move.From.X, (int) move.From.Y] += currentDepth * currentDepth;
             }
          }
        }

        // Update alpha (no beta update needed at root, as we check all moves)
        alpha = Math.Max (alpha, score);

        // Note: Alpha-beta pruning doesn't typically happen *at the root* in this manner,
        // but the alpha update is correct for tracking the best score found so far.
      } // End foreach move

      // Update the best move found during this iteration
      if (currentBestMove != null) {
        bestMove = currentBestMove;
        bestScore = highestScore;
      } else {
        // Handle case where no move improved the score (shouldn't happen if legalMoves > 0)
        // If bestMove is still null, just pick the first legal move?
        if (bestMove == null && orderedMoves.Count > 0) {
            bestMove = orderedMoves[0];
            GD.Print($"Warning: No improving move found at depth {currentDepth}, using first ordered move.");
        }
      }

      GD.Print ($"Depth {currentDepth}: Best move {bestMove?.From} to {bestMove?.To}, score: {bestScore}, nodes: {nodesSearched}");

      // Optional: Add time limit check here to break early if needed

    } // End iterative deepening loop

    GD.Print ($"Total nodes searched: {nodesSearched}");
    return bestMove; // Return the best move found from the deepest completed iteration
  }

  // --- Make sure Negamax also has the validation calls ---
  private int Negamax (int depth, int alpha, int beta, PlayerColor playerColor) {
    nodesSearched++;
    long zobristKey = 0; // CalculateZobristKey(); // Implement Zobrist hashing if used

    // --- Transposition Table Lookup ---
    Move ttMove = null;
    // if (transpositionTable.ContainsKey(zobristKey)) { ... } // Add TT logic back if using

    // --- Base Case: Depth Limit ---
    if (depth <= 0) {
      return QuiescenceSearch (alpha, beta, playerColor);
    }

    // --- Generate and Order Moves ---
    List<Move> legalMoves = engine.GenerateAllLegalMoves (playerColor);
    if (legalMoves.Count == 0) {
      if (engine.IsInCheck(playerColor)) return -10000 + (maxDepth - depth); // Checkmate
      else return 0; // Stalemate
    }
    List<Move> orderedMoves = OrderMoves(legalMoves, ttMove, depth);


    // --- Search Moves ---
    int bestScore = int.MinValue; // Use lower bound for Negamax
    Move bestMove = null;

    foreach (var move in orderedMoves) {

        // === VALIDATION BEFORE MakeMove ===
        if (!engine.ValidateBoardState($"Negamax: Before MakeMove {move.From}->{move.To} (Depth {depth})")) {
             GD.PrintErr($"AI Negamax: Board state invalid BEFORE MakeMove. Aborting branch?");
             // continue; // Or return a score?
        }
        // =================================

        engine.MakeMove (move); // Use main MakeMove for simulation

        // === VALIDATION AFTER MakeMove ===
        // if (!engine.ValidateBoardState($"Negamax: After MakeMove {move.From}->{move.To} (Depth {depth})")) { ... }
        // ================================

        int score = -Negamax (depth - 1, -beta, -alpha, GetOpponent (playerColor));

        // === VALIDATION BEFORE UndoMove ===
        // if (!engine.ValidateBoardState($"Negamax: Before UndoMove {move.From}->{move.To} (Depth {depth})")) { ... }
        // =================================

        engine.UndoMove (); // Use main UndoMove

        // === VALIDATION AFTER UndoMove ===
        if (!engine.ValidateBoardState($"Negamax: After UndoMove {move.From}->{move.To} (Depth {depth})")) {
             GD.PrintErr($"AI Negamax: Board state invalid AFTER UndoMove. UndoMove likely bugged.");
        }
        // ===============================


        // --- Score Update & Pruning ---
        if (score > bestScore) {
            bestScore = score;
            bestMove = move; // Track best move for TT storage
        }
        alpha = Math.Max(alpha, score); // Update alpha (fail-soft)
        if (alpha >= beta) {
            // Beta cutoff (Fail-High)
            if (move.CapturedPiece == null) AddKillerMove(move, depth); // Store killer move
            // StoreTranspositionEntry(zobristKey, bestScore, depth, TranspositionFlag.LowerBound, bestMove); // Add TT logic
            return beta; // Return beta on cutoff
        }
    } // End foreach move

    // --- Store Transposition Table Entry ---
    // TranspositionFlag flag = (bestScore > initialAlpha) ? TranspositionFlag.Exact : TranspositionFlag.UpperBound; // Determine flag based on original alpha
    // StoreTranspositionEntry(zobristKey, bestScore, depth, flag, bestMove); // Add TT logic

    return bestScore; // Or return alpha if using fail-soft alpha-beta
  }

  // --- Make sure QuiescenceSearch also has validation if it uses Make/Undo ---
  private int QuiescenceSearch (int alpha, int beta, PlayerColor playerColor) {
    nodesSearched++;

    // --- Stand Pat Score ---
    int standPat = EvaluatePosition (playerColor);
    if (standPat >= beta) return beta; // Fail high
    if (standPat > alpha) alpha = standPat; // Update alpha

    // --- Generate and Order Captures ---
    List<Move> captures = GetCaptureMoves (playerColor); // Generate only captures
    captures = OrderMoves (captures, null, 0, true); // Order captures (depth 0 okay here)

    // --- Search Captures ---
    foreach (var move in captures) {

        // === VALIDATION BEFORE MakeMove ===
        if (!engine.ValidateBoardState($"QSearch: Before MakeMove {move.From}->{move.To}")) {
             GD.PrintErr($"AI QSearch: Board state invalid BEFORE MakeMove.");
             // continue;
        }
        // =================================

        engine.MakeMove (move); // Use main MakeMove

        // === VALIDATION AFTER MakeMove ===
        // if (!engine.ValidateBoardState($"QSearch: After MakeMove {move.From}->{move.To}")) { ... }
        // ================================

        int score = -QuiescenceSearch (-beta, -alpha, GetOpponent (playerColor));

        // === VALIDATION BEFORE UndoMove ===
        // if (!engine.ValidateBoardState($"QSearch: Before UndoMove {move.From}->{move.To}")) { ... }
        // =================================

        engine.UndoMove (); // Use main UndoMove

        // === VALIDATION AFTER UndoMove ===
        if (!engine.ValidateBoardState($"QSearch: After UndoMove {move.From}->{move.To}")) {
             GD.PrintErr($"AI QSearch: Board state invalid AFTER UndoMove.");
        }
        // ===============================


        // --- Score Update & Pruning ---
        if (score >= beta) return beta; // Fail high (beta cutoff)
        if (score > alpha) alpha = score; // Update alpha
    }

    return alpha; // Return alpha (best score found or initial stand-pat alpha)
  }

  // ... other ChessAI methods (OrderMoves, EvaluatePosition, etc.) ...

  private List<Move> GetCaptureMoves (PlayerColor playerColor) {
    List<Move> allMoves = engine.GenerateAllLegalMoves (playerColor);
    return allMoves.Where (move =>
      engine.GetPiece ((int) move.To.X, (int) move.To.Y) != null).ToList ();
  }

  // Order moves based on heuristics for better pruning
  private List<Move> OrderMoves (List<Move> moves, Move ttMove, int depth, bool capturesOnly = false) {
    List<MoveScore> scoredMoves = new List<MoveScore> ();

    foreach (var move in moves) {
      int score = 0;

      // 1. Transposition table move gets highest priority
      if (ttMove != null && move.From == ttMove.From && move.To == ttMove.To) {
        score += 10000;
      }

      ChessPiece movingPiece = engine.GetPiece ((int) move.From.X, (int) move.From.Y);
      ChessPiece capturedPiece = engine.GetPiece ((int) move.To.X, (int) move.To.Y);

      // 2. MVV-LVA (Most Valuable Victim - Least Valuable Aggressor)
      if (capturedPiece != null) {
        int captureValue = GetPieceValue (capturedPiece.GetPieceType ()) - GetPieceValue (movingPiece.GetPieceType ()) / 10;
        score += captureValue * 100;
      } else if (!capturesOnly) {
        // 3. Killer moves (good non-capturing moves from previous searches)
        if (IsKillerMove (move, depth)) {
          score += 900;
        }

        // 4. History heuristic for quiet moves
        score += historyHeuristic[(int) move.From.X, (int) move.From.Y];

        // 5. Piece-square tables for positional evaluation
        PieceType pieceType = movingPiece.GetPieceType ();
        int toX = (int) move.To.X;
        int toY = aiPlayer == PlayerColor.White ? (int) move.To.Y : 7 - (int) move.To.Y; // Flip for black

        switch (pieceType) {
          case PieceType.Pawn:
            score += PawnTable[toY, toX];
            break;
          case PieceType.Knight:
            score += KnightTable[toY, toX];
            break;
          case PieceType.Bishop:
            score += BishopTable[toY, toX];
            break;
          case PieceType.Rook:
            score += RookTable[toY, toX];
            break;
          case PieceType.Queen:
            score += QueenTable[toY, toX];
            break;
          case PieceType.King:
            // Use different tables for middle/end game
            bool isEndgame = IsEndgame ();
            if (isEndgame) {
              score += KingEndGameTable[toY, toX];
            } else {
              score += KingMiddleGameTable[toY, toX];
            }
            break;
        }
      }

      scoredMoves.Add (new MoveScore (move, score));
    }

    // Sort moves by score in descending order
    return scoredMoves.OrderByDescending (m => m.Score).Select (m => m.Move).ToList ();
  }

  // Check if the position is an endgame
  private bool IsEndgame () {
    int pieceCount = 0;
    bool queenPresent = false;

    for (int x = 0; x < 8; x++) {
      for (int y = 0; y < 8; y++) {
        ChessPiece piece = engine.GetPiece (x, y);
        if (piece != null && piece.GetPieceType () != PieceType.King) {
          pieceCount++;
          if (piece.GetPieceType () == PieceType.Queen) {
            queenPresent = true;
          }
        }
      }
    }

    // Consider it endgame if there are few pieces left or no queens
    return pieceCount <= 10 || !queenPresent;
  }

  // Check if a move is in the killer move table
  private bool IsKillerMove (Move move, int depth) {
    for (int i = 0; i < 2; i++) {
      Move killer = killerMoves[depth * 2 + i];
      if (killer != null && move.From == killer.From && move.To == killer.To) {
        return true;
      }
    }
    return false;
  }

  // Add a move to the killer move table
  private void AddKillerMove (Move move, int depth) {
    if (killerMoves[depth * 2] == null ||
      (killerMoves[depth * 2].From != move.From || killerMoves[depth * 2].To != move.To)) {
      // Shift the existing killer move
      killerMoves[depth * 2 + 1] = killerMoves[depth * 2];
      killerMoves[depth * 2] = move;
    }
  }

  // Store a position in the transposition table
  private void StoreTranspositionEntry (long key, int score, int depth, TranspositionFlag flag, Move bestMove) {
    // Prevent table from growing too large
    if (transpositionTable.Count >= MAX_TABLE_SIZE) {
      transpositionTable.Clear (); // Simple approach - clear all entries
    }

    transpositionTable[key] = new TranspositionEntry (score, depth, flag, bestMove);
  }

  // Calculate zobrist key for the current position
  private long CalculateZobristKey () {
    // Simple hash function for the current implementation
    long hash = 0;

    for (int x = 0; x < 8; x++) {
      for (int y = 0; y < 8; y++) {
        ChessPiece piece = engine.GetPiece (x, y);
        if (piece != null) {
          int pieceIndex = (int) piece.GetPieceType ();
          int colorIndex = piece.GetColor () == PlayerColor.White ? 0 : 1;
          long pieceHash = ((long) pieceIndex << 1 | colorIndex) * 73;
          hash ^= pieceHash << (x * 8 + y);
        }
      }
    }

    return hash;
  }

  // Evaluate the current position from the perspective of the given player
  private int EvaluatePosition (PlayerColor playerColor) {
    int score = 0;
    bool isEndgame = IsEndgame ();

    // Material evaluation
    for (int x = 0; x < 8; x++) {
      for (int y = 0; y < 8; y++) {
        ChessPiece piece = engine.GetPiece (x, y);
        if (piece != null) {
          int value = pieceValues[(int) piece.GetPieceType ()];
          if (piece.GetColor () == playerColor) {
            score += value;

            // Positional evaluation
            int row = piece.GetColor () == PlayerColor.White ? y : 7 - y;
            int col = x;

            switch (piece.GetPieceType ()) {
              case PieceType.Pawn:
                score += PawnTable[row, col];
                break;
              case PieceType.Knight:
                score += KnightTable[row, col];
                break;
              case PieceType.Bishop:
                score += BishopTable[row, col];
                break;
              case PieceType.Rook:
                score += RookTable[row, col];
                break;
              case PieceType.Queen:
                score += QueenTable[row, col];
                break;
              case PieceType.King:
                if (isEndgame) {
                  score += KingEndGameTable[row, col];
                } else {
                  score += KingMiddleGameTable[row, col];
                }
                break;
            }
          } else {
            score -= value;

            // Positional evaluation for opponent
            int row = piece.GetColor () == PlayerColor.White ? y : 7 - y;
            int col = x;

            switch (piece.GetPieceType ()) {
              case PieceType.Pawn:
                score -= PawnTable[row, col];
                break;
              case PieceType.Knight:
                score -= KnightTable[row, col];
                break;
              case PieceType.Bishop:
                score -= BishopTable[row, col];
                break;
              case PieceType.Rook:
                score -= RookTable[row, col];
                break;
              case PieceType.Queen:
                score -= QueenTable[row, col];
                break;
              case PieceType.King:
                if (isEndgame) {
                  score -= KingEndGameTable[row, col];
                } else {
                  score -= KingMiddleGameTable[row, col];
                }
                break;
            }
          }
        }
      }
    }

    // Additional evaluation factors
    int mobility = EvaluateMobility (playerColor);
    score += mobility;

    // King safety
    int kingSafety = EvaluateKingSafety (playerColor);
    score += kingSafety;

    // Center control
    int centerControl = EvaluateCenterControl (playerColor);
    score += centerControl;

    return score;
  }

  // Helper function to get opponent color
  private PlayerColor GetOpponent (PlayerColor player) {
    return player == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
  }

  // Check if player is in checkmate
  private bool IsCheckmate (PlayerColor player) {
    if (!IsInCheck (player)) {
      return false;
    }

    return engine.GenerateAllLegalMoves (player).Count == 0;
  }

  // Check if player is in stalemate
  private bool IsStalemate (PlayerColor player) {
    if (IsInCheck (player)) {
      return false;
    }

    return engine.GenerateAllLegalMoves (player).Count == 0;
  }

  // Check if player is in check
  private bool IsInCheck (PlayerColor player) {
    // Find the king
    ChessPiece king = null;
    Vector2 kingPosition = new Vector2 ();

    for (int x = 0; x < 8; x++) {
      for (int y = 0; y < 8; y++) {
        ChessPiece piece = engine.GetPiece (x, y);
        if (piece != null && piece.GetPieceType () == PieceType.King && piece.GetColor () == player) {
          king = piece;
          kingPosition = new Vector2 (x, y);
          break;
        }
      }
      if (king != null) break;
    }

    if (king == null) {
      return false; // No king found (shouldn't happen in a valid chess position)
    }

    // Check if any opponent piece can capture the king
    PlayerColor opponent = GetOpponent (player);
    List<Move> opponentMoves = engine.GenerateAllLegalMoves (opponent);

    foreach (var move in opponentMoves) {
      if (move.To == kingPosition) {
        return true;
      }
    }

    return false;
  }

  // Evaluate mobility (number of legal moves)
  private int EvaluateMobility (PlayerColor player) {
    int mobility = engine.GenerateAllLegalMoves (player).Count;
    int opponentMobility = engine.GenerateAllLegalMoves (GetOpponent (player)).Count;

    return (mobility - opponentMobility) * 5; // Multiply by a small factor to weight mobility
  }

  // Evaluate king safety
  private int EvaluateKingSafety (PlayerColor player) {
    int safety = 0;
    Vector2 kingPos = new Vector2 ();

    // Find the king
    for (int x = 0; x < 8; x++) {
      for (int y = 0; y < 8; y++) {
        ChessPiece piece = engine.GetPiece (x, y);
        if (piece != null && piece.GetPieceType () == PieceType.King && piece.GetColor () == player) {
          kingPos = new Vector2 (x, y);
          break;
        }
      }
    }

    // Check pawn shield for the king
    int pawnShieldCount = 0;
    int direction = player == PlayerColor.White ? -1 : 1; // Direction based on player color

    for (int offset = -1; offset <= 1; offset++) {
      int pawnX = (int) kingPos.X + offset;
      int pawnY = (int) kingPos.Y + direction;

      if (pawnX >= 0 && pawnX < 8 && pawnY >= 0 && pawnY < 8) {
        ChessPiece piece = engine.GetPiece (pawnX, pawnY);
        if (piece != null && piece.GetPieceType () == PieceType.Pawn && piece.GetColor () == player) {
          pawnShieldCount++;
        }
      }
    }

    safety += pawnShieldCount * 10;

    // Penalize if king is in the center during the opening or middlegame
    if (!IsEndgame ()) {
      int distFromCenter = Math.Abs (3 - (int) kingPos.X) + Math.Abs (3 - (int) kingPos.Y);
      if (distFromCenter < 3) {
        safety -= (3 - distFromCenter) * 15;
      }
    }

    return safety;
  }

  // Evaluate center control
  private int EvaluateCenterControl (PlayerColor player) {
    int centerControl = 0;

    // Define the center squares
    int[] centerX = { 3, 4, 3, 4 };
    int[] centerY = { 3, 3, 4, 4 };

    for (int i = 0; i < 4; i++) {
      ChessPiece piece = engine.GetPiece (centerX[i], centerY[i]);
      if (piece != null) {
        if (piece.GetColor () == player) {
          centerControl += 10;
        } else {
          centerControl -= 10;
        }
      }

      // Also evaluate squares that attack the center
      foreach (PlayerColor color in Enum.GetValues (typeof (PlayerColor))) {
        List<Move> moves = engine.GenerateAllLegalMoves (color);
        foreach (var move in moves) {
          if (IsInCenter ((int) move.To.X, (int) move.To.Y)) {
            if (color == player) {
              centerControl += 5;
            } else {
              centerControl -= 5;
            }
          }
        }
      }
    }

    return centerControl;
  }

  // Helper method to check if a position is in the center
  private bool IsInCenter (int x, int y) {
    return (x >= 2 && x <= 5 && y >= 2 && y <= 5);
  }

  // Get piece value for a piece type
  private int GetPieceValue (PieceType pieceType) {
    return pieceValues[(int) pieceType];
  }

  // Dynamic depth adjustment based on position complexity
  public int AdjustDepthForPosition () {
    int baseDepth = maxDepth;
    bool isEndgame = IsEndgame ();

    // In endgames, we can search deeper
    if (isEndgame) {
      baseDepth += 1;
    }

    // If in check, search deeper
    if (IsInCheck (aiPlayer)) {
      baseDepth += 1;
    }

    // If few pieces on board, search deeper
    int pieceCount = CountPieces ();
    if (pieceCount < 10) {
      baseDepth += 1;
    }

    return Math.Min (baseDepth, 6); // Cap at reasonable depth
  }

  // Count total pieces on board
  private int CountPieces () {
    int count = 0;
    for (int x = 0; x < 8; x++) {
      for (int y = 0; y < 8; y++) {
        if (engine.GetPiece (x, y) != null) {
          count++;
        }
      }
    }
    return count;
  }

  // Detect repetition of positions (simple implementation)
  private bool IsRepetition () {
    // Would need to track positions history for real implementation
    // This is a placeholder for the concept
    return false;
  }

  // Reset the AI state
  public void Reset () {
    transpositionTable.Clear ();
    killerMoves = new Move[maxDepth * 2];
    historyHeuristic = new int[8, 8];
  }
}