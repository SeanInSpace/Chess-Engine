using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

// Drives the game loop, owns the authoritative BoardState, and synchronises
// a parallel dictionary of PieceView sprites for display.
//
// Network-aware: when GameConfig.Mode is NetworkHost or NetworkClient, the
// engine gates input to the local player's turn, sends/receives moves via
// NetworkManager, syncs clocks, and provides resign/draw/chat UI.
// All network paths are guarded by `if (isNetworkGame)` so the local-play
// code path is unchanged.
public partial class ChessEngine : Node2D {
	// --- core state ---
	private DebugMovePieces debugMovePieces;
	private BoardState board;
	private readonly Dictionary<PieceData, PieceView> views = new ();
	private string startingFEN;
	private Position? selectedPiecePosition;
	private bool whiteAtBottom = true;

	// --- UI: highlights ---
	private bool showLegalMoves = true;
	private readonly List<ColorRect> highlightNodes = new ();

	// --- UI: promotion dialog ---
	private bool awaitingPromotion;
	private Position pendingPromotionFrom;
	private Position pendingPromotionTo;
	private PieceData pendingPromotionPawn;
	private PieceData pendingPromotionCaptured;
	private Node2D promotionContainer;
	private readonly string[] promotionOptions = { "Queen", "Rook", "Bishop", "Knight" };
	private readonly List<Vector2> promotionSpritePositions = new ();

	// --- UI: status + notation ---
	private Label statusLabel;
	private RichTextLabel notationLabel;
	private readonly List<string> moveHistory = new ();
	private int moveNumber = 1;
	private bool gameOver;

	// --- network ---
	private GameConfig config;
	private NetworkManager network;
	private bool isNetworkGame;
	private PieceColor localColor;
	private bool isRemoteMove; // true while processing incoming network move

	// --- clock ---
	private ChessClock clock;
	private Label whiteClockLabel;
	private Label blackClockLabel;
	private double clockSyncTimer;
	private const double ClockSyncInterval = 5.0;

	// --- chat ---
	private VBoxContainer chatContainer;
	private RichTextLabel chatHistory;
	private LineEdit chatInput;

	// --- resign / draw ---
	private Button resignButton;
	private Button drawButton;
	private bool drawOfferPending;

	// --- AI ---
	private bool isAIGame;
	private PieceColor aiColor;
	private readonly Random rng = new ();
	private double aiMoveDelay;
	private const double AiThinkTime = 0.4;

	// --- variant phases ---
	private bool awaitingSecondPhase;  // Duck Chess: waiting for duck placement
	private bool awaitingDrawbackSelection; // Chaos Chess: waiting for drawback pick
	private PieceColor secondPhaseSide; // who needs to do the second phase
	private DrawbackSelectionPanel drawbackPanel;

	// --- board history (FEN snapshots for replay) ---
	private readonly List<string> boardHistory = new ();
	private int historyIndex = -1;
	private bool isViewingHistory;
	private Label historyLabel;

	// --- fog of war overlay ---
	// 64 ColorRect tiles, one per board square. Hidden by default; shown on
	// squares the active observer cannot see when the Fog of War variant is
	// active. The fog tiles sit at ZIndex 3 so they cover pieces (Z=2) and
	// highlights (Z=1). Opponent piece views on non-visible squares are also
	// hidden directly (so they don't show through e.g. promotion sprite calls).
	private readonly ColorRect[,] fogTiles = new ColorRect[BoardLength, BoardLength];

	// --- constants ---
	private const int SquareSize = 34;
	private const int PieceOffset = 17;
	private const float PieceScale = .12f;
	private const int BoardLength = 8;

	public ChessEngine () {
		startingFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
		selectedPiecePosition = null;
	}

	public override void _Ready () {
		config = GetNode<GameConfig> ("/root/GameConfig");
		isNetworkGame = config.Mode == GameConfig.GameMode.NetworkHost
					 || config.Mode == GameConfig.GameMode.NetworkClient;
		isAIGame = config.Mode == GameConfig.GameMode.LocalAI;
		localColor = config.LocalColor;
		aiColor = localColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
		showLegalMoves = config.ShowLegalMoves;
		if (!string.IsNullOrEmpty (config.StartingFen))
			startingFEN = config.StartingFen;

		// Set up the variant rules.
		Rules.Variant = VariantFactory.Create (config.Variant);
		GD.Print ($"[Variant] config='{config.Variant}' created={Rules.Variant.Id}");
		if (Rules.Variant is ChaosChessRules chaosInit) {
			chaosInit.Interval = config.ChaosInterval;
			chaosInit.DefaultTimer = config.ChaosTimerLength;
			GD.Print ($"[Chaos] interval={chaosInit.Interval} timer={chaosInit.DefaultTimer}");
		}
		if (Rules.Variant.StartingFen != null) startingFEN = Rules.Variant.StartingFen;

		AddChild (new ChessBoard ());
		if (!PieceLibrary.IsInitialized) PieceLibrary.Initialize ();
		board = Fen.Parse (startingFEN);
		BuildPieceViews ();
		BuildFogOverlay ();
		RefreshFog ();

		// --- scene-defined UI ---
		debugMovePieces = GetNode<DebugMovePieces> ("%DebugToggle");
		var hintsToggle = GetNode<CheckButton> ("%HintsToggle");
		hintsToggle.ButtonPressed = showLegalMoves;
		hintsToggle.Toggled += pressed => showLegalMoves = pressed;

		statusLabel = GetNode<Label> ("%StatusLabel");
		notationLabel = GetNode<RichTextLabel> ("%NotationLabel");
		historyLabel = GetNode<Label> ("%HistoryLabel");
		whiteClockLabel = GetNode<Label> ("%WhiteClockLabel");
		blackClockLabel = GetNode<Label> ("%BlackClockLabel");

		var menuBtn = GetNode<Button> ("%MenuButton");
		menuBtn.Pressed += () => {
			if (isNetworkGame) {
				network?.Shutdown ();
				config.Network = null;
			}
			GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
		};

		// History navigation buttons.
		GetNode<Button> ("%FirstBtn").Pressed += () => NavigateHistory (0);
		GetNode<Button> ("%PrevBtn").Pressed += () => NavigateHistory (historyIndex - 1);
		GetNode<Button> ("%NextBtn").Pressed += () => NavigateHistory (historyIndex + 1);
		GetNode<Button> ("%LastBtn").Pressed += () => NavigateHistory (boardHistory.Count - 1);

		boardHistory.Add (startingFEN);
		historyIndex = 0;
		UpdateHistoryLabel ();

		// --- network setup ---
		if (isNetworkGame) {
			network = config.Network;
			if (network != null) {
				network.MessageReceived += OnNetworkMessage;
				network.Transport.PeerDisconnected += OnPeerDisconnected;
			}
			// Flip board if playing as Black.
			if (localColor == PieceColor.Black && whiteAtBottom) FlipBoard ();

			BuildNetworkUI (GetNode<CanvasLayer> ("Camera2D/CanvasLayer"));
		}

		// --- clock setup ---
		if (config.TimePreset != TimeControlPreset.None) {
			clock = new ChessClock (config.BaseTimeSeconds, config.IncrementSeconds);
			clock.OnFlag += OnClockFlag;
			clock.Start ();
			SetupClockLabels ();
		}

		UpdateStatusLabel ();
	}

