using System;
using System.Collections.Generic;
using Godot;
public class ChessAI {
  private ChessEngine engine;
  private PlayerColor aiPlayer;
  private int maxDepth;

  public ChessAI (ChessEngine engine, PlayerColor aiPlayer, int maxDepth = 3) {
    this.engine = engine;
    this.aiPlayer = aiPlayer;
    this.maxDepth = maxDepth;
  }

  public Move GetBestMove () {
    int bestScore = int.MinValue;
    Move bestMove = null;

    List<Move> legalMoves = engine.GenerateAllLegalMoves (aiPlayer);
    foreach (var move in legalMoves) {
      ChessPiece capturedPiece = engine.GetPiece ((int) move.To.X, (int) move.To.Y);
      engine.MakeMove (new Move (move.From, move.To, capturedPiece));
      int score = Minimax (maxDepth - 1, int.MinValue, int.MaxValue, false);
      engine.UndoMove (move);
      if (score > bestScore) {
        bestScore = score;
        bestMove = move;
      }
    }

    return bestMove;
  }

  private int Minimax (int depth, int alpha, int beta, bool isMaximizingPlayer) {
    if (depth == 0 /* || engine.IsGameOver ()*/ ) {
      return engine.EvaluateBoard (aiPlayer);
    }

    PlayerColor currentPlayer = isMaximizingPlayer ? aiPlayer : GetOpponent (aiPlayer);
    List<Move> legalMoves = engine.GenerateAllLegalMoves (currentPlayer);

    if (isMaximizingPlayer) {
      int maxEval = int.MinValue;
      foreach (var move in legalMoves) {
        engine.MakeMove (move);
        int eval = Minimax (depth - 1, alpha, beta, false);
        engine.UndoMove (move);
        maxEval = Math.Max (maxEval, eval);
        alpha = Math.Max (alpha, eval);
        if (beta <= alpha)
          break;
      }
      return maxEval;
    } else {
      int minEval = int.MaxValue;
      foreach (var move in legalMoves) {
        engine.MakeMove (move);
        int eval = Minimax (depth - 1, alpha, beta, true);
        engine.UndoMove (move);
        minEval = Math.Min (minEval, eval);
        beta = Math.Min (beta, eval);
        if (beta <= alpha)
          break;
      }
      return minEval;
    }
  }

  private PlayerColor GetOpponent (PlayerColor player) {
    return player == PlayerColor.White ? PlayerColor.Black : PlayerColor.White;
  }
}