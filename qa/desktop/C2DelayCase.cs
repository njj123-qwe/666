using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;
using Player = OffDuty.Desktop.Tests.C1ProcessCase.Player;

namespace OffDuty.Desktop.Tests
{
    // One production GameFlow per hidden process. Input travels over game TCP.
    // The test pipe carries key events and observations for comparison only.
    internal static class C2DelayCase
    {
        private sealed class Trial : IDisposable
        {
            private readonly Player host;
            private readonly int players;
            private readonly string label;
            private readonly List<C2Cable> links = new List<C2Cable>();
            private readonly List<string> history = new List<string>();
            private readonly int[] lastSeen = { -1, -1, -1, -1 };
            private GameFlow Game { get { return host.Game; } }
            private OfficeSimulation Sim { get { return Game.Session.Simulation; } }
            private Snapshot State { get { return Sim.Current; } }
            private int time, updates, views, lag, handoff, differences;
            private double handoffReal;
            private int x, right, buttons, veto;

            internal Trial(Player user, int count, int number)
            {
                host = user;
                players = count;
                label = players + "p-r" + number;
                try
                {
                    Check.That(Game.Host(IPAddress.Loopback, 0), "Cannot host");
                    for (int i = 1; i < players; ++i)
                    {
                        var link = new C2Cable(Game.Room.Port, i, number, PumpLobby);
                        links.Add(link);
                        var timer = Stopwatch.StartNew();
                        while (Game.Room.Count != i + 1 || !Game.Room.ReadyToOpen)
                        {
                            PumpLobby();
                            Check.That(timer.ElapsedMilliseconds < 3500, "Room setup timed out");
                        }
                        link.Process.ExpectReady(i);
                    }
                    foreach (var link in links) link.Lobby();
                    Check.That(Game.Session.Shift == null && Game.Room.Frame == null, "pre-open reveal");
                    C1Case.Press(Game, Keys.Enter);
                    Check.That(Game.Playing && State.RoundId == number && State.Tick == 0, "fresh closed-door draw");
                    Publish();
                }
                catch { Dispose(); throw; }
            }

            private void PumpLobby()
            {
                foreach (var ch in links) ch.Lobby();
                Game.Advance(TimeSpan.Zero);
            }

            private void Publish()
            {
                Check.That(State.Tick == history.Count, "clock drift");
                history.Add(Observe(Game));
                foreach (var ch in links) ch.FromHost(time);
            }

            private void See(C2Cable link, string actual)
            {
                if (actual == "door")
                {
                    Check.That(time <= 150, "late opening");
                    return;
                }
                int tick = int.Parse(actual.Substring(0, actual.IndexOf(' ')));
                Check.That(tick >= lastSeen[link.Slot] && tick < history.Count, "out-of-order guest frame " + actual);
                if (actual != history[tick] && ++differences == 1)
                    Console.WriteLine(label + " seat " + link.Slot + " mismatch: " + history[tick] + " vs " + actual);
                if (tick != lastSeen[link.Slot]) ++views;
                ++updates;
                lag = Math.Max(lag, State.Tick - tick);
                lastSeen[link.Slot] = tick;
            }

            // Guest frames run 10 ms after host frames. The 50 ms one-way
            // delay lands on a receiving 20 ms boundary in each direction.
            private void Step()
            {
                time += 10;
                foreach (var link in links)
                {
                    if (!link.Active) continue;
                    link.ToGuest(time);
                    string motion = link.Slot == 1 ? x + " 0 0 " + right + " " : "0 0 0 0 ";
                    link.Process.Ask("step " + motion + ((link.Slot == 1 ? buttons : 0) | (link.Slot == veto ? 8 : 0)));
                }
                x = veto = 0;
                foreach (var link in links)
                {
                    if (!link.Active) continue;
                    See(link, link.Process.Read());
                    link.FromGuest(time);
                }
                time += 10;
                foreach (var link in links) link.ToHost(time);
                Game.Advance(C2Room.Tick);
                host.Mix();
                Publish();
            }

            private void Rest(int n)
            {
                for (int i = 0; i < n; ++i) Step();
            }

            private void Photo(string name)
            {
                string key = label + "-" + name;
                foreach (var link in links)
                    if (link.Active) link.Process.Ask("photo " + key);
                Console.WriteLine("HOST " + host.Report(key, true));
                foreach (var link in links)
                    if (link.Active) Console.WriteLine("GUEST " + (link.Slot + 1) + " " + link.Process.Read());
            }

