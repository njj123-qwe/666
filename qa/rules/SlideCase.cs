using System;

namespace OffDuty.Rules.Tests
{
    internal static class SlideCase
    {
        public static void Run()
        {
            ARealReleaseAtTheDeskStartsTheOnlyIncident();
            OnlyTheCurrentHolderOnTheSameFloorCanSlide();
            EitherInputOrderLeavesBothSeatsEmptyOnSlide();
            AStationaryPassengerCannotBeStolenOrLaunchedMidStamp();
            TheFiftiethStampBeatsThePhoneAndTheSlide();
            ThePhoneDeadlineOnlyAllowsAMutedSlide();
            ARejectedSlideDoesNotSwallowTheMuteButton();
            ADisconnectedSenderCannotLaunch();
            OnlyActualHandMotionCanCrossTheTwoMetreLine();
        }

        private static Round Open()
        {
            var floors = new[] {
                new TowerFloor(3, 0, 0, ToyKind.Fan, 1),
                new TowerFloor(8, 0, 0, ToyKind.Sofa, 0),
                new TowerFloor(12, 1, 0, ToyKind.Belt, 1),
                new TowerFloor(38, 0, 0, ToyKind.Sofa, 0)
            };
            var places = new[] { new TowerPlace(0, 0), new TowerPlace(1, 3),
                new TowerPlace(2, 1), new TowerPlace(3, 5), new TowerPlace(0, 2) };
            var shift = TowerTicket.Create(Roster.TowerRevision, 2, "K", "M", "ABCD",
                new TowerPlan(floors, places));
            return new Round(shift, 404, new[] {
                new SpawnPoint(10, 12), new SpawnPoint(-6, 6, 1), new SpawnPoint(-3, 8.25, 2),
                new SpawnPoint(7, 25.5, 3), new SpawnPoint(28, 13.5)
            });
        }

        private static Frame Next(Round round, params RoundInput[] inputs)
        {
            var frame = new Frame(404, round.Current.Tick + 1) { PlayerFloors = new[] { 0, 0 } };
            frame.Passengers.Add(new PassengerSample("A", 10, 12, 0));
            frame.Inputs.AddRange(inputs);
            return frame;
        }

        private static Frame At(Round round, double y, double speed = 0, bool external = false)
        {
            var frame = Next(round);
            frame.Passengers[0] = new PassengerSample("A", 12, y, speed, external);
            return frame;
        }

        private static RoundInput Slide(int slot = 0, string target = "A")
        {
            return new RoundInput(slot, HandAction.Slide, target);
        }

        private static void ARealReleaseAtTheDeskStartsTheOnlyIncident()
        {
            var round = Open();
            var grab = new RoundInput(0, HandAction.Grab, "A");
            Check.Eq("A", round.Step(Next(round, grab)).Holders[0]);
            var release = Next(round, Slide());
            var now = round.Step(release);
            Check.Eq(0, now.Holders.Count, "a held passenger must leave the hand on slide");
            Check.Eq("A", round.Slid(0));
            Check.Eq("A", now.Incident.Target);
            Check.Eq(200, now.Incident.WarningRemaining);
            Check.Eq(0, now.Points);
            Check.Eq(now, round.Step(release), "stale frame");
            Check.Eq(null, round.Slid(0), "a replay has no new impulse");
            Check.Eq(199, round.Step(Next(round, Slide())).Incident.WarningRemaining);
            Check.Eq(null, round.Slid(0));
        }

        private static void OnlyTheCurrentHolderOnTheSameFloorCanSlide()
        {
            var round = Open();
            round.Step(Next(round, Slide()));
            Check.Eq(null, round.Slid(0));
            round.Step(Next(round, new RoundInput(0, HandAction.Grab, "A"),
                new RoundInput(1, HandAction.Grab, "cart")));
            round.Step(Next(round, Slide(0, "N1"), Slide(1)));
            round.Step(Next(round, Slide(1, "cart")));
            Check.Eq("A", round.Current.Holders[0]);
            Check.Eq("cart", round.Current.Holders[1]);
            Check.Eq(null, round.Slid(1));
            var wrongFloor = Next(round, Slide());
            wrongFloor.PlayerFloors[0] = 1;
            round.Step(wrongFloor);
            Check.Eq("A", round.Current.Holders[0]);
            var badSample = Next(round, Slide());
            badSample.Passengers[0] = new PassengerSample("A", 10, 12, 0, floor: 2);
            round.Step(badSample);
            Check.Eq("A", round.Current.Holders[0]);
            Check.Eq(IncidentPhase.Idle, round.Current.Incident.Phase);
        }

        private static void EitherInputOrderLeavesBothSeatsEmptyOnSlide()
        {
            foreach (bool reversed in new[] { false, true })
            {
                var round = Open();
                round.Step(Next(round, new RoundInput(0, HandAction.Grab, "A")));
                var inputs = new[] { new RoundInput(0, HandAction.Release), Slide(),
                    new RoundInput(0, HandAction.Seat, "A", 0), new RoundInput(1, HandAction.Grab, "A") };
                if (reversed) Array.Reverse(inputs);
                var now = round.Step(Next(round, inputs));
                Check.Eq(0, now.Holders.Count);
                Check.Eq(null, now.Seats[0]);
                Check.Eq(null, now.Seats[1]);
                Check.Eq("A", round.Slid(0));
                Check.Eq(null, round.Slid(1));
            }
        }

