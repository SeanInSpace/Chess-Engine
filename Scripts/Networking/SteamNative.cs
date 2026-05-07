using System;
using System.Runtime.InteropServices;

// Direct P/Invoke bindings to the Steamworks SDK 1.64 flat API.
// Only the functions needed by this chess engine are declared here.
// All entry points verified present in the SDK 1.64 steam_api64.dll.
//
// This replaces Steamworks.NET / Facepunch.Steamworks which both call the
// removed `SteamAPI_Init` entry point.
public static class SteamNative {
	private const string Lib = "steam_api64";

	// ====================== LIFECYCLE ======================

	[DllImport (Lib, EntryPoint = "SteamAPI_InitFlat")]
	public static extern int InitFlat (IntPtr pOutErrMsg);

	[DllImport (Lib, EntryPoint = "SteamAPI_Shutdown")]
	public static extern void Shutdown ();

	[DllImport (Lib, EntryPoint = "SteamAPI_RunCallbacks")]
	public static extern void RunCallbacks ();

	[DllImport (Lib, EntryPoint = "SteamAPI_RestartAppIfNecessary")]
	[return: MarshalAs (UnmanagedType.I1)]
	public static extern bool RestartAppIfNecessary (uint appId);

	// ====================== PIPE / USER ======================

	[DllImport (Lib, EntryPoint = "SteamAPI_GetHSteamUser")]
	public static extern int GetHSteamUser ();

	[DllImport (Lib, EntryPoint = "SteamAPI_GetHSteamPipe")]
	public static extern int GetHSteamPipe ();

	// Returns an interface pointer for a given version string.
	[DllImport (Lib, EntryPoint = "SteamInternal_FindOrCreateUserInterface")]
	public static extern IntPtr FindOrCreateUserInterface (int hSteamUser,
		[MarshalAs (UnmanagedType.LPStr)] string versionString);

	// ====================== USER ======================

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamUser_GetSteamID")]
	public static extern ulong ISteamUser_GetSteamID (IntPtr self);

	// ====================== FRIENDS ======================

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamFriends_GetPersonaName")]
	public static extern IntPtr ISteamFriends_GetPersonaName (IntPtr self);

	// ====================== FRIENDS (OVERLAY) ======================

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamFriends_ActivateGameOverlayInviteDialog")]
	public static extern void ISteamFriends_ActivateGameOverlayInviteDialog (IntPtr self, ulong steamIdLobby);

	// ====================== MATCHMAKING (LOBBIES) ======================

	// Returns a SteamAPICall_t (ulong). The result arrives via callback
	// LobbyCreated_t (iCallback = 513).
	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamMatchmaking_CreateLobby")]
	public static extern ulong ISteamMatchmaking_CreateLobby (IntPtr self,
		int eLobbyType, int maxMembers);

	// Returns a SteamAPICall_t. Result: LobbyEnter_t (iCallback = 504).
	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamMatchmaking_JoinLobby")]
	public static extern ulong ISteamMatchmaking_JoinLobby (IntPtr self, ulong steamIdLobby);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamMatchmaking_LeaveLobby")]
	public static extern void ISteamMatchmaking_LeaveLobby (IntPtr self, ulong steamIdLobby);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamMatchmaking_SetLobbyData")]
	[return: MarshalAs (UnmanagedType.I1)]
	public static extern bool ISteamMatchmaking_SetLobbyData (IntPtr self, ulong steamIdLobby,
		[MarshalAs (UnmanagedType.LPStr)] string key,
		[MarshalAs (UnmanagedType.LPStr)] string value);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamMatchmaking_GetLobbyData")]
	public static extern IntPtr ISteamMatchmaking_GetLobbyData (IntPtr self, ulong steamIdLobby,
		[MarshalAs (UnmanagedType.LPStr)] string key);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamMatchmaking_SetLobbyType")]
	[return: MarshalAs (UnmanagedType.I1)]
	public static extern bool ISteamMatchmaking_SetLobbyType (IntPtr self, ulong steamIdLobby,
		int eLobbyType);

	// ====================== NETWORKING SOCKETS ======================

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamNetworkingSockets_CreateListenSocketP2P")]
	public static extern uint ISteamNetworkingSockets_CreateListenSocketP2P (IntPtr self,
		int virtualPort, int nOptions, IntPtr pOptions);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamNetworkingSockets_ConnectP2P")]
	public static extern uint ISteamNetworkingSockets_ConnectP2P (IntPtr self,
		ref SteamNetworkingIdentity identityRemote, int virtualPort,
		int nOptions, IntPtr pOptions);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamNetworkingSockets_AcceptConnection")]
	public static extern int ISteamNetworkingSockets_AcceptConnection (IntPtr self, uint hConn);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamNetworkingSockets_CloseConnection")]
	[return: MarshalAs (UnmanagedType.I1)]
	public static extern bool ISteamNetworkingSockets_CloseConnection (IntPtr self,
		uint hConn, int nReason,
		[MarshalAs (UnmanagedType.LPStr)] string debugStr,
		[MarshalAs (UnmanagedType.I1)] bool enableLinger);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamNetworkingSockets_CloseListenSocket")]
	[return: MarshalAs (UnmanagedType.I1)]
	public static extern bool ISteamNetworkingSockets_CloseListenSocket (IntPtr self, uint hSocket);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamNetworkingSockets_SendMessageToConnection")]
	public static extern int ISteamNetworkingSockets_SendMessageToConnection (IntPtr self,
		uint hConn, IntPtr pData, uint cbData, int nSendFlags, out long pOutMessageNumber);

