Technical Requirements Document for Custom Chess Engine
1. Introduction
This document outlines the technical requirements for a custom chess engine that supports variable board sizes, customizable pieces, and modifiable move rules. The engine will be designed for flexibility, allowing users to define unique gameplay scenarios, including support for more than two players.

2. Functional Requirements
2.1 Core Gameplay
Board Representation:

The engine must support dynamically sized boards (e.g., 8x8, 16x16, 64x17).

Each square on the board must store its state (empty or occupied by a piece).

Piece Representation:

Each piece must have:

A type (e.g., pawn, rook, knight, bishop, queen, king).

A color (white, black, or additional colors for multi-player support).

A set of allowed moves (default to standard chess rules).

Move Generation:

The engine must generate all legal moves for a given board state.

It must use bitboards for efficient move generation and validation.

It must enforce rules such as:

Check and checkmate.

Stalemate.

Castling, en passant, and pawn promotion (configurable).

Game Flow:

The engine must support more than two players, with turns alternating between all players.

It must detect and announce the end of the game (checkmate, stalemate, or draw).

User Input/Output:

The engine must accept move input in algebraic notation (e.g., "e2e4").

It must display the board and game state to the user (text-based or GUI).

2.2 Custom Board Sizes
Dynamic Board Dimensions:

The engine must allow users to specify board dimensions at the start of the game (e.g., 8x8, 16x16, 64x17).

The board must dynamically adjust to the specified dimensions.

Custom Initial Setup:

The engine must allow users to define custom initial piece placements for non-standard board sizes.

Users must be able to specify the position of each piece at the start of the game.

2.3 Customizable Pieces and Moves
Modifiable Piece Behavior:

The engine must allow users to modify the movement rules for any piece.

For example:

A rook can be restricted to move only vertically (up and down).

A knight can be restricted from moving in specific directions.

Disable-able Moves:

The engine must allow users to disable specific moves for any piece.

For example:

A bishop can be restricted from moving diagonally to the left.

Custom Piece Creation:

The engine must allow users to create new piece types with custom move patterns.

For example:

A "chancellor" piece that combines the moves of a rook and a knight.

2.4 Advanced Features
Save/Load Game States:

The engine must allow users to save and load game states, including:

Board dimensions.

Piece configurations.

Current game state (positions, turn, etc.).

Undo/Redo Moves:

The engine must support undoing and redoing moves.

AI Opponent:

The engine must include an AI opponent that can play against the user.

The AI must adapt to custom board sizes and piece configurations.

Engine Support:

The engine must be compatible with a graphical user interface (GUI).

The engine must allow for modular modification and extension of features

The GUI must dynamically adjust to the board size and display pieces correctly.