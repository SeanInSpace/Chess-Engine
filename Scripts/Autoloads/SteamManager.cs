using Godot;
using Steamworks;

// Autoload singleton that initializes the Steam API on startup and pumps
// callbacks every frame. Listed before GameConfig in project.godot so Steam
// is ready before any networking code runs.
//
// If Steam isn't running (or the Steam client isn't installed), Initialized
// will be false and the lobby UI disables the Steam transport option.
public partial class SteamManager : Node {
	public static SteamManager Instance { get; private set; }
	public bool Initialized { get; private set; }

	public override void _EnterTree () {
		Instance = this;
	}

	public override void _Ready () {
		try {
			Initialized = SteamAPI.Init ();
			if (Initialized) {
				GD.Print ($"Steam initialized. User: {SteamFriends.GetPersonaName ()}");
			} else {
				GD.Print ("Steam not available — Direct Connect only.");
			}
		} catch (System.Exception e) {
			GD.Print ($"Steam init exception: {e.Message}");
			Initialized = false;
		}
	}

	public override void _Process (double delta) {
		if (Initialized) {
			SteamAPI.RunCallbacks ();
		}
	}

	public override void _ExitTree () {
		if (Initialized) {
			SteamAPI.Shutdown ();
			Initialized = false;
		}
		Instance = null;
	}
}
