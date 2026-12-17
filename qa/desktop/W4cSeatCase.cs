using System;
using System.Drawing;
using System.Windows.Forms;

namespace OffDuty.Desktop.Tests
{
    // Turning in place keeps the seated passenger and the driver's camera
    // in the same relative pose. Read the actual face in two game renders
    // within a single animation tick. Only the scenery should sweep by.
    internal static class W4cSeatCase
    {
        private static double FaceCentre(Bitmap image)
        {
            double total = 0;
            int samples = 0;
            // Use the entire dark red smile. Neither the scenery around
            // the head nor a cropped portion of a cheek is a stable mark.
            for (int y = 485; y < 545; ++y)
            for (int x = 442; x < 605; ++x)
            {
                var c = image.GetPixel(x, y);
                if (c.R < 68 || c.R > 174 || c.G > 41 || c.B > 60) continue;
                total += x;
                ++samples;
            }
            Check.That(samples > 700, "Passenger face not visible");
            return total / samples;
        }

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            using (var window = new OfficeWindow { ShowInTaskbar = false, ClientSize = new Size(1280, 720) })
            using (var surface = new WglSurface(window))
            using (var canvas = new Canvas3D(assets))
            using (var screen = new GameScreen(canvas))
            using (var room = new C2Room(assets, 2))
            {
                FrameCapture.CheckContext();
                var game = room.Guest;
                var ride = new W4bTrip(game, room.Sim, () => {
                    game.Key(Keys.E, room.Sim.Player(1).Focus.UseTarget != null);
                    room.Step();
                });
                ride.Board(0);
                ride.Rail();
                game.Key(Keys.D, true);
                int comparisons = 0;
                double peak = 0, prior = 0;
                var last = game.Room.View;
                for (int i = 0; i < 20; ++i)
                {
                    room.Step();
                    var view = game.Room.View;
                    Check.That(view.State.Seats.Contains("A") && view.State.Holders[1] == "cart" &&
                        view.Cart.Speed == 0, "Expected a stationary loaded turn");
                    screen.Draw(1280, 720, game);
                    double centre;
                    string path = i < 9 ? "W4c-seat-" + i + ".png" : null;
                    using (var image = FrameCapture.Read(window, path)) centre = FaceCentre(image);
                    surface.Present();
                    if (last.State == view.State && view.Cart.Yaw - last.Cart.Yaw > .04)
                    {
                        ++comparisons;
                        peak = Math.Max(peak, Math.Abs(centre - prior));
                    }
                    prior = centre;
                    last = view;
                }
                Console.WriteLine("Seated turns, {0} same-tick face comparisons, largest shift {1:F3} pixels",
                    comparisons, peak);
                Check.That(comparisons >= 6 && peak < 1, "Passenger twisted independently of the cart");
            }
            FrameCapture.CheckReleased();
        }
    }
}
