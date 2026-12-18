using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class EffectTests {

	public EffectTests () {
		TestHelper.RegisterStandardPieces ();
		Rules.Variant = null;
	}

	// ==================== RelocateEffect ====================

	[Fact]
	public void RelocateEffect_ApplyMovesPiece_UndoRestores () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var to = new Position (5, 5);
		var effect = new RelocateEffect (knight, knight.Position, to);

		int initialMoves = knight.MoveCount;
		effect.Apply (board);
		Assert.Same (knight, board.GetPiece (5, 5));
		Assert.Null (board.GetPiece (4, 3));
		Assert.Equal (initialMoves + 1, knight.MoveCount);

		effect.Undo (board);
		Assert.Same (knight, board.GetPiece (4, 3));
		Assert.Null (board.GetPiece (5, 5));
		Assert.Equal (initialMoves, knight.MoveCount);
	}

	// ==================== RemoveEffect ====================

	[Fact]
	public void RemoveEffect_DirectApply_ClearsButDoesNotLogGraveyard () {
		// Graveyard logging is done by MoveAction.Apply, not by RemoveEffect
		// directly. When run as a bare Effect outside a MoveAction, only the
		// board square is mutated.
		var board = Fen.Parse ("8/8/8/4p3/8/8/8/4K2k w - - 0 1");
		var pawn = board.GetPiece (4, 4);
		var effect = new RemoveEffect (pawn, pawn.Position, PieceColor.White);

		effect.Apply (board);
		Assert.Null (board.GetPiece (4, 4));
		Assert.Empty (board.Graveyard); // not logged from raw Effect.Apply

		effect.Undo (board);
		Assert.Same (pawn, board.GetPiece (4, 4));
	}

	[Fact]
	public void ComposedAction_WithRemoveEffect_LogsGraveyard () {
		// When wrapped in a ComposedAction, the base MoveAction.Apply logs
		// the removed piece to the graveyard automatically.
		var board = Fen.Parse ("8/8/8/4p3/8/8/8/4K2k w - - 0 1");
		var pawn = board.GetPiece (4, 4);
		var action = new ComposedAction (new Position (4, 4), new Position (4, 4), new () {
			new RemoveEffect (pawn, pawn.Position, PieceColor.White),
		});

		action.Apply (board);
		Assert.Single (board.Graveyard);
		Assert.Same (pawn, board.Graveyard[0].Piece);

		action.Undo (board);
		Assert.Empty (board.Graveyard);
		Assert.Same (pawn, board.GetPiece (4, 4));
	}

	// ==================== PlaceEffect ====================

	[Fact]
	public void PlaceEffect_ApplyPlacesPiece_UndoRemoves () {
		var board = new BoardState ();
		var piece = PieceLibrary.Instantiate ("Pawn", PieceColor.White, new Position (3, 3));
		var effect = new PlaceEffect (piece, new Position (3, 3));

		effect.Apply (board);
		Assert.Same (piece, board.GetPiece (3, 3));

		effect.Undo (board);
		Assert.Null (board.GetPiece (3, 3));
	}

	// ==================== RestoreFromGraveyardEffect ====================

	[Fact]
	public void RestoreFromGraveyardEffect_RestoresAndUndo () {
		var board = Fen.Parse ("8/8/8/4p3/8/8/8/4K2k w - - 0 1");
		var pawn = board.GetPiece (4, 4);
		// Capture via ComposedAction so the graveyard is populated.
		var capture = new ComposedAction (new Position (4, 4), new Position (4, 4), new () {
			new RemoveEffect (pawn, pawn.Position, PieceColor.White),
		});
		capture.Apply (board);
		Assert.Single (board.Graveyard);

		// Now resurrect at a different square.
		var resurrect = new RestoreFromGraveyardEffect (0, new Position (2, 2));
		resurrect.Apply (board);
		Assert.Same (pawn, board.GetPiece (2, 2));
		Assert.Empty (board.Graveyard);

		resurrect.Undo (board);
		Assert.Null (board.GetPiece (2, 2));
		Assert.Single (board.Graveyard);
	}

	// ==================== StateMutateEffect ====================

	[Fact]
	public void StateMutateEffect_WritesAndRestoresExtension () {
		var board = new BoardState ();
		var effect = new StateMutateEffect ("TestKey", 42);

		effect.Apply (board);
		Assert.Equal (42, board.Extensions["TestKey"]);

		effect.Undo (board);
		Assert.False (board.Extensions.ContainsKey ("TestKey"));
	}

	[Fact]
	public void StateMutateEffect_PreservesPreviousValue () {
		var board = new BoardState ();
		board.Extensions["TestKey"] = "old";
		var effect = new StateMutateEffect ("TestKey", "new");

		effect.Apply (board);
		Assert.Equal ("new", board.Extensions["TestKey"]);

		effect.Undo (board);
		Assert.Equal ("old", board.Extensions["TestKey"]);
	}

	// ==================== ChargeDeltaEffect ====================

	[Fact]
	public void ChargeDeltaEffect_AppliesDeltaAndUndoes () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var key = (knight, "Teleport");
		board.AbilityCharges[key] = 1;

		var effect = new ChargeDeltaEffect (knight, "Teleport", -1);
		effect.Apply (board);
		Assert.Equal (0, board.AbilityCharges[key]);

		effect.Undo (board);
		Assert.Equal (1, board.AbilityCharges[key]);
	}

	// ==================== ComposedAction ====================

	[Fact]
	public void ComposedAction_SimpleMove_RoundTrips () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var from = knight.Position;
		var to = new Position (5, 5);

		var action = new ComposedAction (from, to, new () {
			new RelocateEffect (knight, from, to),
		});

		action.Apply (board);
		Assert.Same (knight, board.GetPiece (to));
		Assert.Null (board.GetPiece (from));

		action.Undo (board);
		Assert.Same (knight, board.GetPiece (from));
		Assert.Null (board.GetPiece (to));
	}

	[Fact]
	public void ComposedAction_CapturingMove_RoundTrips () {
		// White knight at e4, black pawn at f6. Knight captures.
		var board = Fen.Parse ("8/8/5p2/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var pawn = board.GetPiece (5, 5);
		var from = new Position (4, 3);
		var to = new Position (5, 5);

		var action = new ComposedAction (from, to, new () {
			new RemoveEffect (pawn, to, PieceColor.White),
			new RelocateEffect (knight, from, to),
		});

		action.Apply (board);
		Assert.Same (knight, board.GetPiece (to));
		Assert.Single (board.Graveyard);

		action.Undo (board);
		Assert.Same (knight, board.GetPiece (from));
		Assert.Same (pawn, board.GetPiece (to));
		Assert.Empty (board.Graveyard);
	}

	[Fact]
	public void ComposedAction_Movements_ExposesPlacedPieces () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var action = new ComposedAction (knight.Position, new Position (5, 5), new () {
			new RelocateEffect (knight, knight.Position, new Position (5, 5)),
		});

		var movements = action.Movements.ToList ();
		Assert.Single (movements);
		Assert.Same (knight, movements[0].Item1);
		Assert.Equal (new Position (5, 5), movements[0].Item2);
	}

	[Fact]
	public void ComposedAction_Removals_ExposesCapturedPieces () {
		var board = Fen.Parse ("8/8/5p2/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var pawn = board.GetPiece (5, 5);
		var action = new ComposedAction (knight.Position, new Position (5, 5), new () {
			new RemoveEffect (pawn, new Position (5, 5), PieceColor.White),
			new RelocateEffect (knight, knight.Position, new Position (5, 5)),
		});

		var removals = action.Removals.ToList ();
		Assert.Single (removals);
		Assert.Same (pawn, removals[0]);
	}
}
