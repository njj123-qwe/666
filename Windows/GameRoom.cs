using System;
using System.Net;
using System.Net.Sockets;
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
        private Snapshot observed;
        private bool grabPending;
        private string address = "";
        public string Address { get { return address; } }
        public string Notice { get; private set; }
        public LanRoom Room { get; private set; }
        internal IPAddress LocalAddress { get { return interfaces.Length == 0 ? null : interfaces[nic]; } }
        internal int AdapterCount { get { return interfaces.Length; } }
        internal RoundSummary Summary { get { return Room == null ? Session.Summary : Room.Summary; } }

        public bool Host(IPAddress ip, int port) { return Connect(ip, port, true); }
        public bool Join(IPAddress ip, int port) { return Connect(ip, port, false); }

        private bool Connect(IPAddress ip, int port, bool hosting)
        {
            if (Room != null || Session.Stage != SessionStage.Door || Exiting) return false;
            try
            {
                var content = Tower ? OffDuty.Net.Session.ForTower(csv) : new Session(csv, OfficeAssets.Revision);
                Room = hosting ? LanRoom.Host(content, Session, ip, port) : LanRoom.Join(content, ip, port);
                Switch(hosting ? GamePage.Room : GamePage.Connecting);
                return true;
            }
            catch (FormatException) { Notice = "班表缺失或损坏，只能单人练习，请重新完整解压"; }
            catch (ArgumentException) { Notice = "仅支持同一局域网的 IPv4 地址和端口"; }
            catch (SocketException) { Notice = hosting ? "无法建房，请检查网络或切换地址" : "连接失败，请检查房间地址"; }
            return false;
        }

        public void Paste(string text)
        {
            if (!focused || Page != GamePage.Join || text == null) return;
            address = "";
            text = text.Trim().Replace('：', ':');
            if (text.Length > 21 || text.IndexOfAny(new[] { '\n', '\r', '\0' }) >= 0)
            {
                Notice = "请粘贴完整的地址和端口";
                return;
            }
            foreach (char c in text)
                if ((c < '0' || c > '9') && c != ':' && c != '.')
                {
                    Notice = "地址只含数字、点和冒号";
                    return;
                }
            address = text;
            Select(0);
            Notice = "";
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
                string add;
                if (key >= Keys.D0 && key <= Keys.D9) add = (key - Keys.D0).ToString();
                else if (key >= Keys.NumPad0 && key <= Keys.NumPad9) add = (key - Keys.NumPad0).ToString();
                else if (key == Keys.OemPeriod || key == Keys.Decimal) add = ".";
                else if (key == Keys.OemSemicolon || key == Keys.Divide) add = ":";
                else return false;
                if (address.Length < 21) address += add;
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
                    else if (LocalAddress == null) Notice = "未找到局域网地址，请检查网络连接";
                    else if (Selection == 0) Host(LocalAddress, 0);
                    else if (interfaces.Length == 1) Notice = "只有这一个局域网地址";
                    else nic = (nic + 1) % interfaces.Length;
                    break;
                case GamePage.Join:
                    if (Selection == 2) Switch(GamePage.Lan, 1);
                    else
                    {
                        IPEndPoint endpoint;
                        if (!LanAddress.TryRead(address, out endpoint)) Notice = "请输入局域网地址和端口，中间用冒号隔开";
                        else Join(endpoint.Address, endpoint.Port);
                    }
                    break;
                case GamePage.Connecting: Leave(GamePage.Join); break;
                case GamePage.Room:
                    if (Selection == 1) Leave(GamePage.Door);
                    else if (!Room.IsHost || Selection == 2) Room.ToggleReady();
                    else if (Room.Open()) StartRoom();
                    else Notice = Room.Ready ? "请等队友准备" : "请先准备";
                    break;
            }
        }

        private void StartRoom()
        {
            observed = null;
            grabPending = false;
            lastGrip = sequence = 0;
            roomClock.Reset();
            Begin(Room.Frame.State.RoundId);
            ObserveRoom();
        }

        private void NextRoom()
        {
            if (Room.Closed) { Leave(GamePage.Lan); return; }
            if (!Room.Rematch()) return;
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
                else if (Room.ReadyToOpen) Notice = "";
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
            if (Room != null) { Room.Dispose(); Room = null; }
            Mixer.Stop();
        }
    }
}
