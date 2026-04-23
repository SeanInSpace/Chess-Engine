using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

// In-game piece editor. Users define a piece's ID, FEN character, tags,
// and composable IMove primitives through a dynamic form. Save writes a
// JSON file to user://pieces/ that PieceLibrary picks up on next game load.
//
// The UI is built entirely in _Ready (no .tscn designer needed) so the
// editor works without any manual scene construction.
public partial class PieceCreator : Control {

	// --- data backing the form ---
	private LineEdit nameField;
	private LineEdit fenField;
	private CheckBox royalCheck;
	private CheckBox castlePartnerCheck;
	private LineEdit customTagsField;
	private VBoxContainer moveListContainer;
	private Label feedbackLabel;

	private readonly List<MoveEntryUI> moveEntries = new ();

	// Cached list of registered move-type names for dropdowns.
	private string[] moveTypeNames;

	// ==================== LIFECYCLE ====================

	public override void _Ready () {
		// Ensure MoveRegistry is populated (its static ctor does it, but
		// accessing .RegisteredNames forces it).
		moveTypeNames = MoveRegistry.RegisteredNames.OrderBy (n => n).ToArray ();

		BuildUI ();
	}

	// ==================== UI CONSTRUCTION ====================

	private void BuildUI () {
		// Full-screen dark background.
		var bg = new ColorRect {
			Color = new Color (0.12f, 0.12f, 0.14f),
			AnchorsPreset = (int) LayoutPreset.FullRect,
		};
		AddChild (bg);

		// Scrollable root so the form doesn't clip on small screens.
		var scroll = new ScrollContainer { AnchorsPreset = (int) LayoutPreset.FullRect };
		scroll.OffsetLeft = 40;
		scroll.OffsetTop = 20;
		scroll.OffsetRight = -40;
		scroll.OffsetBottom = -20;
		AddChild (scroll);

		var root = new VBoxContainer {
			CustomMinimumSize = new Vector2 (700, 0),
		};
		root.AddThemeConstantOverride ("separation", 10);
		scroll.AddChild (root);

		// --- header ---
		var header = new HBoxContainer ();
		var title = new Label { Text = "Piece Creator" };
		title.AddThemeFontSizeOverride ("font_size", 28);
		header.AddChild (title);
		header.AddChild (HSpacer ());
		var backBtn = new Button { Text = "Back to Menu" };
		backBtn.Pressed += () => GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
		header.AddChild (backBtn);
		root.AddChild (header);
		root.AddChild (new HSeparator ());

		// --- name + FEN char ---
		var nameRow = new HBoxContainer ();
		nameRow.AddChild (MakeLabel ("Name / ID:"));
		nameField = new LineEdit { PlaceholderText = "e.g. Champion", CustomMinimumSize = new Vector2 (200, 0) };
		nameRow.AddChild (nameField);
		nameRow.AddChild (HSpacer ());
		nameRow.AddChild (MakeLabel ("FEN char:"));
		fenField = new LineEdit { PlaceholderText = "C", MaxLength = 1, CustomMinimumSize = new Vector2 (40, 0) };
		nameRow.AddChild (fenField);
		root.AddChild (nameRow);
		root.AddChild (new HSeparator ());

		// --- tags ---
		root.AddChild (MakeLabel ("Tags:"));
		var tagRow = new HBoxContainer ();
		royalCheck = new CheckBox { Text = "royal" };
		castlePartnerCheck = new CheckBox { Text = "castle-partner" };
		tagRow.AddChild (royalCheck);
		tagRow.AddChild (castlePartnerCheck);
		tagRow.AddChild (HSpacer ());
		tagRow.AddChild (MakeLabel ("Custom:"));
		customTagsField = new LineEdit { PlaceholderText = "tag1, tag2", CustomMinimumSize = new Vector2 (200, 0) };
		tagRow.AddChild (customTagsField);
		root.AddChild (tagRow);
		root.AddChild (new HSeparator ());

		// --- moves ---
		var movesHeader = new HBoxContainer ();
		movesHeader.AddChild (MakeLabel ("Moves:"));
		movesHeader.AddChild (HSpacer ());
		var addMoveBtn = new Button { Text = "+ Add Move" };
		addMoveBtn.Pressed += AddMoveEntry;
		movesHeader.AddChild (addMoveBtn);
		root.AddChild (movesHeader);

		moveListContainer = new VBoxContainer ();
		moveListContainer.AddThemeConstantOverride ("separation", 8);
		root.AddChild (moveListContainer);
		root.AddChild (new HSeparator ());

		// --- save ---
		var saveRow = new HBoxContainer ();
		var saveBtn = new Button { Text = "Save Piece", CustomMinimumSize = new Vector2 (160, 40) };
		saveBtn.Pressed += OnSave;
		saveRow.AddChild (saveBtn);
		saveRow.AddChild (HSpacer ());
		feedbackLabel = new Label { Text = "" };
		feedbackLabel.AddThemeColorOverride ("font_color", new Color (0.4f, 1f, 0.4f));
		saveRow.AddChild (feedbackLabel);
		root.AddChild (saveRow);
	}

	// ==================== MOVE ENTRIES ====================

