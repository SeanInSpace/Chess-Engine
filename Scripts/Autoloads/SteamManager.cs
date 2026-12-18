using System;
using System.Runtime.InteropServices;
using Godot;

// Autoload singleton for Steam integration. Initialization is lazy —
// Steam is only initialized when EnsureInitialized() is called (typically
// when the user selects Steam transport in the lobby). This prevents
// crashes from DLL version mismatches or missing DLLs on startup.
public partial class SteamManager : Node {
	public static SteamManager Instance { get; private set; }
	public bool Initialized { get; private set; }
	public bool InitAttempted { get; private set; }

	private const uint AppId = 480;

	public IntPtr User { get; private set; }
	public IntPtr Friends { get; private set; }
	public IntPtr Matchmaking { get; private set; }
	public IntPtr NetworkingSockets { get; private set; }
	public ulong SteamId { get; private set; }
	public string PersonaName { get; private set; }

	private int hPipe;

	public event Action<int, IntPtr, int> OnCallback;

	public override void _EnterTree () {
		Instance = this;
	}

	public override void _Ready () {
		if (!EnsureInitialized ())
			GD.Print ("Steam: not available. Online features will use Direct Connect.");
	}

	// Returns true if Steam is ready. Safe to call multiple times.
	public bool EnsureInitialized () {
		if (Initialized) return true;
		if (InitAttempted) return false;
		InitAttempted = true;

		try {
			return DoInit ();
		} catch (DllNotFoundException) {
			GD.Print ("Steam: steam_api64.dll not found. Direct Connect only.");
			return false;
		} catch (EntryPointNotFoundException e) {
			GD.Print ($"Steam: API entry point missing ({e.Message}). DLL version mismatch?");
			return false;
		} catch (Exception e) {
			GD.Print ($"Steam: init error — {e.Message}");
			return false;
		}
	}

	private bool DoInit () {
		// NOTE: Do NOT call RestartAppIfNecessary here. It causes an exit
		// loop for non-Steam games because steam_appid.txt may not be in
		// Steam's working directory. Add it back only with a real App ID.

		GD.Print ($"Steam: init from {System.IO.Directory.GetCurrentDirectory ()}");
		int result = SteamNative.InitFlat (IntPtr.Zero);
		if (result != 0) {
			GD.Print ($"Steam: InitFlat returned {result}. Direct Connect only.");
			return false;
		}

		SteamNative.ManualDispatch_Init ();
		hPipe = SteamNative.GetHSteamPipe ();
		int hUser = SteamNative.GetHSteamUser ();

		User = SteamNative.FindOrCreateUserInterface (hUser, "SteamUser023");
		Friends = SteamNative.FindOrCreateUserInterface (hUser, "SteamFriends017");
		Matchmaking = SteamNative.FindOrCreateUserInterface (hUser, "SteamMatchMaking009");
		NetworkingSockets = SteamNative.FindOrCreateUserInterface (hUser, "SteamNetworkingSockets012");

		if (User == IntPtr.Zero || Matchmaking == IntPtr.Zero || NetworkingSockets == IntPtr.Zero) {
			GD.PrintErr ("Steam: failed to obtain interface pointers.");
			SteamNative.Shutdown ();
			return false;
		}

		SteamId = SteamNative.ISteamUser_GetSteamID (User);
		var namePtr = SteamNative.ISteamFriends_GetPersonaName (Friends);
		PersonaName = namePtr != IntPtr.Zero ? Marshal.PtrToStringUTF8 (namePtr) : "Unknown";

		Initialized = true;
		GD.Print ($"Steam initialized. User: {PersonaName} (ID: {SteamId})");
		return true;
	}

	public override void _Process (double delta) {
		if (!Initialized) return;

		SteamNative.ManualDispatch_RunFrame (hPipe);

		while (SteamNative.ManualDispatch_GetNextCallback (hPipe, out var msg)) {
			try {
				OnCallback?.Invoke (msg.m_iCallback, msg.m_pubParam, msg.m_cubParam);
			} catch (Exception e) {
				GD.PrintErr ($"Steam callback {msg.m_iCallback} error: {e.Message}");
			}
			SteamNative.ManualDispatch_FreeLastCallback (hPipe);
		}
	}

	public override void _ExitTree () {
		if (Initialized) {
			SteamNative.Shutdown ();
			Initialized = false;
		}
		Instance = null;
	}
}
