using System;
using System.Collections.Generic;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class EffectsCase
    {
        public static void Run()
        {
            WaitingNeverRevealsAnIncidentAndGearIsExplainedOnlyNearby();
            ExtraPersonGetsThePhoneAndOldSnapshotsDoNotMoveWithThem();
            WaxLivesForExactlyFourWarningAndEightActiveSeconds();
            EachChairEntersAndLeavesOnItsOwnTick();
            ASlowViewerHearsEachWarningJustOnce();
            ReboardingAtTheSameCartIsThrottledForTenTicks();
            StampingACallerDoesNotReportAReturnOrManualMute();
            StampingAnotherPassengerKeepsTheOriginalCallAlive();
            TwoStampsMakeOneChord();
            RescueAndDropAreSingleEdgesEvenDuringAContinuousTurn();
        }

        private static void StampingAnotherPassengerKeepsTheOriginalCallAlive()
        {
            var r = new Route("M1", "K", 2);
            r.Walk(12, 4, 1);
            r.Walk(5.5, 4, 1);
            Check.Eq("B", r.Grab(r.Sim.Passenger(1).Position, 1).Holders[1]);
            r.Walk(7.1, 4, 1);
            r.FirstPickup();
            r.Face(0);
            for (int i = 0; i < 80 && r.State.Incident.Target == null; ++i) r.Step(1, 1);
            Check.Eq("A", r.State.Incident.Target);
            r.Walk(12, 4, 1);
            r.Face(0, 1);
            r.Walk(12, 3.57, 1);
            for (int i = 0; i < 100 && r.State.Stamped.Count == 0; ++i) r.Step(slot: 1);
            Check.Eq(true, r.State.Stamped.Contains("B"));
            Check.Eq(IncidentPhase.Warning, r.State.Incident.Phase);
            Check.Eq(Cue.Delivered, r.Sim.Effects.Pulse.Flags);
            Check.Eq(null, r.Sim.Effects.Pulse.Actor, "B's delivery cannot silence A's phone");
            Check.Eq(true, r.Sim.Effects.Message.Contains("静音"));
            Check.Eq(Effect.Cancelled, r.Step(use: true).Incident.Effect);
            Check.Eq("A", r.Sim.Effects.Pulse.Actor);
        }

        private static void WaitingNeverRevealsAnIncidentAndGearIsExplainedOnlyNearby()
        {
            foreach (var key in new[] { "T2", "M1", "W2" })
            foreach (var gear in new[] { "P", "K" })
            {
                var r = new Route(key, gear);
                var opening = r.Sim.Effects;
                Check.Eq(Cue.OffDuty, opening.Pulse.Flags);
                Check.Eq(false, string.IsNullOrEmpty(opening.GearHint(r.Player)));
                Check.Eq(true, opening.GearHint(r.Player).Contains(gear == "P" ? "防滑" : "脚刹"));
                r.Walk(12, 4);
                r.Step(310);
                var effects = r.Sim.Effects;
                Check.Eq("", effects.Message);
                Check.Eq("", effects.GearHint(r.Player));
                Check.Eq(0, effects.RemainingTicks);
                Check.Eq(-1, effects.Leader);
                Check.Eq(false, effects.Chair(0).Visible);
                Check.Eq(0, effects.Recent.Count);
                Check.Eq(1, opening.Recent.Count, "old frame was changed");
            }
        }

        private static Route Trigger(string key, long id = 42, Action<OfficeEffects> opening = null)
        {
            var r = new Route(key, "P", id: id);
            if (opening != null) opening(r.Sim.Effects);
            r.FirstPickup();
            r.Face(0);
            for (int i = 0; i < 80 && r.State.Incident.Target == null; ++i) r.Step(1, 1);
            Check.Eq("A", r.State.Incident.Target);
            Check.Eq(0, r.State.Incident.Elapsed);
            return r;
        }

        private static void ExtraPersonGetsThePhoneAndOldSnapshotsDoNotMoveWithThem()
        {
            var r = new Route("M1", "K", 3);
            r.Walk(9.5, 13.8);
            Check.Eq("N2", r.Grab(r.Sim.Passenger(5).Position).Holders[0]);
            r.Face(Math.PI / 2);
            r.Walk(11, 13.8);
            var ringing = r.Sim.Effects;
            var caller = r.Sim.Passenger(5).Position;
            Check.Eq("N2", ringing.Incident.Target);
            Check.Eq(Gesture.Phone, ringing.GestureFor("N2"));
            Check.Eq(Gesture.None, ringing.GestureFor("D"), "not every phone belongs to Lin");
            Check.Eq(true, ringing.Message.Contains("静音"));
            Route.Near(0, ringing.FocusPoint.DistanceTo(caller));
            Route.Near(0, ringing.DirectionFrom(r.Player));
            r.Walk(12.4, 13.8);
            r.Step(35);
            r.Release();
            Check.Eq(true, r.Sim.Effects.FocusPoint.DistanceTo(caller) > 1);
            Route.Near(0, ringing.FocusPoint.DistanceTo(caller));
            r.Step(199 - r.State.Incident.Elapsed);
            Check.Eq(1, r.Sim.Effects.RemainingTicks);
            r.Step(use: true);
            Check.Eq(Cue.Muted, r.Sim.Effects.Pulse.Flags);
            Check.Eq("", r.Sim.Effects.Message);
            Check.Eq("N2", r.State.Seats[0]);
            Check.Eq(Gesture.None, r.Sim.Effects.GestureFor("N2"));
            Check.Eq(true, r.Sim.Effects.Pulse.Caption.Contains("静音"));
            r.Step(120);
            Check.Eq(0, r.State.Returns.Count);
            var missed = Trigger("M1");
            missed.Step(30, 1);
            missed.Step(170);
            Check.Eq(Cue.Return, missed.Sim.Effects.Pulse.Flags);
            Check.Eq("A", missed.Sim.Effects.Pulse.Actor);
            Check.Eq(true, missed.Sim.Effects.Pulse.Caption.Contains("收到"));
            Check.Eq(true, missed.State.Returns["A"].Walking);
            missed.Step();
            Check.Eq(Cue.None, missed.Sim.Effects.Pulse.Flags);
        }

        private static void WaxLivesForExactlyFourWarningAndEightActiveSeconds()
        {
            var r = Trigger("W1");
            var start = r.Sim.Effects;
            Check.Eq(200, start.RemainingTicks);
            Check.Eq(200, start.DurationTicks);
            Check.Eq(Cue.Wax, start.Pulse.Flags);
            Check.Eq(true, start.Message.Contains("南"));
            Route.Near(0, new PlanPoint(16.2, 8).DistanceTo(start.FocusPoint));
            r.Step(100);
            Route.Near(.5, r.Sim.Effects.Progress);
            r.Step(99);
            Check.Eq(false, r.Sim.Effects.Waxed(new PlanPoint(13, 8)));
            r.Step();
            Check.Eq(400, r.Sim.Effects.RemainingTicks);
            Check.Eq(Cue.None, r.Sim.Effects.Pulse.Flags);
            foreach (double x in new[] { 12.799, 12.8, 13, 19.6, 19.601 })
            foreach (double y in new[] { 6.999, 7, 8, 9, 9.001 })
                Check.Eq(x >= 12.8 && x <= 19.6 && y >= 7 && y <= 9,
                    r.Sim.Effects.Waxed(new PlanPoint(x, y)));
            r.Release();
            r.Walk(12, 8);
            r.Face(Math.PI / 2);
            r.Step(50, 1);
            Route.Near(16.5, r.Player.Position.X, "walking unaffected on wax");
            r.Step(599 - r.State.Incident.Elapsed);
            Check.Eq(true, r.Sim.Effects.Waxed(new PlanPoint(16, 8)));
            r.Step();
            Check.Eq("", r.Sim.Effects.Message);
            Check.Eq(false, r.Sim.Effects.Waxed(new PlanPoint(16, 8)));
        }

        private static void EachChairEntersAndLeavesOnItsOwnTick()
        {
            var r = Trigger("T2");
            var warning = r.Sim.Effects;
            Check.Eq(Cue.Train, warning.Pulse.Flags);
            Check.Eq(Gesture.Wave, warning.GestureFor("B"));
            Check.Eq(Gesture.None, warning.GestureFor("A"));
            Check.Eq(true, warning.Chair(0).Visible);
            Check.Eq(false, warning.Chair(0).Moving);
            Check.Eq(true, warning.Chair(2).Position.X < warning.Chair(1).Position.X);
            Check.Eq(null, r.Player.Focus.UseTarget);
            r.Step(200);
            Check.Eq(Gesture.None, r.Sim.Effects.GestureFor("B"));
            for (int t = 0; t < 300; ++t)
            {
                var e = r.Sim.Effects;
                Check.Eq(t < 200 ? 0 : t < 250 ? 1 : 2, e.Leader);
                Check.Eq(300 - t, e.RemainingTicks);
                for (int i = 0; i < 3; ++i)
                {
                    var c = e.Chair(i);
                    Check.Eq(t < 200 + 50 * i, c.Visible);
                    Check.Eq(t >= 50 * i && t < 200 + 50 * i, c.Moving);
                    if (!c.Moving) continue;
                    Route.Near(4 + .08 * (t - 50 * i), c.Position.X);
                    Route.Near(8, c.Position.Y);
                    if (i == e.Leader) Check.Eq(c.Position, e.FocusPoint);
                }
                r.Step();
            }
            Check.Eq(-1, r.Sim.Effects.Leader);
            Check.Eq(false, r.Sim.Effects.Chair(2).Visible);
            Check.Eq("", r.Sim.Effects.Message);
            var ended = Trigger("T2");
            ended.Sim.Tick(null, new[] { 0 });
            Check.Eq(false, ended.Sim.Effects.Chair(0).Visible);
            Check.Eq("", ended.Sim.Effects.Message);
            Check.Eq(0, ended.Sim.Effects.Recent.Count);
        }

        private static void ASlowViewerHearsEachWarningJustOnce()
        {
            foreach (var shift in new[] { "M2", "T1", "W1" })
            {
                var log = new List<CuePulse>();
                var reader = new CueReader(42);
                var r = Trigger(shift, 42, view => reader.Read(view, log.Add));
                var first = r.Sim.Effects;
                r.Step(4);
                reader.Read(r.Sim.Effects, log.Add);
                reader.Read(first, log.Add);
                reader.Read(r.Sim.Effects, log.Add);
                r.Step(10);
                reader.Read(r.Sim.Effects, log.Add);
                var fresh = Trigger(shift, 43);
                reader.Read(fresh.Sim.Effects, log.Add);
                Check.Eq(2, log.Count);
                Check.Eq(Cue.OffDuty, log[0].Flags);
                Check.Eq(shift == "M2" ? Cue.Recall : shift == "T1" ? Cue.Train : Cue.Wax, log[1].Flags);
                Check.Eq(r.State.Incident.StartTick, log[1].Tick);
                Check.Eq(true, log[1].Caption.Length > 0);
                new CueReader(43).Read(fresh.Sim.Effects, log.Add);
                Check.Eq(3, log.Count, "late viewer should not replay the expired opening bell");
            }
        }

        private static void ReboardingAtTheSameCartIsThrottledForTenTicks()
        {
            foreach (int gap in new[] { 9, 10 })
            {
                var r = new Route();
                r.FirstPickup();
                r.SeatFromWest("A");
                Check.Eq(Cue.Load, r.Sim.Effects.Pulse.Flags);
                r.Step(gap - 2);
                Check.Eq("A", r.Grab(r.Sim.Passenger(0).Position).Holders[0]);
                Check.Eq("A", r.Release().Seats[0]);
                Check.Eq(gap == 9 ? Cue.None : Cue.Load, r.Sim.Effects.Pulse.Flags);
            }
        }

        private static void StampingACallerDoesNotReportAReturnOrManualMute()
        {
            var r = new Route("M1");
            r.Walk(12, 4);
            r.Walk(5.5, 4);
            Check.Eq("B", r.Grab(r.Sim.Passenger(1).Position).Holders[0]);
            r.Walk(12, 4);
            r.Face(0);
            r.Walk(12, 3.57);
            for (int i = 0; i < 100 && r.State.Delivered.Count == 0; ++i) r.Step();
            Check.Eq("B", r.State.Incident.Target);
            Check.Eq(Cue.Delivered, r.Sim.Effects.Pulse.Flags);
            Check.Eq("B", r.Sim.Effects.Pulse.Actor);
            Check.Eq("", r.Sim.Effects.Message);
            Check.Eq(0, r.State.Returns.Count);
        }

        private static void TwoStampsMakeOneChord()
        {
            var r = new Route("W1", "K", 3);
            r.FirstPickup();
            r.SeatFromWest("A");
            r.Walk(9.5, 13.8);
            Check.Eq("N2", r.Grab(r.Sim.Passenger(5).Position).Holders[0]);
            r.SeatFromWest("N2");
            r.Drive();
            r.Step(5, strafe: -1);
            for (int i = 0; i < 150 && r.Sim.Cart.Position.X > 12.02; ++i) r.Step(1, 1);
            r.Step(5, 1, 1);
            for (int i = 0; i < 100 && r.Sim.Cart.Position.Y > 3.6; ++i) r.Step(1, 1);
            for (int i = 0; i < 100 && r.State.Stamped.Count == 0; ++i) r.Step(brake: true);
            Check.Eq(2, r.State.Stamped.Count);
            Check.Eq(Cue.Delivered, r.Sim.Effects.Pulse.Flags);
            Check.Eq(2, r.Sim.Effects.Pulse.DeliveredCount);
            r.Step(39);
            Check.Eq(Cue.Delivered, r.Sim.Effects.Latest(Cue.Delivered).Flags);
            r.Step();
            Check.Eq(Cue.None, r.Sim.Effects.Latest(Cue.Delivered).Flags);
        }

        private static void RescueAndDropAreSingleEdgesEvenDuringAContinuousTurn()
        {
            foreach (string gear in new[] { "K", "P" })
            {
                var r = new Route("T2", gear);
                r.FirstPickup();
                r.SeatFromWest("A");
                r.Walk(12, 4);
                r.Walk(5.5, 4);
                Check.Eq("E", r.Grab(r.Sim.Passenger(1).Position).Holders[0]);
                r.Walk(12, 4);
                r.Face(0);
                r.Walk(12, 13.8);
                r.SeatFromWest("E");
                r.Drive();
                r.Step(10, strafe: -1, brake: true);
                Route.Near(-.48, r.Sim.Cart.Yaw, "turn into the centre aisle");
                for (int i = 0; i < 130 && r.Sim.Cart.Position.X > 12.28; ++i) r.Step(1, 1);
                r.Step(10, 1, 1);
                double brake = gear == "K" ? 1.125 : 1.5;
                for (int i = 0; i < 190 && r.Sim.Cart.Position.Y > 3.97 + brake; ++i) r.Step(1, 1);
                r.Step(35, brake: true);
                r.Pivot(Math.PI / 2);
                for (int i = 0; i < 220 && r.Sim.Cart.Position.X < 23.03 - brake; ++i) r.Step(1, 1);
                r.Step(35, brake: true);
                r.Pivot(Math.PI);
                for (int i = 0; i < 110 && r.Sim.Cart.Position.Y < 7.7; ++i) r.Step(1, 1);
                int saveAt = gear == "K" ? 23 : 33;
                int dropAt = 75 + 2 * saveAt;
                for (int t = 1; t <= dropAt; ++t)
                {
                    r.Step(1, 1, 1);
                    var pulse = r.Sim.Effects.Pulse;
                    Check.Eq(-1, r.Sim.Effects.SlipSide);
                    Check.Eq(t == 1 ? Cue.Skid : t == saveAt ? Cue.Rescue : t == dropAt ? Cue.Drop : Cue.None,
                        pulse.Flags, "during held turn t=" + t);
                    if (t == saveAt)
                    {
                        Check.Eq("A", pulse.SavedId);
                        Check.Eq(Gesture.Catch, r.Sim.Effects.GestureFor("E"));
                        Check.Eq(Gesture.None, r.Sim.Effects.GestureFor("A"));
                    }
                    if (t == saveAt + 40) Check.Eq(Gesture.None, r.Sim.Effects.GestureFor("E"));
                    if (t == dropAt) Check.Eq("A", pulse.DroppedId);
                }
                Console.WriteLine("{0} turn: skid@1 rescue@{1} fall@{2}", gear, saveAt, dropAt);
            }
        }
    }
}
