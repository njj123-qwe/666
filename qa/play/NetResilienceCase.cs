using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class NetResilienceCase
    {
        private static readonly string Csv = File.ReadAllText("../../Rules/Content/shifts.csv");

        public static void Run()
        {
            InputStreamCoalescesAcrossStallWithoutDroppingEdges();
            HostThreeSecondTcpStallKeepsPeersAndEdges();
            HostLeftDeliversFinalFrameAcrossClassicAndTower();
        }

        private static Route OpenVoteForTwo()
        {
            var route = new Route("W1", "K", 2);
            route.FirstPickup();
            route.Face(0);
            route.Walk(12, 3.75);
            route.Step(90);
            foreach (int i in new[] { 1, 3, 4 })
            {
                if (i == 1) route.Walk(5.4, 4);
                if (i == 3) route.Walk(19.3, 3.8);
                if (i == 4) { route.Walk(12, 8); route.Walk(4, 8); }
                var rider = route.Sim.Passenger(i);
                Check.Eq(rider.Id, route.Grab(rider.Position).Holders[0]);
                route.Face(i == 3 ? -Math.PI / 2 : Math.PI / 2);
                route.Walk(12, i == 4 ? 8 : 4);
                route.Face(0);
                route.Walk(12, 3.75);
                route.Step(90);
            }
            Check.Eq(true, route.State.Passed && route.Player.Focus.AtPanel);
            route.Step(50, use: true);
            Check.Eq(150, route.State.VoteRemaining);
            return route;
        }

        private static void InputStreamCoalescesAcrossStallWithoutDroppingEdges()
        {
            var route = OpenVoteForTwo();
            var cartHandle = route.Sim.Cart.Handle;
            route.Walk(cartHandle.X, cartHandle.Y + 1, 1);
            var bridge = new HostBridge(route.Sim);
            var stream = new InputStream(0);
            var streams = new[] { null, stream };
            long round = route.State.RoundId;
            int seq = route.State.Tick + 10;
            int ack = -1;

            // Simulate a 3.0 s host stall with 150 samples at 50 Hz.
            stream.BeginPump(3000);
            var player = route.Sim.Player(1);
            double aim = Route.Angle(Route.Look(player.Position, cartHandle) - player.Yaw);
            double turnStep = aim / 30.0;
            for (int i = 0; i < 30; ++i)
                Check.Eq(true, stream.Accept(new PlayerIntent(round, 1, ++seq) { YawDelta = turnStep }, bridge),
                    "pre-grab sample " + i);
            Check.Eq(true, stream.Accept(new PlayerIntent(round, 1, ++seq) { GrabPressed = true, GrabHeld = true }, bridge),
                "grab press");
            for (int i = 0; i < 30; ++i)
                Check.Eq(true, stream.Accept(new PlayerIntent(round, 1, ++seq) { GrabHeld = true }, bridge),
                    "held grab " + i);
            Check.Eq(true, stream.Accept(new PlayerIntent(round, 1, ++seq) { GrabReleased = true }, bridge),
                "grab release");
            for (int i = 0; i < 20; ++i)
                Check.Eq(true, stream.Accept(new PlayerIntent(round, 1, ++seq) { UseHeld = true }, bridge),
                    "E held " + i);
            for (int i = 0; i < 10; ++i)
                Check.Eq(true, stream.Accept(new PlayerIntent(round, 1, ++seq) { UseHeld = false }, bridge),
                    "E released " + i);
            Check.Eq(true, stream.Accept(new PlayerIntent(round, 1, ++seq) { UseHeld = true, Cancel = true }, bridge),
                "E re-press + Q cancel");
            for (int i = 0; i < 57; ++i)
                Check.Eq(true, stream.Accept(new PlayerIntent(round, 1, ++seq) { Forward = -1, Strafe = 0.5 }, bridge),
                    "trailing movement " + i);

            bool sawGrab = false, sawReleaseAfterGrab = false;
            var useStates = new List<bool>();
            for (int tick = 0; tick < 60; ++tick)
            {
                stream.Apply(bridge, 1, ref ack);
                var s = bridge.Tick(streams);
                if (s.Holders.ContainsKey(1) && s.Holders[1] == "cart") sawGrab = true;
                else if (sawGrab) sawReleaseAfterGrab = true;
                bool useHeld;
                route.Sim.LastInputSequence(1, out useHeld);
                if (useStates.Count == 0 || useStates[useStates.Count - 1] != useHeld) useStates.Add(useHeld);
            }
            Check.Eq(true, sawGrab, "grab press lost during 3 s stall");
            Check.Eq(true, sawReleaseAfterGrab, "grab release lost during 3 s stall");
            Check.Eq(0, route.State.VoteRemaining, "Q cancel lost during 3 s stall");
            Check.Eq(true, route.State.CooldownRemaining > 0, "Q cancel cooldown missing");
            // Expect E down -> up -> down -> up transitions to survive coalescing.
            int useUps = 0;
            foreach (bool u in useStates) if (u) ++useUps;
            Check.Eq(true, useUps >= 2, "E press/release edges lost during stall");
            Check.Eq(seq, ack, "all stall samples acknowledged");

            // Contrast with a single-frame flood (no host stall): must still fail closed.
            var flood = new InputStream(0);
            flood.BeginPump(20);
            int accepted = 0;
            for (int i = 1; i <= 80; ++i)
            {
                if (!flood.Accept(new PlayerIntent(round, 1, i) { Forward = 1 }, bridge)) break;
                ++accepted;
            }
            Check.Eq(40, accepted, "single-frame flood must still disconnect at Backlog");
            Console.WriteLine("OK InputStream 3s stall (150 samples): grab, release, E, Q preserved; 80-packet flood rejected at 40");
        }

        private static void HostThreeSecondTcpStallKeepsPeersAndEdges()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 171));
            var content = new Session(Csv);
            using (var host = LanRoom.Host(content, local, IPAddress.Loopback, 0))
            using (var guest = LanRoom.Join(content, IPAddress.Loopback, host.Port))
            {
                Action<Func<bool>> wait = done =>
                {
                    var timer = Stopwatch.StartNew();
                    while (!done())
                    {
                        guest.Pump();
                        host.Pump();
                        guest.Pump();
                        Check.Eq(false, guest.Closed, "guest closed unexpectedly: " + guest.Error);
                        if (timer.ElapsedMilliseconds > 4000) throw new Exception("stall test sync timeout");
                    }
                };
                wait(() => guest.Joined);
                guest.ToggleReady();
                wait(() => host.ReadyToOpen);
                Check.Eq(true, host.Open());
                wait(() => guest.Frame != null);
                var sim = local.Simulation;
                long round = host.Frame.State.RoundId;
                int hostSeq = 0, guestSeq = 0;

                // Walk guest close to passenger A before the stall.
                for (int i = 0; i < 20; ++i)
                {
                    var p = sim.Player(1);
                    guest.Step(new PlayerIntent(round, 1, ++guestSeq) {
                        YawDelta = -p.Yaw, Forward = 1, Strafe = -1
                    });
                    host.Step(new PlayerIntent(round, 0, ++hostSeq));
                    guest.Pump();
                }
                wait(() => guest.Frame.State.Tick == host.Frame.State.Tick);

                // Real 3.1 s host stall while guest sends 50 Hz input including grab, release and E edges.
                var target = sim.Passenger(0).Position;
                var origin = sim.Player(1);
                double look = Route.Angle(Route.Look(origin.Position, target) - origin.Yaw);
                var stall = Stopwatch.StartNew();
                for (int i = 1; i <= 155; ++i)
                {
                    var cmd = new PlayerIntent(round, 1, ++guestSeq);
                    if (i == 40) { cmd.YawDelta = look; cmd.GrabPressed = true; cmd.GrabHeld = true; }
                    else if (i > 40 && i < 80) { cmd.GrabHeld = true; }
                    else if (i == 80) { cmd.GrabReleased = true; }
                    else if (i >= 100 && i < 120) { cmd.UseHeld = true; }
                    else if (i >= 140) { cmd.UseHeld = true; }
                    guest.Step(cmd);
                    guest.Pump(.02);
                    int targetMs = i * 20;
                    int sleep = targetMs - (int)stall.ElapsedMilliseconds;
                    if (sleep > 0) Thread.Sleep(sleep);
                }
                long stalledMs = stall.ElapsedMilliseconds;
                Check.Eq(true, stalledMs >= 3000, "stall duration " + stalledMs);
                Check.Eq(false, guest.Closed, "guest timed out during 3s host stall");

                bool sawGrab = false, sawRelease = false;
                int useTransitions = 0;
                bool prevUse = false;
                for (int i = 0; i < 60; ++i)
                {
                    host.Step(new PlayerIntent(round, 0, ++hostSeq));
                    guest.Pump(.02);
                    Check.Eq(2, host.Frame.State.Connected.Count, "host dropped guest after 3s stall");
                    Check.Eq(0, host.Frame.State.ExtraTicks, "unexpected disconnect bonus after 3s stall");
                    if (sim.Current.Holders.ContainsKey(1) && sim.Current.Holders[1] == "A") sawGrab = true;
                    else if (sawGrab) sawRelease = true;
                    bool useNow;
                    sim.LastInputSequence(1, out useNow);
                    if (useNow && !prevUse) ++useTransitions;
                    prevUse = useNow;
                }
                wait(() => guest.Frame.State.Tick == host.Frame.State.Tick);
                Check.Eq(false, guest.Closed, "guest stayed connected after recovery");
                Check.Eq(true, sawGrab, "TCP 3s stall lost grab edge");
                Check.Eq(true, sawRelease, "TCP 3s stall lost release edge");
                Check.Eq(true, useTransitions >= 2, "TCP 3s stall lost E press/release edges");
                Console.WriteLine("OK real TCP {0}ms host stall: 155 guest packets drained, peer connected, grab/release/E preserved", stalledMs);
            }
        }

        private static void HostLeftDeliversFinalFrameAcrossClassicAndTower()
        {
            // 1. Classic 3p: one peer leaves (+1250 ExtraTicks), then host disposes mid-shift.
            var classicLocal = new LocalSession(new Deck(Roster.Parse(Csv), 24));
            var classicContent = new Session(Csv);
            using (var host = LanRoom.Host(classicContent, classicLocal, IPAddress.Loopback, 0))
            using (var g1 = LanRoom.Join(classicContent, IPAddress.Loopback, host.Port))
            using (var g2 = LanRoom.Join(classicContent, IPAddress.Loopback, host.Port))
            {
                Action pump = () => { g1.Pump(); g2.Pump(); host.Pump(); g1.Pump(); g2.Pump(); };
                Action<Func<bool>> wait = done =>
                {
                    var t = Stopwatch.StartNew();
                    while (!done())
                    {
                        pump();
                        if (t.ElapsedMilliseconds > 2000) throw new Exception("classic host-left timeout");
                    }
                };
                wait(() => g1.Joined && g2.Joined);
                g1.ToggleReady();
                g2.ToggleReady();
                wait(() => host.ReadyToOpen);
                Check.Eq(true, host.Open());
                wait(() => g1.Frame != null && g2.Frame != null);
                long round = host.Frame.State.RoundId;
                g2.Dispose();
                wait(() => host.Count == 2);
                host.Step(new PlayerIntent(round, 0, 1));
                wait(() => g1.Frame.State.Tick == 1 && g1.Frame.State.ExtraTicks == 1250);
                var sim = classicLocal.Simulation;
                host.Dispose();
                wait(() => g1.Closed);
                Check.Eq(RoundEnd.HostLeft, sim.Current.Reason);
                Check.Eq(RoundEnd.HostLeft, g1.Frame.State.Reason, "guest did not receive classic HostLeft frame");
                Check.Eq(sim.Current.Tick, g1.Frame.State.Tick, "classic HostLeft tick mismatch");
                Check.Eq(1250, g1.Frame.State.ExtraTicks, "classic HostLeft lost ExtraTicks");
                Check.Eq(0, g1.Frame.State.Connected.Count, "classic HostLeft connected list not empty");
                Check.Eq(false, g1.Frame.State.Passed);
                Check.Eq("房主已关闭房间，本局结束", g1.Error);
            }

            // 2. Tower 2p: guest starts riding the blue lift, then host disposes mid-ride
            // (exercises TowerWire HostLeft branch and ShowdownWire hostLeft path).
            var towerLocal = new LocalSession(Deck.ForTower(Roster.Parse(Csv), 9));
            var towerContent = Session.ForTower(Csv);
            using (var host = LanRoom.Host(towerContent, towerLocal, IPAddress.Loopback, 0))
            using (var guest = LanRoom.Join(towerContent, IPAddress.Loopback, host.Port))
            {
                Action pump = () => { guest.Pump(); host.Pump(); guest.Pump(); };
                Action<Func<bool>, string> wait = (done, label) =>
                {
                    var t = Stopwatch.StartNew();
                    while (!done())
                    {
                        pump();
                        if (t.ElapsedMilliseconds > 2000)
                            throw new Exception("tower host-left timeout at " + label + " closed=" + guest.Closed +
                                " err=" + guest.Error + " hTick=" + (host.Frame == null ? -1 : host.Frame.State.Tick) +
                                " gTick=" + (guest.Frame == null ? -1 : guest.Frame.State.Tick));
                    }
                };
                wait(() => guest.Joined, "join");
                guest.ToggleReady();
                wait(() => host.ReadyToOpen, "ready");
                Check.Eq(true, host.Open());
                wait(() => guest.Frame != null, "open");
                var sim = towerLocal.Simulation;
                long round = host.Frame.State.RoundId;
                int hSeq = 0, gSeq = 0;
                // Walk guest to the blue lift and press F to start a ride.
                var stops = new[] { new PlanPoint(12, 5), new PlanPoint(16.8, 5), new PlanPoint(16.8, 1.6) };
                foreach (var goal in stops)
                {
                    for (int pass = 0; pass < 10; ++pass)
                    {
                        var p = host.Frame.People[1];
                        var d = goal - p.Position;
                        if (d.Length < .05) break;
                        int n = (int)Math.Ceiling(d.Length / .09);
                        double div = n * .09 + 1e-10;
                        for (int j = 0; j < n; ++j)
                        {
                            guest.Step(new PlayerIntent(round, 1, ++gSeq) {
                                Forward = (d.X * Math.Sin(p.Yaw) - d.Y * Math.Cos(p.Yaw)) / div,
                                Strafe = (d.X * Math.Cos(p.Yaw) + d.Y * Math.Sin(p.Yaw)) / div
                            });
                            host.Step(new PlayerIntent(round, 0, ++hSeq));
                            guest.Pump();
                        }
                    }
                }
                guest.Step(new PlayerIntent(round, 1, ++gSeq) { LiftPressed = true });
                host.Step(new PlayerIntent(round, 0, ++hSeq));
                while (host.Frame.State.Tick % 5 != 0) host.Step(new PlayerIntent(round, 0, ++hSeq));
                wait(() => guest.Frame.State.Tick == host.Frame.State.Tick, "sync-ride");
                Check.Eq(true, host.Frame.People[1].RideTicks > 0, "guest not riding lift before HostLeft");
                host.Dispose();
                wait(() => guest.Closed, "host-left");
                Check.Eq(RoundEnd.HostLeft, sim.Current.Reason);
                Check.Eq(RoundEnd.HostLeft, guest.Frame.State.Reason, "guest did not receive tower HostLeft frame");
                Check.Eq(sim.Current.Tick, guest.Frame.State.Tick, "tower HostLeft tick mismatch");
                Check.Eq(0, guest.Frame.People[1].RideTicks, "tower HostLeft must clear RideTicks");
                Check.Eq("房主已关闭房间，本局结束", guest.Error);
                Console.WriteLine("OK HostLeft final frame delivered over TCP in both classic (with +1250 ExtraTicks) and tower (mid-lift)");
            }
        }
    }
}
