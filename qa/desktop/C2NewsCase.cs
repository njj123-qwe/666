using System;
using System.Drawing;
using System.Windows.Forms;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class C2NewsCase
    {
        public static void Run()
        {
            var assets = OfficeAssets.Load();
            using (var window = new OfficeWindow { ShowInTaskbar = false, ClientSize = new Size(1280,720) })
            using (var surface = new WglSurface(window))
            using (var canvas = new Canvas3D(assets))
            using (var screen = new GameScreen(canvas))
            {
                FrameCapture.CheckContext();
                Action<GameFlow, string> capture = (game, key) => {
                    screen.Draw(window.ClientSize.Width, window.ClientSize.Height, game);
                    using (FrameCapture.Read(window, "C2-" + key + ".png")) { }
                    surface.Present();
                };
                TurnDuringVote(assets, capture);
                using (var room = new C2Room(assets, 4, "news"))
                {
                    var host = room.Host;
                    var guest = room.Players[3];
                    var shift = host.Session.Shift;
                    Action<string> both = label => {
                        capture(host, label + "-host");
                        capture(guest, label + "-guest");
                    };
                    both("open");
                    room.Step();
                    C1Case.Press(room.Players[2], Keys.Escape, Keys.End, Keys.Enter);
                    room.Step(4);
                    Check.That(room.State.ExtraTicks == 750 && guest.Room.Frame.State.ExtraTicks == 750, "bonus");
                    Check.That(host.Room.DepartureNotice.Contains("离开") && host.Room.DepartureNotice.Contains("15") &&
                        guest.Room.DepartureNotice == host.Room.DepartureNotice, "which player left, and time added");
                    both("departed");
                    host.Key(Keys.F9, true);
                    room.Step(23);
                    capture(host, "confirm-exit");
                    host.Key(Keys.F9, false);
                    bool hazard = false;
                    new C2Trip(host, () => {
                        room.Step();
                        if (!hazard && room.State.Incident.Phase == IncidentPhase.Warning)
                        {
                            both("hazard");
                            hazard = true;
                        }
                    }).ReachPanel();
                    Check.That(hazard, "never saw a hazard");
                    host.Key(Keys.E, true);
                    room.Step(25);
                    capture(host, "E-half");
                    room.Step(25);
                    host.Key(Keys.E, false);
                    Check.That(room.State.VoteRemaining == 150, "proposal");
                    both("vote");
                    C1Case.Press(guest, Keys.Escape);
                    capture(guest, "vote-menu");
                    C1Case.Press(guest, Keys.Down, Keys.Enter);
                    capture(guest, "vote-options");
                    room.Step(51);
                    C1Case.Press(guest, Keys.Q);
                    room.Step();
                    room.Wait(() => guest.Room.Frame.State.CooldownRemaining == 250);
                    capture(guest, "stay-options");
                    C1Case.Press(guest, Keys.Escape, Keys.Escape);
                    Check.That(host.Room.VoteNotice.Contains("5") && guest.Room.VoteNotice.Contains("继续"), "no feedback on Q");
                    both("stay");
                    window.ClientSize = new Size(720,405);
                    both("stay-small");
                    window.ClientSize = new Size(1280,720);
                    room.Step(249);
                    capture(host, "cooldown");
                    room.Step();
                    host.Key(Keys.E, true);
                    room.Step(50);
                    host.Key(Keys.E, false);
                    room.Step(150);
                    room.Wait(() => guest.Page == GamePage.Results);
                    Check.That(room.State.Reason == RoundEnd.ClockOut && room.State.Points == 600 &&
                        guest.Room.Frame.State.Reason == RoundEnd.ClockOut && guest.Room.Frame.State.Points == 600,
                        "compensated result");
                    foreach (var profile in room.Profiles) Check.That(profile.History.Read(shift) == null, "saved bonus run");
                    both("bonus");
                    SameWarning();
                    C1Case.Press(host, Keys.Enter);
                    C1Case.Press(room.Guest, Keys.Escape);
                    C1Case.Press(guest, Keys.Enter, Keys.Enter);
                    room.Wait(() => host.Room.ReadyToOpen && guest.Room.Slot == 1 && host.Room.Count == 2);
                    both("regroup");
                    C1Case.Press(host, Keys.Enter);
                    room.Wait(() => guest.Playing);
                    Check.That(room.State.Tick == 0 && room.State.ExtraTicks == 0 &&
                        guest.Room.Frame.State.VoteRemaining == 0 && room.State.Need == 4 &&
                        host.Room.DepartureNotice.Length == 0 && guest.Room.VoteNotice.Length == 0, "stale round state");
                    both("reopen");
                    C1Case.Press(guest, Keys.Escape, Keys.End, Keys.Enter);
                    for (int i = 0; i < 5; ++i) host.Advance(C2Room.Tick);
                    Check.That(room.State.ExtraTicks == 1750 && room.State.Need == 4, "sole host bonus");
                    capture(host, "sole-host");
                    C1Case.Press(host, Keys.F9);
                    Check.That(host.Page == GamePage.Door && host.Room == null, "single survivor shortcut");
                }
                using (var room = new C2Room(assets, 2, "receipt"))
                {
                    new C2Trip(room.Host, () => room.Step()).ReachPanel();
                    room.Host.Key(Keys.E, true);
                    room.Step(199);
                    // The guest reads the final frame and close in one pump.
                    room.Host.Advance(C2Room.Tick);
                    C1Case.Press(room.Host, Keys.Escape);
                    room.Wait(() => room.Guest.Room == null || room.Guest.Room.Closed);
                    Check.That(room.Guest.Page == GamePage.Results && room.Guest.Room.Summary.Points == 400 &&
                        room.Guest.Notice.Contains("关闭"), "host left on the same step as a valid receipt");
                    capture(room.Guest, "closed-receipt");
                    C1Case.Press(room.Guest, Keys.Escape);
                    Check.That(room.Guest.Page == GamePage.Door && room.Guest.Room == null, "Esc after closure");
                }
            }
            FrameCapture.CheckReleased();
        }

        private static void TurnDuringVote(OfficeAssets assets, Action<GameFlow, string> capture)
        {
            using (var room = new C2Room(assets, 2))
            {
                var host = room.Host;
                var driver = room.Guest;
                var trip = new C2Trip(host, () => room.Step());
                trip.ReachPanel();
                trip.BoardLastAndReturnToPanel();
                driver.Look((int)Math.Round(-room.Sim.Player(1).Yaw / .0025), 0);
                driver.Key(Keys.D, true);
                room.Step(12);
                driver.Key(Keys.D, false);
                room.Aim(1, room.Sim.Cart.Handle);
                driver.Key(Keys.LButton, true);
                room.Step(22);
                Check.That(room.State.Holders[1] == "cart", "guest must drive the loaded cart");
                int missing = 0;
                Action<string> check = stage => {
                    room.Wait(() => driver.Room.Frame.Effects.SlipSide == -1);
                    Check.That(room.Sim.Effects.SlipSide == -1 && room.State.Seats.Contains(room.Sim.Passenger(2).Id),
                        "turn must actually endanger the last rider");
                    foreach (var game in room.Players)
                    {
                        string name = "turn-" + stage + (game == host ? "-host" : "-driver");
                        capture(game, name);
                        int stripes = StripePixels(name);
                        Console.WriteLine("{0} tick={1} vote={2} cooldown={3} side={4} gold={5}", name,
                            game.Room.Frame.State.Tick, game.Room.Frame.State.VoteRemaining,
                            game.Room.Frame.State.CooldownRemaining, game.Room.Frame.Effects.SlipSide, stripes);
                        if (stripes < 300) ++missing;
                    }
                };
                // First take the same bend without a proposal for a positive control.
                driver.Key(Keys.W, true);
                room.Step(15);
                driver.Key(Keys.D, true);
                room.Step();
                check("ordinary");
                driver.Key(Keys.W, false);
                driver.Key(Keys.D, false);
                driver.Key(Keys.Space, true);
                host.Key(Keys.E, true);
                room.Step(32);
                driver.Key(Keys.Space, false);
                driver.Key(Keys.W, true);
                room.Step(16);
                driver.Key(Keys.D, true);
                room.Step();
                Check.That(room.State.HoldTicks == 49, "host still holding E");
                check("hold");
                room.Step();
                host.Key(Keys.E, false);
                Check.That(room.State.VoteRemaining == 150 && driver.Room.CanCancel, "missing proposal");
                check("vote");
                C1Case.Press(driver, Keys.Q);
                room.Step();
                Check.That(room.State.CooldownRemaining == 250 && host.Room.VoteNotice.Length > 0 &&
                    driver.Room.VoteNotice.Length > 0, "missing response to Q");
                check("continued");
                driver.Key(Keys.D, false);
                room.Step();
                room.Wait(() => driver.Room.Frame.Effects.SlipSide == 0);
                capture(driver, "turn-straight-driver");
                Check.That(StripePixels("turn-straight-driver") < 25, "stripes should clear on the straight");
                Check.That(missing == 0, "lost side warning in " + missing + " host or driver views");
            }
        }

        private static int StripePixels(string name)
        {
            int count = 0;
            using (var frame = new Bitmap("C2-" + name + ".png"))
                for (int y = 398; y < 483; ++y)
                for (int x = 60; x < 84; ++x)
                {
                    Color c = frame.GetPixel(x, y);
                    if (c.R > 245 && Math.Abs(c.G - 199) < 10 && Math.Abs(c.B - 73) < 10) ++count;
                }
            return count;
        }

        private static void SameWarning()
        {
            int dark = 0, differences = 0;
            using (var a = new Bitmap("C2-bonus-host.png"))
            using (var b = new Bitmap("C2-bonus-guest.png"))
                for (int y = 485; y < 518; ++y)
                for (int x = 340; x < 940; ++x)
                {
                    bool host = a.GetPixel(x, y).R < 157;
                    bool guest = b.GetPixel(x, y).R < 157;
                    if (host) ++dark;
                    if (host != guest) ++differences;
                }
            Console.WriteLine("Bonus warning: ink {0}, host/guest pixel differences {1}", dark, differences);
            Check.That(dark > 125 && differences < 30, "bonus time needs a visible shared warning");
        }
    }
}