	public override void _Process (double delta) {
		// AI move logic — blocked during second-phase and drawback selection.
		if (isAIGame && !gameOver && !awaitingSecondPhase && !awaitingDrawbackSelection
			&& board.SideToMove == aiColor) {
			aiMoveDelay += delta;
			if (aiMoveDelay >= AiThinkTime) {
				aiMoveDelay = 0;
				MakeAIMove ();
			}
		}

		if (clock != null && !gameOver && !awaitingDrawbackSelection) {
			clock.Update (delta);
			UpdateClockDisplay ();

			// Host sends periodic clock sync.
			if (isNetworkGame && config.Mode == GameConfig.GameMode.NetworkHost) {
				clockSyncTimer += delta;
				if (clockSyncTimer >= ClockSyncInterval) {
					clockSyncTimer = 0;
					SendClockSync ();
				}
			}
		}
	}

	public override void _Input (InputEvent @event) {
		if (@event is InputEventMouseButton click && click.Pressed && click.ButtonIndex == MouseButton.Left) {
			HandleMouseClick ();
		}
		if (@event.IsActionPressed ("flipBoard")) {
			FlipBoard ();
		}
	}

	// ====================== CLICK HANDLING ======================

	private void HandleMouseClick () {
		if (gameOver) return;

		// If viewing history, snap back to the live position first.
		if (isViewingHistory) {
			NavigateHistory (boardHistory.Count - 1);
			RebuildViewsFromBoard ();
			return;
		}

		// Block input when it's not the local player's turn.
		if (isNetworkGame && board.SideToMove != localColor) return;
		if (isAIGame && board.SideToMove == aiColor) return;

		if (awaitingPromotion) {
			HandlePromotionClick ();
			return;
		}

		// Duck Chess: waiting for duck placement click.
		if (awaitingSecondPhase) {
			HandleSecondPhaseClick ();
			return;
		}

		// Chaos Chess: drawback selection is handled by the panel, not clicks.
		if (awaitingDrawbackSelection) return;

		Vector2I clicked = ScreenToBoard (GetGlobalMousePosition ());
		if (!board.InBounds (clicked.X, clicked.Y)) return;

		var pos = new Position (clicked.X, clicked.Y);
		if (selectedPiecePosition.HasValue) {
			HandleSelectedPieceMove (pos);
		} else {
			HandlePieceSelection (pos);
		}
	}

	private void HandlePieceSelection (Position pos) {
		var clicked = board.GetPiece (pos);
		if (clicked != null && clicked.Color == board.SideToMove) {
			selectedPiecePosition = pos;
			ShowHighlights (pos);
		}
	}

	private void HandleSelectedPieceMove (Position to) {
		var from = selectedPiecePosition.Value;
		var moving = board.GetPiece (from);
		if (moving == null) { Deselect (); return; }

		var occupant = board.GetPiece (to);
		if (occupant != null && occupant.Color == board.SideToMove && to != from) {
			selectedPiecePosition = to;
			ShowHighlights (to);
			return;
		}

		MoveAction action = FindMoveAction (moving, from, to);
		if (action == null && debugMovePieces.IsToggled) {
			action = SynthesiseDebugAction (from, to, moving);
		}

		if (action is PromotionAction) {
			ShowPromotionDialog (from, to, moving, board.GetPiece (to));
			return;
		}

		if (action != null) {
			ExecuteMove (action);
		}
		Deselect ();
	}

	private void Deselect () {
		ClearHighlights ();
		selectedPiecePosition = null;
	}

	// ====================== MOVE EXECUTION ======================

