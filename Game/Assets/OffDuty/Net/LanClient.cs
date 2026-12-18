using System;
using System.Net;
using System.Net.Sockets;
using OffDuty.Play;

namespace OffDuty.Net
{
    public enum Refusal { None, Version, Full, InProgress, Passcode }

    public sealed class LanClient : IDisposable
    {
        private readonly TcpPeer peer;
        private readonly bool tower;
        public int Slot { get { return peer.Slot; } }
        public int Count { get; private set; }
        public int ReadyMask { get; private set; }
        public bool Joined { get { return Slot > 0 && !Closed; } }
        public bool Closed { get { return peer.Closed; } }
        internal bool HostLeft { get { return peer.SaidGoodbye || (Frame != null && Frame.State.Reason == OffDuty.Rules.RoundEnd.HostLeft); } }
        public Refusal Reason { get; private set; }
        public bool Refused { get { return Reason != Refusal.None; } }
        public HandState Latest { get; private set; }
        public RoomFrame Frame { get; private set; }
        internal event Action<RoomFrame> Received;
        private long previousRound;

        private LanClient(Session session, IPAddress address, int port, string passcode, bool allowPublic)
        {
            if (session == null) throw new ArgumentNullException("session");
            if (!TcpPeer.AllowedPeer(address, allowPublic))
                throw new ArgumentException(allowPublic ? "Expected valid IPv4 address." : "Expected private IPv4 or loopback.", "address");
            if (port <= 0 || port > 65535) throw new ArgumentOutOfRangeException("port");
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            tower = session.IsTower;
            peer = new TcpPeer(socket, new IPEndPoint(address, port));
            peer.Queue(Wire.Greeting(session, passcode));
        }
        public static LanClient Connect(Session session, IPAddress address, int port,
            string passcode = "", bool allowPublic = false)
        {
            return new LanClient(session, address, port, passcode, allowPublic);
        }

        private bool Receive(byte[] body)
        {
            if (!Joined && body[0] == Wire.Refused)
            {
                Reason = body.Length == Wire.RefusedBodyBytes && body[1] >= 1 && body[1] <= (byte)Refusal.Passcode ?
                    (Refusal)body[1] : Refusal.Version;
                return false;
            }
            if ((Latest == null || Frame.State.Finished) && body.Length == Wire.RoomBodyBytes && body[0] == (tower ? Wire.TowerRoom : Wire.Room))
            {
                int slot = body[1], count = body[2], mask = body[3];
                if (slot < 1 || slot >= count || count > 4 || mask >= (1 << count))
                    return false;
                if (Latest != null) previousRound = Latest.RoundId;
                Latest = null;
                Frame = null;
                peer.Slot = slot;
                Count = count;
                ReadyMask = mask;
                return true;
            }
            if (!Joined) return false;
            if (body.Length == Wire.PulseBodyBytes && body[0] == Wire.Pulse) return true;
            if (Latest == null && ReadyMask != (1 << Count) - 1) return false;
            RoomFrame frame = null;
            HandState state;
            if (body[0] == (tower ? Wire.TowerView : Wire.View))
            {
                frame = ViewWire.Read(body, Frame);
                if (frame == null || (Frame == null && frame.People.Length != Count)) return false;
                state = new HandState(frame.State);
            }
            else
            {
                if (Frame == null || Frame.State.Finished) return false;
                state = Wire.ReadOwnership(body, tower);
                if (tower && state != null)
                {
                    if (state.ConnectedMask != Latest.ConnectedMask || state.Holders.Count != Latest.Holders.Count) return false;
                    foreach (var hand in state.Holders)
                    {
                        string previous;
                        if (!Latest.Holders.TryGetValue(hand.Key, out previous) || hand.Value != previous) return false;
                    }
                }
            }
            bool hostLeft = frame != null && frame.State.Reason == OffDuty.Rules.RoundEnd.HostLeft;
            if (state == null || (!hostLeft && (state.ConnectedMask & (1 << Slot)) == 0)) return false;
            if (Latest == null)
            {
                if (state.Tick != 0 || state.RoundId <= previousRound || state.ConnectedMask != (1 << Count) - 1)
                    return false;
            }
            else if (state.RoundId != Latest.RoundId || state.Tick <= Latest.Tick ||
                (state.ConnectedMask & ~Latest.ConnectedMask) != 0) return false;
            Latest = state;
            if (frame != null) Frame = frame;
            if (!hostLeft)
            {
                Count = 0;
                for (int mask = state.ConnectedMask; mask != 0; mask &= mask - 1) ++Count;
            }
            if (frame != null && Received != null) Received(frame);
            return true;
        }

        public void Pump() { peer.Pump(Receive); }

        public bool SetReady(bool ready)
        {
            return Joined && Latest == null && peer.Queue(new byte[] { Wire.ReadyBodyBytes, tower ? Wire.TowerReady : Wire.Ready, (byte)(ready ? 1 : 0) });
        }

        public bool Send(PlayerIntent input)
        {
            return Joined && Latest != null && input.RoundId == Latest.RoundId && input.Slot == Slot &&
                HostBridge.Valid(input) && peer.Queue(Wire.Controls(input, tower, Frame.State.Tick));
        }

        public void Dispose() { peer.Leave(); }
    }
}
