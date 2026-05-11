# Piece Creation — Future-Proofing Plan

## Context

Current piece creation works but is a programmer's tool — dropdowns of move primitive class names, manual integer fields, and no visual feedback. A casual player can't intuitively design "this piece moves like a knight but also one square forward". Inspired by **Chess Evolved Online**, this plan outlines progressive improvements that keep the existing JSON model as the source of truth while layering progressively friendlier UIs on top.

The data model (PieceDefinition, MoveSpec, IMove primitives) is already extensible — these are UX improvements, not engine rewrites.

---

## Phase A — Visual Movement Editor (highest impact)

Replace the move-primitive dropdown with a **point-and-click 8x8 grid**. The player clicks squares relative to the piece's center to mark "I can move here" / "I can capture here" / "I can jump here." The editor reverse-engineers the click pattern into the smallest set of IMove primitives.

**UI:**
```
[click squares to define moves]
+-+-+-+-+-+-+-+-+
| | | | |M| | | |   M = move only
+-+-+-+-+-+-+-+-+   C = capture only
| | | |M|J|M| | |   J = jump (over pieces)
+-+-+-+-+-+-+-+-+   B = both
| | |C| ●︎| |C| | |   ● = piece center
+-+-+-+-+-+-+-+-+
| | | |M|J|M| | |
+-+-+-+-+-+-+-+-+
| | | | |M| | | |
+-+-+-+-+-+-+-+-+
   Toggle: [Move] [Capture] [Jump] [Both]
```

**Pattern recognition:** When the user clicks squares, the editor detects:
- Straight lines from center → `OrthogonalMove(distance=N)` or `OrthogonalCapture(N)`
- Diagonals → `DiagonalMove(N)` / `DiagonalCapture(N)`
- L-shapes (2,1), (3,1), (3,2) → `LMove(legA, legB)` / `LCapture(legA, legB)`
- Single offsets that don't fit a pattern → custom `CompoundLeapMove` (new primitive)

Falls back to `CompoundLeapMove` for arbitrary patterns so any clickable shape can be saved.

**New file:** `Scripts/Engine/Moves/CompoundLeapMove.cs` — accepts an array of (dx, dy) offsets, generates moves to those squares (with empty/capture variants).

---

## Phase B — Movement "Parts" Library

Replace single "Add Move" with categorized chunks:

```
[Slider] [Leaper] [Pusher] [Special]
   Slider:  Rook (8 ortho), Bishop (8 diag), Queen (both), Limited
   Leaper:  Knight, Camel, Zebra, Custom L-shape
   Pusher:  Pawn-style forward, Initial-double, Diagonal-capture
   Special: Castling, En passant, Promote, Teleport, Ranged, Swap
```

Each "part" is a card with a name + diagram + Add button. Clicking adds the corresponding move primitive(s) to the piece. This is what most fairy chess apps do because it matches the way players actually think about pieces.

---

## Phase C — Live Test Board

A sandbox tab where the user places their custom piece anywhere and sees its highlights immediately. Includes:
- Click any square → highlight legal moves from that square
- Drop in a few enemy/friendly pieces → see captures vs blocks
- "Random board" button → tests the piece against ~16 random pieces
- "Mate test" → suggests positions where the piece could deliver checkmate

This catches "this piece can't actually do anything useful" issues during creation.

---

## Phase D — Auto-Generated Visuals

For pieces without a user-uploaded sprite, generate a procedural icon:
- Base shape (round/shield/diamond) by primary movement type
- Color by piece value tier
- Symbol overlay (arrows for direction)
- Letter (FEN char) corner badge

Players who don't want to draw still get unique-looking pieces. Already partially done with the letter-on-circle fallback.

---

## Phase E — Balance & Suggestions

Beyond the existing `PieceValueEstimator`, add:
- **Color-bound warning**: "This piece can only reach 32 of 64 squares (color-bound)"
- **Mobility score**: "Average 6.2 reachable squares per position (Knight: 5.3, Bishop: 8.7)"
- **Asymmetry warning**: "This piece moves backward but not forward — unusual"
- **Suggested value**: "Estimated value: 4.2 pawns (between Knight and Rook)"
- **Comparable pieces**: "Similar to: Camel, ArchBishop"

Display as a side panel during creation. Helps players design balanced pieces.

---

## Phase F — Templates & Community Browser

Already partly implemented: 4 templates (Amazon, Chancellor, Archbishop, Camel). Expand to:
- 20+ named fairy pieces from chess literature
- "Browse" tab with thumbnails, filters by type/value
- "Favorites" so players can mark pieces they like
- Future: cloud sync of pieces (would need a backend)

---

## Phase G — Conditional & Stateful Moves

The current model assumes moves are stateless. Some pieces need:
- **First-move-only** moves (initial double-push)
- **After-X-turns** moves (delayed leap)
- **Once-per-game** abilities (teleport home)
- **Triggered moves** (move differently after taking damage)

Add a `MoveCondition` system: wrap any IMove with a condition predicate. JSON gets:
```json
{"type": "TeleportMove", "range": 0, "condition": {"type": "OncePerGame"}}
```

---

## Phase H — Multi-Phase Moves

Already exists for Duck Chess (RequiresSecondPhase). Extend to user pieces:
- "After moving, place a wall" (custom blocker)
- "After capturing, your piece transforms into the captured one" (Antichess-like)
- "Move twice this turn" (double-mover)

Requires `RequiresSecondPhase` per-piece, not just per-variant.

---

## Phase I — Sharing & Validation

- **Code-based sharing**: 6-character lobby codes for piece sets (similar to lobby codes already in use)
- **Format validation**: Reject pieces that crash the engine (no moves, infinite recursion, etc.)
- **Sanity warnings**: "This piece can capture all 64 squares — likely overpowered"
- **Symmetry check**: "Black version of this piece would have different mobility (asymmetric move pattern)"

---

## Implementation Priority

If implementing in order:
1. **Visual Movement Editor** (Phase A) — biggest UX win, ~3-5 days
2. **Movement Parts Library** (Phase B) — complements Phase A, ~2 days
3. **Live Test Board** (Phase C) — catches design errors, ~2 days
4. **Balance & Suggestions** (Phase E) — extends existing estimator, ~1-2 days
5. **Templates expansion** (Phase F) — content work, ongoing
6. **Conditional moves** (Phase G) — engine extension, ~3 days
7. **Multi-phase** (Phase H) — needs careful design, ~5 days
8. **Auto visuals** (Phase D) — polish, ~2 days
9. **Sharing & validation** (Phase I) — late-stage, ~2 days

The current architecture supports all of this without refactoring — IMove + JSON + factories is flexible enough. New primitives plug in at `MoveFactories.RegisterBuiltins()` and `MoveSchemas.Schemas`. New conditions/phases are additive — they can be opt-in per piece.

---

## Engine Hooks Already In Place

- `PieceDefinition` is fully data-driven (JSON in/out)
- `MoveSpec` accepts arbitrary properties via `JsonExtensionData`
- `MoveRegistry` is a runtime-extensible factory
- `PieceLibrary.LoadFromJson` re-loads on save
- `PieceValueEstimator` already provides mobility/coverage analysis
- `BoardEvaluator` scene already has a board renderer that could host a test mode
- Tests project compiles all engine code without Godot — pieces can be unit-tested headlessly

Building on these hooks keeps the engine clean while the UI gets progressively friendlier.
