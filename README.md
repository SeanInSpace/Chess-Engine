# Chess Engine

A chess game and variant sandbox built in Godot 4 with C#. It plays standard chess against a person or the AI, locally or online. It also supports ten variants, including Chaos Chess with its rule-changing "drawbacks", and custom pieces you design in an in-game editor.

Pieces are data rather than code. Each piece is a JSON file listing the move types it uses, so the move generator, the rules, the AI and the editor all work with any piece you describe.

## Features

- **Standard chess** with castling, en passant, promotion (choose Queen, Rook, Bishop or Knight), check, checkmate and stalemate.
- **Variants:** Horde, King of the Hill, Three-Check, Antichess, Racing Kings, Atomic, Crazyhouse, Duck Chess, Chaos Chess and Fog of War.
- **Chaos Chess:** every few turns, the player to move picks one of three random drawbacks, such as *Frozen Queen*, *Must Capture*, *Pawns Only* or *Leaping Kings*. The drawback applies to both players for a set number of turns, and several can be active at once. There are 20 kinds of drawback.
- **AI opponent** with four difficulty levels (random, easy, medium, hard). It plays every variant and any custom piece.
- **Piece creator:** build a piece from move types and abilities, preview its movement, see its estimated value and balance warnings, then save, import or export it as JSON.
- **Board editor:** set up any position by hand or from a FEN string. It shows the evaluation, material and best move, and you can start a game from that position against a person or the AI.
- **Online play** through Steam lobbies or a direct connection (ENet), with lobby codes, ready-up, chat, time controls and syncing of custom pieces from host to client.
- **During a game:** chess clocks with increment, resign, draw offers, move-history navigation, legal-move hints and board flipping.
- **Settings:** fullscreen, resolution, V-Sync, volume, board colors, legal-move hints, auto-flip in local games and AI difficulty. They're saved to `user://settings.cfg`.

## Getting started

### Requirements