	private void AddMoveEntry () {
		var entry = new MoveEntryUI ();

		var row = new VBoxContainer ();
		var topRow = new HBoxContainer ();

		// Type dropdown.
		entry.TypeDropdown = new OptionButton { CustomMinimumSize = new Vector2 (260, 0) };
		for (int i = 0; i < moveTypeNames.Length; i++) {
			entry.TypeDropdown.AddItem (moveTypeNames[i], i);
		}
		entry.TypeDropdown.ItemSelected += _ => RebuildMoveProperties (entry);
		topRow.AddChild (entry.TypeDropdown);

		topRow.AddChild (HSpacer ());

		// Remove button.
		var removeBtn = new Button { Text = "Remove" };
		removeBtn.AddThemeColorOverride ("font_color", new Color (1, 0.3f, 0.3f));
		removeBtn.Pressed += () => RemoveMoveEntry (entry);
		topRow.AddChild (removeBtn);

		row.AddChild (topRow);

		// Properties container (populated when type changes).
		entry.PropsContainer = new VBoxContainer ();
		row.AddChild (entry.PropsContainer);

		entry.Container = row;
		moveListContainer.AddChild (row);
		moveEntries.Add (entry);

		// Trigger initial property build for the first item in the dropdown.
		RebuildMoveProperties (entry);
	}

	private void RemoveMoveEntry (MoveEntryUI entry) {
		moveListContainer.RemoveChild (entry.Container);
		entry.Container.QueueFree ();
		moveEntries.Remove (entry);
	}

	private void RebuildMoveProperties (MoveEntryUI entry) {
		// Clear old fields.
		foreach (var child in entry.PropsContainer.GetChildren ()) {
			entry.PropsContainer.RemoveChild (child);
			((Node) child).QueueFree ();
		}
		entry.PropFields.Clear ();

		var typeName = moveTypeNames[entry.TypeDropdown.Selected];
		var schemas = MoveSchemas.For (typeName);
		if (schemas.Length == 0) {
			entry.PropsContainer.AddChild (MakeLabel ("  (no parameters)"));
			return;
		}

		foreach (var prop in schemas) {
			var propRow = new HBoxContainer ();
			propRow.AddChild (MakeLabel ($"  {prop.Name}:"));

			Control field;
			switch (prop.Type) {
				case "int":
					var spin = new SpinBox {
						MinValue = 0, MaxValue = 99,
						Value = Convert.ToDouble (prop.Default),
						CustomMinimumSize = new Vector2 (80, 0),
					};
					field = spin;
					break;
				case "bool":
					var chk = new CheckBox { ButtonPressed = Convert.ToBoolean (prop.Default) };
					field = chk;
					break;
				default: // "string"
					var line = new LineEdit {
						Text = prop.Default?.ToString () ?? "",
						CustomMinimumSize = new Vector2 (160, 0),
					};
					field = line;
					break;
			}

			propRow.AddChild (field);
			if (!prop.Required) {
				propRow.AddChild (MakeLabel (" (optional)"));
			}
			entry.PropsContainer.AddChild (propRow);
			entry.PropFields[prop.Name] = field;
		}
	}

	// ==================== SAVE ====================

	private void OnSave () {
		var id = nameField.Text.Trim ();
		if (string.IsNullOrEmpty (id)) {
			feedbackLabel.Text = "Name is required.";
			feedbackLabel.AddThemeColorOverride ("font_color", new Color (1, 0.3f, 0.3f));
			return;
		}

		var fen = fenField.Text.Trim ();

		// Tags.
		var tags = new List<string> ();
		if (royalCheck.ButtonPressed) tags.Add ("royal");
		if (castlePartnerCheck.ButtonPressed) tags.Add ("castle-partner");
		foreach (var t in customTagsField.Text.Split (',', StringSplitOptions.RemoveEmptyEntries)) {
			var trimmed = t.Trim ();
			if (trimmed.Length > 0) tags.Add (trimmed);
		}

		// Moves.
		var moves = new List<Dictionary<string, object>> ();
		foreach (var entry in moveEntries) {
			var typeName = moveTypeNames[entry.TypeDropdown.Selected];
			var dict = new Dictionary<string, object> { ["type"] = typeName };
			var schemas = MoveSchemas.For (typeName);
			foreach (var prop in schemas) {
				if (!entry.PropFields.TryGetValue (prop.Name, out var field)) continue;
				object val = prop.Type switch {
					"int" => (int) ((SpinBox) field).Value,
					"bool" => ((CheckBox) field).ButtonPressed,
					_ => ((LineEdit) field).Text,
				};
				dict[prop.Name] = val;
			}
			moves.Add (dict);
		}

		// Build JSON.
		var pieceObj = new Dictionary<string, object> {
			["id"] = id,
			["fenChar"] = fen,
			["tags"] = tags.ToArray (),
			["moves"] = moves.ToArray (),
		};

		var json = JsonSerializer.Serialize (pieceObj, new JsonSerializerOptions {
			WriteIndented = true,
			PropertyNameCaseInsensitive = true,
		});

		// Write to user://pieces/.
		DirAccess.MakeDirRecursiveAbsolute ("user://pieces");
		var path = $"user://pieces/{id}.json";
		using var f = FileAccess.Open (path, FileAccess.ModeFlags.Write);
		if (f == null) {
			feedbackLabel.Text = $"Failed to write {path}";
			feedbackLabel.AddThemeColorOverride ("font_color", new Color (1, 0.3f, 0.3f));
			return;
		}
		f.StoreString (json);

		feedbackLabel.Text = $"Saved → {path}";
		feedbackLabel.AddThemeColorOverride ("font_color", new Color (0.4f, 1f, 0.4f));
		GD.Print ($"PieceCreator: saved {path}\n{json}");
	}

	// ==================== HELPERS ====================

	private static Label MakeLabel (string text) {
		return new Label { Text = text };
	}

	private static Control HSpacer () {
		return new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };
	}

	// Tracks one move row in the editor.
	private class MoveEntryUI {
		public VBoxContainer Container;
		public OptionButton TypeDropdown;
		public VBoxContainer PropsContainer;
		public readonly Dictionary<string, Control> PropFields = new ();
	}
}
