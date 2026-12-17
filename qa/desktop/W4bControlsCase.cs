using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W4bControlsCase
    {
        private static int issues;

        private static void Require(bool good, string description)
        {
            if (good) return;
            ++issues;
            Console.WriteLine("FAIL " + description);
        }

        public static void Run()
        {
            issues = 0;
            var assets = OfficeAssets.Load();
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None,
                ClientSize = new Size(1280,720) })
            using (var surface = new WglSurface(window))
            using (var canvas = new Canvas3D(assets))
            using (var screen = new GameScreen(canvas))
            {
                FrameCapture.CheckContext();
                Action<GameFlow, string> capture = (game, key) => {
                    screen.Draw(1280,720,game);
                    using (FrameCapture.Read(window, "W4b-" + key + ".png")) { }
                    surface.Present();
                };
                Lift(assets, capture, false);
                Lift(assets, capture, true);
                using (var hold = new Bitmap("W4b-hold.png"))
                using (var tap = new Bitmap("W4b-tap.png"))
                {
                    int delta = 0;
                    for (int x = 432; x < 848; ++x)
                    for (int y = 618; y < 650; ++y)
                        if ((hold.GetPixel(x,y).G > 190) != (tap.GetPixel(x,y).G > 190)) ++delta;
                    Console.WriteLine("Different pixels in tap/hold prompt " + delta);
                    Require(delta > 180, "Lift must teach a second click only for tap mode");
                }
                Cart(assets, capture, 0);
                Cart(assets, capture, 7);
                Cart(assets, capture, 5, true);
                HandDelivery(assets, capture);
                FullTeam(assets, capture);
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            Check.That(issues == 0, "Control and score presentation failures " + issues);
        }

        private static void Lift(OfficeAssets assets, Action<GameFlow,string> shot, bool tap)
        {
            using (var game = W4InputCase.Make(assets))
            {
                game.Settings.TapMode = tap;
                C1Case.Press(game, Keys.Enter);
                var sim = game.Session.Simulation;
                var ride = new W4bTrip(game, sim, () => {
                    game.Key(Keys.E, sim.Player(0).Focus.UseTarget != null);
                    game.Advance(C2Room.Tick);
                });
                ride.Collect(0);
                ride.Walk(12, 3.64, 0);
                ride.Wait(23);
                Check.That(sim.Current.Holders[0] == "A" && game.Hints.StampTicks > 0 &&
                    ride.Me.Focus.Hand == HandAction.Release, "No live stamp progress while holding");
                shot(game, tap ? "tap" : "hold");
                if (tap) ride.Hold(null);
                ride.Wait(45);
                Check.That(sim.Current.Points == 100, "Held and set-down deliveries both count");
                if (tap) return;
                game.Key(Keys.LButton, false);
                W4InputCase.Wait(game, 9000 - sim.Current.Tick);
                Check.That(game.Page == GamePage.Results && game.Seconds == 0, "Not first result frame");
                shot(game, "receipt");
                using (var result = new Bitmap("W4b-receipt.png"))
                {
                    int last = 0, contrast = 0;
                    for (int y = 245; y <= 298; ++y)
                    for (int x = 800; x < 936; ++x)
                    {
                        var c = result.GetPixel(x,y);
                        if (c.R > 100 && c.G < 125 && c.R > 1.65 * c.G) last = y;
                    }
                    Console.WriteLine("Receipt lower rim y={0} table starts at y=298", last);
                    Require(last >= 274 && last <= 293, "Stamp rim needs a gap above the table");
                    // The burgundy timeout header is nearly the same colour as
                    // the stamp. The top ring must remain distinct over it.
                    for (int x = 850; x < 886; ++x)
                    for (int y = 116; y < 141; ++y)
                        if (result.GetPixel(x,y).G > 190) ++contrast;
                    Console.WriteLine("Paper separating top rim from header " + contrast);
                    Require(contrast > 80,"Upper rim disappears against the timeout header");
                }
            }
        }

        private static void FullTeam(OfficeAssets assets, Action<GameFlow,string> shot)
        {
            using (var room = new C2Room(assets,2,"W4b-team"))
            {
                var viewer = new W4bTrip(room.Host,room.Sim,() => room.Step());
                var driver = new W4bTrip(room.Guest,room.Sim,() => room.Step());
                driver.Rail();
                viewer.Walk(13.8,15.58,0);
                viewer.Wait(12);
                Check.That(room.State.Holders[1] == "cart" && room.Host.Hints.HighlightTarget == null,
                    "Host may not take an occupied rail");
                shot(room.Host,"guest-driving");
                driver.Hold(null);
                viewer.Wait(22);
                Check.That(room.Host.Hints.HighlightTarget == "cart", "Host cannot take the freed rail");
                shot(room.Host,"host-can-drive");
                var trip = new C2Trip(room.Host,() => room.Step());
                trip.ReachPanel();
                room.Host.Key(Keys.E,true);
                room.Step(50);
                room.Host.Key(Keys.E,false);
                room.Wait(() => room.Guest.Room.CanCancel);
                Check.That(!room.Host.Room.CanCancel && room.State.VoteRemaining == 150, "Wrong voting role");
                shot(room.Host,"vote-host");
                shot(room.Guest,"vote-guest");
                C1Case.Press(room.Guest,Keys.Q);
                room.Step(2);
                Check.That(room.State.CooldownRemaining > 0, "Q not honoured");
                trip.LastTrip();
                room.Wait(() => room.Guest.Page == GamePage.Results);
                Check.That(room.State.Reason == RoundEnd.AllHome && room.State.Points == 600 &&
                    room.Host.Best != null && room.Host.Best.HighScore == 600, "Wrong team finish");
                foreach (var p in room.Players)
                {
                    Require(p.BonusTick < 0, "Full-team bonus mislabelled as paired cart");
                    shot(p,p.Room.IsHost ? "all-host" : "all-guest");
                }
                Console.WriteLine("Team bonus " + room.State.Points + " points, Q only for guest");
            }
        }

        private static void Cart(OfficeAssets assets, Action<GameFlow,string> shot, int stall, bool guestDriver=false)
        {
            using (var room = new C2Room(assets, 2))
            {
                string key = guestDriver ? "host-stall" : stall == 0 ? "live" : "late";
                int slot = guestDriver ? 1 : 0;
                Action step = () => {
                    room.Players[slot].Key(Keys.E, room.Sim.Player(slot).Focus.UseTarget != null);
                    room.Step();
                };
                var driver = new W4bTrip(room.Players[slot], room.Sim, step);
                var viewer = new W4bTrip(room.Players[1-slot], room.Sim, step);
                driver.Board(0);
                driver.Board(1);
                driver.Rail();
                viewer.Walk(13.8, 15.58, 0);
                viewer.Wait(12);
                Check.That(room.State.Holders[slot] == "cart" && viewer.Game.Hints.HighlightTarget != "cart",
                    "Occupied handle offered twice");
                if (stall == 0)
                {
                    Check.That(room.Guest.Room.Frame.People[1].Focus.Hand == HandAction.Take, "Not allowed to take a seated rider");
                    shot(room.Guest, "busy");
                    using (var busy = new Bitmap("W4b-busy.png"))
                    {
                        // The nearby driver is too close to see. Their seat number
                        // needs to fit alongside the still-available Take action.
                        int plate = 0;
                        for (int x = 440; x < 495; ++x)
                        for (int y = 614; y < 655; ++y)
                        {
                            var c = busy.GetPixel(x,y);
                            if (c.R < 60 && c.G < 100 && c.B < 120) ++plate;
                        }
                        Console.WriteLine("Room for driver ID beside transfer action " + plate);
                        Require(plate > 800, "Driver identity missing while a seated passenger is available");
                    }
                    driver.Hold(null);
                    viewer.Wait(20);
                    Check.That(room.Guest.Hints.HighlightTarget == "cart", "Free handle not offered");
                    shot(room.Guest, "free");
                    driver.Hold("cart");
                    driver.Wait(14);
                    driver.Game.Key(Keys.W, true);
                    driver.Wait(8);
                    driver.Game.Key(Keys.W, false);
                    driver.Game.Key(Keys.Space, true);
                    Check.That(!room.State.CanUnload && room.Guest.Hints.HighlightTarget == null,
                        "A moving seat should not be available");
                    shot(room.Guest, "moving");
                    driver.Wait(30);
                    driver.Game.Key(Keys.Space, false);
                }
                driver.Drive();
                driver.Park();
                for (int k = 0; k < 60 && room.State.Progress["A"] < 49; ++k) step();
                Check.That(room.State.Progress.Values.Count(p => p == 49) == 2, "Unpaired approach");
                int stamp = room.State.Tick + 1;
                var watch = Stopwatch.StartNew();
                for (int i = 0; i < Math.Max(1,stall); ++i)
                {
                    // Pace the live endpoint at 50 Hz. The stalled window
                    // neither observes frames nor samples player input.
                    int wait = 20 * (i+1) - (int)watch.ElapsedMilliseconds;
                    if (wait > 0) Thread.Sleep(wait);
                    if (guestDriver) room.Guest.Advance(C2Room.Tick);
                    else room.Step(1,stall == 0 ? -1 : 1);
                }
                if (guestDriver) room.Host.Advance(TimeSpan.FromMilliseconds(20 * stall));
                Console.WriteLine("{0} parked window {1} ms",key,watch.ElapsedMilliseconds);
                room.Wait(() => room.Guest.Room.Frame.State.Points == 230);
                int firstSeen = room.Guest.Room.Frame.State.Tick;
                Check.That((stall == 0 ? firstSeen == stamp : firstSeen > stamp) && room.State.Points == 230,
                    "Did not exercise missing presentation frames");
                room.Step(14);
                foreach (var player in room.Players)
                {
                    var hit = player.Room.Frame.Effects.Latest(Cue.Delivered);
                    Check.That(hit.Tick == stamp && hit.DeliveredCount == 2, "Missing stamp history");
                    Console.WriteLine("{0} seat {1} stamp {2}, guest first saw {3}, +30 displayed for tick {4}",
                        key, player.Room.Slot + 1, stamp, firstSeen, player.BonusTick);
                    Require(player.BonusTick == stamp, "Dropped real 230-point bonus " + key);
                    shot(player, key + "-" + (player.Room.IsHost ? "host" : "guest"));
                }
                driver.Game.Key(Keys.Space, false);
                driver.Hold(null);
                if (guestDriver)
                {
                    driver.Collect(3);
                    driver.Walk(12,6,0);
                    driver.Wait(20);
                    viewer.Walk(12,8,0);
                    viewer.Walk(4,8.29,Math.PI);
                    viewer.Hold(room.Sim.Passenger(4).Id);
                    viewer.Wait(14);
                    viewer.Walk(12,8,W4bTrip.East);
                    viewer.Walk(12,6,0);
                    viewer.Wait(20);
                    StampByHand(room,shot,230,"after-cart");
                    return;
                }
                driver.Collect(3);
                driver.Walk(12, 3.64, 0);
                driver.Wait(72);
                Check.That(room.State.Points == 330, "Expected ordinary delivery after the pair");
                foreach (var player in room.Players)
                    Require(player.BonusTick != player.Room.Frame.Effects.Latest(Cue.Delivered).Tick,
                        "A later single rider inherited a bonus");
                if (stall != 0) shot(room.Guest, "after-pair");
            }
        }

        private static void HandDelivery(OfficeAssets assets, Action<GameFlow,string> shot)
        {
            using (var room = new C2Room(assets, 2))
            {
                Action step = () => {
                    room.Host.Key(Keys.E, room.Sim.Player(0).Focus.UseTarget != null);
                    room.Step();
                };
                for (int i = 0; i < 2; ++i)
                {
                    var trip = new W4bTrip(room.Players[i], room.Sim, step);
                    trip.Collect(i);
                    trip.Walk(12, 6, 0);
                    trip.Wait(20);
                }
                StampByHand(room,shot,0,"hand");
            }
        }

        private static void StampByHand(C2Room room, Action<GameFlow,string> shot, int before, string key)
        {
            foreach (var p in room.Players) p.Key(Keys.W, true);
            room.Step(45);
            foreach (var p in room.Players) p.Key(Keys.W, false);
            for (int k = 0; k < 100 && room.State.Points == before; ++k) room.Step();
            Check.That(room.State.Stamped.Count == 2 && room.State.Points == before+200, "Not simultaneous by hand");
            room.Step(12);
            foreach (var p in room.Players)
            {
                var hit = p.Room.Frame.Effects.Latest(Cue.Delivered);
                Require(hit.DeliveredCount == 2 && p.BonusTick != hit.Tick, "Awarded cart points to hands");
                shot(p,key + (p.Room.IsHost ? "-host" : "-guest"));
            }
            Console.WriteLine("Hand delivery {0} -> {1}, no new cart bonus",before,room.State.Points);
        }
    }
}
