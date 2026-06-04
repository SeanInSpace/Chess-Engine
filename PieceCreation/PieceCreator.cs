using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

public partial class PieceCreator : Control {

	private LineEdit nameField;
	private LineEdit fenField;
	private CheckBox royalCheck;
	private CheckBox castlePartnerCheck;
	private LineEdit customTagsField;
	private VBoxContainer moveListContainer;
	private Label feedbackLabel;
	private Label valueLabel;
	private VBoxContainer customPieceList;

	// Movement preview.
	private GridContainer previewGrid;
	private Label previewHint;

	private readonly List<MoveEntryUI> moveEntries = new ();
	private string[] moveTypeNames;

	// Sprite path chosen by user (null = use fallback letter).
	private string chosenSpritePath;
	private TextureRect spritePreview;

	// ==================== LIFECYCLE ====================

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

		BuildSpriteSection ();
		BuildPreviewGrid ();
		BuildTemplateButtons ();
		BuildImportExportButtons ();
		RefreshCustomPieceList ();
	}

	private void OnBack () {
		GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
	}

	// ==================== SPRITE SECTION ====================

	private void BuildSpriteSection () {
		var root = GetNode<VBoxContainer> ("%MoveList").GetParent ().GetParent () as VBoxContainer;
		if (root == null) return;

		// Insert sprite section after the tag section.
		var spriteSection = new VBoxContainer ();
		spriteSection.AddThemeConstantOverride ("separation", 6);

		var header = new Label { Text = "Piece Sprite" };
		header.AddThemeFontSizeOverride ("font_size", 18);
		header.AddThemeColorOverride ("font_color", new Color (0.85f, 0.85f, 0.85f));
		spriteSection.AddChild (header);

		var row = new HBoxContainer ();
		row.AddThemeConstantOverride ("separation", 8);

		spritePreview = new TextureRect {
			CustomMinimumSize = new Vector2 (48, 48),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
		};
		row.AddChild (spritePreview);

		var uploadBtn = new Button { Text = "Upload Image..." };
		uploadBtn.Pressed += OnUploadSprite;
		row.AddChild (uploadBtn);

		var clearBtn = new Button { Text = "Use Letter Fallback" };
		clearBtn.Pressed += () => {
			chosenSpritePath = null;
			spritePreview.Texture = null;
			ShowFeedback ("Will use letter-on-circle fallback.", true);
		};
		row.AddChild (clearBtn);

		spriteSection.AddChild (row);
		spriteSection.AddChild (new HSeparator ());

		// Insert before the MoveSection.
		var moveSection = moveListContainer.GetParent ();
		int idx = moveSection.GetIndex ();
		root.AddChild (spriteSection);
		root.MoveChild (spriteSection, idx);
	}

	private void OnUploadSprite () {
		var dialog = new FileDialog {
			FileMode = FileDialog.FileModeEnum.OpenFile,
			Access = FileDialog.AccessEnum.Filesystem,
			Filters = new[] { "*.png ; PNG Images" },
			Title = "Select Piece Sprite",
			Size = new Vector2I (600, 400),
		};
		dialog.FileSelected += path => {
			chosenSpritePath = path;
			var img = Image.LoadFromFile (path);
			if (img != null) {
				spritePreview.Texture = ImageTexture.CreateFromImage (img);
				ShowFeedback ($"Sprite loaded: {path.GetFile ()}", true);
			}
			dialog.QueueFree ();
		};
		dialog.Canceled += () => dialog.QueueFree ();
		AddChild (dialog);
		dialog.PopupCentered ();
	}

	// ==================== PREVIEW GRID ====================

	private void BuildPreviewGrid () {
		var root = moveListContainer.GetParent ().GetParent () as VBoxContainer;
		if (root == null) return;

		var section = new VBoxContainer ();
		section.AddThemeConstantOverride ("separation", 6);

		previewHint = new Label { Text = "Movement Preview (from center)" };
		previewHint.AddThemeFontSizeOverride ("font_size", 18);
		previewHint.AddThemeColorOverride ("font_color", new Color (0.85f, 0.85f, 0.85f));
		section.AddChild (previewHint);

		previewGrid = new GridContainer { Columns = 8 };
		for (int y = 7; y >= 0; y--) {
			for (int x = 0; x < 8; x++) {
				var cell = new ColorRect {
					CustomMinimumSize = new Vector2 (22, 22),
					Color = ((x + y) % 2 == 0)
						? new Color (0.75f, 0.68f, 0.55f)
						: new Color (0.48f, 0.40f, 0.32f),
				};
				previewGrid.AddChild (cell);
			}
		}
		section.AddChild (previewGrid);
		section.AddChild (new HSeparator ());

		// Insert before the value row.
		var valueRow = valueLabel.GetParent ();
		int idx = valueRow.GetIndex ();
		root.AddChild (section);
		root.MoveChild (section, idx);
	}

	private void RefreshPreview () {
		if (previewGrid == null) return;
		// Reset all cells.
		var cells = previewGrid.GetChildren ();
		for (int i = 0; i < cells.Count; i++) {
			int x = i % 8;
			int y = 7 - i / 8;
			((ColorRect) cells[i]).Color = ((x + y) % 2 == 0)
				? new Color (0.75f, 0.68f, 0.55f)
				: new Color (0.48f, 0.40f, 0.32f);
		}

		if (moveEntries.Count == 0) return;

		try {
			var moveDicts = CollectMoves ();
			var json = JsonSerializer.Serialize (new Dictionary<string, object> {
				["id"] = "__preview__",
				["fenChar"] = "Z",
				["tags"] = Array.Empty<string> (),
				["moves"] = moveDicts.ToArray (),
			});
			PieceLibrary.LoadFromJson (json);

			var board = new BoardState ();
			var center = new Position (3, 3);
			var piece = PieceLibrary.InstantiateRaw ("__preview__", PieceColor.White, center);
			board.SetPiece (center, piece);

			// Also place a dummy enemy for capture visualization.
			for (int x = 0; x < 8; x++)
				for (int y = 0; y < 8; y++)
					if (x != center.X || y != center.Y)
						board.SetPiece (new Position (x, y),
							new PieceData ("Dummy", PieceColor.Black, new Position (x, y)));

			var moveTargets = new HashSet<Position> ();
			var attackTargets = new HashSet<Position> ();
			foreach (var m in piece.Moves) {
				// Clear board except piece and measure on empty board.
				var emptyBoard = new BoardState ();
				emptyBoard.SetPiece (center, piece);
				foreach (var action in m.GenerateMoves (emptyBoard, center))
					moveTargets.Add (action.To);
				foreach (var sq in m.GenerateAttackedSquares (emptyBoard, center))
					attackTargets.Add (sq);
				// Also measure with enemies present.
				foreach (var action in m.GenerateMoves (board, center))
					if (action is CaptureMove) attackTargets.Add (action.To);
			}

			// Color the cells.
			for (int i = 0; i < cells.Count; i++) {
				int x = i % 8;
				int y = 7 - i / 8;
				var pos = new Position (x, y);
				if (x == center.X && y == center.Y)
					((ColorRect) cells[i]).Color = new Color (0.2f, 0.5f, 0.9f);
				else if (attackTargets.Contains (pos))
					((ColorRect) cells[i]).Color = new Color (0.85f, 0.25f, 0.25f, 0.8f);
				else if (moveTargets.Contains (pos))
					((ColorRect) cells[i]).Color = new Color (0.25f, 0.8f, 0.35f, 0.8f);
			}

			PieceLibrary.Unregister ("__preview__");
		} catch {
			// Silently ignore preview errors.
		}
	}

	// ==================== TEMPLATES ====================

	private static readonly (string name, string json)[] Templates = {
		("Amazon (Q+N)", @"{""id"":""Amazon"",""fenChar"":""A"",""tags"":[],""moves"":[{""type"":""OrthogonalMove"",""distance"":8},{""type"":""OrthogonalCapture"",""distance"":8},{""type"":""DiagonalMove"",""distance"":8},{""type"":""DiagonalCapture"",""distance"":8},{""type"":""LMove"",""legA"":2,""legB"":1},{""type"":""LCapture"",""legA"":2,""legB"":1}]}"),
		("Chancellor (R+N)", @"{""id"":""Chancellor"",""fenChar"":""C"",""tags"":[],""moves"":[{""type"":""OrthogonalMove"",""distance"":8},{""type"":""OrthogonalCapture"",""distance"":8},{""type"":""LMove"",""legA"":2,""legB"":1},{""type"":""LCapture"",""legA"":2,""legB"":1}]}"),
		("Archbishop (B+N)", @"{""id"":""Archbishop"",""fenChar"":""W"",""tags"":[],""moves"":[{""type"":""DiagonalMove"",""distance"":8},{""type"":""DiagonalCapture"",""distance"":8},{""type"":""LMove"",""legA"":2,""legB"":1},{""type"":""LCapture"",""legA"":2,""legB"":1}]}"),
		("Camel (3,1 leap)", @"{""id"":""Camel"",""fenChar"":""M"",""tags"":[],""moves"":[{""type"":""LMove"",""legA"":3,""legB"":1},{""type"":""LCapture"",""legA"":3,""legB"":1}]}"),
	};

	private void BuildTemplateButtons () {
		var root = nameField.GetParent ().GetParent () as VBoxContainer;
		if (root == null) return;

		var section = new HBoxContainer ();
		section.AddThemeConstantOverride ("separation", 6);
		section.AddChild (new Label { Text = "Templates:" });

		foreach (var (name, json) in Templates) {
			var btn = new Button { Text = name };
			var capturedJson = json;
			btn.Pressed += () => LoadFromJson (capturedJson);
			section.AddChild (btn);
		}

		// Insert after the first separator.
		int insertIdx = 2;
		root.AddChild (section);
		root.MoveChild (section, insertIdx);
	}

	// ==================== IMPORT / EXPORT ====================

	private void BuildImportExportButtons () {
		var saveRow = feedbackLabel.GetParent () as HBoxContainer;
		if (saveRow == null) return;

		var importBtn = new Button { Text = "Import JSON" };
		importBtn.Pressed += OnImportJson;
		saveRow.AddChild (importBtn);

		var exportBtn = new Button { Text = "Export JSON" };
		exportBtn.Pressed += OnExportJson;
		saveRow.AddChild (exportBtn);
	}

	private void OnImportJson () {
		var clipboard = DisplayServer.ClipboardGet ();
		if (string.IsNullOrWhiteSpace (clipboard)) {
			ShowFeedback ("Clipboard is empty.", false);
			return;
		}
		try {
			LoadFromJson (clipboard);
			ShowFeedback ("Imported from clipboard.", true);
		} catch {
			ShowFeedback ("Clipboard doesn't contain valid piece JSON.", false);
		}
	}

	private void OnExportJson () {
		var id = nameField.Text.Trim ();
		if (string.IsNullOrEmpty (id)) id = "Unnamed";
		var fen = fenField.Text.Trim ();
		var tags = CollectTags ();
		var moves = CollectMoves ();
		var obj = new Dictionary<string, object> {
			["id"] = id, ["fenChar"] = fen,
			["tags"] = tags.ToArray (), ["moves"] = moves.ToArray (),
		};
		var json = JsonSerializer.Serialize (obj, new JsonSerializerOptions { WriteIndented = true });
		DisplayServer.ClipboardSet (json);
		ShowFeedback ("Copied JSON to clipboard.", true);
	}

	// ==================== LOAD FROM JSON ====================

	private void LoadFromJson (string json) {
		var opts = new JsonSerializerOptions {
			PropertyNameCaseInsensitive = true,
			ReadCommentHandling = JsonCommentHandling.Skip,
			AllowTrailingCommas = true,
		};
		var doc = JsonDocument.Parse (json);
		var root = doc.RootElement;

		if (root.TryGetProperty ("id", out var idProp))
			nameField.Text = idProp.GetString () ?? "";
		if (root.TryGetProperty ("fenChar", out var fenProp))
			fenField.Text = fenProp.GetString () ?? "";

		royalCheck.ButtonPressed = false;
		castlePartnerCheck.ButtonPressed = false;
		customTagsField.Text = "";
		if (root.TryGetProperty ("tags", out var tagsProp)) {
			var customTags = new List<string> ();
			foreach (var tag in tagsProp.EnumerateArray ()) {
				var t = tag.GetString ();
				if (string.Equals (t, "royal", StringComparison.OrdinalIgnoreCase))
					royalCheck.ButtonPressed = true;
				else if (string.Equals (t, "castle-partner", StringComparison.OrdinalIgnoreCase))
					castlePartnerCheck.ButtonPressed = true;
				else if (!string.IsNullOrEmpty (t))
					customTags.Add (t);
			}
			customTagsField.Text = string.Join (", ", customTags);
		}

		// Clear existing moves.
		foreach (var entry in moveEntries.ToList ()) RemoveMoveEntry (entry);

		if (root.TryGetProperty ("moves", out var movesProp)) {
			foreach (var moveEl in movesProp.EnumerateArray ()) {
				AddMoveEntry ();
				var entry = moveEntries[^1];
				if (moveEl.TryGetProperty ("type", out var typeProp)) {
					var typeName = typeProp.GetString ();
					int idx = Array.IndexOf (moveTypeNames, typeName);
					if (idx >= 0) {
						entry.TypeDropdown.Selected = idx;
						RebuildMoveProperties (entry);
					}
				}
				// Set property values.
				var schemas = MoveSchemas.For (moveTypeNames[entry.TypeDropdown.Selected]);
				foreach (var prop in schemas) {
					if (!entry.PropFields.TryGetValue (prop.Name, out var field)) continue;
					if (!moveEl.TryGetProperty (prop.Name, out var val)) continue;
					switch (prop.Type) {
						case "int" when field is SpinBox spin:
							spin.Value = val.TryGetInt32 (out var iv) ? iv : 0;
							break;
						case "bool" when field is CheckBox chk:
							chk.ButtonPressed = val.ValueKind == JsonValueKind.True;
							break;
						default:
							if (field is LineEdit le) le.Text = val.GetString () ?? "";
							break;
					}
				}
			}
		}

		UpdateValueEstimate ();
		RefreshPreview ();
	}

	// ==================== MOVE ENTRIES ====================

	private void AddMoveEntry () {
		var entry = new MoveEntryUI ();
		var row = new VBoxContainer ();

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

		var topRow = new HBoxContainer ();

		entry.TypeDropdown = new OptionButton { CustomMinimumSize = new Vector2 (260, 0) };
		for (int i = 0; i < moveTypeNames.Length; i++) {
			entry.TypeDropdown.AddItem (moveTypeNames[i], i);
			entry.TypeDropdown.SetItemTooltip (i, MoveSchemas.DescriptionFor (moveTypeNames[i]));
		}
		entry.TypeDropdown.ItemSelected += _ => {
			RebuildMoveProperties (entry);
			UpdateValueEstimate ();
			RefreshPreview ();
			CheckDuplicateMoves ();
		};
		topRow.AddChild (entry.TypeDropdown);

		// Description label.
		entry.DescLabel = new Label ();
		entry.DescLabel.AddThemeColorOverride ("font_color", new Color (0.55f, 0.55f, 0.55f));
		entry.DescLabel.AddThemeFontSizeOverride ("font_size", 12);
		topRow.AddChild (entry.DescLabel);

		topRow.AddChild (new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });

		var removeBtn = new Button { Text = "Remove" };
		removeBtn.AddThemeColorOverride ("font_color", new Color (1, 0.35f, 0.35f));
		removeBtn.Pressed += () => RemoveMoveEntry (entry);
		topRow.AddChild (removeBtn);

		inner.AddChild (topRow);

		entry.PropsContainer = new VBoxContainer ();
		inner.AddChild (entry.PropsContainer);

		// Warning label for duplicates.
		entry.WarningLabel = new Label ();
		entry.WarningLabel.AddThemeColorOverride ("font_color", new Color (1f, 0.7f, 0.2f));
		entry.WarningLabel.AddThemeFontSizeOverride ("font_size", 12);
		entry.WarningLabel.Visible = false;
		inner.AddChild (entry.WarningLabel);

		panel.AddChild (inner);
		row.AddChild (panel);

		entry.Container = row;
		moveListContainer.AddChild (row);
		moveEntries.Add (entry);

		RebuildMoveProperties (entry);
		UpdateMoveDescription (entry);
		UpdateValueEstimate ();
		RefreshPreview ();
		CheckDuplicateMoves ();
	}

	private void RemoveMoveEntry (MoveEntryUI entry) {
		moveListContainer.RemoveChild (entry.Container);
		entry.Container.QueueFree ();
		moveEntries.Remove (entry);
		UpdateValueEstimate ();
		RefreshPreview ();
		CheckDuplicateMoves ();
	}

	private void UpdateMoveDescription (MoveEntryUI entry) {
		var typeName = moveTypeNames[entry.TypeDropdown.Selected];
		entry.DescLabel.Text = MoveSchemas.DescriptionFor (typeName);
	}

	private void CheckDuplicateMoves () {
		var seen = new Dictionary<string, int> (StringComparer.OrdinalIgnoreCase);
		foreach (var entry in moveEntries) {
			var typeName = moveTypeNames[entry.TypeDropdown.Selected];
			seen.TryGetValue (typeName, out int count);
			seen[typeName] = count + 1;
		}
		foreach (var entry in moveEntries) {
			var typeName = moveTypeNames[entry.TypeDropdown.Selected];
			if (seen[typeName] > 1) {
				entry.WarningLabel.Text = $"  Warning: duplicate {typeName}";
				entry.WarningLabel.Visible = true;
			} else {
				entry.WarningLabel.Visible = false;
			}
		}
	}

	private void RebuildMoveProperties (MoveEntryUI entry) {
		foreach (var child in entry.PropsContainer.GetChildren ()) {
			entry.PropsContainer.RemoveChild (child);
			((Node) child).QueueFree ();
		}
		entry.PropFields.Clear ();
		UpdateMoveDescription (entry);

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
					spin.ValueChanged += _ => { UpdateValueEstimate (); RefreshPreview (); };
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
			// Build a temporary definition and run it through BalanceAnalyzer.
			// The Analyzer registers/unregisters its own staging entry.
			var moveDicts = CollectMoves ();
			var json = JsonSerializer.Serialize (new Dictionary<string, object> {
				["id"] = "__estimate__",
				["fenChar"] = "Z",
				["tags"] = Array.Empty<string> (),
				["moves"] = moveDicts.ToArray (),
			});

			PieceLibrary.LoadFromJson (json);
			PieceValueEstimator.ResetCache ();
			var report = BalanceAnalyzer.Analyze ("__estimate__");
			PieceLibrary.Unregister ("__estimate__");

			var text = $"~{report.DisplayValue:F1}  ({report.CentipawnValue} cp)";
			if (report.Warnings.Count > 0)
				text += "  ⚠ " + string.Join (", ", report.Warnings);
			valueLabel.Text = text;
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
		if (string.IsNullOrEmpty (fen)) {
			ShowFeedback ("FEN char is required (single letter).", false);
			return;
		}
		if (fen.Length == 1 && PieceLibrary.IsBuiltInFenChar (fen[0])) {
			ShowFeedback ($"FEN char '{fen}' is reserved by a built-in piece.", false);
			return;
		}

		var tags = CollectTags ();
		var moves = CollectMoves ();

		var pieceObj = new Dictionary<string, object> {
			["id"] = id,
			["fenChar"] = fen,
			["tags"] = tags.ToArray (),
			["moves"] = moves.ToArray (),
		};

		var json = JsonSerializer.Serialize (pieceObj, new JsonSerializerOptions {
			WriteIndented = true, PropertyNameCaseInsensitive = true,
		});

		// Copy sprite to user://pieces/ if the user uploaded one.
		if (!string.IsNullOrEmpty (chosenSpritePath)) {
			DirAccess.MakeDirRecursiveAbsolute ("user://pieces");
			SaveSprite (id, chosenSpritePath);
		}

		DirAccess.MakeDirRecursiveAbsolute ("user://pieces");
		var path = $"user://pieces/{id}.json";
		// Explicit scope so the file handle is fully flushed and closed
		// before PieceLibrary.Initialize re-reads it. `using var` would
		// hold the handle until the end of the method, causing the
		// reader to see an empty file.
		{
			using var f = FileAccess.Open (path, FileAccess.ModeFlags.Write);
			if (f == null) {
				ShowFeedback ($"Failed to write {path}", false);
				return;
			}
			f.StoreString (json);
		}

		ShowFeedback ($"Saved → {path}", true);
		GD.Print ($"PieceCreator: saved {path}\n{json}");

		PieceLibrary.Initialize ();
		PieceValueEstimator.ResetCache ();
		RefreshCustomPieceList ();
	}

	private void SaveSprite (string pieceId, string sourcePath) {
		var img = Image.LoadFromFile (sourcePath);
		if (img == null) return;
		// Save as White and Black variants.
		foreach (var color in new[] { "White", "Black" }) {
			var destPath = $"user://pieces/{color}{pieceId}.png";
			img.SavePng (destPath);
		}
	}

	// ==================== HELPERS ====================

	private List<string> CollectTags () {
		var tags = new List<string> ();
		if (royalCheck.ButtonPressed) tags.Add ("royal");
		if (castlePartnerCheck.ButtonPressed) tags.Add ("castle-partner");
		foreach (var t in customTagsField.Text.Split (',', StringSplitOptions.RemoveEmptyEntries)) {
			var trimmed = t.Trim ();
			if (trimmed.Length > 0) tags.Add (trimmed);
		}
		return tags;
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
			customPieceList.AddChild (new Label { Text = "No custom pieces yet." });
			return;
		}

		var files = DirAccess.GetFilesAt ("user://pieces");
		var jsonFiles = files?.Where (f => f.EndsWith (".json", StringComparison.OrdinalIgnoreCase)).ToArray ();
		if (jsonFiles == null || jsonFiles.Length == 0) {
			customPieceList.AddChild (new Label { Text = "No custom pieces yet." });
			return;
		}

		foreach (var file in jsonFiles) {
			var pieceName = file.Replace (".json", "");
			var row = new HBoxContainer ();
			row.AddThemeConstantOverride ("separation", 6);

			row.AddChild (new Label { Text = pieceName, SizeFlagsHorizontal = SizeFlags.ExpandFill });

			var editBtn = new Button { Text = "Edit" };
			var capturedFile = file;
			editBtn.Pressed += () => LoadCustomPiece (capturedFile);
			row.AddChild (editBtn);

			var dupeBtn = new Button { Text = "Duplicate" };
			dupeBtn.Pressed += () => DuplicateCustomPiece (capturedFile);
			row.AddChild (dupeBtn);

			var delBtn = new Button { Text = "Delete" };
			delBtn.AddThemeColorOverride ("font_color", new Color (1, 0.35f, 0.35f));
			delBtn.Pressed += () => DeleteCustomPiece (capturedFile);
			row.AddChild (delBtn);

			customPieceList.AddChild (row);
		}
	}

	private void LoadCustomPiece (string filename) {
		var path = $"user://pieces/{filename}";
		using var f = FileAccess.Open (path, FileAccess.ModeFlags.Read);
		if (f == null) {
			ShowFeedback ($"Cannot open {filename}", false);
			return;
		}
		try {
			LoadFromJson (f.GetAsText ());
			ShowFeedback ($"Loaded {filename} for editing.", true);
		} catch (Exception e) {
			ShowFeedback ($"Failed to parse {filename}: {e.Message}", false);
		}
	}

	private void DuplicateCustomPiece (string filename) {
		LoadCustomPiece (filename);
		nameField.Text = nameField.Text + "_copy";
		fenField.Text = "";
		ShowFeedback ("Duplicated — change name and FEN char before saving.", true);
	}

	private void DeleteCustomPiece (string filename) {
		var path = $"user://pieces/{filename}";
		var err = DirAccess.RemoveAbsolute (path);
		if (err == Error.Ok) {
			// Also delete sprites if they exist.
			var baseName = filename.Replace (".json", "");
			DirAccess.RemoveAbsolute ($"user://pieces/White{baseName}.png");
			DirAccess.RemoveAbsolute ($"user://pieces/Black{baseName}.png");
			ShowFeedback ($"Deleted {filename}", true);
			PieceLibrary.Initialize ();
			PieceValueEstimator.ResetCache ();
		} else {
			ShowFeedback ($"Failed to delete {filename}", false);
		}
		RefreshCustomPieceList ();
	}

	private class MoveEntryUI {
		public VBoxContainer Container;
		public OptionButton TypeDropdown;
		public VBoxContainer PropsContainer;
		public Label DescLabel;
		public Label WarningLabel;
		public readonly Dictionary<string, Control> PropFields = new ();
	}
}
