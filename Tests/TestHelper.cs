using System.IO;

namespace ChessEngine.Tests;

// Bootstraps the PieceLibrary from the on-disk JSON definitions for tests.
// Uses System.IO (not Godot.FileAccess) so it works under Microsoft.NET.Sdk.
public static class TestHelper {
	public static void RegisterStandardPieces () {
		PieceLibrary.Reset ();
		var piecesDir = Path.Combine (FindProjectRoot (), "data", "pieces");
		foreach (var file in Directory.GetFiles (piecesDir, "*.json")) {
			PieceLibrary.LoadFromJson (File.ReadAllText (file));
		}
	}

	// Walks up from the working directory until it finds project.godot.
	private static string FindProjectRoot () {
		var dir = Directory.GetCurrentDirectory ();
		while (dir != null) {
			if (File.Exists (Path.Combine (dir, "project.godot"))) return dir;
			dir = Directory.GetParent (dir)?.FullName;
		}
		throw new DirectoryNotFoundException (
			"Could not find project root (no project.godot found above " +
			Directory.GetCurrentDirectory () + ")");
	}
}
