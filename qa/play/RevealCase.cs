using System;
using System.Collections.Generic;
using System.IO;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class RevealCase
    {
        private static readonly Roster Shifts = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));

        public static void Run()
        {
            ASlowViewerNeverStartsAnAlertOnTheResultSlip();
            AStampOnTheDeadlineStillPlays();
            OpeningFramesTheFirstPersonAndLiftWithoutSpendingATick();
            DoubleStartAndRepeatedRematchesUseOneContinuousBag();
            PausedInputNeverMovesThePlayerOrRunsTheClock();
            AbandoningClearsTheHeldPersonAndRejectsLateInput();
            RealReturnsAreReportedOnceAfterAFullRun();
            ReturnHasPriorityOverAnEarlierRescueInTheSameRound();
            BadContentFallsBackToSoloPracticeOnly();
        }

        private static void ReturnHasPriorityOverAnEarlierRescueInTheSameRound()
        {
            var shift = Shifts.Create("M2", "K", 1);
            var round = new Round(shift, 16);
            for (int tick = 1; tick <= 560; ++tick)
            {
                var step = new Frame(16, tick);
                if (tick == 1) step.Inputs.Add(new RoundInput(0, HandAction.Grab, "C"));
                if (tick == 2) step.Inputs.Add(new RoundInput(0, HandAction.Seat, seat: 0));
                if (tick == 3) step.Inputs.Add(new RoundInput(0, HandAction.Grab, "E"));
                if (tick == 4) step.Inputs.Add(new RoundInput(0, HandAction.Seat, seat: 1));
                if (tick >= 5 && tick <= 27) { step.CartSpeed = 4; step.YawRadians = 2; }
                if (tick > 510) foreach (string id in shift.Ids)
                    step.Passengers.Add(new PassengerSample(id, 12, 1, 0));
                var frame = round.Step(step);
                if (tick == 27) Check.Eq("C", frame.Slip.SavedId);
                if (tick == 202) Check.Eq(Effect.Return, frame.Incident.Effect);
            }
            Check.Eq(RoundEnd.AllHome, round.Current.Reason);
            Check.Eq(2, round.Current.Highlights.Count);
            var summary = new RoundSummary(round.Current, 1, 0);
            Check.Eq("收到后跑回工位", summary.Story);
        }

        private static void BadContentFallsBackToSoloPracticeOnly()
        {
            foreach (string content in new[] { null, "", "M1,broken" })
            {
                var room = new LocalSession(new Deck(Roster.LoadOrPractice(content), 9));
                Check.Eq(null, room.Open(2), "practice must never start a group");
                AssertClosed(room);
                var shift = room.Open();
                Check.Eq(true, shift.Practice);
                Check.Eq("ABCD", string.Concat(shift.Ids));
                Check.Eq("P", shift.Gear);
                var r = new Route(room);
                r.FirstPickup();
                r.SeatFromWest("A");
                Check.Eq(IncidentPhase.Idle, r.State.Incident.Phase);
                Check.Eq("", r.Sim.Effects.Message);
                r.Step(r.State.Remaining);
                Check.Eq(false, room.Summary.Recordable);
            }
        }

        private static void OpeningFramesTheFirstPersonAndLiftWithoutSpendingATick()
        {
            var shift = Shifts.Create("M1", "K", 4);
            Route.Near(0, new OfficeSimulation(shift, 17).Player(0).Yaw, "raw motion test starts due north");
            var sim = OfficeSimulation.Open(shift, 17);
            Check.Eq(0, sim.Current.Tick);
            Check.Eq(5250, sim.Current.Remaining);
            for (int i = 0; i < 4; ++i)
            {
                var viewer = sim.Player(i);
                Route.Near(-28, viewer.Yaw * 180 / Math.PI);
                foreach (var target in new[] { sim.Passenger(0).Position, OfficeSimulation.Panel })
                {
                    var offset = Route.Angle(Route.Look(viewer.Position, target) - viewer.Yaw);
                    Check.Eq(true, Math.Abs(offset * 180 / Math.PI) < 37.5, "framed at 75 degrees");
                }
            }
            for (int i = 1; i <= 11; ++i)
                sim.Tick(new[] { new PlayerIntent(17, 0, i) { Forward = 1 } });
            Route.Near(11.535, sim.Player(0).Position.X, "walking respects the opening bearing");
            Route.Near(13.126, sim.Player(0).Position.Y);
            Check.Eq("A", sim.Player(0).Focus.Target);
            Check.Eq(HandAction.Grab, sim.Player(0).Focus.Hand);
            Check.Eq("A", sim.Tick(new[] { new PlayerIntent(17,0,12)
                { GrabPressed = true, GrabHeld = true } }).Holders[0]);
        }

        private static void AssertClosed(LocalSession room)
        {
            Check.Eq(SessionStage.Door, room.Stage);
            Check.Eq(null, room.Shift, "no random choice outside");
            Check.Eq(null, room.Simulation, "no cast, effects or points outside");
            Check.Eq(null, room.Summary, "no result on the door");
            Check.Eq(false, room.Paused);
            Check.Eq(null, room.Tick(null));
        }

        private static void DoubleStartAndRepeatedRematchesUseOneContinuousBag()
        {
            var room = new LocalSession(new Deck(Shifts, 171));
            string[] keys = { "M1", "T2", "W1", "T1", "M2", "W2" };
            string[] gears = { "K", "P", "K", "P", "P", "K" };
            for (int i = 0; i < 6; ++i)
            {
                AssertClosed(room);
                var first = room.Open();
                var sim = room.Simulation;
                Check.Eq(keys[i], first.Key);
                Check.Eq(gears[i], first.Gear);
                Check.Eq(first, room.Open(2), "double open cannot draw or change population");
                Check.Eq(sim, room.Simulation);
                Check.Eq(SessionStage.Playing, room.Stage);
                Check.Eq(false, room.Rematch(), "no result yet");
                Check.Eq(null, room.Summary);
                Check.Eq(0, sim.Current.Points);
                Check.Eq(0, sim.Current.Tick);
                Check.Eq(Cue.OffDuty, sim.Effects.Pulse.Flags);
                for (int t = 0; t < 9000; ++t) room.Tick(null);
                Check.Eq(SessionStage.Results, room.Stage);
                Check.Eq(null, room.Open(), "results cannot silently open a new door");
                Check.Eq(false, room.Summary.Passed);
                Check.Eq(false, room.Summary.Recordable);
                Check.Eq("本班 4 人", room.Summary.Story);
                Check.Eq(9000, room.Summary.Ticks);
                Check.Eq(true, room.Rematch());
                Check.Eq(false, room.Rematch(), "repeat click stays outside");
            }
            AssertClosed(room);
            Check.Eq(true, room.Open().Hazard != "W", "new bag still excludes the last incident");
            Console.WriteLine("Six real draws, six timeouts, next bag opened, no repeated incident");
        }

        private static void PausedInputNeverMovesThePlayerOrRunsTheClock()
        {
            var room = new LocalSession(new Deck(Shifts, 171));
            Check.Eq(false, room.Pause());
            room.Open();
            var opening = room.Simulation.Current;
            var walk = new PlayerIntent(opening.RoundId, 0, 1) { Forward = 1 };
            Check.Eq(true, room.Pause());
            for (int t = 0; t < 100; ++t) Check.Eq(opening, room.Tick(new[] { walk }));
            Route.Near(14, room.Simulation.Player(0).Position.Y);
            Check.Eq(true, room.Resume());
            Check.Eq(8999, room.Tick(new[] { walk }).Remaining);
            Check.Eq(true, room.Simulation.Player(0).Position.X < 12);
            room.ReturnToLobby();
            room.Open(2);
            Check.Eq(false, room.Pause(), "host cannot pause a group");
            Check.Eq(7249, room.Tick(null).Remaining);
        }

        private static void AbandoningClearsTheHeldPersonAndRejectsLateInput()
        {
            var room = new LocalSession(new Deck(Shifts, 171));
            room.Open();
            var sim = room.Simulation;
            long id = sim.Current.RoundId;
            for (int i = 1; i <= 11; ++i)
                room.Tick(new[] { new PlayerIntent(id, 0, i) { Forward = 1 } });
            var old = new PlayerIntent(id, 0, 12) { GrabPressed = true, GrabHeld = true, Forward = 1 };
            Check.Eq("A", room.Tick(new[] { old }).Holders[0]);
            room.Pause();
            Check.Eq(true, room.ReturnToLobby());
            AssertClosed(room);
            room.Open();
            Check.Eq(true, id < room.Simulation.Current.RoundId);
            Check.Eq(0, room.Tick(new[] { old }).Holders.Count);
            Route.Near(14, room.Simulation.Player(0).Position.Y);
            Check.Eq(0, room.Simulation.Current.Points);
            Check.Eq(0, room.Simulation.Cart.RecoveryCooldown);
            Check.Eq(0, room.Simulation.Current.Returns.Count);
            Check.Eq(0, room.Simulation.Effects.RemainingTicks);
        }

        internal static LocalSession CompleteByHand()
        {
            var room = new LocalSession(new Deck(Shifts, 171));
            room.Open();
            var r = new Route(room);
            r.FirstPickup();
            r.Face(0);
            r.Walk(12, 8);
            r.Step(210);
            Check.Eq(true, r.State.Returns.ContainsKey("A"));
            for (int i = 1; i <= 3; ++i)
            {
                r.Walk(12, 4);
                if (i == 2) { r.Walk(21.3,4); r.Walk(21.3,10); }
                else r.Walk(i == 1 ? 5.5 : 19.2, 4);
                var rider = r.Sim.Passenger(i);
                Check.Eq(rider.Id, r.Grab(rider.Position).Holders[0]);
                if (i == 2)
                {
                    r.Walk(20.3, 10.3);
                    r.Face(Math.PI);
                    r.Walk(20, 4);
                    r.Face(Math.PI / 2);
                }
                r.Walk(12, 4);
                r.Face(0);
                r.Walk(12, 3.57);
                for (int t = 0; t < 130 && !r.State.Delivered.Contains(rider.Id); ++t) r.Step();
                Check.Eq(true, r.State.Stamped.Contains(rider.Id), "no stamp at the lift");
                r.Release();
            }
            r.Step(50, use: true);
            Check.Eq(RoundEnd.ClockOut, r.State.Reason);
            return room;
        }

        private static void RealReturnsAreReportedOnceAfterAFullRun()
        {
            var room = CompleteByHand();
            var result = room.Summary;
            Check.Eq("收到后跑回工位", result.Story);
            Check.Eq(1, result.Returns);
            Check.Eq(0, result.Drops);
            Check.Eq(3, result.Delivered);
            Check.Eq(4, result.Total);
            Check.Eq(3, result.Need);
            Check.Eq(300, result.Points);
            Check.Eq(true, result.Recordable);
            Check.Eq(true, result.Passed);
            Check.Eq(room.Simulation.Current.Tick, result.Ticks);
            room.Tick(null);
            Check.Eq(result, room.Summary);
            Console.WriteLine("Delivered 3/4 with real controls in {0} ticks, one actual return", result.Ticks);
        }

        private static void ASlowViewerNeverStartsAnAlertOnTheResultSlip()
        {
            foreach (var key in new[] { "M1", "T2", "W1" })
            {
                var route = new Route(key);
                route.FirstPickup();
                route.Step(route.State.Remaining - 24);
                route.Face(0);
                route.Step(22, forward: 1);
                Check.Eq(IncidentPhase.Warning, route.State.Incident.Phase);
                Check.Eq(1, route.State.Remaining);
                var before = route.Sim.Effects;
                var reader = new CueReader(42);
                var alerts = new List<CuePulse>();
                route.Step();
                Check.Eq(RoundEnd.Timeout, route.State.Reason);
                reader.Read(route.Sim.Effects, alerts.Add);
                reader.Read(before, alerts.Add);
                Check.Eq(0, alerts.FindAll(c => (c.Flags & (Cue.Recall | Cue.Train | Cue.Wax)) != 0).Count,
                    key + " warning started after time ran out");
                int stops = 0;
                var live = new CueReader(42);
                live.Read(before, alerts.Add, () => ++stops);
                Check.Eq(0, stops, "do not stop an active warning");
                Check.Eq(true, (alerts[alerts.Count - 1].Flags & (Cue.Recall | Cue.Train | Cue.Wax)) != 0);
                live.Read(route.Sim.Effects, alerts.Add, () => ++stops);
                live.Read(route.Sim.Effects, alerts.Add, () => ++stops);
                Check.Eq(1, stops, key + " cut ongoing warning once");
            }
        }

        private static void AStampOnTheDeadlineStillPlays()
        {
            var r = new Route();
            r.FirstPickup();
            r.Face(0);
            r.Walk(12, 4.9);
            r.Step(70);
            int before = r.State.Tick;
            r.Walk(12, 3.57);
            for (int i = 0; i < 100 && r.State.Stamped.Count == 0; ++i) r.Step();
            Check.Eq(1, r.State.Stamped.Count);
            int travel = r.State.Tick - before;
            // Repeat the same last stretch just before timeout. The hang time
            // at the stop line changes, while hand input and motion do not.
            r = new Route();
            r.FirstPickup();
            r.Face(0);
            r.Walk(12, 4.9);
            r.Step(r.State.Remaining - travel);
            r.Walk(12, 3.57);
            r.Step(r.State.Remaining);
            Check.Eq(RoundEnd.Timeout, r.State.Reason);
            Check.Eq("A", r.State.Stamped[0]);
            var heard = new List<CuePulse>();
            var reader = new CueReader(42);
            reader.Read(r.Sim.Effects, heard.Add);
            reader.Read(r.Sim.Effects, heard.Add);
            Check.Eq(1, heard.Count);
            Check.Eq(Cue.Delivered, heard[0].Flags);
        }
    }
}
