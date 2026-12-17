using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Linked to the actual packaged OffDuty.exe, never to the product sources.
    internal static class ShiftTrial
    {
        private static readonly IPAddress Local = IPAddress.Loopback;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                string stage = args[0];
                Check.That(AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar) ==
                    Path.GetFullPath("../Probe-" + stage), "Only run against a private probe copy");
                string revision = stage == "Candidate" ? "0.2-test1" : "0.2";
                string key = stage == "Candidate" ? "W3" : "W2";
                var assets = OfficeAssets.Load();
                Check.That(!assets.Roster.Practice && assets.Roster.Revision == revision,
                    stage + " loaded the wrong revision");
                Console.WriteLine("{0} {1} {2}", stage, revision, new Session(assets.Csv, revision).ContentHash);
                var other = File.ReadAllBytes(args[1]);
                Startup(assets, stage, false);
                Network(assets, key);
                Solo(assets, stage, key);
                SwappedFile(other, stage);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }

        private static GameFlow Make(OfficeAssets assets, string folder = null)
        {
            return new GameFlow(new Deck(assets.Roster, 8), new PlayerProfile(folder),
                new GameMixer(assets), assets.Csv);
        }

        private static void Press(GameFlow game, Keys key)
        {
            game.Key(key, true);
            game.Key(key, false);
        }

        // Use the packaged window's startup overload, substituting only a
        // private profile. The fixed-seed comparisons below use classic decks.
        private static void Startup(OfficeAssets assets, string stage, bool broken)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            bool trial = stage == "Candidate";
            var profile = new PlayerProfile(Path.GetFullPath("startup-" + stage + (broken ? "-broken" : "")));
            using (var window = new OfficeWindow { ShowInTaskbar = false })
            {
                typeof(OfficeWindow).GetMethod("Attach", flags, null,
                    new[] { typeof(OfficeAssets), typeof(PlayerProfile) }, null).Invoke(window, new object[] { assets, profile });
                var game = (GameFlow)typeof(OfficeWindow).GetProperty("Game", flags).GetValue(window, null);
                Check.That(!window.Visible && !window.ContainsFocus && game.Session.Shift == null,
                    "Expected a hidden startup at the door");
                var bag = new List<string> { "M1", "M2", "T1", "T2", "W1", "W3" };
                int draws = trial && !broken ? bag.Count : 1;
                for (int i = 0; i < draws; ++i)
                {
                    Press(game, Keys.Enter);
                    var shift = game.Session.Shift;
                    Console.WriteLine("{0} startup revision={1} key={2} gear={3} recordable={4}",
                        stage, shift.Revision, shift.Key, shift.Gear, shift.Recordable);
                    Check.That(game.Playing && shift.Practice == broken && shift.Recordable == !broken,
                        stage + " wrong startup practice mode for " + shift.Key);
                    if (broken)
                        Check.That(shift.Key == "practice" && shift.Tower == null, "Lost solo practice");
                    else if (!trial)
                        Check.That(shift.Tower != null && shift.Revision == "0.3", "Release did not open the tower");
                    else
                    {
                        Check.That(shift.Tower == null && shift.Revision == "0.2-test1" && bag.Remove(shift.Key),
                            "Wrong trial draw or repeated card " + shift.Key);
                        if (shift.Key == "W3")
                        {
                            new W4Ride(game, delegate { }).Play();
                            var saved = profile.History.Read(shift);
                            Check.That(saved != null && saved.HighScore == 300, "No W3 record on disk");
                            game.Key(Keys.E, false);
                        }
                    }
                    Press(game, Keys.Escape);
                    if (game.Page == GamePage.Pause) { Press(game, Keys.End); Press(game, Keys.Enter); }
                    Check.That(game.Page == GamePage.Door, "Did not return to door");
                }
                Check.That(game.Host(Local, 0) == !broken, stage + " incorrect LAN admission " + game.Notice);
                Console.WriteLine("PASS {0} startup draws={1} hosting={2}", stage, draws, game.Room != null);
            }
            FrameCapture.CheckReleased();
        }

        private static void Network(OfficeAssets assets, string key)
        {
            using (var host = Make(assets))
            using (var guest = Make(assets))
            {
                Check.That(host.Host(Local, 0), key + " host failed " + host.Notice);
                Refused(host, new Session(assets.Csv, "0.2-other"));
                Refused(host, new Session(assets.Csv.Replace("\n", "\r\n"), assets.Roster.Revision));
                Check.That(guest.Join(Local, host.Room.Port), key + " guest failed " + guest.Notice);
                var timer = Stopwatch.StartNew();
                Action pump = delegate {
                    if (timer.ElapsedMilliseconds > 2500) throw new Exception("Timed out in lobby " + guest.Notice);
                    guest.Advance(TimeSpan.Zero);
                    host.Advance(TimeSpan.Zero);
                    guest.Advance(TimeSpan.Zero);
                };
                while (guest.Page != GamePage.Room) pump();
                Check.That(host.Session.Shift == null && guest.Room.Frame == null, "Revealed while closed");
                Press(guest, Keys.Enter);
                while (!host.Room.ReadyToOpen) pump();
                Press(host, Keys.Enter);
                while (!guest.Playing) pump();
                Check.That(host.Session.Shift.Key == key && host.Session.Shift.Revision == assets.Roster.Revision,
                    "Host drew from the wrong revision");
                Check.That(guest.Room.Frame.Riders[1].Id == (key == "W2" ? "D" : "E") &&
                    guest.Session.Simulation == null, "Incorrect remote pantry or second draw");
                Console.WriteLine("PASS {0} wrong revision and altered line endings refused, blind lobby and live 2p reveal", key);
            }
        }

        private static void Refused(GameFlow host, Session content)
        {
            using (var guest = LanClient.Connect(content, Local, host.Room.Port))
            {
                var watch = Stopwatch.StartNew();
                while (!guest.Closed && !guest.Joined && watch.ElapsedMilliseconds < 2500)
                {
                    guest.Pump();
                    host.Advance(TimeSpan.Zero);
                }
                Check.That(guest.Refused && guest.Reason == Refusal.Version && host.Room.Count == 1 &&
                    host.Session.Shift == null && guest.Frame == null, "Incorrect version or digest admitted");
            }
        }

        private static void Solo(OfficeAssets assets, string stage, string key)
        {
            bool practice = assets.Roster.Practice;
            string profile = Path.GetFullPath(practice ? "practice" : "history");
            using (var game = Make(assets, profile))
            using (var window = new OfficeWindow { ShowInTaskbar = false, ClientSize = new Size(1280, 720) })
            using (var surface = new WglSurface(window))
            using (var canvas = new Canvas3D(assets))
            using (var screen = new GameScreen(canvas))
            {
                FrameCapture.CheckContext();
                Action<string> shot = delegate(string id) {
                    screen.Draw(1280, 720, game);
                    using (FrameCapture.Read(window, "C3-" + stage + "-" + id + ".png")) { }
                };
                Check.That(game.Session.Shift == null && game.Hints.Gear == "" && game.Hints.Caption == "",
                    "The door disclosed a shift");
                shot("closed");
                Press(game, Keys.Enter);
                Shift shift = game.Session.Shift;
                var sim = game.Session.Simulation;
                Check.That(shift.Key == key && shift.Gear == "P", "Incorrect solo draw " + shift.Ticket);
                if (!practice) CheckHistoryBeforePlay(assets, stage, profile, shift);
                shot("open");
                bool sawPantry = false;
                string pantry = key == "W3" ? "E" : practice ? "B" : "D";
                var ride = new W4Ride(game, id => { if (id == "wax") shot(id); });
                ride.BeginFrame = () => Check.That(game.Playing, "Ended before the final stamp");
                ride.EndFrame = delegate {
                    if (sawPantry || game.Hints.HighlightTarget != pantry || sim.Player(0).Position.X > 5.65) return;
                    shot("pantry");
                    sawPantry = true;
                };
                ride.Play(practice);
                Check.That(sawPantry, "The pantry passenger could not be targeted");
                string delivered = string.Concat(sim.Current.Delivered);
                Check.That(delivered == (practice ? "ABD" : "A" + pantry + "C"), "Deliveries " + delivered);
                Check.That(game.Session.Summary.Passed, "Minimum win missed");
                game.Advance(TimeSpan.FromMilliseconds(600));
                shot("results");
                Check.That(!practice || !Directory.Exists(profile), "Practice wrote to disk");
                Console.WriteLine("PASS {0} {1} {2} ticks={3} points={4} recordable={5}",
                    stage, key, delivered, sim.Current.Tick, sim.Current.Points, sim.Current.Recordable);
                if (!practice) Turn(shift, stage, screen, window);
                surface.Present();
            }
            FrameCapture.CheckReleased();
        }

        private static void Turn(Shift shift, string stage, GameScreen screen, OfficeWindow window)
        {
            var drive = new W3Ride(shift, 2);
            drive.Load(0);
            drive.Load(1);
            drive.Drive();
            drive.Bend();
            bool rescue = shift.Key == "W3";
            int first = 0;
            for (int step = 1; step <= 150; ++step)
            {
                drive.Step(1, 1, 1);
                if (drive.State.Slip.DroppedId == null && drive.State.Slip.SavedId == null) continue;
                if (first != 0)
                {
                    Check.That(drive.State.Slip.DroppedId == "A", "A second rescue changed the result");
                    Console.WriteLine("PASS W3 one rescue, A fell on the next slip at step " + step);
                    return;
                }
                first = step;
                Check.That(first == 33, "P should protect the first 32 turning steps");
                Check.That((rescue ? drive.State.Slip.SavedId : drive.State.Slip.DroppedId) == "A",
                    stage + " unexpected first slide");
                var sim = drive.Sim;
                var riders = new PassengerBody[4];
                for (int i = 0; i < riders.Length; ++i) riders[i] = sim.Passenger(i);
                var settings = new PlaySettings();
                var hints = new PlayHints();
                hints.Present(drive.State, drive.Player, sim.Cart, sim.Effects, settings, 0);
                screen.DrawRound(1280, 720, drive.State, sim.Effects, sim.Cart,
                    new[] { drive.Player }, riders, 0, settings, hints);
                using (FrameCapture.Read(window, "C3-" + stage + "-turn.png")) { }
                Console.WriteLine("PASS {0} same cart turn, first slip at step {1}, A {2}", stage, first,
                    rescue ? "saved" : "dropped");
                if (!rescue) return;
            }
            throw new Exception("Missing first slide or post-rescue drop");
        }

        private static void CheckHistoryBeforePlay(OfficeAssets assets, string stage, string profile, Shift shift)
        {
            var history = new PlayerProfile(profile).History;
            var saved = history.Read(shift);
            if (stage == "Before")
            {
                Check.That(saved == null, "Not a fresh QA profile");
                File.WriteAllText("old.ticket", shift.Ticket, Utf8);
                return;
            }
            var deck = new Deck(assets.Roster, 8);
            string old = File.ReadAllText("old.ticket", Utf8);
            if (stage == "Candidate")
            {
                Check.That(saved == null, "Old score leaked to the candidate");
                try { deck.Restore(old); }
                catch (FormatException) { return; }
                throw new Exception("Restored W2 ticket inside the W3 build");
            }
            Check.That(deck.Restore(old).Ticket == shift.Ticket && saved != null && saved.HighScore == 300,
                "The old ticket or record did not survive rollback");
            Console.WriteLine("PASS W2 receipt restored before replay, score={0}, ticks={1}", saved.HighScore, saved.FastestTicks);
        }

        private static void SwappedFile(byte[] other, string stage)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "shifts.csv");
            byte[] original = File.ReadAllBytes(path);
            try
            {
                using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
                    PracticeOnly("locked");
                string moved = path + ".temporarily-missing";
                File.Move(path, moved);
                try { PracticeOnly("missing"); }
                finally { File.Move(moved, path); }
                string clean = Utf8.GetString(original);
                foreach (var bytes in new[] { Utf8.GetBytes("\ufeff" + clean), Encoding.Unicode.GetBytes(clean),
                    Utf8.GetBytes(clean.Replace("M1,A,B,C,D,M", "M1,A,D,C,D,M")),
                    Utf8.GetBytes(clean.Replace("T2,A,E,C,B,T", "T2,A,E,C,B,M")), other })
                {
                    File.WriteAllBytes(path, bytes);
                    PracticeOnly("bad content");
                    bool rejected = false;
                    try { PackCase.Run(); }
                    catch (InvalidOperationException) { rejected = true; }
                    Check.That(rejected, "Build validation accepted damaged content");
                }
                Startup(OfficeAssets.Load(), stage, true);
                if (stage == "Candidate") Solo(OfficeAssets.Load(), "Practice", "practice");
            }
            finally { File.WriteAllBytes(path, original); }
            Check.That(!OfficeAssets.Load().Roster.Practice, "Rollback left practice enabled");
            Console.WriteLine("PASS 7 damaged copies, 5 failed pack checks, solo practice, LAN blocked, valid file restored");
        }

        private static void PracticeOnly(string reason)
        {
            var broken = OfficeAssets.Load();
            Check.That(broken.Roster.Practice, reason + " admitted a normal game");
            using (var game = Make(broken))
            {
                Check.That(!game.Host(Local, 0) && !game.Join(Local, 65535) && game.Room == null,
                    "A damaged installation entered LAN");
                Press(game, Keys.Enter);
                var shift = game.Session.Shift;
                Check.That(shift.Practice && shift.Gear == "P" && shift.Hazard == "" &&
                    string.Concat(shift.Ids) == "ABCD" && !shift.Recordable, "Damaged install lost solo practice");
            }
        }
    }
}
