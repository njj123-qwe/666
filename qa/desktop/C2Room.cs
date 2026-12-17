using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Test input adapter. One production controller per player. Never creates
    // a socket outside loopback and never uses the current user's records.
    internal sealed class C2Room : IDisposable
    {
        internal readonly GameFlow[] Players;
        internal readonly PlayerProfile[] Profiles;
        internal GameFlow Host { get { return Players[0]; } }
        internal GameFlow Guest { get { return Players[1]; } }
        internal OfficeSimulation Sim { get { return Host.Session.Simulation; } }
        internal Snapshot State { get { return Sim.Current; } }
        internal static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(20);

        internal C2Room(OfficeAssets assets, int count, string directory = null, int seed = 171)
        {
            Players = new GameFlow[count];
            Profiles = new PlayerProfile[count];
            try
            {
                for (int i = 0; i < count; ++i)
                {
                    var path = directory == null ? null : Path.GetFullPath(Path.Combine(directory, "seat" + i));
                    Profiles[i] = new PlayerProfile(path);
                    var game = Players[i] = new GameFlow(new Deck(assets.Roster, i == 0 ? seed : i),
                        Profiles[i], new GameMixer(assets), assets.Csv);
                    if (i == 0)
                    {
                        Check.That(game.Host(IPAddress.Loopback, 0), "Cannot host");
                        continue;
                    }
                    Check.That(game.Join(IPAddress.Loopback, Host.Room.Port), "Cannot join");
                    Wait(() => game.Page == GamePage.Room);
                    C1Case.Press(game, Keys.Enter);
                    Wait(() => Host.Room.ReadyToOpen && Host.Room.Count == i + 1);
                }
                C1Case.Press(Host, Keys.Enter);
                Wait(() => Array.TrueForAll(Players, game => game.Playing));
            }
            catch { Dispose(); throw; }
        }

        internal void Wait(Func<bool> done)
        {
            var clock = Stopwatch.StartNew();
            while (!done())
            {
                foreach (var game in Players) if (game != null && game.Room != null) game.Advance(TimeSpan.Zero);
                Check.That(clock.ElapsedMilliseconds <= 2000, "Room sync timed out");
            }
        }

        internal void Step(int count = 1, int absent = -1)
        {
            while (count-- > 0)
            {
                for (int i = 1; i < Players.Length; ++i)
                    if (i != absent && Players[i].Room != null) Players[i].Advance(Tick);
                Host.Advance(Tick);
                for (int i = 1; i < Players.Length; ++i)
                    if (i != absent && Players[i].Room != null) Players[i].Advance(TimeSpan.Zero);
            }
        }

        internal void Aim(int slot, PlanPoint point)
        {
            var p = Sim.Player(slot);
            var d = point - p.Position;
            var angle = Math.Atan2(d.X, -d.Y) - p.Yaw;
            Players[slot].Look((int)Math.Round(Math.Atan2(Math.Sin(angle), Math.Cos(angle)) / .0025), 0);
        }

        public void Dispose()
        {
            foreach (var game in Players) if (game != null) game.Dispose();
        }
    }
}
