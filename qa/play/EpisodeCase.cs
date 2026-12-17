using System;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    // Every trajectory starts at the entrance. Only normal player controls
    // and the frozen, public observations are used to drive a route.
    internal static class EpisodeCase
    {
        public static void Run()
        {
            PhoneAtTheDeadlineDoesNotUnseatItsOwner();
            OnlyTheCurrentLeadChairCanBeStopped();
            GuestNeedsANewPressWhenTheWarningEnds();
            TheChairMustBeVisibleAndAtMostTwoPointFourMetresAway();
            APassingTrainCanNudgeTheCartOnceWithOrWithoutADriver();
            AFullSpeedNearMissLeavesTheTrainFreeToHitLater();
            AFullSpeedContactTurnsAtTheActualCrossing();
            AChairNeverForcesTheDriverIntoACorner();
            WaxChangesActualBrakeDistanceOnlyWhileActive();
            ThreeOtherPeopleCanFinishEachIncident();
        }

        private static Route NorthAtTrainTick90(double initialRoll)
        {
            var r = new Route("T2", "K", 2);
            r.Drive();
            r.Pivot(-Math.PI / 2);
            r.Roll(1.8);
            r.Pivot(0);
            r.Roll(initialRoll);
            r.Walk(12, 12, 1);
            Check.Eq("A", r.Grab(r.Sim.Passenger(0).Position, 1).Holders[1]);
            r.Face(0, 1);
            r.Step(40, forward: 1, slot: 1);
            WaitFor(r, 213);
            // 77 actual throttle steps cover 6.3176 m, reaching full speed at step 33.
            r.Step(77, 1);
            Check.Eq(90, r.Sim.Effects.TrainTick);
            Route.Near(11.2, r.Sim.Effects.Chair(0).Position.X);
            Route.Near(12, r.Sim.Cart.Position.X);
            Route.Near(5.2, r.Sim.Cart.Speed);
            Route.Near(0, r.Sim.Cart.Yaw);
            return r;
        }

        private static void AFullSpeedNearMissLeavesTheTrainFreeToHitLater()
        {
            var r = NorthAtTrainTick90(.3224);
            Route.Near(7.16, r.Sim.Cart.Position.Y);
            // In one step the corner separation goes from (.3515, .1615)
            // to (.2715, .2655). Its minimum length is .377 m, above .32.
            r.Step(1, 1);
            Route.Near(11.28, r.Sim.Effects.Chair(0).Position.X);
            Route.Near(0, r.Sim.Cart.Nudge, "false contact on a full-speed near miss");
            Route.Near(0, r.Sim.Cart.Yaw);
            Route.Near(7.056, r.Sim.Cart.Position.Y);
            Check.Eq(Cue.None, r.Sim.Effects.Pulse.Flags);
            // Brake north of the crossing and back into the last chair's path.
            WaitFor(r, 348);
            Route.Near(5.931, r.Sim.Cart.Position.Y);
            int hit = -1;
            while (r.State.Incident.Elapsed < 500)
            {
                var viewer = r.Player;
                bool back = r.State.Incident.Elapsed < 402;
                r.Step(forward: back ? -1 : 0, brake: !back);
                VerifySafeDriver(r, viewer);
                if (r.Sim.Cart.Nudge == 0) continue;
                Check.Eq(-1, hit, "only one real nudge is allowed");
                hit = r.Sim.Effects.TrainTick;
            }
            Check.Eq(true, hit > 189 && hit < 200, "miss spent the real nudge, tick " + hit);
            Console.WriteLine("North at 5.2 m/s: clear at train tick 91, actual return hit at {0}", hit);
        }

        private static void AFullSpeedContactTurnsAtTheActualCrossing()
        {
            var r = NorthAtTrainTick90(.1144);
            Route.Near(7.368, r.Sim.Cart.Position.Y);
            // The same wheel now finishes only .278 m from the cart.
            var viewer = r.Player;
            r.Step(1, 1);
            VerifySafeDriver(r, viewer);
            Check.Eq(91, r.Sim.Effects.TrainTick);
            Route.Near(Math.PI / 15, r.Sim.Cart.Nudge, "missing real full-speed contact");
            Route.Near(12, r.Sim.Cart.Position.X, "impact must not turn the pre-contact displacement");
            Route.Near(7.264, r.Sim.Cart.Position.Y);
            Route.Near(Math.PI / 15, r.Sim.Cart.Yaw);
            Check.Eq(Cue.Nudge, r.Sim.Effects.Pulse.Flags);
            Route.Near(5.2, r.Sim.Cart.Speed);
            Console.WriteLine("North at 5.2 m/s: real hit at train tick 91, turn {0:F2} degrees",
                r.Sim.Cart.Nudge * 180 / Math.PI);
        }

        private static void VerifySafeDriver(Route r, PlayerBody before)
        {
            Check.Eq("cart", r.State.Holders[0]);
            Route.Near(0, Route.Angle(r.Player.Yaw - before.Yaw), "camera kick");
            Check.Eq(true, before.Position.DistanceTo(r.Player.Position) <= .175, "driver jolted");
            Check.Eq(true, OfficeLayout.CanPass(before.Position, r.Player.Position, .31));
            Check.Eq(true, OfficeLayout.CanStand(r.Sim.Cart.Position, OfficeLayout.CartRadius));
        }

        private static void GuestNeedsANewPressWhenTheWarningEnds()
        {
            foreach (bool early in new[] { false, true })
            {
                var r = new Route("T2", "P", 2);
                r.Walk(12, 8, 1);
                r.Walk(4, 8, 1);
                r.FirstPickup();
                r.SeatFromWest("A");
                WaitFor(r, 198);
                r.Step(use: early, slot: 1);
                Check.Eq(null, r.Sim.Player(1).Focus.UseTarget, "queued chairs are not actionable");
                r.Step(use: true, slot: 1);
                if (early)
                {
                    Check.Eq(Effect.Train, r.State.Incident.Effect);
                    Check.Eq(RoundInput.Train, r.Sim.Player(1).Focus.UseTarget);
                    r.Step(slot: 1);
                    r.Step(use: true, slot: 1);
                }
                Check.Eq(Effect.Cancelled, r.State.Incident.Effect);
                Check.Eq(false, r.State.MustRelease, "guest did not press the host button");
                Check.Eq(Cue.Stopped, r.Sim.Effects.Pulse.Flags);
                Check.Eq(false, r.Sim.Effects.Chair(0).Visible);
                Check.Eq("", r.Sim.Effects.Message);
            }
        }

        private static void AChairNeverForcesTheDriverIntoACorner()
        {
            foreach (var yaw in new[] { .45, Math.PI, 0, -.44 })
            {
                // Park close to the desk, then a different player triggers
                // the crossing. Test both sides of the actual contact.
                var r = new Route("T1", "K", 2);
                r.Drive();
                r.Pivot(-Math.PI / 2);
                r.Roll(2.9);
                r.Pivot(0);
                r.Roll(5.8);
                r.Pivot(yaw);
                r.Walk(12, 12, 1);
                Check.Eq("A", r.Grab(r.Sim.Passenger(0).Position, 1).Holders[1]);
                r.Face(0, 1);
                r.Step(40, forward: 1, slot: 1);
                WaitFor(r, 250);
                int turns = 0;
                while (r.State.Incident.Elapsed < 500)
                {
                    var driver = r.Player;
                    var cart = r.Sim.Cart;
                    r.Step(brake: true);
                    Check.Eq(true, OfficeLayout.CanPass(driver.Position, r.Player.Position, .31));
                    Check.Eq(true, OfficeLayout.CanPass(cart.Position, r.Sim.Cart.Position, OfficeLayout.CartRadius));
                    Check.Eq(true, r.Sim.Cart.Position.DistanceTo(cart.Position) <= .105);
                    Check.Eq(true, r.Player.Position.DistanceTo(driver.Position) <= .175);
                    Route.Near(0, Route.Angle(r.Player.Yaw - driver.Yaw), "camera kick");
                    if (Math.Abs(r.Sim.Cart.Nudge) > 0)
                    {
                        Check.Eq(Cue.Nudge, r.Sim.Effects.Pulse.Flags);
                        Route.Near(Math.PI / 15, Math.Abs(r.Sim.Cart.Nudge));
                        if (yaw == Math.PI) Check.Eq(true, r.Sim.Cart.Nudge < 0, "south-facing cart moves east");
                        ++turns;
                    }
                }
                Check.Eq(1, turns, "corner heading " + yaw + " at " + r.Sim.Cart.Position);
                Check.Eq("cart", r.State.Holders[0]);
                Route.Near(0, r.Player.Position.DistanceTo(r.Sim.Cart.Trail));
                r.Step(5, 1);
                Check.Eq(true, r.Sim.Cart.Speed > 0, "unable to steer away from the desk");
            }
        }

        private static void ThreeOtherPeopleCanFinishEachIncident()
        {
            foreach (string shift in new[] { "M1", "T2", "W1" })
            {
                var gear = shift == "T2" ? "P" : "K";
                var r = Loaded(shift, gear);
                if (shift == "M1")
                {
                    WaitFor(r, 200);
                    Check.Eq(Effect.Return, r.State.Incident.Effect);
                    Check.Eq(true, r.State.Returns["A"].Walking);
                    r.Walk(12, 4);
                }
                else if (shift == "T2")
                {
                    r.Walk(12, 8);
                    WaitFor(r, 299);
                    Check.Eq(Effect.Cancelled, r.Step(use: true).Incident.Effect);
                    r.Walk(12, 4);
                }
                else
                {
                    // The wax is still live. Cross the south lane in the
                    // loaded cart, turn north east of the marked rectangle.
                    r.Drive();
                    r.Roll(1.9);
                    r.Pivot(Math.PI / 2);
                    r.Step(69, 1);
                    r.Step(30, brake: true);
                    r.Pivot(0);
                    for (int i = 0; i < 80 && r.Sim.Cart.Position.Y > 8; ++i) r.Step(1, 1);
                    var crossing = r.Sim.Cart.Position;
                    Check.Eq(Effect.Wax, r.State.Incident.Effect);
                    Check.Eq(true, crossing.X > 19.6 && crossing.Y <= 8 && crossing.Y > 7.8,
                        "missed detour " + crossing);
                    r.Release();
                    r.Walk(20, 4);
                    r.Walk(12, 4);
                }
                Console.Write("{0}+{1}: first={2}@{3}", shift, gear, r.State.Incident.Target,
                    r.State.Incident.StartTick);
                for (int slot = 1; slot < 4; ++slot)
                {
                    r.Walk(12, 4);
                    if (slot == 2) { r.Walk(21.3, 4); r.Walk(21.3, 10); }
                    else r.Walk(slot == 1 ? 5.5 : 19.2, 4);
                    var rider = r.Sim.Passenger(slot);
                    Check.Eq(rider.Id, r.Grab(rider.Position).Holders[0]);
                    if (slot == 2)
                    {
                        r.Walk(20.3, 10.3);
                        r.Face(Math.PI);
                        r.Walk(20, 4);
                        r.Face(Math.PI / 2);
                    }
                    r.Walk(12, 4);
                    r.Face(0);
                    r.Walk(12, 3.57);
                    for (int i = 0; i < 130 && !r.State.Delivered.Contains(rider.Id); ++i) r.Step();
                    Check.Eq(true, r.State.Stamped.Contains(rider.Id), "no stamp at the lift");
                    Console.Write(" {0}@{1}", rider.Id, r.State.Tick);
                    r.Release();
                }
                Check.Eq(false, r.State.Delivered.Contains("A"));
                Check.Eq(true, r.Player.Focus.AtPanel);
                r.Step(50, use: true);
                Check.Eq(RoundEnd.ClockOut, r.State.Reason);
                Check.Eq(true, r.State.Passed);
                Check.Eq(300, r.State.Points);
                Console.WriteLine(" clock-out@{0} score={1}", r.State.Tick, r.State.Points);
            }
        }

        private static void TheChairMustBeVisibleAndAtMostTwoPointFourMetresAway()
        {
            foreach (double x in new[] { 14.4, 14.401, 9.599, 9.6 })
            {
                var r = Loaded("T1", "K");
                r.Walk(12, 8);
                r.Walk(x, 8);
                WaitFor(r, 299);
                Check.Eq(x == 14.4 || x == 9.6 ? Effect.Cancelled : Effect.Train,
                    r.Step(use: true).Incident.Effect, "range at x=" + x);
            }
            var corner = Loaded("T1", "K");
            corner.Walk(12, 9.8);
            corner.Walk(13.67, 9.8);
            WaitFor(corner, 339);
            var head = new PlanPoint(15.2, 8);
            Check.Eq(false, OfficeLayout.Visible(corner.Player.Position, head));
            Check.Eq(true, corner.Player.Position.DistanceTo(head) < 2.4);
            Check.Eq(Effect.Train, corner.Step(use: true).Incident.Effect, "through a desk");
            Check.Eq(null, corner.Player.Focus.UseTarget);
            var tail = Loaded("T2", "P");
            tail.Walk(12, 8);
            WaitFor(tail, 349);
            Check.Eq(Effect.Train, tail.Step(use: true).Incident.Effect, "standing on a trailing chair");
            Check.Eq(null, tail.Player.Focus.UseTarget);
        }

        private static Route Loaded(string key, string gear, int players = 1)
        {
            var r = new Route(key, gear, players);
            r.FirstPickup();
            r.SeatFromWest("A");
            Check.Eq(IncidentPhase.Warning, r.State.Incident.Phase);
            return r;
        }

        private static void WaitFor(Route r, int elapsed)
        {
            Check.Eq(true, r.State.Incident.Target != null && r.State.Incident.Elapsed <= elapsed,
                "missed event tick " + elapsed + " at " + r.State.Incident.Elapsed);
            r.Step(elapsed - r.State.Incident.Elapsed, brake: true);
            Check.Eq(elapsed, r.State.Incident.Elapsed);
        }

        private static void PhoneAtTheDeadlineDoesNotUnseatItsOwner()
        {
            foreach (bool mute in new[] { true, false })
            {
                var r = Loaded("M1", "K");
                r.Drive();
                WaitFor(r, 199);
                Check.Eq(1, r.State.Incident.WarningRemaining);
                Check.Eq("A", r.Player.Focus.UseTarget);
                r.Step(use: mute);
                Check.Eq(mute ? Effect.Cancelled : Effect.Return, r.State.Incident.Effect);
                Check.Eq(mute, r.State.Seats.Contains("A"));
                Check.Eq("cart", r.State.Holders[0]);
                Check.Eq(!mute, r.State.Returns.ContainsKey("A"));
            }
        }

        private static void OnlyTheCurrentLeadChairCanBeStopped()
        {
            // At tick 300 the first chair passes x=12. At tick 400 it
            // leaves and the second chair at x=16 takes over immediately.
            foreach (int tick in new[] { 300, 400, 450 })
            {
                var r = Loaded("T2", "P");
                r.Walk(12, 13.8);
                r.Walk(12, 8);
                if (tick >= 400) r.Walk(16, 8);
                WaitFor(r, 202);
                Check.Eq(IncidentPhase.Active, r.Step(use: true).Incident.Phase, "distant E");
                WaitFor(r, tick - 1);
                Check.Eq(Effect.Cancelled, r.Step(use: true).Incident.Effect,
                    "E at the moving leader on tick " + tick);
                Check.Eq(null, r.Player.Focus.UseTarget);
                Check.Eq(true, r.State.MustRelease);
                Check.Eq(true, r.State.Highlights.Contains("椅子让路"));
            }
        }

        private static Route Crossing(string key, string gear)
        {
            var r = Loaded(key, gear);
            r.Drive();
            r.Step(10, strafe: -1);
            for (int i = 0; i < 100 && r.Sim.Cart.Position.X > 12.28; ++i) r.Step(1, 1);
            r.Step(10, 1, 1);
            double stop = gear == "K" ? 1.125 : 1.5;
            for (int i = 0; i < 100 && r.Sim.Cart.Position.Y > 8.04 + stop; ++i) r.Step(1, 1);
            r.Step(32, brake: true);
            Check.Eq(true, r.Sim.Cart.Position.DistanceTo(new PlanPoint(12, 8)) < .4,
                "enter middle lane " + r.Sim.Cart.Position);
            return r;
        }

        private static void APassingTrainCanNudgeTheCartOnceWithOrWithoutADriver()
        {
            foreach (bool loose in new[] { false, true })
            {
                var r = Crossing("T2", "P");
                if (loose) r.Release();
                Check.Eq(true, r.State.Incident.Elapsed < 280);
                int count = 0;
                while (r.State.Incident.Elapsed < 501)
                {
                    var cart = r.Sim.Cart;
                    var player = r.Player;
                    r.Step(brake: true);
                    Check.Eq(true, r.Player.Position.DistanceTo(player.Position) < .18, "driver jolted");
                    Check.Eq(true, OfficeLayout.CanPass(player.Position, r.Player.Position, .31));
                    Check.Eq(true, OfficeLayout.CanPass(cart.Position, r.Sim.Cart.Position, OfficeLayout.CartRadius));
                    double angle = Route.Angle(r.Sim.Cart.Yaw - cart.Yaw);
                    if (Math.Abs(angle) < 1e-8) continue;
                    Check.Eq(IncidentPhase.Active, r.State.Incident.Phase);
                    Route.Near(Math.PI / 15, angle, "east away from the approaching chair");
                    ++count;
                }
                Check.Eq(1, count, "train crossing");
                Check.Eq(!loose, r.State.Holders.ContainsKey(0));
                Check.Eq("A", r.State.Seats[0]);
            }
        }

        private static void WaxChangesActualBrakeDistanceOnlyWhileActive()
        {
            foreach (var gear in new[] { "K", "P" })
            foreach (bool active in new[] { true, false })
            foreach (bool release in new[] { true, false })
            {
                var r = Crossing("W1", gear);
                r.Pivot(Math.PI / 2);
                WaitFor(r, active ? 310 : 600);
                r.Step(46, 1);
                var before = r.Sim.Cart;
                Route.Near(5.2, before.Speed);
                Check.Eq(true, before.Position.X > 14 && before.Position.X < 17);
                if (release) r.Release();
                r.Step(50, brake: !release);
                Route.Near(0, r.Sim.Cart.Speed);
                double moved = before.Position.DistanceTo(r.Sim.Cart.Position);
                Route.Near(gear == "K" ? (active ? 1.6875 : 1.125) : (active ? 2.25 : 1.5),
                    moved, "wax=" + active + " release=" + release);
                Console.WriteLine("{0} wax={1} release={2} brake {3:F4}m", gear, active, release, moved);
            }
        }
    }
}