            private static int Turn(PlayerBody player, PlanPoint point)
            {
                var d = point - player.Position;
                double yaw = Math.Atan2(d.X, -d.Y) - player.Yaw;
                return (int)Math.Round(Math.Atan2(Math.Sin(yaw), Math.Cos(yaw)) / .0025);
            }

            private void Relay(int fault)
            {
                Rest(15);
                x = (int)Math.Round(-Sim.Player(1).Yaw / .0025);
                right = 1;
                Rest(12);
                right = 0;
                Rest(12);
                Check.That(Sim.Player(1).Position.X > 12 && Sim.Player(1).Focus.CanRecover, "guest did not move to cart");
                if (fault == 0)
                {
                    buttons = 16;
                    Rest(60);
                    buttons = 0;
                    Rest(16);
                    Check.That(Sim.Cart.RecoveryCooldown > 0, "delayed 60-sample R missed");
                    return;
                }
                x = Turn(Sim.Player(1), Sim.Cart.Handle);
                buttons = 1;
                Rest(20);
                Check.That(State.Holders.ContainsKey(1) && State.Holders[1] == "cart", "guest did not pick up cart");
                Photo("before");
                int lostAt = time;
                var clock = Stopwatch.StartNew();
                links[0].Disconnect(time, fault == 1);
                while (State.Connected.Contains(1) && time - lostAt < 2000) Step();
                Check.That(!State.Holders.ContainsKey(1) && State.Connected.Count == players - 1 &&
                    State.Need == players + 2 && State.ExtraTicks == (players == 2 ? 1750 : 750), "wrong handoff");
                Check.That(Game.Room.DepartureNotice.Contains(fault == 1 ? "离开" : "掉线"), "wrong departure " +
                    Game.Room.DepartureNotice);
                Game.Look(Turn(Sim.Player(0), Sim.Cart.Handle), 0);
                Game.Key(Keys.LButton, true);
                Step();
                handoff = time - lostAt;
                handoffReal = clock.Elapsed.TotalMilliseconds;
                Check.That(State.Holders.ContainsKey(0) && State.Holders[0] == "cart" && handoff <= 2000 &&
                    handoffReal <= 2000, "host takeover failed");
                Rest(30);
                Photo("retaken");
                Game.Key(Keys.LButton, false);
                Step();
                Check.That(State.Holders.Count == 0, "cart not released");
                Console.WriteLine("{0} {1} takeover game ms={2}, measured ms={3:F2}", label,
                    fault == 1 ? "left" : "link lost", handoff, handoffReal);
            }

            private void Proposal()
            {
                bool solo = State.Connected.Count <= 1;
                Game.Key(Keys.E, true);
                Rest(50);
                Game.Key(Keys.E, false);
                if (solo) Check.That(State.Reason == RoundEnd.ClockOut && State.VoteRemaining == 0, "solo-after-disconnect should finish without vote");
                else Check.That(State.VoteRemaining == 150, "missing vote");
            }

            private void VerifyEnd()
            {
                // Flush both links after the real final host step, with no
                // extra movement or gameplay ticks at any endpoint.
                for (int i = 0; i < 10; ++i)
                {
                    time += 10;
                    foreach (var link in links)
                    {
                        if (!link.Active) continue;
                        link.ToGuest(time);
                        link.Process.Ask("drain");
                        See(link, link.Process.Read());
                    }
                    time += 10;
                    foreach (var link in links) link.ToHost(time);
                    Game.Advance(TimeSpan.Zero);
                }
                foreach (var link in links)
                    if (link.Active) Check.That(lastSeen[link.Slot] == State.Tick, "guest did not see final stamp");
                Photo("results");
            }