        private static void AStationaryPassengerCannotBeStolenOrLaunchedMidStamp()
        {
            foreach (bool alreadyHeld in new[] { false, true })
            {
                var round = Open();
                if (alreadyHeld) round.Step(Next(round, new RoundInput(0, HandAction.Grab, "A")));
                for (int step = 1; step <= 50; ++step)
                {
                    var frame = At(round, 2.4, .64, true);
                    frame.Inputs.Add(Slide());
                    frame.Inputs.Add(new RoundInput(1, HandAction.Grab, "A"));
                    var state = round.Step(frame);
                    Check.Eq(null, round.Slid(0));
                    Check.Eq(step, state.Progress["A"]);
                    Check.Eq(alreadyHeld && step < 50 ? 1 : 0, state.Holders.Count);
                    Check.Eq(step == 50 ? 100 : 0, state.Points);
                    Check.Eq(IncidentPhase.Idle, state.Incident.Phase);
                }
            }
        }

        private static Round Call()
        {
            var round = Open();
            round.Step(Next(round, new RoundInput(0, HandAction.Grab, "A")));
            var start = round.Step(At(round, 12));
            Check.Eq(200, start.Incident.WarningRemaining);
            return round;
        }

        private static void TheFiftiethStampBeatsThePhoneAndTheSlide()
        {
            var round = Call();
            int stamps = 0, returnsOnStamped = 0;
            for (int elapsed = 1; elapsed <= 210; ++elapsed)
            {
                var frame = At(round, elapsed <= 150 ? 12 : 2);
                if (elapsed >= 151) frame.Inputs.Add(Slide());
                var state = round.Step(frame);
                stamps += state.Stamped.Count;
                if (state.Delivered.Contains("A") && state.Returns.ContainsKey("A")) ++returnsOnStamped;
                if (elapsed < 200) Check.Eq(0, state.Points);
                if (elapsed == 200)
                {
                    Check.Eq("A", state.Stamped[0]);
                    Check.Eq(Effect.Cancelled, state.Incident.Effect);
                }
                Check.Eq(null, round.Slid(0));
            }
            Check.Eq(1, stamps);
            Check.Eq(0, returnsOnStamped);
            Check.Eq(100, round.Current.Points);
            Console.WriteLine("phone elapsed=200 stamps={0} returnsOnStamped={1}", stamps, returnsOnStamped);
        }

        private static void ThePhoneDeadlineOnlyAllowsAMutedSlide()
        {
            foreach (bool mute in new[] { false, true })
            {
                var round = Call();
                for (int i = 0; i < 199; ++i) round.Step(At(round, 12));
                var frame = At(round, 12);
                var slide = Slide();
                slide.UseHeld = mute;
                slide.InteractWith = "A";
                frame.Inputs.Add(slide);
                var result = round.Step(frame);
                Check.Eq(mute ? Effect.Cancelled : Effect.Return, result.Incident.Effect);
                Check.Eq(mute ? "A" : null, round.Slid(0));
                Check.Eq(!mute, result.Returns.ContainsKey("A"));
                Check.Eq(0, result.Holders.Count);
                if (mute) continue;
                round.Step(Next(round, Slide(), new RoundInput(1, HandAction.Grab, "A")));
                Check.Eq(0, round.Current.Holders.Count);
                Check.Eq(null, round.Slid(0));
            }
        }

        private static void ADisconnectedSenderCannotLaunch()
        {
            foreach (int slot in new[] { 0, 1 })
            {
                var round = Open();
                round.Step(Next(round, new RoundInput(slot, HandAction.Grab, "A")));
                var frame = Next(round, Slide(slot));
                frame.Disconnected.Add(slot);
                var state = round.Step(frame);
                Check.Eq(0, state.Holders.Count);
                Check.Eq(null, round.Slid(slot));
                Check.Eq(IncidentPhase.Idle, state.Incident.Phase);
            }
        }

        private static void ARejectedSlideDoesNotSwallowTheMuteButton()
        {
            var round = Call();
            for (int i = 0; i < 199; ++i) round.Step(At(round, 12));
            var frame = At(round, 12);
            var staleTarget = Slide(0, "N1");
            staleTarget.UseHeld = true;
            staleTarget.InteractWith = "A";
            frame.Inputs.Add(staleTarget);
            var state = round.Step(frame);
            Check.Eq(Effect.Cancelled, state.Incident.Effect, "the local E press is still valid");
            Check.Eq("A", state.Holders[0]);
            Check.Eq(null, round.Slid(0));
        }

        private static void OnlyActualHandMotionCanCrossTheTwoMetreLine()
        {
            var round = Open();
            round.Step(At(round, 9, 3, true));
            var grab = At(round, 9);
            grab.Inputs.Add(new RoundInput(0, HandAction.Grab, "A"));
            round.Step(grab);
            Check.Eq(IncidentPhase.Idle, round.Step(At(round, 9)).Incident.Phase);
            Check.Eq("A", round.Step(At(round, 8.93, 3.5)).Incident.Target);
            round = Open();
            round.Step(Next(round, new RoundInput(0, HandAction.Grab, "A")));
            var almost = Next(round);
            almost.Passengers[0] = new PassengerSample("A", 11.99, 12, 2);
            Check.Eq(IncidentPhase.Idle, round.Step(almost).Incident.Phase);
            Check.Eq("A", round.Step(At(round, 12, 2)).Incident.Target);
        }
    }
}
