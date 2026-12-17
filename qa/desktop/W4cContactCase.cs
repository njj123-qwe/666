using System;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class W4cContactCase
    {
        private static void Safe(C2Room room)
        {
            var pose = room.Guest.Room.View;
            var frame = room.Guest.Room.Frame;
            Check.That(pose.State == frame.State && pose.Effects == frame.Effects &&
                pose.Cart.Speed == frame.Cart.Speed && pose.Cart.YawRate == frame.Cart.YawRate &&
                pose.Cart.Nudge == frame.Cart.Nudge && pose.People[1].Focus.Equals(frame.People[1].Focus),
                "Only the displayed pose may change");
            Check.That(OfficeLayout.CanStand(pose.People[1].Position, OfficeLayout.PlayerRadius) &&
                OfficeLayout.CanStand(pose.Cart.Position, OfficeLayout.CartRadius), "Unsafe interpolated pose");
        }

        private static void Chair(OfficeAssets assets, int mouse)
        {
            using (var room = new C2Room(assets, 2, null, 7))
            {
                var game = room.Guest;
                var trip = new W4bTrip(game, room.Sim, () => room.Step());
                trip.Board(0);
                trip.Rail();
                game.Look(mouse, 0);
                Check.That(room.State.Incident.Hazard == "T" && room.State.Incident.Elapsed < 215,
                    "Expected the chair warning");
                room.Step(215 - room.State.Incident.Elapsed);
                trip.Drive();
                int contacts = 0;
                double peak = 0, yaw = 0, lag = 0, speed = 0;
                var last = game.Room.View.People[1];
                for (int i = 0; i < 50; ++i)
                {
                    room.Step();
                    Safe(room);
                    var view = game.Room.View;
                    var me = view.People[1];
                    if (room.Sim.Cart.Nudge != 0)
                    {
                        ++contacts;
                        speed = room.Sim.Cart.Speed;
                        Check.That((view.Effects.Pulse.Flags & Cue.Nudge) != 0 &&
                            view.Effects.Pulse.Flags == room.Sim.Effects.Pulse.Flags && view.State.Tick == room.State.Tick,
                            "Impact cue must be immediate");
                    }
                    peak = Math.Max(peak, me.Position.DistanceTo(last.Position));
                    // Finish any visible part of the preceding right turn.
                    // Once the cart is travelling north, the chair cannot
                    // redirect the driver's gaze or reverse that turn.
                    yaw = Math.Max(yaw, Math.Max(last.Yaw - me.Yaw, me.Yaw - trip.Me.Yaw));
                    lag = Math.Max(lag, me.Position.DistanceTo(trip.Me.Position));
                    last = me;
                }
                Console.WriteLine("Chair mouse={0} impacts={1} speed={2:F3}m/s peak={3:F4}m " +
                    "kick={4:F5}rad lag={5:F4}m", mouse, contacts, speed, peak, yaw, lag);
                Check.That(contacts == 1 && speed > 5.1, "Missing full speed contact");
                Check.That(peak <= .171 && yaw < .001 && Math.Abs(last.Yaw - trip.Me.Yaw) < .001,
                    "A chair may turn the cart, not jerk the driver's head");
            }
        }

        private static void WallAndRecovery(OfficeAssets assets)
        {
            using (var room = new C2Room(assets, 2))
            {
                var game = room.Guest;
                var trip = new W4bTrip(game, room.Sim, () => room.Step());
                trip.Rail();
                int contacts = 0;
                for (int i = 0; i < 245; ++i)
                {
                    game.Key(Keys.W, i < 62);
                    game.Key(Keys.D, i >= 45 && i < 141);
                    game.Key(Keys.S, i >= 95 && i < 216);
                    game.Key(Keys.Space, i >= 216);
                    room.Step();
                    Safe(room);
                    if (!OfficeLayout.CanStand(room.Sim.Cart.Position, OfficeLayout.CartRadius + .002)) ++contacts;
                }
                Check.That(contacts > 5, "Route did not touch a wall");
                game.Key(Keys.R, true);
                room.Step(59);
                Check.That(room.Sim.Cart.RecoveryCooldown == 0, "Early recovery");
                room.Step();
                game.Key(Keys.R, false);
                var dock = room.Sim.Cart;
                Check.That(dock.RecoveryCooldown == 150 && !room.State.Holders.ContainsKey(1),
                    "Recovery must release driver");
                for (int i = 0; i < 8; ++i)
                {
                    Safe(room);
                    var view = game.Room.View;
                    Check.That(view.Cart.Position.DistanceTo(dock.Position) < .001 &&
                        view.Cart.Yaw == dock.Yaw && !view.State.Holders.ContainsKey(1), "Recovery replayed stale pose");
                    room.Step();
                }
                Console.WriteLine("Wall contact steps={0} safe poses=253 recovery cooldown={1}", contacts, dock.RecoveryCooldown);
            }
        }

        private static void DropAndVote(OfficeAssets assets)
        {
            using (var room = new C2Room(assets, 2))
            {
                var host = new C2Trip(room.Host, () => room.Step());
                host.ReachPanel();
                host.BoardLastAndReturnToPanel();
                var game = room.Guest;
                var trip = new W4bTrip(game, room.Sim, () => room.Step());
                trip.Rail();
                trip.Drive();
                room.Host.Key(Keys.E, true);
                for (int i = 0; i < 75 && room.Sim.Cart.Position.Y > 5.85; ++i) room.Step();
                Check.That(room.Sim.Cart.Speed > 5 && room.State.Seats.Contains("C"), "No loaded corner");
                game.Key(Keys.D, true);
                int vote = 0, warning = 0, drop = 0;
                for (int i = 0; i < 36; ++i)
                {
                    room.Step();
                    Safe(room);
                    var pose = game.Room.View;
                    if (room.State.VoteRemaining == 150)
                    {
                        Check.That(game.Room.CanCancel && pose.State.Tick == room.State.Tick, "Delayed vote");
                        vote = room.State.Tick;
                        room.Host.Key(Keys.E, false);
                        C1Case.Press(game, Keys.Q);
                    }
                    if (pose.Effects.SlipSide != 0 && warning == 0)
                    {
                        warning = room.State.Tick;
                        Check.That(pose.Effects.SlipSide == -1 && pose.State.Tick == room.State.Tick, "Wrong skid cue");
                    }
                    if (room.State.Slip.DroppedId == "C")
                    {
                        drop = room.State.Tick;
                        Check.That(pose.State.Tick == drop && pose.State.Slip.DroppedId == "C" &&
                            !pose.State.Seats.Contains("C") && (pose.Effects.Pulse.Flags & Cue.Drop) != 0,
                            "Driver missed a confirmed fall");
                        game.Key(Keys.D, false);
                        game.Key(Keys.W, false);
                        game.Key(Keys.Space, true);
                    }
                    if (pose.State.Seats.Contains("C"))
                        Check.That(pose.Riders[2].Position.DistanceTo(pose.Cart.Seat(pose.State.Seats.IndexOf("C"))) < .001 &&
                            pose.Riders[2].Yaw == pose.Cart.Yaw, "Rider moved separately before the fall");
                }
                Console.WriteLine("Skid tick={0} proposal={1} drop={2} cooldown={3}", warning, vote, drop,
                    room.State.CooldownRemaining);
                Check.That(warning > 0 && drop > warning && vote > 0 && room.State.CooldownRemaining > 0 &&
                    !game.Room.View.State.Seats.Contains("C"), "Missing fall or veto");
            }
        }

        private static void Handover(OfficeAssets assets)
        {
            using (var room = new C2Room(assets, 3))
            {
                new W4bTrip(room.Guest, room.Sim, () => room.Step()).Rail();
                var next = room.Players[2];
                room.Aim(2, room.Sim.Cart.Handle);
                room.Guest.Key(Keys.A, true);
                room.Step(5);
                C1Case.Press(room.Guest, Keys.Escape, Keys.End, Keys.Enter);
                room.Step(2);
                Check.That(room.State.ExtraTicks > 0 && room.State.Holders.Count == 0, "Disconnected owner stayed");
                room.Aim(2, room.Sim.Cart.Handle);
                next.Key(Keys.LButton, true);
                room.Step();
                Check.That(next.Room.View.State.Holders[2] == "cart", "New driver could not take over");
                room.Step(22);
                next.Key(Keys.D, true);
                room.Step(21);
                next.Key(Keys.D, false);
                room.Step(8);
                Check.That(next.Room.View.Cart.Yaw > .7 && next.Room.View.People[2].Position.DistanceTo(
                    next.Room.View.Cart.Trail) < .001, "New driver did not follow their own input");
                next.Key(Keys.LButton, false);
                long old = room.State.RoundId;
                room.Step(room.State.Remaining);
                room.Wait(() => next.Page == GamePage.Results);
                C1Case.Press(room.Host, Keys.Enter);
                C1Case.Press(next, Keys.Enter, Keys.Enter);
                room.Wait(() => next.Room.Slot == 1 && room.Host.Room.ReadyToOpen);
                C1Case.Press(room.Host, Keys.Enter);
                room.Wait(() => next.Playing);
                var fresh = next.Room.View;
                Check.That(fresh.State.RoundId > old && fresh.State.Tick == 0 && fresh.State.ExtraTicks == 0 &&
                    fresh.State.Holders.Count == 0 && fresh.Cart.Yaw == 0 &&
                    fresh.People[1].Position.DistanceTo(room.Sim.Player(1).Position) == 0,
                    "Old driver leaked into the next shift");
                Console.WriteLine("Disconnected P2, P3 retook the cart and returned as P2 in round " + fresh.State.RoundId);
            }
        }

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            Chair(assets, 14);
            Chair(assets, 0);
            WallAndRecovery(assets);
            DropAndVote(assets);
            Handover(assets);
        }
    }
}
