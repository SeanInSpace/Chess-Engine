using Godot;

public partial class Settings : Control {

	private GameConfig config;

	private CheckBox fullscreenCheck;
	private OptionButton resolutionDropdown;
	private CheckBox vsyncCheck;
	private HSlider volumeSlider;
	private Label volumeValue;
	private CheckBox hintsCheck;
	private CheckBox flipCheck;
	private OptionButton difficultyDropdown;
	private ColorPickerButton lightPicker;
	private ColorPickerButton darkPicker;

	private static readonly Vector2I[] Resolutions = {
		new (1024, 576),
		new (1280, 720),
		new (1366, 768),
		new (1600, 900),
		new (1920, 1080),
		new (2560, 1440),
	};

	public override void _Ready () {
		config = GetNode<GameConfig> ("/root/GameConfig");

		fullscreenCheck = GetNode<CheckBox> ("%FullscreenCheck");
		resolutionDropdown = GetNode<OptionButton> ("%ResolutionDropdown");
		vsyncCheck = GetNode<CheckBox> ("%VSyncCheck");
		volumeSlider = GetNode<HSlider> ("%VolumeSlider");
		volumeValue = GetNode<Label> ("%VolumeValue");
		hintsCheck = GetNode<CheckBox> ("%HintsCheck");
		flipCheck = GetNode<CheckBox> ("%FlipCheck");
		difficultyDropdown = GetNode<OptionButton> ("%DifficultyDropdown");
		lightPicker = GetNode<ColorPickerButton> ("%LightPicker");
		darkPicker = GetNode<ColorPickerButton> ("%DarkPicker");

		PopulateDropdowns ();
		LoadCurrentValues ();
		ConnectSignals ();
	}

	private void PopulateDropdowns () {
		for (int i = 0; i < Resolutions.Length; i++)
			resolutionDropdown.AddItem ($"{Resolutions[i].X} x {Resolutions[i].Y}", i);

		difficultyDropdown.AddItem ("Random", 0);
		difficultyDropdown.AddItem ("Easy", 1);
		difficultyDropdown.AddItem ("Medium", 2);
		difficultyDropdown.AddItem ("Hard", 3);
	}

	private void LoadCurrentValues () {
		fullscreenCheck.ButtonPressed = config.Fullscreen;

		int resIdx = 1;
		for (int i = 0; i < Resolutions.Length; i++) {
			if (Resolutions[i] == config.Resolution) { resIdx = i; break; }
		}
		resolutionDropdown.Selected = resIdx;

		vsyncCheck.ButtonPressed =
			DisplayServer.WindowGetVsyncMode () != DisplayServer.VSyncMode.Disabled;

		volumeSlider.Value = config.MasterVolume;
		volumeValue.Text = $"{(int) config.MasterVolume}%";

		hintsCheck.ButtonPressed = config.ShowLegalMoves;
		flipCheck.ButtonPressed = config.AutoFlipBoard;
		difficultyDropdown.Selected = config.AiDifficulty;

		lightPicker.Color = config.LightSquareColor;
		darkPicker.Color = config.DarkSquareColor;
	}

	private void ConnectSignals () {
		GetNode<Button> ("%BackButton").Pressed += () => {
			config.SaveSettings ();
			GetTree ().ChangeSceneToFile ("res://Main/Main Menu.tscn");
		};

		fullscreenCheck.Toggled += on => {
			config.Fullscreen = on;
			var win = GetTree ().Root;
			win.Mode = on ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
			if (!on) {
				win.Size = config.Resolution;
				win.MoveToCenter ();
			}
			config.SaveSettings ();
		};

		resolutionDropdown.ItemSelected += idx => {
			var res = Resolutions[idx];
			config.Resolution = res;
			if (!config.Fullscreen) {
				var win = GetTree ().Root;
				win.Size = res;
				win.MoveToCenter ();
			}
			config.SaveSettings ();
		};

		vsyncCheck.Toggled += on => {
			DisplayServer.WindowSetVsyncMode (on
				? DisplayServer.VSyncMode.Enabled
				: DisplayServer.VSyncMode.Disabled);
		};

		volumeSlider.ValueChanged += val => {
			config.MasterVolume = (float) val;
			volumeValue.Text = $"{(int) val}%";
			float db = val > 0 ? Mathf.LinearToDb ((float) val / 100f) : -80f;
			AudioServer.SetBusVolumeDb (0, db);
			config.SaveSettings ();
		};

		hintsCheck.Toggled += on => { config.ShowLegalMoves = on; config.SaveSettings (); };
		flipCheck.Toggled += on => { config.AutoFlipBoard = on; config.SaveSettings (); };

		difficultyDropdown.ItemSelected += idx => {
			config.AiDifficulty = (int) idx;
			config.SaveSettings ();
		};

		lightPicker.ColorChanged += c => { config.LightSquareColor = c; config.SaveSettings (); };
		darkPicker.ColorChanged += c => { config.DarkSquareColor = c; config.SaveSettings (); };

		GetNode<Button> ("%ResetButton").Pressed += ResetToDefaults;
	}

	private void ResetToDefaults () {
		config.ShowLegalMoves = true;
		config.AutoFlipBoard = false;
		config.LightSquareColor = new Color (0.95f, 0.84f, 0.67f);
		config.DarkSquareColor = new Color (0.58f, 0.48f, 0.37f);
		config.Fullscreen = false;
		config.Resolution = new Vector2I (1280, 720);
		config.MasterVolume = 80f;
		config.AiDifficulty = 1;

		config.ApplySettings ();
		config.SaveSettings ();
		LoadCurrentValues ();
	}
}
