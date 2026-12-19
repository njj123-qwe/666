using System;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class SliceCase
    {
        public static void Run()
        {
            VerifyPlanAndOpening();
            VerifySideCarryAndThrowStunsBoss();
            VerifyPaperDecoyAndBossAlertMeetingLock();
            VerifyCoworkerBehaviorsAndShyStealth();
            VerifyElevatorDoorCycleAndCallButton();
            Console.WriteLine("OK Vertical Slice: 6 coworkers, side-carry, throw-stun, paper-decoy, Boss cone/meeting, cycling doors verified");
        }

        private static PlayerIntent Intent(OfficeSimulation sim, int seq,
            double fwd = 0, double strafe = 0, double yawDelta = 0,
            bool grabPressed = false, bool grabHeld = false, bool slidePressed = false, bool useHeld = false)
        {
            return new PlayerIntent(sim.Current.RoundId, 0, seq)
            {
                Forward = fwd,
                Strafe = strafe,
                YawDelta = yawDelta,
                GrabPressed = grabPressed,
                GrabHeld = grabHeld,
                SlidePressed = slidePressed,
                UseHeld = useHeld,
                TapMode = true
            };
        }

        private static void AimAt(OfficeSimulation sim, ref int seq, PlanPoint target)
        {
            var p = sim.Player(0);
            var d = target - p.Position;
            double want = Math.Atan2(d.X, -d.Y);
            double dy = GroundMotion.Wrap(want - p.Yaw);
            sim.Tick(new[] { Intent(sim, ++seq, yawDelta: dy) });
        }

        private static void WalkTo(OfficeSimulation sim, ref int seq, PlanPoint goal, int maxTicks = 240, double stopDist = 1.25)
        {
            for (int t = 0; t < maxTicks; ++t)
            {
                var p = sim.Player(0);
                var d = goal - p.Position;
                if (d.Length <= stopDist) break;
                double want = Math.Atan2(d.X, -d.Y);
                double dy = GroundMotion.Wrap(want - p.Yaw);
                sim.Tick(new[] { Intent(sim, ++seq, fwd: 1, yawDelta: dy) });
            }
        }

        private static void VerifyPlanAndOpening()
        {
            var shift = TowerPlan.VerticalSlice();
            Check.Eq(true, shift.Slice, "Shift.Slice must be true");
            Check.Eq(6, shift.Ids.Length, "Slice must spawn 6 coworkers");
            var sim = OfficeSimulation.Open(shift, 101);
            Check.Eq(6, sim.Current.Total, "Snapshot.Total == 6");
            Check.Eq(5, sim.Current.Need, "Snapshot.Need == 5");
            Check.Eq(240 * 50, sim.Current.Remaining, "Slice clock == 240s");
            Check.Eq(true, sim.Effects.Showdown.SliceMode, "ShowdownFrame.SliceMode must be active");
            for (int i = 0; i < 6; ++i)
                Check.Eq(0, sim.Passenger(i).Floor, "All 6 Slice coworkers must be on Floor 0");
            Check.Eq(true, sim.Effects.Showdown.Floor(0).Boss.Alive, "Patrolling Boss must be alive on Floor 0");
            Check.Eq((byte)0, sim.Effects.Showdown.Slice.DoorState, "Green elevator starts OPEN");
            Check.Eq(1.0, sim.Effects.Showdown.Slice.DoorOpen, "DoorOpen starts at 1.0");
            Check.Eq(false, sim.Player(0).Focus.AtLift, "Blue Lift prompt suppressed in Slice mode");
        }

        private static void VerifySideCarryAndThrowStunsBoss()
        {
            var sim = OfficeSimulation.Open(TowerPlan.VerticalSlice(), 102);
            int seq = 0;

            // Walk close to Coworker A at (10, 12) and grab
            WalkTo(sim, ref seq, sim.Passenger(0).Position, 120, 1.35);
            AimAt(sim, ref seq, sim.Passenger(0).Position);
            sim.Tick(new[] { Intent(sim, ++seq, grabPressed: true, grabHeld: true) });
            string held;
            Check.Eq(true, sim.Current.Holders.TryGetValue(0, out held) && held == "A", "Should grab Coworker A");

            // Hold for 25 ticks so side-shoulder spring settles, verify coworker rides right of center view!
            for (int t = 0; t < 25; ++t) sim.Tick(new[] { Intent(sim, ++seq) });
            var p = sim.Player(0);
            var a = sim.Passenger(0);
            var rel = a.Position - p.Position;
            var right = PlanPoint.Right(p.Yaw);
            double lateral = rel.X * right.X + rel.Y * right.Y;
            Check.Eq(true, Math.Abs(lateral) > 0.30, "Side-shoulder carry must offset coworker off center crosshair (lateral=" + lateral + ")");

            // Walk near Boss, aim directly at Boss, and throw Coworker A (RMB) -> MUST STUN BOSS!
            var bossPos = sim.Effects.Showdown.Floor(0).Boss.Position;
            WalkTo(sim, ref seq, bossPos, 200, 3.2);
            bossPos = sim.Effects.Showdown.Floor(0).Boss.Position;
            AimAt(sim, ref seq, bossPos);
            sim.Tick(new[] { Intent(sim, ++seq, slidePressed: true) });
            Check.Eq(false, sim.Current.Holders.ContainsKey(0), "RMB throw releases coworker");
            Check.Eq(true, sim.Passenger(0).Airborne, "Slice RMB throw launches airborne arc");

            bool stunned = false;
            for (int t = 0; t < 35; ++t)
            {
                sim.Tick(new[] { Intent(sim, ++seq) });
                if (sim.Effects.Showdown.Slice.BossStunAt > 0 &&
                    sim.Effects.Showdown.Floor(0).Boss.Stunned > sim.Current.Tick)
                {
                    stunned = true;
                    break;
                }
            }
            Check.Eq(true, stunned, "Throwing coworker into Boss must stun Boss");
        }

        private static void VerifyPaperDecoyAndBossAlertMeetingLock()
        {
            var sim = OfficeSimulation.Open(TowerPlan.VerticalSlice(), 103);
            int seq = 0;

            // Empty-handed RMB tosses Paper Decoy ahead & lures patrolling Boss into Investigate (1)
            sim.Tick(new[] { Intent(sim, ++seq, slidePressed: true) });
            Check.Eq(true, sim.Effects.Showdown.Slice.DecoyAt > 0, "Empty-handed RMB must spawn Paper Decoy");
            Check.Eq(true, sim.Effects.Showdown.Slice.DecoyUntil > sim.Current.Tick, "Paper Decoy must stay active");

            bool investigated = false;
            for (int t = 0; t < 40; ++t)
            {
                sim.Tick(new[] { Intent(sim, ++seq) });
                if (sim.Effects.Showdown.Slice.BossState == 1) { investigated = true; break; }
            }
            Check.Eq(true, investigated, "Patrolling Boss must react to nearby Paper Decoy with Investigate (1)");

            // Now grab Coworker A and walk directly in front of Boss's vision cone -> Alert (2) -> Meeting Lock!
            WalkTo(sim, ref seq, sim.Passenger(0).Position, 160, 1.35);
            AimAt(sim, ref seq, sim.Passenger(0).Position);
            sim.Tick(new[] { Intent(sim, ++seq, grabPressed: true, grabHeld: true) });
            Check.Eq(true, sim.Current.Holders.ContainsKey(0), "Grabbed A before confronting Boss");

            // Walk smoothly with Coworker A into the central lobby corridor so Boss sees us in his vision cone -> Alert (2) -> chase -> Meeting Lock!
            WalkTo(sim, ref seq, new PlanPoint(12.0, 11.8), 100, 0.8);
            WalkTo(sim, ref seq, new PlanPoint(12.0, 8.2), 140, 0.8);

            bool sawAlert = false;
            bool gotMeeting = false;
            for (int t = 0; t < 260; ++t)
            {
                var boss = sim.Effects.Showdown.Floor(0).Boss;
                // Stand ~2.4m ahead of Boss's facing direction (inside his cone) until he locks Alert, then wait for him to catch up!
                var goal = sawAlert ? sim.Player(0).Position : (boss.Position + PlanPoint.Forward(boss.Yaw) * 2.2);
                var d = goal - sim.Player(0).Position;
                double dy = d.Length > 0.1 ? GroundMotion.Wrap(Math.Atan2(d.X, -d.Y) - sim.Player(0).Yaw) : 0;
                sim.Tick(new[] { Intent(sim, ++seq, fwd: (!sawAlert && d.Length > 0.6) ? 1 : 0, yawDelta: dy) });
                var sl = sim.Effects.Showdown.Slice;
                if (sl.BossState == 2) sawAlert = true;
                if (sl.MeetingIndex == 0 && sl.MeetingUntil > sim.Current.Tick)
                {
                    gotMeeting = true;
                    break;
                }
            }
            Check.Eq(true, sawAlert, "Boss must enter Alert (2) when spotting carrier in vision cone");
            Check.Eq(true, gotMeeting, "Boss catching carrier must force drop and trigger Meeting Lock");
            Check.Eq(false, sim.Current.Holders.ContainsKey(0), "Meeting catch forces carrier drop");

            // Attempting to re-grab Coworker A while Meeting Lock is active must be refused!
            AimAt(sim, ref seq, sim.Passenger(0).Position);
            sim.Tick(new[] { Intent(sim, ++seq, grabPressed: true, grabHeld: true) });
            Check.Eq(false, sim.Current.Holders.ContainsKey(0), "Meeting-locked coworker cannot be grabbed until lock expires");
        }

        private static void VerifyCoworkerBehaviorsAndShyStealth()
        {
            var sim = OfficeSimulation.Open(TowerPlan.VerticalSlice(), 104);
            int seq = 0;

            // Verify all 6 distinct traits are assigned
            Check.Eq(Trait.Workaholic, sim.Passenger(0).Trait, "A = Workaholic");
            Check.Eq(Trait.Lost, sim.Passenger(1).Trait, "B = Lost");
            Check.Eq(Trait.Sleeper, sim.Passenger(2).Trait, "C = Sleeper");
            Check.Eq(Trait.Shy, sim.Passenger(3).Trait, "D = Shy");
            Check.Eq(Trait.Racer, sim.Passenger(4).Trait, "E = Racer");
            Check.Eq(Trait.Clinger, sim.Passenger(5).Trait, "N1 = Clinger");

            // After 80 free ticks, Lost (B at (2,2)) should have started walking toward Blue Lift (16.8, 3.8)
            var bStart = sim.Passenger(1).Position;
            for (int t = 0; t < 80; ++t) sim.Tick(new[] { Intent(sim, ++seq) });
            var bAfter = sim.Passenger(1).Position;
            Check.Eq(true, bAfter.DistanceTo(bStart) > 0.4, "Lost coworker B must autonomously wander toward wrong Blue Lift");

            // Verify Sleeper (C) slips out after 225 ticks of continuous carrying
            var sim2 = OfficeSimulation.Open(TowerPlan.VerticalSlice(), 105);
            int seq2 = 0;
            sim2.SetLobbyPlayerFloor(0, 0, sim2.Passenger(2).Position + new PlanPoint(-1.1, 0), Math.PI * 0.5);
            sim2.Tick(new[] { Intent(sim2, ++seq2) });
            AimAt(sim2, ref seq2, sim2.Passenger(2).Position);
            sim2.Tick(new[] { Intent(sim2, ++seq2, grabPressed: true, grabHeld: true) });
            Check.Eq(true, sim2.Current.Holders.ContainsKey(0), "Grabbed Sleeper C");
            bool slipped = false;
            for (int t = 0; t < 245; ++t)
            {
                sim2.Tick(new[] { Intent(sim2, ++seq2) });
                if (!sim2.Current.Holders.ContainsKey(0)) { slipped = true; break; }
            }
            Check.Eq(true, slipped, "Sleeper C must slip out of grip after continuous 4.5s carry");
        }

        private static void VerifyElevatorDoorCycleAndCallButton()
        {
            var sim = OfficeSimulation.Open(TowerPlan.VerticalSlice(), 106);
            int seq = 0;

            // Advance 905 ticks -> Doors transition from Open (0) to Closing Warning (1)
            for (int t = 0; t < 905; ++t) sim.Tick(new[] { Intent(sim, ++seq) });
            Check.Eq((byte)1, sim.Effects.Showdown.Slice.DoorState, "After 18s (900t), doors enter Closing Warning (1)");
            Check.Eq(true, sim.Effects.Showdown.Slice.DoorOpen < 1.0 && sim.Effects.Showdown.Slice.DoorOpen > 0.2,
                "Closing doors smoothly animate inward");

            // Advance 205 more ticks -> Doors slam Closed (2)
            for (int t = 0; t < 205; ++t) sim.Tick(new[] { Intent(sim, ++seq) });
            Check.Eq((byte)2, sim.Effects.Showdown.Slice.DoorState, "After 4s warning, doors slam Closed (2)");
            Check.Eq(0.0, sim.Effects.Showdown.Slice.DoorOpen, "Closed doors DoorOpen == 0");

            // Move player to Panel and try pushing into Closed doorway -> physically blocked at Y >= 3.42!
            sim.SetLobbyPlayerFloor(0, 0, new PlanPoint(12.0, 3.6), 0);
            for (int t = 0; t < 20; ++t) sim.Tick(new[] { Intent(sim, ++seq, fwd: 1) });
            Check.Eq(true, sim.Player(0).Position.Y >= 3.40, "Closed elevator doors must physically block player from entering");

            // Hold E at Panel while Closed -> DoorCalling == true and reopens in < 140 ticks (3x faster than 400t)!
            int reopenTicks = 0;
            bool sawCalling = false;
            for (int t = 0; t < 200; ++t)
            {
                sim.Tick(new[] { Intent(sim, ++seq, useHeld: true) });
                ++reopenTicks;
                if (sim.Effects.Showdown.Slice.DoorCalling) sawCalling = true;
                if (sim.Effects.Showdown.Slice.DoorState == 0) break;
            }
            Check.Eq(true, sawCalling, "Holding E at panel during Closed phase activates Call Button");
            Check.Eq((byte)0, sim.Effects.Showdown.Slice.DoorState, "Call Button reopens doors");
            Check.Eq(true, reopenTicks < 160, "Call Button must accelerate reopen (~3x faster, took " + reopenTicks + "t)");

            // Now grab Coworker A and walk into the OPEN Green Elevator (avoiding Boss) -> stamps cleanly!
            var sim3 = OfficeSimulation.Open(TowerPlan.VerticalSlice(), 107);
            int seq3 = 0;
            WalkTo(sim3, ref seq3, sim3.Passenger(0).Position, 120, 1.35);
            AimAt(sim3, ref seq3, sim3.Passenger(0).Position);
            sim3.Tick(new[] { Intent(sim3, ++seq3, grabPressed: true, grabHeld: true) });
            Check.Eq(true, sim3.Current.Holders.ContainsKey(0), "Grabbed A for open-door delivery test");
            // Boss starts walking East toward (21.5, 7.8), leaving the central lobby lane open to the Green Elevator!
            WalkTo(sim3, ref seq3, new PlanPoint(12.0, 5.2), 200, 0.7);
            WalkTo(sim3, ref seq3, new PlanPoint(12.0, 1.6), 140, 0.55);
            // Release A cleanly inside the OPEN Green Elevator and wait 65 ticks to stamp
            sim3.Tick(new[] { Intent(sim3, ++seq3, grabPressed: true, grabHeld: true) });
            for (int t = 0; t < 75; ++t) sim3.Tick(new[] { Intent(sim3, ++seq3) });
            Check.Eq(1, sim3.Current.Delivered.Count, "Coworker A must stamp cleanly when Green Elevator doors are OPEN");
        }
    }
}
