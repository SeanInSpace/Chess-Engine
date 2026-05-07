using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Standalone board evaluator / position editor. Lets users paste a FEN,
// view the board, see material counts, and run the AI search to find the
// best move and evaluation score.
public partial class BoardEvaluatorUI : Control {

	private const int SquareSize = 34;
	private const float PieceScale = 0.12f;

	private LineEdit fenInput;
	private Label whiteEvalLabel;
	private Label blackEvalLabel;
	private Label statusLabel;
	private RichTextLabel materialLabel;
	private Label bestMoveLabel;
	private Node2D boardRoot;

	private BoardState board;
	private readonly List<Node2D> pieceNodes = new ();

	public override void _Ready () {
		if (!PieceLibrary.IsInitialized) PieceLibrary.Initialize ();
		Rules.Variant = null;

		fenInput = GetNode<LineEdit> ("%FenInput");
		whiteEvalLabel = GetNode<Label> ("%WhiteEvalLabel");
		blackEvalLabel = GetNode<Label> ("%BlackEvalLabel");
		statusLabel = GetNode<Label> ("%StatusLabel");
		materialLabel = GetNode<RichTextLabel> ("%MaterialLabel");
		bestMoveLabel = GetNode<Label> ("%BestMoveLabel");
		boardRoot = GetNode<Node2D> ("%BoardRoot");

		GetNode<Button> ("%BackButton").Pressed += () =>
			GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
		GetNode<Button> ("%LoadButton").Pressed += OnLoad;
		GetNode<Button> ("%AnalyzeButton").Pressed += OnAnalyze;

		// Build "Play from here" buttons.
		BuildPlayButtons ();

		DrawBoard ();
		OnLoad ();
	}

	private void DrawBoard () {
		Color light = new Color (0.95f, 0.84f, 0.67f);
		Color dark = new Color (0.58f, 0.48f, 0.37f);
		var config = GetNodeOrNull<GameConfig> ("/root/GameConfig");
		if (config != null) { light = config.LightSquareColor; dark = config.DarkSquareColor; }

		for (int x = 0; x < 8; x++) {
			for (int y = 0; y < 8; y++) {
				var sq = new ColorRect {
					Size = new Vector2 (SquareSize, SquareSize),
					Color = ((x + y) % 2 == 0) ? light : dark,
					Position = new Vector2 (x * SquareSize, (7 - y) * SquareSize),
				};
				boardRoot.AddChild (sq);
			}
		}
	}

	private void OnLoad () {
		var fen = fenInput.Text.Trim ();
		if (string.IsNullOrEmpty (fen)) return;

		try {
			board = Fen.Parse (fen);
		} catch (Exception e) {
			statusLabel.Text = $"FEN error: {e.Message}";
			return;
		}

		RebuildPieceViews ();
		UpdateEvaluation ();
		bestMoveLabel.Text = "—";
	}

	private void RebuildPieceViews () {
		foreach (var node in pieceNodes) {
			boardRoot.RemoveChild (node);
			node.QueueFree ();
		}
		pieceNodes.Clear ();

		foreach (var piece in board.AllPieces ()) {
			var view = new PieceView ();
			view.Bind (piece);
			view.Scale = new Vector2 (PieceScale, PieceScale);
			view.Position = new Vector2 (
				piece.Position.X * SquareSize + SquareSize / 2,
				(7 - piece.Position.Y) * SquareSize + SquareSize / 2);
			view.ZIndex = 2;
			boardRoot.AddChild (view);
			pieceNodes.Add (view);
		}
	}

	private void UpdateEvaluation () {
		if (board == null) return;

		int whiteEval = Evaluator.Evaluate (board, PieceColor.White);
		int blackEval = Evaluator.Evaluate (board, PieceColor.Black);
		whiteEvalLabel.Text = $"White: {FormatEval (whiteEval)}";
		blackEvalLabel.Text = $"Black: {FormatEval (blackEval)}";

		var status = Rules.Status (board);
		statusLabel.Text = $"Status: {status}  |  {board.SideToMove} to move";

		UpdateMaterial ();
	}

