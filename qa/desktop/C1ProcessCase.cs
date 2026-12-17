using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Windows.Forms;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // One real game process per player. Standard input carries only QA
    // keyboard levels, mouse deltas and synchronization points. Every office
    // view, ready state, rule event and result must come through game TCP.
    internal static partial class C1ProcessCase
    {
        internal sealed class ClientProcess : IDisposable
        {
            private readonly Process child;
            private readonly System.Threading.Timer watchdog;
            private readonly Stopwatch waiting = new Stopwatch();

            internal ClientProcess(int port, int slot, bool refuse, bool delayed = false, bool slowJoin = false)
            {
                var info = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,
                    "--lan-guest " + port + " " + slot + (refuse ? " old" : delayed ? " delay" : "") +
                    (slowJoin ? " slow" : "")) {
                    CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, UseShellExecute = false,
                    RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
                };
                child = Process.Start(info);
                watchdog = new System.Threading.Timer(delegate {
                    if (!child.HasExited) child.Kill();
                }, null, 90000, System.Threading.Timeout.Infinite);
            }

            internal bool Exited { get { return child.HasExited; } }

            internal void CheckLive()
            {
                if (child.HasExited) throw new Exception("Guest ended unexpectedly. " + child.StandardError.ReadToEnd());
            }

            internal void ExpectReady(int slot)
            {
                Expect("ready-" + slot);
                waiting.Restart();
            }

            // A ready QA process blocks on stdin while the next window loads.
            // Let its own controller run the real TCP lobby, without advancing
            // the game clock. Never issue a command before its ready reply.
            internal void PumpLobby()
            {
                CheckLive();
                if (!waiting.IsRunning || waiting.ElapsedMilliseconds < 50) return;
                Ask("lobby");
                Expect("ok");
                waiting.Restart();
            }

            internal void Ask(string command)
            {
                CheckLive();
                child.StandardInput.WriteLine(command);
            }

            internal string Read()
            {
                string reply = child.StandardOutput.ReadLine();
                if (reply == null) throw new Exception("Unexpected guest EOF " + child.StandardError.ReadToEnd());
                return reply;
            }

            internal void Expect(string token)
            {
                string reply = Read();
                if (reply != token) throw new Exception("Guest mismatch: expected " + token + ", got " + reply);
                if (token.Length > 3) Console.WriteLine("GUEST " + child.Id + " " + token);
            }

            internal void Finish()
            {
                Check.That(child.WaitForExit(6000), "guest exit timeout");
                Check.That(child.ExitCode == 0, "guest failed " + child.StandardError.ReadToEnd());
            }

            public void Dispose()
            {
                watchdog.Dispose();
                if (!child.HasExited) { child.Kill(); child.WaitForExit(3000); }
                child.Dispose();
            }
        }

        internal sealed class Player : IDisposable
        {
            private readonly OfficeWindow window;
            private readonly WglSurface surface;
            private readonly Canvas3D canvas;
            private readonly GameScreen screen;
            private readonly StreamWriter log;
            private readonly int slot;
            private readonly string prefix;
            private readonly short[] sound = new short[960];
            private int peak;
            internal readonly GameFlow Game;

            internal Player(int number, bool delayed = false)
            {
                slot = number;
                var assets = OfficeAssets.Load();
                window = new OfficeWindow { ShowInTaskbar = false, ClientSize = new Size(1280,720) };
                surface = new WglSurface(window);
                canvas = new Canvas3D(assets);
                screen = new GameScreen(canvas);
                prefix = delayed ? "C2-" : "C1-";
                string identity = prefix + number + "-pid" + Process.GetCurrentProcess().Id;
                log = new StreamWriter(identity + ".log", true) { AutoFlush = true };
                Game = new GameFlow(new Deck(assets.Roster, slot == 0 ? 171 : 33),
                    new PlayerProfile(Path.GetFullPath(identity)), new GameMixer(assets), assets.Csv);
                log.WriteLine("slot=" + number + " pid=" + Process.GetCurrentProcess().Id);
            }

            internal void Step(int x, int y, int forward, int right, int buttons)
            {
                Game.Look(x, y);
                Game.Key(Keys.W, forward > 0);
                Game.Key(Keys.S, forward < 0);
                Game.Key(Keys.D, right > 0);
                Game.Key(Keys.A, right < 0);
                Game.Key(Keys.LButton, (buttons & 1) != 0);
                Game.Key(Keys.Space, (buttons & 2) != 0);
                Game.Key(Keys.E, (buttons & 4) != 0);
                Game.Key(Keys.Q, (buttons & 8) != 0);
                Game.Key(Keys.R, (buttons & 16) != 0);
                Game.Advance(TimeSpan.FromMilliseconds(20));
                Mix();
            }

            internal void Mix()
            {
                Game.Mixer.Mix(sound);
                foreach (short value in sound) peak = Math.Max(peak, Math.Abs((int)value));
            }

            internal void CheckGuestLobby()
            {
                var room = Game.Room;
                log.WriteLine("Lobby slot expected={0} assigned={1} players={2} readyMask={3}",
                    slot, room.Slot, room.Count, room.ReadyMask);
                log.WriteLine("Before ready page={0} hasFrame={1}", Game.Page, room.Frame != null);
                Check.That(room.Slot == slot, "Guest slot expected " + slot + " assigned " + room.Slot);
                Check.That(room.Frame == null, "Guest " + slot + " received a frame before opening");
            }

            internal string Report(string stage, bool photo)
            {
                var game = Game;
                var frame = game.Room.Frame;
                if (slot > 0) Check.That(game.Session.Simulation == null && game.Session.Shift == null,
                    "guest cannot own a shift");
                if (photo)
                {
                    screen.Draw(1280, 720, game);
                    string name = prefix + "p" + (slot + 1) + "-" + stage + ".png";
                    using (var frameImage = FrameCapture.Read(window, name))
                    {
                        if (stage == "4p-r1-open")
                        {
                            int center = new[] { 420, 577, 298, 538 }[slot];
                            int skin = 0;
                            for (int x = center - 61; x < center + 61; ++x)
                            for (int y = 290; y < 399; ++y)
                            {
                                Color pixel = frameImage.GetPixel(x, y);
                                if (pixel.R > 228 && pixel.G > 124 && pixel.G < 197 && pixel.B < 135) ++skin;
                            }
                            log.WriteLine("First face samples " + skin);
                            Check.That(skin > 850, "Nearby head blocks the first coworker, visible pixels " + skin);
                        }
                        if (stage == "2p-r1-partner" && slot == 0)
                        {
                            int mint = 0;
                            for (int x = 700; x < 826; ++x)
                            for (int y = 87; y < 195; ++y)
                            {
                                Color pixel = frameImage.GetPixel(x, y);
                                if (pixel.G > 190 && pixel.B > 145 && pixel.R < 140) ++mint;
                            }
                            Check.That(mint > 40, "Teammate number absent over visible carrier, pixels " + mint);
                        }
                    }
                    FrameCapture.CheckGl();
                    surface.Present();
                }
                string text = stage + " " + game.Page;
                if (frame != null)
                {
                    var s = frame.State;
                    string holds = "";
                    foreach (int i in s.Connected)
                    {
                        string id;
                        holds += s.Holders.TryGetValue(i, out id) ? id : "-";
                        holds += "/";
                    }
                    text += " round=" + s.RoundId + " tick=" + s.Tick + " score=" + s.Points +
                        " held=" + holds + " seats=" + (s.Seats[0] ?? "-") + "," + (s.Seats[1] ?? "-") +
                        " delivered=" + string.Join(",", s.Delivered) + " vote=" + s.VoteRemaining +
                        " status=" + s.Reason + " crew=" + s.Connected.Count +
                        " trigger=" + s.Incident.Hazard + "/" + s.Incident.Target + "@" + s.Incident.StartTick +
                        " bonus=" + s.ExtraTicks;
                    if (s.Finished)
                    {
                        Check.That(peak > 400, "no local audio mixed");
                        Check.That(game.Room.Summary.Passed && game.Room.Summary.Points == s.Points, "stale result");
                        if (s.ExtraTicks == 0)
                            Check.That((slot == 0) == (game.Best != null), "host-only history");
                        else Check.That(!game.Room.Summary.Recordable && (slot == 0 || game.Best == null),
                            "compensated result must not set a record");
                        log.WriteLine("Mixed PCM peak " + peak + ", story " + game.Room.Summary.Story);
                        peak = 0;
                    }
                }
                log.WriteLine(text);
                return text;
            }

            public void Dispose()
            {
                Game.Dispose();
                screen.Dispose();
                canvas.Dispose();
                surface.Dispose();
                window.Dispose();
                log.Dispose();
                FrameCapture.CheckReleased();
            }
        }

        private static void Spin(Action pump, Func<bool> test)
        {
            var clock = Stopwatch.StartNew();
            while (!test())
            {
                if (clock.ElapsedMilliseconds > 4500) throw new Exception("timeout waiting for LAN");
                pump();
                System.Threading.Thread.Yield();
            }
        }

        internal static int Guest(string[] args)
        {
            int port = int.Parse(args[1]), slot = int.Parse(args[2]);
            bool delayed = args.Length > 3 && args[3] == "delay";
            if (args.Length > 3 && !delayed)
            {
                using (var wrong = LanClient.Connect(new Session(OfficeAssets.Load().Csv, "0.2-old"),
                    IPAddress.Loopback, port))
                {
                    Spin(wrong.Pump, () => wrong.Closed);
                    Check.That(wrong.Reason == Refusal.Version && wrong.Frame == null, "wrong revision");
                    Console.WriteLine("version-refused");
                }
                return 0;
            }
            using (var player = new Player(slot, delayed))
            {
                var game = player.Game;
                // Simulate a slow graphics startup before this guest has a socket.
                // Other players must stay ready for longer than a lobby timeout.
                if (delayed && args.Length == 5 && args[4] == "slow")
                    System.Threading.Thread.Sleep(3250);
                Check.That(game.Join(IPAddress.Loopback, port), "guest join");
                Action pump = () => game.Advance(TimeSpan.Zero);
                Spin(pump, () => game.Page == GamePage.Room);
                player.CheckGuestLobby();
                C1Case.Press(game, Keys.Enter);
                pump();
                Console.WriteLine("ready-" + slot);
                for (;;)
                {
                    string line = Console.ReadLine();
                    if (line == null) throw new Exception("lost test driver");
                    if (line == "end") break;
                    string[] cmd = line.Split(' ');
                    if (cmd[0] == "step")
                    {
                        player.Step(int.Parse(cmd[1]), int.Parse(cmd[2]), int.Parse(cmd[3]),
                            int.Parse(cmd[4]), int.Parse(cmd[5]));
                        Console.WriteLine(delayed ? C2DelayCase.Observe(game) : "ok");
                    }
                    else if (cmd[0] == "lobby")
                    {
                        pump();
                        Check.That(game.Page == GamePage.Room && game.Room != null &&
                            game.Room.Slot == slot && game.Room.Frame == null,
                            "Guest left or changed seats while waiting in the lobby: " + slot);
                        Console.WriteLine("ok");
                    }
                    else if (delayed && cmd[0] == "photo")
                    {
                        pump();
                        Console.WriteLine(player.Report(cmd[1], true));
                    }
                    else if (delayed && cmd[0] == "drain")
                    {
                        pump();
                        Console.WriteLine(C2DelayCase.Observe(game));
                    }
                    else if (delayed && (cmd[0] == "loss" || cmd[0] == "leave"))
                    {
                        if (cmd[0] == "leave") C1Case.Press(game, Keys.Escape, Keys.End, Keys.Enter);
                        Spin(pump, () => game.Room == null);
                        Check.That(game.Page == GamePage.Door && game.Session.Summary == null, "lost guest stayed in game");
                        Check.That(cmd[0] == "leave" ? game.Notice.Length == 0 : game.Notice.Contains("断开"),
                            "wrong exit reason " + game.Notice);
                        Console.WriteLine("ok");
                    }
                    else if (cmd[0] == "ready")
                    {
                        pump();
                        C1Case.Press(game, Keys.Enter, Keys.Enter);
                        pump();
                        Console.WriteLine("ready-" + slot);
                    }
                    else
                    {
                        int tick = int.Parse(cmd[1]);
                        Spin(pump, () => game.Room != null && game.Room.Frame != null && game.Room.Frame.State.Tick >= tick);
                        Console.WriteLine(player.Report(cmd[0], cmd[2] == "photo"));
                    }
                }
            }
            return 0;
        }

        public static void Run()
        {
            Match(2, 2);
            Match(4, 1);
            Console.WriteLine("PASS separate-process TCP rounds, shared grip, seats, steering, votes and results");
        }

        private static void Match(int number, int rounds)
        {
            using (var player = new Player(0))
            {
                var game = player.Game;
                Check.That(game.Host(IPAddress.Loopback, 0), "host game");
                Action pump = () => game.Advance(TimeSpan.Zero);
                int port = game.Room.Port;
                Console.WriteLine("HOST " + Process.GetCurrentProcess().Id + " 127.0.0.1:" + port);
                using (var wrong = new ClientProcess(port, 1, true))
                {
                    Spin(pump, () => wrong.Exited);
                    wrong.Expect("version-refused");
                    wrong.Finish();
                    Check.That(game.Room.Count == 1, "wrong revision consumed a slot");
                }
                var guests = new List<ClientProcess>();
                try
                {
                    for (int i = 1; i < number; ++i)
                    {
                        var client = new ClientProcess(port, i, false);
                        guests.Add(client);
                        Spin(() => {
                            foreach (var guest in guests) guest.PumpLobby();
                            pump();
                        }, () => game.Room.Count > i && game.Room.ReadyToOpen);
                        client.ExpectReady(i);
                    }
                    for (int round = 1; round <= rounds; ++round)
                    {
                        if (round > 1)
                        {
                            C1Case.Press(game, Keys.Enter);
                            for (int i = 0; i < guests.Count; ++i)
                            {
                                guests[i].Ask("ready");
                                guests[i].ExpectReady(i + 1);
                            }
                            Spin(pump, () => game.Room.ReadyToOpen);
                        }
                        Check.That(game.Room.Frame == null && game.Session.Shift == null, "pre-open reveal");
                        player.Report(number + "p-r" + round + "-door", true);
                        C1Case.Press(game, Keys.Enter);
                        Check.That(game.Playing && game.Session.Simulation.Current.RoundId == round, "room did not open");
                        new Ride(player, guests, number + "p-r" + round).Play();
                    }
                    foreach (var guest in guests) guest.Ask("end");
                    foreach (var guest in guests) guest.Finish();
                }
                finally
                {
                    foreach (var guest in guests) guest.Dispose();
                }
            }
        }
    }
}
