using System;
using System.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Net
{
    // One room per endpoint, shared by Unity and the Windows player.
    // The guest owns a view buffer; only the host owns a LocalSession.
    public sealed class LanRoom : IRoomTransport
    {
        private readonly LanHost host;
        private readonly LanClient guest;
        private readonly LocalSession local;
        private readonly ViewBuffer buffer;
        private VoiceRelay voice;
        public VoiceRelay Voice { get { return voice; } }
        private bool disposed, ready, waiting;
        private int drops, returns, viewer;
        private int departureAt, exitStarted = -1, cancelDeadline;
        private string departure = "";
        public readonly IPAddress Address;
        public readonly int Port;
        public readonly string Passcode;
        public readonly bool AllowPublic;
        public string Endpoint { get { return Address + ":" + Port; } }
        public string InviteString { get { return InviteCode.Format(Endpoint, Passcode); } }
        public bool IsHost { get { return host != null; } }
        public bool Closed { get { return disposed || (!IsHost && guest.Closed); } }
        public bool Joined { get { return !Closed && (IsHost || guest.Joined); } }
        // A host can reopen and compact the lobby while a guest still
        // reads the receipt for the previous team. Keep its old viewpoint.
        public int Slot { get { return IsHost ? 0 : Frame == null ? guest.Slot : viewer; } }
        public int Count { get { return IsHost ? host.Count : guest.Count; } }
        public int ReadyMask
        {
            get
            {
                if (IsHost) return host.ReadyMask;
                if (waiting) return ready ? 1 << Slot : 0;
                return guest.ReadyMask;
            }
        }
        public bool Ready { get { return IsHost ? (ReadyMask & 1) != 0 : ready; } }
        public bool ReadyToOpen { get { return IsHost && host.ReadyToOpen; } }
        public int CampaignStage
        {
            get { return IsHost ? host.CampaignStage : 0; }
            set { if (IsHost) host.CampaignStage = Math.Max(0, Math.Min(5, value)); }
        }
        public bool ChaosFriendlyFire
        {
            get { return IsHost ? host.ChaosFriendlyFire : true; }
            set { if (IsHost) host.ChaosFriendlyFire = value; }
        }
        public CampaignLoadout[] CampaignCarry
        {
            get { return IsHost ? host.CampaignCarry : null; }
            set { if (IsHost) host.CampaignCarry = value; }
        }
        public bool CanCancel { get { return !IsHost && !Closed && Frame != null && Frame.State.VoteRemaining > 0; } }
        // The vote belongs to the room, not a particular menu. Keep this
        // edge through Esc, never through focus loss or another proposal.
        internal void RequestContinue()
        {
            if (CanCancel) cancelDeadline = Frame.State.Tick + Frame.State.VoteRemaining;
        }

        internal void DropShortcuts()
        {
            cancelDeadline = 0;
            CancelExit();
        }
        public bool WaitingForHost { get { return waiting; } }
        public bool HasPlayer(int slot)
        {
            if (slot < 0 || slot >= 4 || !Joined) return false;
            if (Frame != null) return Frame.State.Connected.Contains(slot);
            if (waiting) return (guest.Latest.ConnectedMask & (1 << slot)) != 0;
            return slot < Count;
        }
        public RoomFrame Frame { get; private set; }
        internal int LastLaunchSequence { get; private set; }
        public RoomFrame View { get { return IsHost ? Frame : buffer.Display; } }
        public RoundSummary Summary { get; private set; }
        public string DepartureNotice
        {
            get
            {
                return Frame != null && !Frame.State.Finished && Frame.State.Tick - departureAt < 5 * Round.TicksPerSecond
                    ? departure : "";
            }
        }
        public string VoteNotice
        {
            get
            {
                if (Frame == null) return "";
                int left = Frame.State.CooldownRemaining;
                if (left == 0) return "";
                if (!IsHost) return left > Round.CooldownTicks - 2 * Round.TicksPerSecond ? "已取消收工 · 继续送人" : "";
                return "继续送人 · " + ((left + 49) / 50) + " 秒后可再提收工";
            }
        }
        internal string MenuVote
        {
            get
            {
                if (Frame == null || Frame.State.VoteRemaining == 0) return VoteNotice;
                return ((Frame.State.VoteRemaining + 49) / 50) + " 秒后收工" + (IsHost ? "" : "   ·   Q 继续送人");
            }
        }

        // After a departure, a survivor can leave directly. Protect a host
        // who would also end someone else's shift with a one-second hold.
        internal bool CanExit { get { return Frame != null && !Frame.State.Finished && Frame.State.ExtraTicks > 0; } }
        internal bool ConfirmExit { get { return IsHost && Frame != null && Frame.State.Connected.Count > 1; } }
        internal bool ExitHeld { get { return CanExit && exitStarted >= 0; } }
        internal int ExitTicks { get { return ExitHeld ? Frame.State.Tick - exitStarted : 0; } }
        internal bool PressExit()
        {
            if (!CanExit) return false;
            if (!ConfirmExit) return true;
            if (exitStarted < 0) exitStarted = Frame.State.Tick;
            return false;
        }
        internal void CancelExit() { exitStarted = -1; }
        public string Error
        {
            get
            {
                if (IsHost) return "";
                if (guest.HostLeft)
                    return Frame != null && Summary == null ? "房主已关闭房间，本局结束" : "房主已关闭房间";
                switch (guest.Reason)
                {
                    case Refusal.Full: return "房间已满，最多四人";
                    case Refusal.Version: return "游戏版本或班表不一致，请使用同一份游戏";
                    case Refusal.InProgress: return "这班已经出发，请等下一班";
                    case Refusal.Passcode: return "房间口令错误，请核对后重试";
                    default: return guest.Slot == 0 ? "连不上房间，请检查地址和端口" : "与房主的连接已断开";
                }
            }
        }

        public static bool TryParseInvite(string text, bool allowPublic, out IPAddress address, out int port, out string passcode)
        {
            address = null;
            port = 0;
            passcode = "";
            if (string.IsNullOrEmpty(text) || text.Length > 80 ||
                text.IndexOfAny(new[] { '\n', '\r', '\0' }) >= 0) return false;
            string addrText;
            string code;
            InviteCode.Split(text.Replace('：', ':'), out addrText, out code);
            IPEndPoint endpoint;
            if (!LanAddress.TryRead(addrText, allowPublic, out endpoint)) return false;
            address = endpoint.Address;
            port = endpoint.Port;
            passcode = code;
            return true;
        }

        public static LanRoom Host(Session content, LocalSession local, IPAddress address, int port,
            string passcode = "", bool allowPublic = false)
        {
            if (local == null || local.Stage != SessionStage.Door) throw new ArgumentException("Expected a closed door");
            return new LanRoom(content, address, port, local, passcode, allowPublic);
        }

        public static LanRoom Join(Session content, IPAddress address, int port,
            string passcode = "", bool allowPublic = false)
        {
            return new LanRoom(content, address, port, null, passcode, allowPublic);
        }

        private LanRoom(Session content, IPAddress address, int port, LocalSession game, string passcode, bool allowPublic)
        {
            Address = address;
            Passcode = InviteCode.NormalizePasscode(passcode);
            AllowPublic = allowPublic;
            local = game;
            if (game != null)
            {
                host = new LanHost(content, address, port, game, Passcode, allowPublic);
                Port = host.Port;
            }
            else
            {
                guest = LanClient.Connect(content, address, port, Passcode, allowPublic);
                Port = port;
                buffer = new ViewBuffer();
                guest.Received += Receive;
            }
        }

        public void EnableVoice()
        {
            if (disposed || Closed || voice != null) return;
            voice = IsHost ? VoiceRelay.Host(Address, Port, Passcode)
                : VoiceRelay.Join(Address, Port, Math.Max(0, Slot), Passcode);
        }

        public void Pump(double elapsed = 0)
        {
            if (Closed) return;
            if (voice != null)
            {
                voice.SetLocalSlot(Math.Max(0, Slot));
                voice.Pump();
            }
            if (IsHost) { host.Pump(); return; }
            guest.Pump();
            if (waiting && guest.Latest == null)
            {
                waiting = false;
                if (ready) guest.SetReady(true);
            }
            if (Frame != null) buffer.Advance(elapsed, guest.Latest == null ? Frame.State.Tick : guest.Latest.Tick);
        }

        public void ToggleReady()
        {
            if (!Joined || Frame != null) return;
            if (IsHost) host.ToggleReady();
            else if (waiting || guest.SetReady(!ready)) ready = !ready;
        }

        public bool Open()
        {
            if (!ReadyToOpen || !host.Open()) return false;
            Frame = host.Frame;
            return true;
        }

        public void Step(PlayerIntent input)
        {
            if (Closed || Frame == null || Frame.State.Finished) return;
            if (IsHost)
            {
                host.Tick(input);
                SetFrame(host.Frame);
                Summary = local.Summary;
            }
            else
            {
                // Ignore an unrelated Q tap sent before this player saw
                // the proposal. Its packet might otherwise arrive during it.
                input.Cancel = CanCancel && (input.Cancel || cancelDeadline == Frame.State.Tick + Frame.State.VoteRemaining);
                cancelDeadline = 0;
                if (!guest.Send(input)) return;
                buffer.Predict(input);
                guest.Pump();
            }
        }

        private void SetFrame(RoomFrame frame)
        {
            if (Frame != null && frame.State.ExtraTicks > Frame.State.ExtraTicks)
            {
                string names = "";
                foreach (int i in Frame.State.Connected)
                {
                    if (frame.State.Connected.Contains(i)) continue;
                    if (names.Length > 0) names += "、";
                    names += (i + 1) + ((frame.VoluntaryMask & (1 << i)) != 0 ? " 号离开" : " 号掉线");
                }
                int added = frame.State.ExtraTicks - Frame.State.ExtraTicks;
                departure = names + " · 补时 " + added / Round.TicksPerSecond + " 秒";
                departureAt = frame.State.Tick;
            }
            Frame = frame;
        }

        private void Receive(RoomFrame frame)
        {
            viewer = guest.Slot;
            // A pump may deliver several frames. Each chair action belongs to
            // this exact step, unlike the longer history of visual effects.
            var actions = frame.Effects.ChairActions;
            for (int i = 0; i < actions.Count; ++i)
                if (actions[i].Sender == viewer && actions[i].Catcher < 0)
                    LastLaunchSequence = frame.Acknowledged[viewer];
            SetFrame(frame);
            buffer.Add(frame, Slot);
            var events = frame.Effects.Pulse.Flags;
            if ((events & Cue.Drop) != 0) ++drops;
            if ((events & Cue.Return) != 0) ++returns;
            if (frame.State.Finished && frame.State.Reason != RoundEnd.HostLeft)
                Summary = new RoundSummary(frame.State, returns, drops);
        }

        public bool Rematch()
        {
            if (Closed || Summary == null) return false;
            if (IsHost)
            {
                if (!host.Rematch()) return false;
            }
            else
            {
                // Both players can read the entire result at their own pace.
                // A guest may go first and ready up while the host is reading.
                waiting = guest.Latest != null;
                ready = false;
                buffer.Clear();
            }
            Frame = null;
            LastLaunchSequence = 0;
            Summary = null;
            departure = "";
            DropShortcuts();
            returns = drops = 0;
            return true;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (voice != null) { voice.Dispose(); voice = null; }
            if (host != null)
            {
                host.Dispose();
                local.ReturnToLobby();
            }
            if (guest != null) guest.Dispose();
        }
    }
}
