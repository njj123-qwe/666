using System;
using System.Net;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class C1PaceCase
    {
        private static GameFlow Make(OfficeAssets assets)
        {
            return new GameFlow(new Deck(assets.Roster, 57), new PlayerProfile(null), new GameMixer(assets), assets.Csv);
        }

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            int bad = 0;
            foreach (var pair in new[] {
                new[] {67, 8, 0}, new[] {33, 25, 16}, new[] {50, 33, 0}, new[] {17, 67, 0},
                new[] {16, 17, 0}, new[] {16, 33, 1}, new[] {33, 16, 7}, new[] {67, 50, 0} })
            foreach (bool recovery in new[] { true, false })
                if (!Trial(assets, pair[0], pair[1], pair[2], recovery)) ++bad;
            Check.That(bad == 0, "walk or hold interrupted by presentation cadence " + bad);
            foreach (int duration in new[] { 50, 59, 60 }) Silence(assets, duration);
        }

        private static OfficeSimulation Open(GameFlow host, GameFlow guest)
        {
            Check.That(host.Host(IPAddress.Loopback, 0), "host");
            Check.That(guest.Join(IPAddress.Loopback, host.Room.Port), "connect");
            C1Case.Wait(host, guest, () => guest.Page == GamePage.Room);
            C1Case.Press(guest, Keys.Enter);
            C1Case.Wait(host, guest, () => host.Room.ReadyToOpen);
            C1Case.Press(host, Keys.Enter);
            C1Case.Wait(host, guest, () => guest.Playing);
            var sim = host.Session.Simulation;
            guest.Look((int)Math.Round(-sim.Player(1).Yaw / .0025), 0);
            return sim;
        }

        private static bool Trial(OfficeAssets assets, int hostMs, int guestMs, int phase, bool recovery)
        {
            using (var host = Make(assets))
            using (var guest = Make(assets))
            {
                var sim = Open(host, guest);
                int lastGuest = 0, high = 0, cool = 0;
                for (int t = 1; t <= 2800; ++t)
                {
                    if ((t + phase) % guestMs == 0)
                    {
                        guest.Advance(TimeSpan.FromMilliseconds(t - lastGuest));
                        lastGuest = t;
                    }
                    if (t % hostMs == 0) host.Advance(TimeSpan.FromMilliseconds(hostMs));
                    if (t == 100 && recovery) guest.Key(Keys.D, true);
                    if (t == 300 && recovery) guest.Key(Keys.D, false);
                    if (t == 500 || t == 2100) guest.Key(recovery ? Keys.R : Keys.W, t == 500);
                    cool = Math.Max(cool, sim.Cart.RecoveryCooldown);
                    high = Math.Max(high, sim.Player(1).RecoveryTicks);
                }
                double distance = 14 - sim.Player(1).Position.Y;
                Console.WriteLine("h={0} g={1} phase={2} {3} m={4:F3} progress={5} cooling={6}",
                    hostMs, guestMs, phase, recovery ? "R" : "W", distance, high, cool);
                return recovery ? cool > 0 : Math.Abs(distance - 7.2) < .20;
            }
        }

        private static void Silence(OfficeAssets assets, int duration)
        {
            using (var host = Make(assets))
            using (var guest = Make(assets))
            {
                var sim = Open(host, guest);
                guest.Key(Keys.D, true);
                C1Case.RunSteps(host, guest, 10);
                guest.Key(Keys.D, false);
                guest.Key(Keys.R, true);
                C1Case.RunSteps(host, guest, duration);
                W4InputCase.Wait(host, 100);
                Check.That((duration == 60) == (sim.Cart.RecoveryCooldown > 0), "silence after " + duration);
                Check.That(sim.Player(1).RecoveryTicks == 0, "stale key stuck");
                Console.WriteLine("Silent for 2s after {0} real R samples, cooling={1}", duration, sim.Cart.RecoveryCooldown);
            }
        }
    }
}
