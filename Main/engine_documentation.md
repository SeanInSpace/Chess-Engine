 # Chess Engine Documentation

## Overview

This document provides an in-depth analysis of the chess engine project, covering its design and implementation details. The engine is implemented in C# using Godot Engine. It includes features for board representation, piece movement logic, basic AI, and UI elements.

## Core Classes

### ChessEngine

- **Description:** The main orchestrator of the chess game. It manages the game state, board representation, piece creation, player turns, and AI integration.
- **Responsibilities:**
    - Initializes and sets up the game.
    - Parses FEN notation to set up the initial board state.
    - Creates and manages `ChessPiece` objects.
    - Handles player turns and switching between players.
    - Integrates with `ChessAI` to enable AI opponents.
    - Implements move execution and undo functionality.
    - Generates legal moves for pieces.
    - Evaluates the board state for AI decision-making.
- **Member Variables:**
    - `bitboard`: A `Bitboard` instance for efficient board representation.
    - `board`: A 2D array of `ChessPiece` objects representing the board.
    - `currentPlayer`:  Indicates the current player's color (`PlayerColor.White` or `PlayerColor.Black`).
    - `startingFEN`:  A string representing the initial board setup in Forsyth-Edwards Notation (FEN).
    - `whiteAI`, `blackAI`: Instances of `ChessAI` for white and black AI players.
- **Key Methods:**
    - `CreateStartingLayout()`:  Sets up the board with pieces based on the `startingFEN`.
    - `MovePiece(int fromX, int fromY, int toX, int toY)`:  Moves a piece from one position to another.
    - `SwitchPlayer()`:  Changes the `currentPlayer`.
    - `GetPossiblePieceMoves(ChessPiece piece)`:  Returns a list of valid moves for a given piece.
    - `EvaluateBoard(PlayerColor aiPlayer)`:  Evaluates the current board state for the AI.

### ChessBoard

- **Description:**  Responsible for rendering the visual chessboard and handling user interactions with the board.
- **Responsibilities:**
    - Creates and displays the squares of the chessboard using `ColorRect` nodes.
    - Handles mouse input events on squares to detect user clicks.
    - Highlights squares to provide visual feedback.
- **Member Variables:**
    - `Width`, `Height`:  Dimensions of the chessboard in squares.
    - `darkSquareColor`, `lightSquareColor`: Colors for dark and light squares.
    - `SquareSize`: Constant defining the size of each square in pixels.
- **Key Methods:**
    - `Initialize(int width, int height, ChessEngine engine)`: Initializes the chessboard with given dimensions and a reference to the `ChessEngine`.
    - `CreateSquares()`:  Generates `ColorRect` nodes for each square.
    - `HandleSquareInput(InputEvent @event)`:  Handles mouse click events on squares.
    - `HighlightSquareAtPosition(Vector2 boardPosition)`: Highlights a square at a given board position.

### ChessPiece

- **Description:** Abstract base class for all chess pieces (Pawn, Rook, Knight, Bishop, Queen, King). Defines common properties and behaviors for chess pieces.
- **Responsibilities:**
    - Represents a chess piece with its type, color, and position.
    - Loads piece textures.
    - Manages allowed moves for each piece type.
    - Provides a base implementation for move validation.
- **Member Variables:**
    - `type`:  `PieceType` enum indicating the type of piece (Pawn, Rook, etc.).
    - `color`:  `PlayerColor` enum indicating the color of the piece (White or Black).
    - `position`:  `Vector2` representing the piece's position on the board.
    - `engine`:  Reference to the `ChessEngine` instance.
    - `allowedMoves`:  List of `IMove` interfaces representing the allowed moves for the piece.
- **Key Methods:**
    - `FromFENChar(char c, Vector2 position, ChessEngine engine)`:  Static factory method to create a `ChessPiece` instance from a FEN character.
    - `GetPieceType()`, `GetColor()`, `GetBoardPosition()`: Accessors for piece properties.
    - `CanMoveTo(Vector2 newPosition)`:  Checks if the piece can move to a given position.
    - `GetPossibleMoves(ChessEngine engine, Vector2 currentPosition)`:  Abstract method to be implemented by derived classes to return a list of possible moves for the piece.

### Bitboard

- **Description:** A class for efficient representation of the chessboard state using bitboards.
- **Responsibilities:**
    - Stores the positions of pieces on the board using bitboards.
    - Provides methods to check for piece occupancy and manipulate bitboards.
- **Member Variables:**
    - `Width`, `Height`: Dimensions of the chessboard.
    - `pieces`: A nested dictionary to store bitboards for each player and piece type.
- **Key Methods:**
    - `HasAnyPiece(int x, int y, PlayerColor player)`: Checks if any piece of the given player occupies the square (x, y).
    - `SetPiece(int x, int y, PieceType type, PlayerColor player)`: Sets a piece of the given type and player at (x, y).
    - `ClearPosition(int x, int y, PlayerColor player)`: Clears any piece at (x, y) for the given player.
    - `HasPiece(int x, int y, PieceType type, PlayerColor player)`: Checks if a specific piece type of the given player is at (x, y).
    - `GeneratePawnMoves(int x, int y, PlayerColor player)`: Generates possible pawn moves (partially implemented).
    - `GetPieceColor(int x, int y)`: Returns the color of the piece at (x, y).

### Move Logic (IMove and Implementations)

- **Description:** Defines the logic for different types of chess moves. Uses interfaces and concrete classes to represent move validation and calculation.
- **Interfaces:**
    - `IMove`: Base interface for all moves, defines `IsValidMove` and `CalculateMoveOffsets`.
    - `IMoveWithTargets`: Extends `IMove` for moves with target squares, defines `CalculateMoveTargets`.
- **Implementations:**
    - `ForwardMove`:  Implements forward pawn movement to empty squares.
    - `DiagonalMove`: Implements diagonal movement to empty squares (used by Bishops and Queens).
    - `DiagonalCapture`: Implements diagonal capture moves (used by Bishops and Queens to capture opponent pieces diagonally).
    - `LMove`: Implements L-shaped movement for knights.
    - `ForwardDiagonalCapture`: Implements forward diagonal capture moves for pawns, specifically to capture opponent pieces diagonally in front.
    - `HorizontalCapture`: Intended to implement horizontal capture moves (for Rooks and Queens). Implements horizontal capture moves, including path obstruction and opponent piece validation.
    - `HorizontalMove`: Implements horizontal movement to empty squares (used by Rooks and Queens). Includes path obstruction checks.
    - `InitialForwardVerticalMove`: Implements the initial two-square forward move for pawns. Allows pawns to move two squares forward on their first move.
    - `LCapture`: Implements L-shaped capture moves for knights, allowing them to capture opponent pieces with an L-shaped move.
    - `OrthogonalCapture`: Implements orthogonal (horizontal and vertical) capture moves (for Rooks and Queens). Includes path obstruction checks and validates capture of opponent pieces.
    - `OrthogonalMove`: Implements orthogonal (horizontal and vertical) movement to empty squares (for Rooks and Queens). Includes path obstruction checks.
    - `VerticalCapture`: Intended to implement vertical capture moves (for Rooks and Queens). Implements vertical capture moves, including path obstruction and opponent piece validation.
    - `VerticalMove`: Implements vertical movement to empty squares (for Rooks and Queens). Includes path obstruction checks.
    - (Other move implementations like `Capture` moves, etc., will be documented as analyzed).