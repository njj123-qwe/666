using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using OffDuty.Net;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static partial class SessionCase
    {
        private static readonly string Csv = new UTF8Encoding(false, true).GetString(
            File.ReadAllBytes("../../Rules/Content/shifts.csv"));
        private static readonly string Candidate = new UTF8Encoding(false, true).GetString(
            File.ReadAllBytes("../../qa/fixtures/shifts-alt.csv"));
        private const string Next = "0.2-test1";

        public static void Run()
        {
            OnlyMatchingContentCanTakeAnOpenSlot();
            MalformedRevisionsCannotAdvertiseAValidTable();
            LateInputCannotSteerTheNextShift();
            AdvertisedRosterMustMatchTheHostsDraw();
            BadSamplesCannotMoveAnotherPlayerOrConsumeSequenceNumbers();
            AShortClickSpansTwoStepsAndLookNeverRepeats();
            ReplacingABridgeCannotReplayACoalescedPacket();
            ReplacingABridgeKeepsAcceptedHandsAndDepartures();
            ReplacingABridgeObservesLaterDirectInputs();
            DirectInputSupersedesQueuedMovement(2, 14);
            DirectInputSupersedesQueuedMovement(1, 13.91);
            DirectInputKeepsOnlyNewerHandEdges();
            DirectInputFiltersPendingUse();
            AttachingPreservesLargeSequenceNumbersAndDoesNotWrap();
            AShortUseSurvivesItsBatchButDoesNotFollowADeferredRelease();
            RepressingUseDuringThePhoneWarningPreservesTheRelease(1, false);
            RepressingUseDuringThePhoneWarningPreservesTheRelease(1, true);
            RepressingUseDuringThePhoneWarningPreservesTheRelease(0, false);
            RepressingUseDuringThePhoneWarningPreservesTheRelease(0, true);
            RepressingUseDuringThePhoneWarningPreservesTheRelease(1, false, true);
            RepressingUseDuringThePhoneWarningPreservesTheRelease(0, true, true);
            RepressingUseDuringThePhoneWarningPreservesTheRelease(1, false, false, true);
            RepressingUseDuringThePhoneWarningPreservesTheRelease(0, true, false, true);
            HoldingUseAndCancellingCountHostStepsRatherThanPackets();
            CombinedLookStopsAtEachHandEdgeAndMovementCannotRepeat();
            BurstsCannotGrowTheInputQueueIndefinitely();
            AttachingToAnActiveGamePreservesSparseSlotNumbers();
            LobbyTrafficContainsNoRoundData();
            OpeningSuppliesTheOfficeWithoutTheDrawTicket();
            AnUnreadyLobbyRejectsAnUnsolicitedOwnershipFrame();
            TwoEndpointsReachTheSameTarget(false);
            TwoEndpointsReachTheSameTarget(true);
            SameStepIdleThenGrabStillBeatsAHigherSlot(false);
            SameStepIdleThenGrabStillBeatsAHigherSlot(true);
            FurnitureBlocksAGuestHandAtCloseRange();
            VersionsCapacityAndSlotCompactionAreEnforcedOverTcp();
            AReadyToggleInFlightCannotEjectAPlayerAfterOpening();
            NetworkBurstsRetainBothEdgesWithoutReplayingDuplicateLook();
            SlowHelloReceivesRoomBeforeAnyHeartbeat();
            RawStaleAndDuplicatePacketsCannotSteerTheHost();
            InvalidTrafficCannotReserveAHold();
            StalledConnectionsTimeOutWithoutFreezingTheActiveGame();
        }

        private static void ReplacingABridgeCannotReplayACoalescedPacket()
        {
            var sim = new Route(players: 2).Sim;
            var original = new HostBridge(sim);
            var one = new PlayerIntent(42, 1, 1) { Forward = 1 };
            Check.Eq(true, original.Submit(1, 0, new PlayerIntent(42, 1, 0)));
            Check.Eq(true, original.Submit(1, 1, one));
            original.Tick();
            Route.Near(13.91, sim.Player(1).Position.Y);

            var replacement = new HostBridge(sim);
            bool replayed = replacement.Submit(1, 1, one);
            replacement.Tick();
            Route.Near(13.91, sim.Player(1).Position.Y, "replay on bridge replacement");
            Check.Eq(false, replayed, "the newer wire sequence must survive coalescing");
            var two = new PlayerIntent(42, 1, 2) { Forward = 1 };
            Check.Eq(true, replacement.Submit(1, 2, two));
            Check.Eq(false, original.Submit(1, 2, two), "both wrappers reject the same duplicate");
            Check.Eq(true, replacement.Submit(0, 0, new PlayerIntent(42, 0, 0) { Forward = 1 }));
            replacement.Tick();
            Route.Near(13.82, sim.Player(1).Position.Y, "next wire sequence advances one step");
            Route.Near(13.91, sim.Player(0).Position.Y, "independent slots");

            var other = new Route(players: 2).Sim;
            var independent = new HostBridge(other);
            Check.Eq(true, independent.Submit(1, 0, new PlayerIntent(42, 1, 0) { Forward = 1 }),
                "a different simulation with the same round ID starts fresh");
            independent.Tick();
            Route.Near(13.91, other.Player(1).Position.Y);
            Check.Eq(true, replacement.Submit(1, int.MaxValue, new PlayerIntent(42, 1, int.MaxValue)));
            replacement.Tick();
            var maximum = new HostBridge(sim);
            Check.Eq(false, maximum.Submit(1, int.MaxValue, new PlayerIntent(42, 1, int.MaxValue)));
            Check.Eq(false, maximum.Submit(1, 3, new PlayerIntent(42, 1, 3)));
            Console.WriteLine("Replacement: 0+1 Y=13.91, replay 1 Y=13.91, input 2 Y=13.82, separate simulation Y=13.91");
        }

        private static void ReplacingABridgeKeepsAcceptedHandsAndDepartures()
        {
            var game = new Route(players: 2);
            game.Walk(11, 12, 1);
            var bridge = new HostBridge(game.Sim);
            var press = game.Reach(game.Sim.Passenger(0).Position, 1);
            var release = new PlayerIntent(42, 1, press.Sequence + 1) { GrabReleased = true };
            Check.Eq(true, bridge.Submit(1, press.Sequence, press));
            Check.Eq(true, bridge.Submit(1, release.Sequence, release));
            bridge = new HostBridge(game.Sim);
            Check.Eq(2, bridge.Pending(1), "accepted hand inputs survive takeover");
            Check.Eq(false, bridge.Submit(1, release.Sequence, release));
            Check.Eq("A", bridge.Tick().Holders[1]);
            bridge = new HostBridge(game.Sim);
            Check.Eq(1, bridge.Pending(1));
            Check.Eq(0, bridge.Tick().Holders.Count, "deferred release cannot get lost");
            Route.Near(-Math.PI / 2, game.Sim.Player(1).Yaw);
            bridge.Disconnect(1);
            var afterLeave = new HostBridge(game.Sim);
            Check.Eq(false, afterLeave.Submit(1, 600, new PlayerIntent(42, 1, 600)));
            Check.Eq(1750, afterLeave.Tick().ExtraTicks, "pending disconnect preserved");
            Check.Eq(1, bridge.Tick().Connected.Count);
        }

        private static void ReplacingABridgeObservesLaterDirectInputs()
        {
            var sim = new Route(players: 2).Sim;
            var first = new HostBridge(sim);
            first.Submit(1, 0, new PlayerIntent(42, 1, 0));
            first.Tick();
            sim.Tick(new[] { new PlayerIntent(42, 1, 10000) { Forward = 1 } });
            var next = new HostBridge(sim);
            Check.Eq(false, next.Submit(1, 10000, new PlayerIntent(42, 1, 10000)));
            Check.Eq(true, next.Submit(1, 10001, new PlayerIntent(42, 1, 10001) { Forward = 1 }));
            next.Tick();
            Route.Near(13.82, sim.Player(1).Position.Y, "direct input must advance the simulated sequence too");
        }

        private static void DirectInputSupersedesQueuedMovement(int directSequence, double expectedY)
        {
            var sim = new Route(players: 2).Sim;
            var first = new HostBridge(sim);
            Check.Eq(true, first.Submit(1, 0, new PlayerIntent(42, 1, 0)));
            first.Tick();
            Check.Eq(true, first.Submit(1, 1, new PlayerIntent(42, 1, 1) {
                Forward = 1, YawDelta = directSequence == 1 ? 0 : .25 }));
            Check.Eq(true, first.Submit(0, 0, new PlayerIntent(42, 0, 0) { Forward = 1 }));
            sim.Tick(new[] { new PlayerIntent(42, 1, directSequence) { Forward = directSequence == 1 ? 1 : 0 } });
            Route.Near(expectedY, sim.Player(1).Position.Y);

            var next = new HostBridge(sim);
            next.Tick();
            Route.Near(expectedY, sim.Player(1).Position.Y, "replayed movement after direct input " + directSequence);
            Route.Near(0, sim.Player(1).Yaw, "superseded look");
            Route.Near(13.91, sim.Player(0).Position.Y, "other player's pending movement");
            Check.Eq(false, first.Submit(1, directSequence, new PlayerIntent(42, 1, directSequence)));
            Console.WriteLine("Direct input {0}: guest Y={1} yaw={2}, host Y={3}", directSequence,
                sim.Player(1).Position.Y, sim.Player(1).Yaw, sim.Player(0).Position.Y);
        }

        private static void DirectInputKeepsOnlyNewerHandEdges()
        {
            var game = new Route(players: 2);
            game.Walk(11, 12, 1);
            var bridge = new HostBridge(game.Sim);
            var press = game.Reach(game.Sim.Passenger(0).Position, 1);
            int n = press.Sequence;
            Check.Eq(true, bridge.Submit(1, n, new PlayerIntent(42, 1, n) { YawDelta = 1, GrabReleased = true }));
            var newer = new PlayerIntent(42, 1, 10000) {
                YawDelta = press.YawDelta, GrabPressed = true, GrabHeld = true };
            Check.Eq(true, bridge.Submit(1, 10000, newer));
            Check.Eq(true, bridge.Submit(1, 10001, new PlayerIntent(42, 1, 10001) {
                GrabReleased = true, Forward = 1, YawDelta = .5 }));

            game.Sim.Tick(new[] { new PlayerIntent(42, 1, n) });
            bridge = new HostBridge(game.Sim);
            Check.Eq(2, bridge.Pending(1), "only the newer press and release should remain");
            Check.Eq(false, bridge.Submit(1, 10000, newer), "wire sequence cannot go backwards");
            Check.Eq("A", bridge.Tick().Holders[1]);
            Route.Near(10.91, game.Sim.Player(1).Position.X, "new movement");
            game.Sim.Tick(new[] { new PlayerIntent(42, 1, n + 2) { GrabHeld = true } });
            bridge = new HostBridge(game.Sim);
            Check.Eq(0, bridge.Tick().Holders.Count, "newer deferred release survives");
            Route.Near(-Math.PI / 2 + .5, game.Sim.Player(1).Yaw);
            Route.Near(10.91, game.Sim.Player(1).Position.X, "deferred release must not repeat movement");
        }

        private static void AttachingPreservesLargeSequenceNumbersAndDoesNotWrap()
        {
            foreach (int previous in new[] { 7, 500, 10000, int.MaxValue - 1 })
            {
                var sim = new Route(players: 2).Sim;
                sim.Tick(new[] { new PlayerIntent(42, 1, previous) { Forward = 1 } });
                Route.Near(13.91, sim.Player(1).Position.Y);
                var bridge = new HostBridge(sim);
                // Idle ticks may not use up the final available sequence number.
                bridge.Tick();
                bridge.Tick();
                int next = checked(previous + 1);
                Check.Eq(true, bridge.Submit(1, next, new PlayerIntent(42, 1, next) { Forward = 1 }));
                bridge.Tick();
                Route.Near(13.82, sim.Player(1).Position.Y, "accepted after prior sequence " + previous);
                Check.Eq(false, bridge.Submit(1, previous, new PlayerIntent(42, 1, previous)));
                bridge.Tick();
                Route.Near(13.82, sim.Player(1).Position.Y, "no replay");
            }
            var full = new Route(players: 2).Sim;
            full.Tick(new[] { new PlayerIntent(42, 1, int.MaxValue) { Forward = 1 } });
            var afterMax = new HostBridge(full);
            Check.Eq(false, afterMax.Submit(1, 0, new PlayerIntent(42, 1, 0)), "do not wrap");
            Check.Eq(false, afterMax.Submit(1, int.MaxValue, new PlayerIntent(42, 1, int.MaxValue)));
            Check.Eq(true, afterMax.Submit(0, 0, new PlayerIntent(42, 0, 0) { Forward = 1 }));
            afterMax.Tick();
            Route.Near(13.91, full.Player(0).Position.Y, "other slot remains live");
            Route.Near(13.91, full.Player(1).Position.Y);
            Console.WriteLine("Attached at sequences 7, 500, 10000, 2147483646: next move accepted, no wrap at 2147483647");
        }

        private static void RepressingUseDuringThePhoneWarningPreservesTheRelease(int actor, bool keepSending,
            bool attachAtWarning = false, bool replaceAfterRelease = false)
        {
            var route = new Route("M1", players: 2);
            route.Walk(11, 11, 1);
            route.FirstPickup();
            route.Face(0);
            var bridge = attachAtWarning ? null : new HostBridge(route.Sim);
            int seq = attachAtWarning ? 10000 : route.State.Tick;
            while (route.State.Incident.Target == null && route.State.Tick < 150)
            {
                ++seq;
                var host = new PlayerIntent(42, 0, seq) { GrabHeld = true, Forward = 1, UseHeld = actor == 0 };
                var guest = new PlayerIntent(42, 1, seq) { UseHeld = actor == 1 };
                if (attachAtWarning) route.Sim.Tick(new[] { host, guest });
                else
                {
                    bridge.Submit(0, seq, host);
                    bridge.Submit(1, seq, guest);
                    bridge.Tick();
                }
            }
            Check.Eq("A", route.Sim.Player(actor).Focus.UseTarget, "actor can mute");
            Check.Eq(OffDuty.Rules.IncidentPhase.Warning, route.State.Incident.Phase);
            int start = route.State.Tick;
            if (attachAtWarning) bridge = new HostBridge(route.Sim);
            Check.Eq(true, bridge.Submit(actor, seq + 1, new PlayerIntent(42, actor, seq + 1)));
            Check.Eq(true, bridge.Submit(actor, seq + 2, new PlayerIntent(42, actor, seq + 2) {
                UseHeld = true, YawDelta = .25 }));
            Check.Eq(start, route.State.Tick, "both edges arrived before the next step");
            Check.Eq(OffDuty.Rules.IncidentPhase.Warning, bridge.Tick().Incident.Phase, "release first");
            if (replaceAfterRelease) bridge = new HostBridge(route.Sim);
            if (keepSending)
                bridge.Submit(actor, seq + 3, new PlayerIntent(42, actor, seq + 3) { UseHeld = true });
            Check.Eq(OffDuty.Rules.Effect.Cancelled, bridge.Tick().Incident.Effect,
                "re-press after release, slot " + actor + ", more input " + keepSending + ", attach " + attachAtWarning);
            Route.Near(.25, route.Sim.Player(actor).Yaw, "re-press must not replay aim");
            Check.Eq(actor == 0, route.State.MustRelease);
            Check.Eq(false, bridge.Tick().MustRelease, "silence cannot latch E");
            for (int i = 0; i < 201; ++i) bridge.Tick();
            Check.Eq(0, route.State.Returns.Count, "the silenced caller stays");
            Check.Eq("A", route.State.Holders[0]);
            Console.WriteLine("M1 slot={0} prompt={1} released={2} muted={3} nextInput={4} attached={5} replaced={6}",
                actor, start, start + 1, start + 2, keepSending, attachAtWarning, replaceAfterRelease);
        }

        private static void AShortUseSurvivesItsBatchButDoesNotFollowADeferredRelease()
        {
            var route = new Route("M1", players: 2);
            route.FirstPickup();
            route.Face(0);
            route.Walk(12, 9.2);
            Check.Eq("A", route.Player.Focus.UseTarget);
            var bridge = new HostBridge(route.Sim);
            int seq = route.State.Tick + 1;
            bridge.Submit(0, seq, new PlayerIntent(42, 0, seq));
            bridge.Submit(0, seq + 1, new PlayerIntent(42, 0, seq + 1) { UseHeld = true });
            bridge.Submit(0, seq + 2, new PlayerIntent(42, 0, seq + 2) { GrabPressed = true, GrabHeld = true });
            bridge.Submit(0, seq + 3, new PlayerIntent(42, 0, seq + 3) { GrabReleased = true, UseHeld = true });
            Check.Eq(OffDuty.Rules.Effect.Cancelled, bridge.Tick().Incident.Effect, "short E must mute immediately");
            Check.Eq(true, route.State.MustRelease);
            Check.Eq("A", route.State.Holders[0]);
            Check.Eq(false, bridge.Tick().MustRelease, "delayed hand edge cannot replay E");
            Check.Eq(0, route.State.Holders.Count);
        }

        private static void DirectInputFiltersPendingUse()
        {
            var route = ReachPanelAfterFourDeliveries();
            int seq = route.State.Tick;
            var bridge = new HostBridge(route.Sim);
            Check.Eq(true, bridge.Submit(0, seq + 1, new PlayerIntent(42, 0, seq + 1) { UseHeld = true }));
            route.Sim.Tick(new[] { new PlayerIntent(42, 0, seq + 1) });
            bridge = new HostBridge(route.Sim);
            Check.Eq(0, bridge.Tick().HoldTicks, "superseded E cannot start the panel timer");
            ++seq;

            // E changes can outlive all of their original wire packets.
            for (int i = 1; i <= 5; ++i)
                Check.Eq(true, bridge.Submit(0, seq + i, new PlayerIntent(42, 0, seq + i) { UseHeld = i % 2 == 1 }));
            Check.Eq(1, bridge.Tick().HoldTicks);
            Check.Eq(0, bridge.Pending(0));
            route.Sim.Tick(new[] { new PlayerIntent(42, 0, seq + 3) });
            bridge = new HostBridge(route.Sim);
            Check.Eq(1, bridge.Tick().HoldTicks, "only the newer E press survives the direct release");
            for (int i = 0; i < 4; ++i)
                Check.Eq(0, bridge.Tick().HoldTicks, "no older E changes left");
            Console.WriteLine("Panel after direct input: stale E ignored, newer deferred press counted once");
        }

        private static Route ReachPanelAfterFourDeliveries()
        {
            var route = new Route(players: 2);
            // Four real hand deliveries to unlock the panel without changing the simulation.
            route.FirstPickup();
            route.Face(0);
            route.Walk(12, 3.75);
            route.Step(90);
            foreach (int i in new[] { 1, 3, 4 })
            {
                if (i == 1) route.Walk(5.4, 4);
                if (i == 3) route.Walk(19.3, 3.8);
                if (i == 4) { route.Walk(12, 8); route.Walk(4, 8); }
                var rider = route.Sim.Passenger(i);
                Check.Eq(rider.Id, route.Grab(rider.Position).Holders[0]);
                route.Face(i == 3 ? -Math.PI / 2 : Math.PI / 2);
                route.Walk(12, i == 4 ? 8 : 4);
                route.Face(0);
                route.Walk(12, 3.75);
                route.Step(90);
                Check.Eq(true, route.State.Delivered.Contains(rider.Id), "reach panel via " + rider.Id);
            }
            Check.Eq(true, route.State.Passed && route.Player.Focus.AtPanel);
            return route;
        }

        private static void HoldingUseAndCancellingCountHostStepsRatherThanPackets()
        {
            var route = ReachPanelAfterFourDeliveries();
            var bridge = new HostBridge(route.Sim);
            int seq = route.State.Tick;
            // Alternating on/off edges stay ordered even with no later packets.
            for (int i = 0; i < 16; ++i)
            {
                ++seq;
                bridge.Submit(0, seq, new PlayerIntent(42, 0, seq) { UseHeld = (i % 2 == 0) });
            }
            for (int i = 0; i < 16; ++i)
            {
                bridge = new HostBridge(route.Sim);
                Check.Eq(i % 2 == 0 ? 1 : 0, bridge.Tick().HoldTicks, "ordered E edge after replacement " + i);
            }
            // Sustained overflow must not leave an unbounded trail of stale taps.
            for (int burst = 0; burst < 64; ++burst)
            {
                for (int i = 0; i < 16; ++i)
                {
                    ++seq;
                    bridge.Submit(0, seq, new PlayerIntent(42, 0, seq) { UseHeld = (i % 2 == 0) });
                }
                bridge = new HostBridge(route.Sim);
                Check.Eq(16, bridge.Pending(0), "saturated input queue cannot reset on replacement");
                bridge.Tick();
            }
            for (int i = 0; i < 16; ++i) bridge.Tick();
            for (int i = 0; i < 24; ++i)
                Check.Eq(0, bridge.Tick().HoldTicks, "bounded E buffer must drain during silence");
            Check.Eq(0, route.State.VoteRemaining);
            Console.WriteLine("Panel E: ordered 16 edges, bounded 1024 alternating samples, silence releases");
            for (int i = 1; i <= 49; ++i)
            {
                for (int j = 0; j < 3; ++j)
                {
                    ++seq;
                    Check.Eq(true, bridge.Submit(0, seq, new PlayerIntent(42, 0, seq) { UseHeld = true }));
                }
                Check.Eq(i, bridge.Tick().HoldTicks, "three packets are one time step");
            }
            Check.Eq(0, bridge.Tick().HoldTicks, "no queued hold after letting go");
            Check.Eq(0, route.State.VoteRemaining);
            for (int i = 0; i < 50; ++i)
            {
                ++seq;
                bridge.Submit(0, seq, new PlayerIntent(42, 0, seq) { UseHeld = true });
                bridge.Tick();
            }
            Check.Eq(150, route.State.VoteRemaining);
            bridge.Submit(1, 1, new PlayerIntent(42, 1, 1));
            bridge.Submit(1, 2, new PlayerIntent(42, 1, 2) { Cancel = true });
            bridge.Submit(1, 3, new PlayerIntent(42, 1, 3));
            Check.Eq(0, bridge.Tick().VoteRemaining, "short cancel between idle samples");
            Check.Eq(250, route.State.CooldownRemaining);
            Console.WriteLine("Panel after four deliveries: 147 held samples = 49 steps, release resets, quick cancel accepted");
        }

        private static void CombinedLookStopsAtEachHandEdgeAndMovementCannotRepeat()
        {
            var route = new Route(players: 2);
            route.Walk(11, 12, 1);
            var bridge = new HostBridge(route.Sim);
            int n = route.State.Tick + 1;
            bridge.Submit(1, n, new PlayerIntent(42, 1, n) { YawDelta = -1, PitchDelta = .2, Forward = 1 });
            bridge.Submit(1, n + 1, new PlayerIntent(42, 1, n + 1) {
                YawDelta = 1 - Math.PI / 2, PitchDelta = -.05, GrabPressed = true, GrabHeld = true, Forward = 1 });
            bridge.Submit(1, n + 2, new PlayerIntent(42, 1, n + 2) {
                YawDelta = 1, GrabReleased = true, Forward = 1 });
            Check.Eq("A", bridge.Tick().Holders[1]);
            Route.Near(-Math.PI / 2, route.Sim.Player(1).Yaw);
            Route.Near(.05, route.Sim.Player(1).Pitch);
            Route.Near(10.91, route.Sim.Player(1).Position.X, "only one movement");
            Check.Eq(0, bridge.Tick().Holders.Count);
            Route.Near(1 - Math.PI / 2, route.Sim.Player(1).Yaw);
            Route.Near(10.91, route.Sim.Player(1).Position.X, "no stale movement with release");
            Route.Near(12, route.Sim.Player(1).Position.Y);
        }

        private static void SameStepIdleThenGrabStillBeatsAHigherSlot(bool cart)
        {
            using (var host = Listen())
            using (var a = Connect(host))
            using (var b = Connect(host))
            {
                Action pump = () => { a.Pump(); b.Pump(); host.Pump(); };
                Until(() => a.Joined && b.Joined, pump, "two guests");
                var low = a.Slot == 1 ? a : b;
                var high = a.Slot == 2 ? a : b;
                low.SetReady(true);
                high.SetReady(true);
                Until(() => host.Count == 3 && host.ReadyToOpen, pump, "two ready guests");
                Check.Eq(true, host.Open(333));
                Until(() => low.Latest != null && high.Latest != null, pump, "three-player door");
                var game = host.Bridge.Simulation;
                string target = cart ? "cart" : "A";
                int approach = cart ? 12 : 20;
                for (int seq = 1; seq <= approach + 1; ++seq)
                {
                    foreach (var guest in new[] { low, high })
                    {
                        var input = new PlayerIntent(333, guest.Slot, seq);
                        if (seq <= approach)
                        {
                            input.Strafe = cart ? 1 : -1;
                            input.Forward = cart ? 0 : 1;
                        }
                        else input.YawDelta = Route.Look(game.Player(guest.Slot).Position,
                            cart ? game.Cart.Handle : game.Passenger(0).Position);
                        Check.Eq(true, guest.Send(input));
                    }
                    Until(() => host.Bridge.Pending(1) == 1 && host.Bridge.Pending(2) == 1, pump, "approach");
                    host.Tick();
                }
                Check.Eq(target, game.Player(1).Focus.Target, "lower slot aimed");
                Check.Eq(target, game.Player(2).Focus.Target, "higher slot aimed");
                // Slot 2 arrives first and slot 1 has one idle frame ahead of its grab.
                // Pump both connections completely without advancing the simulation.
                Check.Eq(true, high.Send(new PlayerIntent(333, 2, 60) { GrabPressed = true, GrabHeld = true }));
                Until(() => host.Bridge.Pending(2) == 1, pump, "first arrival");
                Check.Eq(true, low.Send(new PlayerIntent(333, 1, 60)));
                Check.Eq(true, low.Send(new PlayerIntent(333, 1, 61) { GrabPressed = true, GrabHeld = true }));
                Until(() => host.Bridge.Pending(1) == 2, pump, "idle then grab in the same step");
                var result = host.Tick();
                Until(() => low.Latest.Tick == result.Tick && high.Latest.Tick == result.Tick, pump, "contested step");
                Check.Eq(1, result.Holders.Count);
                foreach (var owner in result.Holders)
                    Check.Eq(1, owner.Key, "idle before same-step grab for " + target);
                Check.Eq(target, result.Holders[1]);
                Check.Eq(target, low.Latest.Holders[1]);
                Check.Eq(target, high.Latest.Holders[1]);
                Check.Eq(0, host.Bridge.Pending(1));
                Console.WriteLine("3-way TCP tick={0} target={1} winner=1, idle+grab vs earlier-arriving grab, both peers agree",
                    result.Tick, target);
            }
        }

        private static void AttachingToAnActiveGamePreservesSparseSlotNumbers()
        {
            var sim = new Route(players: 3).Sim;
            sim.Tick(null, new[] { 1 });
            var bridge = new HostBridge(sim);
            Check.Eq(false, bridge.Submit(1, 2, new PlayerIntent(42, 1, 2)), "absent slot stays vacant");
            Check.Eq(true, bridge.Submit(2, 2, new PlayerIntent(42, 2, 2) { Forward = 1 }),
                "remaining player must still control slot two");
            bridge.Tick();
            Route.Near(13.91, sim.Player(2).Position.Y);
        }

        private static void AReadyToggleInFlightCannotEjectAPlayerAfterOpening()
        {
            using (var host = Listen())
            using (var guest = Connect(host))
            {
                Action pump = () => { guest.Pump(); host.Pump(); };
                Until(() => guest.Joined, pump, "guest join");
                guest.SetReady(true);
                Until(() => host.Count == 2 && host.ReadyToOpen, pump, "ready before toggle");
                Check.Eq(true, host.Open(135));
                Check.Eq(null, guest.Latest, "guest still sees the lobby");
                Check.Eq(true, guest.SetReady(false));
                Until(() => guest.Latest != null || guest.Closed, pump, "door crossing with ready toggle");
                guest.Send(new PlayerIntent(135, 1, 0) { Forward = 1 });
                Until(() => host.Count != 2 || host.Bridge.Pending(1) != 0, pump, "first input after late toggle");
                Check.Eq(2, host.Count, "a late cancellation must not disconnect the guest");
                Check.Eq(0, host.Tick().ExtraTicks, "late toggle must not add departure time");
                Route.Near(13.91, host.Bridge.Simulation.Player(1).Position.Y);
            }
        }

        private static void NetworkBurstsRetainBothEdgesWithoutReplayingDuplicateLook()
        {
            using (var pair = new Pair())
            {
                pair.Walk(1, 11, 12);
                var press = pair.Reach(1, pair.Game.Passenger(0).Position);
                var release = new PlayerIntent(71, 1, press.Sequence + 1) { GrabReleased = true };
                Check.Eq(false, pair.Guest.Send(new PlayerIntent(71, 0, 900)), "cannot send for host");
                Check.Eq(false, pair.Guest.Send(new PlayerIntent(70, 1, 900)), "reject old round at sender");
                Check.Eq(true, pair.Guest.Send(press));
                pair.Guest.Send(press);
                Check.Eq(true, pair.Guest.Send(release));
                pair.Wait(() => pair.Host.Bridge.Pending(1) >= 2, "short click on wire");
                pair.Step();
                Check.Eq("A", pair.Guest.Latest.Holders[1]);
                pair.Step();
                Check.Eq(0, pair.Guest.Latest.Holders.Count, "remote release follows press immediately");
                pair.Step();
                Route.Near(-Math.PI / 2, pair.Game.Player(1).Yaw);
            }
        }

        private static void Until(Func<bool> done, Action pump, string label, int limitMs = 2500)
        {
            var watch = Stopwatch.StartNew();
            while (!done())
            {
                if (watch.ElapsedMilliseconds >= limitMs) throw new Exception("Timeout waiting for " + label);
                pump();
                if (!done()) Thread.Sleep(1);
            }
        }

        private static LanHost Listen(string revision = "0.2")
        {
            return LanHost.Listen(new Session(Csv, revision), IPAddress.Loopback, 0);
        }

        private static LanClient Connect(LanHost host, Session content = null)
        {
            return LanClient.Connect(content ?? new Session(Csv), IPAddress.Loopback, host.Port);
        }

        // A real socket pair. The harness synchronizes arrival, not ownership.
        // Movement, aim, grab and release all run through normal B2 controls.
        private sealed class Pair : IDisposable
        {
            public readonly LanHost Host;
            public readonly LanClient Guest;
            public OfficeSimulation Game { get { return Host.Bridge.Simulation; } }

            public Pair()
            {
                Host = Listen();
                try
                {
                    Guest = Connect(Host);
                    Wait(() => Guest.Joined, "guest join");
                    Check.Eq(null, Guest.Latest, "no reveal in lobby");
                    Check.Eq(false, Host.Open(71), "guest is not ready");
                    Check.Eq(true, Guest.SetReady(true));
                    Wait(() => Host.Count == 2 && Host.ReadyToOpen, "ready");
                    Check.Eq(true, Host.Open(71));
                    Wait(() => Guest.Latest != null, "opening");
                    Check.Eq(0, Guest.Latest.Tick);
                    Check.Eq(71L, Guest.Latest.RoundId);
                    Check.Eq(1, Guest.Slot);
                    Check.Eq(5, Game.Current.Total);
                    Check.Eq(7250, Game.Current.Remaining);
                }
                catch { Dispose(); throw; }
            }

            public void Wait(Func<bool> done, string label)
            {
                Until(done, () => { Guest.Pump(); Host.Pump(); Guest.Pump(); }, label);
            }

            public void Dispose()
            {
                if (Guest != null) Guest.Dispose();
                Host.Dispose();
            }

            public PlayerIntent Intent(int slot)
            {
                return new PlayerIntent(71, slot, Game.Current.Tick + 1);
            }

            public PlayerIntent Reach(int slot, PlanPoint target)
            {
                var input = Intent(slot);
                var p = Game.Player(slot);
                input.YawDelta = Route.Angle(Route.Look(p.Position, target) - p.Yaw);
                input.GrabPressed = input.GrabHeld = true;
                return input;
            }

            public void Step(PlayerIntent? local = null, PlayerIntent? remote = null)
            {
                if (remote.HasValue)
                {
                    Check.Eq(true, Guest.Send(remote.Value), "guest sends a physical sample");
                    Wait(() => Host.Bridge.Pending(1) > 0, "arrival before next tick");
                }
                var state = Host.Tick(local);
                Wait(() => Guest.Latest.Tick == state.Tick, "ownership at tick " + state.Tick);
                Check.Eq(state.Holders.Count, Guest.Latest.Holders.Count, "owner count on both ends");
                foreach (var owner in state.Holders)
                    Check.Eq(owner.Value, Guest.Latest.Holders[owner.Key], "target on both ends");
            }

            public void Walk(int slot, double x, double y)
            {
                for (int i = 0; i < 120; ++i)
                {
                    var p = Game.Player(slot);
                    var d = new PlanPoint(x, y) - p.Position;
                    if (d.Length < .000001) return;
                    var input = Intent(slot);
                    input.GrabHeld = Game.Current.Holders.ContainsKey(slot);
                    double n = Math.Max(input.GrabHeld ? .052 : .09, d.Length);
                    input.Forward = (d.X * Math.Sin(p.Yaw) - d.Y * Math.Cos(p.Yaw)) / n;
                    input.Strafe = (d.X * Math.Cos(p.Yaw) + d.Y * Math.Sin(p.Yaw)) / n;
                    if (slot == 0) Step(input); else Step(null, input);
                }
                throw new Exception("Unreachable walk target from " + Game.Player(slot).Position);
            }

            public void AssertOwner(int owner, string id)
            {
                var local = Game.Current;
                var remote = Guest.Latest;
                Check.Eq(1, local.Holders.Count);
                Check.Eq(id, local.Holders[owner]);
                Check.Eq(1, remote.Holders.Count);
                Check.Eq(id, remote.Holders[owner]);
                Console.WriteLine("HOST 127.0.0.1:{0} round={1} tick={2} holders={3} slot={4} target={5}",
                    Host.Port, local.RoundId, local.Tick, local.Holders.Count, owner, local.Holders[owner]);
                Console.WriteLine("PEER slot={0} round={1} tick={2} holders={3} slot={4} target={5}",
                    Guest.Slot, remote.RoundId, remote.Tick, remote.Holders.Count, owner, remote.Holders[owner]);
            }
        }

        private static void TwoEndpointsReachTheSameTarget(bool handle)
        {
            using (var pair = new Pair())
            {
                var target = handle ? pair.Game.Cart.Handle : pair.Game.Passenger(0).Position;
                string id = handle ? "cart" : "A";
                if (!handle)
                {
                    pair.Step(pair.Reach(0, target), pair.Reach(1, target));
                    Check.Eq(0, pair.Game.Current.Holders.Count, "authority refuses remote hands beyond 2.1 m");
                }
                pair.Walk(0, target.X, target.Y + 1);
                pair.Walk(1, target.X, target.Y + 1);
                // Guest frame has reached the host before the local press. Same step still favours slot zero.
                var guestPress = pair.Reach(1, target);
                pair.Step(pair.Reach(0, target), guestPress);
                pair.AssertOwner(0, id);
                var release = pair.Intent(0);
                release.GrabReleased = true;
                pair.Step(release);
                Check.Eq(0, pair.Game.Current.Holders.Count);
                pair.Step(null, pair.Reach(1, target));
                pair.AssertOwner(1, id);
                pair.Step(pair.Reach(0, target));
                pair.AssertOwner(1, id);
                pair.Guest.Dispose();
                pair.Wait(() => pair.Host.Count == 1, "disconnect");
                var takeover = pair.Host.Tick(pair.Reach(0, target));
                Check.Eq(id, takeover.Holders[0], "free the hand before processing host input");
                Check.Eq(1750, takeover.ExtraTicks);
                Check.Eq(1750, pair.Host.Tick().ExtraTicks, "one departure only");
            }
        }

        private static void FurnitureBlocksAGuestHandAtCloseRange()
        {
            using (var pair = new Pair())
            {
                pair.Walk(0, 12, 12);
                pair.Step(pair.Reach(0, pair.Game.Passenger(0).Position));
                pair.Walk(0, 11.85, 10);
                for (int i = 0; i < 45; ++i) pair.Step();
                var drop = pair.Intent(0);
                drop.GrabReleased = true;
                pair.Step(drop);
                pair.Walk(1, 9.1, 11.4);
                var target = pair.Game.Passenger(0).Position;
                var p = pair.Game.Player(1).Position;
                Check.Eq(true, p.DistanceTo(target) < 2.1);
                Check.Eq(false, OfficeLayout.Visible(p, target));
                pair.Step(null, pair.Reach(1, target));
                Check.Eq(0, pair.Game.Current.Holders.Count, "desk blocks guest hand");
            }
        }

        private static void VersionsCapacityAndSlotCompactionAreEnforcedOverTcp()
        {
            using (var host = Listen(Next))
            {
                var content = new Session(Csv, Next);
                foreach (var bad in new[] { new Session(Csv),
                    new Session(Candidate, Next) })
                using (var guest = Connect(host, bad))
                {
                    Until(() => guest.Closed, () => { guest.Pump(); host.Pump(); }, "reject mismatch");
                    Check.Eq(true, guest.Refused);
                    Check.Eq(1, host.Count);
                }
                using (var a = Connect(host, content))
                using (var b = Connect(host, content))
                using (var c = Connect(host, content))
                {
                    Action pump = () => { a.Pump(); b.Pump(); c.Pump(); host.Pump(); };
                    Until(() => a.Joined && b.Joined && c.Joined && a.Count == 4, pump, "four slots");
                    Check.Eq(14, (1 << a.Slot) | (1 << b.Slot) | (1 << c.Slot), "unique remote slots 1-3");
                    using (var extra = Connect(host, content))
                    {
                        Until(() => extra.Closed, () => { extra.Pump(); pump(); }, "full");
                        Check.Eq(true, extra.Refused);
                    }
                    var middle = a.Slot == 2 ? a : b.Slot == 2 ? b : c;
                    var last = a.Slot == 3 ? a : b.Slot == 3 ? b : c;
                    var first = a.Slot == 1 ? a : b.Slot == 1 ? b : c;
                    middle.Dispose();
                    Until(() => last.Slot == 2 && first.Count == 3, pump, "pack open slots");
                    first.SetReady(true);
                    last.SetReady(true);
                    Until(() => host.ReadyToOpen, pump, "everyone ready");
                    Check.Eq(true, host.Open(77));
                    using (var late = Connect(host, content))
                    {
                        Until(() => late.Closed, () => { late.Pump(); pump(); }, "locked after opening");
                        Check.Eq(true, late.Refused);
                    }
                    Check.Eq(3, host.Bridge.Simulation.Current.Connected.Count);
                    host.Dispose();
                    Until(() => first.Closed && last.Closed, pump, "host left");
                    Check.Eq(OffDuty.Rules.RoundEnd.HostLeft, host.Bridge.Simulation.Current.Reason);
                }
            }
        }

        private static void BadSamplesCannotMoveAnotherPlayerOrConsumeSequenceNumbers()
        {
            var bridge = new HostBridge(new Route(players: 2).Sim);
            var valid = new PlayerIntent(42, 1, 0) { Forward = 1 };
            Check.Eq(false, bridge.Submit(0, 0, valid), "wrong owner");
            Check.Eq(false, bridge.Submit(1, 1, valid), "wrong envelope sequence");
            Check.Eq(false, bridge.Submit(2, 0, new PlayerIntent(42, 2, 0)), "no such player");
            Check.Eq(false, bridge.Submit(-1, 0, new PlayerIntent(42, -1, 0)));
            Check.Eq(false, bridge.Submit(1, -1, new PlayerIntent(42, 1, -1)));
            Check.Eq(false, bridge.Submit(1, 90, new PlayerIntent(41, 1, 90)), "expired round");
            foreach (var bad in new[] {
                new PlayerIntent(42, 1, 1) { Strafe = 1.01 },
                new PlayerIntent(42, 1, 1) { Forward = double.NaN },
                new PlayerIntent(42, 1, 1) { PitchDelta = double.PositiveInfinity },
                new PlayerIntent(42, 1, 1) { YawDelta = 6.3 },
                new PlayerIntent(42, 1, 1) { Target = "A", GrabPressed = true, GrabHeld = true },
                new PlayerIntent(42, 1, 1) { GrabPressed = true, GrabReleased = true },
                new PlayerIntent(42, 1, 1) { GrabReleased = true, GrabHeld = true }
            }) Check.Eq(false, bridge.Submit(1, 1, bad), "invalid controls");

            Check.Eq(true, bridge.Submit(1, 0, valid));
            Check.Eq(false, bridge.Submit(1, 0, valid), "duplicate sequence");
            bridge.Tick();
            Route.Near(14, bridge.Simulation.Player(0).Position.Y, "host untouched");
            Route.Near(13.91, bridge.Simulation.Player(1).Position.Y);
            Check.Eq(true, bridge.Submit(1, 2, new PlayerIntent(42, 1, 2)));
            Check.Eq(false, bridge.Submit(1, 1, new PlayerIntent(42, 1, 1)), "out of order");
            Check.Eq(1, bridge.Pending(1));
        }

        private static void AShortClickSpansTwoStepsAndLookNeverRepeats()
        {
            var game = new Route(players: 2);
            game.Walk(11, 12, 1);
            var bridge = new HostBridge(game.Sim);
            var press = game.Reach(game.Sim.Passenger(0).Position, 1);
            var release = new PlayerIntent(42, 1, press.Sequence + 1) { GrabReleased = true };
            Check.Eq(true, bridge.Submit(1, press.Sequence, press));
            Check.Eq(true, bridge.Submit(1, release.Sequence, release));
            Check.Eq("A", bridge.Tick().Holders[1]);
            Check.Eq(0, bridge.Tick().Holders.Count);
            Check.Eq(0, bridge.Tick().Holders.Count, "no replay on idle");
            Route.Near(-Math.PI / 2, game.Sim.Player(1).Yaw);
        }

        private static void BurstsCannotGrowTheInputQueueIndefinitely()
        {
            var bridge = new HostBridge(new Route(players: 2).Sim);
            for (int i = 0; i < 5000; ++i) bridge.Submit(1, i, new PlayerIntent(42, 1, i) { Forward = 1 });
            Check.Eq(true, bridge.Pending(1) > 0 && bridge.Pending(1) <= 16, "bounded backlog");
            bridge.Tick();
            Route.Near(13.91, bridge.Simulation.Player(1).Position.Y, "burst still moves only one step");
            Check.Eq(0, bridge.Pending(1), "ordinary samples coalesce");
            bridge.Tick();
            Route.Near(13.91, bridge.Simulation.Player(1).Position.Y, "no backlog of stale movement");
        }

        private static void OnlyMatchingContentCanTakeAnOpenSlot()
        {
            var lobby = new Session(Csv, Next);
            var same = new Session(Csv, Next);
            var edited = new Session(Candidate, Next);
            var release = new Session(Csv);
            Check.Eq(1, lobby.Count, "first slot belongs to host");
            Check.Eq(release.ContentHash, same.ContentHash, "content digest excludes version and draw");
            Check.Eq(false, lobby.Join(release.Revision, release.ContentHash), "version");
            Check.Eq(false, lobby.Join(edited.Revision, edited.ContentHash), "edited data");
            Check.Eq(1, lobby.Count, "a refusal must not consume a slot");
            for (int i = 1; i <= 3; ++i)
                Check.Eq(true, lobby.Join(same.Revision, same.ContentHash), "admit identical data");
            Check.Eq(false, lobby.Join(same.Revision, same.ContentHash), "fifth player");
            Check.Eq(4, lobby.Count);
            var game = lobby.Open(92);
            Check.Eq(4, game.Current.Connected.Count);
            Check.Eq(7, game.Current.Total);
            Check.Eq(5250, game.Current.Remaining);
            release.Open(93);
            Check.Eq(false, release.Join(release.Revision, release.ContentHash), "locked at opening");
        }

        private static void MalformedRevisionsCannotAdvertiseAValidTable()
        {
            foreach (string revision in new[] { null, "", " 0.2", "0.2\n", "0.2|2", "0.2试验", ".2" })
            {
                try { new Session(Candidate, revision); }
                catch (FormatException) { continue; }
                throw new Exception("Invalid revision admitted: " + revision);
            }
            string longest = new string('x', 32);
            var boundary = new Session(Candidate, longest);
            Check.Eq(true, boundary.Join(longest, boundary.ContentHash));
            try { new Session(Candidate, longest + "x"); }
            catch (ArgumentOutOfRangeException)
            {
                Console.WriteLine("Rejected eight invalid versions, matching 32-byte revision admitted");
                return;
            }
            throw new Exception("Version too long for v3 handshake admitted");
        }
    }
}
