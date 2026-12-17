using System;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class DriveCase
    {
        public static void Run()
        {
            AFullCartDoesNotBlockAnotherPickupOrEvictAnyone();
            DriveEasesInAndLettingGoBrakesWithoutDraggingTheDriver();
            ReleasingBeforeReachingTheHandleCancelsTheApproach();
            BrakeUsesRealSpeedGearAndDistance();
            OrdinaryBrakingStillCountsTheEndSpeedOfEachStep();
            MovingCartRejectsUnloadingUntilTheFifteenthSlowTick();
            TenLoadedTripsCannotLoseRidersOrRepeatAStamp();
            ReverseAndRotationNeverClipTheDriversBackOrCart();
            SlightlyOffSquareTurnClearsThePrinterAndReversesAcrossTheSouthLane();
            FastTurnWarnsThenDropsOnceAndCanBeRecovered();
            RecoveryRetainsSeatsAndTheCurrentIncident();
            RecoveryClearsTheFormerDriversTurnVelocity();
            AVisibleHandleThroughTheLiftCornerNeedsAReachableDrivingPosition();
        }

        private static Route Loaded(bool pair = false, string gear = "K", string key = "W1")
        {
            var r = new Route(key, gear, pair ? 3 : 1);
            r.FirstPickup();
            r.SeatFromWest("A");
            if (pair)
            {
                r.Walk(9.5, 13.8);
                Check.Eq("N2", r.Grab(r.Sim.Passenger(5).Position).Holders[0]);
                r.SeatFromWest("N2");
            }
            r.Step(12);
            return r;
        }

        private static void AFullCartDoesNotBlockAnotherPickupOrEvictAnyone()
        {
            var r = Loaded(true);
            Check.Eq("A", r.State.Seats[0]);
            Check.Eq("N2", r.State.Seats[1]);
            var left = r.Sim.Passenger(0).Position;
            var right = r.Sim.Passenger(5).Position;
            Check.Eq(true, left.X < right.X && left.Y < right.Y, "staggered seats");
            r.Walk(12, 11.9);
            r.Walk(4, 11.9);
            Check.Eq("N1", r.Grab(r.Sim.Passenger(4).Position).Holders[0]);
            r.Face(Math.PI / 2);
            r.Walk(12, 11.9);
            r.Walk(12.4, 13.8);
            r.Step(35);
            Check.Eq(HandAction.Release, r.Player.Focus.Hand);
            r.Release();
            Check.Eq("A", r.State.Seats[0]);
            Check.Eq("N2", r.State.Seats[1]);
            Check.Eq(0, r.State.Holders.Count);
            Check.Eq("N1", r.Grab(r.Sim.Passenger(4).Position).Holders[0], "third rider remains available");
        }

        private static void DriveEasesInAndLettingGoBrakesWithoutDraggingTheDriver()
        {
            var r = new Route();
            r.Drive();
            r.Step(1, 1);
            Check.Eq(true, r.Sim.Cart.Speed > 0 && r.Sim.Cart.Speed < 1, "starts gently");
            r.Step(20, 1);
            double speed = r.Sim.Cart.Speed;
            Check.Eq(true, speed > 2 && speed < 5.2);
            Route.Near(0, r.Sim.Cart.Trail.DistanceTo(r.Player.Position));
            var release = r.Player.Position;
            double start = r.Sim.Cart.Position.Y;
            r.Release();
            Check.Eq(false, r.State.Holders.ContainsKey(0));
            Check.Eq(true, r.Sim.Cart.Speed > 0 && r.Sim.Cart.Speed < speed);
            r.Step(50);
            Route.Near(0, r.Sim.Cart.Speed);
            Route.Near(0, r.Player.Position.DistanceTo(release), "driver let go");
            Route.Near(1.125 * speed * speed / (5.2 * 5.2), start - r.Sim.Cart.Position.Y);
        }

        private static void ReleasingBeforeReachingTheHandleCancelsTheApproach()
        {
            var r = new Route();
            Check.Eq("cart", r.Grab(r.Sim.Cart.Handle).Holders[0]);
            var player = r.Player;
            r.Release();
            Route.Near(0, r.Player.Position.DistanceTo(player.Position), "short grip must not pull the player");
            Route.Near(0, r.Player.Yaw - player.Yaw, "short grip must not steer the camera");
            Check.Eq(0, r.State.Holders.Count);
        }

        private static void BrakeUsesRealSpeedGearAndDistance()
        {
            foreach (string gear in new[] { "K", "P" })
            {
                var r = new Route(gear: gear);
                r.Drive();
                r.Step(5, strafe: -1);
                r.Step(45, 1);
                Route.Near(5.2, r.Sim.Cart.Speed);
                var from = r.Sim.Cart.Position;
                r.Step(40, 1, brake: true);
                double distance = r.Sim.Cart.Position.DistanceTo(from);
                Route.Near(gear == "K" ? 1.125 : 1.5, distance, "full stop " + gear);
                Route.Near(0, r.Sim.Cart.Speed);
                Console.WriteLine("{0} straight brake {1:F3}m from 5.2m/s", gear, distance);
            }
        }

        private static void OrdinaryBrakingStillCountsTheEndSpeedOfEachStep()
        {
            var r = new Route();
            r.Drive();
            r.Step(25, 1);
            Route.Near(4, r.Sim.Cart.Speed);
            r.Step(14, brake: true);
            Check.Eq(true, r.Sim.Cart.Speed < .65 && r.Sim.Cart.Velocity.Length > .65,
                "first slow braking step still has a faster travel average");
            Check.Eq(false, r.Step(13, brake: true).CanUnload);
            Check.Eq(true, r.Step(1, brake: true).CanUnload, "step-end speed starts the fifteen-tick window");
        }

        private static void MovingCartRejectsUnloadingUntilTheFifteenthSlowTick()
        {
            var r = Loaded();
            r.Drive();
            r.Step(24, 1);
            r.Release();
            Check.Eq(false, r.Grab(r.Sim.Passenger(0).Position).Holders.ContainsKey(0));
            Check.Eq("A", r.Player.Focus.Target);
            Check.Eq(HandAction.None, r.Player.Focus.Hand);
            int slow = 0;
            for (int i = 0; i < 80 && slow < 14; ++i)
            {
                r.Step();
                slow = Math.Abs(r.Sim.Cart.Speed) < .65 ? slow + 1 : 0;
            }
            Check.Eq(14, slow);
            Check.Eq(false, r.State.CanUnload);
            Check.Eq("A", r.Grab(r.Sim.Passenger(0).Position).Holders[0], "15th tick");
            Check.Eq(null, r.State.Seats[0]);
        }

        private static void IntoLift(Route r)
        {
            r.Drive();
            r.Step(5, strafe: -1);
            for (int i = 0; i < 150 && r.Sim.Cart.Position.X > 12.02; ++i) r.Step(1, 1);
            Check.Eq(true, r.Sim.Cart.Position.X <= 12.02, "enter centre lane " + r.Sim.Cart.Position);
            r.Step(5, 1, 1);
            for (int i = 0; i < 100 && r.Sim.Cart.Position.Y > 3.6; ++i) r.Step(1, 1);
            r.Step(45, brake: true);
            Check.Eq(true, r.State.CanUnload);
            Check.Eq(true, r.State.Progress["A"] > 0, "parked in lift " + r.Sim.Cart.Position);
            r.Release();
        }

        private static void TenLoadedTripsCannotLoseRidersOrRepeatAStamp()
        {
            for (int i = 0; i < 10; ++i)
            {
                int stamped = 0;
                var r = Loaded(true, i % 2 == 0 ? "K" : "P");
                IntoLift(r);
                var take = r.Grab(r.Sim.Passenger(0).Position);
                Check.Eq(false, take.Holders.ContainsKey(0));
                Check.Eq("A", take.Seats[0]);
                for (int j = 0; j < 80; ++j) stamped += r.Step().Stamped.Count;
                Check.Eq(2, stamped);
                Check.Eq(2, r.State.Delivered.Count);
                Check.Eq(230, r.State.Points, "the pair stepped off together");
                Check.Eq(0, r.State.Stamped.Count);
                Check.Eq(false, r.Sim.Passenger(0).Active);
                Check.Eq(false, r.Sim.Passenger(5).Active);
                if (i < 2) Console.WriteLine("Trip {0}: cart {1}, tick {2}, stamps {3}, points {4}",
                    i + 1, r.Sim.Cart.Position, r.State.Tick, stamped, r.State.Points);
                r.Step(60, recover: true);
                Check.Eq(230, r.State.Points);
                Check.Eq(false, OfficeLayout.Delivery.Contains(r.Sim.Cart.Position));
                Check.Eq(150, r.Sim.Cart.RecoveryCooldown);
            }
            Console.WriteLine("10/10 paired deliveries, 20 distinct stamps across ten rounds");
        }

        private static void ReverseAndRotationNeverClipTheDriversBackOrCart()
        {
            var r = new Route();
            r.Drive();
            r.Step(15, -1);
            Route.Near(-2, r.Sim.Cart.Speed);
            r.Step(50, -1);
            Check.Eq(true, r.Player.Position.Y > 15.65 && r.Player.Position.Y < 15.69,
                "driver stopped before south wall " + r.Player.Position);
            r.Step(40, 1);
            Check.Eq(true, r.Sim.Cart.Position.Y < 12.3, "can move away");
            for (int i = 0; i < 600; ++i)
            {
                var player = r.Player;
                var cart = r.Sim.Cart;
                r.Step(1, i / 80 % 2 == 0 ? 1 : -1, i / 57 % 2 == 0 ? 1 : -1);
                Check.Eq(true, OfficeLayout.CanPass(player.Position, r.Player.Position, .31));
                Check.Eq(true, OfficeLayout.CanPass(cart.Position, r.Sim.Cart.Position, OfficeLayout.CartRadius));
                Route.Near(0, r.Sim.Cart.Trail.DistanceTo(r.Player.Position));
                Check.Eq("cart", r.State.Holders[0]);
            }
        }

        private static void SlightlyOffSquareTurnClearsThePrinterAndReversesAcrossTheSouthLane()
        {
            foreach (string gear in new[] { "P", "K" })
            {
                var r = Loaded(true, gear);
                r.Drive();
                double length = gear == "P" ? 1.5 : 1.125;
                for (int i = 0; i < 80 && r.Sim.Cart.Position.Y >
                    11.94 + length * Math.Pow(r.Sim.Cart.Speed / 5.2, 2); ++i) r.Step(1, 1);
                r.Step(40, brake: true);
                r.Step(33, strafe: -1, brake: true); // 90.76 degrees, slightly into the corner
                for (int i = 0; i < 170 && r.Sim.Cart.Position.X >
                    4.2 + length * Math.Pow(r.Sim.Cart.Speed / 5.2, 2); ++i) CheckedPush(r, 1);
                r.Step(40, brake: true);
                Check.Eq(true, r.Sim.Cart.Position.X < 4.6, "printer corner " + r.Sim.Cart.Position);
                for (int i = 0; i < 490 && r.Sim.Cart.Position.X < 19.7; ++i) CheckedPush(r, -1);
                Check.Eq(true, r.Sim.Cart.Position.X > 19.6, "reverse across lane " + r.Sim.Cart.Position);
                Check.Eq("A", r.State.Seats[0]);
                Check.Eq("N2", r.State.Seats[1]);
            }
        }

        private static void CheckedPush(Route r, double throttle)
        {
            var before = r.Sim.Cart.Position;
            var driver = r.Player.Position;
            r.Step(1, throttle);
            Check.Eq(true, OfficeLayout.CanPass(before, r.Sim.Cart.Position, OfficeLayout.CartRadius));
            Check.Eq(true, OfficeLayout.CanPass(driver, r.Player.Position, OfficeLayout.PlayerRadius));
            Check.Eq(false, r.State.Slip.Warn);
        }

        private static void FastTurnWarnsThenDropsOnceAndCanBeRecovered()
        {
            var r = Loaded();
            r.Drive();
            r.Step(5, strafe: -1);
            for (int i = 0; i < 80 && r.Sim.Cart.Position.Y > 10.1; ++i) r.Step(1, 1);
            Check.Eq(true, r.Step(1, 1, 1).Slip.Warn);
            for (int i = 1; i < 22; ++i) Check.Eq(null, r.Step(1, 1, 1).Slip.DroppedId);
            Check.Eq("A", r.Step(1, 1, 1).Slip.DroppedId);
            var fall = r.Sim.Passenger(0).Position;
            r.Step(40, brake: true);
            Check.Eq(true, r.Sim.Passenger(0).Position.DistanceTo(fall) > .3, "fell off the cart");
            r.Release();
            r.Step(59, recover: true);
            Check.Eq(0, r.Sim.Cart.RecoveryCooldown);
            r.Step(1, recover: true);
            Check.Eq(150, r.Sim.Cart.RecoveryCooldown);
            var safe = r.Sim.Cart.Position;
            Check.Eq(false, OfficeLayout.Delivery.Contains(safe));
            Check.Eq(true, OfficeLayout.CanStand(safe, OfficeLayout.CartRadius));
            Check.Eq(true, OfficeLayout.CanStand(r.Sim.Cart.Trail, OfficeLayout.PlayerRadius));
            Console.WriteLine("Fast-turn slip at {0}, recovered cart at {1} tick {2}", fall, safe, r.State.Tick);
            var trail = r.Sim.Cart.Trail;
            r.Walk(trail.X, trail.Y);
            Check.Eq("cart", r.Grab(r.Sim.Cart.Handle).Holders[0]);
            r.Release();
            var passenger = r.Sim.Passenger(0).Position;
            r.Walk(passenger.X, passenger.Y);
            Check.Eq("A", r.Grab(passenger).Holders[0], "fallen rider is available again");
        }

        private static void AVisibleHandleThroughTheLiftCornerNeedsAReachableDrivingPosition()
        {
            var r = new Route();
            r.Drive();
            r.Pivot(-Math.PI / 2);
            r.Roll(1.8);
            r.Pivot(0);
            r.Roll(9.69);
            r.Pivot(Math.PI);
            r.Release();
            Route.Near(0, r.Sim.Cart.Position.DistanceTo(new PlanPoint(12, 4.11)));
            Route.Near(0, r.Sim.Cart.Trail.DistanceTo(new PlanPoint(12, 2.95)));
            r.Walk(12, 3.8);
            r.Walk(10.4, 3.8);
            r.Walk(10.4, 2.95);
            var handle = r.Sim.Cart.Handle;
            Check.Eq(true, r.Player.Position.DistanceTo(handle) < 1.69);
            Check.Eq(true, OfficeLayout.Visible(r.Player.Position, handle));
            Check.Eq(false, OfficeLayout.CanPass(r.Player.Position, r.Sim.Cart.Trail, .31));
            Check.Eq(0, r.Grab(handle).Holders.Count, "claimed a handle through the lift jamb");
            Check.Eq(null, r.Player.Focus.Target, "inaccessible grip should not be highlighted");
            r.Walk(10.4, 3.8);
            r.Walk(11.32, 3.8);
            r.Walk(11.32, 2.95);
            Check.Eq(true, OfficeLayout.CanPass(r.Player.Position, r.Sim.Cart.Trail, .31));
            Check.Eq("cart", r.Grab(handle).Holders[0]);
            r.Step(10, 1);
            Check.Eq(true, r.Sim.Cart.Speed > 0, "can drive after reaching the handle near the wall");
            Route.Near(0, r.Player.Position.DistanceTo(r.Sim.Cart.Trail));
            Console.WriteLine("Lift grip refused at x=10.4, accepted and driven at x=11.32");
        }

        private static void RecoveryClearsTheFormerDriversTurnVelocity()
        {
            var r = new Route();
            r.Drive();
            r.Step(59, strafe: 1, recover: true);
            Check.Eq(true, r.Player.Velocity.Length > 0);
            var last = r.Player.Position;
            r.Step(1, strafe: 1, recover: true);
            Route.Near(0, r.Player.Position.DistanceTo(last));
            Route.Near(0, r.Player.Velocity.Length, "driver left stationary on recovery");
        }

        private static void RecoveryRetainsSeatsAndTheCurrentIncident()
        {
            var r = Loaded(key: "M1");
            var incident = r.State.Incident;
            r.Drive();
            r.Step(20, recover: true);
            r.Step();
            r.Step(59, recover: true);
            Check.Eq(0, r.Sim.Cart.RecoveryCooldown);
            r.Step(1, recover: true);
            Check.Eq(150, r.Sim.Cart.RecoveryCooldown);
            Check.Eq("A", r.State.Seats[0]);
            Check.Eq(incident.StartTick, r.State.Incident.StartTick);
            Check.Eq(0, r.State.Points);
            Check.Eq(0, r.State.Holders.Count);
            Check.Eq(false, OfficeLayout.Delivery.Contains(r.Sim.Passenger(0).Position));
            r.Step(149, recover: true);
            Check.Eq(1, r.Sim.Cart.RecoveryCooldown);
            r.Step(1);
            Check.Eq(0, r.Sim.Cart.RecoveryCooldown);
        }
    }
}
