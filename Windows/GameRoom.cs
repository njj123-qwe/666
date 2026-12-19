using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed partial class GameFlow
    {
        private readonly string csv;
        private readonly FrameClock roomClock = new FrameClock();
        private IPAddress[] interfaces = new IPAddress[0];
        private int nic, sequence, lastGrip, pendingSlide;
        private double lastProfileSyncAt;
        private Snapshot observed;
        private bool grabPending;
        private string address = "";
        private string hostPasscode = "";
        private bool hostPasscodeFocused;
        private bool allowPublicHost;
        private bool allowPublicJoin;
        private readonly Random codeRng = new Random();
        private const string PasscodeChars = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        public string Address { get { return address; } }
        public string HostPasscode { get { return hostPasscode; } }
        internal bool HostPasscodeFocused { get { return hostPasscodeFocused; } }
        public bool AllowPublicHost { get { return allowPublicHost; } }
        public bool AllowPublicJoin { get { return allowPublicJoin; } }
        public string Notice { get; private set; }
        public LanRoom Room { get { return room; } private set { room = value; } }
        private LanRoom room;
        internal IPAddress LocalAddress { get { return interfaces.Length == 0 ? null : interfaces[nic]; } }
        internal int AdapterCount { get { return interfaces.Length; } }
        internal RoundSummary Summary { get { return Room == null ? Session.Summary : Room.Summary; } }

        public bool Host(IPAddress ip, int port) { return Connect(ip, port, true, hostPasscode, allowPublicHost); }
        public bool Host(IPAddress ip, int port, string passcode, bool allowPublic) { return Connect(ip, port, true, passcode, allowPublic); }
        public bool Join(IPAddress ip, int port) { return Connect(ip, port, false, "", allowPublicJoin); }
        public bool Join(IPAddress ip, int port, string passcode, bool allowPublic) { return Connect(ip, port, false, passcode, allowPublic); }

        internal void GenerateHostPasscode()
        {
            var sb = new StringBuilder(4);
            for (int i = 0; i < 4; ++i)
                sb.Append(PasscodeChars[codeRng.Next(PasscodeChars.Length)]);
            hostPasscode = sb.ToString();
            hostPasscodeFocused = false;
            Notice = Loc.T("Generated room passcode #" + hostPasscode, "已生成 4 位房间口令 #" + hostPasscode);
            Mixer.Select(false);
        }

        internal void ClearHostPasscode()
        {
            hostPasscode = "";
            hostPasscodeFocused = false;
            Notice = Loc.T("Passcode cleared (open room)", "已清空房间口令（免口令房间）");
            Mixer.Select(false);
        }

        internal void ToggleAllowPublicHost()
        {
            allowPublicHost = !allowPublicHost;
            hostPasscodeFocused = false;
            Notice = allowPublicHost
                ? Loc.T("Cross-network direct connect enabled", "已开启跨网直连（公网/穿透可用）")
                : Loc.T("Switched to LAN-only (default)", "已切换为仅局域网（默认）");
            Mixer.Select(false);
        }

        internal void ToggleAllowPublicJoin()
        {
            allowPublicJoin = !allowPublicJoin;
            Notice = allowPublicJoin
                ? Loc.T("Cross-network join enabled — trust host IP", "已开启跨网直连，请确认房主地址可信")
                : Loc.T("Switched to LAN-only addresses", "已切换为仅允许局域网地址");
            Mixer.Select(false);
        }

        internal void CopyInviteCode()
        {
            if (Room == null) return;
            string invite = Room.InviteString;
            try { Clipboard.SetText(invite); }
            catch (ExternalException) { }
            catch (System.Threading.ThreadStateException) { }
            Notice = Loc.T("Copied invite: " + invite, "已复制邀请码：" + invite);
            Mixer.Select(true);
        }

        internal void InviteSteamFriends()
        {
            if (Room == null) return;
            if (SteamPlatform.IsActive)
            {
                SteamPlatform.OpenFriendInviteOverlay(SteamPlatform.CurrentLobbyId);
                Notice = Loc.T("Opened Steam Friends Invite Overlay", "已呼出 Steam 好友邀请浮层");
                Mixer.Select(true);
            }
            else
            {
                CopyInviteCode();
                Notice = Loc.T("Steam offline — invite copied: " + Room.InviteString, "Steam 未启动 — 已复制邀请码：" + Room.InviteString);
            }
        }

        internal void CycleVoiceMode()
        {
            if (!Client.ProximityVoice)
            {
                Client.ProximityVoice = true;
                Client.VoiceOpenMic = false;
                Notice = Loc.T("3D Voice: Push-to-Talk [Z]", "3D 近场语音：按键说话 [Z]");
            }
            else if (!Client.VoiceOpenMic)
            {
                Client.VoiceOpenMic = true;
                Notice = Loc.T("3D Voice: Open Mic (Auto Gate)", "3D 近场语音：自由麦（自动降噪门限）");
            }
            else
            {
                Client.ProximityVoice = false;
                Client.VoiceOpenMic = false;
                Notice = Loc.T("3D Voice: Muted ([M] to unmute)", "3D 近场语音：已静音（按 [M] 开启）");
            }
            clientDirty = true;
            Save();
            SyncMic();
            Mixer.Select(false);
        }

        internal void TryAutoJoinPendingSteamLobby()
        {
            ulong lobbyId = SteamPlatform.ConsumePendingConnectLobby();
            if (lobbyId == 0 || Room != null || Session.Stage != SessionStage.Door) return;
            SteamPlatform.JoinMatchmakingLobby(lobbyId);
            string invite = SteamPlatform.GetLobbyMetadata(lobbyId, "invite");
            IPAddress ip;
            int port;
            string code;
            if (!string.IsNullOrEmpty(invite) && LanRoom.TryParseInvite(invite, true, out ip, out port, out code))
            {
                allowPublicJoin = true;
                address = invite;
                if (Join(ip, port, code, true))
                {
                    Notice = Loc.T("Joining Steam Friend Lobby #" + lobbyId, "正在自动加入 Steam 好友大厅 #" + lobbyId);
                    return;
                }
            }
            Switch(GamePage.Join);
            Notice = Loc.T("Connected to Steam Lobby #" + lobbyId + " — paste host invite if direct IP needed",
                "已响应 Steam 好友大厅 #" + lobbyId + " — 若需直连请粘贴房主邀请码");
        }

        private void SyncMic()
        {
            bool inSettingsTest = Page == GamePage.Settings && SettingsTab == 1 && Client.ProximityVoice;
            bool live = (Room != null && Tower && Client.ProximityVoice && (Playing || (Page == GamePage.Room && LobbyRoam))) || inSettingsTest;
            Mixer.ProximityVoiceEnabled = Room != null && Tower && Client.ProximityVoice;
            if (Room != null && Tower && Client.ProximityVoice && Room.Voice == null) Room.EnableVoice();
            if (live && mic == null)
                mic = new VoiceCapture(delegate(short[] pcm) { if (Room != null && Room.Voice != null && (Playing || LobbyRoam)) Room.Voice.SendSpeech(pcm, 0); });
            if (mic != null) mic.Configure(live, Client.VoiceOpenMic || inSettingsTest, pttHeld);
        }

        private void DrainRoomVoice()
        {
            if (Room == null || Room.Voice == null || !Client.ProximityVoice) return;
            VoiceFrame vf;
            while (Room.Voice.TryDequeue(out vf))
                Mixer.PushVoiceFrame(vf.Slot, vf.Samples);
        }

        internal void CycleRoomMode()
        {
            if (Room == null || !Room.IsHost || !Tower) return;
            Room.CampaignStage = (Room.CampaignStage + 1) % 6;
            SteamPlatform.SetLobbyMetadata(SteamPlatform.CurrentLobbyId, "stage", Room.CampaignStage.ToString());
            Notice = Room.CampaignStage == 0
                ? Loc.T("Room set to Random 4-Floor Shift", "房间已切回：随机四层大厂班表")
                : Loc.T("Room set to " + Loc.CampaignStageName(Room.CampaignStage), "房间已切换：" + Loc.CampaignStageName(Room.CampaignStage));
            Mixer.Select(true);
        }

        internal void ToggleRoomFriendlyFire()
        {
            if (Room == null || !Room.IsHost) return;
            Room.ChaosFriendlyFire = !Room.ChaosFriendlyFire;
            Client.ChaosFriendlyFire = Room.ChaosFriendlyFire;
            clientDirty = true;
            Save();
            Notice = Room.ChaosFriendlyFire
                ? Loc.T("Friendly Fire ON — blasts & coffee launch teammates!", "友伤整活已开 — 爆炸与咖啡渍可坑飞队友！")
                : Loc.T("Friendly Fire OFF — safe co-op mode", "友伤整活已关 — 纯合作无误伤模式");
            Mixer.Select(true);
        }

        private bool Connect(IPAddress ip, int port, bool hosting, string passcode, bool allowPublic)
        {
            if (Room != null || Session.Stage != SessionStage.Door || Exiting) return false;
            try
            {
                string cleanCode = InviteCode.NormalizePasscode(passcode);
                var content = Tower ? OffDuty.Net.Session.ForTower(csv) : new Session(csv, OfficeAssets.Revision);
                Room = hosting ? LanRoom.Host(content, Session, ip, port, cleanCode, allowPublic)
                    : LanRoom.Join(content, ip, port, cleanCode, allowPublic);
                if (hosting)
                {
                    Room.ChaosFriendlyFire = Client.ChaosFriendlyFire;
                    SteamPlatform.CreateMatchmakingLobby(4, Tower ? "tower" : "classic", Room.CampaignStage, Room.InviteString);
                }
                hostPasscodeFocused = false;
                Switch(hosting ? GamePage.Room : GamePage.Connecting);
                return true;
            }
            catch (FormatException) { Notice = Loc.T("Roster missing or corrupt — reinstall cleanly", "班表缺失或损坏，只能单人练习，请重新完整解压"); }
            catch (ArgumentException) { Notice = allowPublic ? Loc.T("Enter a valid IPv4 address & port", "请输入有效的 IPv4 地址和端口") : Loc.T("LAN IPv4 address & port required", "仅支持同一局域网的 IPv4 地址和端口"); }
            catch (SocketException) { Notice = hosting ? Loc.T("Could not host — check network or switch IP", "无法建房，请检查网络或切换地址") : Loc.T("Connection failed — check invite address", "连接失败，请检查房间地址"); }
            return false;
        }

        internal static bool TryReadEndpoint(string text, bool allowPublic, out IPEndPoint endpoint, out bool isPublic)
        {
            isPublic = false;
            if (LanAddress.TryRead(text, out endpoint)) return true;
            endpoint = null;
            if (string.IsNullOrEmpty(text) || text.Length > 64) return false;
            var parts = text.Trim().Split(':');
            IPAddress ip;
            int port;
            if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out ip) ||
                ip.AddressFamily != AddressFamily.InterNetwork || ip.ToString() != parts[0] ||
                ip.Equals(IPAddress.Any) ||
                !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out port) ||
                port < 1 || port > 65535) return false;
            isPublic = true;
            if (!allowPublic) return false;
            endpoint = new IPEndPoint(ip, port);
            return true;
        }

        public void Paste(string text)
        {
            if (!focused || Page != GamePage.Join || text == null) return;
            address = "";
            text = text.Trim().Replace('：', ':').Replace('＃', '#');
            if (text.Length == 0 || text.Length > 34 || text.IndexOfAny(new[] { '\n', '\r', '\0' }) >= 0)
            {
                Notice = "请粘贴完整的地址、端口或邀请码";
                return;
            }
            int hash = text.IndexOf('#');
            if (hash >= 0 && text.IndexOf('#', hash + 1) >= 0)
            {
                Notice = "邀请码格式应为 IP:端口 或 IP:端口#口令";
                return;
            }
            string addrPart, passPart;
            InviteCode.Split(text, out addrPart, out passPart);
            if (addrPart.Length == 0 || addrPart.Length > 21)
            {
                Notice = "地址只含数字、点和冒号";
                return;
            }
            foreach (char c in addrPart)
                if ((c < '0' || c > '9') && c != ':' && c != '.')
                {
                    Notice = "地址只含数字、点和冒号";
                    return;
                }
            if (hash >= 0)
            {
                string rawCode = text.Substring(hash + 1).Trim();
                if (rawCode.Length > InviteCode.MaxPasscodeLength)
                {
                    Notice = Loc.T("Passcode max 8 letters/digits", "口令最多 8 位字母或数字");
                    return;
                }
                foreach (char c in rawCode)
                    if (!((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')))
                    {
                        Notice = Loc.T("Passcode must be alphanumeric", "口令只能包含字母和数字");
                        return;
                    }
            }
            address = InviteCode.Format(addrPart, passPart);
            Select(0);
            Notice = "";
        }

        private bool HostPasscodeKey(Keys key)
        {
            if (!hostPasscodeFocused) return false;
            if (key == Keys.Escape || key == Keys.Enter)
            {
                hostPasscodeFocused = false;
                return true;
            }
            if (key == Keys.Delete) hostPasscode = "";
            else if (key == Keys.Back)
            {
                if (hostPasscode.Length > 0) hostPasscode = hostPasscode.Substring(0, hostPasscode.Length - 1);
            }
            else
            {
                string add = null;
                if (key >= Keys.D0 && key <= Keys.D9) add = (key - Keys.D0).ToString();
                else if (key >= Keys.NumPad0 && key <= Keys.NumPad9) add = (key - Keys.NumPad0).ToString();
                else if (key >= Keys.A && key <= Keys.Z) add = ((char)('A' + (key - Keys.A))).ToString();
                else return false;
                if (hostPasscode.Length < InviteCode.MaxPasscodeLength) hostPasscode += add;
            }
            Notice = "";
            return true;
        }

        private bool AddressKey(Keys key)
        {
            if (key == Keys.Delete) address = "";
            else if (key == Keys.Back)
            {
                if (address.Length > 0) address = address.Substring(0, address.Length - 1);
            }
            else
            {
                int hash = address.IndexOf('#');
                bool inCode = hash >= 0;
                string add = null;
                if (shiftHeld && key == Keys.D3 && !inCode) add = "#";
                else if (key >= Keys.D0 && key <= Keys.D9) add = (key - Keys.D0).ToString();
                else if (key >= Keys.NumPad0 && key <= Keys.NumPad9) add = (key - Keys.NumPad0).ToString();
                else if (!inCode && (key == Keys.OemPeriod || key == Keys.Decimal)) add = ".";
                else if (!inCode && (key == Keys.OemSemicolon || key == Keys.Divide)) add = ":";
                else if (inCode && key >= Keys.A && key <= Keys.Z) add = ((char)('A' + (key - Keys.A))).ToString();
                else return false;
                if (inCode)
                {
                    if (address.Length - hash - 1 < InviteCode.MaxPasscodeLength) address += add;
                }
                else if (add == "#" ? address.Length < 22 : address.Length < 21) address += add;
            }
            Select(0);
            Notice = "";
            return true;
        }

        private void RoomAction()
        {
            Notice = "";
            switch (Page)
            {
                case GamePage.Lan:
                    if (Selection == 0)
                    {
                        interfaces = LanAddress.Local();
                        nic = 0;
                        Switch(GamePage.Host);
                    }
                    else if (Selection == 1) Switch(GamePage.Join);
                    else Switch(GamePage.Door, 1);
                    break;
                case GamePage.Host:
                    if (Selection == 3) Switch(GamePage.Lan);
                    else if (Selection == 2) Host(IPAddress.Loopback, 0);
                    else if (LocalAddress == null) Notice = Loc.T("No LAN adapter found", "未找到局域网地址，请检查网络连接");
                    else if (Selection == 0) Host(LocalAddress, 0);
                    else if (interfaces.Length == 1) Notice = Loc.T("Only one LAN adapter available", "只有这一个局域网地址");
                    else nic = (nic + 1) % interfaces.Length;
                    break;
                case GamePage.Join:
                    if (Selection == 2) Switch(GamePage.Lan, 1);
                    else
                    {
                        string addrPart, passPart;
                        InviteCode.Split(address, out addrPart, out passPart);
                        IPEndPoint endpoint;
                        bool isPublic;
                        if (!TryReadEndpoint(addrPart, allowPublicJoin, out endpoint, out isPublic))
                            Notice = isPublic
                                ? Loc.T("Public IP — enable Cross-Net Direct Connect below first", "该地址为跨网/公网 IP，请先开启下方“跨网直连”后再加入")
                                : Loc.T("Enter valid IP:PORT (or IP:PORT#CODE)", "请输入有效的地址和端口（支持 #口令），中间用冒号隔开");
                        else Join(endpoint.Address, endpoint.Port, passPart, allowPublicJoin);
                    }
                    break;
                case GamePage.Connecting: Leave(GamePage.Join); break;
                case GamePage.Room:
                    if (Selection == 1) Leave(GamePage.Door);
                    else if (!Room.IsHost || Selection == 2) Room.ToggleReady();
                    else if (Room.Open()) StartRoom();
                    else Notice = Room.Ready ? Loc.T("Waiting for crew to ready up", "请等队友准备") : Loc.T("Ready up first", "请先准备");
                    break;
            }
        }

        internal string CrewDisplayName(int slot)
        {
            if (Room != null && Room.Voice != null)
            {
                var cp = Room.Voice.Profile(slot);
                if (cp.Valid && !string.IsNullOrEmpty(cp.Name)) return cp.Name;
            }
            if (Room != null && slot == Room.Slot && !string.IsNullOrEmpty(SteamPlatform.LocalPersonaName))
                return SteamPlatform.LocalPersonaName;
            return "P" + (slot + 1);
        }

        private void SyncLocalCrewProfile(bool force = false)
        {
            if (Room == null || !Tower || Room.Closed) return;
            if (!force && Seconds - lastProfileSyncAt < 1.5) return;
            lastProfileSyncAt = Seconds;
            if (Room.Voice == null) Room.EnableVoice();
            if (Room.Voice == null) return;
            int s = Math.Max(0, Math.Min(3, Room.Slot));
            string myName = !string.IsNullOrEmpty(SteamPlatform.LocalPersonaName)
                ? SteamPlatform.LocalPersonaName
                : (s == 0 ? Loc.T("Host", "房主") : "P" + (s + 1));
            Room.Voice.BroadcastProfile(s, profile.Career.EquippedHeadgear, profile.Career.EquippedPerk,
                profile.Career.EquippedCart, myName);
        }

        private void StartRoom()
        {
            if (Room != null && Room.CampaignStage <= 1) CampaignRunTicks = 0;
            if (Room != null && Room.IsHost && Session != null && Session.Simulation != null)
            {
                for (int s = 0; s < 4; ++s)
                {
                    int pk = s == 0 ? profile.Career.EquippedPerk
                        : (Room.Voice != null && Room.Voice.Profile(s).Valid ? Room.Voice.Profile(s).Perk : 0);
                    if (pk > 0) Session.Simulation.ApplyPerk(s, pk);
                }
            }
            observed = null;
            grabPending = false;
            lastGrip = sequence = 0;
            roomClock.Reset();
            Begin(Room.Frame.State.RoundId);
            SteamPlatform.SetLobbyJoinable(false);
            SyncMic();
            ObserveRoom();
        }

        private void NextRoom()
        {
            if (Room.Closed) { Leave(GamePage.Lan); return; }
            if (!Room.Rematch()) return;
            SteamPlatform.SetLobbyJoinable(true);
            Mixer.Stop();
            Hints.Clear();
            Best = null;
            SaveFailed = false;
            Switch(GamePage.Room);
        }

        private void ObserveRoom()
        {
            var frame = Room.Frame;
            if (frame == null || observed == frame.State) return;
            int slot = Room.Slot;
            // A guest may send five samples before a single new snapshot.
            // Consume the help request once the host has seen this click.
            bool slide = pendingSlide > 0 && (Room.IsHost || frame.Acknowledged[slot] >= pendingSlide);
            bool launched = slide && !Room.IsHost && Room.LastLaunchSequence == pendingSlide;
            if (slide) pendingSlide = 0;
            // A snapshot can still show the previous grip after the next
            // physical press. Only an acknowledged press may latch success.
            bool gripConfirmed = Room.IsHost || lastGrip >= 0 && frame.Acknowledged[slot] >= lastGrip;
            // A launch proves this grip even when its holding frame was
            // skipped. An older launch cannot prove a newer left press.
            if (!Room.IsHost && gripConfirmed && lastGrip > 0 && Room.LastLaunchSequence >= lastGrip)
                gripped = true;
            Observe(observed, frame.State, frame.Effects, frame.People[slot], frame.Cart, slot,
                grabPending, slide, gripConfirmed, launched);
            observed = frame.State;
            if (gripConfirmed) grabPending = false;
            if (!observed.Finished) return;
            FinalBetrayal = ExitBetrayal.Evaluate(observed, frame.People);
            if (Page == GamePage.Settings) Save();
            if (Room.Summary == null)
            {
                var message = Room.Error;
                Leave(GamePage.Door);
                Notice = message;
                return;
            }
            if (Room.IsHost) SaveResult(observed);
            Switch(GamePage.Results);
        }

        private void AdvanceRoom(TimeSpan elapsed)
        {
            Room.Pump(elapsed.TotalSeconds);
            DrainRoomVoice();
            if (Room.Closed)
            {
                var message = Room.Error;
                // A delivered receipt remains valid after the host leaves,
                // including a final frame and goodbye read in one pump.
                if (Room.Summary != null)
                {
                    if (Page != GamePage.Results) ObserveRoom();
                    Notice = message;
                    return;
                }
                bool retry = Page == GamePage.Connecting;
                if (Page == GamePage.Settings) Save();
                Leave(retry ? GamePage.Join : GamePage.Door);
                Notice = message;
                return;
            }
            if (Page == GamePage.Connecting && Room.Joined) Switch(GamePage.Room);
            if (Page == GamePage.Room)
            {
                if (Room.Frame != null) StartRoom();
                else
                {
                    if (Room.ReadyToOpen) Notice = "";
                    SyncLocalCrewProfile();
                    SyncMic();
                    if (Tower && lobby != null)
                        lobby.Step(elapsed, Room, input, Settings, Mixer, LobbyRoam, focused);
                }
                return;
            }
            if (Room.Frame == null || Page == GamePage.Results) return;
            ObserveRoom();
            if (Room == null) return;
            int steps = roomClock.Advance(elapsed);
            if (roomClock.Fraction > 0) sawFraction = true;
            for (int i = 0; i < steps && Page != GamePage.Results && Room != null && !Room.Closed; ++i)
            {
                if (Room.IsHost) CapturePrevRoom(Room.Frame);
                int slot = Room.Slot;
                long round = Room.Frame.State.RoundId;
                ++sequence;
                var command = Playing && !release ? input.Read(round, slot, sequence, Settings.TapMode) :
                    new PlayerIntent(round, slot, sequence) { GrabReleased = release };
                if (Playing && !release) ApplySlideGrace(ref command, Room.Frame.State, slot);
                release = false;
                commands[0] = command;
                if (command.GrabPressed)
                {
                    // Several click edges may have queued between samples.
                    if (Tower && !Room.IsHost) gripped = false;
                    lastGrip = sequence;
                    grabPending = true;
                }
                if (Tower && command.SlidePressed) pendingSlide = sequence;
                Room.Step(command);
                ObserveRoom();
                if (Room == null) return;
                if (Room.ExitTicks >= Round.TicksPerSecond) { Leave(GamePage.Door); return; }
            }
            if (Room != null && !Room.IsHost && steps > 0)
            {
                Room.Pump();
                ObserveRoom();
            }
        }

        public void Dispose()
        {
            Save();
            gamepad.Dispose();
            if (mic != null) { mic.Dispose(); mic = null; }
            if (Room != null) { Room.Dispose(); Room = null; }
            SteamPlatform.LeaveMatchmakingLobby();
            Mixer.Stop();
        }
    }
}
