namespace OffDuty.Rules.Tests
{
    internal static class IncidentCase
    {
        public static void Run()
        {
            WaitingNeverStartsAMeeting();
            OnlyPlayerMovementOrSeatingCanTrigger();
            FirstEligiblePassengerKeepsTheCall();
            SeatingAtSpawnStartsTheWarning();
            PracticeNeverStartsAnIncident();
            UnknownHazardsCannotSummonChairs();
            UnansweredCallReturnsOnceAfterFourSeconds();
            StampOrMuteWinsDuringWarningAndAtDeadline();
            MuteOnlyWorksInsideTheCallWindow();
            WaxLastsEightSecondsDespiteStampOrInteraction();
            ChairsMoveForSixSecondsDespiteStamp();
            OnlyMovingChairsCanBeStopped();
        }

        private static void WaitingNeverStartsAMeeting()
        {
            var incident = new Incident("M");
            Check.Eq(Effect.None, incident.Advance(3000, true, true));
            Check.Eq(IncidentPhase.Idle, incident.Phase);
            Check.Eq(null, incident.Target);
            Check.Eq(true, incident.TryStart(3001, "A", 2, false, true));
            Check.Eq(Effect.None, incident.Advance(3200, false, false));
            Check.Eq(Effect.Return, incident.Advance(3201, false, false));
        }

        private static void OnlyPlayerMovementOrSeatingCanTrigger()
        {
            var incident = new Incident("M");
            Check.Eq(false, incident.TryStart(1, "A", 4, false, false));
            Check.Eq(false, incident.TryStart(2, "B", 0, true, false));
            Check.Eq(false, incident.TryStart(3, null, 2, false, true));
            Check.Eq(false, incident.TryStart(4, "", 0, true, true));
            Check.Eq(false, incident.TryStart(5, "A", double.NaN, false, true));
            Check.Eq(false, incident.TryStart(6, "A", double.PositiveInfinity, false, true));
            Check.Eq(false, incident.TryStart(7, "A", 1.99, false, true));
            Check.Eq(true, incident.TryStart(8, "C", 2, false, true));
            Check.Eq("C", incident.Target);
        }

        private static void FirstEligiblePassengerKeepsTheCall()
        {
            var incident = new Incident("M");
            Check.Eq(true, incident.TryStart(10, "N1", 2, false, true));
            Check.Eq(false, incident.TryStart(10, "A", 0, true, true));
            Check.Eq(false, incident.TryStart(20, "N1", 4, true, true));
            Check.Eq(Effect.Return, incident.Advance(210, false, false));
            Check.Eq(false, incident.TryStart(211, "B", 3, false, true));
            Check.Eq("N1", incident.Target);
            Check.Eq(10, incident.StartTick);
        }

        private static void SeatingAtSpawnStartsTheWarning()
        {
            var incident = new Incident("W");
            Check.Eq(true, incident.TryStart(0, "B", 0, true, true));
            Check.Eq(IncidentPhase.Warning, incident.Phase);
            Check.Eq(Effect.Wax, incident.Advance(200, false, false));
        }

        private static void PracticeNeverStartsAnIncident()
        {
            Shift shift = new Deck(Roster.LoadOrPractice(null), 7).Draw(2);
            var incident = new Incident(shift.Hazard);
            Check.Eq(false, incident.TryStart(10, "N1", 3, true, true));
            Check.Eq(Effect.None, incident.Advance(210, false, false));
            Check.Eq(null, incident.Target);
        }

        private static Incident StartAtTen(string hazard)
        {
            var incident = new Incident(hazard);
            Check.Eq(true, incident.TryStart(10, "A", 3, false, true), hazard);
            Check.Eq(IncidentPhase.Warning, incident.Phase, hazard);
            return incident;
        }

        private static void UnknownHazardsCannotSummonChairs()
        {
            foreach (string hazard in new[] { null, "T1", "unknown" })
            {
                var incident = new Incident(hazard);
                Check.Eq(false, incident.TryStart(10, "A", 2, false, true), hazard);
                Check.Eq(Effect.None, incident.Advance(210, false, false), hazard);
            }
        }

