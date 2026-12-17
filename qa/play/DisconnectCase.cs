using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class DisconnectCase
    {
        private static readonly string Csv = File.ReadAllText("../../Rules/Content/shifts.csv");

        public static void Run()
        {
            LastStepStamps();
            Transfer(false);
            Transfer(true);
            HostExit();
            OpeningDoesNotInheritLobbySilence();
        }

        private static void OpeningDoesNotInheritLobbySilence()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 24));
            using (var host = LanRoom.Host(new Session(Csv), local, IPAddress.Loopback, 0))
            using (var guest = LanRoom.Join(new Session(Csv), IPAddress.Loopback, host.Port))
            {
                var timer = Stopwatch.StartNew();
                while (!guest.Joined || !host.ReadyToOpen || !guest.Ready)
                {
                    guest.Pump();
                    if (guest.Joined && !guest.Ready) guest.ToggleReady();
                    host.Pump();
                    Check.Eq(true, timer.ElapsedMilliseconds < 2000, "lobby setup");
                }
                Thread.Sleep(1450);
                Check.Eq(true, host.Open());
                host.Step(new PlayerIntent(host.Frame.State.RoundId, 0, 1));
                guest.Pump();
                Check.Eq(2, host.Frame.State.Connected.Count, "first live step inherited the lobby timeout");
                Check.Eq(0, host.Frame.State.ExtraTicks);
                Check.Eq(false, guest.Closed);
                Console.WriteLine("1450ms in lobby; both present on the first step");
            }
        }

        private static void LastStepStamps()
        {
            var shift = Roster.Parse(Csv).Create("W1", "K", 4);
            var round = new Round(shift, 95);
            for (int i = 1; i <= 5250; ++i)
            {
                var frame = new Frame(95, i);
                if (i > 5200)
                    foreach (var id in shift.Ids)
                        frame.Passengers.Add(new PassengerSample(id, 12, 2, 0));
                round.Step(frame);
                if (i == 5249) Check.Eq(0, round.Current.Delivered.Count);
            }
            Check.Eq(0, round.Current.Remaining);
            Check.Eq(7, round.Current.Stamped.Count);
            Check.Eq(800, round.Current.Points);
            Check.Eq(RoundEnd.AllHome, round.Current.Reason);
            Console.WriteLine("7 stamps on tick 5250, AllHome 800");
        }

        private static void Transfer(bool cart)
        {
            var sim = new Route(players:4).Sim;
            var bridge = new HostBridge(sim);
            for (int i = 1; i <= (cart ? 12 : 20); ++i)
            {
                for (int slot = 0; slot < 2; ++slot)
                    Check.Eq(true, bridge.Submit(slot, i, new PlayerIntent(42, slot, i) {
                        Forward = cart ? 0 : 1, Strafe = cart ? 1 : 0
                    }));
                bridge.Tick();
            }
            var point = cart ? sim.Cart.Handle : sim.Passenger(0).Position;
            string target = cart ? "cart" : "A";
            Check.Eq(true, bridge.Submit(1, 21, new PlayerIntent(42, 1, 21) {
                GrabPressed = true, GrabHeld = true, YawDelta = Route.Look(sim.Player(1).Position, point)
            }));
            var before = bridge.Tick();
            Check.Eq(target, before.Holders[1]);
            bridge.Disconnect(1);
            bridge.Disconnect(1);
            Check.Eq(target, sim.Current.Holders[1], "the disconnect callback must not change physics");
            Check.Eq(true, bridge.Submit(0, 22, new PlayerIntent(42, 0, 22) {
                GrabPressed = true, GrabHeld = true, YawDelta = Route.Look(sim.Player(0).Position, point)
            }));
            var after = bridge.Tick();
            Check.Eq(750, after.ExtraTicks);
            Check.Eq(6, after.Need);
            Check.Eq(7, after.Total);
            Check.Eq(1, after.Holders.Count);
            Check.Eq(target, after.Holders[0]);
            bridge.Disconnect(1);
            Check.Eq(false, bridge.Submit(1, 23, new PlayerIntent(42, 1, 23) { GrabPressed = true, GrabHeld = true }));
            var next = bridge.Tick();
            Check.Eq(0, next.ExtraTicks - after.ExtraTicks);
            Check.Eq(before.Remaining + 748, next.Remaining);
            Check.Eq(target, next.Holders[0]);
            Console.WriteLine("4p handoff " + target + ": same tick, +750 then +0, still need 6");
        }

        private static void HostExit()
        {
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 24));
            using (var host = LanRoom.Host(new Session(Csv), local, IPAddress.Loopback, 0))
            using (var guest = LanRoom.Join(new Session(Csv), IPAddress.Loopback, host.Port))
            {
                var timer = Stopwatch.StartNew();
                Action<Func<bool>> wait = test => {
                    while (!test())
                    {
                        guest.Pump();
                        host.Pump();
                        if (timer.ElapsedMilliseconds > 2000) throw new Exception("host exit test timed out");
                    }
                };
                wait(() => guest.Joined);
                guest.ToggleReady();
                wait(() => host.ReadyToOpen);
                Check.Eq(true, host.Open());
                wait(() => guest.Frame != null);
                var sim = local.Simulation;
                host.Dispose();
                wait(() => guest.Closed);
                Check.Eq(SessionStage.Door, local.Stage);
                Check.Eq(RoundEnd.HostLeft, sim.Current.Reason);
                Check.Eq(false, sim.Current.Recordable);
                Check.Eq(RoundEnd.HostLeft, guest.Frame.State.Reason, "guest must receive HostLeft final frame");
                Check.Eq(sim.Current.Tick, guest.Frame.State.Tick, "guest HostLeft tick");
                Check.Eq(false, guest.Frame.State.Passed, "HostLeft cannot pass");
                Check.Eq(true, guest.Error.Contains("关闭"), "host deliberately closed, got " + guest.Error);
                Console.WriteLine("Host quit mid-shift: " + guest.Error);
            }
        }
    }
}