	private void ExecuteMove (MoveAction action) {
		// King capture handling:
		//   - Variants like Fog of War / Antichess legitimately allow this
		//     and the game ends when a king dies.
		//   - Other variants treat king capture as a bug — the game should
		//     have ended at checkmate first.
		bool variantAllowsKingCapture = Rules.Variant != null && Rules.Variant.AllowKingCapture;
		foreach (var removed in action.Removals) {
			if (removed.HasTag ("royal")) {
				if (variantAllowsKingCapture) {
					ApplyAction (action);
					EndGame ($"{board.SideToMove} wins — king captured!", GameStatus.Checkmate);
					return;
				}
				GD.PrintErr ($"[BUG] King captured! {action.From}→{action.To} by {board.SideToMove}. This should not happen.");
				EndGame ($"{board.SideToMove} wins — king captured.", GameStatus.Checkmate);
				return;
			}
		}

		var sideJustMoved = board.SideToMove;
		ApplyAction (action);
		Rules.Variant?.OnMoveApplied (board, action, sideJustMoved);

		// Check for second-phase turn (Duck Chess duck placement).
		if (Rules.Variant != null && Rules.Variant.RequiresSecondPhase (board)
			&& action is not DuckPlacementAction) {
			// Don't switch side yet — the same player must place the duck.
			secondPhaseSide = sideJustMoved;
			awaitingSecondPhase = true;
			ClearHighlights ();
			selectedPiecePosition = null;
			ShowSecondPhaseHighlights ();

			// Send the normal move to remote, duck placement follows separately.
			SendMoveToNetwork (action);

			// AI handles second phase immediately.
			if (isAIGame && sideJustMoved == aiColor) {
				MakeAISecondPhase ();
			}
			return;
		}

		CompleteMove (action, sideJustMoved);
	}

	// Called after the normal move (and second phase if applicable) to finish the turn.
	private void CompleteMove (MoveAction action, PieceColor sideJustMoved) {
		board.SwitchSide ();
		// In hot-seat Fog of War, the observer flips with side to move — refresh.
		RefreshFog ();

		if (clock != null) {
			clock.SwitchSide (sideJustMoved);
			if (isNetworkGame && config.Mode == GameConfig.GameMode.NetworkHost) {
				SendClockSync ();
				clockSyncTimer = 0;
			}
		}

		RecordNotation (action);
		RecordBoardState ();
		UpdateStatusLabel ();
		ClearHighlights ();
		selectedPiecePosition = null;
		SendMoveToNetwork (action);

		// Chaos Chess: advance turn counter after Black's move (= 1 full turn).
		if (Rules.Variant is ChaosChessRules chaos) {
			if (sideJustMoved == PieceColor.Black)
				chaos.AdvanceTurn ();
			UpdateActiveDrawbacksDisplay (chaos);
			GD.Print ($"[Chaos] turns={chaos.TurnsSinceLastSelection}/{chaos.Interval} due={chaos.SelectionDue} active={chaos.ActiveDrawbacks.Count}");
			if (chaos.SelectionDue && !gameOver) {
				GD.Print ("[Chaos] Showing drawback selection panel");
				awaitingDrawbackSelection = true;
				ShowDrawbackSelection (chaos);
				if (isAIGame && board.SideToMove == aiColor) {
					MakeAIDrawbackSelection (chaos);
				}
			}
		}
	}

	private void SendMoveToNetwork (MoveAction action) {
		if (!isNetworkGame || isRemoteMove || network == null) return;
		var payload = new MovePayload {
			FromX = action.From.X, FromY = action.From.Y,
			ToX = action.To.X, ToY = action.To.Y,
			PromotionChoice = (action is PromotionAction pa) ? pa.PromotedToId : null,
		};
		network.Send (new NetMessage {
			Type = NetMessageType.Move,
			Payload = JsonSerializer.Serialize (payload),
		});
	}

	private MoveAction FindMoveAction (PieceData piece, Position from, Position to,
									   string promotionFilter = null) {
		// Use GenerateLegalMoves so drawback filters (Chaos Chess) are respected.
		foreach (var action in Rules.GenerateLegalMoves (board, piece.Color)) {
			if (action.From != from || action.To != to) continue;
			if (promotionFilter != null && action is PromotionAction pa
				&& pa.PromotedToId != promotionFilter) continue;
			return action;
		}
		// Debug mode bypass — raw piece moves, ignoring filters.
		if (debugMovePieces.IsToggled) {
			foreach (var primitive in piece.Moves) {
				foreach (var action in Enumerable.ToList (primitive.GenerateMoves (board, from))) {
					if (action.To != to) continue;
					return action;
				}
			}
		}
		return null;
	}

	private MoveAction SynthesiseDebugAction (Position from, Position to, PieceData moving) {
		var occupant = board.GetPiece (to);
		if (occupant == null || occupant == moving)
			return new SimpleMove (from, to, moving);
		return new CaptureMove (from, to, moving, occupant);
	}

	private void ApplyAction (MoveAction action) {
		action.Apply (board);
		foreach (var removed in action.Removals) {
			if (views.TryGetValue (removed, out var view)) {
				RemoveChild (view); view.QueueFree (); views.Remove (removed);
			}
		}
		foreach (var (piece, newPos) in action.Movements) {
			if (!views.TryGetValue (piece, out var view)) {
				view = new PieceView ();
				view.Bind (piece);
				view.Scale = new Vector2 (PieceScale, PieceScale);
				view.ZIndex = 2;
				AddChild (view);
				views[piece] = view;
			}
			view.Position = BoardToScreen (newPos.X, newPos.Y);
		}
		RefreshFog ();
	}

	// ====================== AI ======================

	private void MakeAIMove () {
		bool debug = debugMovePieces != null && debugMovePieces.IsToggled;
		var sw = debug ? System.Diagnostics.Stopwatch.StartNew () : null;
		var chosen = ChessAI.ChooseMove (board, aiColor, config.AiDifficulty, rng);
		if (debug && sw != null) {
			sw.Stop ();
			GD.Print ($"[AI] difficulty={config.AiDifficulty} thinking time={sw.ElapsedMilliseconds}ms move={(chosen != null ? $"{chosen.From}->{chosen.To}" : "null")}");
		}
		if (chosen == null) return;
		ExecuteMove (chosen);
	}