- [Godot 4.6 or later, .NET edition](https://godotengine.org/download)
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- Optional, for Steam lobbies: the Steam client running and signed in.

### Run it

1. Clone the repository.
2. Open `project.godot` in Godot (.NET edition).
3. Press **F5**. The game starts at the main menu (`Main/Main Menu.tscn`).

Build from the command line:

```powershell
dotnet build "Chess Engine.csproj"
```

### Online play

The **Online Game** lobby offers two transports:

- **Steam:** create a lobby and share the `S-` code, or invite a friend through Steam. The project uses Steam's test app ID 480 (`steam_appid.txt`) and ships `steam_api64.dll`. Steam only starts when you choose it, so the game runs fine without Steam installed.
- **Direct Connect (ENet):** host on a port (default 9050) and share the `E-` code, which encodes your IP address and port. Over the internet, the host needs the port forwarded.

The host picks the color, time control and variant. Any custom pieces the host has are sent to the client before the game starts.

## Main menu

| Button | What it does |
|---|---|
| Local Game | Two players on one computer. Pick a variant first. |
| Online Game | Opens the lobby to host or join a game. |
| Play vs AI | You play White against the AI. Pick a variant first. |
| Piece Creator | Design, edit and manage custom pieces. |
| Board Evaluator | Board editor and position analysis. |
| Settings | Display, audio, board and gameplay options. |

## Controls

| Action | Input |
|---|---|
| Select and move a piece | Left-click the piece, then the target square |
| Flip the board | F |
| Center the camera | C |
| Zoom in / out | = / - |
| Step through move history | `<<` `<` `>` `>>` in the side panel |
| Show legal moves | **Hints** toggle in the side panel |
| Move any piece anywhere, ignoring the rules | **Debug** toggle in the side panel |
| Return to the menu | **Menu** button in the side panel |

When you're viewing an earlier position, clicking the board jumps back to the current one.

## Variants

| Variant | Rules |
|---|---|
| Standard Chess | Classic chess. |
| Horde | White has 36 pawns and no king. Black wins by capturing them all, and White wins by checkmate. |
| King of the Hill | Move your king to one of the four center squares to win. |
| Three-Check | Give check three times to win. |
| Antichess | Captures are mandatory. Lose all your pieces to win. |
| Racing Kings | Race your king to the 8th rank. Giving check isn't allowed. |
| Atomic | A capture explodes, removing the capturing piece, the captured piece and every non-pawn piece next to it. A king caught in the blast loses the game, and kings can't capture. |
| Crazyhouse | Captured pieces join your reserve, and you can drop them back onto the board. |
| Duck Chess | After each move, place the duck, a neutral piece that blocks a square. |
| Chaos Chess | Standard chess plus drawbacks (see Features). You can set the number of turns between picks and how long each drawback lasts. |
| Fog of War | You only see squares your pieces can reach. There's no check, and capturing the king wins. |

## How it works

### Pieces as data

The built-in pieces are in `data/pieces/*.json`. Custom pieces are saved to `user://pieces/`. This is the bishop:

```json
{
	"id": "Bishop",
	"fenChar": "B",
	"tags": [],
	"moves": [
		{ "type": "DiagonalMove", "distance": 8 },
		{ "type": "DiagonalCapture", "distance": 8 }
	]
}
```

- **`moves`** lists move types by name. `MoveRegistry` turns each one into a move object.
- **`tags`** mark pieces the rules care about: `royal` for the king, which can be checked and mated, and `castle-partner` for the rook.
- **`abilities`** (optional) adds special actions: `RangedLineAttack`, `Resurrect`, `Summon` and `AdjacentSwap`. Conditions can limit them, such as once per game, a set number of charges, first move only, or only after capturing last turn.
- **`value`** (optional) sets the piece's worth in centipawns. When it's left out, `PieceValueEstimator` works out a value from how the piece moves, compared against the five standard pieces.

**Move types:** `OrthogonalMove`, `OrthogonalCapture`, `DiagonalMove`, `DiagonalCapture`, `ForwardMove`, `InitialForwardVerticalMove`, `ForwardDiagonalCapture`, `LMove`, `LCapture`, `EnPassantCapture`, `PromotionMove`, `CastlingMove`, `TeleportMove`, `RangedAttack`, `SwapMove` and `CompoundLeapMove`.

**Sprites** load from `user://pieces/{Color}{Id}.png`, then `res://Assets/Pieces/ChessPieces/{Color}{Id}.png`. If neither exists, the piece is drawn as a circle with its FEN letter.

### Rules and variants

`Rules` generates legal moves and works out the game status. A variant is one class implementing `IVariantRules`, which can change the starting position, filter or add moves, change legality, and decide when the game ends. `StandardRules` changes nothing, so standard chess is just the default logic.

Moves are `MoveAction` objects with matching `Apply` and `Undo` methods. Legality checks and the AI make moves on the real board and then undo them, instead of copying the board.

### AI

`ChessAI` maps the difficulty level to a search depth:

| Difficulty | Search |
|---|---|
| Random | A random legal move |
| Easy | Depth 2 |
| Medium | Depth 3 |
| Hard | Depth 4 |

`Search` uses negamax with alpha-beta pruning, MVV-LVA move ordering (captures of the most valuable piece by the least valuable attacker first) and a quiescence search, which keeps searching captures past the depth limit. `Evaluator` scores material from each piece's value, plus general positional bonuses that work for any piece. In Antichess the material score is reversed.

Because the search uses the variant's move generator, the AI plays every variant and every custom piece without special code.

## Project structure

```
Main/                     Main menu and game scenes
Lobby/, Scripts/Lobby/    Online lobby
PieceCreation/            Piece creator
BoardEvaluator/           Board editor and analysis
Settings/                 Settings screen
data/pieces/              Built-in piece definitions (JSON)
Assets/Pieces/            Piece sprites
Scripts/
  Autoloads/              GameConfig (settings between scenes), SteamManager
  Engine/
    Core/                 BoardState, Rules, FEN, moves, piece definitions and library
    Moves/                Move types (IMove)
    Abilities/            Piece abilities and their conditions
    Variants/             One IVariantRules class per variant, plus VariantFactory
    Drawbacks/            Chaos Chess drawbacks
    AI/                   ChessAI, Search, Evaluator, value estimation, balance analysis
    ChessEngine.cs        Runs a game: input, turns, clocks, networking, UI
    ChessClock.cs         Chess clock with increment
  Networking/             NetworkManager, Steam and ENet transports, lobby codes
  UI/                     Board rendering
Tests/                    xUnit tests
```

## Tests

The `Tests` project runs the engine's pure C# code (`Core`, `Moves`, `Variants`, `Drawbacks`, `AI` and `Abilities`) without Godot. It includes perft tests, which count every position reachable to a set depth and compare the totals with known correct numbers. There are perft tests for standard chess and the variants, plus tests for the AI, abilities, Chaos Chess, Fog of War and the balance analyzer.

```powershell
dotnet test Tests\Tests.csproj
```

All 130 tests pass. The full run takes about 8 minutes, mostly for the perft tests.

## Extending it

**Add a piece:** use the Piece Creator, or add a JSON file to `data/pieces/`. To give it a sprite, add `White{Id}.png` and `Black{Id}.png` to `Assets/Pieces/ChessPieces/`.

**Add a move type:** implement `IMove` in `Scripts/Engine/Moves/`, add a factory in `Core/MoveFactories.cs`, and register it in `RegisterBuiltins`.

**Add a variant:**
1. Implement `IVariantRules` in `Scripts/Engine/Variants/`.
2. Add its ID to `VariantFactory.Create`.
3. Add it to the menu list in `Scripts/VariantSelectPanel.cs`, and to `VariantNames` in `Scripts/Lobby/Lobby.cs` if it should be playable online.

**Add a drawback:** subclass `Drawback` in `Scripts/Engine/Drawbacks/` and register it in `DrawbackRegistry`.

## Known limitations

- There are no 50-move, threefold-repetition or insufficient-material draws. A game ends by checkmate, stalemate, resignation, agreed draw, time, or a variant's win condition.
- Fog of War isn't in the online lobby's variant list.
- Play vs AI always puts you on White.
- Steam lobbies use the test app ID 480.
- The repository tracks some generated and leftover files: `Tests/bin` and `Tests/obj`, the Windows export in `data_Chess Engine_windows_x86_64/`, `.claude/settings.local.json`, several `Chess Engine.csproj.old*` backups, and older scenes such as `GameBoard.tscn`, `test.tscn` and `Main/BoardGeneration.tscn`.
