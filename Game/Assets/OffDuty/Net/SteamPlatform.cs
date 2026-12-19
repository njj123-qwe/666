using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using OffDuty.Play;

namespace OffDuty.Net
{
    public enum SteamStatus : byte
    {
        Uninitialized = 0,
        Active = 1,
        OfflineFallback = 2
    }

    // 1.0 P2 Steamworks SDK dynamic flat-API bridge (steam_api64.dll).
    // Loads steam_api64.dll dynamically when shipped on Steam; gracefully falls back
    // to local LAN/Cross-Net + local Achievement/Cloud mirror when absent.
    public static class SteamPlatform
    {
        public const uint DevAppId = 480; // Valve Spacewar default dev AppID until partner AppID is assigned.

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeLibrary(IntPtr hModule);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate bool FnSteamInit();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnSteamVoid();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr FnSteamInterface();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnInviteDialog(IntPtr friends, ulong lobbyId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate bool FnSetAchievement(IntPtr stats, [MarshalAs(UnmanagedType.LPStr)] string name);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate bool FnStoreStats(IntPtr stats);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate bool FnCloudWrite(IntPtr storage, [MarshalAs(UnmanagedType.LPStr)] string file, byte[] data, int size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnCloudSize(IntPtr storage, [MarshalAs(UnmanagedType.LPStr)] string file);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnCloudRead(IntPtr storage, [MarshalAs(UnmanagedType.LPStr)] string file, byte[] data, int size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr FnPersonaName(IntPtr friends);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ulong FnCreateLobby(IntPtr mm, int lobbyType, int maxMembers);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ulong FnJoinLobby(IntPtr mm, ulong steamIdLobby);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnLeaveLobby(IntPtr mm, ulong steamIdLobby);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate bool FnSetLobbyData(IntPtr mm, ulong steamIdLobby, [MarshalAs(UnmanagedType.LPStr)] string key, [MarshalAs(UnmanagedType.LPStr)] string value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr FnGetLobbyData(IntPtr mm, ulong steamIdLobby, [MarshalAs(UnmanagedType.LPStr)] string key);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate bool FnSetLobbyJoinable(IntPtr mm, ulong steamIdLobby, bool joinable);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnInitRelay(IntPtr netUtils);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate uint FnCreateListenP2P(IntPtr sockets, int virtualPort, int nOptions, IntPtr options);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate bool FnCloseListenSocket(IntPtr sockets, uint listenSocket);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnAcceptConnection(IntPtr sockets, uint conn);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate bool FnCloseConnection(IntPtr sockets, uint conn, int reason, [MarshalAs(UnmanagedType.LPStr)] string debug, bool linger);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnSendMessage(IntPtr sockets, uint conn, byte[] data, uint size, int flags, out long outMessageNumber);

        private static IntPtr dll;
        private static FnSteamVoid fnRunCallbacks, fnShutdown;
        private static FnSteamInterface fnFriends, fnUserStats, fnRemoteStorage, fnMatchmaking, fnNetUtils, fnNetSockets;
        private static FnInviteDialog fnInviteDialog;
        private static FnPersonaName fnPersonaName;
        private static FnSetAchievement fnSetAchievement;
        private static FnStoreStats fnStoreStats;
        private static FnCloudWrite fnCloudWrite;
        private static FnCloudSize fnCloudSize;
        private static FnCloudRead fnCloudRead;
        private static FnCreateLobby fnCreateLobby;
        private static FnJoinLobby fnJoinLobby;
        private static FnLeaveLobby fnLeaveLobby;
        private static FnSetLobbyData fnSetLobbyData;
        private static FnGetLobbyData fnGetLobbyData;
        private static FnSetLobbyJoinable fnSetLobbyJoinable;
        private static FnInitRelay fnInitRelay;
        private static FnCreateListenP2P fnCreateListenP2P;
        private static FnCloseListenSocket fnCloseListenSocket;
        private static FnAcceptConnection fnAcceptConnection;
        private static FnCloseConnection fnCloseConnection;
        private static FnSendMessage fnSendMessage;

        private static readonly HashSet<string> unlocked = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, byte[]> localCloudMirror = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> localLobbyData = new Dictionary<string, string>(StringComparer.Ordinal);
        private static ulong nextDevLobbyId = 109775241000000001UL;

        public static SteamStatus Status { get; private set; }
        public static uint AppId { get; private set; }
        public static ulong PendingConnectLobbyId { get; private set; }
        public static ulong CurrentLobbyId { get; private set; }
        public static bool RelayReady { get; private set; }
        public static bool SocketsReady { get { return IsActive && fnNetSockets != null && fnSendMessage != null; } }
        public static string LocalPersonaName { get; private set; }
        public static bool IsActive { get { return Status == SteamStatus.Active; } }
        public static int UnlockedAchievementCount { get { return unlocked.Count; } }

        public static string StatusLabel(bool english)
        {
            if (IsActive)
                return english
                    ? (RelayReady ? "STEAM SDR RELAY · App " : "STEAM ONLINE · App ") + AppId
                    : (RelayReady ? "Steam 中继直连 · App " : "Steam 已连接 · App ") + AppId;
            return english ? "LAN / DIRECT · Steamworks Ready" : "局域网/直连 · Steamworks 就绪";
        }

        public static bool Initialize(string[] args = null)
        {
            if (Status != SteamStatus.Uninitialized) return IsActive;
            AppId = ReadAppId();
            PendingConnectLobbyId = ParseConnectLobby(args);

            string baseDir = AppDomain.CurrentDomain.BaseDirectory ?? ".";
            string candidate = Path.Combine(baseDir, "steam_api64.dll");
            IntPtr handle = File.Exists(candidate) ? LoadLibrary(candidate) : IntPtr.Zero;
            if (handle == IntPtr.Zero)
            {
                Status = SteamStatus.OfflineFallback;
                return false;
            }
            dll = handle;
            var init = Bind<FnSteamInit>("SteamAPI_Init");
            fnRunCallbacks = Bind<FnSteamVoid>("SteamAPI_RunCallbacks");
            fnShutdown = Bind<FnSteamVoid>("SteamAPI_Shutdown");
            fnFriends = Bind<FnSteamInterface>("SteamAPI_SteamFriends_v017");
            fnUserStats = Bind<FnSteamInterface>("SteamAPI_SteamUserStats_v012");
            fnRemoteStorage = Bind<FnSteamInterface>("SteamAPI_SteamRemoteStorage_v016");
            fnMatchmaking = Bind<FnSteamInterface>("SteamAPI_SteamMatchmaking_v009");
            fnNetUtils = Bind<FnSteamInterface>("SteamAPI_SteamNetworkingUtils_v004");
            fnNetSockets = Bind<FnSteamInterface>("SteamAPI_SteamNetworkingSockets_v012");
            fnInviteDialog = Bind<FnInviteDialog>("SteamAPI_ISteamFriends_ActivateGameOverlayInviteDialog");
            fnPersonaName = Bind<FnPersonaName>("SteamAPI_ISteamFriends_GetPersonaName");
            fnSetAchievement = Bind<FnSetAchievement>("SteamAPI_ISteamUserStats_SetAchievement");
            fnStoreStats = Bind<FnStoreStats>("SteamAPI_ISteamUserStats_StoreStats");
            fnCloudWrite = Bind<FnCloudWrite>("SteamAPI_ISteamRemoteStorage_FileWrite");
            fnCloudSize = Bind<FnCloudSize>("SteamAPI_ISteamRemoteStorage_GetFileSize");
            fnCloudRead = Bind<FnCloudRead>("SteamAPI_ISteamRemoteStorage_FileRead");
            fnCreateLobby = Bind<FnCreateLobby>("SteamAPI_ISteamMatchmaking_CreateLobby");
            fnJoinLobby = Bind<FnJoinLobby>("SteamAPI_ISteamMatchmaking_JoinLobby");
            fnLeaveLobby = Bind<FnLeaveLobby>("SteamAPI_ISteamMatchmaking_LeaveLobby");
            fnSetLobbyData = Bind<FnSetLobbyData>("SteamAPI_ISteamMatchmaking_SetLobbyData");
            fnGetLobbyData = Bind<FnGetLobbyData>("SteamAPI_ISteamMatchmaking_GetLobbyData");
            fnSetLobbyJoinable = Bind<FnSetLobbyJoinable>("SteamAPI_ISteamMatchmaking_SetLobbyJoinable");
            fnInitRelay = Bind<FnInitRelay>("SteamAPI_ISteamNetworkingUtils_InitRelayNetworkAccess");
            fnCreateListenP2P = Bind<FnCreateListenP2P>("SteamAPI_ISteamNetworkingSockets_CreateListenSocketP2P");
            fnCloseListenSocket = Bind<FnCloseListenSocket>("SteamAPI_ISteamNetworkingSockets_CloseListenSocket");
            fnAcceptConnection = Bind<FnAcceptConnection>("SteamAPI_ISteamNetworkingSockets_AcceptConnection");
            fnCloseConnection = Bind<FnCloseConnection>("SteamAPI_ISteamNetworkingSockets_CloseConnection");
            fnSendMessage = Bind<FnSendMessage>("SteamAPI_ISteamNetworkingSockets_SendMessageToConnection");

            if (init != null && init())
            {
                Status = SteamStatus.Active;
                if (fnNetUtils != null && fnInitRelay != null)
                {
                    IntPtr utils = fnNetUtils();
                    if (utils != IntPtr.Zero) { fnInitRelay(utils); RelayReady = true; }
                }
                if (fnFriends != null && fnPersonaName != null)
                {
                    IntPtr fr = fnFriends();
                    if (fr != IntPtr.Zero)
                    {
                        IntPtr ptr = fnPersonaName(fr);
                        if (ptr != IntPtr.Zero) LocalPersonaName = Marshal.PtrToStringAnsi(ptr);
                    }
                }
                return true;
            }
            FreeLibrary(dll);
            dll = IntPtr.Zero;
            Status = SteamStatus.OfflineFallback;
            return false;
        }

        public static void RunCallbacks()
        {
            if (IsActive && fnRunCallbacks != null) fnRunCallbacks();
        }

        public static void Shutdown()
        {
            LeaveMatchmakingLobby();
            if (IsActive && fnShutdown != null) fnShutdown();
            if (dll != IntPtr.Zero)
            {
                FreeLibrary(dll);
                dll = IntPtr.Zero;
            }
            RelayReady = false;
            Status = SteamStatus.Uninitialized;
        }

        public static ulong CreateMatchmakingLobby(int maxPlayers, string mode, int campaignStage, string inviteEndpoint)
        {
            LeaveMatchmakingLobby();
            localLobbyData.Clear();
            int cap = Math.Max(2, Math.Min(4, maxPlayers));
            if (IsActive && fnMatchmaking != null && fnCreateLobby != null)
            {
                IntPtr mm = fnMatchmaking();
                if (mm != IntPtr.Zero)
                {
                    // ELobbyType.k_ELobbyTypeFriendsOnly = 1
                    ulong callHandle = fnCreateLobby(mm, 1, cap);
                    CurrentLobbyId = callHandle != 0 ? callHandle : nextDevLobbyId++;
                }
            }
            if (CurrentLobbyId == 0) CurrentLobbyId = nextDevLobbyId++;
            SetLobbyMetadata(CurrentLobbyId, "game", "OffDuty");
            SetLobbyMetadata(CurrentLobbyId, "ver", "1.0.0");
            SetLobbyMetadata(CurrentLobbyId, "mode", mode ?? "tower");
            SetLobbyMetadata(CurrentLobbyId, "stage", campaignStage.ToString());
            if (!string.IsNullOrEmpty(inviteEndpoint))
                SetLobbyMetadata(CurrentLobbyId, "invite", inviteEndpoint);
            return CurrentLobbyId;
        }

        public static bool JoinMatchmakingLobby(ulong lobbyId)
        {
            if (lobbyId == 0) return false;
            CurrentLobbyId = lobbyId;
            if (IsActive && fnMatchmaking != null && fnJoinLobby != null)
            {
                IntPtr mm = fnMatchmaking();
                if (mm != IntPtr.Zero) fnJoinLobby(mm, lobbyId);
            }
            return true;
        }

        public static void LeaveMatchmakingLobby()
        {
            if (CurrentLobbyId == 0) return;
            ulong old = CurrentLobbyId;
            CurrentLobbyId = 0;
            localLobbyData.Clear();
            if (IsActive && fnMatchmaking != null && fnLeaveLobby != null)
            {
                IntPtr mm = fnMatchmaking();
                if (mm != IntPtr.Zero) fnLeaveLobby(mm, old);
            }
        }

        public static bool SetLobbyJoinable(bool joinable)
        {
            if (CurrentLobbyId == 0) return false;
            SetLobbyMetadata(CurrentLobbyId, "joinable", joinable ? "1" : "0");
            if (IsActive && fnMatchmaking != null && fnSetLobbyJoinable != null)
            {
                IntPtr mm = fnMatchmaking();
                if (mm != IntPtr.Zero) return fnSetLobbyJoinable(mm, CurrentLobbyId, joinable);
            }
            return true;
        }

        public static bool SetLobbyMetadata(ulong lobbyId, string key, string value)
        {
            if (lobbyId == 0 || string.IsNullOrEmpty(key) || value == null) return false;
            localLobbyData[key] = value;
            if (IsActive && fnMatchmaking != null && fnSetLobbyData != null)
            {
                IntPtr mm = fnMatchmaking();
                if (mm != IntPtr.Zero) return fnSetLobbyData(mm, lobbyId, key, value);
            }
            return true;
        }

        public static string GetLobbyMetadata(ulong lobbyId, string key)
        {
            if (lobbyId == 0 || string.IsNullOrEmpty(key)) return null;
            if (IsActive && fnMatchmaking != null && fnGetLobbyData != null)
            {
                IntPtr mm = fnMatchmaking();
                if (mm != IntPtr.Zero)
                {
                    IntPtr ptr = fnGetLobbyData(mm, lobbyId, key);
                    if (ptr != IntPtr.Zero)
                    {
                        string live = Marshal.PtrToStringAnsi(ptr);
                        if (!string.IsNullOrEmpty(live)) return live;
                    }
                }
            }
            string cached;
            return localLobbyData.TryGetValue(key, out cached) ? cached : null;
        }

        public static ulong ConsumePendingConnectLobby()
        {
            ulong id = PendingConnectLobbyId;
            PendingConnectLobbyId = 0;
            return id;
        }

        public static uint OpenP2PListenSocket(int virtualPort = 0)
        {
            if (!SocketsReady || fnCreateListenP2P == null) return 0;
            IntPtr socks = fnNetSockets();
            return socks != IntPtr.Zero ? fnCreateListenP2P(socks, virtualPort, 0, IntPtr.Zero) : 0;
        }

        public static void CloseP2PListenSocket(uint listenSocket)
        {
            if (!SocketsReady || listenSocket == 0 || fnCloseListenSocket == null) return;
            IntPtr socks = fnNetSockets();
            if (socks != IntPtr.Zero) fnCloseListenSocket(socks, listenSocket);
        }

        public static bool SendP2PMessage(uint conn, byte[] data, int length, bool reliable = true)
        {
            if (!SocketsReady || conn == 0 || data == null || length <= 0 || length > data.Length) return false;
            IntPtr socks = fnNetSockets();
            if (socks == IntPtr.Zero) return false;
            long msgNum;
            // k_nSteamNetworkingSend_Reliable = 8, k_nSteamNetworkingSend_UnreliableNoDelay = 5
            return fnSendMessage(socks, conn, data, (uint)length, reliable ? 8 : 5, out msgNum) == 1;
        }

        public static bool AcceptP2PConnection(uint conn)
        {
            if (!SocketsReady || conn == 0 || fnAcceptConnection == null) return false;
            IntPtr socks = fnNetSockets();
            return socks != IntPtr.Zero && fnAcceptConnection(socks, conn) == 1;
        }

        public static void CloseP2PConnection(uint conn)
        {
            if (!SocketsReady || conn == 0 || fnCloseConnection == null) return;
            IntPtr socks = fnNetSockets();
            if (socks != IntPtr.Zero) fnCloseConnection(socks, conn, 0, null, false);
        }

        public static bool OpenFriendInviteOverlay(ulong lobbyId = 0)
        {
            ulong target = lobbyId != 0 ? lobbyId : CurrentLobbyId;
            if (!IsActive || fnFriends == null || fnInviteDialog == null || target == 0) return false;
            IntPtr friends = fnFriends();
            if (friends == IntPtr.Zero) return false;
            fnInviteDialog(friends, target);
            return true;
        }

        public static string AchievementIdForStamp(int stampIndex)
        {
            if (stampIndex < 0 || stampIndex >= StampBook.Count) return null;
            return "ACH_STAMP_" + (stampIndex + 1).ToString("00");
        }

        public static string AchievementIdForCampaign(int stage)
        {
            if (stage < 1 || stage > 5) return null;
            return stage == 5 ? "ACH_CEO_MECH_CLEAR" : "ACH_CAMPAIGN_STAGE_" + stage;
        }

        public static bool UnlockAchievement(string achievementId)
        {
            if (string.IsNullOrEmpty(achievementId)) return false;
            bool fresh = unlocked.Add(achievementId);
            if (IsActive && fnUserStats != null && fnSetAchievement != null)
            {
                IntPtr stats = fnUserStats();
                if (stats != IntPtr.Zero)
                {
                    fnSetAchievement(stats, achievementId);
                    if (fnStoreStats != null) fnStoreStats(stats);
                }
            }
            return fresh;
        }

        public static bool HasAchievement(string achievementId)
        {
            return !string.IsNullOrEmpty(achievementId) && unlocked.Contains(achievementId);
        }

        public static void SyncFromProgress(int albumMask, int campaignMask, HighlightKind highlight, int styleGrade)
        {
            for (int i = 0; i < StampBook.Count; ++i)
                if ((albumMask & (1 << i)) != 0) UnlockAchievement(AchievementIdForStamp(i));
            for (int s = 1; s <= 5; ++s)
                if ((campaignMask & (1 << (s - 1))) != 0) UnlockAchievement(AchievementIdForCampaign(s));
            if (styleGrade >= 5 || highlight == HighlightKind.StyleGod) UnlockAchievement("ACH_SSS_STYLE");
            if (highlight == HighlightKind.AlleyOop) UnlockAchievement("ACH_ALLEY_OOP");
            if (highlight == HighlightKind.MicrowaveBlast) UnlockAchievement("ACH_MICROWAVE_BLAST");
            if (highlight == HighlightKind.FriendlyChaos) UnlockAchievement("ACH_FRIENDLY_CHAOS");
            if (highlight == HighlightKind.ForkliftKo) UnlockAchievement("ACH_FORKLIFT_KO");
            if (highlight == HighlightKind.CeoDefeated) UnlockAchievement("ACH_CEO_MECH_CLEAR");
        }

        public static bool CloudWriteText(string fileName, string content)
        {
            if (string.IsNullOrEmpty(fileName) || content == null) return false;
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            localCloudMirror[fileName] = bytes;
            if (!IsActive || fnRemoteStorage == null || fnCloudWrite == null) return true;
            IntPtr storage = fnRemoteStorage();
            return storage != IntPtr.Zero && fnCloudWrite(storage, fileName, bytes, bytes.Length);
        }

        public static string CloudReadText(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            if (IsActive && fnRemoteStorage != null && fnCloudSize != null && fnCloudRead != null)
            {
                IntPtr storage = fnRemoteStorage();
                if (storage != IntPtr.Zero)
                {
                    int size = fnCloudSize(storage, fileName);
                    if (size > 0 && size <= 65536)
                    {
                        var buf = new byte[size];
                        int read = fnCloudRead(storage, fileName, buf, size);
                        if (read > 0) return Encoding.UTF8.GetString(buf, 0, read);
                    }
                }
            }
            byte[] cached;
            return localCloudMirror.TryGetValue(fileName, out cached) ? Encoding.UTF8.GetString(cached) : null;
        }

        internal static ulong ParseConnectLobby(string[] args)
        {
            if (args == null) return 0;
            for (int i = 0; i + 1 < args.Length; ++i)
            {
                if (!string.Equals(args[i], "+connect_lobby", StringComparison.OrdinalIgnoreCase)) continue;
                ulong id;
                if (ulong.TryParse(args[i + 1], out id)) return id;
            }
            return 0;
        }

        private static uint ReadAppId()
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? ".", "steam_appid.txt");
                if (File.Exists(path))
                {
                    uint parsed;
                    if (uint.TryParse(File.ReadAllText(path).Trim(), out parsed) && parsed > 0)
                        return parsed;
                }
            }
            catch { }
            return DevAppId;
        }

        private static T Bind<T>(string name) where T : class
        {
            if (dll == IntPtr.Zero) return null;
            IntPtr ptr = GetProcAddress(dll, name);
            if (ptr == IntPtr.Zero) return null;
            return Marshal.GetDelegateForFunctionPointer(ptr, typeof(T)) as T;
        }
    }
}
