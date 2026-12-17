using System;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class CarryCase
    {
        public static void Run()
        {
            FixedStepWalkHasNoDiagonalSpeedBonus();
            StaleRoundsReplaysAndBadNumbersCannotMoveOrGrab();
            GripBoundaryAndShoulderAssistUseTheSameVisibleFocus();
            ADeskCornerBetweenTwoNearbyPeopleBlocksGrabs();
            SpringFollowsWithoutWarpingAndStopsOnRelease();
            AShortClickSpansTwoFixedStepsAndTapModeToggles();
            SimultaneousHandsAndHandlesHaveOneDriver();
            HandDeliveryLocksAnIdAcrossRegrabsAndRecovery();
            ReleasingDuringAStampDoesNotExposeAFreeTarget();
            CurrentPhysicsCanInterruptAStampAndUnlockImmediately();
            LayoutAndRulesAgreeOnEachEdgeOfTheLift();
        }

        private static void FixedStepWalkHasNoDiagonalSpeedBonus()
        {
            var r = new Route();
            var opening = r.Player;
            r.Step(50, 1);
            Route.Near(9.5, r.Player.Position.Y, "north after one second");
            Route.Near(14, opening.Position.Y, "earlier pose is immutable");
            Route.Near(4.5, r.Player.Velocity.Length);
            r = new Route();
            r.Step(10, 1, 1);
            Route.Near(.9, r.Player.Position.DistanceTo(new PlanPoint(12, 14)));
            r = new Route();
            r.Face(Math.PI / 2);
            r.Step(10, 1);
            Route.Near(12.9, r.Player.Position.X, "clockwise");
            var input = r.Intent();
            input.PitchDelta = 2;
            r.Sim.Tick(new[] { input });
            Route.Near(1.22, r.Player.Pitch);
            r.Step(200, 1);
            Check.Eq(true, r.Player.Position.X < 16.87 && r.Player.Position.X > 16.84,
                "cannot walk inside the meeting table");
            r.Step(10, 1, -1);
            Check.Eq(true, r.Player.Position.Y < 13.4, "glide along the edge");
        }

        private static void StaleRoundsReplaysAndBadNumbersCannotMoveOrGrab()
        {
            var r = new Route();
            var valid = r.Intent();
            valid.Forward = 1;
            r.Sim.Tick(new[] { valid });
            var bogus = new PlayerIntent(41, 0, 900) { Forward = 1 };
            r.Sim.Tick(new[] { valid, bogus, new PlayerIntent(42, -1, 2) { Forward = 1 } });
            var bad = r.Intent();
            bad.YawDelta = double.NaN;
            bad.Forward = double.PositiveInfinity;
            r.Sim.Tick(new[] { bad });
            Route.Near(13.91, r.Player.Position.Y);
            Route.Near(0, r.Player.Yaw);
            r.Step(1, 1);
            Route.Near(13.82, r.Player.Position.Y, "bad traffic did not block later input");
            var spoof = r.Intent();
            spoof.Target = "C";
            spoof.GrabPressed = true;
            Check.Eq(0, r.Sim.Tick(new[] { spoof }).Holders.Count);
            Check.Eq(5, r.State.Tick);
        }

        private static void GripBoundaryAndShoulderAssistUseTheSameVisibleFocus()
        {
            var r = new Route();
            r.Walk(12.11, 12);
            r.Face(-Math.PI / 2);
            Check.Eq(false, r.Grab(new PlanPoint(10, 12)).Holders.ContainsKey(0));
            r.Walk(12.1, 12);
            r.Face(-Math.PI / 2 + .22);
            Check.Eq("A", r.Player.Focus.Target);
            var grab = r.Intent();
            grab.GrabPressed = true;
            Check.Eq("A", r.Sim.Tick(new[] { grab }).Holders[0], "shoulder at exactly 2.10m");
        }

        private static void ADeskCornerBetweenTwoNearbyPeopleBlocksGrabs()
        {
            var r = new Route();
            r.FirstPickup();
            r.Walk(11.85, 10);
            r.Step(45);
            r.Release();
            r.Walk(11.85, 11.4);
            r.Walk(9.1, 11.4);
            var target = r.Sim.Passenger(0).Position;
            Check.Eq(true, r.Player.Position.DistanceTo(target) < 2.1, "within grip radius " + target);
            Check.Eq(false, OfficeLayout.Visible(r.Player.Position, target), "desk cuts the sight line");
            var request = r.Reach(target);
            request.Target = "A";
            Check.Eq(false, r.Sim.Tick(new[] { request }).Holders.ContainsKey(0));
        }

        private static void SpringFollowsWithoutWarpingAndStopsOnRelease()
        {
            var r = new Route();
            r.FirstPickup();
            r.Face(0);
            Check.Eq(true, r.Sim.Passenger(0).Position.DistanceTo(new PlanPoint(10, 12)) < .16);
            r.Step(50, 1);
            Route.Near(9.4, r.Player.Position.Y, "walking with a passenger");
            r.Step(40);
            double distance = r.Player.Position.Y - r.Sim.Passenger(0).Position.Y;
            Check.Eq(true, distance >= 1.1 && distance <= 1.5, "held torso " + distance);
            r.Release();
            var rest = r.Sim.Passenger(0).Position;
            r.Step(30, -1);
            Route.Near(0, rest.DistanceTo(r.Sim.Passenger(0).Position));
            Check.Eq(0, r.State.Holders.Count);
        }

        private static void AShortClickSpansTwoFixedStepsAndTapModeToggles()
        {
            var r = new Route();
            r.Walk(12, 12);
            r.Face(-Math.PI / 2);
            var buffer = new IntentBuffer();
            buffer.SetGrab(true);
            buffer.SetGrab(false);
            buffer.Look(.04, .01);
            buffer.Look(-.04, .03);
            var first = buffer.Read(42, 0, r.State.Tick + 1);
            Check.Eq(true, first.GrabPressed);
            Route.Near(.04, first.PitchDelta);
            Check.Eq("A", r.Sim.Tick(new[] { first }).Holders[0]);
            var second = buffer.Read(42, 0, r.State.Tick + 1);
            Check.Eq(true, second.GrabReleased);
            Route.Near(0, second.PitchDelta);
            Check.Eq(0, r.Sim.Tick(new[] { second }).Holders.Count);
            buffer.TapMode = true;
            buffer.SetGrab(true);
            buffer.SetGrab(false);
            for (int i = 0; i < 4; ++i)
                Check.Eq("A", r.Sim.Tick(new[] { buffer.Read(42, 0, r.State.Tick + 1) }).Holders[0]);
            buffer.SetGrab(true);
            Check.Eq(0, r.Sim.Tick(new[] { buffer.Read(42, 0, r.State.Tick + 1) }).Holders.Count);
            buffer.SetUse(true);
            buffer.SetUse(false);
            Check.Eq(true, buffer.Read(42, 0, 100).UseHeld);
            Check.Eq(false, buffer.Read(42, 0, 101).UseHeld);
        }

        private static void SimultaneousHandsAndHandlesHaveOneDriver()
        {
            foreach (bool handle in new[] { false, true })
            {
                var r = new Route(players: 2);
                var target = handle ? r.Sim.Cart.Handle : r.Sim.Passenger(0).Position;
                for (int slot = 0; slot < 2; ++slot)
                    r.Walk(target.X, target.Y + 1, slot);
                var state = r.Sim.Tick(new[] { r.Reach(target, 1), r.Reach(target, 0) });
                Check.Eq(1, state.Holders.Count);
                Check.Eq(handle ? "cart" : "A", state.Holders[0]);
                var first = r.Sim.Cart.Position;
                r.Step(10, 1, slot: 1);
                Route.Near(0, r.Sim.Cart.Position.DistanceTo(first), "non-owner cannot drive");
                r.Sim.Tick(null, new[] { 0 });
                Check.Eq(RoundEnd.HostLeft, r.State.Reason);
                Check.Eq(0, r.State.Holders.Count);
                int last = r.State.Tick;
                r.Step(2, 1);
                Check.Eq(last, r.State.Tick, "no extra host-owned ticks");
            }
        }

        private static void HandDeliveryLocksAnIdAcrossRegrabsAndRecovery()
        {
            var r = new Route();
            r.FirstPickup();
            r.Face(0);
            r.Walk(12, 3.75);
            r.Step(90);
            Check.Eq(100, r.State.Points);
            Check.Eq(1, r.State.Delivered.Count);
            Check.Eq(0, r.State.Holders.Count);
            Check.Eq(false, r.Sim.Passenger(0).Active);
            Check.Eq(false, r.Grab(r.Sim.Passenger(0).Position).Holders.ContainsKey(0));
            r.Step(100, recover: true);
            Check.Eq(100, r.State.Points);
            Check.Eq(0, r.State.Stamped.Count);
            Check.Eq(0, r.Sim.Cart.RecoveryCooldown);
        }

        private static Route FinishByHand()
        {
            var r = new Route();
            r.FirstPickup();
            r.Face(0);
            r.Walk(12, 3.75);
            r.Step(24);
            Check.Eq(true, r.State.Progress["A"] > 0);
            Check.Eq("A", r.State.Holders[0], "existing grip retained");
            Check.Eq(0, r.Release().Holders.Count);
            return r;
        }

        private static void ReleasingDuringAStampDoesNotExposeAFreeTarget()
        {
            var r = FinishByHand();
            Check.Eq("A", r.Player.Focus.Target);
            Check.Eq(HandAction.None, r.Player.Focus.Hand);
            Check.Eq(false, r.Grab(r.Sim.Passenger(0).Position).Holders.ContainsKey(0));
            r.Step(55);
            Check.Eq(100, r.State.Points);
            Check.Eq(null, r.Player.Focus.Target);
        }

        private static void CurrentPhysicsCanInterruptAStampAndUnlockImmediately()
        {
            // A new physical reading precedes publication of the next Snapshot.
            // Use one accepted copy with prior progress and vary the next sample.
            var r = FinishByHand();
            foreach (bool speed in new[] { false, true })
            {
                var rider = r.Sim.Passenger(0);
                if (speed) rider.Velocity = new PlanPoint(0, .65);
                else rider.Position = new PlanPoint(12, 3.301);
                var focus = Reach.Resolve(r.Player, 0, r.State, r.Sim.Cart, new[] { rider }, false);
                var attempt = Reach.Request(r.Reach(rider.Position), focus, null, false);
                Check.Eq(HandAction.Grab, focus.Hand);
                Check.Eq(HandAction.Grab, attempt.Hand);
                Check.Eq("A", attempt.Target);
            }
        }

        private static void LayoutAndRulesAgreeOnEachEdgeOfTheLift()
        {
            var shift = Roster.Parse(System.IO.File.ReadAllText("../../Rules/Content/shifts.csv")).Create("W1", "K", 1);
            foreach (double x in new[] { 10.949, 10.95, 12, 13.05, 13.051 })
            foreach (double y in new[] { .249, .25, 2, 3.30, 3.301 })
            {
                var frame = new Frame(1, 1);
                frame.Passengers.Add(new PassengerSample("A", x, y, 0));
                var state = new Round(shift, 1).Step(frame);
                Check.Eq(OfficeLayout.Delivery.Contains(new PlanPoint(x, y)), state.Progress["A"] == 1);
            }
        }
    }
}
