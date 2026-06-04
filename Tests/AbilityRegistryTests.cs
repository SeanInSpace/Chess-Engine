using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ChessEngine.Tests;

[Collection ("Sequential")]
public class AbilityRegistryTests {

	public AbilityRegistryTests () {
		TestHelper.RegisterStandardPieces ();
		Rules.Variant = null;
		EnsureStubRegistered ();
	}

	// Test-only stub ability. Adds a "teleport-to-A1" move action.
	private class StubAbility : IAbility {
		public string Id => "Stub";
		public string Name => "Stub";
		public string Description => "Test ability";
		public TargetingMode Targeting => TargetingMode.SingleSquare;

		public IEnumerable<Position> ValidTargets (BoardState board, PieceData self, Position from) {
			yield return new Position (0, 0);
		}
		public IEnumerable<Position> AffectedSquares (BoardState board, PieceData self, Position from, Position target) {
			yield return target;
		}
		public MoveAction CreateAction (BoardState board, PieceData self, Position from, Position target) {
			if (from == target) return null;
			return new ComposedAction (from, target, new () {
				new RelocateEffect (self, from, target),
			});
		}
	}

	private class StubAbilityFactory : IAbilityFactory {
		public string Name => "Stub";
		public IAbility Create (IReadOnlyDictionary<string, object> p) => new StubAbility ();
	}

	private static bool stubRegistered;
	private static void EnsureStubRegistered () {
		if (stubRegistered) return;
		AbilityRegistry.Register (new StubAbilityFactory ());
		stubRegistered = true;
	}

	[Fact]
	public void Registry_RegisterAndBuild () {
		Assert.True (AbilityRegistry.IsRegistered ("Stub"));
		var ability = AbilityRegistry.Build ("Stub", new Dictionary<string, object> ());
		Assert.NotNull (ability);
		Assert.Equal ("Stub", ability.Id);
	}

	[Fact]
	public void PieceData_HasAbilitiesList () {
		var piece = PieceLibrary.Instantiate ("Knight", PieceColor.White, new Position (1, 0));
		Assert.NotNull (piece.Abilities);
		Assert.Empty (piece.Abilities);
	}

	[Fact]
	public void GenerateCandidateMoves_IncludesAbilityActions () {
		// Synthesize a piece with the stub ability and place it.
		PieceLibrary.LoadFromJson (@"{
			""id"": ""StubMage"",
			""fenChar"": ""Z"",
			""tags"": [],
			""moves"": [],
			""abilities"": [{""type"": ""Stub""}]
		}");
		var board = new BoardState ();
		var mage = PieceLibrary.Instantiate ("StubMage", PieceColor.White, new Position (4, 4));
		// Also place kings so other rules don't choke.
		board.SetPiece (mage.Position, mage);
		var wk = PieceLibrary.Instantiate ("King", PieceColor.White, new Position (7, 0));
		board.SetPiece (wk.Position, wk);
		var bk = PieceLibrary.Instantiate ("King", PieceColor.Black, new Position (7, 7));
		board.SetPiece (bk.Position, bk);

		var moves = Rules.GenerateCandidateMoves (board, PieceColor.White).ToList ();
		// Stub ability targets (0,0). One ability action should be present.
		Assert.Contains (moves, m => m.From == mage.Position && m.To == new Position (0, 0));

		PieceLibrary.Unregister ("StubMage");
	}

	[Fact]
	public void NeutralPiece_DoesNotGenerateMoves () {
		var board = new BoardState ();
		var wall = new PieceData ("Pawn", PieceColor.White, new Position (3, 3));
		wall.Tags.Add ("neutral");
		board.SetPiece (wall.Position, wall);
		var wk = PieceLibrary.Instantiate ("King", PieceColor.White, new Position (7, 0));
		board.SetPiece (wk.Position, wk);

		var moves = Rules.GenerateCandidateMoves (board, PieceColor.White).ToList ();
		// Wall pawn shouldn't generate any moves.
		Assert.DoesNotContain (moves, m => m.From == wall.Position);
		// King still moves.
		Assert.Contains (moves, m => m.From == wk.Position);
	}
}