	private void UpdateMaterial () {
		var whitePieces = new Dictionary<string, int> ();
		var blackPieces = new Dictionary<string, int> ();
		int whiteMaterial = 0, blackMaterial = 0;

		foreach (var piece in board.AllPieces ()) {
			var dict = piece.Color == PieceColor.White ? whitePieces : blackPieces;
			dict.TryGetValue (piece.Id, out int count);
			dict[piece.Id] = count + 1;
			if (piece.Color == PieceColor.White)
				whiteMaterial += piece.Value;
			else
				blackMaterial += piece.Value;
		}

		var text = $"[b]White[/b] ({whiteMaterial / 100f:F1}): ";
		text += string.Join (", ", whitePieces.Select (kv => $"{kv.Value}x {kv.Key}"));
		text += $"\n[b]Black[/b] ({blackMaterial / 100f:F1}): ";
		text += string.Join (", ", blackPieces.Select (kv => $"{kv.Value}x {kv.Key}"));

		int diff = whiteMaterial - blackMaterial;
		if (diff != 0) {
			string advantage = diff > 0 ? "White" : "Black";
			text += $"\n\n[b]Advantage:[/b] {advantage} +{Math.Abs (diff) / 100f:F1}";
		}

		materialLabel.Text = text;
	}

	private void OnAnalyze () {
		if (board == null) return;

		bestMoveLabel.Text = "Thinking...";

		// Run depth-3 search.
		var (move, score) = Search.FindBest (board, board.SideToMove, 3);
		if (move == null) {
			bestMoveLabel.Text = "No legal moves.";
			return;
		}

		string from = SquareToAlg (move.From);
		string to = SquareToAlg (move.To);
		bestMoveLabel.Text = $"{from}{to}  ({FormatEval (score)})";
	}

	private void BuildPlayButtons () {
		var analyzeBtn = GetNode<Button> ("%AnalyzeButton");
		var parent = analyzeBtn.GetParent () as VBoxContainer;
		if (parent == null) return;

		parent.AddChild (new HSeparator ());

		var playHeader = new Label { Text = "Play from this position" };
		playHeader.AddThemeFontSizeOverride ("font_size", 18);
		playHeader.AddThemeColorOverride ("font_color", new Color (0.85f, 0.85f, 0.85f));
		parent.AddChild (playHeader);

		var btnRow = new HBoxContainer ();
		btnRow.AddThemeConstantOverride ("separation", 8);

		var vsHumanBtn = new Button { Text = "vs Human", CustomMinimumSize = new Vector2 (0, 35) };
		vsHumanBtn.Pressed += () => StartGame (GameConfig.GameMode.LocalHuman);
		btnRow.AddChild (vsHumanBtn);

		var vsAIBtn = new Button { Text = "vs AI", CustomMinimumSize = new Vector2 (0, 35) };
		vsAIBtn.Pressed += () => StartGame (GameConfig.GameMode.LocalAI);
		btnRow.AddChild (vsAIBtn);

		parent.AddChild (btnRow);
	}

	private void StartGame (GameConfig.GameMode mode) {
		var fen = fenInput.Text.Trim ();
		if (string.IsNullOrEmpty (fen)) return;

		var config = GetNode<GameConfig> ("/root/GameConfig");
		config.Reset ();
		config.Mode = mode;
		config.StartingFen = fen;
		config.LocalColor = PieceColor.White;
		config.Variant = "Standard";
		GetTree ().ChangeSceneToFile ("res://Main/Main.tscn");
	}

	private static string FormatEval (int cp) {
		float pawns = cp / 100f;
		string sign = pawns >= 0 ? "+" : "";
		return $"{sign}{pawns:F2}";
	}

	private static string SquareToAlg (Position pos) {
		return $"{(char) ('a' + pos.X)}{pos.Y + 1}";
	}
}
