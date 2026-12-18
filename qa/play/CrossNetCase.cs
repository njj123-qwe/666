using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class CrossNetCase
    {
        private static readonly string Csv = File.ReadAllText("../../Rules/Content/shifts.csv");

        public static void Run()
        {
            PasscodeRoomHandshakeAndPlay();
            InviteCodeAndTryParseInvite();
            CrossNetworkBindAndPlay();
            TowerWireAcceptsChuteFireDrillAndRocketChair();
            ShopKitKeysWireAndInputStreamCoalescing();
        }

        private static void WaitUntil(Func<bool> done, Action pump, string label, int limitMs = 2500)
        {
            var timer = Stopwatch.StartNew();
            while (!done())
            {
                if (timer.ElapsedMilliseconds > limitMs) throw new Exception("CrossNetCase timeout: " + label);
                pump();
            }
        }

        private static byte[] BodyOf(RoomFrame frame, int[] ack = null)
        {
            byte[] pkt = ViewWire.Write(frame, ack ?? new int[4]);
            var body = new byte[pkt.Length - Wire.ExtendedHeaderBytes];
            Buffer.BlockCopy(pkt, Wire.ExtendedHeaderBytes, body, 0, body.Length);
            return body;
        }

        private static void PasscodeRoomHandshakeAndPlay()
        {
            var tower = Session.ForTower(Csv);
            var classic = new Session(Csv);

            // Classic v3 greeting remains 70 bytes; Tower v7 greeting adds 8-byte SHA-256 passcode token (78 bytes).
            byte[] classicHello = Wire.Greeting(classic);
            byte[] towerOpenHello = Wire.Greeting(tower);
            byte[] towerCodeHello = Wire.Greeting(tower, "ab12");
            byte[] towerUpperHello = Wire.Greeting(tower, "AB12");
            Check.Eq(70, classicHello.Length, "classic v3 hello length");
            Check.Eq(78, towerOpenHello.Length, "tower v7 open hello length");
            Check.Eq(78, towerCodeHello.Length, "tower v7 passcode hello length");
            Check.Eq(Wire.TowerProtocol, towerCodeHello[2], "tower v7 protocol byte");
            for (int i = 0; i < towerCodeHello.Length; ++i)
                Check.Eq(towerCodeHello[i], towerUpperHello[i], "case-insensitive passcode token byte " + i);

            // Wire.Admit refusal precedence: Version vs Passcode vs Full vs InProgress.
            {
                var lobby = new Session(tower, null);
                byte[] expected = InviteCode.HashPasscode("AB12", Wire.TowerProtocol);
                byte[] bodyBadCode = new byte[towerOpenHello.Length - 1];
                Buffer.BlockCopy(towerOpenHello, 1, bodyBadCode, 0, bodyBadCode.Length);
                Refusal why;
                Check.Eq(false, Wire.Admit(lobby, bodyBadCode, expected, out why));
                Check.Eq(Refusal.Passcode, why, "empty passcode against protected room");
                Check.Eq(1, lobby.Count, "passcode refusal must not consume a slot");

                byte[] bodyBadProto = (byte[])bodyBadCode.Clone();
                bodyBadProto[1] = 6;
                Check.Eq(false, Wire.Admit(lobby, bodyBadProto, expected, out why));
                Check.Eq(Refusal.Version, why, "old v6 protocol gets Refusal.Version");

                byte[] bodyGood = new byte[towerCodeHello.Length - 1];
                Buffer.BlockCopy(towerCodeHello, 1, bodyGood, 0, bodyGood.Length);
                for (int k = 0; k < 3; ++k)
                {
                    Check.Eq(true, Wire.Admit(lobby, bodyGood, expected, out why), "admit slot " + (k + 1));
                    Check.Eq(Refusal.None, why);
                }
                Check.Eq(4, lobby.Count);
                Check.Eq(false, Wire.Admit(lobby, bodyBadCode, expected, out why));
                Check.Eq(Refusal.Full, why, "full room returns Refusal.Full before passcode");
                lobby.Open(101);
                Check.Eq(false, Wire.Admit(lobby, bodyBadCode, expected, out why));
                Check.Eq(Refusal.InProgress, why, "started room returns Refusal.InProgress");
            }

            // Live TCP passcode room via LanRoom + LanClient.
            var local = new LocalSession(Deck.ForTower(Roster.Parse(Csv), 42));
            using (var host = LanRoom.Host(tower, local, IPAddress.Loopback, 0, "ab12", false))
            {
                Check.Eq("AB12", host.Passcode);
                Check.Eq(false, host.AllowPublic);
                Check.Eq(true, host.InviteString.EndsWith("#AB12", StringComparison.Ordinal));

                // Wrong passcode gets Refusal.Passcode and exact Chinese error message.
                using (var wrongClient = LanClient.Connect(tower, IPAddress.Loopback, host.Port, "9999", false))
                {
                    WaitUntil(() => wrongClient.Closed, () => { wrongClient.Pump(); host.Pump(); }, "wrong passcode client");
                    Check.Eq(true, wrongClient.Refused);
                    Check.Eq(Refusal.Passcode, wrongClient.Reason, "wrong passcode must return Refusal.Passcode");
                    Check.Eq(1, host.Count);
                }
                using (var wrongRoom = LanRoom.Join(tower, IPAddress.Loopback, host.Port, "9999", false))
                {
                    WaitUntil(() => wrongRoom.Closed, () => { wrongRoom.Pump(); host.Pump(); }, "wrong passcode room");
                    Check.Eq("房间口令错误，请核对后重试", wrongRoom.Error);
                    Check.Eq(1, host.Count);
                }
                using (var emptyRoom = LanRoom.Join(tower, IPAddress.Loopback, host.Port, "", false))
                {
                    WaitUntil(() => emptyRoom.Closed, () => { emptyRoom.Pump(); host.Pump(); }, "empty passcode room");
                    Check.Eq("房间口令错误，请核对后重试", emptyRoom.Error);
                    Check.Eq(1, host.Count);
                }

                // Normalized matching passcode ("aB-12!" -> "AB12") joins and plays!
                using (var guest = LanRoom.Join(tower, IPAddress.Loopback, host.Port, "aB-12!", false))
                {
                    Check.Eq("AB12", guest.Passcode);
                    Action pump = () => { guest.Pump(); host.Pump(); guest.Pump(); };
                    WaitUntil(() => guest.Joined, pump, "matching passcode join");
                    guest.ToggleReady();
                    WaitUntil(() => host.ReadyToOpen, pump, "matching passcode ready");
                    Check.Eq(true, host.Open());
                    WaitUntil(() => guest.Frame != null, pump, "matching passcode open");
                    long round = host.Frame.State.RoundId;
                    for (int t = 1; t <= 5; ++t)
                    {
                        guest.Step(new PlayerIntent(round, 1, t) { Forward = 1 });
                        host.Step(new PlayerIntent(round, 0, t));
                        pump();
                    }
                    WaitUntil(() => guest.Frame.State.Tick == 5, pump, "matching passcode tick 5");
                    Check.Eq(false, guest.Closed);
                    Check.Eq(2, guest.Frame.State.Connected.Count);
                }
            }

            // Open room (empty passcode): empty joins cleanly; non-empty passcode refused with Refusal.Passcode.
            var openLocal = new LocalSession(Deck.ForTower(Roster.Parse(Csv), 43));
            using (var host = LanRoom.Host(tower, openLocal, IPAddress.Loopback, 0, "", false))
            {
                Check.Eq("", host.Passcode);
                Check.Eq(false, host.InviteString.Contains("#"));
                using (var badGuest = LanClient.Connect(tower, IPAddress.Loopback, host.Port, "ABCD", false))
                {
                    WaitUntil(() => badGuest.Closed, () => { badGuest.Pump(); host.Pump(); }, "extra passcode on open room");
                    Check.Eq(Refusal.Passcode, badGuest.Reason);
                }
                using (var openGuest = LanRoom.Join(tower, IPAddress.Loopback, host.Port))
                {
                    WaitUntil(() => openGuest.Joined, () => { openGuest.Pump(); host.Pump(); }, "open join");
                    Check.Eq(true, openGuest.Joined);
                    Check.Eq(2, host.Count);
                }
            }
            Console.WriteLine("OK passcode rooms: matching/normalized joins & plays, wrong/empty gets Refusal.Passcode, open room joins");
        }

        private static void InviteCodeAndTryParseInvite()
        {
            Check.Eq("", InviteCode.NormalizePasscode(null));
            Check.Eq("", InviteCode.NormalizePasscode("   !@# "));
            Check.Eq("AB12", InviteCode.NormalizePasscode("ab-12"));
            Check.Eq("AB12CD34", InviteCode.NormalizePasscode("ab12cd34ef99"));

            Check.Eq("192.168.1.5:7777", InviteCode.Format("192.168.1.5:7777", ""));
            Check.Eq("192.168.1.5:7777#AB12", InviteCode.Format("192.168.1.5:7777", "ab-12"));
            string addr, code;
            InviteCode.Split(" 8.8.8.8:7777#ab12 ", out addr, out code);
            Check.Eq("8.8.8.8:7777", addr);
            Check.Eq("AB12", code);
            InviteCode.Split("127.0.0.1:7777", out addr, out code);
            Check.Eq("127.0.0.1:7777", addr);
            Check.Eq("", code);

            IPAddress ip;
            int port;
            string passcode;

            // LAN-only mode rejects public and CGNAT/Tailscale IPs, accepts private/loopback + passcode.
            Check.Eq(false, LanRoom.TryParseInvite("8.8.8.8:7777", false, out ip, out port, out passcode));
            Check.Eq(false, LanRoom.TryParseInvite("8.8.8.8:7777#ABCD", false, out ip, out port, out passcode));
            Check.Eq(false, LanRoom.TryParseInvite("100.64.1.2:7777#AB12", false, out ip, out port, out passcode));
            Check.Eq(false, LanRoom.TryParseInvite("0.0.0.0:7777", false, out ip, out port, out passcode));
            Check.Eq(false, LanRoom.TryParseInvite("localhost:7777#AB12", false, out ip, out port, out passcode));
            Check.Eq(true, LanRoom.TryParseInvite("192.168.1.5:7777#ab12", false, out ip, out port, out passcode));
            Check.Eq(IPAddress.Parse("192.168.1.5"), ip);
            Check.Eq(7777, port);
            Check.Eq("AB12", passcode);
            Check.Eq(true, LanRoom.TryParseInvite("10.0.0.5：8800#xy99", false, out ip, out port, out passcode));
            Check.Eq(IPAddress.Parse("10.0.0.5"), ip);
            Check.Eq(8800, port);
            Check.Eq("XY99", passcode);

            // Cross-network mode (allowPublic = true) accepts public & Tailscale IPs, still rejects invalid/multicast/0.0.0.0/DNS.
            Check.Eq(true, LanRoom.TryParseInvite("8.8.8.8:7777#abcd", true, out ip, out port, out passcode));
            Check.Eq(IPAddress.Parse("8.8.8.8"), ip);
            Check.Eq(7777, port);
            Check.Eq("ABCD", passcode);
            Check.Eq(true, LanRoom.TryParseInvite("100.64.1.2:9000#tail", true, out ip, out port, out passcode));
            Check.Eq(IPAddress.Parse("100.64.1.2"), ip);
            Check.Eq(9000, port);
            Check.Eq("TAIL", passcode);
            Check.Eq(true, LanRoom.TryParseInvite("127.0.0.1:7777", true, out ip, out port, out passcode));
            Check.Eq(IPAddress.Loopback, ip);
            Check.Eq(7777, port);
            Check.Eq("", passcode);

            foreach (string bad in new[] {
                "", null, "0.0.0.0:7777", "0.1.2.3:7777", "224.0.0.1:7777", "255.255.255.255:7777",
                "localhost:7777", "8.8.8.8:0", "8.8.8.8:65536", "8.8.8.8:7777#ab\ncd", "[::1]:7777"
            })
            {
                Check.Eq(false, LanRoom.TryParseInvite(bad, true, out ip, out port, out passcode), "reject invite: " + bad);
            }

            // LanHost.ParseEndpoint & CanAcceptPending with allowPublic.
            IPEndPoint ep;
            Check.Eq(false, LanHost.ParseEndpoint("8.8.8.8:7777", false, out ep));
            Check.Eq(true, LanHost.ParseEndpoint("8.8.8.8:7777", true, out ep));
            Check.Eq(IPAddress.Parse("8.8.8.8"), ep.Address);
            Check.Eq(7777, ep.Port);
            Check.Eq(false, LanHost.CanAcceptPending(IPAddress.Parse("8.8.8.8"), 0, 0, false));
            Check.Eq(true, LanHost.CanAcceptPending(IPAddress.Parse("8.8.8.8"), 0, 0, true));
            Check.Eq(true, LanHost.CanAcceptPending(IPAddress.Parse("100.64.1.2"), 0, 0, true));
            Check.Eq(false, LanHost.CanAcceptPending(IPAddress.Parse("8.8.8.8"), 2, LanHost.MaxPendingPerIp, true),
                "per-IP pending cap still enforced in public mode");
            Check.Eq(false, LanHost.CanAcceptPending(IPAddress.Parse("8.8.8.8"), LanHost.MaxPendingConnections, 0, true),
                "global pending cap still enforced in public mode");
            Check.Eq(false, LanHost.CanAcceptPending(IPAddress.Parse("224.0.0.1"), 0, 0, true));
            Check.Eq(false, LanHost.CanAcceptPending(IPAddress.Any, 0, 0, true));
            Check.Eq(false, LanHost.CanAcceptPending(IPAddress.IPv6Loopback, 0, 0, true));
            Console.WriteLine("OK InviteCode, LanRoom.TryParseInvite, LanHost.ParseEndpoint, and public pending caps");
        }

        private static void CrossNetworkBindAndPlay()
        {
            var tower = Session.ForTower(Csv);
            var local = new LocalSession(Deck.ForTower(Roster.Parse(Csv), 77));

            // Binding IPAddress.Any must be rejected in LAN-only mode.
            bool threw = false;
            try
            {
                using (LanRoom.Host(tower, local, IPAddress.Any, 0, "NET9", false)) { }
            }
            catch (ArgumentException) { threw = true; }
            Check.Eq(true, threw, "LAN-only host must reject IPAddress.Any");

            // Connecting to a public IP must be rejected in LAN-only mode.
            threw = false;
            try
            {
                using (LanClient.Connect(tower, IPAddress.Parse("8.8.8.8"), 7777, "", false)) { }
            }
            catch (ArgumentException) { threw = true; }
            Check.Eq(true, threw, "LAN-only client must reject public IP");

            // Cross-network bind on IPAddress.Any with passcode, guest joins via parsed invite & plays round!
            using (var host = LanRoom.Host(tower, local, IPAddress.Any, 0, "NET9", true))
            {
                Check.Eq(true, host.AllowPublic);
                Check.Eq("NET9", host.Passcode);
                Check.Eq(true, host.Port > 0);
                string invite = InviteCode.Format("127.0.0.1:" + host.Port, "net9");
                IPAddress ip;
                int port;
                string code;
                Check.Eq(true, LanRoom.TryParseInvite(invite, true, out ip, out port, out code));
                Check.Eq("NET9", code);

                using (var guest = LanRoom.Join(tower, ip, port, code, true))
                {
                    Action pump = () => { guest.Pump(); host.Pump(); guest.Pump(); };
                    WaitUntil(() => guest.Joined, pump, "cross-net join");
                    guest.ToggleReady();
                    WaitUntil(() => host.ReadyToOpen, pump, "cross-net ready");
                    Check.Eq(true, host.Open());
                    WaitUntil(() => guest.Frame != null, pump, "cross-net open");
                    long round = host.Frame.State.RoundId;
                    for (int t = 1; t <= 10; ++t)
                    {
                        var cmd = new PlayerIntent(round, 1, t) { Forward = 1 };
                        if (t == 3) cmd.Kit = KitKeys.Shop1;
                        if (t == 5) cmd.Kit = KitKeys.Shop2;
                        if (t == 7) cmd.Kit = KitKeys.Shop3;
                        guest.Step(cmd);
                        host.Step(new PlayerIntent(round, 0, t));
                        pump();
                    }
                    WaitUntil(() => guest.Frame.State.Tick == 10, pump, "cross-net sync tick 10");
                    Check.Eq(false, guest.Closed, "cross-net guest must stay connected");
                    Check.Eq(host.Frame.State.Tick, guest.Frame.State.Tick);
                    Check.Eq(host.Frame.People[1].Position, guest.Frame.People[1].Position);
                }
            }
            Console.WriteLine("OK cross-network IPAddress.Any bind + passcode invite join + round play with Shop1/2/3");
        }

        private static RoomFrame BuildScene(int tick, int[] floorNums, PlayerBody[] people, PassengerBody[] riders,
            CartBody cart, int[] remaining, List<ToyFeedback> feedback, BigEventKind bigEvent, int eventAt, int eventUntil,
            int chuteAt = 0, Dictionary<int, string> holders = null)
        {
            var maps = new FloorMap[4];
            for (int f = 0; f < 4; ++f)
            {
                var main = TowerFloor.MainFor(floorNums[f]);
                var second = main == ToyKind.Sofa ? ToyKind.Fan : ToyKind.Sofa;
                maps[f] = DepartmentLayout.Build(new TowerFloor(floorNums[f], 0, 1, second, 1), true);
            }
            int players = people.Length;
            var progress = new Dictionary<string, int>();
            for (int i = 0; i < riders.Length; ++i) progress[riders[i].Id] = 0;
            var kits = new StaffKit[players];
            var strips = new TapeStrip[players];
            for (int i = 0; i < players; ++i)
                kits[i] = new StaffKit { Weapon = Weapon.Paper, Album = StampBook.Valid };
            var rooms = new DepartmentState[4];
            for (int f = 0; f < 4; ++f)
            {
                var dep = new Manager {
                    Maximum = 3 + players / 3, Health = 3, Attack = Strike.Waiting,
                    Wakes = 100, Ready = 200, Position = new PlanPoint(12, 12), Aim = new PlanPoint(12, 12)
                };
                rooms[f] = new DepartmentState {
                    Number = floorNums[f], Weapon = Weapon.Stapler, Item = Supply.Coffee,
                    DoorTick = 100, Wear = Workwear.Shoes, Spare = Supply.Bubble,
                    SignedAt = 100, Left = new Deputy { Role = Role.Credit, Body = dep },
                    Right = new Deputy { Role = Role.Blame, Body = dep },
                    ChuteAt = floorNums[f] == 28 ? chuteAt : 0
                };
            }
            var sd = new ShowdownFrame(kits, rooms, strips, new PaperShot[0], 0, false,
                bigEvent, eventAt, eventUntil, -1, default(Manager), HighlightKind.None, 0);
            var connected = new List<int>();
            for (int i = 0; i < players; ++i) connected.Add(i);
            var state = new Snapshot(888, tick, players, connected, 0, RoundEnd.None,
                0, 0, 0, false, false, holders ?? new Dictionary<int, string>(), new string[] { null, null },
                progress, new List<string>(), new List<string>(), new List<string>(),
                new IncidentState("", null, 0, tick, IncidentPhase.Idle, Effect.None),
                default(Slip), new Dictionary<string, ReturnState>());
            var tower = new TowerState(maps, 15, remaining, riders, null, (feedback ?? new List<ToyFeedback>()).AsReadOnly());
            var fx = new OfficeEffects(state, "K", cart, riders, null, tower, null, sd);
            return new RoomFrame(state, fx, cart, people, riders, new int[players], 0, 0);
        }

        private static void TowerWireAcceptsChuteFireDrillAndRocketChair()
        {
            var floors = new[] { 23, 28, 1, 50 };
            var basePeople = new[] {
                new PlayerBody { Floor = 0, Position = new PlanPoint(16.8, 1.6), Yaw = 0 },
                new PlayerBody { Floor = 1, Position = new PlanPoint(12, 10), Yaw = 0 }
            };
            var baseRiders = new[] {
                new PassengerBody { Id = "A", Active = true, Floor = 0, Position = new PlanPoint(12, 10), Trait = Trait.Sleeper },
                new PassengerBody { Id = "B", Active = true, Floor = 1, Position = new PlanPoint(12, 10), Trait = Trait.Racer,
                    SlideTick = 490, SlideSlot = 1, SlideMetres = 1.0, Velocity = new PlanPoint(0, -13.92) },
                new PassengerBody { Id = "C", Active = true, Floor = 2, Position = new PlanPoint(12, 10), Trait = Trait.Lost },
                new PassengerBody { Id = "D", Active = true, Floor = 3, Position = new PlanPoint(12, 10), Trait = Trait.Shy },
                new PassengerBody { Id = "N1", Active = true, Floor = 2, Position = new PlanPoint(12, 12), Trait = Trait.Slacker }
            };
            var baseCart = new CartBody { Floor = 0, Position = new PlanPoint(16.8, 1.63), Yaw = Math.PI };

            // 1. RocketChair speed (13.92 m/s, 0.28 m/tick SlideMetres) + 28F Chute player AND coworker drop.
            var rocketRiders = (PassengerBody[])baseRiders.Clone();
            rocketRiders[1].SlideMetres = 2.8; // 10 ticks * 0.28 m/tick (> v6's 0.26 cap!)
            var launchFb = new List<ToyFeedback> { new ToyFeedback(ToyCue.Launch, 490, 1, "B", -1, 490, 1, -1) };
            var prev = BuildScene(500, floors, basePeople, rocketRiders, baseCart, new[] { 1, 1, 2, 1 },
                launchFb, BigEventKind.None, 0, 0, 0);
            var decodedPrev = ViewWire.Read(BodyOf(prev), null);
            Check.Eq(true, decodedPrev != null, "RocketChair 13.92 m/s + 2.8m slide must decode");

            // Player 1 on 28F (floor 1, NOT at blue lift) jumps down chute to floor 2 in 1 tick,
            // AND coworker B chutes from 28F (floor 1) to floor 2 (making floor 2 hold 3 riders!) while
            // Launch feedback for B on floor 1 is still in the 40-tick history.
            var chutePeople = (PlayerBody[])basePeople.Clone();
            chutePeople[1].Floor = 2;
            chutePeople[1].Position = new PlanPoint(12, 5);
            var chuteRiders = (PassengerBody[])rocketRiders.Clone();
            chuteRiders[1].Floor = 2;
            chuteRiders[1].SlideTick = 0;
            chuteRiders[1].SlideMetres = 0;
            chuteRiders[1].Velocity = new PlanPoint();
            var chuteNext = BuildScene(501, floors, chutePeople, chuteRiders, baseCart, new[] { 1, 0, 3, 1 },
                launchFb, BigEventKind.None, 0, 0, 501);
            var decodedChute = ViewWire.Read(BodyOf(chuteNext), decodedPrev);
            Check.Eq(true, decodedChute != null, "28F chute player + coworker transition (floor 1 -> 2, 3 riders on floor 2) must decode");
            Check.Eq(2, decodedChute.People[1].Floor);
            Check.Eq(2, decodedChute.Riders[1].Floor);
            Check.Eq(501, decodedChute.Effects.Showdown.Floor(1).ChuteAt);

            // Negative controls: non-28F floor jump in 1 tick and 28F skipping floor 2 -> 3 must still be rejected!
            var badJumpPeople = (PlayerBody[])basePeople.Clone();
            badJumpPeople[0].Floor = 1; // Floor 0 is 23F, NOT 28F!
            var badJump = BuildScene(501, floors, badJumpPeople, rocketRiders, baseCart, new[] { 1, 1, 2, 1 },
                launchFb, BigEventKind.None, 0, 0, 0);
            Check.Eq(null, ViewWire.Read(BodyOf(badJump), decodedPrev), "non-28F 1-tick floor jump must be rejected");

            var badSkipPeople = (PlayerBody[])basePeople.Clone();
            badSkipPeople[1].Floor = 3; // Skipping floor 2 from 28F!
            var badSkip = BuildScene(501, floors, badSkipPeople, rocketRiders, baseCart, new[] { 1, 1, 2, 1 },
                launchFb, BigEventKind.None, 0, 0, 501);
            Check.Eq(null, ViewWire.Read(BodyOf(badSkip), decodedPrev), "28F chute skipping a floor must be rejected");

            // 2. FireDrill fast Blue Lift (18 ticks instead of 35 ticks) with cart riding!
            var drillHolders = new Dictionary<int, string>();
            drillHolders[0] = Reach.Handle;
            var drillCart = new CartBody { Floor = 0, Position = new PlanPoint(16.8, 1.63), Yaw = Math.PI };
            var drillPeople0 = new[] {
                new PlayerBody { Floor = 0, Position = drillCart.Trail, Yaw = Math.PI, LiftReason = "" },
                new PlayerBody { Floor = 1, Position = new PlanPoint(12, 10), Yaw = 0, LiftReason = "" }
            };
            var drillRiders = (PassengerBody[])baseRiders.Clone();
            drillRiders[1].SlideTick = 0; drillRiders[1].SlideMetres = 0; drillRiders[1].Velocity = new PlanPoint();
            var d0 = BuildScene(500, floors, drillPeople0, drillRiders, drillCart, new[] { 1, 1, 2, 1 },
                null, BigEventKind.FireDrill, 480, 1380, 0, drillHolders);
            var dec0 = ViewWire.Read(BodyOf(d0), null);
            Check.Eq(true, dec0 != null, "FireDrill pre-lift frame");

            // Tick 501: start 18-tick ride -> RideTicks = 17, cart.Riding = true.
            var drillPeople1 = (PlayerBody[])drillPeople0.Clone();
            drillPeople1[0].RideTicks = 17;
            var drillCart1 = drillCart;
            drillCart1.Riding = true;
            var d1 = BuildScene(501, floors, drillPeople1, drillRiders, drillCart1, new[] { 1, 1, 2, 1 },
                null, BigEventKind.FireDrill, 480, 1380, 0, drillHolders);
            var dec1 = ViewWire.Read(BodyOf(d1), dec0);
            Check.Eq(true, dec1 != null, "FireDrill fast lift start (RideTicks=17) must decode");

            // Tick 508 (8 ticks later): transferred to floor 1, RideTicks = 10, cart on floor 1!
            var drillCart8 = drillCart1;
            drillCart8.Floor = 1;
            var drillPeople8 = (PlayerBody[])drillPeople1.Clone();
            drillPeople8[0].Floor = 1;
            drillPeople8[0].RideTicks = 10;
            var d8 = BuildScene(508, floors, drillPeople8, drillRiders, drillCart8, new[] { 1, 1, 2, 1 },
                null, BigEventKind.FireDrill, 480, 1380, 0, drillHolders);
            var dec8 = ViewWire.Read(BodyOf(d8), dec1);
            Check.Eq(true, dec8 != null, "FireDrill fast lift transfer at 8 ticks must decode");

            // Tick 518 (18 ticks total): arrived on floor 1, RideTicks = 0, cart.Riding = false!
            var drillCart18 = drillCart8;
            drillCart18.Riding = false;
            var drillPeople18 = (PlayerBody[])drillPeople8.Clone();
            drillPeople18[0].RideTicks = 0;
            var d18 = BuildScene(518, floors, drillPeople18, drillRiders, drillCart18, new[] { 1, 1, 2, 1 },
                null, BigEventKind.FireDrill, 480, 1380, 0, drillHolders);
            var dec18 = ViewWire.Read(BodyOf(d18), dec8);
            Check.Eq(true, dec18 != null, "FireDrill fast lift arrival at 18 ticks must decode");
            // Also verify skipping directly from d0 (tick 500) to d18 (tick 518) works!
            Check.Eq(true, ViewWire.Read(BodyOf(d18), dec0) != null, "FireDrill 18-tick gap from idle to arrival must decode");

            // Negative control: 1-tick teleport on non-28F floor even during FireDrill must still be rejected!
            var badDrillPeople = (PlayerBody[])drillPeople0.Clone();
            badDrillPeople[0].Floor = 1;
            badDrillPeople[0].RideTicks = 0;
            var badDrill = BuildScene(501, floors, badDrillPeople, drillRiders, drillCart, new[] { 1, 1, 2, 1 },
                null, BigEventKind.FireDrill, 480, 1380, 0);
            Check.Eq(null, ViewWire.Read(BodyOf(badDrill), dec0), "1-tick non-28F teleport rejected even during FireDrill");

            // 3. Negative wire-bound tests for new 0.9 ShowdownWire fields (Pie|Laser conflict, bad Mods, bad EventUntil).
            var worst = NetResilienceCase.BuildWorstCaseTowerFrame(4);
            var badShots = new PaperShot[1];
            badShots[0] = new PaperShot {
                Floor = 0, Owner = 0, Weapon = Weapon.Paper, Pie = true, Laser = true,
                Born = 495, Position = new PlanPoint(12, 12), Yaw = 0
            };
            var worstKits = new StaffKit[4];
            var worstStrips = new TapeStrip[4];
            var worstRooms = new DepartmentState[4];
            for (int i = 0; i < 4; ++i)
            {
                worstKits[i] = worst.Effects.Showdown.Kit(i);
                worstStrips[i] = worst.Effects.Showdown.Strip(i);
                worstRooms[i] = worst.Effects.Showdown.Floor(i);
            }
            var badShotSd = new ShowdownFrame(worstKits, worstRooms, worstStrips, badShots, 1, false);
            var badShotFx = new OfficeEffects(worst.State, "K", worst.Cart, worst.Riders, null,
                worst.Effects.Tower, new List<ChairAction>(worst.Effects.ChairActions), badShotSd);
            var badShotFrame = new RoomFrame(worst.State, badShotFx, worst.Cart, worst.People, worst.Riders, worst.Acknowledged, 0, 0);
            Check.Eq(null, ViewWire.Read(BodyOf(badShotFrame, worst.Acknowledged), null), "Pie+Laser shot must be rejected");

            var badEventSd = new ShowdownFrame(worstKits, worstRooms, worstStrips, new PaperShot[0], 0, false,
                BigEventKind.YearEndAudit, 400, 350, -1, default(Manager), HighlightKind.None, 0);
            var badEventFx = new OfficeEffects(worst.State, "K", worst.Cart, worst.Riders, null,
                worst.Effects.Tower, new List<ChairAction>(worst.Effects.ChairActions), badEventSd);
            var badEventFrame = new RoomFrame(worst.State, badEventFx, worst.Cart, worst.People, worst.Riders, worst.Acknowledged, 0, 0);
            Check.Eq(null, ViewWire.Read(BodyOf(badEventFrame, worst.Acknowledged), null), "EventUntil < EventAt must be rejected");

            Console.WriteLine("OK TowerWire accepts 28F chute (player + coworker + feedback), FireDrill 18-tick lifts, and RocketChair 13.92 m/s");
        }

        private static void ShopKitKeysWireAndInputStreamCoalescing()
        {
            // 1. Wire.Controls / Wire.ReadControls round-trips all 6 KitKeys bits + Lift + Slide in 49 bytes.
            var allKit = KitKeys.Tool | KitKeys.Weapon | KitKeys.Wear | KitKeys.Shop1 | KitKeys.Shop2 | KitKeys.Shop3;
            foreach (var kit in new[] { KitKeys.None, KitKeys.Tool, KitKeys.Weapon, KitKeys.Wear,
                KitKeys.Shop1, KitKeys.Shop2, KitKeys.Shop3, allKit })
            {
                var cmd = new PlayerIntent(99, 1, 12) {
                    Forward = 0.5, LiftPressed = kit == allKit, SlidePressed = kit == allKit, Kit = kit
                };
                byte[] pkt = Wire.Controls(cmd, true, 120);
                Check.Eq(Wire.FrameHeaderBytes + Wire.TowerInputBodyBytes, pkt.Length, "zero extra bytes for Shop keys");
                var body = new byte[pkt.Length - 1];
                Buffer.BlockCopy(pkt, 1, body, 0, body.Length);
                PlayerIntent decoded;
                Check.Eq(true, Wire.ReadControls(body, 2, out decoded, true), "ReadControls for kit " + kit);
                Check.Eq(2, decoded.Slot);
                Check.Eq(kit, decoded.Kit);
                Check.Eq(cmd.LiftPressed, decoded.LiftPressed);
                Check.Eq(cmd.SlidePressed, decoded.SlidePressed);
                Check.Eq(120, decoded.ViewTick);
            }

            // 2. InputStream stall coalescing preserves Shop1, Shop2, and Shop3 edges on distinct steps.
            var sim = new TowerWalk(2).Sim;
            var bridge = new HostBridge(sim);
            var stream = new InputStream(0);
            var streams = new[] { null, stream };
            long round = sim.Current.RoundId;
            int seq = 0;

            // Simulate a 2.5s stall with 120 samples containing Shop1, Shop2, Shop3 separated by idle samples.
            stream.BeginPump(2500);
            int seqShop1 = 0, seqShop2 = 0, seqShop3 = 0;
            for (int i = 0; i < 120; ++i)
            {
                var cmd = new PlayerIntent(round, 1, ++seq);
                if (i == 25) { cmd.Kit = KitKeys.Shop1; seqShop1 = seq; }
                else if (i == 60) { cmd.Kit = KitKeys.Shop2; seqShop2 = seq; }
                else if (i == 95) { cmd.Kit = KitKeys.Shop3; seqShop3 = seq; }
                else cmd.YawDelta = 0.01;
                Check.Eq(true, stream.Accept(cmd, bridge), "stall sample " + i);
            }

            int ack = -1;
            bool sawShop1Stop = false, sawShop2Stop = false, sawShop3Stop = false;
            for (int step = 0; step < 60; ++step)
            {
                stream.Apply(bridge, 1, ref ack);
                bridge.Tick(streams);
                if (ack == seqShop1) sawShop1Stop = true;
                if (ack == seqShop2) sawShop2Stop = true;
                if (ack == seqShop3) sawShop3Stop = true;
            }
            Check.Eq(true, sawShop1Stop, "Shop1 edge must stop coalescing at its exact sequence");
            Check.Eq(true, sawShop2Stop, "Shop2 edge must stop coalescing at its exact sequence");
            Check.Eq(true, sawShop3Stop, "Shop3 edge must stop coalescing at its exact sequence");
            Check.Eq(seq, ack, "all 120 stall samples drained");
            Console.WriteLine("OK KitKeys.Shop1/2/3 round-trip (49B unchanged) and survive 2.5s InputStream stall coalescing");
        }
    }
}
