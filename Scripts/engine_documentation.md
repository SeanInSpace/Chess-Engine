# Project Documentation: Godot Chess Engine

## README.md

### Project Overview

**Purpose:** This project is a chess game engine implemented using the Godot Engine and C#. It features a core chess logic engine, a visual chessboard representation, piece movement rules, user interaction handling, camera controls, and an AI opponent.

**High-Level Architecture:**

```
+---------------------+      +---------------------+      +--------------------+
|     MainMenu.cs     |----->|   ChessEngine.cs    |<---->|     ChessAI.cs     |
| (UI State Machine)  |      | (Game Orchestrator) |      | (AI Logic/Search)  |
+---------------------+      +----------+----------+      +--------------------+
                                        |
                                        | Controls / Uses
                                        V
      +-----------------------+-----------------------+----------------------+
      |                       |                       |                      |
+-----+-----------+     +-----+----------+      +-----+----------+     +-----+-------------+
| ChessBoard.cs   |<--->| SquareTile.tscn |      |  Bitboard.cs   |     | ChessPiece.cs   |
| (Visual Board,  |     | (Visual Square) |      | (Logical State)|     | (Abstract Piece)  |
| Input Handling) |     +-----------------+      +----------------+     +--------+--------+
+-----------------+                                                           | Has Subclasses
      |                                                                         V
      | Uses / Controls                                           +--------------------------+
      V                                                           | Pawn, Rook, Knight, etc. |
+---------------------+     +-----------------+                   +--------------------------+
| CameraController.cs |     |    Move.cs      |                       | Uses Move Logic
| (View Management) |     | (Move Action)   |                       V
+---------------------+     +-----------------+             +--------------------------+
                                                            | IMove Implementations    |
                                                            | (DiagonalMove, LMove...) |
                                                            +--------------------------+
```

* **`ChessEngine`**: Central coordinator for game logic, state management, turn progression, move validation, and AI interaction.
* **`ChessBoard`**: Manages the visual grid, user input (clicks), piece selection, and highlighting valid moves.
* **`Bitboard`**: Represents the board state efficiently using bit manipulation for fast lookups.
* **`ChessPiece` (and subclasses)**: Define individual piece types, their appearance, and allowed movement patterns via `IMove` implementations.
* **`IMove` (and implementations)**: Define specific movement/capture rules (e.g., diagonal, L-shape, pawn forward).
* **`ChessAI`**: Implements the computer opponent using a search algorithm (Negamax) with optimizations.
* **`CameraController`**: Controls the camera's zoom and position relative to the board.
* **`MainMenu`**: Handles the initial menu screen and game state transitions.
* **UI Scripts**: Support debugging and AI toggling.

**Main Workflows:**
1.  **Initialization**: `ChessEngine` parses FEN, sets up `Bitboard` and logical `board[][]`, creates visual `ChessBoard` tiles, and places `ChessPiece` sprites.
2.  **Player Turn**: User clicks a square (`ChessBoard`). If selecting own piece, highlight possible moves (`ChessEngine` -> `ChessPiece` -> `IMove`). If selecting destination, `ChessBoard` sends `RequestMove` to `ChessEngine`. `ChessEngine` validates (simulates move, checks `IsInCheck`), executes `ExecuteMove` (updates `Bitboard`, `board[][]`, piece sprite position), checks for game end conditions (checkmate/stalemate), and switches player.
3.  **AI Turn**: `ChessEngine` detects it's AI's turn, calls `ChessAI.GetBestMove()`. `ChessAI` performs iterative deepening Negamax search, evaluating positions and using optimizations. `ChessAI` returns best `Move`. `ChessEngine` calls `RequestMove` with the AI's move.

**Tech Stack & Requirements:**
* Engine: Godot Engine 4.4 stable mono
* Language: C#
* Core Logic: Custom chess engine implementation.
* External Services: None apparent.
* Runtime Requirements: Godot Engine installation with C# support.

---

## modules/Engine.md

### `ChessEngine.cs`

