using System;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class TransferCase
    {
        public static void Run()
        {
            TheHostCanTakeTheReleasedGripOnTheDisconnectTick();
            BothRidersCanBeTakenWhileTheDriverKeepsTheHandle();
            SimultaneousReleasesFillSeparateSeats();
            APassengerCannotResetAwayFromAnActiveDriver();
            PivotAgainstTheSouthWallRestartsTheParkingGate();
        }

        private static void TheHostCanTakeTheReleasedGripOnTheDisconnectTick()
        {
            foreach (bool handle in new[] { false, true })
            {
                var r = new Route(players: 2);
                var target = handle ? r.Sim.Cart.Handle : r.Sim.Passenger(0).Position;
                for (int slot = 0; slot < 2; ++slot) r.Walk(target.X, target.Y + 1, slot);
                Check.Eq(handle ? "cart" : "A", r.Grab(target, 1).Holders[1]);
                var first = r.Reach(target);
                var former = r.Intent(1);
                former.Forward = 1;
                var state = r.Sim.Tick(new[] { former, first }, new[] { 1 });
                Check.Eq(1, state.Holders.Count, "free grip immediately on disconnect");
                Check.Eq(handle ? "cart" : "A", state.Holders[0]);
                Check.Eq(false, state.Connected.Contains(1));
                Check.Eq(1750, state.ExtraTicks);
            }
        }

        private static void BothRidersCanBeTakenWhileTheDriverKeepsTheHandle()
        {
            var r = DoubleRelease();
            r.Drive();
            r.Walk(13, 13.6, 1);
            r.Walk(14.55, 14.1, 2);
            var first = r.Reach(r.Sim.Passenger(0).Position, 1);
            var second = r.Reach(r.Sim.Passenger(5).Position, 2);
            var split = r.Sim.Tick(new[] { second, first });
            Check.Eq(3, split.Holders.Count);
            Check.Eq("cart", split.Holders[0]);
            Check.Eq("A", split.Holders[1]);
            Check.Eq("N2", split.Holders[2]);
            Check.Eq(null, split.Seats[0]);
            Check.Eq(null, split.Seats[1]);
        }

        private static Route DoubleRelease()
        {
            var r = new Route(players: 3);
            r.FirstPickup();
            r.Walk(9.5, 13.8, 1);
            Check.Eq("N2", r.Grab(r.Sim.Passenger(5).Position, 1).Holders[1]);
            r.Face(Math.PI / 2);
            r.Face(Math.PI / 2, 1);
            r.Walk(12.4, 13.45);
            r.Walk(12.4, 14.05, 1);
            r.Step(40);
            var a = r.Intent(0);
            var b = r.Intent(1);
            a.GrabReleased = b.GrabReleased = true;
            r.Sim.Tick(new[] { b, a });
            r.Step(10);
            return r;
        }

        private static void SimultaneousReleasesFillSeparateSeats()
        {
            var r = DoubleRelease();
            Check.Eq("A", r.State.Seats[0]);
            Check.Eq("N2", r.State.Seats[1]);
            Check.Eq(0, r.State.Holders.Count);
        }

        private static void PivotAgainstTheSouthWallRestartsTheParkingGate()
        {
            var r = new Route(players: 2);
            r.FirstPickup();
            r.SeatFromWest("A");
            r.Drive();
            r.Pivot(Math.PI);
            r.Roll(1.30);
            r.Pivot(Math.PI / 2);
            r.Roll(-1.80);
            r.Walk(12, 13.75, 1);
            r.Step(15, brake: true);
            r.Step(11, strafe: -1, brake: true);
            Route.Near(12, r.Sim.Cart.Position.X);
            Route.Near(15.10, r.Sim.Cart.Position.Y);
            Check.Eq(true, r.State.CanUnload);

            var turn = r.Intent();
            turn.GrabHeld = turn.Brake = true;
            turn.Strafe = -1;
            var reach = r.Reach(r.Sim.Passenger(0).Position, 1);
            var before = r.Sim.Cart.Position;
            var state = r.Sim.Tick(new[] { reach, turn });
            double north = (before.Y - r.Sim.Cart.Position.Y) * 50;
            Check.Eq(true, north > 2 && north < 2.2, "wall clearance moved cart north at " + north);
            Route.Near(0, r.Sim.Cart.Speed, "no motor thrust from wall correction");
            Check.Eq(false, state.Holders.ContainsKey(1), "took a moving passenger at " + north + "m/s");
            Check.Eq(false, state.CanUnload);
            Check.Eq("A", state.Seats[0]);
            Check.Eq(HandAction.None, r.Sim.Player(1).Focus.Hand);
            Check.Eq(false, r.Step(14, brake: true).CanUnload);
            Check.Eq("A", r.Grab(r.Sim.Passenger(0).Position, 1).Holders[1]);
            Console.WriteLine("Wall pivot moved {0:F4}m/s, unload denied until slow tick 15", north);
        }

        private static void APassengerCannotResetAwayFromAnActiveDriver()
        {
            var r = new Route(players: 2);
            r.Drive();
            r.Walk(12.2, 13.8, 1);
            r.Step(65, recover: true, slot: 1);
            Check.Eq("cart", r.State.Holders[0]);
            Check.Eq(0, r.Sim.Cart.RecoveryCooldown);
            Check.Eq(0, r.Sim.Player(1).RecoveryTicks);
            r.Step(25, 1);
            Check.Eq(true, r.Sim.Cart.Speed > 2);
        }
    }
}
