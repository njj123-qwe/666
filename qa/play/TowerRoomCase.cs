using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class TowerRoomCase
    {
        private static readonly string Csv = File.ReadAllText("../../Rules/Content/shifts.csv");

        public static void Run()
        {
            ActualReleasesSurviveTheDoorCut();
            FirstLiftAndSlideSurviveAnInputBurst();
            OnlyRealButtonUpsRearmTheNextGesture();
            ReleaseAndNewFInOneBurstAfterArrival();
            DelayedReleaseCannotStrandACart();
            GuestSeesTheSameDoorsAndRefusals();
            RideCutsDiscardPendingMotionAndQueuedPresses();
            LatePoseCannotDriveTheNextFloor();
            MixedPosesStayOnTheirOwnFloor();
            Check.Eq(RunTwo(false), RunTwo(true), "same delivery list with 100 ms RTT");
            FourPlayersSplitDepartAndRematch(false);
            FourPlayersSplitDepartAndRematch(true);
        }

        // Actual TCP bytes in both directions. Two outbound and three
        // inbound 20 ms steps make a 100 ms RTT. A short FIFO stall on
        // every 53rd step groups consecutive controls just like a retry.
        private sealed class DelayPipe : IDisposable
        {
            private sealed class Direction
            {
                private readonly Queue<KeyValuePair<int, byte[]>> queue = new Queue<KeyValuePair<int, byte[]>>();
                internal int Stalls;
                internal void Forward(TcpClient from, TcpClient to, int now, int delay)
                {
                    if (from.Available > 0)
                    {
                        byte[] data = new byte[from.Available];
                        int n = from.GetStream().Read(data, 0, data.Length);
                        if (n <= 0) throw new Exception("unexpected close in loopback pipe");
                        Array.Resize(ref data, n);
                        if (now % 53 == 0) { delay += 3; ++Stalls; }
                        queue.Enqueue(new KeyValuePair<int, byte[]>(now + delay, data));
                    }
                    while (queue.Count > 0 && queue.Peek().Key <= now)
                    {
                        var data = queue.Dequeue().Value;
                        to.GetStream().Write(data, 0, data.Length);
                    }
                }
            }

            private readonly Direction outbound = new Direction(), inbound = new Direction();
            private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly TcpClient server;
            private TcpClient client;
            internal int Port { get { return ((IPEndPoint)listener.LocalEndpoint).Port; } }
            internal int Stalls { get { return outbound.Stalls + inbound.Stalls; } }

            internal DelayPipe(int hostPort)
            {
                server = new TcpClient();
                server.NoDelay = true;
                server.Connect(IPAddress.Loopback, hostPort);
                listener.Start();
            }

            internal void Pump(int now)
            {
                if (client == null)
                {
                    if (!listener.Pending()) return;
                    client = listener.AcceptTcpClient();
                    client.NoDelay = true;
                }
                outbound.Forward(client, server, now, 2);
                inbound.Forward(server, client, now, 3);
            }

            internal void Inject(byte[] packet) { server.GetStream().Write(packet, 0, packet.Length); }

            public void Dispose()
            {
                if (client != null) client.Close();
                server.Close();
                listener.Stop();
            }
        }

        private sealed class Team : IDisposable
        {
            internal readonly LanRoom[] Player;
            internal LanRoom Host { get { return Player[0]; } }
            internal Snapshot State { get { return Host.Frame.State; } }
            private readonly DelayPipe[] pipes;
            private int clock, retiredStalls;
            internal int Stalls { get { return retiredStalls + pipes.Sum(p => p == null ? 0 : p.Stalls); } }

            internal Team(int count, bool lag)
            {
                var content = Session.ForTower(Csv);
                var local = new LocalSession(Deck.ForTower(Roster.Parse(Csv), 8428));
                Player = new LanRoom[count];
                pipes = new DelayPipe[count];
                try
                {
                    Player[0] = LanRoom.Host(content, local, IPAddress.Loopback, 0);
                    for (int i = 1; i < count; ++i)
                    {
                        if (lag) pipes[i] = new DelayPipe(Host.Port);
                        int port = lag ? pipes[i].Port : Host.Port;
                        Player[i] = LanRoom.Join(content, IPAddress.Loopback, port);
                        Wait(() => Player[i].Joined);
                        Check.Eq(i, Player[i].Slot);
                        Check.Eq(null, Player[i].Frame);
                        Check.Eq(null, local.Shift);
                    }
                    Open();
                }
                catch { Dispose(); throw; }
            }

            private void Pump()
            {
                for (int i = 1; i < Player.Length; ++i)
                    if (Player[i] != null) Player[i].Pump(.02);
                foreach (var pipe in pipes) if (pipe != null) pipe.Pump(clock);
                Host.Pump();
                foreach (var pipe in pipes) if (pipe != null) pipe.Pump(clock);
                for (int i = 1; i < Player.Length; ++i)
                {
                    var p = Player[i];
                    if (p == null) continue;
                    p.Pump();
                    Check.Eq(false, p.Closed, "guest " + i + " disconnected at " + clock + " " + p.Error);
                }
            }

            internal void Wait(Func<bool> done) { Until(done, () => { ++clock; Pump(); }); }

            internal void Open()
            {
                foreach (var p in Player) if (p != null && !p.IsHost) p.ToggleReady();
                Wait(() => Host.ReadyToOpen);
                Check.Eq(true, Host.Open());
                Wait(() => Player.All(p => p == null || p.Frame != null));
            }

            internal PlayerIntent Input(int i)
            {
                int slot = Player[i].Slot;
                return new PlayerIntent(State.RoundId, slot, State.Tick + 1) { GrabHeld = State.Holders.ContainsKey(slot) };
            }

            internal void Step(params PlayerIntent[] commands)
            {
                var host = Input(0);
                foreach (var input in commands)
                {
                    if (input.Slot == 0) host = input;
                    else Player.Single(p => p != null && p.Slot == input.Slot).Step(input);
                }
                Pump();
                Host.Step(host);
                Pump();
                ++clock;
            }

            internal void Rest(int ticks)
            {
                for (int i = 0; i < ticks; ++i) Step();
            }

            internal void Sync()
            {
                while (!State.Finished && State.Tick % 5 != 0) Step();
                Wait(() => Player.All(p => p == null || p.Frame.State.Tick == State.Tick));
                foreach (var p in Player)
                {
                    if (p == null || p.IsHost) continue;
                    var guest = p.Frame.State;
                    Check.Eq(State.Points, guest.Points);
                    Check.Eq(State.Tick, guest.Tick);
                    Check.Eq(true, State.Delivered.SequenceEqual(guest.Delivered));
                    Check.Eq(State.Incident, guest.Incident);
                    Check.Eq(State.Story, guest.Story);
                    Check.Eq(Host.Frame.Effects.Tower.VisitedMask, p.Frame.Effects.Tower.VisitedMask);
                    Check.Eq(true, p.Frame.Effects.Tower.Feedback.SequenceEqual(Host.Frame.Effects.Tower.Feedback));
                    for (int i = 0; i < Host.Frame.People.Length; ++i) Check.Eq(Host.Frame.People[i], p.Frame.People[i]);
                }
            }

            internal void Walk(int i, double x, double y)
            {
                var goal = new PlanPoint(x, y);
                // A slow or a tray pickup may begin and expire mid-walk. Resolve the last
                // few centimetres from the confirmed host pose after each group of inputs.
                for (int pass = 0; pass < 18; ++pass)
                {
                    var p = Host.Frame.People[Player[i].Slot];
                    var d = goal - p.Position;
                    if (d.Length < .001) return;
                    double stride = State.Holders.ContainsKey(Player[i].Slot) ? .052 : .09;
                    int n = (int)Math.Ceiling(d.Length / stride);
                    double divisor = n * stride + 1e-10;
                    for (int j = 0; j < n; ++j)
                    {
                        var input = Input(i);
                        input.Forward = (d.X * Math.Sin(p.Yaw) - d.Y * Math.Cos(p.Yaw)) / divisor;
                        input.Strafe = (d.X * Math.Cos(p.Yaw) + d.Y * Math.Sin(p.Yaw)) / divisor;
                        Step(input);
                    }
                    if (pipes[i] != null) Rest(10);
                }
                Route.Near(0, goal.DistanceTo(Host.Frame.People[i].Position), "walking to " + goal);
            }

            internal void Face(int i, double yaw)
            {
                var input = Input(i);
                input.YawDelta = Route.Angle(yaw - Host.Frame.People[i].Yaw);
                Step(input);
                if (pipes[i] != null) Rest(9);
            }

            internal PlayerIntent Grab(int i, PlanPoint point)
            {
                var p = Host.Frame.People[i];
                var input = Input(i);
                input.GrabHeld = input.GrabPressed = true;
                input.YawDelta = Route.Angle(Route.Look(p.Position, point) - p.Yaw);
                return input;
            }

            internal void Blue(int i)
            {
                Walk(i, 12, 5);
                Walk(i, 16.8, 5);
                Walk(i, 16.8, 1.6);
            }

            internal void Ride(params int[] slots)
            {
                int[] from = slots.Select(i => Host.Frame.People[i].Floor).ToArray();
                var keys = slots.Select(i => { var f = Input(i); f.LiftPressed = true; return f; }).ToArray();
                Step(keys);
                Rest(8);
                foreach (int i in slots) Check.Eq(true, Host.Frame.People[i].RideTicks > 0);
                Step(slots.Select(Input).ToArray());
                Rest(35);
                Sync();
                for (int j = 0; j < slots.Length; ++j)
                {
                    int i = slots[j];
                    Check.Eq((from[j] + 1) % 4, Host.Frame.People[i].Floor);
                    Check.Eq(0, Host.Frame.People[i].RideTicks);
                    Check.Eq(Host.Frame.People[i], Player[i].View.People[i]);
                }
            }

            internal void Drop(int i)
            {
                if (pipes[i] != null)
                {
                    // Closing the relay first loses the goodbye packet.
                    retiredStalls += pipes[i].Stalls;
                    pipes[i].Dispose();
                    pipes[i] = null;
                }
                Player[i].Dispose();
                Player[i] = null;
                int expected = Player.Count(p => p != null);
                Wait(() => Host.Count == expected);
                Step();
            }

            internal void RetireOldTraffic()
            {
                var pipe = pipes[1];
                var previous = new PlayerIntent(State.RoundId, 1, 9001)
                    { LiftPressed = true, SlidePressed = true, Forward = -1, YawDelta = .8 };
                var bytes = Wire.Controls(previous, true, State.Tick);
                Check.Eq(true, Player[1].Rematch());
                Check.Eq(true, Host.Rematch());
                Wait(() => !Player[1].WaitingForHost);
                // Deliberately write beneath the normal client's round guard.
                pipe.Inject(bytes);
                Open();
                var start = Host.Frame.People[1];
                pipe.Inject(bytes);
                var fresh = Input(1);
                fresh.Forward = 1;
                var command = Wire.Controls(fresh, true, 0);
                pipe.Inject(command);
                pipe.Inject(command);
                Rest(8);
                Sync();
                Route.Near(.09, start.Position.DistanceTo(Host.Frame.People[1].Position));
                Check.Eq(start.Yaw, Host.Frame.People[1].Yaw);
                Check.Eq("", Host.Frame.People[1].LiftReason);
                Check.Eq("", State.Incident.Hazard);
            }

            public void Dispose()
            {
                for (int i = Player.Length - 1; i >= 0; --i) if (Player[i] != null) Player[i].Dispose();
                foreach (var pipe in pipes) if (pipe != null) pipe.Dispose();
            }
        }

        private static void GuestCatchesAndStamps(Team team)
        {
            team.Walk(0, 12, 12);
            team.Step(team.Grab(0, team.Host.Frame.Riders[0].Position));
            string id = team.Host.Frame.Riders[0].Id;
            Check.Eq(id, team.State.Holders[0]);
            team.Face(0, 0);
            team.Walk(1, 12, 8);
            team.Face(1, Math.PI);
            team.Rest(25);
            var shot = team.Input(0);
            shot.SlidePressed = true;
            shot.GrabReleased = true;
            shot.GrabHeld = false;
            team.Step(shot);
            int sent = team.State.Tick;
            Check.Eq(true, team.Host.Frame.Riders[0].Rolling);
            team.Rest(3);
            // The receiver faces the incoming flight. No ID or location
            // travels with this command. Only the host can award the catch.
            var catchIt = team.Input(1);
            catchIt.GrabHeld = catchIt.GrabPressed = true;
            team.Step(catchIt);
            team.Rest(10);
            Check.Eq(id, team.State.Holders[1], "the receiver actually got the moving chair");
            team.Sync();
            var feedback = team.Player[1].Frame.Effects.Tower.Feedback.Single(e => e.Kind == ToyCue.Catch);
            Check.Eq(sent, feedback.SlideTick);
            Check.Eq(0, feedback.Sender);
            Check.Eq(1, feedback.Catcher);
            Check.Eq(true, team.Player[1].Frame.State.Story.Contains("接住"));
            team.Face(1, 0);
            team.Walk(1, 12, 3.15);
            team.Rest(75);
            team.Sync();
            Check.Eq(id, team.State.Delivered.Single());
            Check.Eq(100, team.State.Points);
        }

        // Seed 6318 has three west-side desks with a straight service aisle.
        // Use the ordinary door draw, public input, and the same blue lift
        // players use. The guest remains on 16F to cancel from another floor.
        private static void WestDesk(Team team, int number, double x)
        {
            var frame = team.Host.Frame;
            int floor = frame.People[0].Floor;
            Check.Eq(number, frame.Effects.Tower.Number(floor));
            team.Walk(0, frame.People[0].Position.X, 5);
            team.Walk(0, 9.3, 5);
            team.Walk(0, 9.3, 2);
            if (number == 8)
            {
                team.Walk(0, x, 2);
                team.Walk(0, x, 4.6);
            }
            else team.Walk(0, x + 1.4, 2);
            var rider = frame.Riders[floor];
            team.Step(team.Grab(0, rider.Position));
            Check.Eq(rider.Id, team.State.Holders[0]);
            if (number == 8) team.Walk(0, x, 2);
            team.Face(0, -Math.PI / 2);
            team.Walk(0, 9.3, 2);
            team.Face(0, 0);
            team.Rest(30);
            team.Walk(0, 9.3, 5);
            team.Walk(0, 12, 5);
            team.Walk(0, 12, 3.15);
            team.Rest(75);
            Check.Eq(true, team.State.Delivered.Contains(rider.Id), "delivery at " + number + "F");
        }

        private static void Vote(Team team)
        {
            for (int i = 0; i < 50; ++i)
            {
                var input = team.Input(0);
                input.UseHeld = true;
                team.Step(input);
            }
            Check.Eq(150, team.State.VoteRemaining);
        }

        private static string RunTwo(bool lag)
        {
            using (var team = new Team(2, lag))
            {
                GuestCatchesAndStamps(team);
                team.Blue(0);
                team.Blue(1);
                team.Ride(0, 1);
                WestDesk(team, 16, 2);
                team.Blue(0);
                team.Ride(0);
                WestDesk(team, 8, -6);
                team.Blue(0);
                team.Ride(0);
                WestDesk(team, 3, 5);
                Check.Eq(4, team.State.Delivered.Count);
                Check.Eq(1, team.Host.Frame.People[1].Floor);
                Check.Eq(3, team.Host.Frame.People[0].Floor);
                Vote(team);
                team.Wait(() => team.Player[1].CanCancel);
                var cancel = team.Input(1);
                cancel.Cancel = true;
                team.Step(cancel);
                team.Rest(10);
                Check.Eq(0, team.State.VoteRemaining);
                Check.Eq(true, team.State.CooldownRemaining > 0);
                team.Rest(team.State.CooldownRemaining);
                Vote(team);
                team.Rest(150);
                team.Sync();
                Check.Eq(RoundEnd.ClockOut, team.State.Reason);
                Check.Eq(400, team.State.Points);
                Check.Eq(true, team.Host.Summary.Recordable);
                Check.Eq(false, team.Player[1].Summary.Recordable);
                Check.Eq(team.Host.Summary.Story, team.Player[1].Summary.Story);
                Check.Eq(true, team.Player[1].Summary.Story.Contains("接住"));
                if (lag) Check.Eq(true, team.Stalls > 10);
                string list = string.Join(",", team.State.Delivered);
                Console.WriteLine("2p real TCP RTT={0}ms FIFO stalls={1} confirmed tick={2} points={3} list={4} catch and remote Q",
                    lag ? 100 : 0, team.Stalls, team.State.Tick, team.State.Points, list);
                if (lag) team.RetireOldTraffic();
                return list;
            }
        }

        private static void FourPlayersSplitDepartAndRematch(bool lag)
        {
            using (var team = new Team(4, lag))
            {
                team.Walk(1, 12, 12);
                team.Walk(2, 12, 12);
                var near = team.Host.Frame.Riders[0];
                team.Step(team.Grab(2, near.Position), team.Grab(1, near.Position));
                if (lag) team.Rest(8);
                Check.Eq(near.Id, team.State.Holders[1], "slot 1 beats an earlier slot 2 packet");
                var shot = team.Input(1);
                shot.SlidePressed = true;
                shot.GrabHeld = false;
                shot.GrabReleased = true;
                team.Step(shot);
                for (int i = 0; i < 8 && !team.Host.Frame.Riders[0].Rolling; ++i) team.Step();
                Check.Eq(true, team.Host.Frame.Riders[0].Rolling);
                Check.Eq(1, team.Host.Frame.Effects.ChairActions.Single().Sender);
                team.Sync();
                for (int i = 0; i < 4; ++i) team.Blue(i);
                team.Ride(1, 2, 3);
                team.Ride(2, 3);
                team.Ride(3);
                for (int i = 0; i < 4; ++i)
                {
                    Check.Eq(i, team.Host.Frame.People[i].Floor);
                    Check.Eq(15, team.Player[i].Frame.Effects.Tower.VisitedMask);
                }
                team.Drop(2);
                Check.Eq(750, team.State.ExtraTicks);
                Check.Eq(true, team.Host.DepartureNotice.Contains(lag ? "掉线" : "离开"));
                Check.Eq(false, team.State.Connected.Contains(2));
                Check.Eq(3, team.Player[3].Slot);
                team.Ride(1, 3);
                team.Ride(1);
                team.Ride(1);
                Check.Eq(true, team.State.Connected.All(i => team.Host.Frame.People[i].Floor == 0));
                team.Rest(team.State.Remaining);
                team.Sync();
                Check.Eq(RoundEnd.Timeout, team.State.Reason);
                Check.Eq(6000, team.State.Tick);
                Check.Eq(false, team.Host.Summary.Recordable);
                long round = team.State.RoundId;
                int first = team.Host.Frame.Effects.Tower.Number(0);
                Check.Eq(true, team.Player[3].Rematch());
                Check.Eq(null, team.Player[3].View);
                Check.Eq(true, team.Host.Rematch());
                Check.Eq(true, team.Player[1].Rematch());
                team.Wait(() => !team.Player[1].WaitingForHost && !team.Player[3].WaitingForHost);
                Check.Eq(2, team.Player[3].Slot);
                team.Open();
                Check.Eq(round + 1, team.State.RoundId);
                Check.Eq(false, first == team.Host.Frame.Effects.Tower.Number(0));
                var guest = team.Player[3];
                Check.Eq(1, guest.View.Effects.Tower.VisitedMask);
                Check.Eq(null, guest.View.Riders[1].Id);
                Check.Eq(0, guest.View.Effects.Tower.Feedback.Count);
                Check.Eq("", guest.Frame.State.Incident.Hazard);
                Check.Eq(0, guest.Frame.State.Tick);
                Check.Eq(0, guest.Frame.State.ExtraTicks);
                guest.Step(new PlayerIntent(round, 2, 9000) { Forward = 1, LiftPressed = true, SlidePressed = true });
                team.Step();
                Check.Eq(14.0, team.Host.Frame.People[2].Position.Y, "old controls after compaction");
                Console.WriteLine("4p real TCP RTT={0}ms FIFO stalls={1} split 0/1/2/3 > {2} +750 > 0/0/0 > confirmed timeout 6000 > clean rematch",
                    lag ? 100 : 0, team.Stalls, lag ? "disconnect" : "leave");
            }
        }

        private static void LatePoseCannotDriveTheNextFloor()
        {
            var walk = new TowerWalk(2);
            walk.Blue(1);
            walk.Sim.Tick(new[] { walk.Press(1) });
            walk.Wait(33);
            Check.Eq(1, walk.Sim.Player(1).RideTicks);
            var stream = new InputStream();
            var streams = new[] { null, stream };
            var bridge = new HostBridge(walk.Sim);
            int ack = -1;
            var latest = walk.State.Tick;
            int seq = latest + 1;
            // A movement is still queued as the last door frame opens.
            stream.Accept(walk.Input(1), bridge);
            stream.Accept(new PlayerIntent(walk.State.RoundId, 1, ++seq)
                { ViewTick = latest, Forward = 1, YawDelta = .7 }, bridge);
            stream.Apply(bridge, 1, ref ack);
            bridge.Tick(streams);
            Check.Eq(0, walk.Sim.Player(1).RideTicks);
            var arrived = walk.Sim.Player(1);
            // Two more packets from the closing doors arrive late, including
            // a complete key-up/key-down. No action may spill onto 08F.
            stream.Accept(new PlayerIntent(walk.State.RoundId, 1, ++seq)
                { ViewTick = latest, YawDelta = 1 }, bridge);
            stream.Accept(new PlayerIntent(walk.State.RoundId, 1, ++seq)
                { ViewTick = latest, LiftPressed = true, Forward = 1 }, bridge);
            for (int i = 0; i < 5; ++i)
            {
                stream.Apply(bridge, 1, ref ack);
                bridge.Tick(streams);
                Check.Eq(0, walk.Sim.Player(1).RideTicks, "late F from the other side of a lift");
                Check.Eq(arrived.Yaw, walk.Sim.Player(1).Yaw);
                Check.Eq(arrived.Position, walk.Sim.Player(1).Position);
            }
            stream.Accept(new PlayerIntent(walk.State.RoundId, 1, ++seq)
                { ViewTick = walk.State.Tick, Forward = 1 }, bridge);
            stream.Apply(bridge, 1, ref ack);
            bridge.Tick(streams);
            Route.Near(.09, arrived.Position.DistanceTo(walk.Sim.Player(1).Position));
        }

        private static void Until(Func<bool> done, Action pump)
        {
            var elapsed = Stopwatch.StartNew();
            while (!done())
            {
                if (elapsed.ElapsedMilliseconds > 2000) throw new Exception("Tower room timeout");
                pump();
            }
        }

        private static void GuestSeesTheSameDoorsAndRefusals()
        {
            var local = new LocalSession(Deck.ForTower(Roster.Parse(Csv), 9));
            var content = Session.ForTower(Csv);
            using (var host = LanRoom.Host(content, local, IPAddress.Loopback, 0))
            using (var guest = LanRoom.Join(content, IPAddress.Loopback, host.Port))
            {
                Action pump = () => { guest.Pump(); host.Pump(); guest.Pump(); };
                Until(() => guest.Joined, pump);
                Check.Eq(null, local.Shift);
                Check.Eq(null, guest.Frame);
                Check.Eq(null, guest.View);
                guest.ToggleReady();
                Until(() => host.ReadyToOpen, pump);
                Check.Eq(true, host.Open());
                Until(() => guest.Frame != null || guest.Closed, pump);
                Check.Eq(false, guest.Closed, "the opening pose was refused");
                Check.Eq(null, guest.Frame.Riders[1].Id);
                Check.Eq(guest.Frame.Riders[1], guest.View.Riders[1], "an unknown person cannot occupy an empty seat");
                long id = host.Frame.State.RoundId;
                var buffered = new ViewBuffer();
                buffered.Add(guest.Frame, 1);
                var first = new PlayerIntent(id, 1, 0) { Forward = 1 };
                buffered.Predict(first);
                for (int i = 1; i <= 3; ++i) host.Step(new PlayerIntent(id, 0, i));
                Until(() => guest.Frame.State.Tick == 3, pump);
                buffered.Add(guest.Frame, 1);
                buffered.Advance(.02, 3);
                Route.Near(.09, buffered.Display.People[1].Position.DistanceTo(guest.Frame.People[1].Position),
                    "the host has not seen sequence zero yet");
                first.LiftPressed = true;
                guest.Step(first);
                host.Step(new PlayerIntent(id, 0, 4));
                Check.Eq(true, host.Frame.People[1].LiftReason.Length > 0);
                Until(() => guest.Frame.State.Tick == 4, pump);
                Check.Eq(host.Frame.People[1].LiftReason, guest.View.People[1].LiftReason);
                buffered.Clear();
                buffered.Add(guest.Frame, 1);
                buffered.Predict(first);
                buffered.Advance(.02, 4);
                Check.Eq(guest.Frame.People[1], buffered.Display.People[1],
                    "an acknowledged command cannot be predicted on a refreshed view");
                host.Dispose();
                Until(() => guest.Closed, pump);
                Check.Eq(null, guest.Summary);
            }
        }

        private static RoomFrame Add(ViewBuffer buffer, TowerWalk walk, int slot)
        {
            var packet = ViewWire.Write(new RoomFrame(walk.Sim), new int[4]);
            var pose = ViewWire.Read(packet.Skip(3).ToArray(), null);
            Check.Eq(true, pose != null, "view " + walk.State.Tick);
            buffer.Add(pose, slot);
            buffer.Advance(.02, walk.State.Tick);
            return pose;
        }

        private static void RideCutsDiscardPendingMotionAndQueuedPresses()
        {
            var walk = new TowerWalk(2);
            var buffer = new ViewBuffer();
            walk.Blue(1);
            Add(buffer, walk, 1);
            var stale = walk.Input(1);
            stale.Forward = 1;
            stale.YawDelta = .8;
            buffer.Predict(stale);
            walk.Sim.Tick(new[] { walk.Press(1) });
            for (int i = 0; i < 35; ++i)
            {
                if (i != 0) walk.Wait(1);
                var pose = Add(buffer, walk, 1);
                if (i != 34) buffer.Predict(new PlayerIntent(walk.State.RoundId, 1, stale.Sequence + 1 + i)
                    { Forward = 1, YawDelta = 1.2, PitchDelta = .5 });
                buffer.Advance(.02, walk.State.Tick);
                Check.Eq(pose.People[1], buffer.Display.People[1], "stale lift prediction step " + i);
            }
            var fresh = walk.Input(1);
            fresh.Forward = 1;
            buffer.Predict(fresh);
            buffer.Predict(fresh);
            buffer.Advance(.02, walk.State.Tick);
            Route.Near(.09, walk.Sim.Player(1).Position.DistanceTo(buffer.Display.People[1].Position),
                "new motion predicted once after arrival");
        }

        private static void MixedPosesStayOnTheirOwnFloor()
        {
            var walk = new TowerWalk(2);
            var buffer = new ViewBuffer();
            walk.Blue(0);
            walk.Sim.Tick(new[] { walk.Press() });
            walk.Wait(20);
            Add(buffer, walk, 1);
            walk.Wait(3);
            Add(buffer, walk, 1);
            walk.Wait(1);
            var pose = Add(buffer, walk, 1);
            Check.Eq(pose.People[0], buffer.Display.People[0], "no sliding a teammate between floors");
            Check.Eq(pose.Riders[1], buffer.Display.Riders[1], "new rider must appear at their actual desk");
            walk.Wait(10);
            walk.Walk(16.8, 5);
            walk.Walk(9, 5);
            walk.Walk(9, 2);
            walk.Walk(-6, 2);
            var local = new ViewBuffer();
            pose = Add(local, walk, 0);
            var move = walk.Input();
            move.Forward = 1;
            local.Predict(move);
            local.Advance(.02, walk.State.Tick);
            Route.Near(.09, pose.People[0].Position.DistanceTo(local.Display.People[0].Position),
                "walk prediction must use the parcel hall outside classic bounds");
        }

        private static void FirstLiftAndSlideSurviveAnInputBurst()
        {
            var walk = new TowerWalk(2);
            walk.Blue(1);
            var bridge = new HostBridge(walk.Sim);
            var first = walk.Press(1);
            Check.Eq(true, bridge.Submit(1, first.Sequence, first));
            Check.Eq(true, bridge.Submit(1, first.Sequence + 1,
                new PlayerIntent(first.RoundId, 1, first.Sequence + 1) { YawDelta = .6 }));
            bridge.Tick();
            Check.Eq(34, walk.Sim.Player(1).RideTicks, "F must survive a later turn");
            for (int i = 0; i < 34; ++i) bridge.Tick();
            Check.Eq(1, walk.Sim.Player(1).Floor);
            Check.Eq(Math.PI, walk.Sim.Player(1).Yaw);
            walk.Walk(12, 12);
            walk.Grab(0);
            bridge = new HostBridge(walk.Sim);
            var slide = walk.Input();
            slide.SlidePressed = true;
            Check.Eq(true, bridge.Submit(0, slide.Sequence, slide));
            Check.Eq(true, bridge.Submit(0, slide.Sequence + 1,
                new PlayerIntent(slide.RoundId, 0, slide.Sequence + 1) { YawDelta = .6 }));
            bridge.Tick();
            Check.Eq(true, walk.Sim.Passenger(0).Rolling);
            Check.Eq(1, walk.Sim.Effects.ChairActions.Count);
        }

        private static void OnlyRealButtonUpsRearmTheNextGesture()
        {
            var walk = new TowerWalk(2);
            walk.Walk(12, 12, 1);
            var bridge = new HostBridge(walk.Sim);
            var stream = new InputStream();
            var streams = new[] { null, stream };
            int seq = walk.State.Tick, ack = -1;
            Action step = () => { stream.Apply(bridge, 1, ref ack); bridge.Tick(streams); };
            long round = walk.State.RoundId;
            for (int i = 0; i < 10; ++i) stream.Accept(new PlayerIntent(round, 1, ++seq), bridge);
            var p = walk.Sim.Player(1);
            stream.Accept(new PlayerIntent(round, 1, ++seq) {
                GrabPressed = true, GrabHeld = true, SlidePressed = true,
                YawDelta = Route.Angle(Route.Look(p.Position, walk.Sim.Passenger(0).Position) - p.Yaw)
            }, bridge);
            step();
            Check.Eq("A", walk.State.Holders[1]);
            Check.Eq(seq, ack);
            for (int i = 0; i < 7; ++i) step();
            stream.Accept(new PlayerIntent(round, 1, ++seq) { GrabHeld = true, SlidePressed = true }, bridge);
            step();
            Check.Eq("A", walk.State.Holders[1], "held right button despite consumed poses and padded gaps");
            stream.Accept(new PlayerIntent(round, 1, ++seq) { GrabHeld = true }, bridge);
            stream.Accept(new PlayerIntent(round, 1, ++seq) { GrabHeld = true, SlidePressed = true }, bridge);
            step();
            Check.Eq(false, walk.Sim.Passenger(0).OnChair);
            step();
            Check.Eq(true, walk.Sim.Passenger(0).Rolling);
            Check.Eq(1, walk.Sim.Effects.ChairActions.Count);
            step();
            Check.Eq(0, walk.Sim.Effects.ChairActions.Count);

            walk = new TowerWalk(2);
            walk.Blue(1);
            bridge = new HostBridge(walk.Sim);
            streams[1] = stream = new InputStream();
            seq = walk.State.Tick;
            stream.Accept(new PlayerIntent(round, 1, ++seq) { LiftPressed = true, GrabHeld = true }, bridge);
            for (int i = 0; i < 36; ++i) step();
            stream.Accept(new PlayerIntent(round, 1, ++seq)
                { LiftPressed = true, ViewTick = walk.State.Tick }, bridge);
            step();
            Check.Eq(1, walk.Sim.Player(1).Floor);
            Check.Eq(0, walk.Sim.Player(1).RideTicks, "a padded gap is not a physical F release");
            stream.Accept(new PlayerIntent(round, 1, ++seq) { ViewTick = walk.State.Tick }, bridge);
            stream.Accept(new PlayerIntent(round, 1, ++seq)
                { LiftPressed = true, ViewTick = walk.State.Tick }, bridge);
            step();
            step();
            Check.Eq(34, walk.Sim.Player(1).RideTicks, "the next real F edge survives folding");
        }

        private static void ActualReleasesSurviveTheDoorCut()
        {
            var failures = new List<string>();
            foreach (string path in new[] { "late", "queued", "host" })
            foreach (string sample in new[] { "up", "held", "up-then-held", "missing" })
            {
                var walk = new TowerWalk(2);
                walk.Blue(1);
                var bridge = new HostBridge(walk.Sim);
                var stream = new InputStream();
                var streams = new[] { null, stream };
                int ack = -1, seq = walk.State.Tick;
                bool guest = path != "host";
                Action step = () =>
                {
                    if (guest) stream.Apply(bridge, 1, ref ack);
                    bridge.Tick(guest ? streams : null);
                };
                int old = walk.State.Tick;
                Action<bool, bool> sendOld = (down, missing) =>
                {
                    var input = new PlayerIntent(walk.State.RoundId, 1, ++seq) {
                        ViewTick = old, LiftPressed = down, SlidePressed = !down, MissingPose = missing,
                        Forward = 1, Strafe = 1, YawDelta = .83, PitchDelta = .2
                    };
                    Check.Eq(true, guest ? stream.Accept(input, bridge) : bridge.Submit(1, seq, input));
                };
                sendOld(true, false);
                for (int i = 0; i < 34; ++i) step();
                Check.Eq(1, walk.Sim.Player(1).RideTicks);
                if (path == "late") step();
                else sendOld(true, false);  // the following sample waits behind this edge
                sendOld(sample == "held", sample == "missing");
                if (sample == "up-then-held") sendOld(true, false);
                if (path != "late") step();
                var arrived = walk.Sim.Player(1);
                Check.Eq(0, arrived.RideTicks);
                Check.Eq(1, arrived.Floor);
                var press = new PlayerIntent(walk.State.RoundId, 1, ++seq) {
                    ViewTick = walk.State.Tick, LiftPressed = true
                };
                Check.Eq(true, guest ? stream.Accept(press, bridge) : bridge.Submit(1, seq, press));
                step();
                Check.Eq(arrived.Yaw, walk.Sim.Player(1).Yaw);
                Check.Eq(arrived.Pitch, walk.Sim.Player(1).Pitch);
                Check.Eq(arrived.Position, walk.Sim.Player(1).Position);
                if (walk.Sim.Player(1).RideTicks != (sample == "up" ? 34 : 0))
                    failures.Add("F/" + path + "/" + sample);
            }

            // A rider cannot enter the lift. Exercise the same stream cut
            // separately with a real grip so a right-button edge is visible.
            foreach (bool queued in new[] { false, true })
            foreach (bool up in new[] { false, true })
            {
                var walk = new TowerWalk(2);
                walk.Walk(12, 12, 1);
                var bridge = new HostBridge(walk.Sim);
                var stream = new InputStream();
                var streams = new[] { null, stream };
                int ack = -1;
                Action step = () => { stream.Apply(bridge, 1, ref ack); bridge.Tick(streams); };
                var grip = walk.GrabAt(walk.Sim.Passenger(0).Position, 1);
                grip.SlidePressed = true;
                stream.Accept(grip, bridge);
                step();
                Check.Eq("A", walk.State.Holders[1]);
                int tick = walk.State.Tick;
                if (!queued) stream.Arrived(tick, false);
                stream.Accept(new PlayerIntent(grip.RoundId, 1, tick + 1) {
                    ViewTick = tick - 1, LiftPressed = up, SlidePressed = !up, GrabHeld = true
                }, bridge);
                if (queued) stream.Arrived(tick, false);
                stream.Accept(new PlayerIntent(grip.RoundId, 1, tick + 2) {
                    ViewTick = tick, SlidePressed = true, GrabHeld = true
                }, bridge);
                step();
                if (walk.Sim.Passenger(0).Rolling != up)
                    failures.Add("slide/" + (queued ? "queued" : "late") + "/" + (up ? "up" : "held"));
            }
            Check.Eq("", string.Join(", ", failures), "lost release or invented edge");
            Console.WriteLine("Tower inputs: 12 lift and 4 slide cut cases, no stale presses or lost releases");
        }

        private static void DelayedReleaseCannotStrandACart()
        {
            foreach (bool tap in new[] { false, true })
            {
                var walk = new TowerWalk(2);
                walk.ParkInBlue(1);
                walk.Sim.Tick(new[] { walk.Press(1) });
                walk.Wait(33);
                var stream = new InputStream();
                var streams = new[] { null, stream };
                var bridge = new HostBridge(walk.Sim);
                bridge.Tick(streams);
                Check.Eq(1, walk.Sim.Cart.Floor);
                Check.Eq("cart", walk.State.Holders[1]);
                var release = walk.Input(1);
                release.ViewTick = walk.State.Tick - 1;
                release.LiftPressed = true;
                release.YawDelta = .8;
                release.TapMode = tap;
                release.GrabHeld = release.GrabPressed = tap;
                release.GrabReleased = !tap;
                stream.Accept(release, bridge);
                int ack = -1;
                stream.Apply(bridge, 1, ref ack);
                bridge.Tick(streams);
                Check.Eq(0, walk.State.Holders.Count);
                Check.Eq(0, walk.Sim.Player(1).RideTicks);
                Check.Eq(Math.PI, walk.Sim.Player(1).Yaw);
            }
        }

        private static void ReleaseAndNewFInOneBurstAfterArrival()
        {
            foreach (bool live in new[] { true, false })
            {
                var walk = new TowerWalk(2);
                walk.Blue(1);
                var bridge = new HostBridge(walk.Sim);
                var stream = new InputStream();
                var streams = new[] { null, stream };
                int ack = -1;
                Action<PlayerIntent> send = input =>
                {
                    if (live) Check.Eq(true, stream.Accept(input, bridge));
                    else Check.Eq(true, bridge.Submit(1, input.Sequence, input));
                };
                Action step = () =>
                {
                    if (live) stream.Apply(bridge, 1, ref ack);
                    bridge.Tick(live ? streams : null);
                };
                send(walk.Press(1));
                for (int i = 0; i < 35; ++i) step();
                var state = walk.State;
                send(new PlayerIntent(state.RoundId, 1, state.Tick + 1) { ViewTick = state.Tick });
                send(new PlayerIntent(state.RoundId, 1, state.Tick + 2)
                    { ViewTick = state.Tick, LiftPressed = true });
                step();
                Check.Eq(0, walk.Sim.Player(1).RideTicks);
                step();
                Check.Eq(34, walk.Sim.Player(1).RideTicks, "F release and new press in first arrival burst");
            }
        }
    }
}