**Summary:** Orchestrates the entire chess game, managing state, turns, rules, and AI interaction.

**Public APIs:**
* `GetBitboard()`: Returns the current `Bitboard` instance.
* `GetCurrentPlayer()`: Returns the `PlayerColor` whose turn it is.
* `IsAIThinking()`: Returns `true` if the AI is currently calculating a move.
* `BoardWidth`, `BoardHeight`: Getters for board dimensions.
* `GetPiece(int x, int y)`: Returns the `ChessPiece` at the given coordinates or null.
* `RequestMove(int fromX, int fromY, int toX, int toY)`: Attempts to perform a player move after validation; returns `true` if successful.
* `MakeMove(Move move)`: *Internal use (AI simulation)* Executes a move logically on the board state.
* `UndoMove()`: *Internal use (AI simulation)* Reverts the last logical move.
* `GenerateAllLegalMoves(PlayerColor player)`: Generates a list of all valid `Move` objects for the given player.
* `GetPossiblePieceMovesI(ChessPiece piece)`: Gets all legal target squares (`Vector2I`) for a specific piece.
* `IsInCheck(PlayerColor player)`: Checks if the specified player is currently in check.
* `ValidateBoardState(string context)`: Debug helper to check consistency between `board[][]` and `Bitboard`.
* `EvaluateBoard(PlayerColor aiPlayer)`: *Internal use (AI)* Basic board evaluation based on material count.

**Critical Internal Helpers:**
* `ExecuteMove(...)`: Applies a validated move to the board state and visual pieces.
* `SwitchPlayer()`: Changes the `currentPlayer`.
* `IsMoveLegal(...)`: Simulates a move and checks if it leaves the king in check.
* `GetPseudoLegalMovesI(...)`: Generates moves based only on piece rules, without checking for check.
* `FindKing(...)`: Locates the king of a given color.
* `CreateStartingLayout()`, `CreatePieceSprites()`: Initialize board from FEN.
* `MoveAI()`: Asynchronous method to trigger AI calculation and execution.

**Cross-links:** `ChessBoard`, `Bitboard`, `ChessPiece`, `ChessAI`, `Move`, `IMove`

### `Bitboard.cs`

**Summary:** Represents the board state using 64-bit integers for efficient piece location queries.

**Public APIs:**
* `Width`, `Height`: Getters for board dimensions.
* `HasAnyPiece(int x, int y, PlayerColor player)`: Checks if the specified player has *any* piece on the square.
* `SetPiece(int x, int y, PieceType type, PlayerColor player)`: Places a piece of a specific type/color on the square (updates bitboard).
* `ClearPosition(int x, int y, PlayerColor player)`: Removes any piece of the specified player from the square (updates bitboard).
* `HasPiece(int x, int y, PieceType type, PlayerColor player)`: Checks if a *specific* piece type/color is on the square.
* `GetPieceColor(int x, int y)`: Returns the color of the piece on the square, or a default if empty.

**Cross-links:** `ChessEngine`, `ChessPiece`, `IMove` implementations

### `ChessAI.cs`

**Summary:** Implements the chess AI using Negamax search with various optimizations.

**Public APIs:**
* `ChessAI(ChessEngine engine, PlayerColor aiPlayer, int maxDepth)`: Constructor.
* `SetSearchDepth(int depth)`: Adjusts the maximum search depth.
* `GetBestMove()`: Calculates and returns the best `Move` for the AI player in the current position.
* `Reset()`: Clears internal AI state like transposition tables.

**Critical Internal Helpers:**
* `Negamax(...)`: Recursive search function implementing alpha-beta pruning.
* `QuiescenceSearch(...)`: Extends search depth for capture sequences to avoid horizon effect.
* `EvaluatePosition(...)`: Assigns a score to the current board state based on material and positional factors (using piece-square tables).
* `OrderMoves(...)`: Sorts potential moves to improve alpha-beta pruning efficiency (uses MVV-LVA, killer moves, history heuristic).
* `StoreTranspositionEntry(...)`, `CalculateZobristKey()`: Manage the transposition table (caching). *(Note: Zobrist key calculation seems basic/placeholder)*.
* `AddKillerMove(...)`, `IsKillerMove(...)`: Manage killer move heuristic.
* `IsEndgame()`: Heuristic to determine if the game is in an endgame phase (affects King evaluation).

