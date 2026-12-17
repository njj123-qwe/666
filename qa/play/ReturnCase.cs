using System;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class ReturnCase
    {
        public static void Run()
        {
            UnansweredPhoneRunsAroundTheDeskInsteadOfThroughIt();
            TheHundredthTickAllowsANewGripToInterruptTheRun();
            SilencingWithinRangeKeepsTheOriginalGrip();
            ABodyOutsideTheFloorResumesAtLastSafePointNotTheLift();
        }

        private static Route CallAcrossTheDesk()
        {
            var r = new Route("M1");
            r.FirstPickup();
            r.Face(0);
            r.Walk(12, 8.3);
            r.Face(-Math.PI / 2);
            r.Walk(5.4, 8.3);
            Check.Eq("A", r.State.Incident.Target);
            for (int i = 0; i < 200 && r.State.Incident.Phase == IncidentPhase.Warning; ++i) r.Step();
            Check.Eq(Effect.Return, r.State.Incident.Effect);
            Check.Eq(100, r.State.Returns["A"].LockTicks);
            Check.Eq(0, r.State.Holders.Count);
            Check.Eq(false, OfficeLayout.Visible(r.Sim.Passenger(0).Position, new PlanPoint(10, 12)));
            return r;
        }

        private static void UnansweredPhoneRunsAroundTheDeskInsteadOfThroughIt()
        {
            var r = CallAcrossTheDesk();
            var before = r.Sim.Passenger(0).Position;
            for (int i = 0; i < 300 && r.State.Returns.ContainsKey("A"); ++i)
            {
                r.Step();
                var next = r.Sim.Passenger(0).Position;
                Check.Eq(true, OfficeLayout.CanPass(before, next, .32), "no cutting corners");
                Check.Eq(true, next.DistanceTo(before) <= .1, "no snapping home");
                before = next;
            }
            Check.Eq(true, before.DistanceTo(new PlanPoint(10, 12)) <= .5, "back at desk " + before);
            Check.Eq(0, r.State.Points);
            Check.Eq("A", r.State.Incident.Target);
        }

        private static void TheHundredthTickAllowsANewGripToInterruptTheRun()
        {
            var r = CallAcrossTheDesk();
            r.Walk(4.5, 12);
            r.Walk(8.7, 12);
            for (int i = 0; i < 100 && r.State.Returns["A"].LockTicks > 2; ++i) r.Step();
            Check.Eq(true, r.Sim.Passenger(0).Position.DistanceTo(r.Player.Position) < 2.1);
            Check.Eq(0, r.Grab(r.Sim.Passenger(0).Position).Holders.Count);
            Check.Eq(1, r.State.Returns["A"].LockTicks);
            Check.Eq("A", r.Grab(r.Sim.Passenger(0).Position).Holders[0]);
            Check.Eq(0, r.State.Returns.Count);
            r.Face(-Math.PI / 2);
            r.Step(100);
            Check.Eq("A", r.State.Holders[0]);
            Check.Eq(true, r.Sim.Passenger(0).Position.X < 8);
        }

        private static void SilencingWithinRangeKeepsTheOriginalGrip()
        {
            var r = new Route("M1");
            r.FirstPickup();
            r.Face(0);
            r.Walk(12, 9.2);
            Check.Eq("A", r.Player.Focus.UseTarget);
            Check.Eq(Effect.Cancelled, r.Step(1, use: true).Incident.Effect);
            r.Step(250);
            Check.Eq(0, r.State.Returns.Count);
            Check.Eq("A", r.State.Holders[0]);
        }

        private static void ABodyOutsideTheFloorResumesAtLastSafePointNotTheLift()
        {
            // Exercise the same physical component used by the driver, without
            // exposing a production teleport command or modifying a live match.
            var motion = new PassengerMotion(1);
            var r = new Route();
            var rider = r.Sim.Passenger(0);
            var people = new[] { r.Player };
            var active = new[] { true };
            var blocked = new[] { false };
            var safe = new PlanPoint(12.1, 4.2);
            foreach (var point in new[] {safe, new PlanPoint(12, 2), new PlanPoint(-1, 8)})
            {
                rider.Position = point;
                var sample = motion.Move(0, ref rider, r.State, r.Sim.Cart, people, active, blocked, false);
                Check.Eq(point.X < 0, sample.ExternalMotion);
            }
            Check.Eq(safe, rider.Position);
            Route.Near(0, rider.Velocity.Length);
            Check.Eq(false, OfficeLayout.Delivery.Contains(rider.Position));
        }
    }
}