	private void MakeAISecondPhase () {
		if (Rules.Variant is DuckChessRules duck) {
			var placements = duck.GenerateDuckPlacements (board).ToList ();
			if (placements.Count > 0) {
				var chosen = config.AiDifficulty > 0
					? ChessAI.ChooseBestAction (board, aiColor, placements.Cast<MoveAction> ().ToList ())
					: placements[rng.Next (placements.Count)];
				ApplyAction (chosen);
				awaitingSecondPhase = false;
				CompleteMove (chosen, secondPhaseSide);
			}
		}
	}

	private void MakeAIDrawbackSelection (ChaosChessRules chaos) {
		var options = DrawbackRegistry.GetRandom (3, chaos.DefaultTimer, rng);
		var picked = options[rng.Next (options.Count)];
		chaos.ApplyDrawback (picked, board);
		awaitingDrawbackSelection = false;
	}

	// ====================== SECOND PHASE (Duck Chess) ======================

	private void HandleSecondPhaseClick () {
		Vector2I clicked = ScreenToBoard (GetGlobalMousePosition ());
		if (!board.InBounds (clicked.X, clicked.Y)) return;

		var pos = new Position (clicked.X, clicked.Y);
		if (board.GetPiece (pos) != null) return; // must be empty

		if (Rules.Variant is DuckChessRules duck) {
			var duckPos = board.Extensions.TryGetValue ("DuckPosition", out var v) ? (Position?) v : null;
			if (duckPos.HasValue && pos == duckPos.Value) return; // can't stay in same spot

			var placements = duck.GenerateDuckPlacements (board).ToList ();
			var chosen = placements.FirstOrDefault (p => p.To == pos);
			if (chosen == null) return;

			ApplyAction (chosen);
			awaitingSecondPhase = false;
			ClearHighlights ();
			CompleteMove (chosen, secondPhaseSide);
		}
	}

	private void ShowSecondPhaseHighlights () {
		ClearHighlights ();
		if (Rules.Variant is DuckChessRules duck) {
			foreach (var placement in duck.GenerateDuckPlacements (board)) {
				AddHighlightRect (placement.To, new Color (0.9f, 0.7f, 0.1f, 0.3f)); // gold for duck
			}
		}
	}

	// ====================== DRAWBACK SELECTION (Chaos Chess) ======================

	private void ShowDrawbackSelection (ChaosChessRules chaos) {
		if (drawbackPanel != null) {
			drawbackPanel.GetParent ()?.RemoveChild (drawbackPanel);
			drawbackPanel.QueueFree ();
		}

		// Pause the clock while choosing.
		clock?.Pause ();

		// Timer scales with game time: 10% of base time, clamped to 5–30s.
		double selectionTime = 15.0;
		if (config.TimePreset != TimeControlPreset.None)
			selectionTime = Math.Clamp (config.BaseTimeSeconds * 0.1, 5.0, 30.0);

		var options = DrawbackRegistry.GetRandom (3, chaos.DefaultTimer, rng);
		drawbackPanel = new DrawbackSelectionPanel ();
		// Whoever's turn it is to move picks the drawback.
		drawbackPanel.Build (options, selectionTime, board.SideToMove);
		drawbackPanel.DrawbackChosen += drawback => {
			chaos.ApplyDrawback (drawback, board);
			GD.Print ($"[Chaos] Applied: {drawback.Name} ({drawback.RemainingTurns} turns)");
			awaitingDrawbackSelection = false;
			drawbackPanel.GetParent ()?.RemoveChild (drawbackPanel);
			drawbackPanel.QueueFree ();
			drawbackPanel = null;
			clock?.Resume ();
			// Refresh visuals for instant-effect drawbacks (e.g., BishopKnightSwap).
			RebuildViewsFromBoard ();
			UpdateActiveDrawbacksDisplay (chaos);
			UpdateStatusLabel ();
		};

		var section = GetNodeOrNull<VBoxContainer> ("%DrawbackSection");
		if (section != null) {
			section.AddChild (drawbackPanel);
		} else {
			var canvasLayer = GetNode<CanvasLayer> ("Camera2D/CanvasLayer");
			canvasLayer.AddChild (drawbackPanel);
		}
	}

	private readonly List<Node> activeDrawbackLabels = new ();

	private void UpdateActiveDrawbacksDisplay (ChaosChessRules chaos) {
		// Clear old labels.
		foreach (var node in activeDrawbackLabels) {
			node.GetParent ()?.RemoveChild (node);
			node.QueueFree ();
		}
		activeDrawbackLabels.Clear ();

		var section = GetNodeOrNull<VBoxContainer> ("%DrawbackSection");
		if (section == null || chaos.ActiveDrawbacks.Count == 0) return;

		var header = new Label { Text = "Active Rules (both players):" };
		header.AddThemeFontSizeOverride ("font_size", 13);
		header.AddThemeColorOverride ("font_color", new Color (1f, 0.85f, 0.3f));
		section.AddChild (header);
		activeDrawbackLabels.Add (header);

		foreach (var db in chaos.ActiveDrawbacks) {
			string timer = db.IsPermanent ? "permanent" : $"{db.RemainingTurns} turns left";
			var label = new Label {
				Text = $"  {db.Name} — {timer}",
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
			};
			label.AddThemeFontSizeOverride ("font_size", 12);
			label.AddThemeColorOverride ("font_color", new Color (0.75f, 0.75f, 0.75f));
			section.AddChild (label);
			activeDrawbackLabels.Add (label);

			var desc = new Label {
				Text = $"    {db.Description}",
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
			};
			desc.AddThemeFontSizeOverride ("font_size", 11);
			desc.AddThemeColorOverride ("font_color", new Color (0.55f, 0.55f, 0.55f));
			section.AddChild (desc);
			activeDrawbackLabels.Add (desc);
		}
	}

