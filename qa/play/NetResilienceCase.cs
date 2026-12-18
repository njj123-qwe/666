using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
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
            WorstCaseViewFrameFitsWithHeadroomAndDegradesGracefully();
            PendingSlotCapAndPerIpLimits();
            ScaledManagerMaximumHpAcceptedForDisconnectedTeams();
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

        internal static RoomFrame BuildWorstCaseTowerFrame(int feedbackCount)
        {
            const int players = 4;
            const int tick = 500;
            var floorNums = new[] { 23, 28, 1, 50 };
            var maps = new FloorMap[4];
            for (int f = 0; f < 4; ++f)
            {
                var main = TowerFloor.MainFor(floorNums[f]);
                var second = main == ToyKind.Sofa ? ToyKind.Fan : ToyKind.Sofa;
                maps[f] = DepartmentLayout.Build(new TowerFloor(floorNums[f], 0, 1, second, 1), true);
            }
            var people = new PlayerBody[players];
            var playerFloors = new[] { 0, 0, 1, 2 };
            for (int i = 0; i < players; ++i)
                people[i] = new PlayerBody {
                    Floor = playerFloors[i], Position = new PlanPoint(12, 5),
                    Velocity = new PlanPoint(.5, -.5), Yaw = .5, Pitch = -.2,
                    RecoveryTicks = 10, LiftReason = LiftRide.Outside
                };
            var cart = new CartBody {
                Floor = 0, Position = new PlanPoint(12, 12), Velocity = new PlanPoint(.5, 0),
                Yaw = .2, YawRate = 1.0, Nudge = .1, Speed = 2.0, RecoveryCooldown = 10, RuleSpeed = 2.0
            };
            var riderIds = new[] { "A", "B", "C", "D", "N1", "N2", "N3" };
            var riderFloors = new[] { 0, 1, 2, 3, 0, 1, 2 };
            var riders = new PassengerBody[7];
            var progress = new Dictionary<string, int>();
            for (int i = 0; i < 7; ++i)
            {
                progress[riderIds[i]] = 10;
                bool launchingNow = i == 0 || i == 1 || i == 2 || i == 4;
                int slot = i == 0 ? 0 : i == 4 ? 1 : i == 1 ? 2 : i == 2 ? 3 : 0;
                riders[i] = new PassengerBody {
                    Id = riderIds[i], Active = true, Floor = riderFloors[i],
                    Position = new PlanPoint(12, 10), Velocity = new PlanPoint(1, 0), Yaw = .3,
                    Trait = Trait.Slacker, TraitAt = 450,
                    RailAt = riderFloors[i] == 0 ? tick : 0,
                    Detour = Detour.Meeting, DetourUntil = tick + 50,
                    SlideTick = launchingNow ? tick : 480,
                    SlideSlot = slot,
                    SlideMetres = launchingNow ? 0 : 1.5
                };
            }
            var allMods = ComboMod.StunStapler | ComboMod.RicochetPan | ComboMod.RocketChair | ComboMod.JetCart;
            var kits = new StaffKit[players];
            var strips = new TapeStrip[players];
            for (int i = 0; i < players; ++i)
            {
                kits[i] = new StaffKit {
                    Weapon = Weapon.Pan, Wear = Workwear.Gloves, Item = Supply.Coffee,
                    Mods = allMods,
                    Album = StampBook.Valid, FiredAt = 490, ReadyAt = 510, HurtAt = 480,
                    GuardUntil = 600, RushUntil = 600, SlowUntil = 520, ArmorReady = 650,
                    StoryAt = 495, HitAt = 492, FoundAt = 300, Story = Bulletin.Taped,
                    RailAt = playerFloors[i] == 0 ? tick : 0,
                    Coins = 1234 + i * 100, StylePoints = 5678 + i * 50,
                    JetUntil = tick + ShowdownTuning.JetCartDurationTicks,
                    BoostUntil = tick + ShowdownTuning.CrossFloorHelpTicks
                };
                strips[i] = new TapeStrip {
                    Floor = i, Until = tick + 200, Yaw = .25, Center = new PlanPoint(12, 12)
                };
            }
            var rooms = new DepartmentState[4];
            for (int f = 0; f < 4; ++f)
            {
                var snitch = new Manager {
                    Maximum = 2 + players / 3, Health = 2, Attack = Strike.Report, Walking = true,
                    Wakes = 200, WindUp = 460, Stunned = 450, Ready = 550, HitAt = 440, OutAt = 0, Impact = 400,
                    Position = new PlanPoint(12, 12), Aim = new PlanPoint(12, 5), Yaw = .1
                };
                var boss = new Manager {
                    Maximum = 6 + (players - 1) * 2, Health = 8, Attack = Strike.Seal, Walking = true,
                    Wakes = 200, WindUp = 460, Stunned = 450, Ready = 550, HitAt = 440, OutAt = 0, Impact = 400,
                    Position = new PlanPoint(12, 12), Aim = new PlanPoint(12, 5), Yaw = .2
                };
                var depBody = new Manager {
                    Maximum = 3 + players / 3, Health = 3, Attack = Strike.Trick, Walking = true,
                    Wakes = 200, WindUp = 460, Stunned = 450, Ready = 550, HitAt = 440, OutAt = 0, Impact = 400,
                    Position = new PlanPoint(12, 12), Aim = new PlanPoint(12, 5), Yaw = .3
                };
                rooms[f] = new DepartmentState {
                    Number = floorNums[f], Weapon = Weapon.Cannon, Item = Supply.Coffee,
                    DoorTick = 300, FeatureAt = 420, ItemMask = 15, WeaponMask = 15,
                    Wear = Workwear.Gloves, Spare = Supply.Bubble, LockerMask = 15, SpareMask = 15,
                    EffectAt = 480, Effect = new PlanPoint(12, 10), ImpactAt = 485, Impact = new PlanPoint(12, 11),
                    Snitch = snitch, Boss = boss,
                    Left = new Deputy { Role = Role.Monitor, Until = 600, Body = depBody },
                    Right = new Deputy { Role = Role.Overtime, Until = 600, Body = depBody },
                    SignedAt = 400, Forged = true,
                    ClashAt = 490, Clash = Mishap.Director, Instigator = Role.Director, Victim = Role.Boss,
                    ClashHere = new PlanPoint(12, 12),
                    ChuteAt = floorNums[f] == 28 ? 485 : 0
                };
            }
            var director = new Manager {
                Maximum = ShowdownTuning.DirectorBaseHealth + (players - 1) * 2, Health = 10,
                Attack = Strike.Audit, Walking = true,
                Wakes = 320, WindUp = 470, Stunned = 450, Ready = 550, HitAt = 460, OutAt = 0, Impact = 420,
                Position = new PlanPoint(12, 12), Aim = new PlanPoint(12, 5), Yaw = .4
            };
            var shots = new PaperShot[ShowdownFrame.Limit];
            for (int i = 0; i < shots.Length; ++i)
            {
                int kind = i % 4;
                shots[i] = new PaperShot {
                    Floor = i % 4,
                    Owner = kind >= 2 ? 0 : i % players,
                    Weapon = kind == 0 ? Weapon.Stapler : kind == 1 ? Weapon.Pan : Weapon.Paper,
                    Pie = kind == 3,
                    Stun = kind == 0,
                    Ricochet = kind == 1,
                    Laser = kind == 2,
                    Born = tick - 5, Position = new PlanPoint(12, 12), Yaw = .1 * i
                };
            }
            var showdown = new ShowdownFrame(kits, rooms, strips, shots, shots.Length, false,
                BigEventKind.YearEndAudit, 300, tick + ShowdownTuning.EventAuditTicks,
                1, director, HighlightKind.DirectorDown, 3);

            var chairs = new List<ChairAction> {
                new ChairAction(tick, riders[0], -1),
                new ChairAction(tick, riders[4], -1),
                new ChairAction(tick, riders[1], -1),
                new ChairAction(tick, riders[2], -1)
            };
            var feedback = new List<ToyFeedback>(feedbackCount);
            int filler = Math.Max(0, feedbackCount - chairs.Count);
            // Spread valid Relay entries across the 39 ticks before 'tick', unique per (tick, id).
            int created = 0;
            for (int t = tick - (OfficeEffects.KeepTicks - 1); t < tick && created < filler; ++t)
            {
                for (int rIdx = 0; rIdx < 7 && created < filler; ++rIdx)
                {
                    feedback.Add(new ToyFeedback(ToyCue.Relay, t, riderFloors[rIdx], riderIds[rIdx], 0, 400, 0, -1));
                    ++created;
                }
            }
            foreach (var c in chairs)
                feedback.Add(new ToyFeedback(ToyCue.Launch, tick, c.Floor, c.Id, -1, c.SlideTick, c.Sender, -1));

            var stories = new List<string>();
            for (int i = 0; i <= (int)RoundEvents.Story.Catch; ++i) stories.Add(RoundEvents.StoryText(i));
            var incident = new IncidentState("W", "A", 400, tick, IncidentPhase.Warning, Effect.None);
            var state = new Snapshot(777, tick, players, new List<int> { 0, 1, 2, 3 }, 0, RoundEnd.None,
                0, 0, 0, false, false, new Dictionary<int, string>(), new string[] { null, null },
                progress, new List<string>(), new List<string>(), stories, incident,
                default(Slip), new Dictionary<string, ReturnState>());
            var tower = new TowerState(maps, 15, new[] { 2, 2, 2, 1 }, riders, "A", feedback.AsReadOnly());
            var fx = new OfficeEffects(state, "K", cart, riders, null, tower, chairs, showdown);
            return new RoomFrame(state, fx, cart, people, riders, new[] { 10, 20, 30, 40 }, 15, 0);
        }

        private static void WorstCaseViewFrameFitsWithHeadroomAndDegradesGracefully()
        {
            // 1. Maximum legal protocol frame: 4p, 7 riders on chairs, 4 visited floors,
            // 32 shots, 4 chair actions, 200 feedback entries, RailAt/Deputy/Clash.
            var maxFrame = BuildWorstCaseTowerFrame(TowerWire.MaxFeedback);
            byte[] packet = ViewWire.Write(maxFrame, new[] { 10, 20, 30, 40 });
            int bodyLength = packet.Length - 3;
            int headroom = Wire.MaxView - bodyLength;
            Check.Eq(true, bodyLength <= Wire.MaxView && headroom >= 512,
                "worst-case frame size " + bodyLength + " lacks headroom against MaxView=" + Wire.MaxView);
            var body = new byte[bodyLength];
            Buffer.BlockCopy(packet, 3, body, 0, bodyLength);
            var decoded = ViewWire.Read(body, null);
            Check.Eq(true, decoded != null, "worst-case tower frame failed to decode");
            Check.Eq(4, decoded.People.Length);
            Check.Eq(7, decoded.Riders.Length);
            Check.Eq(ShowdownFrame.Limit, decoded.Effects.Showdown.ShotCount);
            Check.Eq(4, decoded.Effects.ChairActions.Count);
            Check.Eq(TowerWire.MaxFeedback, decoded.Effects.Tower.Feedback.Count);
            var sd = decoded.Effects.Showdown;
            var allMods = ComboMod.StunStapler | ComboMod.RicochetPan | ComboMod.RocketChair | ComboMod.JetCart;
            for (int i = 0; i < 4; ++i)
            {
                var k = sd.Kit(i);
                Check.Eq(allMods, k.Mods, "Mods round-trip " + i);
                Check.Eq(1234 + i * 100, k.Coins, "Coins round-trip " + i);
                Check.Eq(5678 + i * 50, k.StylePoints, "StylePoints round-trip " + i);
                Check.Eq(500 + ShowdownTuning.JetCartDurationTicks, k.JetUntil, "JetUntil round-trip " + i);
                Check.Eq(500 + ShowdownTuning.CrossFloorHelpTicks, k.BoostUntil, "BoostUntil round-trip " + i);
                Check.Eq(Bulletin.Taped, k.Story, "Bulletin.Taped round-trip " + i);
            }
            Check.Eq(500, sd.Kit(0).RailAt);
            Check.Eq(0, sd.Floor(0).ChuteAt);
            Check.Eq(485, sd.Floor(1).ChuteAt);
            Check.Eq(Mishap.Director, sd.Floor(0).Clash);
            Check.Eq(Role.Director, sd.Floor(0).Instigator);
            Check.Eq(Role.Boss, sd.Floor(0).Victim);
            Check.Eq(Role.Monitor, sd.Floor(0).Left.Role);
            Check.Eq(BigEventKind.YearEndAudit, sd.BigEvent);
            Check.Eq(300, sd.EventAt);
            Check.Eq(500 + ShowdownTuning.EventAuditTicks, sd.EventUntil);
            Check.Eq(1, sd.DirectorFloor);
            Check.Eq(ShowdownTuning.DirectorBaseHealth + 6, sd.Director.Maximum);
            Check.Eq(10, sd.Director.Health);
            Check.Eq(Strike.Audit, sd.Director.Attack);
            Check.Eq(true, sd.Director.Walking);
            Check.Eq(470, sd.Director.WindUp);
            Check.Eq(HighlightKind.DirectorDown, sd.Highlight);
            Check.Eq(3, sd.HighlightCount);
            Check.Eq(true, sd.Shot(0).Stun && !sd.Shot(0).Pie && !sd.Shot(0).Ricochet && !sd.Shot(0).Laser);
            Check.Eq(true, sd.Shot(1).Ricochet && !sd.Shot(1).Pie && !sd.Shot(1).Stun && !sd.Shot(1).Laser);
            Check.Eq(true, sd.Shot(2).Laser && !sd.Shot(2).Pie && !sd.Shot(2).Stun && !sd.Shot(2).Ricochet);
            Check.Eq(true, sd.Shot(3).Pie && !sd.Shot(3).Stun && !sd.Shot(3).Ricochet && !sd.Shot(3).Laser);

            // 2. Overflow resilience: 270 feedback entries (> 255 byte limit and > MaxFeedback 200)
            // must degrade gracefully without throwing OverflowException or InvalidOperationException.
            var overflowFrame = BuildWorstCaseTowerFrame(270);
            Check.Eq(270, overflowFrame.Effects.Tower.Feedback.Count);
            byte[] clampedPacket = ViewWire.Write(overflowFrame, new[] { 10, 20, 30, 40 });
            int clampedLen = clampedPacket.Length - 3;
            Check.Eq(true, clampedLen <= Wire.MaxView, "clamped frame exceeded MaxView: " + clampedLen);
            var clampedBody = new byte[clampedLen];
            Buffer.BlockCopy(clampedPacket, 3, clampedBody, 0, clampedLen);
            var clampedDecoded = ViewWire.Read(clampedBody, null);
            Check.Eq(true, clampedDecoded != null, "degraded overflow frame failed to decode");
            Check.Eq(TowerWire.MaxFeedback, clampedDecoded.Effects.Tower.Feedback.Count);
            Check.Eq(4, clampedDecoded.Effects.ChairActions.Count);
            Console.WriteLine("OK worst-case 0.9 4p/7-rider/4-floor(B1,23F,28F,50F)/32-shot/Director/200-feedback frame: {0} bytes ({1} bytes headroom); 270-feedback overflow degraded cleanly",
                bodyLength, headroom);
        }

        private static void PendingSlotCapAndPerIpLimits()
        {
            var lanA = IPAddress.Parse("192.168.1.10");
            var lanB = IPAddress.Parse("192.168.1.11");
            var pub = IPAddress.Parse("8.8.8.8");
            Check.Eq(false, LanHost.CanAcceptPending(pub, 0, 0), "public IP blocked");
            Check.Eq(true, LanHost.CanAcceptPending(lanA, 0, 0));
            Check.Eq(true, LanHost.CanAcceptPending(lanA, 1, 1));
            Check.Eq(false, LanHost.CanAcceptPending(lanA, 2, LanHost.MaxPendingPerIp), "non-loopback per-IP cap");
            Check.Eq(true, LanHost.CanAcceptPending(lanB, 2, 0), "second LAN IP still admitted");
            Check.Eq(false, LanHost.CanAcceptPending(lanB, LanHost.MaxPendingConnections, 0), "global pending cap");
            for (int i = 0; i < LanHost.MaxPendingLoopback; ++i)
                Check.Eq(true, LanHost.CanAcceptPending(IPAddress.Loopback, i, i), "loopback pending " + i);
            Check.Eq(false, LanHost.CanAcceptPending(IPAddress.Loopback, LanHost.MaxPendingLoopback, LanHost.MaxPendingLoopback),
                "loopback per-IP cap");

            // Live TCP test: 4 silent pending sockets from 127.0.0.1 throttle a 5th
            // from 127.0.0.1 without blocking a legitimate join from another IP (127.0.0.2).
            var content = new Session(Csv);
            using (var host = LanHost.Listen(content, IPAddress.Loopback, 0))
            {
                var silent = new List<TcpClient>();
                try
                {
                    for (int i = 0; i < LanHost.MaxPendingLoopback; ++i)
                    {
                        var s = new TcpClient();
                        s.Connect(IPAddress.Loopback, host.Port);
                        silent.Add(s);
                    }
                    // Pump so host accepts all 4 silent pending connections.
                    for (int i = 0; i < 4; ++i) { host.Pump(); Thread.Sleep(5); }

                    // 5th connection from 127.0.0.1 must be closed by host per-IP cap.
                    using (var excess = LanClient.Connect(content, IPAddress.Loopback, host.Port))
                    {
                        var t = Stopwatch.StartNew();
                        while (!excess.Closed)
                        {
                            excess.Pump();
                            host.Pump();
                            if (t.ElapsedMilliseconds > 2000) throw new Exception("excess loopback connection not throttled");
                        }
                        Check.Eq(false, excess.Joined, "excess pending connection must not join");
                        Check.Eq(1, host.Count);
                    }

                    // Another IP (127.0.0.2) is unaffected and joins cleanly.
                    using (var other = new TcpClient(new IPEndPoint(IPAddress.Parse("127.0.0.2"), 0)))
                    {
                        other.NoDelay = true;
                        other.Connect(IPAddress.Loopback, host.Port);
                        other.Client.Send(Wire.Greeting(content));
                        var t = Stopwatch.StartNew();
                        while (host.Count < 2)
                        {
                            host.Pump();
                            if (t.ElapsedMilliseconds > 2000) throw new Exception("second IP blocked by first IP pending sockets");
                        }
                        Check.Eq(2, host.Count, "distinct IP admitted despite 127.0.0.1 pending cap");
                    }

                    // Once one silent socket closes, 127.0.0.1 can join again.
                    silent[0].Close();
                    silent.RemoveAt(0);
                    for (int i = 0; i < 4; ++i) { host.Pump(); Thread.Sleep(5); }
                    using (var legit = LanClient.Connect(content, IPAddress.Loopback, host.Port))
                    {
                        var t = Stopwatch.StartNew();
                        while (!legit.Joined)
                        {
                            legit.Pump();
                            host.Pump();
                            if (t.ElapsedMilliseconds > 2000) throw new Exception("legit client failed after pending slot freed");
                        }
                        Check.Eq(true, legit.Joined);
                    }
                }
                finally
                {
                    foreach (var s in silent) s.Close();
                }
            }
            Console.WriteLine("OK pending connection cap (global {0}, per-IP {1}, loopback {2}) throttles excess without blocking other IPs",
                LanHost.MaxPendingConnections, LanHost.MaxPendingPerIp, LanHost.MaxPendingLoopback);
        }

        private static void ScaledManagerMaximumHpAcceptedForDisconnectedTeams()
        {
            // Verify ShowdownWire accepts boss/snitch/deputy HP scaled to k in 1..n (post-disconnect spawns)
            // while rejecting out-of-range or odd chief HP values.
            for (int k = 1; k <= 4; ++k)
            {
                var frame = BuildWorstCaseTowerFrame(4);
                var rooms = new DepartmentState[4];
                for (int f = 0; f < 4; ++f)
                {
                    var d = frame.Effects.Showdown.Floor(f);
                    d.Snitch.Maximum = 2 + k / 3;
                    d.Snitch.Health = d.Snitch.Maximum;
                    d.Boss.Maximum = 6 + (k - 1) * 2;
                    d.Boss.Health = d.Boss.Maximum;
                    d.Left.Body.Maximum = 3 + k / 3;
                    d.Left.Body.Health = d.Left.Body.Maximum;
                    d.Right.Body.Maximum = 3 + k / 3;
                    d.Right.Body.Health = d.Right.Body.Maximum;
                    rooms[f] = d;
                }
                var kits = new StaffKit[4];
                var strips = new TapeStrip[4];
                for (int i = 0; i < 4; ++i) { kits[i] = frame.Effects.Showdown.Kit(i); strips[i] = frame.Effects.Showdown.Strip(i); }
                var director = frame.Effects.Showdown.Director;
                director.Maximum = ShowdownTuning.DirectorBaseHealth + (k - 1) * 2;
                director.Health = director.Maximum;
                var sd = new ShowdownFrame(kits, rooms, strips, new PaperShot[0], 0, false,
                    BigEventKind.YearEndAudit, 300, 1800, 1, director, HighlightKind.DirectorDown, 1);
                var fx = new OfficeEffects(frame.State, "K", frame.Cart, frame.Riders, null,
                    frame.Effects.Tower, new List<ChairAction>(frame.Effects.ChairActions), sd);
                var sample = new RoomFrame(frame.State, fx, frame.Cart, frame.People, frame.Riders, frame.Acknowledged, 0, 0);
                byte[] pkt = ViewWire.Write(sample, frame.Acknowledged);
                var body = new byte[pkt.Length - 3];
                Buffer.BlockCopy(pkt, 3, body, 0, body.Length);
                var decoded = ViewWire.Read(body, null);
                Check.Eq(true, decoded != null, "scaled HP for k=" + k + " must decode");
                Check.Eq(6 + (k - 1) * 2, decoded.Effects.Showdown.Floor(0).Boss.Maximum);
                Check.Eq(2 + k / 3, decoded.Effects.Showdown.Floor(0).Snitch.Maximum);
                Check.Eq(3 + k / 3, decoded.Effects.Showdown.Floor(0).Left.Body.Maximum);
                Check.Eq(ShowdownTuning.DirectorBaseHealth + (k - 1) * 2, decoded.Effects.Showdown.Director.Maximum);
            }
            // Invalid chief HP (odd 7) and invalid Director HP (odd 9 / excess 16) must still be rejected.
            {
                var frame = BuildWorstCaseTowerFrame(4);
                var rooms = new DepartmentState[4];
                for (int f = 0; f < 4; ++f) rooms[f] = frame.Effects.Showdown.Floor(f);
                rooms[0].Boss.Maximum = 7;
                rooms[0].Boss.Health = 7;
                var kits = new StaffKit[4];
                var strips = new TapeStrip[4];
                for (int i = 0; i < 4; ++i) { kits[i] = frame.Effects.Showdown.Kit(i); strips[i] = frame.Effects.Showdown.Strip(i); }
                var sd = new ShowdownFrame(kits, rooms, strips, new PaperShot[0], 0, false);
                var fx = new OfficeEffects(frame.State, "K", frame.Cart, frame.Riders, null,
                    frame.Effects.Tower, new List<ChairAction>(frame.Effects.ChairActions), sd);
                var sample = new RoomFrame(frame.State, fx, frame.Cart, frame.People, frame.Riders, frame.Acknowledged, 0, 0);
                byte[] pkt = ViewWire.Write(sample, frame.Acknowledged);
                var body = new byte[pkt.Length - 3];
                Buffer.BlockCopy(pkt, 3, body, 0, body.Length);
                Check.Eq(null, ViewWire.Read(body, null), "odd chief HP 7 must be rejected");
            }
            foreach (int badDirHp in new[] { 7, 9, 16 })
            {
                var frame = BuildWorstCaseTowerFrame(4);
                var rooms = new DepartmentState[4];
                for (int f = 0; f < 4; ++f) rooms[f] = frame.Effects.Showdown.Floor(f);
                var kits = new StaffKit[4];
                var strips = new TapeStrip[4];
                for (int i = 0; i < 4; ++i) { kits[i] = frame.Effects.Showdown.Kit(i); strips[i] = frame.Effects.Showdown.Strip(i); }
                var badDir = frame.Effects.Showdown.Director;
                badDir.Maximum = badDirHp;
                badDir.Health = badDirHp;
                var sd = new ShowdownFrame(kits, rooms, strips, new PaperShot[0], 0, false,
                    BigEventKind.YearEndAudit, 300, 1800, 1, badDir, HighlightKind.None, 0);
                var fx = new OfficeEffects(frame.State, "K", frame.Cart, frame.Riders, null,
                    frame.Effects.Tower, new List<ChairAction>(frame.Effects.ChairActions), sd);
                var sample = new RoomFrame(frame.State, fx, frame.Cart, frame.People, frame.Riders, frame.Acknowledged, 0, 0);
                byte[] pkt = ViewWire.Write(sample, frame.Acknowledged);
                var body = new byte[pkt.Length - 3];
                Buffer.BlockCopy(pkt, 3, body, 0, body.Length);
                Check.Eq(null, ViewWire.Read(body, null), "invalid Director HP " + badDirHp + " must be rejected");
            }
            Console.WriteLine("OK ShowdownWire accepts scaled boss/snitch/deputy/director HP for connected k in 1..4 and rejects invalid HP");
        }
    }
}
