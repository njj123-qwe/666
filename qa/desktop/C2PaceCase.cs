using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class C2PaceCase
    {
        public static void Run()
        {
            var assets = OfficeAssets.Load();
            int missed = 0, early = 0, shortHolds = 0, falseDrops = 0;
            foreach (bool lateGuest in new[] { false, true })
            foreach (int gap in new[] { 3, 4, 5, 6, 8, 10 })
            foreach (int ticks in new[] { 59, 60, 80, 100 })
            {
                int sent = ticks - (lateGuest ? Math.Max(0, gap + 1 - 5) : 0);
                int done = Charge(assets, lateGuest, gap, ticks);
                if (sent < 60) ++shortHolds;
                if (done > 0 && (sent < 60 || done < 60)) ++early;
                if (done == 0 && sent >= 60) ++missed;
            }
            Console.WriteLine("48 R holds ({0} below 60 real samples): {1} early or invented, {2} missed",
                shortHolds, early, missed);
            foreach (bool settings in new[] { false, true })
            foreach (int gap in new[] { 16, 17, 26, 30 })
                if (!Freeze(assets, settings, gap)) ++falseDrops;
            BufferedHeartbeat(assets);
            Overload(assets);
            var elapsed = TakeOver(assets);
            Check.That(early + missed + falseDrops == 0 && elapsed <= 2000,
                "R false=" + early + " missed=" + missed + " freezes=" + falseDrops + " handoff=" + elapsed + "ms");
        }

        private static void BufferedHeartbeat(OfficeAssets assets)
        {
            using (var room = new C2Room(assets, 2))
            {
                var watch = Stopwatch.StartNew();
                // A long rendering stall on the host. A responsive guest
                // still pumps its complete heartbeats during the stall.
                while (watch.ElapsedMilliseconds < 1450)
                {
                    room.Guest.Advance(TimeSpan.Zero);
                    Thread.Sleep(40);
                }
                room.Host.Advance(C2Room.Tick);
                Check.That(room.State.Connected.Count == 2 && room.State.ExtraTicks == 0,
                    "host timed out before reading a queued heartbeat");
                Console.WriteLine("Heartbeat pending through a {0}ms host stall, both remain", watch.ElapsedMilliseconds);
            }
        }

        private static void Overload(OfficeAssets assets)
        {
            using (var room = new C2Room(assets, 3))
            {
                var guest = room.Guest;
                var where = room.Sim.Player(1).Position;
                guest.Key(Keys.W, true);
                for (int i = 0; i < 80; ++i) guest.Advance(C2Room.Tick);
                room.Step(5, 1);
                Check.That(room.State.Connected.Count == 2 && room.State.Connected.Contains(2) &&
                    !room.State.Connected.Contains(1) && room.State.ExtraTicks == 1250 &&
                    where.DistanceTo(room.Sim.Player(1).Position) == 0, "queued flood must fail closed");
                Console.WriteLine("80 unsampled W commands: rejected sender, no movement, healthy seats 0 and 2");
            }
        }

        private static int Charge(OfficeAssets assets, bool lateGuest, int gap, int ticks)
        {
            using (var room = new C2Room(assets, 2))
            {
                var sim = room.Sim;
                var guest = room.Guest;
                guest.Look((int)Math.Round(-sim.Player(1).Yaw / .0025), 0);
                guest.Key(Keys.D, true);
                room.Step(10);
                guest.Key(Keys.D, false);
                room.Step(6);
                Check.That(sim.Player(1).Focus.CanRecover, "R target");
                guest.Key(Keys.R, true);
                int trigger = 0;
                for (int i = 1; i <= ticks + 25; ++i)
                {
                    if (i == ticks + 1) guest.Key(Keys.R, false);
                    bool skip = i > 24 && i <= 24 + gap;
                    var elapsed = i == 25 + gap ? TimeSpan.FromMilliseconds(20 * (gap + 1)) : C2Room.Tick;
                    if (!skip || !lateGuest) guest.Advance(lateGuest ? elapsed : C2Room.Tick);
                    if (!skip || lateGuest) room.Host.Advance(lateGuest ? C2Room.Tick : elapsed);
                    if (!skip || !lateGuest) guest.Advance(TimeSpan.Zero);
                    if (trigger == 0 && sim.Cart.RecoveryCooldown > 0) trigger = i;
                }
                Check.That(sim.Player(1).RecoveryTicks == 0 && guest.Playing, "R release or brief network stall");
                return trigger;
            }
        }

        private static bool Freeze(OfficeAssets assets, bool settings, int ticks)
        {
            using (var room = new C2Room(assets, 4))
            {
                room.Step(12);
                if (settings)
                    foreach (var game in room.Players) C1Case.Press(game, Keys.Escape, Keys.Down, Keys.Enter);
                var elapsed = Stopwatch.StartNew();
                for (int i = 1; i <= ticks; ++i)
                {
                    int wait = 20 * i - (int)elapsed.ElapsedMilliseconds;
                    if (ticks == 26 && wait > 0) Thread.Sleep(wait);
                    for (int j = 1; j < 4; ++j) room.Players[j].Advance(C2Room.Tick);
                }
                room.Host.Advance(TimeSpan.FromMilliseconds(ticks * 20));
                bool connected = room.State.Connected.Count == 4 && room.State.ExtraTicks == 0;
                Console.WriteLine("4p host late by {0}ms, elapsed={1}ms, settings={2}, connected={3}, bonus={4}",
                    ticks * 20, elapsed.ElapsedMilliseconds, settings, room.State.Connected.Count, room.State.ExtraTicks);
                if (!connected) return false;
                if (settings)
                    foreach (var game in room.Players) C1Case.Press(game, Keys.Escape, Keys.Escape);
                var start = room.Sim.Player(1).Position;
                room.Guest.Key(Keys.W, true);
                room.Step(12);
                room.Guest.Key(Keys.W, false);
                room.Step(12);
                double distance = room.Sim.Player(1).Position.DistanceTo(start);
                return room.State.ExtraTicks == 0 && room.State.Connected.Count == 4 && Math.Abs(distance - 1.08) < .02;
            }
        }

        private static long TakeOver(OfficeAssets assets)
        {
            using (var room = new C2Room(assets, 4))
            {
                room.Guest.Settings.TapMode = true;
                var point = room.Sim.Passenger(0).Position;
                for (int i = 0; i < 2; ++i)
                {
                    room.Aim(i, point);
                    room.Players[i].Key(Keys.W, true);
                    room.Step(12);
                    room.Players[i].Key(Keys.W, false);
                }
                C1Case.Press(room.Guest, Keys.LButton);
                room.Step(6);
                Check.That(room.State.Holders[1] == "A", "A not held by departing guest");
                var watch = Stopwatch.StartNew();
                int ticks = 0;
                while (room.State.Connected.Contains(1) && ++ticks < 200)
                {
                    int wait = ticks * 20 - (int)watch.ElapsedMilliseconds;
                    if (wait > 0) Thread.Sleep(wait);
                    room.Step(1, 1);
                }
                Check.That(room.State.Connected.Count == 3 && !room.State.Holders.ContainsKey(1), "tap grip not released");
                room.Aim(0, room.Sim.Passenger(0).Position);
                room.Host.Key(Keys.LButton, true);
                room.Step(1, 1);
                long elapsed = Math.Max((ticks + 1) * 20, watch.ElapsedMilliseconds);
                Check.That(room.State.Holders[0] == "A" && room.State.Need == 6 && room.State.ExtraTicks == 750,
                    "handoff state");
                Check.That(room.Host.Room.DepartureNotice.Contains("掉线") &&
                    room.Players[3].Room.DepartureNotice == room.Host.Room.DepartureNotice,
                    "survivors need the same loss notice");
                Console.WriteLine("Silent peer held A, host retook it in {0} wall ms / {1} steps", watch.ElapsedMilliseconds, ticks + 1);
                return elapsed;
            }
        }
    }
}