	// ====================== NETWORK MESSAGE HANDLING ======================

	private void OnNetworkMessage (int peerId, NetMessage msg) {
		switch (msg.Type) {
			case NetMessageType.Move:
				HandleRemoteMove (msg.Payload);
				break;
			case NetMessageType.Resign:
				EndGame ($"Opponent resigned. {localColor} wins!", GameStatus.Resigned);
				break;
			case NetMessageType.DrawOffer:
				ShowDrawOfferDialog ();
				break;
			case NetMessageType.DrawAccept:
				EndGame ("Draw by agreement.", GameStatus.DrawAgreed);
				break;
			case NetMessageType.DrawDecline:
				drawOfferPending = false;
				if (drawButton != null) { drawButton.Disabled = false; drawButton.Text = "Offer Draw"; }
				AddChatSystem ("Draw offer declined.");
				break;
			case NetMessageType.ClockSync:
				HandleClockSync (msg.Payload);
				break;
			case NetMessageType.Chat:
				HandleChatReceived (msg.Payload);
				break;
		}
	}

	private void HandleRemoteMove (string payloadJson) {
		var payload = JsonSerializer.Deserialize<MovePayload> (payloadJson,
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
		if (payload == null) return;

		var from = new Position (payload.FromX, payload.FromY);
		var to = new Position (payload.ToX, payload.ToY);
		var piece = board.GetPiece (from);
		if (piece == null) { GD.PrintErr ("Network desync: no piece at " + from); return; }

		var action = FindMoveAction (piece, from, to, payload.PromotionChoice);
		if (action == null) { GD.PrintErr ("Network desync: no legal move " + from + "→" + to); return; }

		isRemoteMove = true;
		ExecuteMove (action);
		isRemoteMove = false;
	}

	private void OnPeerDisconnected (int peerId) {
		if (!gameOver) {
			EndGame ("Opponent disconnected. You win!", GameStatus.Resigned);
		}
	}

	// ====================== CLOCK ======================

	private void SetupClockLabels () {
		// Labels already exist in the scene. If playing as Black in network,
		// swap so the opponent's clock appears on top.
		if (isNetworkGame && localColor == PieceColor.Black) {
			var tmp = whiteClockLabel;
			whiteClockLabel = blackClockLabel;
			blackClockLabel = tmp;
		}
	}

	private void UpdateClockDisplay () {
		if (whiteClockLabel != null)
			whiteClockLabel.Text = $"W: {ChessClock.FormatTime (clock.WhiteTimeRemaining)}";
		if (blackClockLabel != null) {
			blackClockLabel.Text = $"B: {ChessClock.FormatTime (clock.BlackTimeRemaining)}";
		}
		// Red color when under 10 seconds.
		SetClockColor (whiteClockLabel, clock.WhiteTimeRemaining);
		SetClockColor (blackClockLabel, clock.BlackTimeRemaining);
	}

	private static void SetClockColor (Label label, double time) {
		if (label == null) return;
		label.AddThemeColorOverride ("font_color", time < 10 ? new Color (1, 0.3f, 0.3f) : Colors.White);
	}

	private void SendClockSync () {
		if (network == null || clock == null) return;
		var payload = new ClockSyncPayload {
			WhiteTime = clock.WhiteTimeRemaining,
			BlackTime = clock.BlackTimeRemaining,
			ActiveSide = clock.ActiveSide.ToString (),
		};
		network.Send (new NetMessage {
			Type = NetMessageType.ClockSync,
			Payload = JsonSerializer.Serialize (payload),
		});
	}

	private void HandleClockSync (string payloadJson) {
		if (clock == null) return;
		var payload = JsonSerializer.Deserialize<ClockSyncPayload> (payloadJson,
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
		if (payload == null) return;
		var active = payload.ActiveSide == "White" ? PieceColor.White : PieceColor.Black;
		clock.ForceState (payload.WhiteTime, payload.BlackTime, active);
	}

	private void OnClockFlag (PieceColor flaggedSide) {
		string winner = Rules.Opponent (flaggedSide).ToString ();
		EndGame ($"{flaggedSide} ran out of time. {winner} wins!", GameStatus.FlagFall);

		if (isNetworkGame && config.Mode == GameConfig.GameMode.NetworkHost) {
			network?.Send (new NetMessage { Type = NetMessageType.Resign,
				Payload = $"FlagFall:{flaggedSide}" });
		}
	}

	// ====================== RESIGN / DRAW ======================

	private void BuildNetworkUI (CanvasLayer canvasLayer) {
		var netSection = GetNode<VBoxContainer> ("%NetworkSection");

		resignButton = new Button { Text = "Resign" };
		resignButton.Pressed += OnResignPressed;
		netSection.AddChild (resignButton);

		drawButton = new Button { Text = "Offer Draw" };
		drawButton.Pressed += OnDrawOfferPressed;
		netSection.AddChild (drawButton);

		BuildChatUI (netSection);
	}

	private void OnResignPressed () {
		if (gameOver) return;
		network?.Send (new NetMessage { Type = NetMessageType.Resign, Payload = "" });
		EndGame ($"You resigned. {Rules.Opponent (localColor)} wins.", GameStatus.Resigned);
	}

	private void OnDrawOfferPressed () {
		if (gameOver || drawOfferPending) return;
		drawOfferPending = true;
		drawButton.Disabled = true;
		drawButton.Text = "Draw offered...";
		network?.Send (new NetMessage { Type = NetMessageType.DrawOffer, Payload = "" });
	}

	private void ShowDrawOfferDialog () {
		AddChatSystem ("Opponent offers a draw.");
		// Simple accept/decline via temporary buttons.
		var acceptBtn = new Button { Text = "Accept Draw" };
		var declineBtn = new Button { Text = "Decline" };
		var row = new HBoxContainer ();
		row.AddChild (acceptBtn);
		row.AddChild (declineBtn);
		chatContainer.AddChild (row);

		acceptBtn.Pressed += () => {
			network?.Send (new NetMessage { Type = NetMessageType.DrawAccept, Payload = "" });
			EndGame ("Draw by agreement.", GameStatus.DrawAgreed);
			row.QueueFree ();
		};
		declineBtn.Pressed += () => {
			network?.Send (new NetMessage { Type = NetMessageType.DrawDecline, Payload = "" });
			AddChatSystem ("Draw declined.");
			row.QueueFree ();
		};
	}

	private void EndGame (string message, GameStatus status) {
		gameOver = true;
		statusLabel.Text = message;
		clock?.Stop ();
		// Reveal full board on game end (Fog of War only — no-op otherwise).
		RefreshFog ();
	}

	// ====================== CHAT ======================

	private void BuildChatUI (VBoxContainer parent) {
		chatContainer = new VBoxContainer ();
		chatContainer.AddThemeConstantOverride ("separation", 4);
		parent.AddChild (new HSeparator ());
		parent.AddChild (chatContainer);

		var chatLabel = new Label { Text = "Chat" };
		chatLabel.AddThemeFontSizeOverride ("font_size", 14);
		chatContainer.AddChild (chatLabel);

		var scrollBox = new ScrollContainer { CustomMinimumSize = new Vector2 (200, 130) };
		chatHistory = new RichTextLabel {
			BbcodeEnabled = true, FitContent = true,
			CustomMinimumSize = new Vector2 (190, 0),
			ScrollFollowing = true,
		};
		chatHistory.AddThemeFontSizeOverride ("normal_font_size", 12);
		scrollBox.AddChild (chatHistory);
		chatContainer.AddChild (scrollBox);

		var inputRow = new HBoxContainer ();
		chatInput = new LineEdit {
			PlaceholderText = "Type...",
			CustomMinimumSize = new Vector2 (150, 0),
		};
		chatInput.TextSubmitted += OnChatSubmit;
		inputRow.AddChild (chatInput);
		var sendBtn = new Button { Text = "Send" };
		sendBtn.Pressed += () => OnChatSubmit (chatInput.Text);
		inputRow.AddChild (sendBtn);
		chatContainer.AddChild (inputRow);
	}

	private void OnChatSubmit (string text) {
		if (string.IsNullOrWhiteSpace (text)) return;
		chatInput.Text = "";
		var sender = localColor == PieceColor.White ? "White" : "Black";
		AddChatMessage (sender, text);
		network?.Send (new NetMessage {
			Type = NetMessageType.Chat,
			Payload = JsonSerializer.Serialize (new ChatPayload { Sender = sender, Text = text }),
		});
	}

	private void HandleChatReceived (string payloadJson) {
		var payload = JsonSerializer.Deserialize<ChatPayload> (payloadJson,
			new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
		if (payload != null) AddChatMessage (payload.Sender, payload.Text);
	}

	private void AddChatMessage (string sender, string text) {
		chatHistory?.AppendText ($"[b]{sender}:[/b] {text}\n");
	}

	private void AddChatSystem (string text) {
		chatHistory?.AppendText ($"[i]{text}[/i]\n");
	}

	// ====================== HIGHLIGHTS ======================

	private void ShowHighlights (Position from) {
		ClearHighlights ();
		if (!showLegalMoves) return;
		var piece = board.GetPiece (from);
		if (piece == null) return;

		AddHighlightRect (from, new Color (0.95f, 0.85f, 0.25f, 0.35f));
		// Use GenerateLegalMoves so drawback filters are reflected in highlights.
		foreach (var action in Rules.GenerateLegalMoves (board, piece.Color)) {
			if (action.From != from) continue;
			bool isCapture = action is CaptureMove || action is EnPassantCaptureAction
							 || (action is PromotionAction pa && pa.Captured != null);
			var color = isCapture
				? new Color (0.85f, 0.25f, 0.25f, 0.35f)
				: new Color (0.25f, 0.80f, 0.30f, 0.35f);
			AddHighlightRect (action.To, color);
		}
	}

	private void AddHighlightRect (Position boardPos, Color color) {
		var screenCenter = BoardToScreen (boardPos.X, boardPos.Y);
		var rect = new ColorRect {
			Size = new Vector2 (SquareSize, SquareSize),
			Position = new Vector2 (screenCenter.X - PieceOffset, screenCenter.Y - PieceOffset),
			Color = color, ZIndex = 1,
		};
		AddChild (rect);
		highlightNodes.Add (rect);
	}

	private void ClearHighlights () {
		foreach (var node in highlightNodes) { RemoveChild (node); node.QueueFree (); }
		highlightNodes.Clear ();
	}

	// ====================== PROMOTION DIALOG ======================

	private void ShowPromotionDialog (Position from, Position to, PieceData pawn, PieceData captured) {
		awaitingPromotion = true;
		pendingPromotionFrom = from; pendingPromotionTo = to;
		pendingPromotionPawn = pawn; pendingPromotionCaptured = captured;

		ClearPromotionDialog ();
		promotionContainer = new Node2D { ZIndex = 10 };
		AddChild (promotionContainer);
		promotionSpritePositions.Clear ();

		var baseScreen = BoardToScreen (to.X, to.Y);
		for (int i = 0; i < promotionOptions.Length; i++) {
			var id = promotionOptions[i];
			var spriteCenter = new Vector2 (baseScreen.X, baseScreen.Y + i * SquareSize);
			var bg = new ColorRect {
				Size = new Vector2 (SquareSize, SquareSize),
				Color = i == 0 ? new Color (0.3f, 0.7f, 0.3f, 0.9f)
						: new Color (0.25f, 0.25f, 0.25f, 0.9f),
				Position = new Vector2 (spriteCenter.X - PieceOffset, spriteCenter.Y - PieceOffset),
			};
			promotionContainer.AddChild (bg);
			var sprite = new Sprite2D {
				Texture = ResourceLoader.Load<Texture2D> (
					$"res://Assets/Pieces/ChessPieces/{pawn.Color}{id}.png"),
				Scale = new Vector2 (PieceScale, PieceScale),
				Position = spriteCenter,
			};
			promotionContainer.AddChild (sprite);
			promotionSpritePositions.Add (spriteCenter);
		}
	}

	private void HandlePromotionClick () {
		var mousePos = GetGlobalMousePosition ();
		for (int i = 0; i < promotionSpritePositions.Count; i++) {
			var center = promotionSpritePositions[i];
			if (Math.Abs (mousePos.X - center.X) <= PieceOffset &&
				Math.Abs (mousePos.Y - center.Y) <= PieceOffset) {
				var action = new PromotionAction (
					pendingPromotionFrom, pendingPromotionTo,
					pendingPromotionPawn, pendingPromotionCaptured,
					promotionOptions[i], pendingPromotionPawn.Color);
				ClearPromotionDialog ();
				awaitingPromotion = false;
				ExecuteMove (action);
				return;
			}
		}
		ClearPromotionDialog ();
		awaitingPromotion = false;
		Deselect ();
	}

	private void ClearPromotionDialog () {
		if (promotionContainer != null) {
			RemoveChild (promotionContainer); promotionContainer.QueueFree ();
			promotionContainer = null;
		}
		promotionSpritePositions.Clear ();
	}

	// ====================== STATUS DISPLAY ======================

	private void UpdateStatusLabel () {
		var status = Rules.Status (board);
		var side = board.SideToMove;
		statusLabel.Text = status switch {
			GameStatus.Checkmate => $"Checkmate! {Rules.Opponent (side)} wins.",
			GameStatus.Stalemate => "Stalemate — draw.",
			GameStatus.Check => $"{side} to move (in check)",
			GameStatus.KingOfTheHill => $"King of the Hill! {Rules.Opponent (side)} wins.",
			GameStatus.ThreeCheckWin => $"Three checks! {Rules.Opponent (side)} wins.",
			GameStatus.AllPiecesCaptured => $"All pieces captured! {Rules.Opponent (side)} wins.",
			GameStatus.RacingKingsWin => $"Race won! {Rules.Opponent (side)} wins.",
			GameStatus.AtomicKingExploded => $"King exploded! {Rules.Opponent (side)} wins.",
			_ => $"{side} to move",
		};
		if (status != GameStatus.Ongoing && status != GameStatus.Check)
			gameOver = true;
	}

	// ====================== BOARD HISTORY ======================

	private void RecordBoardState () {
		var fen = FenExport.ToFen (board);
		// If we were viewing a past state, trim future states.
		if (historyIndex < boardHistory.Count - 1)
			boardHistory.RemoveRange (historyIndex + 1, boardHistory.Count - historyIndex - 1);
		boardHistory.Add (fen);
		historyIndex = boardHistory.Count - 1;
		isViewingHistory = false;
		UpdateHistoryLabel ();
	}

	private void NavigateHistory (int index) {
		index = Math.Clamp (index, 0, boardHistory.Count - 1);
		if (index == historyIndex) return;
		historyIndex = index;
		isViewingHistory = index < boardHistory.Count - 1;

		// Rebuild the board visually from the FEN snapshot.
		var snapshot = Fen.Parse (boardHistory[index]);
		RebuildViewsFromSnapshot (snapshot);
		UpdateHistoryLabel ();
	}

	private void RebuildViewsFromSnapshot (BoardState snapshot) {
		// Remove all existing views.
		foreach (var (_, view) in views) {
			RemoveChild (view);
			view.QueueFree ();
		}
		views.Clear ();

		// Create views from snapshot pieces.
		foreach (var piece in snapshot.AllPieces ()) {
			var view = new PieceView ();
			view.Bind (piece);
			view.Scale = new Vector2 (PieceScale, PieceScale);
			view.ZIndex = 2;
			view.Position = BoardToScreen (piece.Position.X, piece.Position.Y);
			AddChild (view);
			// Use a temporary mapping — we don't update the real board.
			views[piece] = view;
		}
		RefreshFog ();
	}

	private void RebuildViewsFromBoard () {
		foreach (var (_, view) in views) {
			RemoveChild (view);
			view.QueueFree ();
		}
		views.Clear ();
		BuildPieceViews ();
		RefreshFog ();
	}

	private void UpdateHistoryLabel () {
		if (historyLabel != null)
			historyLabel.Text = $"{historyIndex}/{boardHistory.Count - 1}";
	}

	// ====================== MOVE NOTATION ======================

	private void RecordNotation (MoveAction action) {
		string note = ActionToNotation (action);
		if (board.SideToMove == PieceColor.Black) {
			moveHistory.Add ($"{moveNumber}. {note}");
		} else {
			if (moveHistory.Count > 0) moveHistory[^1] += $"  {note}";
			else moveHistory.Add ($"1... {note}");
			moveNumber++;
		}
		RefreshNotationLabel ();
	}

	private string ActionToNotation (MoveAction action) {
		if (action is CastleAction ca)
			return ca.To.X > ca.From.X ? "O-O" : "O-O-O";

		string piece = "", capture = "", dest = SquareToAlg (action.To), promo = "";
		switch (action) {
			case PromotionAction pa:
				if (pa.Captured != null) { piece = FileChar (pa.From.X).ToString (); capture = "x"; }
				promo = "=" + PieceNotationChar (pa.PromotedToId);
				break;
			case EnPassantCaptureAction ep:
				piece = FileChar (ep.From.X).ToString (); capture = "x"; break;
			case CaptureMove cm:
				piece = PieceNotationChar (cm.Mover.Id);
				if (cm.Mover.Id == "Pawn") piece = FileChar (cm.From.X).ToString ();
				capture = "x"; break;
			case SimpleMove sm:
				piece = PieceNotationChar (sm.Mover.Id); break;
			case DoublePawnPushAction: break;
		}
		var status = Rules.Status (board);
		string suffix = status == GameStatus.Checkmate ? "#"
					  : status == GameStatus.Check ? "+" : "";
		return piece + capture + dest + promo + suffix;
	}

	private static string SquareToAlg (Position p) => $"{FileChar (p.X)}{p.Y + 1}";
	private static char FileChar (int x) => (char) ('a' + x);
	private static string PieceNotationChar (string id) => id switch {
		"Knight" => "N", "Bishop" => "B", "Rook" => "R",
		"Queen" => "Q", "King" => "K", _ => "",
	};

	private void RefreshNotationLabel () {
		notationLabel.Clear ();
		notationLabel.AppendText (string.Join ("\n", moveHistory));
	}

	// ====================== FOG OF WAR ======================

	// Build 64 ColorRect tiles up front. They're hidden until needed — the
	// per-frame cost when the variant is not Fog of War is zero (visibility
	// short-circuits out in RefreshFog).
	private void BuildFogOverlay () {
		var fogColor = new Color (0.03f, 0.03f, 0.08f, 0.92f);
		for (int x = 0; x < BoardLength; x++) {
			for (int y = 0; y < BoardLength; y++) {
				var tile = new ColorRect {
					Size = new Vector2 (SquareSize, SquareSize),
					Color = fogColor,
					ZIndex = 3,
					Visible = false,
					MouseFilter = Control.MouseFilterEnum.Ignore,
				};
				AddChild (tile);
				fogTiles[x, y] = tile;
			}
		}
	}

	// Who's "viewing" the board for fog purposes?
	//   - Network: the local player (you never see the opponent's fog).
	//   - Local AI: the human player.
	//   - Local hot-seat: the side to move (fog swaps every turn).
	private PieceColor GetFogObserver () {
		if (isNetworkGame) return localColor;
		if (isAIGame) return localColor;
		return board.SideToMove;
	}

	// Update fog tile visibility + piece view visibility based on the active
	// observer's visible-square set. Called after every state change.
	private void RefreshFog () {
		if (fogTiles[0, 0] == null) return; // overlay not built yet

		bool fogActive = Rules.Variant is FogOfWarRules;
		// Lift fog when reviewing past states or after the game ends — both
		// are analysis contexts where hiding information is counterproductive.
		if (fogActive && !isViewingHistory && !gameOver) {
			var fogRules = (FogOfWarRules) Rules.Variant;
			var observer = GetFogObserver ();
			var visible = fogRules.VisibleSquares (board, observer);

			for (int x = 0; x < BoardLength; x++) {
				for (int y = 0; y < BoardLength; y++) {
					var tile = fogTiles[x, y];
					var screen = BoardToScreen (x, y);
					tile.Position = new Vector2 (screen.X - PieceOffset, screen.Y - PieceOffset);
					tile.Visible = !visible.Contains (new Position (x, y));
				}
			}
			// Hide enemy pieces that sit on non-visible squares.
			foreach (var (piece, view) in views)
				view.Visible = visible.Contains (piece.Position);
		} else {
			// Hide all fog tiles, show every piece view.
			for (int x = 0; x < BoardLength; x++)
				for (int y = 0; y < BoardLength; y++)
					fogTiles[x, y].Visible = false;
			foreach (var (_, view) in views) view.Visible = true;
		}
	}

	// ====================== VIEWS ======================

	private void BuildPieceViews () {
		foreach (var piece in board.AllPieces ()) {
			var view = new PieceView ();
			view.Bind (piece);
			view.Position = BoardToScreen (piece.Position.X, piece.Position.Y);
			view.Scale = new Vector2 (PieceScale, PieceScale);
			view.ZIndex = 2;
			AddChild (view);
			views[piece] = view;
		}
	}

	// ====================== COORDINATE MAPPING ======================

	public Vector2 BoardToScreen (int x, int y) {
		int screenX = whiteAtBottom ? x : (BoardLength - 1 - x);
		int screenY = whiteAtBottom ? (BoardLength - 1 - y) : y;
		return new Vector2 (screenX * SquareSize + PieceOffset, screenY * SquareSize + PieceOffset);
	}

	public Vector2I ScreenToBoard (Vector2 screen) {
		Vector2 local = (screen - this.GlobalPosition) / SquareSize;
		int rawX = (int) Math.Floor (local.X);
		int rawY = (int) Math.Floor (local.Y);
		int boardX = whiteAtBottom ? rawX : (BoardLength - 1 - rawX);
		int boardY = whiteAtBottom ? (BoardLength - 1 - rawY) : rawY;
		return new Vector2I (boardX, boardY);
	}

	public void FlipBoard () {
		whiteAtBottom = !whiteAtBottom;
		foreach (var (piece, view) in views)
			view.Position = BoardToScreen (piece.Position.X, piece.Position.Y);
		ClearHighlights ();
		if (selectedPiecePosition.HasValue) ShowHighlights (selectedPiecePosition.Value);
		// Fog tile positions depend on whiteAtBottom — re-place them.
		RefreshFog ();
	}

	public PieceColor GetCurrentPlayer () => board.SideToMove;
}
