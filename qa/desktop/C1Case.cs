using System;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class C1Case
    {
        public static void Run()
        {
            var assets = OfficeAssets.Load();
            var game = new GameFlow(new Deck(assets.Roster, 73), new PlayerProfile(null), new GameMixer(assets));
            W4InputCase.Press(game, Keys.Down);
            W4InputCase.Press(game, Keys.Enter);
            Check.That(game.Page == GamePage.Lan && game.Session.Simulation == null,
                "The second door item must lead to the closed LAN menu, got " + game.Page);
            ClosedCopy(assets);
            using (var a = new OfficeWindow { ShowInTaskbar = false, ClientSize = new Size(1280, 720) })
            using (var b = new OfficeWindow { ShowInTaskbar = false, ClientSize = new Size(1280, 720) })
            {
                a.Attach(assets);
                b.Attach(assets);
                var host = a.Game;
                var guest = b.Game;
                Frame(a, "door");
                Press(host, Keys.Down, Keys.Enter);
                Frame(a, "lan");
                Press(host, Keys.Enter, Keys.Down, Keys.Down);
                Check.That(host.Page == GamePage.Host && host.Selection == 2, "loopback-only item");
                Press(host, Keys.Enter);
                Check.That(host.Page == GamePage.Room && host.Room.Address.Equals(IPAddress.Loopback), "local room");
                Press(guest, Keys.Down, Keys.Enter, Keys.Down, Keys.Enter);
                Check.That(guest.Page == GamePage.Join, "join page");
                var digit = Message.Create(b.Handle, 0x100, (IntPtr)Keys.D1, IntPtr.Zero);
                Check.That(b.PreProcessMessage(ref digit), "address field cannot receive a real number key");
                Press(guest, Keys.Escape);
                var up = Message.Create(b.Handle, 0x101, (IntPtr)Keys.D1, IntPtr.Zero);
                b.PreProcessMessage(ref up);
                Press(guest, Keys.Enter);
                b.PreProcessMessage(ref digit);
                b.PreProcessMessage(ref up);
                Check.That(guest.Address == "11", "A key released away from the join field stayed down");
                guest.Paste("8.8.8.8:123");
                Press(guest, Keys.Enter);
                Check.That(guest.Room == null && guest.Page == GamePage.Join, "public address rejected before connect");
                Frame(b, "invalid");
                guest.Paste("127.0.0.1:" + host.Room.Port);
                guest.Paste("not an address");
                Check.That(guest.Address.Length == 0 && guest.Notice.Length > 0, "Invalid paste retained the previous room");
                Press(guest, Keys.Enter);
                Check.That(guest.Room == null && guest.Page == GamePage.Join, "invalid paste reused previous address");
                guest.Paste(" 127.0.0.1：" + host.Room.Port + " ");
                Frame(b, "join");
                Press(guest, Keys.Enter);
                Wait(host, guest, () => guest.Page == GamePage.Room && host.Room.Count == 2);
                Check.That(guest.Room.Frame == null && host.Session.Shift == null, "pre-open information");
                Press(host, Keys.Enter);
                Check.That(!host.Playing, "an unready guest cannot be locked in");
                Press(guest, Keys.Enter);
                Wait(host, guest, () => host.Room.ReadyToOpen && guest.Room.ReadyMask == 3);
                Frame(a, "room-host");
                Frame(b, "room-guest");
                Press(host, Keys.Enter);
                Wait(host, guest, () => guest.Playing);
                Check.That(host.Playing && guest.Session.Simulation == null && guest.Session.Shift == null &&
                    guest.Room.Frame.State.Tick == 0 && guest.Room.Frame.State.Need == 4, "blind joining guest");
                Frame(a, "open-host");
                Frame(b, "open-guest");
                var sim = host.Session.Simulation;
                guest.Key(Keys.W, true);
                RunSteps(host, guest, 12);
                guest.Key(Keys.W, false);
                guest.Key(Keys.LButton, true);
                RunSteps(host, guest, 5);
                Check.That(sim.Current.Holders[1] == "A" && guest.Room.Frame.State.Holders[1] == "A", "guest grip");
                Frame(b, "grip-guest");
                host.Focus(false);
                guest.Focus(false);
                RunSteps(host, guest, 6);
                Check.That(!sim.Current.Holders.ContainsKey(1) && sim.Current.Tick == 23,
                    "background must run network clock and release hold");
                host.Focus(true);
                guest.Focus(true);
                Check.That(host.Page == GamePage.Pause && guest.Page == GamePage.Pause, "reactivation captured input");
                Press(host, Keys.Down, Keys.Enter);
                RunSteps(host, guest, 3);
                Check.That(sim.Current.Tick == 26 && host.Page == GamePage.Settings, "network time in settings");
                Press(host, Keys.Escape);
                Frame(a, "pause");
                Press(host, Keys.Escape);
                Press(guest, Keys.Escape);
                RunSteps(host, guest, 7250 - sim.Current.Tick);
                Wait(host, guest, () => guest.Page == GamePage.Results);
                Check.That(host.Room.Summary.Ticks == guest.Room.Summary.Ticks && host.Room.Summary.Ticks == 7250,
                    "both endpoints must stop on the same step");
                Frame(a, "results-host");
                Frame(b, "results-guest");
                Press(host, Keys.Enter);
                RunSteps(host, guest, 5);
                Check.That(guest.Page == GamePage.Results, "host skipped the guest's results");
                Press(guest, Keys.Enter);
                Check.That(guest.Room.Frame == null && guest.Hints.Prompt == "" && host.Session.Shift == null, "old reveal");
                Frame(b, "closed-again");
                Press(guest, Keys.Enter);
                Wait(host, guest, () => host.Room.ReadyToOpen);
                Press(host, Keys.Enter);
                Wait(host, guest, () => guest.Playing);
                Check.That(guest.Room.Frame.State.RoundId == sim.Current.RoundId + 1 &&
                    guest.Room.Frame.State.Tick == 0 && guest.Room.Frame.State.Points == 0, "fresh round");
                Frame(b, "reopen");
                Press(host, Keys.Escape, Keys.End, Keys.Enter);
                Wait(host, guest, () => guest.Room == null);
                Check.That(guest.Page == GamePage.Door && !guest.Playing && guest.Notice.Length > 0, "guest recovery");
                Frame(b, "disconnect");
                Check.That(!a.Visible && !b.Visible && !a.ContainsFocus && !b.ContainsFocus, "hidden QA only");
            }
            FrameCapture.CheckReleased();
        }

        private static void ClosedCopy(OfficeAssets assets)
        {
            using (var game = new GameFlow(new Deck(Roster.LoadOrPractice(""), 1), new PlayerProfile(null),
                new GameMixer(assets), ""))
            {
                Check.That(!game.Host(IPAddress.Loopback, 0) && game.Room == null, "practice host");
                Check.That(!game.Join(IPAddress.Loopback, 65535) && game.Room == null, "practice guest");
                Press(game, Keys.Home, Keys.Enter);
                Check.That(game.Playing && game.Session.Shift.Practice, "practice solo");
            }
        }

        private static void Frame(OfficeWindow window, string name)
        {
            Check.That(!window.Visible && window.Render(), "hidden frame " + name);
            using (var picture = FrameCapture.Read(window, "C1-" + name + ".png"))
            {
                if (name == "open-host" || name == "open-guest")
                {
                    int bright = 0;
                    for (int x = 1095; x < 1215; ++x)
                    for (int y = 614; y < 656; ++y)
                    {
                        var c = picture.GetPixel(x, y);
                        if (c.G > 226 && c.B > 165) ++bright;
                    }
                    Check.That(bright > 80, name + " missing a local role label, bright pixels " + bright);
                }
            }
            FrameCapture.CheckGl();
        }

        internal static void Wait(GameFlow host, GameFlow guest, Func<bool> test)
        {
            var timer = Stopwatch.StartNew();
            do
            {
                guest.Advance(TimeSpan.Zero);
                host.Advance(TimeSpan.Zero);
                guest.Advance(TimeSpan.Zero);
                if (timer.ElapsedMilliseconds > 2000)
                    throw new Exception("LAN timeout " + host.Page + " " + guest.Page + " " + guest.Notice);
            } while (!test());
        }

        internal static void RunSteps(GameFlow host, GameFlow guest, int count)
        {
            while (count-- > 0)
            {
                guest.Advance(TimeSpan.FromMilliseconds(20));
                host.Advance(TimeSpan.FromMilliseconds(20));
                guest.Advance(TimeSpan.Zero);
            }
        }
    }
}