        private static void UnansweredCallReturnsOnceAfterFourSeconds()
        {
            var incident = StartAtTen("M");
            Check.Eq(Effect.None, incident.Advance(209, false, false));
            Check.Eq(IncidentPhase.Warning, incident.Phase);
            Check.Eq(Effect.Return, incident.Advance(210, false, false));
            Check.Eq(Effect.None, incident.Advance(210, false, false));
            Check.Eq(Effect.None, incident.Advance(211, true, true));
            Check.Eq(IncidentPhase.Returned, incident.Phase);
        }

        private static void StampOrMuteWinsDuringWarningAndAtDeadline()
        {
            foreach (int tick in new[] { 10, 100, 210 })
            {
                CheckCancelledCall(tick, true, false);
                CheckCancelledCall(tick, false, true);
                CheckCancelledCall(tick, true, true);
            }
        }

        private static void CheckCancelledCall(int tick, bool stamped, bool muted)
        {
            var incident = StartAtTen("M");
            string context = "tick " + tick + ", stamped " + stamped + ", muted " + muted;
            Check.Eq(Effect.Cancelled, incident.Advance(tick, stamped, muted), context);
            Check.Eq(Effect.None, incident.Advance(210, false, false), context);
            Check.Eq(false, incident.TryStart(211, "C", 2, false, true), context);
            Check.Eq(IncidentPhase.Cancelled, incident.Phase, context);
            Check.Eq("A", incident.Target, context);
        }

        private static void MuteOnlyWorksInsideTheCallWindow()
        {
            var incident = StartAtTen("M");
            Check.Eq(Effect.None, incident.Advance(9, false, true));
            Check.Eq(Effect.Return, incident.Advance(211, false, true));
            Check.Eq(Effect.None, incident.Advance(212, false, false));
        }

        private static void WaxLastsEightSecondsDespiteStampOrInteraction()
        {
            var incident = StartAtTen("W");
            Check.Eq(Effect.None, incident.Advance(209, true, false));
            Check.Eq(IncidentPhase.Warning, incident.Phase);
            for (int tick = 210; tick <= 609; ++tick)
                Check.Eq(Effect.Wax, incident.Advance(tick, tick == 210, tick == 409), "tick " + tick);
            Check.Eq(IncidentPhase.Active, incident.Phase);
            Check.Eq(Effect.Done, incident.Advance(610, false, false));
            Check.Eq(Effect.None, incident.Advance(611, false, false));
            Check.Eq(false, incident.TryStart(612, "B", 2, false, true));
            Check.Eq(IncidentPhase.Done, incident.Phase);
        }

        private static void ChairsMoveForSixSecondsDespiteStamp()
        {
            var incident = StartAtTen("T");
            Check.Eq(Effect.None, incident.Advance(209, true, true));
            Check.Eq(IncidentPhase.Warning, incident.Phase);
            for (int tick = 210; tick <= 509; ++tick)
                Check.Eq(Effect.Train, incident.Advance(tick, true, false), "tick " + tick);
            Check.Eq(IncidentPhase.Active, incident.Phase);
            Check.Eq(Effect.Done, incident.Advance(510, false, true));
            Check.Eq(Effect.None, incident.Advance(511, false, false));
            Check.Eq(IncidentPhase.Done, incident.Phase);
        }

        private static void OnlyMovingChairsCanBeStopped()
        {
            foreach (int tick in new[] { 210, 350, 509 })
            {
                var incident = StartAtTen("T");
                Check.Eq(Effect.None, incident.Advance(209, false, true));
                if (tick > 210) Check.Eq(Effect.Train, incident.Advance(210, false, false));
                Check.Eq(Effect.Cancelled, incident.Advance(tick, false, true), "tick " + tick);
                Check.Eq(Effect.None, incident.Advance(tick + 1, false, false));
                Check.Eq(Effect.None, incident.Advance(510, false, false));
                Check.Eq(IncidentPhase.Cancelled, incident.Phase);
            }
        }
    }
}
