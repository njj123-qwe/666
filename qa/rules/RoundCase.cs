using System;
using System.Collections.Generic;
using System.IO;

namespace OffDuty.Rules.Tests
{
    internal static class RoundCase
    {
        private static readonly Roster Shifts = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));

        public static void Run()
        {
            ExactlyFiftyConsecutiveSlowReadingsStampOnce();
            SpeedBoundaryOutsideOrMissingReadingRestartsProgress();
            DuplicatePassengersCannotAccelerateDelivery();
            OnlyTheNextStepOfThisRoundIsAccepted();
            OnlyOneOperationPerSlotAndOnlyOneOwnerPerTarget();
            HandoffNeedsFifteenSlowStepsAndNoExitLock();
            ParkingIndicatorMatchesHandoffOnBothSidesOfTheSpeedLimit();
            UncertainReadingsBreakTheStreakButKeepTheExitLock();
            TwoPairsOnOneCartScoreExactlyFiveHundredSixty();
            SideBySideOnFootDoesNotEarnTheCartBonus();
            LastTickDeliveryWinsBeforeTimeout();
            SoloClockOutTakesFiftyUnbrokenSteps();
            OnlyTheHostCanProposeAndOnlyPeersCanCancel();
            ProposalCanBeCancelledAtTheDeadlineAndCoolsDown();
            TimeoutAndAllHomeBeatAProposal();
            LeavingReleasesHandsAndAddsOnlyTheDifferenceInLimits();
            HostDepartureStopsBeforeAnotherStamp();
            LowerSlotWinsBetweenDragAndSeatingEvenOnRelease();
            OnlyPlayerMovementCountsAndDistanceIsFromSpawn();
            ReleasingAfterACollisionIsNotADrag();
            CollisionThenStandingStillNeedsANewDragToTrigger();
            SeatingAfterACollisionStillTriggers();
            UncertainCollisionKeepsItsSourceUntilTheNextReliablePosition();
            ReturnedCallerIsOptionalAndDoesNotLosePoints();
            ReturnResetsProgressAndAllowsInterruptionAfterTwoSeconds();
            ReachingHomeEndsTheWalkButNotTheLock();
            ReturnStopsAfterSixSecondsEvenWithoutReadings();
            PracticeUsesTheSameExitWithoutAnIncidentOrRecord();
            MutingAtTheDeadlineNeedsAReleaseBeforeClockOut();
            WrongOrDisconnectedInteractorsCannotSilenceThePhone();
            APeerCanCancelChairsButNotWax();
            ActiveHazardsClearOnSettlement();
            StampBeatsReturnAndSlipOnTheLastWarningStep();
            ReturnPrecedesSlipAndResetsTheRemainingRidersRisk();
            LastSecondStoryNeedsARealUnmutedCall();
            SavingBeatsStoppingChairsAndGraceStillWarns();
            NewRoundStartsCleanWithoutResettingTheBag();
            HostDepartureNeverReplaysThePreviousCue();
            ACallerAlreadyAtHomeDoesNotWalkAnotherStep();
            DuplicateControlsAreIndependentOfArrivalOrder();
            ANewSeatCannotBeClaimedTwiceInOneStep();
            SnapshotCollectionsAreReadOnlyAndIndependentOfInputs();
            EveryMinimumRosterCanClockOutWithoutACartOrIncident();
            OnlyTheFinishedRecordCategoryMatchesAcrossTwoDraws();
            SoloAfterDisconnectClocksOutWithoutVote();
        }

        private static void OnlyTheFinishedRecordCategoryMatchesAcrossTwoDraws()
        {
            var source = new Deck(Shifts, 171).Draw(1);
            var round = new Round(source, 19);
            Check.Eq(false, round.Current.Matches(source), "no identity disclosed while playing");
            var end = Wait(round, 50, AtLift("A"), AtLift("B"), AtLift("C"), AtLift("D"));
            Check.Eq(true, end.Recordable);
            var again = Shifts.Create("M1", "K", 1);
            Check.Eq(false, source.Ticket == again.Ticket);
            Check.Eq(true, end.Matches(again), "ticket and seed are not part of a best run");
            Check.Eq(false, end.Matches(null));
            Check.Eq(false, end.Matches(Shifts.Create("T1", "K", 1)), "same people, different event");
            Check.Eq(false, end.Matches(Shifts.Create("M1", "P", 1)), "different brake");
            Check.Eq(false, end.Matches(Shifts.Create("M1", "K", 2)), "different opening population");
            var other = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"), "0.2-update");
            Check.Eq(false, end.Matches(other.Create("M1", "K", 1)), "different rules");
        }

        private static Round Open(string key = "M1", string gear = "K", int players = 1, long id = 11)
        {
            return new Round(Shifts.Create(key, gear, players), id);
        }

        private static Frame Next(Round round)
        {
            return new Frame(round.Current.RoundId, round.Current.Tick + 1);
        }

        private static PassengerSample AtLift(string id, double speed = 0.64)
        {
            return new PassengerSample(id, 12, 2.4, speed);
        }

        private static Snapshot Wait(Round round, int ticks, params PassengerSample[] passengers)
        {
            for (int i = 0; i < ticks; ++i)
            {
                var frame = Next(round);
                frame.Passengers.AddRange(passengers);
                round.Step(frame);
            }
            return round.Current;
        }

        private static void ParkingIndicatorMatchesHandoffOnBothSidesOfTheSpeedLimit()
        {
            var round = Open();
            Check.Eq(false, round.Current.CanUnload);
            Check.Eq(false, Wait(round, 14).CanUnload);
            Check.Eq(true, Wait(round, 1).CanUnload);
            var reversing = Next(round);
            reversing.CartSpeed = -.65;
            Check.Eq(false, round.Step(reversing).CanUnload);
            for (int tick = 1; tick <= 15; ++tick)
            {
                var creeping = Next(round);
                creeping.CartSpeed = .649;
                Check.Eq(tick == 15, round.Step(creeping).CanUnload);
            }
        }

        private static void ExactlyFiftyConsecutiveSlowReadingsStampOnce()
        {
            var round = Open();
            Check.Eq(0, round.Current.Tick);
            Check.Eq(9000, round.Current.Remaining);
            var near = Wait(round, 49, AtLift("A"));
            Check.Eq(49, near.Progress["A"]);
            Check.Eq(0, near.Delivered.Count);
            var stamp = Wait(round, 1, AtLift("A"));
            Check.Eq("A", stamp.Stamped[0]);
            Check.Eq(100, stamp.Points);
            var later = Wait(round, 50, AtLift("A"), AtLift("Z"));
            Check.Eq(0, later.Stamped.Count);
            Check.Eq(100, later.Points);
            Check.Eq("A", later.Delivered[0]);
            Check.Eq(49, near.Progress["A"], "older HUD state must remain unchanged");
            Check.Eq(0, near.Delivered.Count);
        }

        private static void SpeedBoundaryOutsideOrMissingReadingRestartsProgress()
        {
            var round = Open();
            var edge = new PassengerSample("C", 10.95, 0.25, 0);
            var far = new PassengerSample("C", 13.05, 3.3, 0);
            foreach (var bad in new[] {
                AtLift("C", 0.65), AtLift("C", -0.65), AtLift("C", double.NaN),
                new PassengerSample("C", 10.949, 2.4, 0), new PassengerSample("C", 13.051, 2.4, 0),
                new PassengerSample("C", 12, 0.249, 0), new PassengerSample("C", 12, 3.301, 0) })
            {
                Check.Eq(49, Wait(round, 49, edge).Progress["C"]);
                Check.Eq(0, Wait(round, 1, bad).Progress["C"]);
            }
            Check.Eq(49, Wait(round, 49, far).Progress["C"]);
            Check.Eq(0, Wait(round, 1).Progress["C"]);
            Check.Eq(100, Wait(round, 50, far).Points);
        }

        private static void DuplicatePassengersCannotAccelerateDelivery()
        {
            var round = Open();
            Wait(round, 25, AtLift("B"), AtLift("B"), AtLift("cart"), AtLift(null));
            Check.Eq(0, round.Current.Points);
            Check.Eq(4, round.Current.Progress.Count);
        }

        private static void OnlyTheNextStepOfThisRoundIsAccepted()
        {
            var round = Open(id: 4000000000L);
            var first = Next(round);
            first.Passengers.Add(AtLift("B"));
            var accepted = round.Step(first);
            Check.Eq(8999, accepted.Remaining);
            Check.Eq(accepted, round.Step(first));
            Check.Eq(accepted, round.Step(new Frame(3999999999L, 2)));
            Check.Eq(accepted, round.Step(new Frame(4000000000L, 3)));
            Check.Eq(2, Wait(round, 1, AtLift("B")).Progress["B"]);
        }

        private static RoundInput Grab(int slot, string id)
        {
            return new RoundInput(slot, HandAction.Grab, id);
        }

        private static RoundInput Seat(int slot, int seat)
        {
            return new RoundInput(slot, HandAction.Seat, seat: seat);
        }

        private static Snapshot Act(Round round, params RoundInput[] inputs)
        {
            var frame = Next(round);
            frame.Inputs.AddRange(inputs);
            return round.Step(frame);
        }

        private static void Board(Round round, string id, int seat)
        {
            Act(round, Grab(0, id));
            Check.Eq(id, Act(round, Seat(0, seat)).Seats[seat]);
        }

        private static void OnlyOneOperationPerSlotAndOnlyOneOwnerPerTarget()
        {
            var round = Open(players: 2);
            var hands = Act(round, Grab(2, "B"), Grab(1, "A"), Grab(0, "C"), Grab(0, "A"));
            Check.Eq(1, hands.Holders.Count);
            Check.Eq("A", hands.Holders[0]);
            var second = Act(round, Seat(0, 0), Grab(0, "D"), Grab(1, "cart"));
            Check.Eq("A", second.Seats[0]);
            Check.Eq("cart", second.Holders[1]);
            Check.Eq(false, second.Holders.ContainsKey(0));
            Check.Eq("A", hands.Holders[0]);
            Check.Eq(null, hands.Seats[0]);
            Check.Eq(false, Act(round, Grab(0, "A")).Holders.ContainsKey(0));
            Check.Eq(false, Act(round, Grab(0, "cart")).Holders.ContainsKey(0));
        }

        private static void HandoffNeedsFifteenSlowStepsAndNoExitLock()
        {
            var round = Open(players: 2);
            Board(round, "N1", 1);
            var moving = Next(round);
            moving.CartSpeed = -0.65;
            round.Step(moving);
            Wait(round, 13);
            var take = new RoundInput(1, HandAction.Take, "N1", 1);
            Check.Eq("N1", Act(round, take).Seats[1]);
            var parked = Next(round);
            parked.Passengers.Add(AtLift("N1"));
            parked.Inputs.Add(take);
            var locked = round.Step(parked);
            Check.Eq("N1", locked.Seats[1]);
            Check.Eq(1, locked.Progress["N1"]);
            var outOfLift = Next(round);
            outOfLift.Passengers.Add(AtLift("N1", 0.65));
            outOfLift.Inputs.Add(take);
            var taken = round.Step(outOfLift);
            Check.Eq(null, taken.Seats[1]);
            Check.Eq("N1", taken.Holders[1]);
            Check.Eq(0, taken.Progress["N1"]);
        }

        private static void UncertainReadingsBreakTheStreakButKeepTheExitLock()
        {
            var inside = AtLift("A");
            var outside = new PassengerSample("A", 12, 3.31, 0);
            var take = new RoundInput(1, HandAction.Take, "A", 0);
            foreach (var uncertain in new[] {
                new[] { inside, inside }, new PassengerSample[0],
                new[] { inside, outside }, new[] { outside, inside },
                new[] { AtLift("A", double.NaN) }, new[] { AtLift("A", double.NegativeInfinity) },
                new[] { new PassengerSample("A", double.PositiveInfinity, 2, 0) },
                new[] { new PassengerSample("A", 12, double.NaN, 0) } })
            foreach (var clear in new[] { outside, AtLift("A", 0.65) })
            {
                var round = Open("T1", players: 2);
                Board(round, "A", 0);
                Check.Eq(19, Wait(round, 19, inside).Progress["A"]);
                for (int step = 0; step < 3; ++step)
                {
                    var bad = Next(round);
                    bad.Passengers.AddRange(uncertain);
                    bad.Inputs.Add(take);
                    var locked = round.Step(bad);
                    Check.Eq("A", locked.Seats[0], "uncertain step " + step);
                    Check.Eq(0, locked.Holders.Count);
                    Check.Eq(0, locked.Progress["A"]);
                }
                var valid = Next(round);
                valid.Passengers.Add(clear);
                valid.Inputs.Add(take);
                var unlocked = round.Step(valid);
                Check.Eq(null, unlocked.Seats[0]);
                Check.Eq("A", unlocked.Holders[1]);
            }
        }

        private static void TwoPairsOnOneCartScoreExactlyFiveHundredSixty()
        {
            var round = Open();
            Board(round, "C", 0);
            Board(round, "D", 1);
            var before = Wait(round, 49, AtLift("C"), AtLift("D"));
            var duplicate = new Frame(11, before.Tick);
            duplicate.Passengers.Add(AtLift("C"));
            Check.Eq(before, round.Step(duplicate));
            Check.Eq(before, round.Step(new Frame(10, before.Tick + 1)));
            var first = Wait(round, 1, AtLift("C"), AtLift("D"));
            Check.Eq(230, first.Points);
            Check.Eq(2, first.Stamped.Count);
            Check.Eq(null, first.Seats[1]);
            Check.Eq(0, Act(round, Grab(0, "C")).Holders.Count);
            Board(round, "B", 1);
            Board(round, "A", 0);
            var finish = Wait(round, 50, AtLift("B"), AtLift("A"));
            Check.Eq(560, finish.Points);
            Check.Eq(true, finish.Passed);
            Check.Eq(true, finish.Finished);
            Check.Eq(RoundEnd.AllHome, finish.Reason);
            Check.Eq(true, finish.Recordable);
            Check.Eq(finish, Act(round, Grab(0, "cart")));
            Check.Eq(2, first.Delivered.Count);
            Check.Eq("C", before.Seats[0]);
        }

        private static void SideBySideOnFootDoesNotEarnTheCartBonus()
        {
            var round = Open();
            Act(round, Grab(0, "A"));
            var pair = Wait(round, 50, AtLift("B"), AtLift("A"));
            Check.Eq(200, pair.Points);
            Check.Eq(0, pair.Holders.Count);
            Check.Eq(false, pair.Recordable);
        }

        private static void LastTickDeliveryWinsBeforeTimeout()
        {
            var round = Open();
            Wait(round, 8950);
            Wait(round, 49, AtLift("A"), AtLift("B"), AtLift("C"));
            Check.Eq(1, round.Current.Remaining);
            var finish = Wait(round, 1, AtLift("A"), AtLift("B"), AtLift("C"));
            Check.Eq(0, finish.Remaining);
            Check.Eq(RoundEnd.Timeout, finish.Reason);
            Check.Eq(true, finish.Passed);
            Check.Eq(300, finish.Points);
            Check.Eq(true, finish.Recordable);

            var missed = Open();
            Wait(missed, 8951);
            var loss = Wait(missed, 49, AtLift("A"), AtLift("B"), AtLift("C"));
            Check.Eq(false, loss.Passed);
            Check.Eq(false, loss.Recordable);
            Check.Eq(RoundEnd.Timeout, loss.Reason);
            Check.Eq(loss, Wait(missed, 1, AtLift("A"), AtLift("B"), AtLift("C")));

            var perfect = Open();
            Wait(perfect, 8950);
            var all = Wait(perfect, 50, AtLift("A"), AtLift("B"), AtLift("C"), AtLift("D"));
            Check.Eq(RoundEnd.AllHome, all.Reason);
            Check.Eq(500, all.Points);
        }

        private static RoundInput Panel(int slot = 0)
        {
            return new RoundInput(slot) { UseHeld = true, AtPanel = true };
        }

        private static Snapshot Hold(Round round, int ticks, int slot = 0)
        {
            for (int i = 0; i < ticks; ++i) Act(round, Panel(slot));
            return round.Current;
        }

        private static Round AtQuota(int players)
        {
            var round = Open(players: players);
            if (players == 1) Wait(round, 50, AtLift("A"), AtLift("B"), AtLift("C"));
            else Wait(round, 50, AtLift("A"), AtLift("B"), AtLift("C"), AtLift("D"));
            Check.Eq(true, round.Current.Passed);
            Check.Eq(false, round.Current.Finished);
            return round;
        }

        private static void SoloClockOutTakesFiftyUnbrokenSteps()
        {
            Check.Eq(0, Hold(Open(), 50).HoldTicks);
            var round = AtQuota(1);
            Check.Eq(49, Hold(round, 49).HoldTicks);
            Check.Eq(0, Act(round, new RoundInput(0) { UseHeld = true }).HoldTicks);
            Check.Eq(false, Hold(round, 49).Finished);
            var end = Act(round, Panel());
            Check.Eq(RoundEnd.ClockOut, end.Reason);
            Check.Eq(true, end.Recordable);
            Check.Eq(300, end.Points);
        }

        private static void OnlyTheHostCanProposeAndOnlyPeersCanCancel()
        {
            var round = AtQuota(2);
            Check.Eq(0, Hold(round, 50, 1).VoteRemaining);
            Check.Eq(150, Hold(round, 50).VoteRemaining);
            Check.Eq(149, Act(round, new RoundInput(0) { Cancel = true }).VoteRemaining);
            Check.Eq(1, Wait(round, 148).VoteRemaining);
            Check.Eq(RoundEnd.ClockOut, Wait(round, 1).Reason);
        }

        private static void ProposalCanBeCancelledAtTheDeadlineAndCoolsDown()
        {
            var round = AtQuota(2);
            Hold(round, 50);
            Wait(round, 149);
            var cancelled = Act(round, new RoundInput(1) { Cancel = true });
            Check.Eq(false, cancelled.Finished);
            Check.Eq(0, cancelled.VoteRemaining);
            Check.Eq(250, cancelled.CooldownRemaining);
            Check.Eq(1, Hold(round, 249).CooldownRemaining);
            Check.Eq(0, round.Current.HoldTicks);
            Check.Eq(49, Hold(round, 49).HoldTicks);
            Check.Eq(150, Hold(round, 1).VoteRemaining);
        }

        private static void TimeoutAndAllHomeBeatAProposal()
        {
            var round = AtQuota(2);
            Hold(round, 50);
            Wait(round, 100);
            var all = Wait(round, 50, AtLift("N1"));
            Check.Eq(RoundEnd.AllHome, all.Reason);
            Check.Eq(0, all.VoteRemaining);
            var other = AtQuota(2);
            Wait(other, 7000);
            Hold(other, 50);
            Check.Eq(RoundEnd.Timeout, Wait(other, 150).Reason);
        }

        private static void LeavingReleasesHandsAndAddsOnlyTheDifferenceInLimits()
        {
            var round = Open(players: 4);
            Act(round, Grab(2, "cart"), Grab(3, "N3"));
            var frame = Next(round);
            frame.Disconnected.AddRange(new[] { 3, 3, -1, 4 });
            frame.Inputs.Add(Grab(3, "N1"));
            frame.Inputs.Add(Grab(1, "N3"));
            var three = round.Step(frame);
            Check.Eq("N3", three.Holders[1]);
            Check.Eq(false, three.Holders.ContainsKey(3));
            Check.Eq(750, three.ExtraTicks);
            Check.Eq(5998, three.Remaining);
            var next = Next(round);
            next.Disconnected.AddRange(new[] { 2, 3, 2 });
            next.Inputs.Add(Grab(0, "cart"));
            var two = round.Step(next);
            Check.Eq("cart", two.Holders[0]);
            Check.Eq(2, two.Connected.Count);
            Check.Eq(3, three.Connected.Count);
            Check.Eq(2000, two.ExtraTicks);
            Check.Eq(7247, two.Remaining);
            Check.Eq(6, two.Need);
            Check.Eq(7, two.Total);
            Check.Eq(false, Act(round, Grab(2, "N2")).Holders.ContainsKey(2));
            var enough = Wait(round, 50, AtLift("A"), AtLift("B"), AtLift("C"),
                AtLift("N1"), AtLift("N2"), AtLift("N3"));
            Check.Eq(true, enough.Passed);
            Check.Eq(600, enough.Points);
            var last = Next(round);
            last.Disconnected.AddRange(new[] { 1, 2, 3 });
            Check.Eq(3750, round.Step(last).ExtraTicks);
            var end = Wait(round, 50, AtLift("D"));
            Check.Eq(800, end.Points);
            Check.Eq(false, end.Recordable);
        }

        private static void HostDepartureStopsBeforeAnotherStamp()
        {
            var round = AtQuota(2);
            Act(round, Grab(0, "cart"), Grab(1, "N1"));
            Wait(round, 49, AtLift("N1"));
            var frame = Next(round);
            frame.Disconnected.Add(0);
            frame.Passengers.Add(AtLift("N1"));
            var end = round.Step(frame);
            Check.Eq(RoundEnd.HostLeft, end.Reason);
            Check.Eq(400, end.Points);
            Check.Eq(0, end.Holders.Count);
            Check.Eq(false, end.Recordable);
            Check.Eq(end, Wait(round, 1));
        }

        private static void LowerSlotWinsBetweenDragAndSeatingEvenOnRelease()
        {
            var round = Open(players: 2);
            Act(round, Grab(1, "A"), Grab(0, "D"));
            var frame = Next(round);
            frame.Inputs.Add(Seat(1, 0));
            frame.Inputs.Add(new RoundInput(0, HandAction.Release));
            frame.Passengers.Add(new PassengerSample("A", 10, 12, 0));
            frame.Passengers.Add(new PassengerSample("D", 18.7, 3.8, 2));
            var start = round.Step(frame);
            Check.Eq("D", start.Incident.Target);
            Check.Eq(200, start.Incident.WarningRemaining);
            Check.Eq("A", start.Seats[0]);
            Check.Eq(0, start.Holders.Count);
            Check.Eq(199, Wait(round, 1).Incident.WarningRemaining);
            Check.Eq(200, start.Incident.WarningRemaining);

            var other = Open("T2", "P", 2);
            Act(other, Grab(0, "C"), Grab(1, "A"));
            var tie = Next(other);
            tie.Passengers.Add(new PassengerSample("A", 8, 12, 1));
            tie.Inputs.Add(Seat(0, 0));
            var seated = other.Step(tie);
            Check.Eq("C", seated.Incident.Target);
            Check.Eq("A", seated.Holders[1]);
            Check.Eq("C", seated.Seats[0]);
        }

        private static void OnlyPlayerMovementCountsAndDistanceIsFromSpawn()
        {
            var round = Open("M2", players: 4);
            Wait(round, 5, new PassengerSample("A", 5, 12, 1));
            Act(round, Grab(3, "N3"));
            Wait(round, 1, new PassengerSample("N3", 15, 8.9, 0, externalMotion: true));
            Wait(round, 1, new PassengerSample("N3", 21.99, 8.9, 1));
            Wait(round, 1, new PassengerSample("N3", 18.01, 8.9, 1));
            Check.Eq(IncidentPhase.Idle, round.Current.Incident.Phase);
            var move = Wait(round, 1, new PassengerSample("N3", 18, 8.9, 1));
            Check.Eq("N3", move.Incident.Target);
            Check.Eq("M", move.Incident.Hazard);
            Board(round, "D", 0);
            Check.Eq("N3", round.Current.Incident.Target);
        }

        private static Round PushedAwayWhileHeld()
        {
            var round = Open();
            var grab = Next(round);
            grab.Inputs.Add(Grab(0, "A"));
            grab.Passengers.Add(new PassengerSample("A", 10, 12, 0));
            round.Step(grab);
            var pushed = Wait(round, 1, new PassengerSample("A", 7, 12, 1, externalMotion: true));
            Check.Eq(IncidentPhase.Idle, pushed.Incident.Phase);
            return round;
        }

        private static void CollisionThenStandingStillNeedsANewDragToTrigger()
        {
            var round = PushedAwayWhileHeld();
            var still = new PassengerSample("A", 7, 12, 0);
            Check.Eq(IncidentPhase.Idle, Wait(round, 1, still).Incident.Phase);
            Wait(round, 1);
            Wait(round, 1, new PassengerSample("A", double.NaN, 12, 0));
            Check.Eq(IncidentPhase.Idle, Wait(round, 2, still).Incident.Phase);
            var dragged = Wait(round, 1, new PassengerSample("A", 7, 11.9, 0.4));
            Check.Eq("A", dragged.Incident.Target);
            Check.Eq(8, dragged.Incident.StartTick);
        }

        private static void ReleasingAfterACollisionIsNotADrag()
        {
            var round = PushedAwayWhileHeld();
            var release = Next(round);
            release.Inputs.Add(new RoundInput(0, HandAction.Release));
            release.Passengers.Add(new PassengerSample("A", 7, 12, 0));
            var result = round.Step(release);
            Check.Eq(0, result.Holders.Count);
            Check.Eq(IncidentPhase.Idle, result.Incident.Phase);
            Act(round, Grab(0, "A"));
            var still = Wait(round, 1, new PassengerSample("A", 7, 12, 0));
            Check.Eq(IncidentPhase.Idle, still.Incident.Phase);
        }

        private static void SeatingAfterACollisionStillTriggers()
        {
            var round = PushedAwayWhileHeld();
            var seat = Next(round);
            seat.Inputs.Add(Seat(0, 0));
            seat.Passengers.Add(new PassengerSample("A", 7, 12, 0));
            var result = round.Step(seat);
            Check.Eq("A", result.Seats[0]);
            Check.Eq("A", result.Incident.Target);
            Check.Eq(3, result.Incident.StartTick);
        }

        private static void UncertainCollisionKeepsItsSourceUntilTheNextReliablePosition()
        {
            var collision = new PassengerSample("A", 7, 12, 1, externalMotion: true);
            foreach (var bad in new[] {
                new[] { collision, collision },
                new[] { new PassengerSample("A", 7, 12, double.NaN, externalMotion: true) } })
            {
                var round = Open();
                Act(round, Grab(0, "A"));
                Wait(round, 1, bad);
                var rest = Wait(round, 2, new PassengerSample("A", 7, 12, 0));
                Check.Eq(IncidentPhase.Idle, rest.Incident.Phase);
                var drag = Wait(round, 1, new PassengerSample("A", 6.9, 12, 1));
                Check.Eq(5, drag.Incident.StartTick);
            }
        }

        private static void ReturnedCallerIsOptionalAndDoesNotLosePoints()
        {
            var round = Open();
            Board(round, "D", 0);
            Check.Eq(2, round.Current.Incident.StartTick);
            Check.Eq(1, Wait(round, 199).Incident.WarningRemaining);
            var call = Wait(round, 1);
            Check.Eq(Effect.Return, call.Incident.Effect);
            Check.Eq(null, call.Seats[0]);
            Check.Eq(100, call.Returns["D"].LockTicks);
            foreach (string id in new[] { "A", "B", "C" })
            {
                Check.Eq(id, Act(round, Grab(0, id)).Holders[0]);
                Wait(round, 50, AtLift(id));
            }
            Check.Eq(true, round.Current.Passed);
            Check.Eq(300, round.Current.Points);
            Check.Eq(Effect.None, round.Current.Incident.Effect);
            var finish = Hold(round, 50);
            Check.Eq(RoundEnd.ClockOut, finish.Reason);
            Check.Eq("收到后跑回工位", finish.Highlights[0]);
            Check.Eq(true, finish.Recordable);
        }

        private static void ReturnResetsProgressAndAllowsInterruptionAfterTwoSeconds()
        {
            var round = Open(players: 2);
            Act(round, Grab(1, "N1"));
            Wait(round, 1, new PassengerSample("N1", 6, 10, 0));
            Wait(round, 151);
            Wait(round, 48, AtLift("N1"));
            var call = Wait(round, 1, AtLift("N1"));
            Check.Eq(Effect.Return, call.Incident.Effect);
            Check.Eq(0, call.Progress["N1"]);
            Check.Eq(0, call.Holders.Count);
            Check.Eq(0, Wait(round, 98, AtLift("N1")).Points);
            var blocked = Act(round, Grab(0, "N1"));
            Check.Eq(1, blocked.Returns["N1"].LockTicks);
            Check.Eq(0, blocked.Holders.Count);
            var caught = Act(round, Grab(0, "N1"));
            Check.Eq("N1", caught.Holders[0]);
            Check.Eq(0, caught.Returns.Count);
            Check.Eq(100, call.Returns["N1"].LockTicks);
            Check.Eq(100, Wait(round, 50, AtLift("N1")).Points);
        }

        private static void ReachingHomeEndsTheWalkButNotTheLock()
        {
            var round = Open();
            Board(round, "B", 0);
            Wait(round, 200);
            var far = Wait(round, 1, new PassengerSample("B", 4, 4.501, 0));
            Check.Eq(true, far.Returns["B"].Walking);
            var home = Wait(round, 1, new PassengerSample("B", 4, 4.5, 0));
            Check.Eq(false, home.Returns["B"].Walking);
            Check.Eq(0, Act(round, Grab(0, "B")).Holders.Count);
            Check.Eq(0, Wait(round, 97).Returns.Count);
        }

        private static void ReturnStopsAfterSixSecondsEvenWithoutReadings()
        {
            var round = Open();
            Board(round, "D", 1);
            Wait(round, 200);
            var stillWalking = Wait(round, 299);
            Check.Eq(true, stillWalking.Returns["D"].Walking);
            Check.Eq(0, stillWalking.Returns["D"].LockTicks);
            Check.Eq(0, Wait(round, 1).Returns.Count);
        }

        private static void PracticeUsesTheSameExitWithoutAnIncidentOrRecord()
        {
            var practice = new Deck(Roster.LoadOrPractice(null), 6).Draw(1);
            var round = new Round(practice, 9);
            Board(round, "D", 1);
            Wait(round, 300);
            Check.Eq(IncidentPhase.Idle, round.Current.Incident.Phase);
            Check.Eq("D", round.Current.Seats[1]);
            var end = Wait(round, 50, AtLift("A"), AtLift("B"), AtLift("C"), AtLift("D"));
            Check.Eq(true, end.Passed);
            Check.Eq(false, end.Recordable);
            Check.Eq("本班 4 人", end.Highlights[0]);
        }

        private static RoundInput Use(int slot, string target)
        {
            return new RoundInput(slot) { UseHeld = true, AtPanel = true, InteractWith = target };
        }

        private static void MutingAtTheDeadlineNeedsAReleaseBeforeClockOut()
        {
            var round = AtQuota(1);
            Board(round, "D", 1);
            Wait(round, 199);
            var silenced = Act(round, Use(0, "D"));
            Check.Eq(Effect.Cancelled, silenced.Incident.Effect);
            Check.Eq(0, silenced.HoldTicks);
            Check.Eq(0, silenced.Returns.Count);
            Check.Eq("D", silenced.Seats[1]);
            Check.Eq(0, Hold(round, 55).HoldTicks);
            Check.Eq(Effect.None, round.Current.Incident.Effect);
            Wait(round, 1);
            Check.Eq(false, Hold(round, 49).Finished);
            Check.Eq(RoundEnd.ClockOut, Hold(round, 1).Reason);
        }

        private static void WrongOrDisconnectedInteractorsCannotSilenceThePhone()
        {
            var round = Open(players: 2);
            Board(round, "A", 0);
            Wait(round, 199);
            var end = Next(round);
            end.Disconnected.Add(1);
            end.Inputs.Add(Use(1, "A"));
            end.Inputs.Add(Use(0, "B"));
            Check.Eq(Effect.Return, round.Step(end).Incident.Effect);
            var other = Open(players: 2);
            Board(other, "A", 0);
            Check.Eq(Effect.Cancelled, Act(other, Use(1, "A")).Incident.Effect);
        }

        private static void APeerCanCancelChairsButNotWax()
        {
            var chairs = Open("T2", "P", 2);
            Board(chairs, "E", 0);
            Wait(chairs, 50, AtLift("E"));
            Check.Eq(IncidentPhase.Warning, Act(chairs, Use(1, RoundInput.Train)).Incident.Phase);
            Wait(chairs, 148);
            var first = Wait(chairs, 1);
            Check.Eq(Effect.Train, first.Incident.Effect);
            Check.Eq(200, first.Incident.Elapsed);
            Check.Eq(Effect.Cancelled, Act(chairs, Use(1, RoundInput.Train)).Incident.Effect);
            Check.Eq("椅子让路", chairs.Current.Highlights[0]);
            Check.Eq(Effect.None, Wait(chairs, 1).Incident.Effect);

            var wax = Open("W1", "K", 2);
            Board(wax, "C", 0);
            Wait(wax, 50, AtLift("C"));
            Wait(wax, 149);
            Check.Eq(Effect.Wax, Act(wax, Use(1, "C")).Incident.Effect);
            Check.Eq(Effect.Wax, Wait(wax, 399).Incident.Effect);
            Check.Eq(Effect.Done, Wait(wax, 1).Incident.Effect);
            Check.Eq(Effect.None, Wait(wax, 1).Incident.Effect);
        }

        private static void ActiveHazardsClearOnSettlement()
        {
            var round = Open("T1");
            Board(round, "A", 0);
            Wait(round, 200);
            var end = Wait(round, 50, AtLift("A"), AtLift("B"), AtLift("C"), AtLift("D"));
            Check.Eq(true, end.Finished);
            Check.Eq(Effect.None, end.Incident.Effect);
            Check.Eq(IncidentPhase.Done, end.Incident.Phase);
            Check.Eq("A", end.Incident.Target);
        }

        private static Snapshot Turn(Round round, int ticks, double yaw, params PassengerSample[] passengers)
        {
            for (int i = 0; i < ticks; ++i)
            {
                var frame = Next(round);
                frame.CartSpeed = 4;
                frame.YawRadians = yaw;
                frame.Passengers.AddRange(passengers);
                round.Step(frame);
            }
            return round.Current;
        }

        private static void StampBeatsReturnAndSlipOnTheLastWarningStep()
        {
            var round = Open();
            Board(round, "D", 0);
            Wait(round, 150);
            Wait(round, 27, AtLift("D"));
            var stamped = Turn(round, 23, 2, AtLift("D"));
            Check.Eq(202, stamped.Tick);
            Check.Eq(100, stamped.Points);
            Check.Eq(1, stamped.Stamped.Count);
            Check.Eq(Effect.Cancelled, stamped.Incident.Effect);
            Check.Eq(0, stamped.Returns.Count);
            Check.Eq(null, stamped.Slip.DroppedId);
            Check.Eq("最后一刻盖章", stamped.Highlights[0]);
            Check.Eq(100, Wait(round, 50, AtLift("D")).Points);
        }

        private static void ReturnPrecedesSlipAndResetsTheRemainingRidersRisk()
        {
            var round = Open();
            Board(round, "D", 0);
            Board(round, "B", 1);
            Wait(round, 175);
            var call = Turn(round, 23, 2);
            Check.Eq(Effect.Return, call.Incident.Effect);
            Check.Eq(null, call.Slip.DroppedId);
            Check.Eq(null, call.Seats[0]);
            Check.Eq("B", call.Seats[1]);
            Check.Eq(null, Turn(round, 21, 2).Slip.DroppedId);
            Check.Eq("B", Turn(round, 1, 2).Slip.DroppedId);
            Check.Eq(null, round.Current.Seats[1]);
        }

        private static void LastSecondStoryNeedsARealUnmutedCall()
        {
            var early = Open();
            Board(early, "A", 0);
            Wait(early, 99);
            Check.Eq("本班 4 人", Wait(early, 50, AtLift("A")).Highlights[0]);
            var muted = Open();
            Board(muted, "A", 0);
            Act(muted, Use(0, "A"));
            Wait(muted, 99);
            Check.Eq("本班 4 人", Wait(muted, 50, AtLift("A")).Highlights[0]);
            var last = Open();
            Board(last, "A", 0);
            Board(last, "B", 1);
            Wait(last, 98);
            var end = Wait(last, 50, AtLift("A"), AtLift("B"), AtLift("C"), AtLift("D"));
            Check.Eq(530, end.Points);
            Check.Eq("最后一刻盖章", end.Highlights[0]);
            Check.Eq("一次送达两位", end.Highlights[1]);
        }

        private static void SavingBeatsStoppingChairsAndGraceStillWarns()
        {
            var round = Open("T2", "P");
            Board(round, "C", 0);
            Board(round, "E", 1);
            Wait(round, 165);
            Check.Eq(null, Turn(round, 32, 2).Slip.SavedId);
            var frame = Next(round);
            frame.CartSpeed = 4;
            frame.YawRadians = 2;
            frame.Inputs.Add(Use(0, RoundInput.Train));
            var saved = round.Step(frame);
            Check.Eq(202, saved.Tick);
            Check.Eq(Effect.Cancelled, saved.Incident.Effect);
            Check.Eq("C", saved.Slip.SavedId);
            Check.Eq("C", saved.Seats[0]);
            Check.Eq("小叶扶住一人", saved.Highlights[0]);
            Check.Eq("椅子让路", saved.Highlights[1]);
            Check.Eq(true, Turn(round, 1, 2).Slip.Warn);
            Check.Eq(false, Turn(round, 1, 1.25).Slip.Warn);
            Check.Eq(true, Turn(round, 73, 1.26).Slip.Warn);
            Check.Eq(null, Turn(round, 32, 2).Slip.DroppedId);
            Check.Eq("C", Turn(round, 1, 2).Slip.DroppedId);
            Check.Eq("C", saved.Seats[0]);
        }

        private static void NewRoundStartsCleanWithoutResettingTheBag()
        {
            var deck = new Deck(Shifts, 22);
            var previous = deck.Draw(1);
            var old = new Round(previous, 20);
            Board(old, "A", 0);
            Wait(old, 50, AtLift(previous.Ids[1]));
            Check.Eq(100, old.Current.Points);
            var next = deck.Draw(1);
            Check.Eq(false, previous.Hazard == next.Hazard);
            var round = new Round(next, 21);
            var first = Wait(round, 1);
            Check.Eq(0, first.Points);
            Check.Eq(8999, first.Remaining);
            Check.Eq(0, first.Delivered.Count);
            Check.Eq(0, first.Holders.Count);
            Check.Eq(null, first.Seats[0]);
            Check.Eq(0, first.Returns.Count);
            Check.Eq(IncidentPhase.Idle, first.Incident.Phase);
            Check.Eq(first, round.Step(new Frame(20, 2)));
            Check.Eq(100, old.Current.Points);
            foreach (long id in new long[] { 22, 23 })
            {
                var test = Open("T2", "P", id: id);
                Board(test, "C", 0);
                Board(test, "E", 1);
                Check.Eq("C", Turn(test, 33, 2).Slip.SavedId);
            }
        }

        private static void HostDepartureNeverReplaysThePreviousCue()
        {
            var round = Open(players: 2);
            Board(round, "N1", 1);
            Check.Eq(Effect.Return, Wait(round, 200).Incident.Effect);
            var frame = Next(round);
            frame.Disconnected.Add(0);
            var abort = round.Step(frame);
            Check.Eq(Effect.None, abort.Incident.Effect);
            Check.Eq(0, abort.Returns.Count);
        }

        private static void ACallerAlreadyAtHomeDoesNotWalkAnotherStep()
        {
            var round = Open();
            Board(round, "A", 0);
            Wait(round, 199);
            var home = Wait(round, 1, new PassengerSample("A", 10.5, 12, 0));
            Check.Eq(100, home.Returns["A"].LockTicks);
            Check.Eq(false, home.Returns["A"].Walking);
        }

        private static void DuplicateControlsAreIndependentOfArrivalOrder()
        {
            foreach (bool reversed in new[] { false, true })
            {
                var round = Open();
                Board(round, "D", 1);
                var inputs = new[] { Grab(0, "C"), Use(0, "D"), new RoundInput(0), Grab(0, "A") };
                if (reversed) Array.Reverse(inputs);
                var result = Act(round, inputs);
                Check.Eq("A", result.Holders[0]);
                Check.Eq(Effect.Cancelled, result.Incident.Effect);
                Check.Eq(true, result.MustRelease);
            }
        }

        private static void ANewSeatCannotBeClaimedTwiceInOneStep()
        {
            var round = Open(players: 2);
            Wait(round, 15);
            Act(round, Grab(0, "D"));
            var take = new RoundInput(1, HandAction.Take, "D", 0);
            var seat = Act(round, take, Seat(0, 0));
            Check.Eq("D", seat.Seats[0]);
            Check.Eq(0, seat.Holders.Count);
            var wrong = Act(round, new RoundInput(1, HandAction.Take, "B", 0));
            Check.Eq("D", wrong.Seats[0]);
            Check.Eq("D", Act(round, take).Holders[1]);
        }

        private static void RejectWrite(Action edit)
        {
            try { edit(); }
            catch (NotSupportedException) { return; }
            throw new Exception("HUD mutated a published collection");
        }

        private static void SnapshotCollectionsAreReadOnlyAndIndependentOfInputs()
        {
            var round = Open();
            var frame = Next(round);
            frame.Passengers.Add(AtLift("C"));
            frame.Inputs.Add(Grab(0, "A"));
            var snapshot = round.Step(frame);
            frame.Passengers.Clear();
            frame.Inputs.Clear();
            RejectWrite(() => ((IDictionary<int, string>)snapshot.Holders)[0] = "D");
            RejectWrite(() => ((IList<string>)snapshot.Seats)[0] = "cart");
            RejectWrite(() => ((IDictionary<string, int>)snapshot.Progress)["C"] = 50);
            RejectWrite(() => ((IList<string>)snapshot.Delivered).Add("C"));
            RejectWrite(() => ((IList<int>)snapshot.Connected).Clear());
            RejectWrite(() => ((IList<string>)snapshot.Highlights)[0] = "fake");
            Check.Eq(1, snapshot.Progress["C"]);
            Check.Eq("A", snapshot.Holders[0]);
            Check.Eq("A", Act(round, Seat(0, 0)).Seats[0]);
        }

        private static void EveryMinimumRosterCanClockOutWithoutACartOrIncident()
        {
            int wins = 0;
            foreach (var key in Shifts.Keys)
            foreach (var gear in new[] { "K", "P" })
            for (int players = 1; players <= 4; ++players)
            {
                var shift = Shifts.Create(key, gear, players);
                var ids = shift.Ids;
                foreach (string skipped in ids)
                {
                    var round = new Round(shift, wins + 1);
                    var samples = new List<PassengerSample>();
                    foreach (string id in ids) if (id != skipped) samples.Add(AtLift(id));
                    var steady = Wait(round, 50, samples.ToArray());
                    Check.Eq(players + 2, steady.Delivered.Count);
                    Check.Eq(false, steady.Delivered.Contains(skipped));
                    for (int i = 1; i < steady.Stamped.Count; ++i)
                        Check.Eq(true, string.CompareOrdinal(steady.Stamped[i - 1], steady.Stamped[i]) < 0);
                    Hold(round, 50);
                    if (players > 1) Wait(round, 150);
                    var end = round.Current;
                    Check.Eq(RoundEnd.ClockOut, end.Reason);
                    Check.Eq(IncidentPhase.Idle, end.Incident.Phase);
                    Check.Eq(true, end.Passed);
                    Check.Eq(true, end.Recordable);
                    Check.Eq((players + 2) * 100, end.Points);
                    ++wins;
                }
            }
            Check.Eq(264, wins);
            Console.WriteLine("Completed {0} minimum-roster rounds with no cart or event required", wins);
        }

        private static void SoloAfterDisconnectClocksOutWithoutVote()
        {
            var round = AtQuota(2);
            var leave = Next(round);
            leave.Disconnected.Add(1);
            var alone = round.Step(leave);
            Check.Eq(1, alone.Connected.Count);
            Check.Eq(false, alone.Finished);
            var end = Hold(round, 50);
            Check.Eq(RoundEnd.ClockOut, end.Reason, "host left alone should finish without a 3s vote");
            Check.Eq(0, end.VoteRemaining);
            Check.Eq(true, end.Finished);
            Check.Eq(false, end.Recordable);

            var midVote = AtQuota(2);
            Check.Eq(150, Hold(midVote, 50).VoteRemaining);
            var drop = Next(midVote);
            drop.Disconnected.Add(1);
            var finished = midVote.Step(drop);
            Check.Eq(RoundEnd.ClockOut, finished.Reason, "last peer disconnecting mid-vote should settle immediately");
            Check.Eq(0, finished.VoteRemaining);
            Check.Eq(true, finished.Finished);
        }
    }
}
