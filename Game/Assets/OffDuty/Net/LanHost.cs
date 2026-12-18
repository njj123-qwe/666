using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Net
{
    public sealed class LanHost : IDisposable
    {
        private readonly Socket listener;
        private readonly Session lobby;
        private readonly List<TcpPeer> peers = new List<TcpPeer>();
        private readonly int[] acknowledged = new int[4];
        private readonly InputStream[] inputs = new InputStream[4];
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly LocalSession localGame;
        private readonly bool allowPublic;
        internal readonly byte[] ExpectedPasscodeToken;
        public readonly string Passcode;
        public bool AllowPublic { get { return allowPublic; } }
        private bool hostReady = true;
        internal int CampaignStage;
        internal CampaignLoadout[] CampaignCarry;
        internal bool ChaosFriendlyFire = true;
        private long lastRound;
        private bool roomChanged, closed;
        public int Port { get; private set; }
        public int Count { get { return lobby.Count; } }
        public int ReadyMask
        {
            get
            {
                int mask = hostReady ? 1 : 0;
                foreach (var peer in peers)
                    if (peer.Ready && !peer.Closed) mask |= 1 << peer.Slot;
                return mask;
            }
        }
        public bool ReadyToOpen { get { return !closed && !lobby.Started && ReadyMask == (1 << Count) - 1; } }
        public HostBridge Bridge { get; private set; }
        public RoomFrame Frame { get; private set; }

        internal LanHost(Session session, IPAddress local, int port, LocalSession match = null,
            string passcode = "", bool allowPublic = false)
        {
            if (session == null) throw new ArgumentNullException("session");
            if (!TcpPeer.AllowedBind(local, allowPublic))
                throw new ArgumentException(allowPublic ? "Expected valid IPv4 bind address." : "Expected private IPv4 or loopback.", "local");
            if (port < 0 || port > 65535) throw new ArgumentOutOfRangeException("port");
            lobby = new Session(session, match);
            localGame = match;
            this.allowPublic = allowPublic;
            Passcode = InviteCode.NormalizePasscode(passcode);
            ExpectedPasscodeToken = InviteCode.HashPasscode(Passcode, Wire.Protocol(session));
            listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                listener.Blocking = false;
                listener.ExclusiveAddressUse = true;
                listener.Bind(new IPEndPoint(local, port));
                listener.Listen(8);
                Port = ((IPEndPoint)listener.LocalEndPoint).Port;
            }
            catch { listener.Close(); throw; }
        }

        public static LanHost Listen(Session session, IPAddress local, int port,
            string passcode = "", bool allowPublic = false)
        {
            return new LanHost(session, local, port, null, passcode, allowPublic);
        }

        public static bool ParseEndpoint(string text, bool allowPublic, out IPEndPoint endpoint)
        {
            return LanAddress.TryRead(text, allowPublic, out endpoint);
        }

        internal const int MaxPendingConnections = 8;
        internal const int MaxPendingPerIp = 2;
        internal const int MaxPendingLoopback = 4;

        internal static bool CanAcceptPending(IPAddress remote, int totalPending, int ipPending, bool allowPublic = false)
        {
            if (!TcpPeer.AllowedPeer(remote, allowPublic) || totalPending >= MaxPendingConnections) return false;
            int perIp = IPAddress.IsLoopback(remote) ? MaxPendingLoopback : MaxPendingPerIp;
            return ipPending < perIp;
        }

        private int CountPending(IPAddress remote)
        {
            int count = 0;
            foreach (var peer in peers)
            {
                if (peer.Slot != 0 || peer.Closed) continue;
                if (remote == null || (peer.RemoteAddress != null && peer.RemoteAddress.Equals(remote))) ++count;
            }
            return count;
        }

        private void Accept()
        {
            // Bound pending handshakes independently from admitted players and
            // cap pending connections per remote IP to prevent slot exhaustion.
            int totalPending = CountPending(null);
            for (int i = 0; i < 4 && totalPending < MaxPendingConnections; ++i)
            {
                Socket socket = null;
                try
                {
                    if (!listener.Poll(0, SelectMode.SelectRead)) break;
                    socket = listener.Accept();
                    var remote = ((IPEndPoint)socket.RemoteEndPoint).Address;
                    if (!CanAcceptPending(remote, totalPending, CountPending(remote), allowPublic))
                    {
                        socket.Close();
                    }
                    else
                    {
                        peers.Add(new TcpPeer(socket));
                        ++totalPending;
                    }
                }
                catch (SocketException) { if (socket != null) socket.Close(); break; }
            }
        }

        private bool Receive(TcpPeer peer, byte[] body)
        {
            if (peer.Slot == 0)
            {
                Refusal why;
                if (!Wire.Admit(lobby, body, ExpectedPasscodeToken, out why))
                {
                    peer.Queue(new byte[] { Wire.RefusedBodyBytes, Wire.Refused, (byte)why });
                    peer.Flush();
                    return false;
                }
                peer.Slot = Count - 1;
                roomChanged = true;
                return true;
            }
            if (body.Length == Wire.PulseBodyBytes && body[0] == Wire.Pulse) return true;
            if (body[0] == (lobby.IsTower ? Wire.TowerReady : Wire.Ready))
            {
                if (body.Length != Wire.ReadyBodyBytes || body[1] > 1) return false;
                // This was a valid lobby click while the opening packet was
                // in flight. Once locked it can neither change nor evict a slot.
                if (lobby.Started) return true;
                peer.Ready = body[1] == 1;
                roomChanged = true;
                return true;
            }

            PlayerIntent input;
            if (!Wire.ReadControls(body, peer.Slot, out input, lobby.IsTower)) return false;
            // A final local sample can be in flight while the host goes back
            // to the door. Never apply it to a new slot or evict the sender.
            if (!lobby.Started) return lastRound > 0 && input.RoundId == lastRound;
            if (Bridge.Simulation.Current.Finished || input.RoundId != lastRound) return true;
            if (input.ViewTick > Bridge.Simulation.Current.Tick) return false;
            if (inputs[peer.Slot] != null) return inputs[peer.Slot].Accept(input, Bridge);
            // Invalid or stale sequence numbers cannot overwrite valid queued
            // actions. Disconnect on overflow rather than strand a release.
            if (Bridge.Pending(peer.Slot) >= HostBridge.MaxPending) return false;
            Bridge.Submit(peer.Slot, input.Sequence, input);
            return true;
        }

        private void Remove(int index)
        {
            var departing = peers[index];
            int slot = departing.Slot;
            peers.RemoveAt(index);
            if (slot == 0) return;
            lobby.Leave(slot, departing.SaidGoodbye);
            if (lobby.Started)
            {
                inputs[slot] = null;
                Bridge.Disconnect(slot);
            }
            else
            {
                // B2 allocates consecutive slots at the door. Only the lobby
                // may renumber them, never a live game.
                foreach (var peer in peers)
                    if (peer.Slot > slot) --peer.Slot;
                roomChanged = true;
            }
        }

        public void Pump()
        {
            if (closed) return;
            Accept();
            long now = clock.ElapsedMilliseconds;
            for (int i = 1; i < inputs.Length; ++i)
                if (inputs[i] != null) inputs[i].BeginPump(now);
            for (int i = 0; i < peers.Count;)
            {
                var peer = peers[i];
                peer.Pump(body => Receive(peer, body), peer.Slot != 0 && Bridge != null &&
                    !Bridge.Simulation.Current.Finished);
                if (peer.Closed) Remove(i);
                else ++i;
            }
            if (!roomChanged) return;
            roomChanged = false;
            int mask = ReadyMask;
            foreach (var peer in peers)
            {
                if (peer.Slot == 0) continue;
                peer.Queue(new byte[] { Wire.RoomBodyBytes, lobby.IsTower ? Wire.TowerRoom : Wire.Room, (byte)peer.Slot, (byte)Count, (byte)mask });
                peer.Flush();
            }
        }

        private void Publish(Snapshot state)
        {
            RoomFrame previous = Frame;
            Frame = new RoomFrame(Bridge.Simulation, lobby.VoluntaryMask);
            // Alternating gaps of three and two steps give 20 Hz. Ownership,
            // departures, votes and one-shot events must be visible immediately.
            bool full = previous == null || state.Tick % 5 == 0 || state.Tick % 5 == 3 ||
                state.Finished || Frame.Effects.Pulse.Flags != Cue.None ||
                state.Connected.Count != previous.State.Connected.Count ||
                state.Holders != previous.State.Holders || state.Seats != previous.State.Seats ||
                state.Incident.Phase != previous.State.Incident.Phase ||
                state.Slip.Warn != previous.State.Slip.Warn ||
                Frame.Cart.RecoveryCooldown == CartRecovery.CooldownTicks ||
                (state.VoteRemaining > 0) != (previous.State.VoteRemaining > 0) || Frame.TowerChanged(previous);
            var update = full ? ViewWire.Write(Frame, acknowledged) : Wire.Ownership(state, lobby.IsTower);
            foreach (var peer in peers)
            {
                if (peer.Slot == 0) continue;
                if (state.Tick == 0) peer.BeginPlay();
                peer.Queue(update);
                peer.Flush();
            }
        }

        private void BeginStreams()
        {
            Array.Clear(acknowledged, 0, acknowledged.Length);
            long now = clock.ElapsedMilliseconds;
            for (int i = 1; i < Count; ++i)
            {
                if (lobby.IsTower || localGame != null) inputs[i] = new InputStream(now);
                // Zero is a valid first sequence. v4 reserves -1 for no
                // receipt so delayed first movement stays predicted.
                if (lobby.IsTower) acknowledged[i] = -1;
            }
        }

        public bool Open(long roundId)
        {
            Pump();
            if (localGame != null || !ReadyToOpen || roundId <= 0) return false;
            lastRound = roundId;
            BeginStreams();
            Bridge = new HostBridge(lobby.Open(roundId));
            Publish(Bridge.Simulation.Current);
            return true;
        }

        internal void ToggleReady()
        {
            if (lobby.Started) return;
            hostReady = !hostReady;
            roomChanged = true;
            Pump();
        }

        internal bool Open()
        {
            Pump();
            if (localGame == null || !ReadyToOpen) return false;
            var sim = lobby.Open(localGame, CampaignStage, CampaignStage > 1 ? CampaignCarry : null);
            if (sim == null) return false;
            sim.SetChaosFriendlyFire(ChaosFriendlyFire);
            lastRound = localGame.Simulation.Current.RoundId;
            BeginStreams();
            Bridge = new HostBridge(localGame);
            Publish(Bridge.Simulation.Current);
            return true;
        }

        internal bool Rematch()
        {
            if (localGame == null || !localGame.Rematch()) return false;
            Bridge = null;
            Frame = null;
            lobby.CloseDoor();
            Array.Clear(inputs, 0, inputs.Length);
            // Stay in the same room. Compact gaps in old slot order only
            // now that the previous round and its inputs are retired.
            int next = 1;
            for (int slot = 1; slot < 4; ++slot)
                foreach (var peer in peers)
                    if (peer.Slot == slot) { peer.Slot = next++; peer.Ready = false; }
            hostReady = roomChanged = true;
            Pump();
            return true;
        }

        public Snapshot Tick(PlayerIntent? local = null)
        {
            if (Bridge == null) throw new InvalidOperationException("The door is closed.");
            Pump();
            if (Bridge.Simulation.Current.Finished) return Bridge.Simulation.Current;
            for (int i = 1; i < inputs.Length; ++i)
                if (inputs[i] != null)
                {
                    inputs[i].OnHostTick();
                    inputs[i].Apply(Bridge, i, ref acknowledged[i]);
                }
            if (local.HasValue) Bridge.Submit(0, local.Value.Sequence, local.Value);
            var state = Bridge.Tick(inputs);
            Publish(state);
            return state;
        }

        public void Dispose()
        {
            if (closed) return;
            closed = true;
            listener.Close();
            if (Bridge != null && !Bridge.Simulation.Current.Finished)
            {
                Bridge.Disconnect(0);
                Publish(Bridge.Tick());
            }
            foreach (var peer in peers) peer.Leave();
            peers.Clear();
        }
    }
}