            internal int Run(int fault, RoundEnd goal, StreamWriter log, int previousTrip = 0)
            {
                Relay(fault);
                var trip = new C2Trip(Game, Step);
                trip.ReachPanel();
                Check.That(State.Incident.Target != null && State.Points == State.Need * 100, "no incident or quota");
                int backup = 0;
                foreach (var link in links) if (link.Active) backup = link.Slot;
                if (backup != 0)
                {
                    Proposal();
                    Rest(45);
                    if (fault == 2) Photo("vote");
                    Rest(93);
                    veto = backup;
                    for (int i = 0; i < 12 && State.CooldownRemaining == 0; ++i) Step();
                    Check.That(State.CooldownRemaining == 250, "delayed Q failed");
                    Rest(250);
                }
                int lastTrip = 0;
                if (goal == RoundEnd.ClockOut) { Proposal(); if (State.VoteRemaining > 0) Rest(150); }
                else if (goal == RoundEnd.Timeout) Rest(State.Remaining);
                else
                {
                    // Measure the first real route, then wait at the panel in
                    // the later game so its last stamp meets the bell exactly.
                    if (previousTrip > 0) Rest(State.Remaining - previousTrip);
                    int start = State.Tick;
                    trip.LastTrip();
                    lastTrip = State.Tick - start;
                    if (previousTrip > 0)
                    {
                        Check.That(State.Remaining == 0 && State.Stamped.Count == 1,
                            "late delivery missed the bell by " + State.Remaining);
                        Console.WriteLine("{0} final stamp at zero on {1}, {2} points", label, State.Tick, State.Points);
                    }
                }
                Check.That(State.Reason == goal && State.Passed && State.Recordable == (fault == 0),
                    "unexpected finish " + State.Reason);
                VerifyEnd();
                int total = links.Sum(ch => ch.Messages), retry = links.Sum(ch => ch.Retries);
                Check.That(retry > 0 && Math.Abs(total / 50.0 - retry) < links.Count * 2, "wrong retry fraction");
                log.WriteLine(string.Join(",", label, players, fault, State.Tick, State.Incident.Hazard,
                    State.Incident.Target, State.Incident.StartTick, string.Join("+", State.Delivered),
                    State.Points, State.Reason, State.ExtraTicks, State.Connected.Count, total, retry, updates,
                    views, lag, handoff, Math.Ceiling(handoffReal), differences));
                Check.That(differences == 0, "observed " + differences + " mismatched states");
                foreach (var link in links) link.Process.Ask("end");
                foreach (var link in links) link.Process.Finish();
                C1Case.Press(Game, Keys.Escape);
                Check.That(Game.Page == GamePage.Door && Game.Room == null, "old room survived");
                return lastTrip;
            }

            public void Dispose()
            {
                foreach (var link in links) link.Dispose();
            }
        }

        public static void Run()
        {
            using (var player = new Player(0, true))
            using (var log = new StreamWriter("C2-runs.csv") { AutoFlush = true })
            {
                Console.WriteLine("HOST pid " + Process.GetCurrentProcess().Id);
                log.WriteLine("round,players,fault,tick,hazard,target,trigger,delivered,points,reason,bonus," +
                    "survivors,frames,retries,compared,unique_views,max_lag_steps,handoff_game_ms,handoff_wall_ms_upper,differences");
                int number = 0;
                foreach (int players in new[] { 2, 4 })
                {
                    int lastTrip = 0;
                    foreach (RoundEnd reason in new[] { RoundEnd.ClockOut, RoundEnd.AllHome, RoundEnd.Timeout,
                        RoundEnd.ClockOut, RoundEnd.AllHome })
                    {
                        ++number;
                        int fault = number <= 6 ? 0 : number % 2 + 1;
                        using (var trial = new Trial(player, players, number))
                        {
                            int steps = trial.Run(fault, reason, log, lastTrip);
                            if (steps > 0) lastTrip = steps;
                        }
                    }
                }
                // With only two players, a disappearing guest has no final
                // view. Measure that extra run outside the ten comparisons.
                using (var trial = new Trial(player, 2, ++number)) trial.Run(2, RoundEnd.ClockOut, log);
                Console.WriteLine("PASS 10 paired delayed runs and one surviving host, no mismatches");
            }
        }

        internal static string Observe(GameFlow game)
        {
            if (game.Room == null) throw new Exception("Unexpected departure " + game.Notice);
            if (game.Room.Frame == null) return "door";
            var frame = game.Room.Frame;
            var s = frame.State;
            string held = string.Join(",", s.Holders.OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value));
            return s.Tick + " " + s.RoundId + " " + s.Points + " " + s.Reason + " " + s.ExtraTicks +
                " " + s.Incident.Hazard + "/" + s.Incident.Target + "@" + s.Incident.StartTick +
                " " + string.Join(",", frame.Riders.Select(p => p.Id)) + " " + string.Join(",", s.Delivered) +
                " " + s.Need + " " + frame.Effects.Gear + " " + string.Join(",", s.Connected) +
                " " + held + " " + string.Join(",", s.Seats) + " " + s.VoteRemaining + " " + s.CooldownRemaining;
        }
    }
}
