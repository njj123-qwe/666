using System;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class ChairCase
    {
        public static void Run()
        {
            DryHallSlideCoastsEightToTenMetres();
            AShortRightClickSurvivesButAHoldNeverRepeats();
            ASlideReplacesLoadingOnlyWhenRequested();
            InvalidAttemptsDoNotSendAnyone();
            OnlyAFreshRightPressCanRelaunch();
            ADirectShotSlowsAndStampsOnce();
            ARightClickCannotDisruptAHeldHandover();
            BadAnglesMissAndSoloCanRecover();
            AGlancingHitScrapesAlongTheLiftAndAHeadOnHitStops();
            AThinLiftWallBlocksTheChairAndBothHands();
            TheWholeDisplayedStepClearsACabinetCorner();
            TwoTeammatesCanInterceptButOnlyOneWins();
            TheOtherFloorCannotCatchAChairAtTheSameCoordinates();
            AnUnansweredPhoneCancelsTheChair();
            ACartEjectionOnRightClickDoesNotBecomeAChair();
        }

        private static TowerWalk LineUp(double y = 14.96, int players = 1, string hazard = "W", double x = 12)
        {
            var w = new TowerWalk(players, hazard);
            w.Walk(12, 12);
            w.Grab(0);
            w.Face(0);
            w.Walk(x, y);
            w.Wait(50);
            Check.Eq("A", w.State.Holders[0]);
            return w;
        }

        private static PassengerBody Send(TowerWalk w, double degrees = 0, int slot = 0)
        {
            var input = w.Input(slot);
            input.YawDelta = Route.Angle(degrees * Math.PI / 180 - w.Sim.Player(slot).Yaw);
            input.SlidePressed = true;
            w.Sim.Tick(new[] { input });
            Check.Eq(0, w.State.Holders.Count);
            var rider = w.Sim.Passenger(0);
            Check.Eq(true, rider.Rolling);
            Check.Eq(w.State.Tick, rider.SlideTick);
            Check.Eq(1, w.Sim.Effects.ChairActions.Count);
            Check.Eq(-1, w.Sim.Effects.ChairActions[0].Catcher);
            Route.Near(degrees * Math.PI / 180, rider.Yaw, "use the releasing player's new heading");
            return rider;
        }

        private static void DryHallSlideCoastsEightToTenMetres()
        {
            var w = LineUp();
            var release = Send(w);
            int rolling = 0;
            double speed = release.Velocity.Length;
            for (int step = 0; step < 150; ++step)
            {
                var held = w.Input();
                held.GrabHeld = true;
                w.Sim.Tick(new[] { held });
                Check.Eq(0, w.State.Holders.Count, "holding left is not a new catch");
                Check.Eq(0, w.Sim.Effects.ChairActions.Count);
                var rider = w.Sim.Passenger(0);
                if (rider.Rolling) ++rolling;
                Check.Eq(true, rider.Velocity.Length <= speed + 1e-8);
                speed = rider.Velocity.Length;
            }
            var stopped = w.Sim.Passenger(0);
            double metres = release.Position.DistanceTo(stopped.Position);
            Check.Eq(true, metres >= 8 && metres <= 10, "right-click travel = " + metres + " m");
            Check.Eq(true, rolling >= 50, "leave a visible catch window");
            Check.Eq(true, stopped.OnChair);
            Check.Eq(false, stopped.Rolling);
            Check.Eq(0d, stopped.Velocity.Length);
            Route.Near(metres, stopped.SlideMetres);
            Route.Near(12, stopped.Position.X);
            Check.Eq(0, w.State.Points);
            Console.WriteLine("dry release={0} metres={1:F3} rollingSteps={2} stop={3}",
                release.SlideTick, metres, rolling, stopped.Position);
        }

        private static void AShortRightClickSurvivesButAHoldNeverRepeats()
        {
            var w = new TowerWalk();
            w.Walk(12, 12);
            w.Grab(0);
            var buffer = new IntentBuffer();
            buffer.SetSlide(true);
            buffer.SetSlide(false);
            w.Sim.Tick(new[] { buffer.Read(303, 0, w.State.Tick + 1) });
            Check.Eq(true, w.Sim.Passenger(0).Rolling);
            Check.Eq("A", w.State.Incident.Target);
            Check.Eq(w.State.Tick, w.State.Incident.StartTick);
            Check.Eq(200, w.State.Incident.WarningRemaining);
            Check.Eq(false, buffer.Read(303, 0, 1000).SlidePressed);
            int presses = 0;
            for (int i = 0; i < 80; ++i)
            {
                buffer.SetSlide(true);
                if (buffer.Read(303, 0, 1001 + i).SlidePressed) ++presses;
            }
            Check.Eq(1, presses);
        }

        private static void ASlideReplacesLoadingOnlyWhenRequested()
        {
            foreach (bool tap in new[] { false, true })
            foreach (bool slide in new[] { false, true })
            {
                var w = new TowerWalk();
                w.Walk(12, 12);
                var buffer = new IntentBuffer { TapMode = tap };
                buffer.Look(w.GrabAt(w.Sim.Passenger(0).Position).YawDelta, 0);
                buffer.SetGrab(true);
                w.Sim.Tick(new[] { buffer.Read(303, 0, w.State.Tick + 1) });
                if (tap)
                {
                    buffer.SetGrab(false);
                    w.Sim.Tick(new[] { buffer.Read(303, 0, w.State.Tick + 1) });
                }
                w.Face(Math.PI / 2);
                w.Walk(12.4, 13.8);
                w.Wait(35);
                Check.Eq(HandAction.Seat, w.Sim.Player(0).Focus.Hand);
                buffer.SetGrab(tap);
                buffer.SetSlide(slide);
                w.Sim.Tick(new[] { buffer.Read(303, 0, w.State.Tick + 1) });
                Check.Eq(0, w.State.Holders.Count);
                Check.Eq(slide ? null : "A", w.State.Seats[0]);
                Check.Eq(null, w.State.Seats[1]);
                Check.Eq(slide, w.Sim.Passenger(0).Rolling);
                Check.Eq(slide ? 1 : 0, w.Sim.Effects.ChairActions.Count);
                Check.Eq(!slide, (w.Sim.Effects.Pulse.Flags & Cue.Load) != 0);
            }
        }

        private static void InvalidAttemptsDoNotSendAnyone()
        {
            var w = new TowerWalk(2);
            var input = w.Input();
            input.SlidePressed = true;
            w.Sim.Tick(new[] { input });
            w.Walk(12, 12);
            w.Grab(0);
            var other = w.Input(1);
            other.SlidePressed = true;
            w.Sim.Tick(new[] { input, other });
            var wrong = w.Input();
            wrong.SlidePressed = true;
            wrong.Target = "B";
            w.Sim.Tick(new[] { wrong });
            Check.Eq("A", w.State.Holders[0]);
            Check.Eq(IncidentPhase.Idle, w.State.Incident.Phase);
            Check.Eq(false, w.Sim.Passenger(0).OnChair);

            w = new TowerWalk(2);
            w.Walk(13.8, 14.96);
            w.Sim.Tick(new[] { w.GrabAt(w.Sim.Cart.Handle) });
            var driver = w.Input();
            driver.SlidePressed = true;
            w.Sim.Tick(new[] { driver });
            Check.Eq("cart", w.State.Holders[0]);
            w.Walk(12, 12, 1);
            w.Grab(0, 1);
            var departing = w.Input(1);
            departing.SlidePressed = true;
            w.Sim.Tick(new[] { departing }, new[] { 1 });
            Check.Eq(false, w.Sim.Passenger(0).OnChair);
            Check.Eq(IncidentPhase.Idle, w.State.Incident.Phase);
            var old = new Route();
            old.FirstPickup();
            var ignored = old.Intent();
            ignored.SlidePressed = true;
            old.Sim.Tick(new[] { ignored });
            Check.Eq("A", old.State.Holders[0], "classic controls are unchanged");
        }

        private static void ADirectShotSlowsAndStampsOnce()
        {
            var w = LineUp(11.2);
            var release = Send(w);
            int entered = 0, first = 0, stamp = 0, stamps = 0;
            for (int i = 0; i < 175; ++i)
            {
                w.Wait(1);
                var rider = w.Sim.Passenger(0);
                if (entered == 0 && OfficeLayout.Delivery.Contains(rider.Position))
                {
                    entered = w.State.Tick;
                    Check.Eq(true, rider.Velocity.Length > .65, "do not stop abruptly at the door");
                }
                if (rider.Velocity.Length >= .65) Check.Eq(0, w.State.Progress["A"]);
                if (first == 0 && w.State.Progress["A"] > 0) first = w.State.Tick;
                stamps += w.State.Stamped.Count;
                if (w.State.Stamped.Contains("A")) stamp = w.State.Tick;
                Check.Eq(stamp == 0 ? 0 : 100, w.State.Points);
            }
            Check.Eq(true, entered > release.SlideTick && first > entered);
            Check.Eq(50, stamp - first + 1);
            Check.Eq(1, stamps);
            Check.Eq(false, w.Sim.Passenger(0).Active);
            Check.Eq(false, w.Sim.Passenger(0).OnChair);
            Console.WriteLine("straight release={0} enter={1} firstSlow={2} stamp={3} stamps={4}",
                release.SlideTick, entered, first, stamp, stamps);
        }

        private static void OnlyAFreshRightPressCanRelaunch()
        {
            var w = LineUp();
            var first = w.Release();
            first.SlidePressed = true;
            w.Sim.Tick(new[] { first });
            Check.Eq(true, w.Sim.Passenger(0).Rolling);
            var catchNow = w.GrabAt(w.Sim.Passenger(0).Position);
            catchNow.SlidePressed = true;
            w.Sim.Tick(new[] { catchNow });
            Check.Eq("A", w.State.Holders[0]);
            w.Wait(2);
            first.SlidePressed = false;
            w.Sim.Tick(new[] { first });
            var sticky = w.Input();
            sticky.SlidePressed = true;
            w.Sim.Tick(new[] { sticky });
            Check.Eq("A", w.State.Holders[0], "only a fresh sample can release the button");
            w.Sim.Tick(new[] { w.Input() });
            Send(w);
        }

        private static void ARightClickCannotDisruptAHeldHandover()
        {
            var w = LineUp(11.2);
            w.Walk(12, 3.15);
            for (int i = 0; i < 80 && w.State.Progress["A"] == 0; ++i) w.Wait(1);
            Check.Eq(1, w.State.Progress["A"]);
            for (int before = 1; before < 50; ++before)
            {
                var input = w.Input();
                input.SlidePressed = before == 1 || before == 24 || before == 49;
                w.Sim.Tick(new[] { input });
                Check.Eq(before + 1, w.State.Progress["A"]);
                Check.Eq(0, w.Sim.Effects.ChairActions.Count);
                Check.Eq(before < 49, w.State.Holders.ContainsKey(0));
            }
            Check.Eq("A", w.State.Stamped[0]);
            Check.Eq(100, w.State.Points);
        }

        private static void BadAnglesMissAndSoloCanRecover()
        {
            foreach (int angle in new[] { -23, 23 })
            {
                var w = LineUp(11.2);
                Send(w, angle);
                w.Wait(170);
                var rider = w.Sim.Passenger(0);
                Check.Eq(false, rider.Rolling);
                Check.Eq(true, rider.Active && rider.OnChair);
                Check.Eq(0, w.State.Points);
                Console.WriteLine("miss angle={0} stop={1}", angle, rider.Position);
                if (angle > 0) continue;
                w.Walk(rider.Position.X, rider.Position.Y + 1.4);
                w.Grab(0);
                Check.Eq(false, w.Sim.Passenger(0).OnChair);
                Check.Eq(0, w.Sim.Effects.ChairActions.Count, "a stopped pickup is not a relay");
                w.Walk(rider.Position.X, 5);
                w.Walk(12, 5);
                w.FinishDelivery(0);
                Check.Eq(100, w.State.Points);
            }
        }

        private static void AGlancingHitScrapesAlongTheLiftAndAHeadOnHitStops()
        {
            var w = LineUp(7.1);
            var before = Send(w, 16);
            bool scraped = false;
            var map = w.Sim.Layout.For(0);
            for (int i = 0; i < 65; ++i)
            {
                w.Wait(1);
                var after = w.Sim.Passenger(0);
                Check.Eq(true, map.CanPass(before.Position, after.Position, .32), "swept arc clipped a corner");
                // The radius first touches the rounded corner. It keeps northward
                // motion while the rightward component turns back into the cab.
                if (before.Position.DistanceTo(new PlanPoint(13.05, 3.01)) < .34 &&
                    before.Velocity.X > 0 && after.Velocity.X < 0 && after.Velocity.Y < -1)
                    scraped = true;
                before = after;
            }
            Console.WriteLine("scrape angle=16 stop={0}", before.Position);
            Check.Eq(true, scraped);
            Check.Eq(true, before.Position.X < 12.731);
            w = LineUp(7.1, x: 10.85);
            Send(w);
            w.Wait(100);
            var stopped = w.Sim.Passenger(0);
            Route.Near(3.33, stopped.Position.Y, "stops at the end of the door frame");
            Check.Eq(false, stopped.Rolling);
            Check.Eq(0, w.State.Points);
        }

        private static void AThinLiftWallBlocksTheChairAndBothHands()
        {
            var w = LineUp(6, players: 2);
            w.Walk(8.15, 5);
            w.Walk(8.15, 1.6);
            w.Face(Math.PI / 2);
            w.Walk(12, 1.6, 1);
            Send(w, 90);
            w.Wait(25);
            var rider = w.Sim.Passenger(0);
            Route.Near(10.43, rider.Position.X, "20 cm side wall");
            Check.Eq(false, rider.Rolling);
            Check.Eq(true, rider.Position.DistanceTo(w.Sim.Player(1).Position) < 2.1);
            w.Sim.Tick(new[] { w.GrabAt(rider.Position, 1) });
            Check.Eq(0, w.State.Holders.Count, "cannot reach through the lift wall");
            w.Walk(9, 1.6);
            w.Grab(0);
            Check.Eq(false, w.Sim.Passenger(0).OnChair);
        }

        private static void TheWholeDisplayedStepClearsACabinetCorner()
        {
            var map = new TowerWalk().Sim.Layout.For(0);
            var rider = new PassengerBody { Id = "A", Active = true, Position = new PlanPoint(-6.64, 4) };
            ChairSlide.Launch(ref rider, 1, 0, Math.PI + 15 * Math.PI / 180);
            for (int step = 1; step <= 110 && rider.Rolling; ++step)
            {
                var previous = rider.Position;
                ChairSlide.Move(ref rider, map);
                Check.Eq(true, map.CanPass(previous, rider.Position, .32), "cabinet tangent at step " + step);
            }
            Check.Eq(false, rider.Rolling);
        }

        private static void TwoTeammatesCanInterceptButOnlyOneWins()
        {
            var w = LineUp(players: 3);
            w.Walk(11.25, 7, 1);
            w.Walk(12.75, 7, 2);
            int firstEvent = w.State.Incident.StartTick;
            var launch = Send(w);
            w.Wait(31);
            var incoming = w.Sim.Passenger(0);
            Check.Eq(true, incoming.Rolling && incoming.Velocity.Length > 4);
            var result = w.Sim.Tick(new[] { w.GrabAt(incoming.Position, 2), w.GrabAt(incoming.Position, 1) });
            int claims = result.Holders.Count;
            Check.Eq(1, claims);
            Check.Eq("A", result.Holders[1]);
            Check.Eq(0, result.Points);
            Check.Eq(false, w.Sim.Passenger(0).OnChair);
            Check.Eq(0d, w.Sim.Passenger(0).Velocity.Length);
            var action = w.Sim.Effects.ChairActions[0];
            Check.Eq(launch.SlideTick, action.SlideTick);
            Check.Eq(1, action.Catcher);
            Check.Eq(0, action.Sender);
            Check.Eq(0, action.Floor);
            Check.Eq("A", action.Id);
            w.Face(0, 1);
            w.Wait(45);
            var second = Send(w, slot: 1);
            w.Wait(165);
            Check.Eq(100, w.State.Points);
            Check.Eq(1, w.State.Delivered.Count);
            Check.Eq(firstEvent, w.State.Incident.StartTick);
            Console.WriteLine("relay launch={0} catch={1} claims={2} relaunch={3} incident={4}",
                launch.SlideTick, action.Tick, claims, second.SlideTick, firstEvent);
        }

        private static void AnUnansweredPhoneCancelsTheChair()
        {
            foreach (int lead in new[] { 1, 25 })
            foreach (bool mute in new[] { false, true })
            {
                if (lead > 1 && mute) continue;
                var w = LineUp(hazard: "M");
                w.Wait(w.State.Incident.WarningRemaining - lead);
                var cmd = w.Input();
                cmd.SlidePressed = true;
                cmd.UseHeld = mute;
                w.Sim.Tick(new[] { cmd });
                if (lead > 1) Check.Eq(true, w.Sim.Passenger(0).Rolling);
                w.Wait(lead - 1);
                Check.Eq(200, w.State.Incident.Elapsed);
                Check.Eq(mute ? Effect.Cancelled : Effect.Return, w.State.Incident.Effect);
                Check.Eq(mute, w.Sim.Passenger(0).OnChair);
                Check.Eq(mute ? 1 : 0, w.Sim.Effects.ChairActions.Count);
                Check.Eq(0, w.State.Holders.Count);
                if (mute) continue;
                w.Wait(230);
                var home = w.Sim.Passenger(0);
                Route.Near(0, home.Position.DistanceTo(new PlanPoint(10, 12)));
                Check.Eq(0d, home.Velocity.Length);
                Check.Eq(0, w.State.Points);
            }
        }

        private static void TheOtherFloorCannotCatchAChairAtTheSameCoordinates()
        {
            var w = LineUp(players: 2);
            w.Blue(1);
            w.Ride(1);
            w.Walk(16.8, 5, 1);
            w.Walk(12, 5, 1);
            w.Walk(12, 7, 1);
            Send(w);
            w.Wait(31);
            var incoming = w.Sim.Passenger(0);
            Check.Eq(1, w.Sim.Player(1).Floor);
            Check.Eq(true, incoming.Position.DistanceTo(w.Sim.Player(1).Position) < 2.1);
            w.Sim.Tick(new[] { w.GrabAt(incoming.Position, 1) });
            Check.Eq(0, w.State.Holders.Count);
            Check.Eq(0, w.Sim.Effects.ChairActions.Count);
            Check.Eq(true, w.Sim.Passenger(0).Rolling);
        }

        private static void ACartEjectionOnRightClickDoesNotBecomeAChair()
        {
            var w = new TowerWalk();
            w.Walk(12, 12);
            w.Grab(0);
            w.Face(Math.PI / 2);
            w.Walk(12.4, 13.8);
            w.Wait(35);
            w.Sim.Tick(new[] { w.Release() });
            Check.Eq("A", w.State.Seats[0]);
            w.Walk(13.8, 14.96);
            w.Sim.Tick(new[] { w.GrabAt(w.Sim.Cart.Handle) });
            for (int step = 0; step < 41; ++step)
            {
                var command = w.Input();
                command.Forward = 1;
                if (step >= 18) command.Strafe = 1;
                command.SlidePressed = step == 40;
                w.Sim.Tick(new[] { command });
            }
            Check.Eq("cart", w.State.Holders[0]);
            Check.Eq("A", w.State.Slip.DroppedId);
            Check.Eq(0, w.Sim.Effects.ChairActions.Count);
            var ejected = w.Sim.Passenger(0);
            w.Wait(1);
            Check.Eq(false, w.Sim.Passenger(0).OnChair);
            Check.Eq(true, w.Sim.Passenger(0).Position.DistanceTo(ejected.Position) > .05);
        }
    }
}