**Cross-links:** `ChessEngine`, `Move`, `ChessPiece`

### `ChessBoard.cs`

**Summary:** Manages the visual chessboard grid, handles user input, and displays piece selections/moves.

**Public APIs:**
* `SquareTileScene` (Export): Scene for individual square tiles.
* `BoardWidth`, `BoardHeight`, `SquarePixelSize` (Export): Configurable board dimensions and appearance.
* `SquareSizeProp`: Getter for `SquarePixelSize`.
* `InitializeBoard(int width, int height)`: Sets up the board dimensions (can override inspector values).
* `SetChessEngine(ChessEngine engine)`: Links the board to the main engine.

**Critical Internal Helpers:**
* `CreateBoardSquares()`: Instantiates and positions `SquareTile` nodes.
* `OnTileClicked(Vector2I gridPosition)`: Handles primary click events for piece selection/move attempts.
* `OnTileRightClicked(Vector2I gridPosition)`: Handles right-click for deselecting pieces.
* `HighlightPossibleMoves(ChessPiece piece)`: Visually marks valid move targets for the selected piece.
* `ResetAllTileHighlights()`: Clears all visual highlights from squares.

**Cross-links:** `ChessEngine`, `ChessPiece`, `SquareTile.tscn`

### `ChessPiece.cs` (and Subclasses)

**Summary:** Abstract base for pieces (`ChessPiece`) and concrete implementations (`Pawn`, `Rook`, etc.) defining piece-specific moves.

**Public APIs (`ChessPiece`):**
* `GetPieceType()`: Returns the `PieceType` enum.
* `GetColor()`: Returns the `PlayerColor` enum.
* `GetBoardPosition()`, `GetBoardPositionI()`: Returns the logical board position (Vector2/Vector2I).
* `UpdatePosition(Vector2/Vector2I newPosition)`: Updates the piece's internal logical position.
* `IncrementMoveCount()`, `DecrementMoveCount()`, `GetMoveCount()`: Manage the number of times the piece has moved (used for castling, pawn initial move).
* `GetAllowedMoves()`: Returns the list of `IMove` logic objects associated with the piece.
* `FromFENChar(char c, Vector2 position, ChessEngine engine)` (static): Creates a `ChessPiece` instance from a FEN character.

**Subclasses (`Pawn`, `Rook`, etc.):**
* Constructor: Initializes the base class and adds the specific `IMove` implementations relevant to that piece type (e.g., `Pawn` adds `ForwardMove`, `InitialForwardVerticalMove`, `ForwardDiagonalCapture`).

**Cross-links:** `ChessEngine`, `Bitboard`, `IMove` implementations

### `IMove.cs` (and Implementations)

**Summary:** Interface (`IMove`) defining movement logic and concrete classes implementing specific chess moves/captures.

**Public APIs (`IMove`):**
* `IsValidMove(Vector2 currentPosition, Vector2 newPosition, Bitboard bitboard, ChessPiece piece, ChessEngine engine)`: Determines if a move from current to new position is valid according to the specific rule, considering board state and piece properties.
* `CalculateMoveOffsets()`: Returns potential direction vectors for the move type (used for generating pseudo-legal moves).

**Implementations (`DiagonalMove`, `OrthogonalCapture`, `LMove`, `ForwardMove`, etc.):**
* Contain logic specific to that move type (e.g., checking diagonal path, L-shape pattern, pawn forward direction, target square occupancy/capture rules).

**Cross-links:** `ChessPiece` subclasses, `ChessEngine`

### Other Modules

