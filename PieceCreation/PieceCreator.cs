using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

// In-game piece editor. Users define a piece's ID, FEN character, tags,
// and composable IMove primitives through a form. Save writes a JSON file
// to user://pieces/ that PieceLibrary picks up on next game load.
//
// Static layout lives in PieceCreation.tscn (editable in Godot). This
// script wires up signals and manages the dynamic move-entry list.
public partial class PieceCreator : Control {

	// --- scene references (unique names set in .tscn) ---
	private LineEdit nameField;
	private LineEdit fenField;
	private CheckBox royalCheck;
	private CheckBox castlePartnerCheck;
	private LineEdit customTagsField;
	private VBoxContainer moveListContainer;
	private Label feedbackLabel;
	private Label valueLabel;
	private VBoxContainer customPieceList;

	private readonly List<MoveEntryUI> moveEntries = new ();
	private string[] moveTypeNames;

	public override void _Ready () {
		moveTypeNames = MoveRegistry.RegisteredNames.OrderBy (n => n).ToArray ();

		nameField = GetNode<LineEdit> ("%NameField");
		fenField = GetNode<LineEdit> ("%FenField");
		royalCheck = GetNode<CheckBox> ("%RoyalCheck");
		castlePartnerCheck = GetNode<CheckBox> ("%CastlePartnerCheck");
		customTagsField = GetNode<LineEdit> ("%CustomTagsField");
		moveListContainer = GetNode<VBoxContainer> ("%MoveList");
		feedbackLabel = GetNode<Label> ("%FeedbackLabel");
		valueLabel = GetNode<Label> ("%ValueLabel");
		customPieceList = GetNode<VBoxContainer> ("%CustomPieceList");

		GetNode<Button> ("%BackButton").Pressed += OnBack;
		GetNode<Button> ("%AddMoveButton").Pressed += AddMoveEntry;
		GetNode<Button> ("%SaveButton").Pressed += OnSave;

		RefreshCustomPieceList ();
	}

	private void OnBack () {
		GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
	}

	// ==================== MOVE ENTRIES (dynamic) ====================

