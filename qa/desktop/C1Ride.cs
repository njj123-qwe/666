using System;
using System.Collections.Generic;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class C1ProcessCase
    {
        private sealed class Ride
        {
            private readonly Player host;
            private readonly List<ClientProcess> guests;
            private readonly string title;
            private readonly bool[] grips = new bool[4];
            private readonly OfficeSimulation sim;
            private Snapshot State { get { return sim.Current; } }
            private const double East = Math.PI * .5, West = -East;

            internal Ride(Player player, List<ClientProcess> clients, string name)
            {
                host = player;
                guests = clients;
                title = name;
                sim = host.Game.Session.Simulation;
            }

            private void SnapshotAt(string label, bool picture = true)
            {
                string key = title + "-" + label;
                foreach (var client in guests) client.Ask(key + " " + State.Tick + (picture ? " photo" : " state"));
                string expected = host.Report(key, picture);
                Console.WriteLine("HOST " + expected);
                foreach (var client in guests) client.Expect(expected);
            }

            private static double Angle(double n) { return Math.Atan2(Math.Sin(n), Math.Cos(n)); }
            private void Step(int actor = 0, int forward = 0, int right = 0, int dx = 0, int dy = 0,
                bool brake = false, bool use = false, bool cancel = false)
            {
                Check.That(!State.Finished && State.Tick < 5000 && State.Connected.Count == guests.Count + 1,
                    "step outside room " + State.Tick);
                int localButtons = 0;
                for (int i = 0; i <= guests.Count; ++i)
                {
                    bool mute = sim.Player(i).Focus.UseTarget != null && State.Incident.Hazard == "M";
                    bool moving = i == actor;
                    int flags = (grips[i] ? 1 : 0) | (moving && brake ? 2 : 0) |
                        (moving && use || mute ? 4 : 0) | (moving && cancel ? 8 : 0);
                    if (i == 0) { localButtons = flags; continue; }
                    guests[i - 1].Ask("step " + (moving ? dx + " " + dy + " " + forward + " " + right : "0 0 0 0") +
                        " " + flags);
                }
                foreach (var client in guests) client.Expect("ok");
                host.Step(actor == 0 ? dx : 0, actor == 0 ? dy : 0, actor == 0 ? forward : 0,
                    actor == 0 ? right : 0, localButtons);
            }

            private void Aim(int slot, double yaw, double pitch = -.15)
            {
                var p = sim.Player(slot);
                Step(slot, dx: (int)Math.Round(Angle(yaw - p.Yaw) / .0025),
                    dy: (int)Math.Round((p.Pitch - pitch) / .0025));
            }

            private void Walk(int slot, double x, double y, double yaw)
            {
                Aim(slot, yaw);
                for (int k = 0; k < 360; ++k)
                {
                    var p = sim.Player(slot);
                    var d = new PlanPoint(x, y) - p.Position;
                    if (d.Length < (grips[slot] ? .053 : .071)) return;
                    double angle = Angle(Math.Atan2(d.X, -d.Y) - p.Yaw);
                    double dir = Math.Round(4 * angle / Math.PI) * Math.PI / 4;
                    Step(slot, (int)Math.Round(Math.Cos(dir)), (int)Math.Round(Math.Sin(dir)));
                }
                throw new Exception("Stuck walking to " + x + " " + y + " from " + sim.Player(slot).Position);
            }

            private void Grab(int slot, string id)
            {
                grips[slot] = true;
                Step();
                string held;
                Check.That(State.Holders.TryGetValue(slot, out held) && held == id,
                    "expected " + slot + " to hold " + id + " at " + State.Tick + ", got " + held);
            }

            private void Rest(int n)
            {
                for (int i = 0; i < n; ++i) Step();
            }

            private void Settle(int atLeast = 0)
            {
                Rest(atLeast);
                while (State.Tick % 5 != 0) Step();
            }

            private void ContestAndLoad()
            {
                for (int i = 0; i < 13; ++i) { Step(0, 1); Step(1, 1); }
                grips[0] = grips[1] = true;
                Step();
                Check.That(State.Holders.Count == 1 && State.Holders[0] == "A", "two people contested A");
                SnapshotAt("contested", false);
                grips[0] = grips[1] = false;
                Step();
                Grab(1, "A");
                SnapshotAt("handoff", false);
                Walk(1, 11.38, 13.80, East);
                Walk(0, 12, 10.77, Math.PI);
                Aim(0, Math.PI, -.20);
                Settle(13);
                SnapshotAt("partner");
                Walk(1, 12.43, 13.80, East);
                Walk(0, 12, 4, 0);
                Walk(0, 5.55, 4, West);
                Grab(0, sim.Passenger(1).Id);
                Walk(0, 12, 4, West);
                Walk(0, 12, 13.8, 0);
                Walk(0, 12.44, 13.8, East);
                Settle(28);
                Check.That(sim.Player(0).Focus.Hand == HandAction.Seat && sim.Player(1).Focus.Hand == HandAction.Seat,
                    "both players should be able to board");
                SnapshotAt("ready-to-load");
                grips[0] = grips[1] = false;
                Step();
                Check.That(State.Seats[0] == sim.Passenger(1).Id && State.Seats[1] == "A", "same-step seats");
                SnapshotAt("two-seats", false);
                Walk(0, 13.8, 14.96, 0);
                Walk(1, 13.8, 14.96, 0);
                Settle(20);
                SnapshotAt("loaded");
                grips[0] = grips[1] = true;
                Step();
                Check.That(State.Holders.Count == 1 && State.Holders[0] == "cart", "two people contested cart");
                SnapshotAt("rail", false);
                grips[0] = grips[1] = false;
                Step();
                Grab(1, "cart");
                SnapshotAt("driver", false);
            }

            private void DeliverPair()
            {
                Walk(0, 10.77, 7.67, 2.62);
                Aim(0, 2.62, -.2);
                while (sim.Effects.RemainingTicks > 0) Step();
                for (int i = 0; i < 10; ++i) Step(1, right: -1, brake: true);
                for (int i = 0; i < 115 && sim.Cart.Position.X > 12.28; ++i) Step(1, 1);
                for (int i = 0; i < 10; ++i) Step(1, 1, 1);
                while (State.Tick % 5 != 0) Step(1, 1);
                SnapshotAt("drive");
                double lead = (sim.Effects.Gear == "K" ? 1.125 : 1.50) * (State.Seats.Contains("C") ? 1.2 : 1);
                for (int i = 0; i < 130 && sim.Cart.Position.Y > 1.92 + lead; ++i) Step(1, 1);
                for (int i = 0; i < 110 && State.Delivered.Count < 2; ++i) Step(1, brake: true);
                Check.That(State.Stamped.Count == 2 && State.Points == 230,
                    "two passengers must both stamp, got " + State.Points + " at " + sim.Cart.Position);
                SnapshotAt("pair-stamp");
                grips[1] = false;
                Step();
            }

            private void HandTrip(int who, int index, double x, double y, double yaw, double lane)
            {
                Walk(who, 12, lane, 0);
                Walk(who, x, y, yaw);
                var rider = sim.Passenger(index);
                Grab(who, rider.Id);
                Rest(12);
                // Cross between the desks with the passenger aligned along
                // the corridor. Facing south would tow into the lower island.
                Walk(who, 12, lane, lane == 8 ? (x < 12 ? East : West) : yaw);
                Walk(who, 12, 3.64, 0);
                for (int i = 0; i < 100 && !State.Delivered.Contains(rider.Id); ++i) Step();
                Check.That(State.Delivered.Contains(rider.Id), "missing stamp " + rider.Id + " at " +
                    sim.Passenger(index).Position + ", player " + sim.Player(who).Position);
                grips[who] = false;
                Step();
            }

            internal void Play()
            {
                SnapshotAt("open");
                ContestAndLoad();
                DeliverPair();
                HandTrip(1, 3, 19.17, 3.94, East, 4);
                HandTrip(0, 4, 4, 8.29, Math.PI, 8);
                if (guests.Count == 3)
                {
                    HandTrip(2, 5, 9.6, 13.8, West, 13.8);
                    HandTrip(3, 6, 19.95, 7.24, Math.PI, 8);
                }
                Check.That(State.Passed && sim.Player(0).Focus.AtPanel, "missed quota or panel");
                for (int i = 0; i < 50; ++i) Step(use: true);
                Check.That(State.VoteRemaining == 150, "3s vote");
                SnapshotAt("vote");
                Step(1, cancel: true);
                Check.That(State.CooldownRemaining == 250 && State.VoteRemaining == 0, "guest veto");
                SnapshotAt("veto", false);
                Rest(250);
                for (int i = 0; i < 50; ++i) Step(use: true);
                Rest(150);
                Check.That(State.Reason == RoundEnd.ClockOut && State.Points == State.Need * 100 + 30,
                    "end state " + State.Reason + " " + State.Points);
                SnapshotAt("finish");
            }
        }
    }
}