* **`MainMenu.cs`**: Handles UI for starting game modes. Uses an enum `MenuState` to manage UI visibility.
* **`CameraController.cs`**: Manages the `Camera2D`, centering on the board, handling zoom (mouse wheel/actions), and panning (middle mouse drag).
* **`Move.cs`**: Simple class representing a completed move action, storing start/end positions and any captured piece.
* **`UI Scripts/*.cs`**: CheckButtons providing simple UI toggles for debugging and enabling/disabling AI players.

---

## decisions.md

### Rationale Behind Design Choices

* **Bitboard Representation**: Chosen for `Bitboard.cs` to allow for very fast checks of square occupancy and piece locations using bitwise operations, which is beneficial for the performance of the AI's move generation and evaluation functions.
* **Modular Move Logic (`IMove`)**: Piece movement rules are encapsulated in separate classes implementing `IMove`. This makes it easier to add new move types or modify existing ones without altering the `ChessPiece` or `ChessEngine` classes significantly.
* **Negamax with Alpha-Beta**: A standard and effective algorithm for game tree search in zero-sum games like chess, implemented in `ChessAI.cs`.
* **AI Optimizations**: Transposition tables, killer moves, MVV-LVA ordering, history heuristic, and quiescence search are included in `ChessAI.cs` to significantly improve search efficiency and AI strength.
* **Move Validation via Simulation**: To ensure a move is fully legal (doesn't leave the king in check), the `ChessEngine` temporarily makes the move, checks the resulting board state, and then undoes the move.
* **Separate Visual (`ChessBoard`) and Logical (`Bitboard`, `board[][]`) State**: Decouples the game logic (`ChessEngine`) from the Godot-specific presentation layer (`ChessBoard`, sprites), improving modularity.
* **FEN Initialization**: Using Forsyth–Edwards Notation allows for standard and flexible setup of initial board positions.
* **Board State Validation (`ValidateBoardState`)**: Added during development to debug and ensure the `Bitboard` and the `ChessPiece[][]` array remain synchronized, which is critical for correct move generation and AI function.

### Trade-offs & Known Limitations

* **AI Performance**: While optimized, the AI search depth is relatively low by default (3). Deeper searches require more computation time. The Zobrist hashing for the transposition table is currently very basic and might not be effective.
* **Game Rules**: Advanced rules like en passant, castling, and promotion are not explicitly implemented in the provided move logic or engine code.
* **`piece.yaml`**: This configuration file exists but doesn't appear to be used by the C# code, leading to redundancy or confusion. Piece moves are hardcoded in the C# constructors.
* **Multiplayer**: Hinted at in `MainMenu` but not implemented in the engine.
* **State Synchronization**: Maintaining consistency between the `Bitboard` and the `board[][]` array in `ChessEngine` requires careful implementation in `MakeMove` and `UndoMove`. Debugging checks (`ValidateBoardState`) were added to catch inconsistencies found during development.

---

## testing.md

### Testing Guide

* **Manual Testing**: The primary way to test is by running the game in the Godot editor.
    * Play moves for both white and black.
    * Toggle the AI on/off for white and black using the UI buttons and observe its behavior.
    * Use the "Debug Move Pieces" toggle to print the bitboard state to the console for verification.
    * Test edge cases: attempting illegal moves, clicking outside the board, deselecting pieces.
    * Monitor console output for errors or warnings, especially regarding move validation or board state consistency.
* **Automated Tests**: No automated unit tests or integration tests are included in the provided codebase. Adding tests (e.g., using NUnit or Godot Unit Test) would be beneficial, especially for:
    * `Bitboard` operations.
    * Individual `IMove` validation logic.
    * `ChessEngine` move validation (`IsMoveLegal`).
    * FEN parsing and board setup.
    * AI evaluation function (`EvaluatePosition`).

### Contribution Guide

* **Coding Conventions**: Follow standard C# Naming Conventions (PascalCase for classes/methods/properties, camelCase for local variables). Adhere to the existing code style.
* **Linting/Formatting**: No specific tools mentioned, but consistent formatting should be maintained.
* **Branching Strategy**: No specific strategy defined. Recommend using feature branches (e.g., `feature/add-castling`, `bugfix/ai-undo-error`) branching off a main development branch (`main` or `develop`) and merging via Pull Requests.
* **Adding Features**:
    1.  Create a new feature branch.
    2.  Implement changes (e.g., add new `IMove` implementation, modify `ChessEngine`).
    3.  If adding new move types, ensure they are added to the relevant `ChessPiece` subclass constructor.
    4.  Test thoroughly (manually, add automated tests if possible).
    5.  Submit a Pull Request for review.

---

## glossary.md

* **AI**: Artificial Intelligence. Refers to the `ChessAI.cs` component that plays against the human player.
* **Bitboard**: A data structure using bits of integer types (usually 64-bit `ulong`) to represent the state of the chessboard efficiently. Each bit corresponds to a square.
* **FEN**: Forsyth–Edwards Notation. A standard text-based format to describe a particular board position in a chess game.
* **Godot**: The game engine used for this project.
* **Move**: Can refer to the `Move.cs` class representing a single action, or the general concept of moving a piece.
* **IMove**: The C# interface defining the contract for different types of piece movements and captures.
* **Negamax**: An algorithm variant based on minimax, commonly used for game tree searching in zero-sum games like chess. Used by the `ChessAI`.
* **Alpha-Beta Pruning**: An optimization technique applied to minimax/negamax search algorithms to reduce the number of nodes evaluated in the game tree.
* **Transposition Table**: A hash table storing previously evaluated game positions and their scores to avoid re-computation during AI search.
* **Killer Moves**: A heuristic in game tree search that prioritizes exploring moves that previously caused a beta cutoff at the same ply depth.
* **MVV-LVA**: Most Valuable Victim - Least Valuable Aggressor. A move ordering heuristic prioritizing captures of high-value pieces by low-value pieces.
* **Piece-Square Tables**: Tables used in AI evaluation that assign bonus/penalty points to pieces based on their position on the board.
* **Quiescence Search**: A search extension applied at the leaves of the main search tree, primarily evaluating captures and other "non-quiet" moves to get a more stable evaluation.
* **Check**: A situation where the king is under immediate attack.
* **Checkmate**: A situation where the king is in check and there are no legal moves to escape. The game ends.
* **Stalemate**: A situation where the player whose turn it is has no legal moves, but their king is *not* in check. The game ends in a draw.
* **Sprite2D**: A Godot node used for displaying 2D textures (used for chess pieces).
* **Node2D**: A base Godot node for 2D elements (used by `ChessEngine`, `ChessBoard`).
* **PackedScene**: A Godot resource representing a saved scene file (`.tscn`), used here for the `SquareTile`.

---

## Needs Attention

* **Unused `piece.yaml`**: The file `Scripts/Engine/Chess Pieces/piece.yaml` exists but its definitions (moves, images) do not seem to be loaded or used by the C# code. Piece moves are defined directly within the `ChessPiece` subclass constructors. This YAML file should either be integrated or removed to avoid confusion.
* **Missing Game Rules**: Critical chess rules like Castling, En Passant, and Pawn Promotion are not implemented in the provided `IMove` or `ChessEngine` logic.
* **Multiplayer Stub**: The `MainMenu.cs` includes a state for Multiplayer, but no supporting network code or logic exists in the engine.
* **AI Transposition Table Hashing**: The `CalculateZobristKey` function in `ChessAI.cs` provides a very basic hash. For effective transposition table usage, a proper Zobrist hashing implementation is needed.
* **Board State Synchronization Risk**: Potential inconsistencies between the `ChessEngine`'s `board[][]` array and the `Bitboard` state were identified during development (hence the `ValidateBoardState` checks). The root causes in `MakeMove`/`UndoMove` should be carefully reviewed to ensure robustness.
* **Error Handling**: Robustness could be improved, particularly around node fetching (`GetNodeOrNull` is used, but further checks might be needed) and potential issues during FEN parsing or file loading (if `piece.yaml` were used).
* **Debug Script Error**: The `GetPieceSymbol` method in `DebugMovePieces.cs` has a syntax error in its `switch` statement (missing `case` keywords and potentially incorrect char conversion logic).