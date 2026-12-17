using System;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class LiftCase
    {
        public static void Run()
        {
            APhysicalHoldIsOneRideAndFourPressesLoop();
            EachPlayerBoardsIndependentlyAndRevealsOnArrival();
            AnEmptyParkedCartCanTravelWithItsDriver();
            AWaitingTeammateHasRoomForALaterCart();
            DriverAndCartLandTogetherAroundWaitingTeammates();
            AFullCabAlsoHasASafeLandingOnFoot();
            OldFloorControlsMustNotRepeatAfterTheDoorsOpen();
            OpeningDoorsCannotChargeAWaitingCart();
            CarryingSomeoneOrRollingOrRecoveringBlocksTheRide();
            ClosingDoorsCannotLoadSomeoneOrKeepADriverWhoLetGo();
            DisconnectAndTimeoutEndTravelCleanly();
        }

        private static void APhysicalHoldIsOneRideAndFourPressesLoop()
        {
            var w = new TowerWalk();
            var sim = w.Sim;
            var opening = sim.Effects.Tower;
            Check.Eq(1, opening.VisitedMask);
            Check.Eq(3, opening.Number(0));
            Check.Eq(0, opening.Number(1));
            Check.Eq(1, opening.Remaining(3));
            sim.Tick(new[] { w.Press() });
            Check.Eq(false, string.IsNullOrEmpty(sim.Player(0).LiftReason));
            Check.Eq(0, sim.Player(0).RideTicks, "outside the gate");
            w.Blue();
            var buffer = new IntentBuffer();
            int left = w.State.Remaining, changes = 0;
            for (int i = 0; i < 150; ++i)
            {
                int floor = sim.Player(0).Floor;
                buffer.SetLift(true);
                sim.Tick(new[] { buffer.Read(303, 0, w.State.Tick + 1) });
                if (floor != sim.Player(0).Floor) ++changes;
                if (i < 24) Check.Eq(1, sim.Effects.Tower.VisitedMask, "doors still shut");
                if (i == 24) Check.Eq(3, sim.Effects.Tower.VisitedMask, "opening on 08F");
            }
            Check.Eq(1, changes);
            Check.Eq(1, sim.Player(0).Floor);
            Check.Eq(left - 150, w.State.Remaining);
            Check.Eq(1, opening.VisitedMask, "old snapshots stay immutable");
            Check.Eq(8, sim.Effects.Tower.Number(1));
            for (int i = 0; i < 3; ++i)
            {
                buffer.SetLift(false);
                sim.Tick(new[] { buffer.Read(303, 0, w.State.Tick + 1) });
                buffer.SetLift(true);
                var edge = buffer.Read(303, 0, w.State.Tick + 1);
                sim.Tick(new[] { edge });
                for (int j = 0; j < 34; ++j) sim.Tick(new[] { w.Press() });
                sim.Tick(new[] { edge }); // stale sequence
                sim.Tick(new[] { w.Press() });
                Check.Eq(0, sim.Player(0).RideTicks, "a stale packet cannot release held F");
                sim.Tick(null);
                sim.Tick(new[] { w.Press() });
                Check.Eq(0, sim.Player(0).RideTicks, "a missing packet cannot release held F");
                Check.Eq((i + 2) % 4, sim.Player(0).Floor);
                Check.Eq(0, sim.Player(0).RideTicks, "no queued ride");
                Route.Near(0, sim.Player(0).Position.DistanceTo(new PlanPoint(16.8, 2.45)));
                Route.Near(0, Route.Angle(sim.Player(0).Yaw - Math.PI));
            }
            Check.Eq(0, sim.Player(0).Floor);
            Check.Eq(15, sim.Effects.Tower.VisitedMask);
            Check.Eq(0, sim.Cart.Floor);
            Console.WriteLine("heldFTransfers={0} afterOne=1 afterFour={1}", changes, sim.Player(0).Floor);
        }

        private static void EachPlayerBoardsIndependentlyAndRevealsOnArrival()
        {
            var w = new TowerWalk(3);
            var sim = w.Sim;
            w.Blue(0);
            w.Blue(1);
            w.Blue(2);
            sim.Tick(new[] { w.Press(0), w.Press(2) });
            w.Wait(10);
            Check.Eq(0, sim.Player(1).RideTicks);
            Check.Eq(true, sim.Player(0).RideTicks > 0);
            var ignored = w.Press(2);
            ignored.Forward = ignored.YawDelta = 1;
            ignored.GrabHeld = ignored.GrabPressed = ignored.UseHeld = ignored.RecoverHeld = true;
            sim.Tick(new[] { ignored });
            w.Wait(23);
            Check.Eq(1, sim.Player(0).Floor);
            Check.Eq(1, sim.Player(2).Floor);
            Check.Eq(0, sim.Player(1).Floor);
            Check.Eq(2, sim.Effects.Tower.Remaining(0));
            Check.Eq(2, sim.Effects.Tower.Remaining(1));
            Check.Eq(0, w.State.Holders.Count);
            Route.Near(0, sim.Player(2).Velocity.Length);
            w.Ride(1);
            Check.Eq(1, sim.Player(2).Floor);
            Check.Eq(1, sim.Player(1).Floor);
        }

        private static void AnEmptyParkedCartCanTravelWithItsDriver()
        {
            var w = new TowerWalk(2);
            var sim = w.Sim;
            w.ParkInBlue();
            w.Blue(1);
            sim.Tick(new[] { w.Press() });
            for (int i = 0; i < 34; ++i)
            {
                Check.Eq(true, sim.Cart.Riding);
                Check.Eq(sim.Cart.Floor, sim.Player(0).Floor);
                Check.Eq("cart", w.State.Holders[0]);
                var hostile = w.GrabAt(sim.Cart.Handle, 1);
                hostile.RecoverHeld = true;
                sim.Tick(new[] { hostile });
            }
            Check.Eq(false, sim.Cart.Riding);
            Check.Eq(1, sim.Cart.Floor);
            Check.Eq(0, sim.Player(1).RecoveryTicks);
            Check.Eq(0, sim.Player(1).Floor);
            Check.Eq("cart", w.State.Holders[0]);
            Route.Near(0, sim.Cart.Trail.DistanceTo(sim.Player(0).Position));
            Route.Near(0, sim.Cart.Position.DistanceTo(new PlanPoint(16.8, 2.45)));
            Route.Near(0, sim.Cart.Velocity.Length);
            Route.Near(0, sim.Cart.Speed);
            Route.Near(0, sim.Cart.YawRate);
            Route.Near(0, Route.Angle(sim.Cart.Yaw - Math.PI));
            var go = w.Input();
            go.Forward = 1;
            sim.Tick(new[] { go });
            Check.Eq(true, sim.Cart.Position.Y > 2.45);
            Check.Eq(IncidentPhase.Idle, w.State.Incident.Phase);
        }

        private static void AWaitingTeammateHasRoomForALaterCart()
        {
            var w = new TowerWalk(2);
            w.Blue(1);
            w.Ride(1);
            var waiting = w.Sim.Player(1).Position;
            w.ParkInBlue();
            w.Ride();
            Check.Eq(waiting, w.Sim.Player(1).Position);
            Check.Eq(true, waiting.DistanceTo(w.Sim.Cart.Position) >
                OfficeLayout.CartRadius + OfficeLayout.PlayerRadius, "the later cart overlaps a teammate");
        }

        private static void DriverAndCartLandTogetherAroundWaitingTeammates()
        {
            var car = new PlanPoint(16.8, 2.45);
            var driver = new PlanPoint(16.8, 1.29);
            foreach (var waiting in new[] {
                new[] { car }, new[] { driver }, new[] { car, driver },
                new[] { car, new PlanPoint(15.8, 2.45), new PlanPoint(17.8, 2.45) }
            })
            {
                var w = new TowerWalk(waiting.Length + 1);
                for (int i = 0; i < waiting.Length; ++i)
                {
                    w.Blue(i + 1);
                    w.Ride(i + 1);
                    w.Walk(waiting[i].X, waiting[i].Y, i + 1);
                }
                w.ParkInBlue();
                w.Ride();
                var map = w.Sim.Layout.For(1);
                var cart = w.Sim.Cart;
                var player = w.Sim.Player(0);
                Check.Eq(1, cart.Floor);
                Check.Eq("cart", w.State.Holders[0]);
                Route.Near(0, cart.Trail.DistanceTo(player.Position));
                Route.Near(0, Route.Angle(cart.Yaw - Math.PI));
                Check.Eq(true, map.CanPass(car, cart.Position, OfficeLayout.CartRadius));
                Check.Eq(true, map.CanPass(driver, player.Position, OfficeLayout.PlayerRadius));
                for (int i = 0; i < waiting.Length; ++i)
                {
                    var point = w.Sim.Player(i + 1).Position;
                    Route.Near(0, point.DistanceTo(waiting[i]), "never move a waiting player");
                    var d = point - cart.Position;
                    double dx = Math.Max(0, Math.Abs(d.X) - OfficeLayout.CartWidth / 2);
                    double dy = Math.Max(0, Math.Abs(d.Y) - OfficeLayout.CartDepth / 2);
                    Check.Eq(true, Math.Sqrt(dx * dx + dy * dy) > OfficeLayout.PlayerRadius,
                        "cart overlaps waiting teammate at " + point);
                    Check.Eq(true, player.Position.DistanceTo(point) > 2 * OfficeLayout.PlayerRadius,
                        "driver overlaps waiting teammate at " + point);
                }
                Console.WriteLine("waiting={0} first={1} cart={2} driver={3}",
                    waiting.Length, waiting[0], cart.Position, player.Position);
            }
        }

        private static void AFullCabAlsoHasASafeLandingOnFoot()
        {
            var w = new TowerWalk(4);
            w.Blue(1);
            w.Ride(1);
            w.Walk(17.4, 2.45, 1);
            w.Blue(2);
            w.Ride(2);
            w.Walk(18, 1.18, 2);
            w.ParkInBlue();
            w.Ride();
            w.Sim.Tick(new[] { w.Release() });
            w.Walk(15.6, .75);
            var waiting = new[] { w.Sim.Player(0).Position, w.Sim.Player(1).Position, w.Sim.Player(2).Position };
            w.Blue(3);
            w.Ride(3);
            var arrival = w.Sim.Player(3).Position;
            for (int i = 0; i < waiting.Length; ++i)
            {
                Check.Eq(waiting[i], w.Sim.Player(i).Position);
                Check.Eq(true, arrival.DistanceTo(waiting[i]) > OfficeLayout.PlayerRadius * 2,
                    "a full cab cannot place a walker over a teammate");
            }
            Check.Eq(true, arrival.DistanceTo(w.Sim.Cart.Position) > OfficeLayout.CartRadius + OfficeLayout.PlayerRadius);
            Check.Eq(true, w.Sim.Layout.For(1).CanPass(new PlanPoint(16.8, 2.45), arrival, OfficeLayout.PlayerRadius));
            Console.WriteLine("full cab foot arrival={0}", arrival);
        }

        private static void OldFloorControlsMustNotRepeatAfterTheDoorsOpen()
        {
            var w = new TowerWalk();
            w.ParkInBlue();
            w.Sim.Tick(new[] { w.Press() });
            for (int i = 0; i < 150; ++i)
            {
                var previous = w.Press();
                previous.RecoverHeld = previous.UseHeld = true;
                w.Sim.Tick(new[] { previous });
            }
            Check.Eq(1, w.Sim.Player(0).Floor);
            Check.Eq(1, w.Sim.Cart.Floor);
            Check.Eq(0, w.Sim.Player(0).RecoveryTicks);
            Check.Eq(0, w.Sim.Cart.RecoveryCooldown);
            Check.Eq("cart", w.State.Holders[0]);
            w.Sim.Tick(new[] { w.Input() });
            for (int i = 0; i < 60; ++i)
            {
                var fresh = w.Input();
                fresh.RecoverHeld = true;
                w.Sim.Tick(new[] { fresh });
            }
            Check.Eq(1, w.Sim.Cart.Floor);
            Check.Eq(true, w.Sim.Cart.RecoveryCooldown > 0);
            Check.Eq(true, w.Sim.Layout.For(1).CanStand(w.Sim.Cart.Position, OfficeLayout.CartRadius));
            Check.Eq(0, w.State.Holders.Count);
        }

        private static void OpeningDoorsCannotChargeAWaitingCart()
        {
            var w = new TowerWalk(2);
            w.ParkInBlue();
            w.Ride();
            w.Sim.Tick(new[] { w.Release() });
            w.Blue(1);
            w.Sim.Tick(new[] { w.Press(1) });
            w.Wait(33);
            Check.Eq(1, w.Sim.Player(1).RideTicks);
            var hints = new PlayHints(false);
            var settings = new PlaySettings { Subtitles = true, Muted = true };
            hints.Present(w.State, w.Sim.Player(1), w.Sim.Cart, w.Sim.Effects, settings, 1, true);
            var stale = w.Input(1);
            stale.RecoverHeld = true;
            w.Sim.Tick(new[] { stale });
            Check.Eq(0, w.Sim.Player(1).RideTicks);
            Check.Eq(true, w.Sim.Player(1).Focus.CanRecover);
            Check.Eq(0, w.Sim.Player(1).RecoveryTicks, "ride is still busy on its last tick");
            w.Walk(16.8, 4.2, 1);
            hints.Present(w.State, w.Sim.Player(1), w.Sim.Cart, w.Sim.Effects, settings, 1);
            Check.Eq("", hints.Prompt, "discard the old floor's missed grab hint");
        }

        private static void Denied(TowerWalk w)
        {
            w.Sim.Tick(new[] { w.Press() });
            Check.Eq(0, w.Sim.Player(0).RideTicks);
            Check.Eq(false, string.IsNullOrEmpty(w.Sim.Player(0).LiftReason), "explain the blocked F");
            Check.Eq(0, w.Sim.Cart.Floor);
        }

        private static void CarryingSomeoneOrRollingOrRecoveringBlocksTheRide()
        {
            var w = new TowerWalk();
            w.BringNearToBlue();
            Denied(w);
            Check.Eq("A", w.State.Holders[0]);

            w = new TowerWalk();
            w.ParkInBlue(loaded: true);
            Denied(w);
            Check.Eq("A", w.State.Seats[0]);
            Check.Eq(0, w.Sim.Passenger(0).Floor);
            w.Sim.Tick(new[] { w.Release() });
            w.Ride();
            Check.Eq(0, w.Sim.Cart.Floor, "the parked driver can leave on foot");

            w = new TowerWalk();
            w.ParkInBlue();
            var go = w.Input();
            go.Forward = 1;
            w.Sim.Tick(new[] { go });
            Denied(w);
            var recover = w.Input();
            recover.RecoverHeld = true;
            w.Sim.Tick(new[] { recover });
            Check.Eq(1, w.Sim.Player(0).RecoveryTicks);
            Denied(w);
        }

        private static void ClosingDoorsCannotLoadSomeoneOrKeepADriverWhoLetGo()
        {
            var w = new TowerWalk(2);
            w.ParkInBlue();
            w.BringNearToBlue(1);
            Check.Eq(HandAction.Seat, w.Sim.Player(1).Focus.Hand);
            w.Sim.Tick(new[] { w.Press(), w.Release(1) });
            Check.Eq(true, w.Sim.Cart.Riding);
            Check.Eq(null, w.State.Seats[0]);
            Check.Eq(false, w.State.Holders.ContainsKey(1));
            w.Wait(5);
            w.Sim.Tick(new[] { w.Release() });
            w.Wait(28);
            Check.Eq(0, w.State.Holders.Count);
            Check.Eq(0, w.Sim.Cart.Floor);
            Check.Eq(0, w.Sim.Passenger(0).Floor);
            Check.Eq(1, w.Sim.Player(0).Floor);
            Check.Eq(false, w.Sim.Cart.Riding);
        }

        private static void DisconnectAndTimeoutEndTravelCleanly()
        {
            foreach (int delay in new[] { 4, 25 })
            {
                var w = new TowerWalk(2);
                w.ParkInBlue(1);
                w.Sim.Tick(new[] { w.Press(1) });
                w.Wait(delay);
                int floor = w.Sim.Player(1).Floor;
                w.Sim.Tick(null, new[] { 1 });
                Check.Eq(0, w.Sim.Player(1).RideTicks);
                Check.Eq(false, w.Sim.Cart.Riding);
                Check.Eq(0, w.State.Holders.Count);
                Check.Eq(floor, w.Sim.Cart.Floor);
                Check.Eq(1750, w.State.ExtraTicks);
                w.Blue();
                if (floor == 1) w.Ride();
                w.Walk(w.Sim.Cart.Trail.X, w.Sim.Cart.Trail.Y);
                w.Sim.Tick(new[] { w.GrabAt(w.Sim.Cart.Handle) });
                Check.Eq("cart", w.State.Holders[0], "remaining host can reclaim it");
            }
            var timed = new TowerWalk(4);
            timed.Blue();
            timed.Wait(timed.State.Remaining - 5);
            timed.Sim.Tick(new[] { timed.Press() });
            Check.Eq(RoundEnd.Timeout, timed.Wait(4).Reason);
            Check.Eq(0, timed.Sim.Player(0).RideTicks);
            Check.Eq(1, timed.Sim.Effects.Tower.VisitedMask);
            var left = new TowerWalk();
            left.ParkInBlue();
            left.Sim.Tick(new[] { left.Press() });
            left.Sim.Tick(null, new[] { 0 });
            Check.Eq(RoundEnd.HostLeft, left.State.Reason);
            Check.Eq(false, left.Sim.Cart.Riding);
            Check.Eq(0, left.Sim.Player(0).RideTicks);
        }
    }
}
