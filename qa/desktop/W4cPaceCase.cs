using System;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class W4cPaceCase
    {
        private static double Angle(double radians)
        {
            return Math.Atan2(Math.Sin(radians), Math.Cos(radians));
        }

        private static void StandBesideCart(C2Room room, W4bTrip trip)
        {
            trip.Face(0);
            room.Guest.Key(Keys.D, true);
            room.Step(10);
            room.Guest.Key(Keys.D, false);
            room.Aim(1, room.Sim.Cart.Handle);
        }

        private static bool Approach(OfficeAssets assets, bool side)
        {
            using (var room = new C2Room(assets, 2))
            {
                var game = room.Guest;
                var trip = new W4bTrip(game, room.Sim, () => room.Step());
                if (side) StandBesideCart(room, trip);
                else trip.Walk(13.8, 14.96, 0);
                room.Step(6);
                trip.Hold("cart");
                var last = game.Room.View.People[1];
                double gap = last.Position.DistanceTo(room.Sim.Cart.Trail);
                double peak = 0, step = 0, behind = 0;
                int attached = -1, confirmed = -1;
                for (int i = 0; i < 32; ++i)
                {
                    room.Step();
                    var me = game.Room.View.People[1];
                    var pose = game.Room.Frame;
                    if (attached < 0 && me.Position.DistanceTo(room.Sim.Cart.Trail) < .001) attached = i;
                    if (confirmed < 0 && pose.People[1].Position.DistanceTo(pose.Cart.Trail) < .001) confirmed = i;
                    behind = Math.Max(behind, me.Position.DistanceTo(trip.Me.Position));
                    step = Math.Max(step, me.Position.DistanceTo(last.Position));
                    peak = Math.Max(peak, Math.Abs(Angle(me.Yaw - last.Yaw)));
                    last = me;
                }
                Console.WriteLine("Approach side={0} gap={1:F4}m confirmed={2} attached={3} " +
                    "peak={4:F4}m / {5:F4} rad lag={6:F4}m", side, gap, confirmed, attached, step, peak, behind);
                Check.That(confirmed >= 0 && attached >= confirmed && Math.Abs(Angle(last.Yaw)) < .001 &&
                    (side ? gap > 1 : gap > .001 && gap < .13), "Missing approach or pre-emptive grab");
                return step <= .17 && peak <= .171 && attached - confirmed <= (side ? 3 : 0);
            }
        }

        // Opposite mouse inputs interrupt the same automatic turn. After
        // removing each look delta the two views must agree on every step,
        // including the first acknowledgement and the next steering input.
        private static bool LookDuringApproach(OfficeAssets assets, int first, bool continuous)
        {
            var baseline = new double[36];
            double peak = 0, aim = 0, residual = 0, total = 0;
            foreach (int sign in new[] { -1, 1 })
            using (var room = new C2Room(assets, 2))
            {
                var game = room.Guest;
                var trip = new W4bTrip(game, room.Sim, () => room.Step());
                StandBesideCart(room, trip);
                room.Step(6);
                trip.Hold("cart");
                var start = game.Room.View.People[1];
                double previous = start.Yaw, mouse = 0, shown = 0;
                Check.That(start.Position.DistanceTo(room.Sim.Cart.Trail) > 1, "Need a real side approach");
                for (int step = 1; step <= baseline.Length; step++)
                {
                    int dx = step == first ? 1 : continuous && step > first && step <= first + 6
                        ? (step % 2 == 0 ? 4 : -3) : 0;
                    if (dx != 0) game.Look(sign * dx, -sign * dx);
                    mouse += sign * dx * .0025;
                    game.Key(Keys.A, step >= 21 && step < 28);
                    room.Step();
                    var view = game.Room.View;
                    var me = view.People[1];
                    Check.That(view.State == game.Room.Frame.State && view.State.Holders[1] == "cart",
                        "A look changed the grip or confirmed state");
                    double corrected = Angle(me.Yaw - mouse);
                    double change = Angle(corrected - previous);
                    previous = corrected;
                    if (step <= 20)
                    {
                        Check.That(view.Cart.Yaw == 0, "The approach must precede steering");
                        peak = Math.Max(peak, Math.Abs(change));
                        shown += Math.Abs(change);
                    }
                    if (sign < 0) baseline[step - 1] = corrected;
                    else aim = Math.Max(aim, Math.Abs(Angle(corrected - baseline[step - 1])));
                    aim = Math.Max(aim, Math.Abs(me.Pitch - start.Pitch - mouse));
                    game.Advance(TimeSpan.Zero);
                    Check.That(game.Room.View.People[1].Yaw == me.Yaw, "A zero-time poll replayed the turn");
                }
                var end = game.Room.View;
                double automatic = Angle(trip.Me.Yaw - start.Yaw - mouse - room.Sim.Cart.Yaw);
                Check.That(Math.Abs(automatic) > .25 && room.Sim.Cart.Yaw < -.3,
                    "Need both an interrupted turn and subsequent steering");
                total = Math.Max(total, Math.Abs(shown - Math.Abs(automatic)));
                residual = Math.Max(residual, Math.Abs(Angle(end.People[1].Yaw - trip.Me.Yaw)));
            }
            Console.WriteLine("Approach look step={0} continuous={1} peak={2:F5}rad " +
                "aim={3:F6}rad travel error={4:F6}rad final={5:F6}rad", first, continuous, peak, aim, total, residual);
            return peak <= .171 && aim < .00001 && total < .00001 && residual < .00001;
        }

        private static bool Cadence(OfficeAssets assets, int hostMs, int guestMs)
        {
            using (var room = new C2Room(assets, 2))
            {
                var game = room.Guest;
                var trip = new W4bTrip(game, room.Sim, () => room.Step());
                trip.Rail();
                var last = game.Room.View.People[1];
                int frames = 0, first = -1, start = room.State.Tick;
                double lag = 0, heading = 0, biggest = 0;
                game.Key(Keys.D, true);
                for (int t = 1; t <= 3200; ++t)
                {
                    if (t == 2400) game.Key(Keys.D, false);
                    if (t % hostMs == 0) room.Host.Advance(TimeSpan.FromMilliseconds(hostMs));
                    if (t % guestMs != 0) continue;
                    game.Advance(TimeSpan.FromMilliseconds(guestMs));
                    var view = game.Room.View;
                    var me = view.People[1];
                    Check.That(view.State == game.Room.Frame.State && me.Position.DistanceTo(view.Cart.Trail) < .001,
                        "Driver and cart clocks diverged");
                    double angle = Angle(me.Yaw - last.Yaw);
                    Check.That(angle >= -1e-6, "Unexpected reverse steering");
                    lag = Math.Max(lag, Math.Abs(Angle(me.Yaw - trip.Me.Yaw)));
                    if (first < 0 && angle > .001) first = t;
                    heading += angle;
                    biggest = Math.Max(biggest, angle * 1000 / guestMs);
                    ++frames;
                    last = me;
                }
                Console.WriteLine("Host/guest={0}/{1}ms frames={2} first={3}ms rotation={4:F4} rad " +
                    "lag={5:F4} rad peak={6:F4} rad/s", hostMs, guestMs, frames, first, heading, lag, biggest);
                return room.State.Tick - start == 3200 / hostMs * hostMs / 20 &&
                    heading > 5 && heading < 6.5 && first > 0 && first <= 200 && lag < .40 &&
                    Math.Abs(Angle(last.Yaw - trip.Me.Yaw)) < .001 && biggest < 5;
            }
        }

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            bool good = Approach(assets, false);
            good &= Approach(assets, true);
            bool looking = true;
            foreach (int first in new[] { 3, 4, 5 })
            foreach (bool continuous in new[] { false, true })
                looking &= LookDuringApproach(assets, first, continuous);
            Check.That(looking, "Mouse input must not release several automatic turn steps at once");
            foreach (var pair in new[] { new[] { 20, 20 }, new[] { 16, 7 }, new[] { 33, 11 },
                new[] { 13, 27 }, new[] { 25, 42 }, new[] { 16, 67 } })
                good &= Cadence(assets, pair[0], pair[1]);
            Check.That(good, "Guest should approach without stutter, attach promptly and turn at different frame rates");
        }
    }
}
