using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class AbilityTests {

	public AbilityTests () {
		TestHelper.RegisterStandardPieces ();
		Rules.Variant = null;
	}

	// ==================== RangedLineAttack ====================

	[Fact]
	public void Fireball_ForwardHitsEnemyAtRange () {
		// White knight at e4 with a forward fireball range 3.
		// Black pawn at e7. White fires up → hits pawn.
		var board = Fen.Parse ("8/4p3/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var fb = new RangedLineAttack (range: 3, forward: true, requireLineOfSight: true);

		var targets = fb.ValidTargets (board, knight, knight.Position).ToList ();
		Assert.Contains (new Position (4, 6), targets);

		var action = fb.CreateAction (board, knight, knight.Position, new Position (4, 6));
		Assert.NotNull (action);

		action.Apply (board);
		Assert.Null (board.GetPiece (4, 6));   // pawn destroyed
		Assert.Same (knight, board.GetPiece (4, 3)); // knight stayed
		Assert.Single (board.Graveyard);
	}

	[Fact]
	public void Fireball_LineOfSightStopsAtFirstBlocker () {
		// Friendly pawn at e6 blocks the line of fire to enemy at e7.
		var board = Fen.Parse ("8/4p3/4P3/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var fb = new RangedLineAttack (range: 5, forward: true, requireLineOfSight: true);

		var targets = fb.ValidTargets (board, knight, knight.Position).ToList ();
		// Forward column e: first blocker is friendly pawn at e6 → no enemy target.
		Assert.DoesNotContain (new Position (4, 6), targets);
		Assert.DoesNotContain (new Position (4, 5), targets); // friendly pawn, not a valid victim
	}

	[Fact]
	public void Fireball_OmnidirectionalCanHitAnyDirection () {
		// Knight at center, enemies in multiple directions.
		var board = Fen.Parse ("8/8/8/3p4/4N3/5p2/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var fb = new RangedLineAttack (range: 2, forward: false, requireLineOfSight: true);

		var targets = fb.ValidTargets (board, knight, knight.Position).ToList ();
		Assert.Contains (new Position (3, 4), targets); // up-left enemy
		Assert.Contains (new Position (5, 2), targets); // down-right enemy
	}

	[Fact]
	public void Fireball_DoesNotHitNeutrals () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var wall = new PieceData ("Pawn", PieceColor.Black, new Position (4, 6));
		wall.Tags.Add ("neutral");
		board.SetPiece (wall.Position, wall);

		var fb = new RangedLineAttack (range: 5, forward: true, requireLineOfSight: true);
		var targets = fb.ValidTargets (board, knight, knight.Position).ToList ();
		Assert.DoesNotContain (new Position (4, 6), targets);
	}

	// ==================== Resurrect ====================

	[Fact]
	public void Resurrect_RestoresLatestFriendlyFromGraveyard () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);

		// Manually inject a captured white pawn into the graveyard.
		var pawn = PieceLibrary.Instantiate ("Pawn", PieceColor.White, new Position (3, 3));
		board.Graveyard.Add (new CapturedPieceRecord (pawn, new Position (3, 3), 5, PieceColor.Black));

		var rez = new Resurrect (range: 2);
		var targets = rez.ValidTargets (board, knight, knight.Position).ToList ();
		Assert.NotEmpty (targets);

		var target = new Position (4, 4);
		Assert.Contains (target, targets);
		var action = rez.CreateAction (board, knight, knight.Position, target);
		Assert.NotNull (action);

		action.Apply (board);
		Assert.Same (pawn, board.GetPiece (target));
		Assert.Empty (board.Graveyard);

		action.Undo (board);
		Assert.Single (board.Graveyard);
		Assert.Null (board.GetPiece (target));
	}

	[Fact]
	public void Resurrect_UnavailableWhenGraveyardEmpty () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var rez = new Resurrect (range: 2);
		Assert.Empty (rez.ValidTargets (board, knight, knight.Position));
	}

	[Fact]
	public void Resurrect_OnlyRestoresFriendlyPieces () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);

		// Inject an ENEMY pawn into the graveyard.
		var enemyPawn = PieceLibrary.Instantiate ("Pawn", PieceColor.Black, new Position (3, 3));
		board.Graveyard.Add (new CapturedPieceRecord (enemyPawn, new Position (3, 3), 5, PieceColor.White));

		var rez = new Resurrect (range: 2);
		Assert.Empty (rez.ValidTargets (board, knight, knight.Position));
	}

	// ==================== Summon ====================

	[Fact]
	public void Summon_PlacesPatternAtTarget () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);

		// 1×3 horizontal ice wall using Pawn as the wall piece.
		var summon = new Summon (
			pieceId: "Pawn",
			neutralOwnership: true,
			pattern: new[] { (0, 0), (1, 0), (-1, 0) },
			range: 3,
			forwardOnly: false);

		// Place the wall centered 2 ahead at (4, 5).
		var target = new Position (4, 5);
		var action = summon.CreateAction (board, knight, knight.Position, target);
		Assert.NotNull (action);

		action.Apply (board);
		// Three new pieces in a row.
		Assert.NotNull (board.GetPiece (3, 5));
		Assert.NotNull (board.GetPiece (4, 5));
		Assert.NotNull (board.GetPiece (5, 5));
		Assert.True (board.GetPiece (4, 5).IsNeutral);

		action.Undo (board);
		Assert.Null (board.GetPiece (3, 5));
		Assert.Null (board.GetPiece (4, 5));
		Assert.Null (board.GetPiece (5, 5));
	}

	[Fact]
	public void Summon_RejectsTargetWhenPatternOverlapsOccupied () {
		var board = Fen.Parse ("8/8/8/3p4/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var summon = new Summon (
			pieceId: "Pawn",
			neutralOwnership: true,
			pattern: new[] { (0, 0), (1, 0), (-1, 0) },
			range: 3, forwardOnly: false);

		// Target (4,4) → pattern hits (3,4),(4,4),(5,4). d5 (3,4) has enemy pawn.
		var targets = summon.ValidTargets (board, knight, knight.Position).ToList ();
		Assert.DoesNotContain (new Position (4, 4), targets);
	}

	// ==================== AdjacentSwap ====================

	[Fact]
	public void AdjacentSwap_SwapsWithFriendlyNeighbour () {
		var board = Fen.Parse ("8/8/8/8/3NB3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (3, 3);
		var bishop = board.GetPiece (4, 3);

		var swap = new AdjacentSwap (range: 1, withEnemies: false, withFriendlies: true);
		var action = swap.CreateAction (board, knight, knight.Position, bishop.Position);
		Assert.NotNull (action);

		action.Apply (board);
		Assert.Same (knight, board.GetPiece (4, 3));
		Assert.Same (bishop, board.GetPiece (3, 3));

		action.Undo (board);
		Assert.Same (knight, board.GetPiece (3, 3));
		Assert.Same (bishop, board.GetPiece (4, 3));
	}

	[Fact]
	public void AdjacentSwap_NeverSwapsWithKing () {
		var board = Fen.Parse ("8/8/8/8/3NK3/8/8/7k w - - 0 1");
		var knight = board.GetPiece (3, 3);
		var swap = new AdjacentSwap (range: 2, withEnemies: true, withFriendlies: true);
		var targets = swap.ValidTargets (board, knight, knight.Position).ToList ();
		Assert.DoesNotContain (new Position (4, 3), targets); // white king
	}

	// ==================== ConditionalAbility ====================

	[Fact]
	public void ConditionalAbility_ChargesGateAvailability () {
		var board = Fen.Parse ("8/8/8/8/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var inner = new RangedLineAttack (range: 3, forward: false, requireLineOfSight: false);
		var conditional = new ConditionalAbility (inner, new HasChargesCondition ("Shoot", 1));

		// No charge → no targets even though enemies could be in range.
		var board2 = Fen.Parse ("8/8/8/3p4/4N3/8/8/4K2k w - - 0 1");
		var n2 = board2.GetPiece (4, 3);
		Assert.Empty (conditional.ValidTargets (board2, n2, n2.Position));

		// Add charge → targets appear.
		board2.AbilityCharges[(n2, "Shoot")] = 1;
		Assert.NotEmpty (conditional.ValidTargets (board2, n2, n2.Position));
	}

	[Fact]
	public void ConditionalAbility_FirstMoveOnly () {
		var board = Fen.Parse ("8/8/8/3p4/4N3/8/8/4K2k w - - 0 1");
		var knight = board.GetPiece (4, 3);
		var inner = new RangedLineAttack (range: 3, forward: false, requireLineOfSight: false);
		var conditional = new ConditionalAbility (inner, new FirstMoveOnlyCondition ());

		Assert.NotEmpty (conditional.ValidTargets (board, knight, knight.Position));

		knight.IncrementMoveCount ();
		Assert.Empty (conditional.ValidTargets (board, knight, knight.Position));
	}

	// ==================== JSON deserialization ====================

	[Fact]
	public void AbilitySpec_DeserialisesFromJson () {
		PieceLibrary.LoadFromJson (@"{
			""id"": ""Mage"",
			""fenChar"": ""M"",
			""tags"": [],
			""moves"": [],
			""abilities"": [
				{""type"": ""RangedLineAttack"", ""range"": 3, ""forward"": true},
				{""type"": ""Resurrect"", ""range"": 1}
			]
		}");
		var mage = PieceLibrary.Instantiate ("Mage", PieceColor.White, new Position (4, 4));
		Assert.Equal (2, mage.Abilities.Count);
		Assert.IsType<RangedLineAttack> (mage.Abilities[0]);
		Assert.IsType<Resurrect> (mage.Abilities[1]);
		PieceLibrary.Unregister ("Mage");
	}
}
