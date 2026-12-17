using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static partial class SessionCase
    {
        private static void Expect(Socket observer, Action pump, byte[] expected)
        {
            Until(() => observer.Available >= expected.Length, pump, "wire bytes");
            var bytes = new byte[observer.Available];
            observer.ReceiveTimeout = 1000;
            int n = 0;
            while (n < bytes.Length)
            {
                int count = observer.Receive(bytes, n, bytes.Length - n, SocketFlags.None);
                if (count == 0) throw new Exception("socket closed during frame");
                n += count;
            }
            Check.Eq(BitConverter.ToString(expected), BitConverter.ToString(bytes), "exact allowed lobby payload");
        }

        private static byte[] Greeting()
        {
            using (var hash = SHA256.Create())
            {
                var bytes = File.ReadAllBytes("../../Rules/Content/shifts.csv");
                var digest = BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "");
                return Encoding.ASCII.GetBytes("\u0045\u0001\u00030.2" + digest);
            }
        }

        private static void LobbyTrafficContainsNoRoundData()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            byte[] hello = Greeting();
            var room = new byte[] { 4, 2, 1, 2, 1 };
            var ready = new byte[] { 2, 3, 1 };
            try
            {
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                using (var guest = LanClient.Connect(new Session(Csv), IPAddress.Loopback, port))
                {
                    Until(listener.Pending, guest.Pump, "guest socket");
                    using (var observer = listener.AcceptSocket())
                    {
                        Expect(observer, guest.Pump, hello);
                        observer.Send(room);
                        Until(() => guest.Joined, guest.Pump, "room state");
                        Check.Eq(false, guest.Send(new PlayerIntent(1, 1, 0)), "no controls before open");
                        guest.SetReady(true);
                        Expect(observer, guest.Pump, ready);
                    }
                }
            }
            finally { listener.Stop(); }
            using (var host = Listen())
            using (var wire = new TcpClient())
            {
                wire.Connect(IPAddress.Loopback, host.Port);
                wire.Client.Send(hello);
                Expect(wire.Client, host.Pump, room);
                wire.Client.Send(ready);
                Expect(wire.Client, host.Pump, new byte[] { 4, 2, 1, 2, 3 });
                Check.Eq(null, host.Bridge);
                Console.WriteLine("Pre-open capture: client 70-byte revision/digest, 3-byte ready; host two 5-byte room updates");
            }
        }

        private static void SlowHelloReceivesRoomBeforeAnyHeartbeat()
        {
            using (var host = Listen())
            using (var wire = new TcpClient())
            {
                wire.Connect(IPAddress.Loopback, host.Port);
                var hello = Greeting();
                wire.Client.Send(hello, 0, 7, SocketFlags.None);
                var elapsed = Stopwatch.StartNew();
                Until(() => elapsed.ElapsedMilliseconds > 550, host.Pump, "delayed partial handshake");
                Check.Eq(1, host.Count, "partial hello cannot reserve a slot");
                wire.Client.Send(hello, 7, hello.Length - 7, SocketFlags.None);
                Expect(wire.Client, host.Pump, new byte[] { 4, 2, 1, 2, 1 });
            }
        }

        private static void OpeningSuppliesTheOfficeWithoutTheDrawTicket()
        {
            foreach (byte version in new byte[] { 1, 2 })
            using (var host = Listen())
            using (var obsolete = new TcpClient())
            {
                obsolete.Connect(IPAddress.Loopback, host.Port);
                var previous = Greeting();
                previous[2] = version;
                obsolete.Client.Send(previous);
                Expect(obsolete.Client, host.Pump, new byte[] { 2, 4, 1 });
                Check.Eq(1, host.Count, "old protocol cannot enter a newer room");
            }
            using (var host = Listen())
            using (var wire = new TcpClient())
            {
                RawJoin(host, wire);
                var stream = wire.GetStream();
                stream.ReadTimeout = 1000;
                var room = new BinaryReader(stream).ReadBytes(5);
                Check.Eq(5, room.Length, "ready room");
                Check.Eq(true, host.Open(118));
                using (var r = new BinaryReader(stream))
                {
                    int prefix = r.ReadByte();
                    int size = prefix == 254 ? r.ReadUInt16() : prefix;
                    Check.Eq(true, size > 200 && size <= 2048,
                        "opening must contain room bodies beyond the ownership-only update, bytes " + size);
                    byte[] data = r.ReadBytes(size);
                    Check.Eq(size, data.Length);
                    string view = Encoding.ASCII.GetString(data);
                    foreach (var key in new[] { "M1", "M2", "T1", "T2", "W1", "W2", "0.2|" })
                        Check.Eq(false, view.Contains(key), "opening cannot include " + key);
                    Console.WriteLine("Opening view {0} bytes, no key or draw ticket", size);
                }
            }
        }

        private static void AnUnreadyLobbyRejectsAnUnsolicitedOwnershipFrame()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                using (var guest = LanClient.Connect(new Session(Csv), IPAddress.Loopback,
                    ((IPEndPoint)listener.LocalEndpoint).Port))
                {
                    Until(listener.Pending, guest.Pump, "guest socket");
                    using (var observer = listener.AcceptSocket())
                    {
                        Expect(observer, guest.Pump, Greeting());
                        observer.Send(new byte[] { 4, 2, 1, 2, 1 });
                        Until(() => guest.Joined, guest.Pump, "assigned slot");
                        var hands = new byte[19];
                        hands[0] = 18;
                        hands[1] = 7;
                        hands[2] = 10;
                        hands[14] = 3;
                        observer.Send(hands);
                        Until(() => guest.Closed || guest.Latest != null, guest.Pump, "unexpected opening");
                        Check.Eq(null, guest.Latest, "no ownership data in unready lobby");
                        Check.Eq(true, guest.Closed);
                    }
                }
            }
            finally { listener.Stop(); }
        }

        private static void RawJoin(LanHost host, TcpClient wire)
        {
            wire.NoDelay = true;
            wire.Connect(IPAddress.Loopback, host.Port);
            wire.Client.Send(Greeting());
            wire.Client.Send(new byte[] { 2, 3, 1 });
            Until(() => host.Count == 2 && host.ReadyToOpen, host.Pump, "raw join");
        }

        // Independently write controls to bypass all client-side checks.
        private static byte[] Walk(long id, int seq, double forward, byte buttons = 0)
        {
            var data = new byte[47];
            data[0] = 46;
            data[1] = 6;
            BitConverter.GetBytes(id).CopyTo(data, 2);
            BitConverter.GetBytes(seq).CopyTo(data, 10);
            BitConverter.GetBytes(forward).CopyTo(data, 14);
            data[46] = buttons;
            return data;
        }

        private static void RawStaleAndDuplicatePacketsCannotSteerTheHost()
        {
            using (var host = Listen())
            using (var wire = new TcpClient())
            {
                RawJoin(host, wire);
                Check.Eq(true, host.Open(318));
                wire.Client.Send(Walk(317, 200, -1));
                wire.Client.Send(Walk(318, 4, 1));
                Until(() => host.Bridge.Pending(1) >= 1, host.Pump, "first valid step");
                host.Tick();
                Route.Near(13.91, host.Bridge.Simulation.Player(1).Position.Y, "first step");
                wire.Client.Send(Walk(318, 4, -1));
                wire.Client.Send(Walk(318, 3, -1));
                wire.Client.Send(Walk(318, 5, 1));
                Until(() => host.Bridge.Pending(1) >= 1, host.Pump, "second valid step");
                Check.Eq(1, host.Bridge.Pending(1), "stale and duplicate controls discarded");
                host.Tick();
                host.Tick();
                Route.Near(14, host.Bridge.Simulation.Player(0).Position.Y, "guest cannot move host");
                Route.Near(13.82, host.Bridge.Simulation.Player(1).Position.Y, "two steps total");
            }
        }

        private static void LateInputCannotSteerTheNextShift()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 8));
            using (var host = new LanHost(new Session(Csv), IPAddress.Loopback, 0, local))
            using (var wire = new TcpClient())
            {
                RawJoin(host, wire);
                Check.Eq(true, host.Open());
                long first = host.Frame.State.RoundId;
                var sink = new byte[32768];
                var stream = wire.GetStream();
                for (int step = 0; step < 7250; ++step)
                {
                    if (step % 100 == 0) stream.Write(new byte[] { 1, 5 }, 0, 2);
                    host.Tick();
                    while (wire.Available > 0) Check.Eq(true, stream.Read(sink, 0, sink.Length) > 0);
                }
                Check.Eq(RoundEnd.Timeout, host.Frame.State.Reason);
                Check.Eq(true, host.Rematch());
                stream.Write(Walk(first, 7251, -1), 0, 47);
                stream.Write(new byte[] { 2, 3, 1 }, 0, 3);
                Until(() => host.Count == 2 && host.ReadyToOpen, host.Pump, "rematch ready");
                Check.Eq(true, host.Open());
                long next = host.Frame.State.RoundId;
                Check.Eq(first + 1, next);
                var start = local.Simulation.Player(1);
                // Both controls travel down the same socket after reopening. The
                // old, high sequence must not steal the new round's first sample.
                stream.Write(Walk(first, 7252, -1, 64), 0, 47);
                stream.Write(Walk(next, 1, 1), 0, 47);
                Until(() => local.Simulation.Player(1).Position.DistanceTo(start.Position) > .001,
                    () => host.Tick(), "fresh step after late input", 1000);
                var expected = start.Position + PlanPoint.Forward(start.Yaw) * .09;
                for (int i = 0; i < 4; ++i)
                {
                    var player = local.Simulation.Player(1);
                    Route.Near(0, expected.DistanceTo(player.Position), "only one fresh step");
                    Check.Eq(0, player.RecoveryTicks, "stale R must not charge");
                    Check.Eq(2, host.Count);
                    host.Tick();
                }
                Console.WriteLine("Live v3 rematch {0}->{1}: two late inputs ignored, new sequence 1 moved 0.09 m", first, next);
            }
        }

        private static void AdvertisedRosterMustMatchTheHostsDraw()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Candidate, Next), 8));
            foreach (var other in new[] { new Session(Csv, Next), new Session(Candidate, "0.2-test2"),
                new Session(Candidate.Replace("\n", "\r\n"), Next) })
            {
                LanRoom room = null;
                bool refused = false;
                try { room = LanRoom.Host(other, local, IPAddress.Loopback, 0); }
                catch (FormatException) { refused = true; }
                finally { if (room != null) room.Dispose(); }
                Check.Eq(true, refused, "a mismatched deck should fail before listening");
                Check.Eq(null, local.Shift);
            }
            using (var valid = LanRoom.Host(new Session(Candidate, Next), local, IPAddress.Loopback, 0))
            {
                Check.Eq(true, valid.Open());
                Check.Eq("W3", local.Shift.Key, "refusals must not spend any draws");
                Check.Eq("E", valid.Frame.Riders[1].Id);
            }
            Console.WriteLine("Host binds revision and exact CSV before listening, W3 still first");
        }

        private static void InvalidTrafficCannotReserveAHold()
        {
            foreach (var ip in new[] { "0.0.0.0", "224.0.0.1", "192.0.2.1", "172.32.0.1", "::1" })
                Check.Eq(false, TcpPeer.Allowed(IPAddress.Parse(ip)), "address gate " + ip);
            foreach (var ip in new[] { "127.0.0.1", "192.168.1.1", "10.0.3.2", "172.31.0.1" })
                Check.Eq(true, TcpPeer.Allowed(IPAddress.Parse(ip)), "address gate " + ip);
            foreach (var bad in new[] {
                new byte[] { 0 }, new byte[] { 255 }, new byte[] { 1, 200 }, new byte[] { 1, 6 },
                new byte[] { 2, 3, 255 }, new byte[] { 4, 2, 1, 2, 1 }, new byte[] { 1, 7 },
                Walk(201, 0, double.NaN), Walk(201, 0, 1.01), Walk(201, 0, 1, 3)
            })
            using (var host = Listen())
            using (var wire = new TcpClient())
            {
                RawJoin(host, wire);
                Check.Eq(true, host.Open(201));
                wire.Client.Send(bad);
                Until(() => host.Count == 1, host.Pump, "drop bad message");
                Check.Eq(0, host.Tick().Holders.Count);
                Route.Near(14, host.Bridge.Simulation.Player(1).Position.Y);
            }
            using (var host = Listen())
            using (var wire = new TcpClient())
            {
                RawJoin(host, wire);
                wire.Client.Send(Walk(201, 0, 1));
                Until(() => host.Count == 1, host.Pump, "controls cannot queue before door");
                Check.Eq(null, host.Bridge);
            }
            using (var host = Listen())
            using (var wire = new TcpClient())
            {
                RawJoin(host, wire);
                host.Open(201);
                for (int i = 0; i < 50; ++i) wire.Client.Send(Walk(201, i, 1));
                Until(() => host.Count == 1, host.Pump, "bounded backlog");
                Check.Eq(0, host.Bridge.Pending(1), "departure drops pending controls");
                Route.Near(14, host.Bridge.Simulation.Player(1).Position.Y);
            }
        }

        private static void StalledConnectionsTimeOutWithoutFreezingTheActiveGame()
        {
            using (var host = Listen())
            using (var stalled = new TcpClient())
            {
                RawJoin(host, stalled);
                using (var guest = Connect(host))
                using (var idleHost = Listen())
                using (var idleGuest = Connect(idleHost))
                {
                    Action pump = () => { guest.Pump(); host.Pump(); idleGuest.Pump(); };
                    Until(() => guest.Joined, pump, "active guest");
                    guest.SetReady(true);
                    Until(() => host.ReadyToOpen, pump, "waiting for everybody");
                    host.Open(13);
                    stalled.Client.Send(new byte[] { 46, 6, 13 });
                    var watch = Stopwatch.StartNew();
                    int steps = 0;
                    Until(() => host.Count == 2 && idleGuest.Closed, () =>
                    {
                        pump();
                        if (watch.ElapsedMilliseconds >= steps * 20) { host.Tick(); ++steps; }
                    }, "idle peer and silent server timeouts", 5500);
                    var state = host.Tick();
                    Until(() => guest.Latest.Tick == state.Tick, pump, "active connection after timeout");
                    Check.Eq(true, steps >= 100, "silent peer must not stop simulation");
                    Check.Eq(5, guest.Latest.ConnectedMask, "late slots are not renumbered during play");
                    Check.Eq(1250, state.ExtraTicks, "one departure from three players");
                    Check.Eq(true, guest.Joined, "a healthy peer survives the idle timeout");
                    Console.WriteLine("Timeout: {0} ms, {1} steps, slots 0 + 2 remain, both silent ends closed",
                        watch.ElapsedMilliseconds, steps);
                }
            }
        }
    }
}
