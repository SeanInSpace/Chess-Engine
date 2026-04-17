using System;
using System.Collections.Generic;
using System.Text.Json;
#if GODOT
using Godot;
#endif

// Global catalogue of piece definitions. Built-ins ship in
// res://data/pieces/*.json; user-created pieces (Phase 8) will live in
// user://pieces/*.json. The piece type system is open — any JSON file in
// either directory becomes a usable piece.
//
// IO methods (Initialize, LoadDirectory, TryLoadFile) use Godot's FileAccess
// and are compiled only when the GODOT preprocessor symbol is defined (which
// Godot.NET.Sdk sets automatically). The pure-C# methods (LoadFromJson,
// Register, Instantiate, etc.) work in any .NET context — including xUnit
// tests that compile these source files against Microsoft.NET.Sdk.
public static class PieceLibrary {
	private static readonly Dictionary<string, PieceDefinition> byId =
		new (StringComparer.OrdinalIgnoreCase);
	private static readonly Dictionary<char, PieceDefinition> byFenChar = new ();

	private static readonly JsonSerializerOptions Options = new () {
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
	};

	public static bool IsInitialized => byId.Count > 0;

	public static void Reset () {
		byId.Clear ();
		byFenChar.Clear ();
	}

#if GODOT
	// Convenience: clears, then loads built-ins and any user-created pieces.
	public static void Initialize () {
		Reset ();
		LoadDirectory ("res://data/pieces/");
		LoadDirectory ("user://pieces/");
	}

	public static void LoadDirectory (string path) {
		if (!DirAccess.DirExistsAbsolute (path)) return;

		var files = DirAccess.GetFilesAt (path);
		if (files == null) return;

		var prefix = path.EndsWith ("/") ? path : path + "/";
		foreach (var file in files) {
			if (!file.EndsWith (".json", StringComparison.OrdinalIgnoreCase)) continue;
			TryLoadFile (prefix + file);
		}
	}

	private static void TryLoadFile (string fullPath) {
		using var f = FileAccess.Open (fullPath, FileAccess.ModeFlags.Read);
		if (f == null) {
			GD.PrintErr ($"PieceLibrary: cannot open {fullPath}");
			return;
		}
		var text = f.GetAsText ();
		try {
			LoadFromJson (text);
		} catch (Exception e) {
			GD.PrintErr ($"PieceLibrary: failed to parse {fullPath}: {e.Message}");
		}
	}
#endif

	// Deserialise + register. Useful in unit tests where files aren't involved.
	public static void LoadFromJson (string json) {
		var def = JsonSerializer.Deserialize<PieceDefinition> (json, Options);
		if (def != null) Register (def);
	}

	public static void Register (PieceDefinition def) {
		if (string.IsNullOrWhiteSpace (def.Id))
			throw new ArgumentException ("PieceDefinition.Id is required.");
		byId[def.Id] = def;
		if (!string.IsNullOrEmpty (def.FenChar) && def.FenChar.Length == 1) {
			byFenChar[char.ToLowerInvariant (def.FenChar[0])] = def;
		}
	}

	public static IEnumerable<PieceDefinition> AllDefinitions => byId.Values;

	public static bool Contains (string id) => byId.ContainsKey (id);

	// Builds a fresh PieceData from the named definition, populating its
	// tags and IMove list. Each call returns a new instance so two pieces
	// of the same id don't share mutable state.
	public static PieceData Instantiate (string id, PieceColor color, Position pos) {
		if (!byId.TryGetValue (id, out var def))
			throw new ArgumentException ($"Unknown piece id: '{id}'. Loaded: {string.Join (", ", byId.Keys)}");

		var piece = new PieceData (def.Id, color, pos);
		foreach (var tag in def.Tags) piece.Tags.Add (tag);
		foreach (var spec in def.Moves) piece.AddMove (spec.Build ());
		return piece;
	}

	public static PieceData InstantiateFromFenChar (char c, Position pos) {
		var lower = char.ToLowerInvariant (c);
		if (!byFenChar.TryGetValue (lower, out var def)) return null;
		var color = char.IsUpper (c) ? PieceColor.White : PieceColor.Black;
		return Instantiate (def.Id, color, pos);
	}
}
