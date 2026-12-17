using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class LanRoomCase
    {
        private static readonly string Csv = File.ReadAllText("../../Rules/Content/shifts.csv");

        public static void Run()
        {
            AddressGate();
            foreach (bool cart in new[] { false, true })
            foreach (int before in new[] { 1, 4, 8 })
                LiveContest(cart, before);
            HandDoesNotSkipButtonReleases();
            RealRoom();
            BufferedMotion();
            LastPlayerReadsReceiptAfterTheOthersReturn();
            GuestWaitsWithAFreeSlot();
        }

        private static void AddressGate()
        {
            IPEndPoint ep;
            foreach (string address in new[] { "localhost:33", "10.1:7777", "10.1.1.2:0", "127.1.1.1:-4",
                "127.0.0.1:65536", "127.0.0.1:33/a", "172.32.0.1:20", "0177.0.0.1:33", "8.8.8.8:1",
                "0.0.0.0:123", "192.168.3.8", "192.168.3.8:12.34", "0x7f.0.0.1:3" })
                Check.Eq(false, LanAddress.TryRead(address, out ep), address);
            foreach (string address in new[] { "127.0.0.1:33", " 192.168.1.4:54321 ", "10.5.0.23:8800", "172.16.0.4:42" })
            {
                Check.Eq(true, LanAddress.TryRead(address, out ep));
                Check.Eq(address.Trim(), ep.ToString());
            }
        }

        private static void Wait(LanRoom host, LanRoom guest, Func<bool> test)
        {
            var clock = Stopwatch.StartNew();
            do
            {
                guest.Pump();
                host.Pump();
                guest.Pump();
                Check.Eq(false, guest.Closed, "room disconnected during sync");
                if (clock.ElapsedMilliseconds > 2000) throw new Exception("room timeout");
            } while (!test());
        }

        private static void LiveContest(bool cart, int before)
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 171));
            var content = new Session(Csv);
            using (var host = LanRoom.Host(content, local, IPAddress.Loopback, 0))
            using (var low = LanRoom.Join(content, IPAddress.Loopback, host.Port))
            {
                Wait(host, low, () => low.Joined);
                low.ToggleReady();
                Wait(host, low, () => host.ReadyToOpen);
                using (var high = LanRoom.Join(content, IPAddress.Loopback, host.Port))
                {
                    Wait(host, high, () => high.Joined);
                    high.ToggleReady();
                    Wait(host, high, () => host.ReadyToOpen);
                    Check.Eq(true, host.Open());
                    Wait(host, low, () => low.Frame != null);
                    Wait(host, high, () => high.Frame != null);
                    var sim = local.Simulation;
                    long round = sim.Current.RoundId;
                    int approach = cart ? 12 : 20;
                    for (int i = 1; i <= approach; ++i)
                    {
                        foreach (var guest in new[] { low, high })
                        {
                            int slot = guest.Slot;
                            guest.Step(new PlayerIntent(round, slot, i) {
                                YawDelta = -sim.Player(slot).Yaw, Forward = cart ? 0 : 1, Strafe = cart ? 1 : -1
                            });
                        }
                        host.Step(new PlayerIntent(round, 0, i));
                    }

                    string id = cart ? "cart" : "A";
                    var target = cart ? sim.Cart.Handle : sim.Passenger(0).Position;
                    var origin = sim.Player(1).Position;
                    double look = Route.Look(origin, target);
                    // High slot's single press reaches the host first. Low slot
                    // aims in the preceding samples, presses, then looks away.
                    high.Step(new PlayerIntent(round, 2, 80) {
                        YawDelta = Route.Look(sim.Player(2).Position, target), GrabHeld = true, GrabPressed = true
                    });
                    host.Pump();
                    bool tap = before == 4;
                    int seq = 80;
                    for (int j = 0; j < before; ++j)
                        low.Step(new PlayerIntent(round, 1, seq++) {
                            YawDelta = look / before, TapMode = tap, Forward = before == 1 ? 0 : 1
                        });
                    low.Step(new PlayerIntent(round, 1, seq++) {
                        GrabHeld = true, GrabPressed = true, TapMode = tap, Forward = before == 1 ? 0 : 1
                    });
                    low.Step(new PlayerIntent(round, 1, seq++) {
                        GrabHeld = true, YawDelta = -1.65, Forward = cart ? 0 : 1, TapMode = tap
                    });
                    host.Pump();
                    host.Step(new PlayerIntent(round, 0, 80));
                    var decision = sim.Current;
                    Check.Eq(approach + 1, decision.Tick);
                    Check.Eq(1, decision.Holders.Count, "exactly one owner");
                    Check.Eq(true, decision.Holders.ContainsKey(1), "live " + id + " late after " + before + " pre-press samples");
                    Check.Eq(id, decision.Holders[1]);
                    Route.Near(look, sim.Player(1).Yaw, "only aim through the first press");
                    Route.Near(before == 1 ? 0 : .09, origin.DistanceTo(sim.Player(1).Position), "at most one movement");
                    foreach (var guest in new[] { low, high })
                    {
                        Wait(host, guest, () => guest.Frame.State.Tick == decision.Tick);
                        Check.Eq(id, guest.Frame.State.Holders[1], "the same winner reaches both guests");
                    }
                    var grabbedAt = sim.Player(1).Position;
                    host.Step(new PlayerIntent(round, 0, 81));
                    Check.Eq(id, sim.Current.Holders[1]);
                    if (!cart)
                    {
                        Route.Near(GroundMotion.Wrap(look - 1.65), sim.Player(1).Yaw, "deferred post-press look");
                        Route.Near(.052, grabbedAt.DistanceTo(sim.Player(1).Position), "one fresh post-grab hauling step");
                    }
                    var afterMove = sim.Player(1).Position;
                    low.Step(new PlayerIntent(round, 1, seq++) { GrabHeld = true, TapMode = tap });
                    low.Step(new PlayerIntent(round, 1, seq++) { GrabReleased = true, TapMode = tap });
                    host.Step(new PlayerIntent(round, 0, 82));
                    if (!cart) Route.Near(0, afterMove.DistanceTo(sim.Player(1).Position), "old motion must never replay");
                    Check.Eq(tap, sim.Current.Holders.ContainsKey(1), "first release must be timely and preserve tap mode");
                    if (tap)
                    {
                        low.Step(new PlayerIntent(round, 1, seq++) { TapMode = true });
                        low.Step(new PlayerIntent(round, 1, seq++) { TapMode = true, GrabHeld = true, GrabPressed = true });
                        host.Step(new PlayerIntent(round, 0, 83));
                        Check.Eq(0, sim.Current.Holders.Count, "second tap lets go immediately");
                    }
                    Console.WriteLine("Live three-player {0}, {1} earlier samples, winner slot 1, tap {2}", id, before, tap);
                }
            }
        }

        private static void HandDoesNotSkipButtonReleases()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 9));
            var content = new Session(Csv);
            using (var host = LanRoom.Host(content, local, IPAddress.Loopback, 0))
            using (var guest = LanRoom.Join(content, IPAddress.Loopback, host.Port))
            {
                Wait(host, guest, () => guest.Joined);
                guest.ToggleReady();
                Wait(host, guest, () => host.ReadyToOpen);
                Check.Eq(true, host.Open());
                Wait(host, guest, () => guest.Frame != null);
                var sim = local.Simulation;
                long round = host.Frame.State.RoundId;
                bool use;
                for (int i = 1; i <= 69; ++i)
                {
                    guest.Step(new PlayerIntent(round, 1, i) {
                        YawDelta = -sim.Player(1).Yaw, Strafe = i <= 10 ? 1 : 0, RecoverHeld = i > 10
                    });
                    host.Step(new PlayerIntent(round, 0, i));
                }
                Check.Eq(59, sim.Player(1).RecoveryTicks);
                // R is released just before a hand action. The next R must
                // start a new charge. E has two presses and a real release.
                guest.Step(new PlayerIntent(round, 1, 70) { UseHeld = true });
                guest.Step(new PlayerIntent(round, 1, 71) { RecoverHeld = true });
                guest.Step(new PlayerIntent(round, 1, 72) {
                    UseHeld = true, RecoverHeld = true, GrabPressed = true, GrabHeld = true,
                    YawDelta = Route.Look(sim.Player(1).Position, sim.Cart.Handle)
                });
                for (int tick = 0; tick < 3; ++tick)
                {
                    host.Step(new PlayerIntent(round, 0, 70 + tick));
                    Check.Eq("cart", sim.Current.Holders[1], "the hand must not wait behind button changes");
                    sim.LastInputSequence(1, out use);
                    Check.Eq(tick != 1, use, "E press / release / press on tick " + tick);
                    Check.Eq(0, sim.Cart.RecoveryCooldown, "R release cannot complete an old charge");
                    Check.Eq(tick, sim.Player(1).RecoveryTicks, "R restart tick " + tick);
                }
                Console.WriteLine("A grab coexists with E down-up-down, R release at 59 and two new charge steps");
            }
        }

        private static void RealRoom()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 171));
            var content = new Session(Csv);
            using (var host = LanRoom.Host(content, local, IPAddress.Loopback, 0))
            using (var guest = LanRoom.Join(content, IPAddress.Loopback, host.Port))
            {
                Wait(host, guest, () => guest.Joined);
                Check.Eq(null, host.Frame);
                Check.Eq(null, guest.Frame);
                Check.Eq(null, local.Shift);
                Check.Eq(false, host.Open());
                guest.ToggleReady();
                Wait(host, guest, () => host.ReadyToOpen);
                guest.ToggleReady();
                Wait(host, guest, () => !host.ReadyToOpen);
                host.ToggleReady();
                Wait(host, guest, () => guest.ReadyMask == 0);
                guest.ToggleReady();
                Wait(host, guest, () => host.ReadyMask == 2);
                Check.Eq(false, host.Open());
                host.ToggleReady();
                Wait(host, guest, () => guest.ReadyMask == 3);
                Check.Eq(true, host.Open());
                Wait(host, guest, () => guest.Frame != null);
                long round = host.Frame.State.RoundId;
                string first = local.Shift.Hazard;
                Check.Eq("", guest.Frame.State.Incident.Hazard);
                Check.Eq(local.Simulation.Player(1), guest.Frame.People[1]);
                Check.Eq(false, guest.Open());
                Check.Eq(false, guest.Rematch());
                var before = guest.Frame.People[1];
                for (int i = 1; i <= 5; ++i)
                    guest.Step(new PlayerIntent(round, 1, i) { Forward = 1, YawDelta = i == 1 ? -before.Yaw : 0 });
                guest.Pump();
                // Unconfirmed local aim feels immediate. Confirmed state must not change.
                Route.Near(0, guest.View.People[1].Yaw);
                Check.Eq(before, guest.Frame.People[1]);
                for (int i = 1; i <= 20; ++i)
                {
                    host.Step(new PlayerIntent(round, 0, i));
                    guest.Pump();
                }
                Wait(host, guest, () => guest.Frame.State.Tick == 20);
                Route.Near(13.55, local.Simulation.Player(1).Position.Y, "five samples then silence");
                Route.Near(13.55, guest.Frame.People[1].Position.Y, "five confirmed samples");
                for (int i = 21; i <= 7250; ++i)
                {
                    guest.Step(new PlayerIntent(round, 1, i));
                    host.Step(new PlayerIntent(round, 0, i));
                    guest.Pump();
                }
                Wait(host, guest, () => guest.Summary != null);
                Check.Eq(7250, guest.Summary.Ticks);
                Check.Eq(host.Summary.Story, guest.Summary.Story);
                Check.Eq(SessionStage.Results, local.Stage);
                Check.Eq(true, guest.Rematch());
                Check.Eq(null, guest.Frame);
                Check.Eq(true, host.Rematch());
                Wait(host, guest, () => guest.ReadyMask == 1);
                guest.ToggleReady();
                Wait(host, guest, () => host.ReadyToOpen);
                Check.Eq(true, host.Open());
                Wait(host, guest, () => guest.Frame != null);
                Check.Eq(false, first == local.Shift.Hazard, "persistent host deck");
                Check.Eq(round + 1, guest.Frame.State.RoundId);
                Check.Eq(0, guest.Frame.State.Tick);
                Check.Eq(null, guest.Summary);
                Check.Eq(7250, guest.Frame.State.Remaining);
                guest.Step(new PlayerIntent(round, 1, 20000) { Forward = 1 });
                host.Step(new PlayerIntent(round + 1, 0, 1));
                Check.Eq(14.0, local.Simulation.Player(1).Position.Y, "stale round rejected");
                Console.WriteLine("Closed door, ready toggles, timeout 7250, rematch {0} → {1}", round, round + 1);
            }
        }

        private static void BufferedMotion()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 9));
            var content = new Session(Csv);
            using (var host = LanRoom.Host(content, local, IPAddress.Loopback, 0))
            using (var guest = LanRoom.Join(content, IPAddress.Loopback, host.Port))
            {
                Wait(host, guest, () => guest.Joined);
                guest.ToggleReady();
                Wait(host, guest, () => host.ReadyToOpen);
                Check.Eq(true, host.Open());
                Wait(host, guest, () => guest.Frame != null);
                int updates = 0;
                var previous = guest.Frame;
                long round = previous.State.RoundId;
                var points = new PlanPoint[51];
                points[0] = host.Frame.People[0].Position;
                for (int tick = 1; tick <= 50; ++tick)
                {
                    host.Step(new PlayerIntent(round, 0, tick) { Strafe = 1,
                        YawDelta = tick == 1 ? -previous.People[0].Yaw : 0 });
                    points[tick] = host.Frame.People[0].Position;
                    if (tick % 5 == 0 || tick % 5 == 3)
                        Wait(host, guest, () => guest.Frame.State.Tick == tick);
                    guest.Pump(.02);
                    if (previous != guest.Frame)
                    {
                        previous = guest.Frame;
                        updates++;
                    }
                }
                Check.Eq(20, updates, "20 motion updates per second without any discrete events");
                Check.Eq(points[50], guest.Frame.People[0].Position, "authoritative movement");
                double lag = (points[50].X - guest.View.People[0].Position.X) / .09;
                Check.Eq(true, lag >= 3.99 && lag <= 5.01, "remote visual lag " + lag);
                Check.Eq(guest.Frame.State, guest.View.State, "no delay for confirmed progress");
                Console.WriteLine("50 ticks, {0} snapshots, remote motion lag {1:0.0} ticks", updates, lag);
            }
        }

        private static void LastPlayerReadsReceiptAfterTheOthersReturn()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 17));
            var content = new Session(Csv);
            using (var host = LanRoom.Host(content, local, IPAddress.Loopback, 0))
            using (var first = LanRoom.Join(content, IPAddress.Loopback, host.Port))
            {
                Wait(host, first, () => first.Joined);
                first.ToggleReady();
                Wait(host, first, () => host.ReadyToOpen);
                using (var last = LanRoom.Join(content, IPAddress.Loopback, host.Port))
                {
                    Wait(host, last, () => last.Joined);
                    last.ToggleReady();
                    Wait(host, last, () => host.ReadyToOpen);
                    Check.Eq(true, host.Open());
                    Check.Eq(2, last.Slot);
                    for (int tick = 1; tick <= 6000; ++tick)
                    {
                        host.Step(new PlayerIntent(host.Frame.State.RoundId, 0, tick));
                        first.Pump();
                        last.Pump();
                    }
                    Wait(host, last, () => last.Summary != null);
                    Check.Eq(true, host.Rematch());
                    first.Dispose();
                    Wait(host, last, () => last.Count == 2);
                    Check.Eq(2, last.Slot, "guest reading the last receipt still belongs to the old slot");
                    Check.Eq(3, last.Frame.People.Length, "retain the completed team on the receipt");
                    Check.Eq(true, last.Rematch());
                    Check.Eq(1, last.Slot, "compact only upon entering the new room");
                    Check.Eq(false, last.Ready);
                    last.ToggleReady();
                    Wait(host, last, () => host.ReadyToOpen);
                    Check.Eq(true, host.Open());
                    Wait(host, last, () => last.Frame != null);
                    Check.Eq(2, last.Frame.People.Length);
                    Check.Eq(7250, last.Frame.State.Remaining);
                    Console.WriteLine("Old three-player receipt retained until guest rejoined new two-player room");
                }
            }
        }

        private static void GuestWaitsWithAFreeSlot()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 24));
            var content = new Session(Csv);
            using (var host = LanRoom.Host(content, local, IPAddress.Loopback, 0))
            using (var middle = LanRoom.Join(content, IPAddress.Loopback, host.Port))
            {
                Wait(host, middle, () => middle.Joined);
                middle.ToggleReady();
                Wait(host, middle, () => host.ReadyToOpen);
                using (var last = LanRoom.Join(content, IPAddress.Loopback, host.Port))
                {
                    Wait(host, last, () => last.Joined);
                    last.ToggleReady();
                    Wait(host, last, () => host.ReadyToOpen);
                    Check.Eq(true, host.Open());
                    middle.Dispose();
                    Wait(host, last, () => host.Count == 2);
                    for (int tick = 1; tick <= 7250; ++tick)
                    {
                        host.Step(new PlayerIntent(host.Frame.State.RoundId, 0, tick));
                        last.Pump();
                    }
                    Wait(host, last, () => last.Summary != null);
                    Check.Eq(true, last.Rematch());
                    Check.Eq(2, last.Count);
                    Check.Eq(true, last.WaitingForHost);
                    Check.Eq(0, last.ReadyMask, "host still reading the receipt cannot appear ready");
                    Check.Eq(false, last.HasPlayer(1), "the previous occupant has left");
                    Check.Eq(true, last.HasPlayer(2), "the last player must not appear in an empty slot");
                    last.ToggleReady();
                    Check.Eq(4, last.ReadyMask);
                    Check.Eq(true, host.Rematch());
                    Wait(host, last, () => host.ReadyToOpen && last.ReadyMask == 3);
                    Check.Eq(1, last.Slot);
                    Check.Eq(true, last.HasPlayer(1));
                    Check.Eq(false, last.HasPlayer(2));
                    Console.WriteLine("Waiting guest kept sparse slot, ready followed the lobby reassignment");
                }
            }
        }
    }
}
