using System;
using System.Collections.Generic;
using System.IO;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class TowerMoveCase
    {
        public static void Run()
        {
            AllFourPlayersCanStepAwayFromTheRealCart();
            DifferentLayoutsShareNeitherWallsNorVisits();
            DifferentFloorsShareNeitherHandsNorRadios();
            CallerRunsAroundTheRackBackToItsActualDesk();
            LongReturnKeepsWalkingAfterTheBriefLock();
            PhoneReturnCancelsThePreviousCartEjection();
            LocalIncidentsDoNotReachAnotherFloor();
            TheOtherFloorsCartCannotCatchTheIncidentOrARider();
            TheAbandonedFloorKeepsRunning();
            TwoSimultaneousStampsDoNotCountAsATwoSeater();
            SinglePlayerCanSkipTheNearestAndFinishAtAnotherPanel();
            RemoteTeammateCanCancelTheHostsVote();
        }

        private static double Clearance(CartBody cart, PlayerBody player)
        {
            var d = player.Position - cart.Position;
            var x = PlanPoint.Right(cart.Yaw);
            var y = PlanPoint.Forward(cart.Yaw);
            double dx = Math.Max(0, Math.Abs(x.X * d.X + x.Y * d.Y) - OfficeLayout.CartWidth / 2);
            double dy = Math.Max(0, Math.Abs(y.X * d.X + y.Y * d.Y) - OfficeLayout.CartDepth / 2);
            return Math.Sqrt(dx * dx + dy * dy) - OfficeLayout.PlayerRadius;
        }

        private static void AllFourPlayersCanStepAwayFromTheRealCart()
        {
            var deck = Deck.ForTower(Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv")), 12304);
            var seen = new HashSet<string>();
            double min = double.MaxValue;
            for (int draw = 0; draw < 8192 && seen.Count < 144; ++draw)
            {
                var shift = deck.Draw(4);
                var f = shift.Tower.Floors[0];
                if (!seen.Add(f.Number + "/" + f.Layout + f.MainVariant + f.SecondKind + f.SecondVariant)) continue;
                var sim = OfficeSimulation.Open(shift, 303);
                var start = new PlanPoint[4];
                for (int i = 0; i < 4; ++i)
                {
                    var player = sim.Player(i);
                    start[i] = player.Position;
                    double gap = Clearance(sim.Cart, player);
                    min = Math.Min(gap, min);
                    Check.Eq(true, gap > 0, "spawn overlap with cart, player " + i);
                    for (int j = 0; j < i; ++j)
                        Check.Eq(true, start[j].DistanceTo(start[i]) > 2 * OfficeLayout.PlayerRadius);
                }
                for (int t = 1; t <= 8; ++t)
                {
                    var input = new PlayerIntent[4];
                    for (int i = 0; i < 4; ++i) input[i] = new PlayerIntent(303, i, t) { Forward = 1 };
                    sim.Tick(input);
                    for (int i = 0; i < 4; ++i)
                    {
                        Route.Near(.09 * t, start[i].DistanceTo(sim.Player(i).Position));
                        Check.Eq(true, Clearance(sim.Cart, sim.Player(i)) > 0);
                    }
                }
            }
            Check.Eq(144, seen.Count);
            Console.WriteLine("4-player openings={0}, minimum actual cart clearance={1:F4}m", seen.Count, min);
        }

        private static void DifferentLayoutsShareNeitherWallsNorVisits()
        {
            var a = new TowerWalk();
            var b = new TowerWalk(layout: 1);
            Check.Eq(new PlanPoint(-6, 6), a.Sim.Passenger(1).Position, "08F parcel desk");
            Check.Eq(1, a.Sim.Passenger(1).Floor);
            a.Walk(12, 8);
            b.Walk(12, 8);
            a.Face(Math.PI / 2);
            b.Face(Math.PI / 2);
            for (int i = 0; i < 165; ++i)
            {
                var command = a.Input();
                command.Forward = 1;
                a.Sim.Tick(new[] { command });
                b.Sim.Tick(new[] { command });
            }
            Route.Near(22.64, a.Sim.Player(0).Position.X, "blocked by the east queue");
            Route.Near(26.85, b.Sim.Player(0).Position.X, "east queue moved west");
            b.Walk(12, 8);
            b.Blue();
            b.Ride();
            Check.Eq(1, a.Sim.Effects.Tower.VisitedMask);
            Check.Eq(3, b.Sim.Effects.Tower.VisitedMask);
            var classic = new Route().Sim;
            Check.Eq(null, classic.Layout);
            Check.Eq(null, classic.Effects.Tower);
            Check.Eq(0, classic.Player(0).Floor);
        }

        private static void DifferentFloorsShareNeitherHandsNorRadios()
        {
            var w = new TowerWalk(2, "M");
            var sim = w.Sim;
            w.Blue(1);
            w.Ride(1);
            w.Walk(16.8, 5, 1);
            w.Walk(12, 5, 1);
            w.Walk(12, 12, 1);
            sim.Tick(new[] { w.GrabAt(sim.Passenger(0).Position, 1) });
            int crossFloorGrabs = w.State.Holders.Count;
            Check.Eq(0, w.State.Holders.Count);
            w.Walk(13.8, 14.96, 1);
            sim.Tick(new[] { w.GrabAt(sim.Cart.Handle, 1) });
            crossFloorGrabs += w.State.Holders.Count;
            Check.Eq(0, w.State.Holders.Count);
            Check.Eq(false, sim.Player(1).Focus.CanRecover);
            Check.Eq("", sim.Effects.GearHint(sim.Player(1)));
            for (int i = 0; i < 65; ++i)
            {
                var recover = w.Input(1);
                recover.RecoverHeld = true;
                sim.Tick(new[] { recover });
            }
            Check.Eq(0, sim.Cart.RecoveryCooldown);
            Check.Eq(0, sim.Player(1).RecoveryTicks);
            w.Walk(12, 10, 1);
            w.Walk(12, 12);
            w.Grab(0);
            w.Face(0);
            w.Walk(12, 10);
            Check.Eq(IncidentPhase.Warning, w.State.Incident.Phase);
            Check.Eq(0, sim.Effects.Tower.IncidentFloor);
            Check.Eq(null, sim.Player(1).Focus.UseTarget);
            Check.Eq("A", sim.Player(0).Focus.UseTarget);
            Check.Eq(true, sim.Player(1).Position.DistanceTo(sim.Passenger(0).Position) < 2.4);
            var remote = w.Input(1);
            remote.UseHeld = true;
            sim.Tick(new[] { remote });
            Check.Eq(IncidentPhase.Warning, w.State.Incident.Phase);
            var local = w.Input();
            local.UseHeld = true;
            sim.Tick(new[] { local });
            Check.Eq(Effect.Cancelled, w.State.Incident.Effect);
            Check.Eq("A", w.State.Holders[0]);
            w.Walk(12, 3.15);
            w.Wait(80);
            w.ParcelPickup(1);
            w.ParcelToHall(1);
            Check.Eq("A", w.State.Incident.Target, "the second floor cannot start a second event");
            Check.Eq(IncidentPhase.Cancelled, w.State.Incident.Phase);
            Check.Eq(1, w.Triggers);
            Console.WriteLine("crossFloorGrabs={0} triggerCount={1}", crossFloorGrabs, w.Triggers);
        }

        private static void CallerRunsAroundTheRackBackToItsActualDesk()
        {
            var w = new TowerWalk(1, "M");
            w.Blue();
            w.Ride();
            w.ParcelPickup();
            Check.Eq(IncidentPhase.Idle, w.State.Incident.Phase);
            w.Walk(-6, 3.5);
            Check.Eq(IncidentPhase.Idle, w.State.Incident.Phase, "still within two metres");
            w.Walk(-6, 2);
            w.Walk(-.8, 2);
            Check.Eq(IncidentPhase.Warning, w.State.Incident.Phase);
            Check.Eq(1, w.Sim.Effects.Tower.IncidentFloor);
            w.Wait(w.State.Incident.WarningRemaining);
            Check.Eq(Effect.Return, w.State.Incident.Effect);
            Check.Eq(0, w.State.Holders.Count);
            var map = w.Sim.Layout.For(1);
            var home = new PlanPoint(-6, 6);
            var prev = w.Sim.Passenger(1).Position;
            Check.Eq(false, map.Visible(prev, home), "the parcel rack is in the way");
            int ticks = 0;
            while (w.State.Returns.ContainsKey("B") && ++ticks < 300)
            {
                w.Wait(1);
                var next = w.Sim.Passenger(1).Position;
                Check.Eq(true, map.CanPass(prev, next, .32));
                Check.Eq(true, prev.DistanceTo(next) <= .072001);
                prev = next;
            }
            Route.Near(0, prev.DistanceTo(home));
            Check.Eq(0, w.State.Returns.Count);
            Console.WriteLine("08F return B around rack to {0}, ticks={1}", prev, ticks);
        }

        private static void LongReturnKeepsWalkingAfterTheBriefLock()
        {
            // Feed a distant legal starting point to the real return motor and clock.
            var w = new TowerWalk(1, "M");
            var layout = w.Sim.Layout;
            var rider = w.Sim.Passenger(1);
            rider.Position = new PlanPoint(28, 25);
            var origins = new[] { new SpawnPoint(10, 12), new SpawnPoint(-6, 6, 1),
                new SpawnPoint(-3, 8.25, 2), new SpawnPoint(7, 25.5, 3) };
            var round = new Round(w.Shift, 42, origins);
            origins[1] = new SpawnPoint(28, 25, 1);
            var motion = new PassengerMotion(4, layout);
            var people = new[] { new PlayerBody { Floor = 1 } };
            var active = new[] { true };
            var blocked = new[] { false };
            for (int t = 1; t <= 201; ++t)
            {
                var frame = new Frame(42, t) { PlayerFloors = new[] { 1 } };
                frame.Passengers.Add(rider.Sample());
                if (t == 1) frame.Inputs.Add(new RoundInput(0, HandAction.Grab, "B"));
                round.Step(frame);
            }
            Check.Eq(Effect.Return, round.Current.Incident.Effect);
            int steps = 0;
            double length = 0;
            while (round.Current.Returns.ContainsKey("B") && ++steps < 1200)
            {
                var prev = rider.Position;
                var frame = new Frame(42, round.Current.Tick + 1);
                frame.Passengers.Add(motion.Move(1, ref rider, round.Current, w.Sim.Cart,
                    people, active, blocked, false));
                round.Step(frame);
                double distance = prev.DistanceTo(rider.Position);
                length += distance;
                Check.Eq(true, distance <= .072001 && layout.For(1).CanPass(prev, rider.Position, .32));
                if (steps == 300) Check.Eq(0, round.Current.Returns["B"].LockTicks);
            }
            Check.Eq(true, steps > 300 && steps < 1200);
            Route.Near(0, rider.Position.DistanceTo(new PlanPoint(-6, 6)));
            Console.WriteLine("08F distant return B (28,25) -> (-6,6), steps={0}, metres={1:F2}", steps, length);
        }

        private static void PhoneReturnCancelsThePreviousCartEjection()
        {
            var w = new TowerWalk(1, "M");
            w.Walk(12, 12);
            w.Grab(0);
            w.Face(Math.PI / 2);
            w.Walk(12.4, 13.8);
            w.Wait(35);
            w.Sim.Tick(new[] { w.Release() });
            Check.Eq("A", w.State.Seats[0]);
            w.Walk(13.8, 14.96);
            w.Sim.Tick(new[] { w.GrabAt(w.Sim.Cart.Handle) });
            Check.Eq("cart", w.State.Holders[0]);
            // Eighteen straight steps, then 23 turning steps on the K cart.
            // The final turn is one tick before the phone wins.
            w.Wait(w.State.Incident.WarningRemaining - 42);
            for (int step = 0; step < 41; ++step)
            {
                var command = w.Input();
                command.Forward = 1;
                if (step >= 18) command.Strafe = 1;
                w.Sim.Tick(new[] { command });
            }
            Check.Eq(1, w.State.Incident.WarningRemaining);
            Check.Eq("A", w.State.Slip.DroppedId);
            int dropped = w.State.Tick;
            w.Wait(1);
            Check.Eq(Effect.Return, w.State.Incident.Effect);
            var home = new PlanPoint(10, 12);
            for (int i = 0; i < 300 && w.Sim.Passenger(0).Position.DistanceTo(home) > 1e-6; ++i) w.Wait(1);
            Route.Near(0, w.Sim.Passenger(0).Position.DistanceTo(home), "arrived at own desk");
            w.Wait(50);
            Route.Near(0, w.Sim.Passenger(0).Position.DistanceTo(home), "no old slide after phone return");
            Check.Eq(0, w.State.Returns.Count);
            Route.Near(0, w.Sim.Passenger(0).Velocity.Length);
            Console.WriteLine("dropped={0} return={1} desk after 50 more steps={2}",
                dropped, dropped + 1, w.Sim.Passenger(0).Position);
        }

        private static void LocalIncidentsDoNotReachAnotherFloor()
        {
            foreach (string hazard in new[] { "W", "T" })
            {
                var w = new TowerWalk(2, hazard);
                w.Blue(1);
                w.Ride(1);
                w.Walk(16.8, 8, 1);
                w.Walk(4, 8, 1);
                w.Walk(12, 12);
                w.Grab(0);
                w.Face(0);
                w.Walk(12, 10);
                w.Wait(w.State.Incident.WarningRemaining);
                var fx = w.Sim.Effects;
                Check.Eq(IncidentPhase.Active, w.State.Incident.Phase);
                Check.Eq(false, fx.Waxed(new PlanPoint(16, 8), 1));
                Check.Eq(hazard == "W", fx.Waxed(new PlanPoint(16, 8), 0));
                Check.Eq(hazard == "T", fx.Chair(0, 0).Visible);
                Check.Eq(false, fx.Chair(0, 1).Visible);
                Check.Eq(null, w.Sim.Player(1).Focus.UseTarget);
                Check.Eq(0d, fx.DirectionFrom(w.Sim.Player(1)));
                var press = w.Input(1);
                press.UseHeld = true;
                w.Sim.Tick(new[] { press });
                Check.Eq(IncidentPhase.Active, w.State.Incident.Phase);
            }
        }

        private static void TheOtherFloorsCartCannotCatchTheIncidentOrARider()
        {
            var w = new TowerWalk(2, "W");
            w.ParkInBlue(1);
            w.Ride(1);
            w.BringNearToBlue();
            Check.Eq(true, w.Sim.Passenger(0).Position.DistanceTo(w.Sim.Cart.Position) < 1.25);
            Check.Eq(HandAction.Release, w.Sim.Player(0).Focus.Hand);
            w.Sim.Tick(new[] { w.Release() });
            Check.Eq(null, w.State.Seats[0]);
            Check.Eq(false, w.State.Holders.ContainsKey(0));
            w.Roll(3.2, 1);
            for (int i = 0; i < 31; ++i)
            {
                var go = w.Input(1);
                go.Forward = 1;
                w.Sim.Tick(new[] { go });
            }
            var before = w.Sim.Cart;
            Check.Eq(true, w.Sim.Effects.Waxed(before.Position, 0));
            for (int i = 0; i < 35; ++i)
            {
                var brake = w.Input(1);
                brake.Brake = true;
                w.Sim.Tick(new[] { brake });
            }
            Route.Near(1.125 * before.Speed * before.Speed / (5.2 * 5.2),
                w.Sim.Cart.Position.DistanceTo(before.Position), "dry braking on 08F");

            var t = new TowerWalk(2, "T");
            t.ParkInBlue(1);
            t.Ride(1);
            t.Roll(5.55, 1);
            t.Walk(12, 12);
            t.Grab(0);
            t.Face(0);
            t.Walk(12, 10);
            t.Wait(t.State.Incident.WarningRemaining);
            Route.Near(8, t.Sim.Cart.Position.Y);
            for (int i = 0; i < 300; ++i)
            {
                t.Wait(1);
                Check.Eq(0d, t.Sim.Cart.Nudge, "03F train cannot hit 08F cart");
            }
        }

        private static void TheAbandonedFloorKeepsRunning()
        {
            var w = new TowerWalk(1, "M");
            w.Walk(12, 12);
            w.Grab(0);
            w.Face(0);
            w.Walk(12, 5);
            w.Sim.Tick(new[] { w.Release() });
            w.Blue();
            w.Ride();
            Check.Eq(true, w.State.Returns.ContainsKey("A"));
            Check.Eq(1, w.Sim.Player(0).Floor);
            Check.Eq(0, w.Sim.Passenger(0).Floor);
            w.Wait(145);
            Check.Eq(0, w.State.Returns.Count);
            Route.Near(0, w.Sim.Passenger(0).Position.DistanceTo(new PlanPoint(10, 12)));
        }

        private static void TwoSimultaneousStampsDoNotCountAsATwoSeater()
        {
            var w = new TowerWalk(2);
            w.Blue(1);
            w.Ride(1);
            w.ParcelPickup(1);
            w.ParcelToHall(1);
            w.Walk(12, 12);
            w.Grab(0);
            w.Face(0);
            w.Walk(12, 5);
            w.Wait(60);
            var panel = new PlanPoint(12, 3.15);
            for (int i = 0; i < 36; ++i) w.Sim.Tick(new[] { w.Towards(panel), w.Towards(panel, 1) });
            w.Sim.Tick(new[] { w.Release(), w.Release(1) });
            for (int i = 0; i < 55 && w.State.Stamped.Count == 0; ++i) w.Wait(1);
            Check.Eq(2, w.State.Stamped.Count);
            Check.Eq(200, w.State.Points);
            Check.Eq(false, w.State.Highlights.Contains("一次送达两位"));
            Check.Eq(1, w.Sim.Effects.Tower.Remaining(0));
            Check.Eq(0, w.Sim.Effects.Tower.Remaining(1));
        }

        private static void DeliverThreeAndUseTheFarPanel(TowerWalk w)
        {
            w.Blue();
            w.Ride();
            w.ParcelPickup();
            w.ParcelToHall();
            w.FinishDelivery(1);
            w.Blue();
            w.Ride();
            w.Walk(16.8, 8.25);
            w.Walk(-1.6, 8.25);
            w.Grab(2);
            w.Walk(12, 8.25);
            w.FinishDelivery(2);
            w.Blue();
            w.Ride();
            w.Walk(16.8, 5);
            w.Walk(12, 5);
            w.Walk(12, 17.5);
            w.Walk(7, 17.5);
            w.Walk(7, 24.1);
            w.Grab(3);
            w.Walk(7, 17.5);
            w.Walk(12, 17.5);
            w.FinishDelivery(3);
            Check.Eq(true, w.State.Passed);
            Check.Eq(3, w.Sim.Player(0).Floor);
            Check.Eq(true, w.Sim.Player(0).Focus.AtPanel);
            for (int i = 0; i < 50; ++i)
            {
                var use = w.Input();
                use.UseHeld = true;
                w.Sim.Tick(new[] { use });
            }
        }

        private static void SinglePlayerCanSkipTheNearestAndFinishAtAnotherPanel()
        {
            var w = new TowerWalk();
            DeliverThreeAndUseTheFarPanel(w);
            Check.Eq(1, w.Sim.Effects.Tower.Remaining(0));
            Check.Eq(true, w.Sim.Passenger(0).Active);
            Check.Eq(RoundEnd.ClockOut, w.State.Reason);
            Check.Eq(300, w.State.Points);
            Check.Eq(3, w.State.Delivered.Count);
            Console.WriteLine("solo B/C/D, A stays on 03F; {0} ticks = {1:F2}s, left={2:F2}s",
                w.State.Tick, w.State.Tick / 50d, w.State.Remaining / 50d);
        }

        private static void RemoteTeammateCanCancelTheHostsVote()
        {
            var w = new TowerWalk(2);
            w.Blue(1);
            w.Walk(12, 12);
            w.Grab(0);
            w.Face(0);
            w.Walk(12, 3.15);
            w.Wait(75);
            Check.Eq(true, w.State.Delivered.Contains("A"));
            DeliverThreeAndUseTheFarPanel(w);
            Check.Eq(150, w.State.VoteRemaining);
            Check.Eq(0, w.Sim.Player(1).Floor);
            var veto = w.Press(1);
            veto.Cancel = true;
            w.Sim.Tick(new[] { veto });
            Check.Eq(0, w.State.VoteRemaining);
            Check.Eq(250, w.State.CooldownRemaining);
            Check.Eq(false, w.State.Finished);
            Check.Eq(true, w.Sim.Player(1).RideTicks > 0);
        }
    }
}
