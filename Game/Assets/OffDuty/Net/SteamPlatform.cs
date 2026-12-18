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

        private static IntPtr dll;
        private static FnSteamVoid fnRunCallbacks, fnShutdown;
        private static FnSteamInterface fnFriends, fnUserStats, fnRemoteStorage;
        private static FnInviteDialog fnInviteDialog;
        private static FnSetAchievement fnSetAchievement;
        private static FnStoreStats fnStoreStats;
        private static FnCloudWrite fnCloudWrite;
        private static FnCloudSize fnCloudSize;
        private static FnCloudRead fnCloudRead;

        private static readonly HashSet<string> unlocked = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, byte[]> localCloudMirror = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        public static SteamStatus Status { get; private set; }
        public static uint AppId { get; private set; }
        public static ulong PendingConnectLobbyId { get; private set; }
        public static bool IsActive { get { return Status == SteamStatus.Active; } }
        public static int UnlockedAchievementCount { get { return unlocked.Count; } }

        public static string StatusLabel(bool english)
        {
            if (IsActive) return english ? "STEAM ONLINE · App " + AppId : "Steam 已连接 · App " + AppId;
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
            fnInviteDialog = Bind<FnInviteDialog>("SteamAPI_ISteamFriends_ActivateGameOverlayInviteDialog");
            fnSetAchievement = Bind<FnSetAchievement>("SteamAPI_ISteamUserStats_SetAchievement");
            fnStoreStats = Bind<FnStoreStats>("SteamAPI_ISteamUserStats_StoreStats");
            fnCloudWrite = Bind<FnCloudWrite>("SteamAPI_ISteamRemoteStorage_FileWrite");
            fnCloudSize = Bind<FnCloudSize>("SteamAPI_ISteamRemoteStorage_GetFileSize");
            fnCloudRead = Bind<FnCloudRead>("SteamAPI_ISteamRemoteStorage_FileRead");

            if (init != null && init())
            {
                Status = SteamStatus.Active;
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
            if (IsActive && fnShutdown != null) fnShutdown();
            if (dll != IntPtr.Zero)
            {
                FreeLibrary(dll);
                dll = IntPtr.Zero;
            }
            Status = SteamStatus.Uninitialized;
        }

        public static bool OpenFriendInviteOverlay(ulong lobbyId)
        {
            if (!IsActive || fnFriends == null || fnInviteDialog == null || lobbyId == 0) return false;
            IntPtr friends = fnFriends();
            if (friends == IntPtr.Zero) return false;
            fnInviteDialog(friends, lobbyId);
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
