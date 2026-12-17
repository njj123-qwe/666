using System;
using System.Windows.Forms;
using OffDuty.Net;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    // Measure exactly what GameScreen draws, once per real game step. The
    // driver is the local guest, not the host or a buffered spectator.
    internal static class W4cDriverCase
    {
        private static double Degrees(double angle)
        {
            return Math.Atan2(Math.Sin(angle), Math.Cos(angle)) * 180 / Math.PI;
        }

        private sealed class Trace
        {
            private readonly C2Room room;
            private RoomFrame host, view;
            private int count, moving, turned, actual, loaded, frames;
            private double eyeStep, cartStep, yawStep, wheelStep, lag, confirmed, turnLag;
            private double rotation, shown, travel, displayed;
            private double look, pitch;

            internal Trace(C2Room game)
            {
                room = game;
                host = game.Host.Room.Frame;
                view = game.Guest.Room.View;
                look = view.People[1].Yaw - view.Cart.Yaw;
                pitch = view.People[1].Pitch;
            }

            internal void Step(int dx = 0, int dy = 0)
            {
                if (dx != 0 || dy != 0) room.Guest.Look(dx, dy);
                look += dx * .0025;
                pitch -= dy * .0025;
                room.Step();
                var server = room.Host.Room.Frame;
                var frame = room.Guest.Room.Frame;
                var next = room.Guest.Room.View;
                var me = next.People[1];
                Check.That(server == room.Host.Room.View && next.State == frame.State &&
                    next.Effects == frame.Effects && next.State.Holders[1] == "cart", "Unconfirmed view");
                Check.That(Math.Abs(Degrees(me.Yaw - next.Cart.Yaw - look)) < .001 &&
                    Math.Abs(me.Pitch - pitch) < .00001, "Mouse aim delayed or applied twice");
                Check.That(me.Position.DistanceTo(next.Cart.Trail) < .001, "Hands left the cart");
                foreach (var rider in next.Riders)
                {
                    int seat = next.State.Seats.IndexOf(rider.Id);
                    if (seat < 0) continue;
                    ++loaded;
                    Check.That(rider.Position.DistanceTo(next.Cart.Seat(seat)) < .001, "Passenger left seat");
                }
                double truth = Degrees(server.Cart.Yaw - host.Cart.Yaw);
                double turn = Degrees(next.Cart.Yaw - view.Cart.Yaw);
                double eye = Degrees(me.Yaw - view.People[1].Yaw - dx * .0025);
                double step = next.Cart.Position.DistanceTo(view.Cart.Position);
                ++count;
                if (next.State.Tick != view.State.Tick) ++frames;
                if (Math.Abs(turn) > .1) ++turned;
                if (Math.Abs(truth) > .1) ++actual;
                if (step > .001) ++moving;
                rotation += Math.Abs(truth);
                shown += Math.Abs(turn);
                travel += server.Cart.Position.DistanceTo(host.Cart.Position);
                displayed += step;
                eyeStep = Math.Max(eyeStep, me.Position.DistanceTo(view.People[1].Position));
                cartStep = Math.Max(cartStep, step);
                yawStep = Math.Max(yawStep, Math.Abs(eye));
                wheelStep = Math.Max(wheelStep, Math.Abs(turn));
                lag = Math.Max(lag, me.Position.DistanceTo(server.People[1].Position));
                confirmed = Math.Max(confirmed, me.Position.DistanceTo(frame.People[1].Position));
                turnLag = Math.Max(turnLag, Math.Abs(Degrees(next.Cart.Yaw - server.Cart.Yaw)));
                room.Guest.Advance(TimeSpan.Zero);
                var repeat = room.Guest.Room.View;
                if (next.State == repeat.State)
                    Check.That(repeat.Cart.Yaw == next.Cart.Yaw && repeat.People[1].Yaw == me.Yaw &&
                        repeat.People[1].Position.DistanceTo(me.Position) == 0 &&
                        repeat.Cart.Position.DistanceTo(next.Cart.Position) == 0, "Zero-time pump moved driver");
                view = next;
                host = server;
            }

            internal bool Finished(bool delivery)
            {
                Console.WriteLine("{0} samples={1} frames={2} turns={3}/{4} sum={5:F3}/{6:F3} deg " +
                    "moving={7} travel={8:F4}/{9:F4} m loaded={10} peaks eye/cart={11:F4}/{12:F4} deg " +
                    "{13:F4}/{14:F4} m max lag host/confirmed={15:F4}/{16:F4} m host={17:F3} deg",
                    delivery ? "Loaded" : "Pivot", count, frames, turned, actual, shown, rotation, moving,
                    displayed, travel, loaded, yawStep, wheelStep, eyeStep, cartStep, lag, confirmed, turnLag);
                Check.That(delivery ? loaded == count && travel > 10 && actual >= 18 :
                    rotation > 720 && actual > 265, "No sustained drive");
                Check.That(Math.Abs(Degrees(view.Cart.Yaw - host.Cart.Yaw)) < .001 &&
                    view.People[1].Position.DistanceTo(host.People[1].Position) < .001, "Did not settle");
                return yawStep <= 3.2 && wheelStep <= 3.2 && eyeStep <= .17 && cartStep <= .14 &&
                    lag < .42 && turnLag < 10 && turned >= actual * .93 && Math.Abs(rotation - shown) < 1 &&
                    Math.Abs(travel - displayed) < .025 && (!delivery || moving > 95);
            }
        }

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            bool delivery, turns;
            using (var room = new C2Room(assets, 2))
            {
                Trace trace = null;
                var ride = new W4bTrip(room.Guest, room.Sim, () => {
                    room.Guest.Key(Keys.E, room.Sim.Player(1).Focus.UseTarget != null);
                    if (trace == null) room.Step(); else trace.Step();
                });
                ride.Board(0);
                ride.Rail();
                trace = new Trace(room);
                ride.Drive();
                ride.Park();
                ride.Wait(8);
                delivery = trace.Finished(true);
            }
            using (var room = new C2Room(assets, 4))
            {
                new W4bTrip(room.Guest, room.Sim, () => room.Step()).Rail();
                var trace = new Trace(room);
                foreach (var key in new[] { Keys.A, Keys.D })
                {
                    room.Guest.Key(key, true);
                    for (int i = 0; i < 144; ++i)
                    {
                        int amount = i >= 35 && i < 66 ? (key == Keys.A ? 1 : -1) : 0;
                        trace.Step(6 * amount, -3 * amount);
                    }
                    room.Guest.Key(key, false);
                    for (int i = 0; i < 12; ++i) trace.Step();
                }
                turns = trace.Finished(false);
            }
            Check.That(delivery && turns, "Guest steering must follow each step, including between snapshots");
        }
    }
}
