using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    // Comprehensive 0.6 + 0.7 + 0.8 + 0.9 gameplay verification:
    // - All 9 departments (layouts 0/1, closed & SideOpen) WalkHome reachability
    // - B1 Parking drift pad, 28F Atrium cross-floor chute (coworker + player), 50F Helipad rotor wind
    // - Free Explore 9-floor full loop, 300 starting coins, no timeout
    // - Economy, Vending Machine (Shop1/2/3 + NoCoins), Auto-Combos
    // - All 4 Combo Mods (StunStapler, RicochetPan, RocketChair, JetCart)
    // - Cross-floor leave-approval team boost (CrossHelp)
    // - All 3 Big Events (TeamBuilding, FireDrill, YearEndAudit) & KPI Director Boss
    // - CareerBook persistence, skins/titles, backup & quarantine recovery
    internal static class Expansion09Case
    {
        private static readonly Roster Shifts = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));

        public static void Run()
        {
            AllNineDepartmentsWalkHomeReachable();
            ParkingDriftPadWorksByFootAndCart();
            AtriumChuteSendsCoworkerAndDropsPlayer();
            HelipadRotorGustPushesChairsAndBlowsRivals();
            FreeExploreNineFloorLoopAndNoTimeout();
            VendingMachineAndAutoCombos();
            ComboModStunStaplerFreezesAndRespectsLockedSeal();
            ComboModRicochetPanChainsMultipleRivals();
            ComboModRocketChairMultiRivalBash();
            ComboModJetCartBoostAndFoamSlow();
            CrossFloorLeaveApprovalBoostsRemoteTeammates();
            BigEventTeamBuildingBoostsSpeedSofaAndCoins();
            BigEventFireDrillFastLiftAndRivalScatter();
            BigEventYearEndAuditAndKpiDirectorBoss();
            NaturalMidRunEventAndRehearsalSuppression();
            CareerBookProgressionAndDurableRecovery();
        }

        private static PlanPoint P(double x, double y) { return new PlanPoint(x, y); }

        private static Manager ActorAt(double x, double y, int hp, int ready = 999, int stunned = 0)
        {
            return new Manager
            {
                Position = P(x, y),
                Aim = P(x, y),
                Health = hp,
                Maximum = hp,
                Ready = ready,
                Stunned = stunned
            };
        }

        private static Shift CustomShift(int[] floorNumbers, int players = 1, int layout = 0, string hazard = "W")
        {
            var floors = new TowerFloor[floorNumbers.Length];
            for (int i = 0; i < floorNumbers.Length; ++i)
            {
                int num = floorNumbers[i];
                var main = TowerFloor.MainFor(num);
                var second = main == ToyKind.Sofa ? ToyKind.Fan : ToyKind.Sofa;
                floors[i] = new TowerFloor(num, layout, 0, second, 0);
            }
            var places = new List<TowerPlace>
            {
                new TowerPlace(0, 0),
                new TowerPlace(1, 2),
                new TowerPlace(2, 3),
                new TowerPlace(3, 4)
            };
            for (int extra = 4; extra < players + 3; ++extra)
                places.Add(new TowerPlace(extra - 4, 5));
            return TowerTicket.Create(Roster.TowerRevision, players, "K", hazard, "ABCD",
                new TowerPlan(floors, places.ToArray()));
        }

        private sealed class Harness
        {
            internal readonly OfficeSimulation Sim;
            internal readonly PlayerBody[] Team;
            internal readonly PassengerBody[] Crowd;
            internal readonly ShowdownPlay Engine;
            internal readonly bool[] Active, InLift;
            internal CartBody Cart;
            internal int Tick { get { return Sim.Current.Tick; } }
            internal ShowdownFrame View { get { return Engine.Frame(); } }
            internal DepartmentState Room { get { return View.Floor(0); } }
            internal FloorMap Map { get { return Sim.Layout.For(0); } }
            internal StaffKit Kit0 { get { return View.Kit(0); } }

            internal Harness(int[] floors, int crew = 1, int layout = 0, bool explore = false, bool rehearsal = false)
            {
                var shift = explore ? TowerPlan.FreeExplore() : rehearsal ? TowerPlan.StudioRehearsal() :
                    CustomShift(floors, crew, layout);
                Sim = OfficeSimulation.Open(shift, 9001);
                Team = Enumerable.Range(0, crew).Select(Sim.Player).ToArray();
                Crowd = Enumerable.Range(0, Sim.Current.Total).Select(Sim.Passenger).ToArray();
                Active = Enumerable.Repeat(true, crew).ToArray();
                InLift = new bool[crew];
                Cart = Sim.Cart;
                Engine = new ShowdownPlay(Sim.Layout, Team, Crowd, Active, InLift, explore, rehearsal);
            }

            internal void Step(PlayerIntent[] cmds = null, int mask = 1)
            {
                if (cmds == null) cmds = new PlayerIntent[Team.Length];
                Engine.Step(Sim.Current, cmds, mask, Cart);
                Sim.Tick(null);
            }

            internal void Action(int slot = 0, KitKeys kit = KitKeys.None, bool fire = false, bool useHeld = false, int mask = 1)
            {
                var cmds = new PlayerIntent[Team.Length];
                cmds[slot].Kit = kit;
                cmds[slot].SlidePressed = fire;
                cmds[slot].UseHeld = useHeld;
                Step(cmds, mask);
            }

            internal void Wait(int ticks, int mask = 1)
            {
                for (int i = 0; i < ticks; ++i) Step(null, mask);
            }

            internal void Face(int slot, PlanPoint target)
            {
                var d = target - Team[slot].Position;
                Team[slot].Yaw = Math.Atan2(d.X, -d.Y);
            }
        }

        private static bool CanWalk(FloorMap map, PlanPoint from, PlanPoint to)
        {
            if (!map.CanStand(to, OfficeLayout.PassengerRadius)) return false;
            var path = new WalkHome(from, to, map);
            var cur = from;
            PlanPoint next;
            int guard = 0;
            while (path.Next(cur, out next))
            {
                if (!map.CanPass(cur, next, OfficeLayout.PassengerRadius)) return false;
                cur = next;
                if (++guard > 200) return false;
            }
            return cur.DistanceTo(to) < 1e-3;
        }

        private static void AllNineDepartmentsWalkHomeReachable()
        {
            var hub = P(12, 5);
            int checkedMaps = 0, checkedPoints = 0;
            foreach (int num in TowerFloor.Numbers)
            foreach (int plan in new[] { 0, 1 })
            foreach (bool sideOpen in new[] { false, true })
            {
                var second = TowerFloor.MainFor(num) == ToyKind.Belt ? ToyKind.Fan : ToyKind.Belt;
                var map = DepartmentLayout.Build(new TowerFloor(num, plan, 0, second, 0), sideOpen);
                var targets = new List<PlanPoint>(map.Stations)
                {
                    map.Annex.Vending,
                    map.Annex.Form,
                    map.Annex.HiddenDoor,
                    map.Annex.Locker,
                    map.Annex.Spare,
                    map.Annex.File,
                    map.Annex.Tool,
                    map.Annex.Armory,
                    map.Annex.Switch,
                    map.BlueArrival,
                    OfficeLayout.LiftCenter
                };
                if (sideOpen) targets.Add(map.Annex.SideDoor);
                if (num == 1) targets.Add(map.Annex.Feature(1));
                if (num == 28) targets.Add(map.Annex.Chute);

                foreach (var pt in targets)
                {
                    Check.Eq(true, CanWalk(map, hub, pt),
                        string.Format("{0}F layout={1} sideOpen={2} unreachable point {3}", num, plan, sideOpen, pt));
                    ++checkedPoints;
                }
                ++checkedMaps;
            }
            Check.Eq(36, checkedMaps);
            Console.WriteLine("OK 9-department WalkHome reachability: {0} maps, {1} key points verified",
                checkedMaps, checkedPoints);
        }

        private static void ParkingDriftPadWorksByFootAndCart()
        {
            // 1. Triggering on foot grants Rush + Boost + JetCart + Coins + rival knockback.
            var h = new Harness(new[] { 1, 28, 50, 3 });
            var pad = h.Map.Annex.Feature(1);
            var room = h.Room;
            room.Snitch = ActorAt(pad.X + 1.5, pad.Y, 2);
            room.Boss = new Manager();
            room.Left = new Deputy { Role = Role.Overtime, Body = ActorAt(pad.X - 1.8, pad.Y, 3) };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            h.Engine.PlaceCast(room);
            double snitchBefore = h.Room.Snitch.Position.DistanceTo(pad);
            h.Team[0].Position = pad;
            h.Step();
            Check.Eq(Bulletin.DriftPad, h.Kit0.Story);
            Check.Eq(true, h.Kit0.RushUntil > h.Tick && h.Kit0.BoostUntil > h.Tick);
            Check.Eq(true, h.Kit0.HasMod(ComboMod.JetCart) && h.Kit0.JetUntil > h.Tick);
            Check.Eq(25, h.Kit0.Coins);
            Check.Eq(25, h.Kit0.StylePoints);
            Check.Eq(true, h.Room.Snitch.Position.DistanceTo(pad) > snitchBefore + 1.0, "snitch knocked back");
            Check.Eq(true, h.Room.Snitch.Stunned > h.Tick, "snitch briefly stunned");

            // 2. Driving the cart across the pad in live OfficeSimulation also triggers DriftPad.
            var sim = OfficeSimulation.Open(CustomShift(new[] { 1, 28, 50, 3 }), 9010);
            int seq = 0;
            // Walk to cart handle, grab it, drive south to pad (12, 22.0).
            Action<PlanPoint> walkTo = delegate(PlanPoint goal)
            {
                for (int t = 0; t < 400; ++t)
                {
                    var p = sim.Player(0);
                    var d = goal - p.Position;
                    if (d.Length < .04) break;
                    var cmd = new PlayerIntent(sim.Current.RoundId, 0, ++seq);
                    double yaw = Math.Atan2(d.X, -d.Y);
                    cmd.YawDelta = GroundMotion.Wrap(yaw - p.Yaw);
                    cmd.Forward = Math.Min(1, d.Length / .09);
                    sim.Tick(new[] { cmd });
                }
            };
            walkTo(sim.Cart.Trail);
            var grab = new PlayerIntent(sim.Current.RoundId, 0, ++seq)
            {
                GrabPressed = true,
                GrabHeld = true,
                YawDelta = GroundMotion.Wrap(-sim.Player(0).Yaw)
            };
            sim.Tick(new[] { grab });
            Check.Eq("cart", sim.Current.Holders[0]);
            // Drive cart around Toys[1] via (14.5, 22.0) then across DriftPad (12, 22.0).
            var waypoints = new[] { P(14.5, 22.0), sim.Layout.For(0).Annex.Feature(1) };
            for (int w = 0; w < waypoints.Length && sim.Effects.Showdown.Floor(0).FeatureAt == 0; ++w)
            {
                var target = waypoints[w];
                for (int t = 0; t < 350 && sim.Effects.Showdown.Floor(0).FeatureAt == 0; ++t)
                {
                    var diff = target - sim.Cart.Position;
                    if (diff.Length < .5 && w < waypoints.Length - 1) break;
                    double wantYaw = Math.Atan2(diff.X, -diff.Y);
                    double turn = GroundMotion.Wrap(wantYaw - sim.Cart.Yaw);
                    var cmd = new PlayerIntent(sim.Current.RoundId, 0, ++seq) { GrabHeld = true };
                    if (Math.Abs(turn) > .12) { cmd.Brake = true; cmd.Strafe = Math.Sign(turn); }
                    else cmd.Forward = 1;
                    sim.Tick(new[] { cmd });
                }
            }
            Check.Eq(true, sim.Effects.Showdown.Floor(0).FeatureAt > 0, "cart driving across B1 drift pad triggered it");
            Check.Eq(true, sim.Effects.Showdown.Kit(0).HasMod(ComboMod.JetCart));
            Check.Eq(true, sim.Effects.Showdown.Kit(0).JetUntil > sim.Current.Tick);
            Console.WriteLine("OK B1 Parking drift charging pad (foot + cart + knockback + JetCart charge)");
        }

        private static void AtriumChuteSendsCoworkerAndDropsPlayer()
        {
            // 1. Live OfficeSimulation: slide coworker into 28F Chute -> teleports to Floor 1 & stamps!
            var sim = OfficeSimulation.Open(CustomShift(new[] { 28, 1, 50, 3 }), 9020);
            int seq = 0;
            Action<PlanPoint, bool> walk = delegate(PlanPoint goal, bool holding)
            {
                for (int t = 0; t < 700; ++t)
                {
                    var p = sim.Player(0);
                    var d = goal - p.Position;
                    if (d.Length < .08) break;
                    var cmd = new PlayerIntent(sim.Current.RoundId, 0, ++seq) { GrabHeld = holding };
                    double yaw = Math.Atan2(d.X, -d.Y) + (holding ? Math.PI : 0);
                    cmd.YawDelta = GroundMotion.Wrap(yaw - p.Yaw);
                    cmd.Forward = holding ? -1 : Math.Min(1, d.Length / .09);
                    sim.Tick(new[] { cmd });
                }
            };
            // Grab coworker 0 at (10, 12), drag south to (12, 22.0), turn south toward Chute (12, 24.4) and slide!
            walk(P(11.1, 12), false);
            var grab = new PlayerIntent(sim.Current.RoundId, 0, ++seq)
            {
                GrabPressed = true,
                GrabHeld = true,
                YawDelta = GroundMotion.Wrap(-Math.PI / 2 - sim.Player(0).Yaw)
            };
            sim.Tick(new[] { grab });
            string id = sim.Passenger(0).Id;
            Check.Eq(id, sim.Current.Holders[0]);
            walk(P(12, 21.8), true);
            // Face south (Yaw = PI) so coworker sits right in front of us toward the chute, then slide!
            var faceSouth = new PlayerIntent(sim.Current.RoundId, 0, ++seq)
            {
                GrabHeld = true,
                YawDelta = GroundMotion.Wrap(Math.PI - sim.Player(0).Yaw)
            };
            sim.Tick(new[] { faceSouth });
            for (int t = 0; t < 25; ++t)
                sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { GrabHeld = true } });
            var slide = new PlayerIntent(sim.Current.RoundId, 0, ++seq)
            {
                GrabHeld = true,
                SlidePressed = true
            };
            sim.Tick(new[] { slide });
            Check.Eq(true, sim.Passenger(0).Rolling);
            for (int t = 0; t < 180 && sim.Passenger(0).Floor == 0; ++t) sim.Tick(null);
            Check.Eq(1, sim.Passenger(0).Floor, "coworker teleported to next floor via 28F chute");
            Check.Eq(true, sim.Effects.Tower.Visited(1), "next floor marked visited");
            Check.Eq(true, sim.Effects.Showdown.Floor(1).Number == 1, "next floor opened in Showdown");
            Check.Eq(Bulletin.ChuteSend, sim.Effects.Showdown.Kit(0).Story);
            Check.Eq(Mishap.Chute, sim.Effects.Showdown.Floor(0).Clash);
            Check.Eq(HighlightKind.ChuteDrop, sim.Effects.Showdown.Highlight);
            Check.Eq(true, sim.Effects.Showdown.Kit(0).Coins >= ShowdownTuning.CoinChuteDrop);

            // Wait for the chuted coworker to slide into Floor 1's Green Lift and stamp!
            for (int t = 0; t < 160 && !sim.Current.Delivered.Contains(id); ++t) sim.Tick(null);
            Check.Eq(true, sim.Current.Delivered.Contains(id), "chuted coworker stamped on next floor");
            Check.Eq(100, sim.Current.Points, "Round.Points stays 100 for one delivery");

            // 2. Player drop via E key (and verify holding a coworker blocks player chute drop).
            var h = new Harness(new[] { 28, 1, 50, 3 });
            h.Team[0].Position = h.Map.Annex.Chute;
            h.Action(0, useHeld: true);
            Check.Eq(1, h.Team[0].Floor, "player dropped down chute on E press");
            Check.Eq(true, h.Sim.Layout.For(1).CanStand(h.Team[0].Position, OfficeLayout.PlayerRadius));
            Check.Eq(true, h.Kit0.BoostUntil >= h.Tick + ShowdownTuning.CrossFloorHelpTicks - 1);
            Check.Eq(Bulletin.ChuteDrop, h.Kit0.Story);

            // 3. Player drop by standing still for 0.4s (20 ticks).
            var h2 = new Harness(new[] { 28, 50, 1, 3 });
            h2.Team[0].Position = h2.Map.Annex.Chute;
            h2.Team[0].Velocity = new PlanPoint();
            h2.Wait(19);
            Check.Eq(0, h2.Team[0].Floor, "19 ticks not enough yet");
            h2.Step();
            Check.Eq(1, h2.Team[0].Floor, "20 ticks (0.4s) standing triggers player chute drop");
            Check.Eq(Bulletin.ChuteDrop, h2.Kit0.Story);
            Console.WriteLine("OK 28F Atrium chute (coworker cross-floor stamp + E drop + 0.4s stand drop)");
        }

        private static void HelipadRotorGustPushesChairsAndBlowsRivals()
        {
            var h = new Harness(new[] { 50, 1, 28, 3 });
            var room = h.Room;
            room.Snitch = ActorAt(12, 12.0, 2);
            room.Boss = ActorAt(12, 14.0, 6);
            room.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            h.Engine.PlaceCast(room);
            double snitchY = h.Room.Snitch.Position.Y;
            double bossY = h.Room.Boss.Position.Y;

            // Place rolling chair in central wind corridor and step onto Switch.
            h.Crowd[0].Position = P(12, 20.0);
            ChairSlide.Launch(ref h.Crowd[0], 1, 0, Math.PI);
            h.Team[0].Position = h.Map.Annex.Switch;
            h.Step();

            Check.Eq(true, h.Room.Wind(h.Tick), "50F rotor wind active for 8s");
            Check.Eq(Bulletin.RotorWind, h.Kit0.Story);
            Check.Eq(true, h.Crowd[0].Velocity.Y <= -12.5, "chair accelerated strongly northward");
            Check.Eq(true, h.Room.Snitch.Position.Y > snitchY + 2.0, "snitch blown south");
            Check.Eq(true, h.Room.Boss.Position.Y > bossY + 2.0, "boss blown south");
            Check.Eq(true, h.Room.Snitch.Stunned > h.Tick && h.Room.Boss.Stunned > h.Tick);
            Console.WriteLine("OK 50F Helipad rotor gusts (chair north boost + rival/boss knockback & stun)");
        }

        private static void FreeExploreNineFloorLoopAndNoTimeout()
        {
            var session = new LocalSession(Deck.ForTower(Shifts, 77));
            session.Explore();
            var sim = session.Simulation;
            Check.Eq(true, session.Shift.Explore && session.Shift.Practice);
            Check.Eq(9, sim.Layout.FloorCount);
            Check.Eq(300, sim.Effects.Showdown.Kit(0).Coins, "Free Explore starts with 300 coins");

            // Ride Blue Lift across all 9 floors (0 -> 1 -> ... -> 8 -> 0).
            int seq = 0;
            Action<PlanPoint> walk = delegate(PlanPoint goal)
            {
                for (int t = 0; t < 500; ++t)
                {
                    var p = sim.Player(0);
                    var d = goal - p.Position;
                    if (d.Length < .05) break;
                    var cmd = new PlayerIntent(sim.Current.RoundId, 0, ++seq);
                    double yaw = Math.Atan2(d.X, -d.Y);
                    cmd.YawDelta = GroundMotion.Wrap(yaw - p.Yaw);
                    cmd.Forward = Math.Min(1, d.Length / .09);
                    sim.Tick(new[] { cmd });
                }
            };
            walk(P(12, 5));
            walk(P(16.8, 5));
            walk(P(16.8, 2.4));

            var seenFloors = new HashSet<int> { sim.Layout.For(0).Number };
            for (int step = 0; step < 9; ++step)
            {
                int prevFloor = sim.Player(0).Floor;
                var press = new PlayerIntent(sim.Current.RoundId, 0, ++seq) { LiftPressed = true };
                sim.Tick(new[] { press });
                for (int w = 0; w < LiftRide.Duration + 2; ++w)
                    sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) });
                int curFloor = sim.Player(0).Floor;
                Check.Eq((prevFloor + 1) % 9, curFloor, "lift loop floor " + step);
                seenFloors.Add(sim.Layout.For(curFloor).Number);
                Check.Eq(true, sim.Effects.Showdown.Floor(curFloor).Number == sim.Layout.For(curFloor).Number);
            }
            Check.Eq(9, seenFloors.Count, "visited all 9 distinct departments");
            Check.Eq(511, sim.Effects.Tower.VisitedMask, "all 9 bits set in VisitedMask");
            Check.Eq(0, sim.Player(0).Floor, "looped cleanly back to floor 0");

            // Advance well past 180s solo limit: must NOT time out.
            int remainingToPass = Quota.For(1).LimitTicks + 120 - sim.Current.Tick;
            for (int t = 0; t < remainingToPass; ++t) session.Tick(null);
            Check.Eq(false, sim.Current.Finished, "Free Explore never times out");
            Console.WriteLine("OK Free Explore 9-floor full Blue Lift loop (300 coins, 9/9 floors, no timeout at tick {0})",
                sim.Current.Tick);
        }

        private static void VendingMachineAndAutoCombos()
        {
            // 1. Vending Machine NoCoins, Shop1, Shop2, Shop3, Shopaholic highlight.
            var h = new Harness(new[] { 1, 3, 8, 12 });
            h.Team[0].Position = h.Map.Annex.Vending;
            h.Action(0, KitKeys.Shop1);
            Check.Eq(Bulletin.NoCoins, h.Kit0.Story, "insufficient coins rejected");
            Check.Eq(ComboMod.None, h.Kit0.Mods);

            // Award coins via Free Explore harness (300 starting coins).
            var e = new Harness(null, 1, 0, explore: true);
            e.Team[0].Position = e.Map.Annex.Vending;
            Check.Eq(300, e.Kit0.Coins);

            // Shop1 (80 coins) -> Stapler + StunStapler.
            e.Action(0, KitKeys.Shop1);
            Check.Eq(220, e.Kit0.Coins);
            Check.Eq(Weapon.Stapler, e.Kit0.Weapon);
            Check.Eq(true, e.Kit0.HasMod(ComboMod.StunStapler));
            Check.Eq(Bulletin.BuyMod, e.Kit0.Story);

            // Shop2 (70 coins) -> RocketChair, then second Shop2 (70 coins) -> JetCart.
            e.Action(0, KitKeys.Shop2);
            Check.Eq(150, e.Kit0.Coins);
            Check.Eq(true, e.Kit0.HasMod(ComboMod.RocketChair));
            Check.Eq(Bulletin.BuyMobility, e.Kit0.Story);

            e.Action(0, KitKeys.Shop2);
            Check.Eq(80, e.Kit0.Coins);
            Check.Eq(true, e.Kit0.HasMod(ComboMod.JetCart));
            Check.Eq(HighlightKind.Shopaholic, e.View.Highlight, "3 buys triggers Shopaholic highlight");

            // Shop3 (50 coins) -> random strong supply + BoostUntil.
            e.Action(0, KitKeys.Shop3);
            Check.Eq(30, e.Kit0.Coins);
            Check.Eq(true, e.Kit0.Item == Supply.Bubble || e.Kit0.Item == Supply.Coffee || e.Kit0.Item == Supply.Remote);
            Check.Eq(true, e.Kit0.BoostUntil >= e.Tick + 199);
            Check.Eq(Bulletin.BuySupply, e.Kit0.Story);

            // 2. Auto-combine pickups: Stapler + Tape -> StunStapler.
            var deck = Deck.ForTower(Shifts, 313);
            OfficeSimulation autoSim = null;
            for (int s = 0; s < 500; ++s)
            {
                var cand = OfficeSimulation.Open(deck.Draw(1), 5000 + s);
                var rm = cand.Effects.Showdown.Floor(0);
                if (rm.Weapon == Weapon.Stapler && rm.Item == Supply.Tape) { autoSim = cand; break; }
            }
            Check.Eq(true, autoSim != null, "found Stapler+Tape floor");
            var team = new[] { autoSim.Player(0) };
            var crowd = Enumerable.Range(0, autoSim.Current.Total).Select(autoSim.Passenger).ToArray();
            var eng = new ShowdownPlay(autoSim.Layout, team, crowd, new[] { true }, new[] { false });
            team[0].Position = autoSim.Layout.For(0).Annex.Armory;
            eng.Step(autoSim.Current, new PlayerIntent[1], 1, autoSim.Cart);
            autoSim.Tick(null);
            Check.Eq(Weapon.Stapler, eng.Frame().Kit(0).Weapon);
            Check.Eq(false, eng.Frame().Kit(0).HasMod(ComboMod.StunStapler));
            team[0].Position = autoSim.Layout.For(0).Annex.Tool;
            eng.Step(autoSim.Current, new PlayerIntent[1], 1, autoSim.Cart);
            autoSim.Tick(null);
            Check.Eq(true, eng.Frame().Kit(0).HasMod(ComboMod.StunStapler), "Stapler + Tape auto-combines");
            Check.Eq(Bulletin.ComboStun, eng.Frame().Kit(0).Story);

            // 3. Auto-combine pickups: Pan + Bubble -> RicochetPan.
            OfficeSimulation panSim = null;
            for (int s = 0; s < 500; ++s)
            {
                var cand = OfficeSimulation.Open(deck.Draw(1), 6000 + s);
                if (cand.Effects.Showdown.Floor(0).Item == Supply.Bubble) { panSim = cand; break; }
            }
            Check.Eq(true, panSim != null, "found Bubble floor");
            var pTeam = new[] { panSim.Player(0) };
            var pCrowd = Enumerable.Range(0, panSim.Current.Total).Select(panSim.Passenger).ToArray();
            var pEng = new ShowdownPlay(panSim.Layout, pTeam, pCrowd, new[] { true }, new[] { false });
            var pr = pEng.Frame().Floor(0);
            pr.Snitch = new Manager();
            pr.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            pr.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            pr.Boss = ActorAt(12, 13.5, 1);
            pEng.PlaceCast(pr);
            // Kill 1-HP boss to drop Golden Pan, pick up Bubble first, then pick up Pan.
            pTeam[0].Position = panSim.Layout.For(0).Annex.Tool;
            pEng.Step(panSim.Current, new PlayerIntent[1], 1, panSim.Cart);
            panSim.Tick(null);
            Check.Eq(Supply.Bubble, pEng.Frame().Kit(0).Item);
            pTeam[0].Position = P(12, 16.0);
            pTeam[0].Yaw = 0;
            var fireCmd = new PlayerIntent[1];
            fireCmd[0].SlidePressed = true;
            pEng.Step(panSim.Current, fireCmd, 1, panSim.Cart);
            panSim.Tick(null);
            for (int t = 0; t < 40; ++t) { pEng.Step(panSim.Current, new PlayerIntent[1], 1, panSim.Cart); panSim.Tick(null); }
            pTeam[0].Position = pEng.Frame().Floor(0).Boss.Position;
            pEng.Step(panSim.Current, new PlayerIntent[1], 1, panSim.Cart);
            panSim.Tick(null);
            Check.Eq(Weapon.Pan, pEng.Frame().Kit(0).Weapon);
            Check.Eq(true, pEng.Frame().Kit(0).HasMod(ComboMod.RicochetPan), "Pan + Bubble auto-combines");
            Check.Eq(Bulletin.ComboPan, pEng.Frame().Kit(0).Story);
            Console.WriteLine("OK Vending Machine (Shop1/2/3/NoCoins/Shopaholic) + Auto-Combos (StunStapler & RicochetPan)");
        }

        private static void ComboModStunStaplerFreezesAndRespectsLockedSeal()
        {
            var h = new Harness(null, 1, 0, explore: true);
            h.Team[0].Position = h.Map.Annex.Vending;
            h.Action(0, KitKeys.Shop1); // equips Stapler + StunStapler
            Check.Eq(true, h.Kit0.HasMod(ComboMod.StunStapler));

            // 1. Deputy hit -> frozen for 120 ticks (2.4s).
            var room = h.Room;
            room.Snitch = new Manager();
            room.Boss = new Manager();
            room.Left = new Deputy { Role = Role.Overtime, Body = ActorAt(12, 13.0, 5) };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            h.Engine.PlaceCast(room);
            h.Team[0].Position = P(12, 16.5);
            h.Face(0, P(12, 13.0));
            h.Action(0, fire: true);
            Check.Eq(true, h.View.ShotCount > 0 && h.View.Shot(0).Stun, "StunStapler fires Stun=true shot");
            h.Wait(15);
            Check.Eq(true, h.Room.Left.Body.Stunned >= h.Tick + ShowdownTuning.StunStaplerTicks - 15,
                "deputy frozen ~2.4s by StunStapler");
            Check.Eq(Mishap.Taped, h.Room.Clash);
            Check.Eq(Bulletin.Taped, h.Kit0.Story);

            // 2. Boss hit while idle -> stunned ~1.2s + HighlightKind.StunBoss.
            h.Wait(45);
            room = h.Room;
            room.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Boss = ActorAt(12, 13.0, 10);
            h.Engine.PlaceCast(room);
            h.Face(0, P(12, 13.0));
            h.Action(0, fire: true);
            h.Wait(15);
            Check.Eq(true, h.Room.Boss.Stunned >= h.Tick + ShowdownTuning.StunStaplerBossTicks - 15);
            Check.Eq(HighlightKind.StunBoss, h.View.Highlight);

            // 3. Locked Boss Seal MUST NOT be cancelled by StunStapler!
            var h2 = new Harness(null, 1, 0, explore: true);
            h2.Team[0].Position = h2.Map.Annex.Vending;
            h2.Action(0, KitKeys.Shop1);
            var r2 = h2.Room;
            r2.Snitch = new Manager();
            r2.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            r2.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            r2.Boss = new Manager
            {
                Position = P(12, 13.0),
                Aim = P(12, 16.0),
                Health = 12,
                Maximum = 12,
                Attack = Strike.Seal,
                WindUp = h2.Tick
            };
            h2.Engine.PlaceCast(r2);
            h2.Team[0].Position = P(12, 17.5);
            h2.Face(0, P(12, 13.0));
            // Fire 1 bullet (3-round burst hits 3 times, wait: damage=1 at hit 1, 2nd hit triggers interruptStep=2!).
            // Test with 1 single bullet hitting: at hit 1 (1 damage), Seal must NOT be cancelled by StunStapler!
            h2.Action(0, fire: true);
            h2.Wait(8);
            Check.Eq(Strike.Seal, h2.Room.Boss.Attack, "StunStapler never cancels locked Seal");
            Check.Eq(0, h2.Room.Boss.Stunned, "boss not tape-stunned during locked Seal");
            Console.WriteLine("OK ComboMod.StunStapler (deputy 2.4s freeze, boss 1.2s + DR, locked Seal preserved)");
        }

        private static void ComboModRicochetPanChainsMultipleRivals()
        {
            var h = new Harness(null, 1, 0, explore: true);
            // Kill 1-HP boss to get Pan, then buy Shop1 at Vending to unlock RicochetPan!
            var room = h.Room;
            room.Snitch = new Manager();
            room.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            room.Boss = ActorAt(12, 13.5, 1);
            h.Engine.PlaceCast(room);
            h.Team[0].Position = P(12, 16.0);
            h.Face(0, P(12, 13.5));
            h.Action(0, fire: true);
            h.Wait(38);
            h.Team[0].Position = h.Room.Boss.Position;
            h.Step();
            Check.Eq(Weapon.Pan, h.Kit0.Weapon);

            h.Team[0].Position = h.Map.Annex.Vending;
            h.Action(0, KitKeys.Shop1);
            Check.Eq(true, h.Kit0.HasMod(ComboMod.RicochetPan));

            // Place 3 enemies in a triangle (not collinear!) so only RicochetPan can chain-hit all of them!
            room = h.Room;
            room.Snitch = ActorAt(12, 13.0, 5);
            room.Left = new Deputy { Role = Role.Overtime, Body = ActorAt(14.5, 13.5, 5) };
            room.Right = new Deputy { Role = Role.Blame, Body = ActorAt(14.0, 16.5, 5) };
            room.Boss = new Manager();
            h.Engine.PlaceCast(room);
            h.Team[0].Position = P(12, 17.5);
            h.Face(0, P(12, 13.0));
            h.Wait(60);
            h.Action(0, fire: true);
            Check.Eq(true, h.View.ShotCount > 0 && h.View.Shot(0).Ricochet);
            h.Wait(45);
            int damaged = (h.Room.Snitch.Health < 5 ? 1 : 0) +
                (h.Room.Left.Body.Health < 5 ? 1 : 0) +
                (h.Room.Right.Body.Health < 5 ? 1 : 0);
            Check.Eq(true, damaged >= 2, "RicochetPan bounced to hit >= 2 non-collinear enemies, hit=" + damaged);
            Check.Eq(Mishap.Ricochet, h.Room.Clash);
            Check.Eq(HighlightKind.RicochetChain, h.View.Highlight);
            Console.WriteLine("OK ComboMod.RicochetPan (chained {0} enemies in one throw, Highlight={1} x{2})",
                damaged, h.View.Highlight, h.View.HighlightCount);
        }

        private static void ComboModRocketChairMultiRivalBash()
        {
            var h = new Harness(null, 1, 0, explore: true);
            h.Team[0].Position = h.Map.Annex.Vending;
            h.Action(0, KitKeys.Shop2); // unlocks RocketChair
            Check.Eq(true, h.Kit0.HasMod(ComboMod.RocketChair));

            // Stage two rivals in a straight line north of the chair!
            var room = h.Room;
            room.Snitch = ActorAt(12, 13.5, 6);
            room.Left = new Deputy { Role = Role.Overtime, Body = ActorAt(12, 11.0, 6) };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            room.Boss = new Manager();
            h.Engine.PlaceCast(room);

            h.Crowd[0].Position = P(12, 16.0);
            ChairSlide.Launch(ref h.Crowd[0], h.Tick + 1, 0, 0, true);
            h.Engine.MarkRocketChair(0, h.Tick + 1);
            Check.Eq(true, h.Crowd[0].Velocity.Length > 13.5, "RocketChair launch speed ~13.92 m/s");

            for (int t = 0; t < 40; ++t)
            {
                ChairSlide.Move(ref h.Crowd[0], h.Map, h.Tick + 1, true);
                h.Step();
            }
            Check.Eq(true, h.Room.Snitch.Health < 6 && h.Room.Left.Body.Health < 6,
                "RocketChair bashed BOTH rivals in a single launch");
            Check.Eq(Mishap.Rocket, h.Room.Clash);
            Check.Eq(HighlightKind.RocketStrike, h.View.Highlight);
            Console.WriteLine("OK ComboMod.RocketChair (13.92 m/s launch, multi-rival bash x{0})", h.View.HighlightCount);
        }

        private static void ComboModJetCartBoostAndFoamSlow()
        {
            // Live OfficeSimulation in Free Explore: buy RocketChair + JetCart at Vending, drive cart, hit Shift (Shop3)!
            var sim = OfficeSimulation.Open(TowerPlan.FreeExplore(), 9040);
            int seq = 0;
            Action<PlanPoint> walkTo = delegate(PlanPoint goal)
            {
                for (int t = 0; t < 500; ++t)
                {
                    var p = sim.Player(0);
                    var d = goal - p.Position;
                    if (d.Length < .08) break;
                    var cmd = new PlayerIntent(sim.Current.RoundId, 0, ++seq);
                    double yaw = Math.Atan2(d.X, -d.Y);
                    cmd.YawDelta = GroundMotion.Wrap(yaw - p.Yaw);
                    cmd.Forward = Math.Min(1, d.Length / .09);
                    sim.Tick(new[] { cmd });
                }
            };
            // Walk to Vending (20.35, 1.65) and buy Shop2 twice -> RocketChair + JetCart.
            walkTo(P(12, 5));
            walkTo(P(20.0, 5));
            walkTo(P(20.0, 2.5));
            sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { Kit = KitKeys.Shop2 } });
            sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) });
            sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { Kit = KitKeys.Shop2 } });
            Check.Eq(true, sim.Effects.Showdown.Kit(0).HasMod(ComboMod.JetCart));

            // Walk back to Cart, grab handle, turn north, trigger JetCart with Shop3 (Shift while driving)!
            walkTo(P(20.0, 5));
            walkTo(P(12, 5));
            walkTo(P(12, 14.96));
            walkTo(sim.Cart.Trail);
            sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) {
                GrabPressed = true, GrabHeld = true, YawDelta = GroundMotion.Wrap(-sim.Player(0).Yaw) } });
            Check.Eq("cart", sim.Current.Holders[0]);

            // Trigger JetCart burst with Shop3 while driving north.
            sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { GrabHeld = true, Forward = 1, Kit = KitKeys.Shop3 } });
            Check.Eq(Bulletin.JetBoost, sim.Effects.Showdown.Kit(0).Story);
            Check.Eq(true, sim.Effects.Showdown.Kit(0).JetUntil > sim.Current.Tick);
            double peakSpeed = 0;
            for (int t = 0; t < 40; ++t)
            {
                sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { GrabHeld = true, Forward = 1 } });
                peakSpeed = Math.Max(peakSpeed, sim.Cart.Speed);
            }
            Check.Eq(true, peakSpeed > 6.8, "JetCart boosted cart speed well above 5.2 m/s, got " + peakSpeed);

            // Also verify trailing foam trips rivals behind cart in Harness!
            var bare = new Round(Shifts.Create("W1", "K", 1), 9045);
            var g = new Frame(9045, 1);
            g.Inputs.Add(new RoundInput(0, HandAction.Grab, "cart"));
            var heldSnap = bare.Step(g);
            var h = new Harness(null, 1, 0, explore: true);
            h.Team[0].Position = h.Map.Annex.Vending;
            h.Action(0, KitKeys.Shop2);
            h.Action(0, KitKeys.Shop2);
            var room = h.Room;
            room.Snitch = ActorAt(12, 16.0, 3);
            room.Boss = new Manager();
            room.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            h.Engine.PlaceCast(room);
            h.Cart.Floor = 0;
            h.Cart.Position = P(12, 14.5);
            h.Cart.Yaw = 0; // facing north -> foam trails south around (12, 15.9)
            h.Team[0].Position = h.Cart.Trail;
            var boostCmd = new PlayerIntent[1];
            boostCmd[0].Kit = KitKeys.Shop3;
            h.Engine.Step(heldSnap, boostCmd, 1, h.Cart);
            Check.Eq(Mishap.Foam, h.Room.Clash, "JetCart foam tripped trailing snitch");
            Check.Eq(true, h.Room.Snitch.Stunned > heldSnap.Tick);
            Check.Eq(HighlightKind.JetDrift, h.View.Highlight);
            Console.WriteLine("OK ComboMod.JetCart (peakSpeed={0:F2} m/s + trailing foam slow + JetDrift highlight)", peakSpeed);
        }

        private static void CrossFloorLeaveApprovalBoostsRemoteTeammates()
        {
            var h = new Harness(new[] { 3, 8, 12, 16 }, crew: 2);
            // Player 0 stands on Floor 0 Form; Player 1 is on Floor 1!
            h.Team[1].Floor = 1;
            h.Team[1].Position = P(12, 14);
            h.Team[0].Position = h.Map.Annex.Form;
            int start = h.Tick;
            while (!h.Room.Approved && h.Tick - start < 400)
            {
                if (h.Room.Boss.Attack == Strike.Seal && h.Room.Boss.Aim.DistanceTo(h.Map.Annex.Form) <= AnnexPlan.SignRadius)
                    h.Team[0].Position = P(12.85, 17.1);
                h.Step(null, 3);
            }
            Check.Eq(true, h.Room.Approved, "leave approved on floor 0");
            Check.Eq(Bulletin.Approved, h.View.Kit(0).Story);
            Check.Eq(ShowdownTuning.CoinLeaveApproval, h.View.Kit(0).Coins);
            Check.Eq(Bulletin.CrossHelp, h.View.Kit(1).Story, "remote teammate receives CrossHelp notice");
            Check.Eq(true, h.View.Kit(1).BoostUntil >= h.Tick + ShowdownTuning.CrossFloorHelpTicks - 1,
                "remote teammate receives 5s speed boost");
            Console.WriteLine("OK Cross-floor leave approval (+60 coins local + 5s CrossHelp boost for Floor 1 teammate)");
        }

        private static void BigEventTeamBuildingBoostsSpeedSofaAndCoins()
        {
            var h = new Harness(new[] { 12, 3, 8, 16 }); // 12F main toy is Sofa!
            h.Engine.TriggerBigEvent(BigEventKind.TeamBuilding);
            h.Step();
            Check.Eq(BigEventKind.TeamBuilding, h.View.BigEvent);
            Check.Eq(true, h.View.EventActive(h.Tick));
            Check.Eq(Bulletin.EventParty, h.Kit0.Story);
            Check.Eq(true, h.Kit0.BoostUntil > h.Tick, "TeamBuilding grants speed boost");
            Check.Eq(true, h.Engine.Scale(0, h.Tick) >= 1.199);

            // 1.5x coin multiplier during TeamBuilding.
            h.Engine.AwardCoins(0, 100, 10);
            Check.Eq(150, h.Kit0.Coins, "TeamBuilding multiplies coins x1.5");

            // Sofa bounce amplification during TeamBuilding.
            var map = h.Map;
            var motion = new PassengerMotion(h.Crowd.Length, h.Sim.Layout);
            var riderA = h.Crowd[0];
            riderA.Position = map.Toys[0].Center;
            ChairSlide.Launch(ref riderA, h.Tick, 0, 0);
            var blocked = new bool[1];
            motion.Move(0, ref riderA, h.Sim.Current, h.Cart, h.Team, h.Active, blocked, false, h.Engine);
            Check.Eq(true, riderA.Velocity.Length > 13.5, "TeamBuilding amplifies sofa bounce > 13.5 m/s, got " + riderA.Velocity.Length);
            Console.WriteLine("OK BigEvent.TeamBuilding (boost + 1.5x coins + sofa bounce {0:F2} m/s)", riderA.Velocity.Length);
        }

        private static void BigEventFireDrillFastLiftAndRivalScatter()
        {
            // 1. Rival scatter away from player during FireDrill.
            var h = new Harness(new[] { 3, 8, 12, 16 });
            var room = h.Room;
            room.Snitch = ActorAt(12, 12.0, 2, ready: 0);
            room.Boss = new Manager();
            room.Left = new Deputy { Role = Role.Overtime, Body = ActorAt(12, 16.5, 3, ready: 0) };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            h.Engine.PlaceCast(room);
            h.Team[0].Position = P(12, 14.0);
            double snitchDist0 = h.Room.Snitch.Position.DistanceTo(h.Team[0].Position);
            double deputyDist0 = h.Room.Left.Body.Position.DistanceTo(h.Team[0].Position);
            h.Engine.TriggerBigEvent(BigEventKind.FireDrill);
            h.Wait(20);
            Check.Eq(BigEventKind.FireDrill, h.View.BigEvent);
            Check.Eq(Bulletin.EventDrill, h.Kit0.Story);
            Check.Eq(true, h.Engine.FastLift(h.Tick));
            Check.Eq(true, h.Room.Snitch.Position.DistanceTo(h.Team[0].Position) > snitchDist0 + .5,
                "Snitch scattered away during FireDrill");
            Check.Eq(true, h.Room.Left.Body.Position.DistanceTo(h.Team[0].Position) > deputyDist0 + .5,
                "Deputy scattered away during FireDrill");

            // 2. LiftRide fast duration (18 ticks instead of 35) when fastLift = true!
            var layout = h.Sim.Layout;
            var ride = new LiftRide();
            var people = new[] { new PlayerBody { Floor = 0, Position = P(16.8, 2.4) } };
            var cart = h.Cart;
            bool rel;
            var cmd = new PlayerIntent(h.Sim.Current.RoundId, 0, 1) { LiftPressed = true };
            ride.Advance(0, layout, h.Sim.Current, people, ref cmd, ref cart, out rel, fastLift: true);
            Check.Eq(LiftRide.FastDuration - 1, people[0].RideTicks, "FireDrill starts 18-tick fast lift");
            int ticks = 1;
            while (people[0].RideTicks > 0)
            {
                cmd = new PlayerIntent(h.Sim.Current.RoundId, 0, ++ticks);
                ride.Advance(0, layout, h.Sim.Current, people, ref cmd, ref cart, out rel, fastLift: true);
            }
            Check.Eq(LiftRide.FastDuration, ticks, "Fast lift completed in exactly 18 ticks");
            Check.Eq(1, people[0].Floor);
            Console.WriteLine("OK BigEvent.FireDrill (18-tick fast lift + rival scatter)");
        }

        private static void BigEventYearEndAuditAndKpiDirectorBoss()
        {
            var h = new Harness(new[] { 1, 28, 50, 3 }, crew: 2);
            var room = h.Room;
            room.Snitch = new Manager();
            room.Boss = new Manager();
            room.Left = new Deputy { Role = Role.Overtime, Body = new Manager() };
            room.Right = new Deputy { Role = Role.Blame, Body = new Manager() };
            h.Engine.PlaceCast(room);
            h.Team[0].Position = P(12, 16.5);
            h.Team[1].Position = P(12, 2.0); // sheltered

            h.Engine.TriggerBigEvent(BigEventKind.YearEndAudit);
            h.Step();
            Check.Eq(BigEventKind.YearEndAudit, h.View.BigEvent);
            Check.Eq(0, h.View.DirectorFloor);
            Check.Eq(ShowdownTuning.DirectorBaseHealth + 2, h.View.Director.Maximum, "2p Director HP = 10");
            Check.Eq(Bulletin.DirectorIn, h.Kit0.Story);

            // 1. Wait for Director's first attack: Strike.Laser (3-beam fan!).
            int start = h.Tick;
            while (h.View.Director.Attack != Strike.Laser && h.Tick - start < 200) h.Step();
            Check.Eq(Strike.Laser, h.View.Director.Attack, "Director winds up Laser first");
            int laserImpact = h.View.Director.ImpactAt;
            h.Wait(laserImpact - h.Tick);
            int laserShots = 0;
            for (int i = 0; i < h.View.ShotCount; ++i)
                if (h.View.Shot(i).Laser) ++laserShots;
            Check.Eq(3, laserShots, "Director fires 3-beam Laser fan");

            // 2. Move within Audit radius with Bubble shield -> Director alternates to Strike.Audit and Bubble reflects 2 dmg!
            h.Wait(80);
            int hpBeforeAudit = h.View.Director.Health;
            h.Team[0].Position = h.View.Director.Position + P(0, 2.2);
            while (h.View.Director.Attack != Strike.Audit && h.Tick < 600) h.Step();
            Check.Eq(Strike.Audit, h.View.Director.Attack, "Director alternates to Audit wave");
            // Give player Bubble shield right before Audit impact to verify reflection!
            var guardRoom = h.Room;
            guardRoom.Item = Supply.Bubble;
            h.Engine.PlaceCast(guardRoom);
            var savedPos = h.Team[0].Position;
            h.Team[0].Position = h.Map.Annex.Tool;
            h.Step();
            h.Team[0].Position = savedPos;
            h.Action(0, KitKeys.Tool);
            Check.Eq(true, h.Kit0.GuardUntil > h.Tick);
            h.Wait(h.View.Director.ImpactAt - h.Tick);
            Check.Eq(hpBeforeAudit - 2, h.View.Director.Health, "Bubble shield reflected Audit wave for 2 damage");
            Check.Eq(Bulletin.Rebound, h.Kit0.Story);

            // 3. Defeat KPI Director -> +200 Coins, unlocks Pan, Bulletin.DirectorDown, HighlightKind.DirectorDown!
            int coinsBefore = h.Kit0.Coins;
            h.Team[0].Position = h.View.Director.Position + P(0, 3.0);
            for (int volley = 0; volley < 25 && h.View.Director.Alive; ++volley)
            {
                h.Face(0, h.View.Director.Position);
                h.Action(0, fire: true);
                h.Wait(20);
            }
            Check.Eq(false, h.View.Director.Alive, "KPI Director defeated");
            Check.Eq(true, h.Kit0.Coins >= coinsBefore + ShowdownTuning.CoinDirectorDown, "+200 coins base reward (scaled by Style rank)");
            Check.Eq(Weapon.Pan, h.Kit0.Weapon, "Director drop unlocks Golden Pan");
            Check.Eq(Bulletin.DirectorDown, h.Kit0.Story);
            Check.Eq(HighlightKind.DirectorDown, h.View.Highlight);
            Console.WriteLine("OK BigEvent.YearEndAudit & KPI Director (Laser 3-fan + Audit reflect + defeat +200 coins + Pan)");
        }

        private static void NaturalMidRunEventAndRehearsalSuppression()
        {
            // Ranked shift triggers a deterministic BigEvent at tick 1750.
            var ranked = OfficeSimulation.Open(CustomShift(new[] { 1, 28, 50, 3 }), 9080);
            for (int t = 0; t < 1749; ++t) ranked.Tick(null);
            Check.Eq(BigEventKind.None, ranked.Effects.Showdown.BigEvent);
            ranked.Tick(null);
            Check.Eq(true, ranked.Effects.Showdown.BigEvent != BigEventKind.None, "ranked shift triggers BigEvent at tick 1750");
            Check.Eq(1750, ranked.Effects.Showdown.EventAt);

            // Studio Rehearsal must NEVER auto-trigger a BigEvent.
            var rehearsal = OfficeSimulation.Open(TowerPlan.StudioRehearsal(), 9081);
            for (int t = 0; t < 1800; ++t) rehearsal.Tick(null);
            Check.Eq(BigEventKind.None, rehearsal.Effects.Showdown.BigEvent, "StudioRehearsal suppresses BigEvents");
            Console.WriteLine("OK mid-run deterministic BigEvent ({0} @1750) + StudioRehearsal suppression",
                ranked.Effects.Showdown.BigEvent);
        }

        private static void CareerBookProgressionAndDurableRecovery()
        {
            string root = Path.GetFullPath("career09-" + Guid.NewGuid().ToString("N"));
            var profile = new PlayerProfile(root);
            var career = profile.Career;
            Check.Eq(0, career.LifetimeCoins);
            Check.Eq(0, career.AvailableCoins);
            Check.Eq(0, career.VisitedFloorCount());
            Check.Eq(0, career.DiscoveredModCount());
            Check.Eq(null, career.ActiveTitleOrNull());
            Check.Eq(false, career.BuyOrEquipSkin(1), "cannot buy skin with 0 coins");

            // Record runs visiting all 9 floors and all 4 combo mods.
            int allNineMask = 0;
            foreach (int num in TowerFloor.Numbers)
            {
                int bit = CareerBook.FloorBit(num);
                Check.Eq(true, bit >= 0);
                allNineMask |= 1 << bit;
            }
            Check.Eq(true, career.RecordRun(500, 4, 2, 1, allNineMask, 15));
            Check.Eq(500, career.LifetimeCoins);
            Check.Eq(500, career.AvailableCoins);
            Check.Eq(4, career.TotalDelivered);
            Check.Eq(2, career.TotalApprovals);
            Check.Eq(1, career.TotalDirectors);
            Check.Eq(9, career.VisitedFloorCount());
            Check.Eq(4, career.DiscoveredModCount());

            // Buy & equip skin 1 (220 coins) and title 0 (180 coins) -> 100 coins left.
            Check.Eq(true, career.BuyOrEquipSkin(1));
            Check.Eq(280, career.AvailableCoins);
            Check.Eq(CareerBook.Skins[1].Name, career.ActiveSkin().Name);
            Check.Eq(true, career.BuyOrEquipTitle(0));
            Check.Eq(100, career.AvailableCoins);
            Check.Eq(CareerBook.Titles[0].Name, career.ActiveTitleOrNull());

            // Reload from disk.
            var reloaded = new PlayerProfile(root).Career;
            Check.Eq(500, reloaded.LifetimeCoins);
            Check.Eq(100, reloaded.AvailableCoins);
            Check.Eq(1, reloaded.EquippedSkin);
            Check.Eq(0, reloaded.EquippedTitle);
            Check.Eq(9, reloaded.VisitedFloorCount());
            Check.Eq(4, reloaded.DiscoveredModCount());

            // Corrupt primary while .bak is valid -> recovers from .bak and quarantines corrupt primary on save!
            string primary = Path.Combine(root, "career-v1.txt");
            string bak = primary + ".bak";
            Check.Eq(true, File.Exists(primary) && File.Exists(bak), "career file and .bak both exist");
            File.WriteAllText(primary, "career1|CORRUPT|BAD");
            var recovered = new PlayerProfile(root).Career;
            Check.Eq(false, recovered.Unsaved, "valid .bak recovers career");
            Check.Eq(500, recovered.LifetimeCoins);
            Check.Eq(true, recovered.RecordRun(50, 1, 0, 0, 0, 0));
            Check.Eq(550, new PlayerProfile(root).Career.LifetimeCoins);
            Check.Eq(1, Directory.GetFiles(root, "career-v1.txt.damaged-*").Length, "corrupt primary quarantined");
            Console.WriteLine("OK CareerBook (coins, 9-floor/4-mod tracking, skins/titles, .bak recovery & quarantine)");
        }
    }
}
