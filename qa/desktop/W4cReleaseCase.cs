using System;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class W4cReleaseCase
    {
        private static void FreeLook(OfficeAssets assets)
        {
            using (var room = new C2Room(assets, 2))
            {
                var game = room.Guest;
                var ride = new W4bTrip(game, room.Sim, () => room.Step());
                ride.Rail();
                game.Key(Keys.W, true);
                room.Step(22);
                game.Key(Keys.LButton, false);
                room.Step();
                double peak = 0;
                for (int i = 0; i < 10; ++i)
                {
                    game.Look(16, 4);
                    room.Step();
                    var eye = game.Room.View.People[1];
                    peak = Math.Max(peak, Math.Abs(eye.Yaw - ride.Me.Yaw));
                    Check.That(Math.Abs(eye.Pitch - ride.Me.Pitch) < .00001, "Pitch lost after releasing");
                }
                Console.WriteLine("Walking after release, immediate yaw error {0:F5}rad", peak);
                Check.That(peak < .00001, "Post-release mouse look must not wait for the cart");
            }
        }

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            int runs = 0, jumps = 0, rewinds = 0;
            double eye = 0, cart = 0, angle = 0, reverse = 0;
            foreach (int duration in new[] { 47, 48, 49, 50, 51 })
            foreach (int brakes in new[] { 0, 7, 45 })
            foreach (bool walk in new[] { false, true })
            using (var room = new C2Room(assets, 2))
            {
                var game = room.Guest;
                var ride = new W4bTrip(game, room.Sim, () => room.Step());
                ride.Rail();
                game.Key(Keys.W, true);
                game.Key(Keys.A, true);
                room.Step(9);
                game.Key(Keys.A, false);
                room.Step(duration - 18);
                game.Key(Keys.D, true);
                room.Step(9);
                Check.That(room.Sim.Cart.Speed > 5.1, "Release test needs a moving start");
                game.Key(Keys.D, false);
                game.Key(Keys.W, false);
                game.Key(Keys.Space, true);
                room.Step(brakes);
                var last = game.Room.View;
                game.Key(Keys.Space, false);
                game.Key(Keys.LButton, false);
                bool jump = false, backward = false;
                for (int i = 0; i < 50; ++i)
                {
                    game.Key(Keys.W, walk && i < 14);
                    room.Step();
                    var view = game.Room.View;
                    Check.That(!room.State.Holders.ContainsKey(1) && !view.State.Holders.ContainsKey(1) &&
                        view.State == game.Room.Frame.State, "Release delayed or hidden");
                    var move = view.People[1].Position - last.People[1].Position;
                    var roll = view.Cart.Position - last.Cart.Position;
                    double yaw = view.People[1].Yaw - last.People[1].Yaw;
                    double degrees = Math.Abs(Math.Atan2(Math.Sin(yaw), Math.Cos(yaw))) * 180 / Math.PI;
                    double retreat = Math.Max(move.Y, roll.Y); // facing north at release
                    eye = Math.Max(eye, move.Length);
                    cart = Math.Max(cart, roll.Length);
                    angle = Math.Max(angle, degrees);
                    reverse = Math.Max(reverse, retreat);
                    if (move.Length > .17 || roll.Length > .14 || degrees > 3.2) jump = true;
                    if (retreat > .005) backward = true;
                    last = view;
                }
                if (jump) ++jumps;
                if (backward) ++rewinds;
                ++runs;
                Check.That(last.People[1].Position.DistanceTo(ride.Me.Position) < .001 &&
                    last.Cart.Position.DistanceTo(room.Sim.Cart.Position) < .001 &&
                    Math.Abs(last.People[1].Yaw - ride.Me.Yaw) < .00001, "Residual drift after letting go");
            }
            Console.WriteLine("Releases={0} jumps={1} rewinds={2} maxima eye={3:F4}m cart={4:F4}m " +
                "yaw={5:F4} deg backwards={6:F4}m", runs, jumps, rewinds, eye, cart, angle, reverse);
            Check.That(jumps + rewinds == 0, "Letting go must not lurch forward or replay earlier motion");
            FreeLook(assets);
        }
    }
}