	private void AddMoveEntry () {
		var entry = new MoveEntryUI ();

		var row = new VBoxContainer ();

		// Panel background for visual grouping.
		var panel = new PanelContainer ();
		var style = new StyleBoxFlat {
			BgColor = new Color (0.16f, 0.16f, 0.19f),
			CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6,
			CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
			ContentMarginLeft = 10, ContentMarginRight = 10,
			ContentMarginTop = 8, ContentMarginBottom = 8,
		};
		panel.AddThemeStyleboxOverride ("panel", style);

		var inner = new VBoxContainer ();
		inner.AddThemeConstantOverride ("separation", 6);

		// Top row: type dropdown + remove button.
		var topRow = new HBoxContainer ();

		entry.TypeDropdown = new OptionButton { CustomMinimumSize = new Vector2 (260, 0) };
		for (int i = 0; i < moveTypeNames.Length; i++)
			entry.TypeDropdown.AddItem (moveTypeNames[i], i);
		entry.TypeDropdown.ItemSelected += _ => {
			RebuildMoveProperties (entry);
			UpdateValueEstimate ();
		};
		topRow.AddChild (entry.TypeDropdown);

		topRow.AddChild (new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

		var removeBtn = new Button { Text = "Remove" };
		removeBtn.AddThemeColorOverride ("font_color", new Color (1, 0.35f, 0.35f));
		removeBtn.Pressed += () => RemoveMoveEntry (entry);
		topRow.AddChild (removeBtn);

		inner.AddChild (topRow);

		// Properties container (rebuilt when type changes).
		entry.PropsContainer = new VBoxContainer ();
		inner.AddChild (entry.PropsContainer);

		panel.AddChild (inner);
		row.AddChild (panel);

		entry.Container = row;
		moveListContainer.AddChild (row);
		moveEntries.Add (entry);

		RebuildMoveProperties (entry);
		UpdateValueEstimate ();
	}

	private void RemoveMoveEntry (MoveEntryUI entry) {
		moveListContainer.RemoveChild (entry.Container);
		entry.Container.QueueFree ();
		moveEntries.Remove (entry);
		UpdateValueEstimate ();
	}

	private void RebuildMoveProperties (MoveEntryUI entry) {
		foreach (var child in entry.PropsContainer.GetChildren ()) {
			entry.PropsContainer.RemoveChild (child);
			((Node) child).QueueFree ();
		}
		entry.PropFields.Clear ();

		var typeName = moveTypeNames[entry.TypeDropdown.Selected];
		var schemas = MoveSchemas.For (typeName);
		if (schemas.Length == 0) {
			var hint = new Label { Text = "  (no parameters)" };
			hint.AddThemeColorOverride ("font_color", new Color (0.5f, 0.5f, 0.5f));
			entry.PropsContainer.AddChild (hint);
			return;
		}

		foreach (var prop in schemas) {
			var propRow = new HBoxContainer ();
			propRow.AddThemeConstantOverride ("separation", 6);
			propRow.AddChild (new Label { Text = $"  {prop.Name}:" });

			Control field;
			switch (prop.Type) {
				case "int":
					var spin = new SpinBox {
						MinValue = 0, MaxValue = 99,
						Value = Convert.ToDouble (prop.Default),
						CustomMinimumSize = new Vector2 (80, 0),
					};
					spin.ValueChanged += _ => UpdateValueEstimate ();
					field = spin;
					break;
				case "bool":
					var chk = new CheckBox { ButtonPressed = Convert.ToBoolean (prop.Default) };
					field = chk;
					break;
				default:
					var line = new LineEdit {
						Text = prop.Default?.ToString () ?? "",
						CustomMinimumSize = new Vector2 (160, 0),
					};
					field = line;
					break;
			}

			propRow.AddChild (field);
			if (!prop.Required) {
				var opt = new Label { Text = "(optional)" };
				opt.AddThemeColorOverride ("font_color", new Color (0.5f, 0.5f, 0.5f));
				propRow.AddChild (opt);
			}
			entry.PropsContainer.AddChild (propRow);
			entry.PropFields[prop.Name] = field;
		}
	}

	// ==================== VALUE ESTIMATION ====================

	private void UpdateValueEstimate () {
		if (moveEntries.Count == 0) {
			valueLabel.Text = "—";
			return;
		}

		try {
			// Build a temporary piece definition from the current form state.
			var moveDicts = CollectMoves ();
			var json = JsonSerializer.Serialize (new Dictionary<string, object> {
				["id"] = "__estimate__",
				["fenChar"] = "X",
				["tags"] = Array.Empty<string> (),
				["moves"] = moveDicts.ToArray (),
			});

			PieceLibrary.LoadFromJson (json);
			PieceValueEstimator.ResetCache ();
			int cp = PieceValueEstimator.EstimateValue ("__estimate__");
			float display = cp / 100f;
			valueLabel.Text = $"~{display:F1}  ({cp} centipawns)";
		} catch {
			valueLabel.Text = "—";
		}
	}

	// ==================== SAVE ====================

	private void OnSave () {
		var id = nameField.Text.Trim ();
		if (string.IsNullOrEmpty (id)) {
			ShowFeedback ("Name is required.", false);
			return;
		}

		if (PieceLibrary.IsBuiltIn (id)) {
			ShowFeedback ($"Cannot overwrite built-in piece '{id}'.", false);
			return;
		}

		var fen = fenField.Text.Trim ();
		if (fen.Length == 1 && PieceLibrary.IsBuiltInFenChar (fen[0])) {
			ShowFeedback ($"FEN char '{fen}' is reserved by a built-in piece.", false);
			return;
		}

		var tags = new List<string> ();
		if (royalCheck.ButtonPressed) tags.Add ("royal");
		if (castlePartnerCheck.ButtonPressed) tags.Add ("castle-partner");
		foreach (var t in customTagsField.Text.Split (',', StringSplitOptions.RemoveEmptyEntries)) {
			var trimmed = t.Trim ();
			if (trimmed.Length > 0) tags.Add (trimmed);
		}

		var moves = CollectMoves ();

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

		DirAccess.MakeDirRecursiveAbsolute ("user://pieces");
		var path = $"user://pieces/{id}.json";
		using var f = FileAccess.Open (path, FileAccess.ModeFlags.Write);
		if (f == null) {
			ShowFeedback ($"Failed to write {path}", false);
			return;
		}
		f.StoreString (json);

		ShowFeedback ($"Saved → {path}", true);
		GD.Print ($"PieceCreator: saved {path}\n{json}");

		PieceLibrary.Initialize ();
		PieceValueEstimator.ResetCache ();
		RefreshCustomPieceList ();
	}

	private List<Dictionary<string, object>> CollectMoves () {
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
		return moves;
	}

	private void ShowFeedback (string message, bool success) {
		feedbackLabel.Text = message;
		feedbackLabel.AddThemeColorOverride ("font_color",
			success ? new Color (0.4f, 1f, 0.4f) : new Color (1f, 0.35f, 0.35f));
	}

	// ==================== CUSTOM PIECE MANAGEMENT ====================

	private void RefreshCustomPieceList () {
		foreach (var child in customPieceList.GetChildren ()) {
			customPieceList.RemoveChild (child);
			((Node) child).QueueFree ();
		}

		if (!DirAccess.DirExistsAbsolute ("user://pieces")) {
			customPieceList.AddChild (new Label {
				Text = "No custom pieces yet.",
			});
			return;
		}

		var files = DirAccess.GetFilesAt ("user://pieces");
		if (files == null || files.Length == 0) {
			customPieceList.AddChild (new Label {
				Text = "No custom pieces yet.",
			});
			return;
		}

		foreach (var file in files) {
			if (!file.EndsWith (".json", StringComparison.OrdinalIgnoreCase)) continue;
			var pieceName = file.Replace (".json", "");
			var row = new HBoxContainer ();
			row.AddThemeConstantOverride ("separation", 8);

			row.AddChild (new Label { Text = pieceName, SizeFlagsHorizontal = SizeFlags.ExpandFill });

			var delBtn = new Button { Text = "Delete" };
			delBtn.AddThemeColorOverride ("font_color", new Color (1, 0.35f, 0.35f));
			var capturedFile = file;
			delBtn.Pressed += () => DeleteCustomPiece (capturedFile);
			row.AddChild (delBtn);

			customPieceList.AddChild (row);
		}
	}

	private void DeleteCustomPiece (string filename) {
		var path = $"user://pieces/{filename}";
		var err = DirAccess.RemoveAbsolute (path);
		if (err == Error.Ok) {
			ShowFeedback ($"Deleted {filename}", true);
			PieceLibrary.Initialize ();
			PieceValueEstimator.ResetCache ();
		} else {
			ShowFeedback ($"Failed to delete {filename}", false);
		}
		RefreshCustomPieceList ();
	}

	// Tracks one move row in the editor.
	private class MoveEntryUI {
		public VBoxContainer Container;
		public OptionButton TypeDropdown;
		public VBoxContainer PropsContainer;
		public readonly Dictionary<string, Control> PropFields = new ();
	}
}