	[DllImport (Lib, EntryPoint = "SteamAPI_ISteamNetworkingSockets_ReceiveMessagesOnConnection")]
	public static extern int ISteamNetworkingSockets_ReceiveMessagesOnConnection (IntPtr self,
		uint hConn, [Out] IntPtr[] ppOutMessages, int nMaxMessages);

	// ====================== CALLBACK / CALL RESULT ======================

	[DllImport (Lib, EntryPoint = "SteamAPI_ManualDispatch_Init")]
	public static extern void ManualDispatch_Init ();

	[DllImport (Lib, EntryPoint = "SteamAPI_ManualDispatch_RunFrame")]
	public static extern void ManualDispatch_RunFrame (int hSteamPipe);

	[DllImport (Lib, EntryPoint = "SteamAPI_ManualDispatch_GetNextCallback")]
	[return: MarshalAs (UnmanagedType.I1)]
	public static extern bool ManualDispatch_GetNextCallback (int hSteamPipe,
		out CallbackMsg_t callbackMsg);

	[DllImport (Lib, EntryPoint = "SteamAPI_ManualDispatch_FreeLastCallback")]
	public static extern void ManualDispatch_FreeLastCallback (int hSteamPipe);

	// ====================== MESSAGE RELEASE ======================

	[DllImport (Lib, EntryPoint = "SteamAPI_SteamNetworkingMessage_t_Release")]
	public static extern void SteamNetworkingMessage_Release (IntPtr pMsg);

	// ====================== SEND FLAGS ======================

	public const int k_nSteamNetworkingSend_Reliable = 8;
	public const int k_nSteamNetworkingSend_Unreliable = 0;

	// ====================== LOBBY TYPES ======================

	public const int k_ELobbyTypePrivate = 0;

	// ====================== CONNECTION STATES ======================

	public const int k_ESteamNetworkingConnectionState_Connecting = 1;
	public const int k_ESteamNetworkingConnectionState_Connected = 3;
	public const int k_ESteamNetworkingConnectionState_ClosedByPeer = 4;
	public const int k_ESteamNetworkingConnectionState_ProblemDetectedLocally = 5;

	// ====================== CALLBACK IDS ======================

	public const int k_iCallback_LobbyCreated = 513;
	public const int k_iCallback_LobbyEnter = 504;
	public const int k_iCallback_SteamNetConnectionStatusChanged = 1221;

	// ====================== STRUCTS ======================

	[StructLayout (LayoutKind.Sequential, Pack = 8)]
	public struct CallbackMsg_t {
		public int m_hSteamUser;
		public int m_iCallback;
		public IntPtr m_pubParam;
		public int m_cubParam;
	}

	[StructLayout (LayoutKind.Sequential, Pack = 4)]
	public struct LobbyCreated_t {
		public int m_eResult;       // EResult
		public uint m_pad;          // padding
		public ulong m_ulSteamIDLobby;
	}

	[StructLayout (LayoutKind.Sequential, Pack = 4)]
	public struct LobbyEnter_t {
		public ulong m_ulSteamIDLobby;
		public uint m_rgfChatPermissions;
		[MarshalAs (UnmanagedType.I1)]
		public bool m_bLocked;
		public uint m_EChatRoomEnterResponse;
	}

	[StructLayout (LayoutKind.Sequential)]
	public struct SteamNetConnectionStatusChangedCallback_t {
		public uint m_hConn;
		public SteamNetConnectionInfo_t m_info;
		public int m_eOldState;
	}

	[StructLayout (LayoutKind.Sequential)]
	public struct SteamNetConnectionInfo_t {
		public SteamNetworkingIdentity m_identityRemote;
		public long m_nUserData;
		public uint m_hListenSocket;
		public uint m_addrRemote_ip;   // simplified — full struct is larger
		public ushort m_addrRemote_port;
		public ushort m_pad1;
		public uint m_idPOPRemote;
		public uint m_idPOPRelay;
		public int m_eState;
		public int m_eEndReason;
		[MarshalAs (UnmanagedType.ByValTStr, SizeConst = 128)]
		public string m_szEndDebug;
		[MarshalAs (UnmanagedType.ByValTStr, SizeConst = 128)]
		public string m_szConnectionDescription;
		public int m_eTransportKind;
		public uint m_nFlags;
	}

	// 128-byte identity struct. We only use the SteamID variant.
	[StructLayout (LayoutKind.Sequential, Size = 136)]
	public struct SteamNetworkingIdentity {
		public int m_eType;          // 1 = SteamID
		public int m_cbSize;
		// 128 bytes of union data — first 8 bytes are the SteamID when type=1
		public ulong m_steamID64;
		// remaining 120 bytes padding
	}

	// Message struct header — we only read the fields we need.
	[StructLayout (LayoutKind.Sequential)]
	public struct SteamNetworkingMessage_Header {
		public IntPtr m_pData;
		public int m_cbSize;
	}

	public static SteamNetworkingIdentity MakeSteamIDIdentity (ulong steamId) {
		return new SteamNetworkingIdentity {
			m_eType = 1, // k_ESteamNetworkingIdentityType_SteamID
			m_cbSize = 8,
			m_steamID64 = steamId,
		};
	}
}
