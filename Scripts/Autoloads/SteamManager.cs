using System;
using System.Runtime.InteropServices;
using Godot;

// Autoload singleton that initializes Steam via direct P/Invoke to the
// SDK 1.64 flat API, pumps callbacks via manual dispatch, and provides
// interface pointers for the subsystems SteamTransport needs.
public partial class SteamManager : Node {
	public static SteamManager Instance { get; private set; }
	public bool Initialized { get; private set; }

	private const uint AppId = 480; // Spacewar; replace for production

	// Cached interface pointers (obtained once after init).
	public IntPtr User { get; private set; }
	public IntPtr Friends { get; private set; }
	public IntPtr Matchmaking { get; private set; }
	public IntPtr NetworkingSockets { get; private set; }
	public ulong SteamId { get; private set; }
	public string PersonaName { get; private set; }

	private int hPipe;

	// Callback dispatch event — SteamTransport subscribes to this.
	public event Action<int, IntPtr, int> OnCallback; // iCallback, data, size

	public override void _EnterTree () {
		Instance = this;
	}

	public override void _Ready () {
		try {
			// Skip RestartAppIfNecessary — it kills the process when not
			// launched through Steam, which breaks "Add Non-Steam Game" and
			// editor testing. The steam_appid.txt file handles app identity.
			int result = SteamNative.InitFlat (IntPtr.Zero);
			if (result != 0) {
				GD.Print ($"Steam init failed (code {result}). Direct Connect only.");
				return;
			}

			// Switch to manual callback dispatch so we can route events.
			SteamNative.ManualDispatch_Init ();
			hPipe = SteamNative.GetHSteamPipe ();
			int hUser = SteamNative.GetHSteamUser ();

			// Obtain interface pointers.
			User = SteamNative.FindOrCreateUserInterface (hUser, "SteamUser023");
			Friends = SteamNative.FindOrCreateUserInterface (hUser, "SteamFriends017");
			Matchmaking = SteamNative.FindOrCreateUserInterface (hUser, "SteamMatchMaking009");
			NetworkingSockets = SteamNative.FindOrCreateUserInterface (hUser, "SteamNetworkingSockets012");

			if (User == IntPtr.Zero || Matchmaking == IntPtr.Zero || NetworkingSockets == IntPtr.Zero) {
				GD.PrintErr ("Steam: failed to obtain one or more interface pointers.");
				SteamNative.Shutdown ();
				return;
			}

			SteamId = SteamNative.ISteamUser_GetSteamID (User);
			var namePtr = SteamNative.ISteamFriends_GetPersonaName (Friends);
			PersonaName = namePtr != IntPtr.Zero ? Marshal.PtrToStringUTF8 (namePtr) : "Unknown";

			Initialized = true;
			GD.Print ($"Steam initialized. User: {PersonaName} (ID: {SteamId})");
		} catch (Exception e) {
			GD.Print ($"Steam not available: {e.Message}");
			Initialized = false;
		}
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
