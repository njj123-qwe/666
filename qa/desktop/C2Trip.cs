using System;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // One ordinary keyboard user takes the centre lane and the wide aisle.
    // The test observes the same poses available to the player. No teleport.
    internal sealed class C2Trip
    {
        private readonly GameFlow host;
        private readonly Action step;
        private readonly OfficeSimulation sim;
        private Snapshot State { get { return sim.Current; } }

        internal C2Trip(GameFlow game, Action advance)
        {
            host = game;
            step = advance;
            sim = game.Session.Simulation;
        }

        private void Step()
        {
            Check.That(!State.Finished, "Trip ended at " + State.Tick);
            host.Key(Keys.E, sim.Player(0).Focus.UseTarget != null && State.Incident.Hazard == "M");
            step();
        }

        private void Face(double yaw)
        {
            double turn = yaw - sim.Player(0).Yaw;
            host.Look((int)Math.Round(Math.Atan2(Math.Sin(turn), Math.Cos(turn)) / .0025), 0);
            Step();
        }

        private void Walk(double x, double y, double yaw)
        {
            Face(yaw);
            for (int i = 0; i < 380; ++i)
            {
                var p = sim.Player(0);
                var delta = new PlanPoint(x, y) - p.Position;
                if (delta.Length < (State.Holders.ContainsKey(0) ? .054 : .072))
                {
                    host.Key(Keys.W, false);
                    host.Key(Keys.S, false);
                    host.Key(Keys.D, false);
                    host.Key(Keys.A, false);
                    return;
                }
                var facing = Math.Atan2(delta.X, -delta.Y) - p.Yaw;
                var dir = Math.Round(facing * 4 / Math.PI) * Math.PI / 4;
                host.Key(Keys.W, Math.Cos(dir) > .5);
                host.Key(Keys.S, Math.Cos(dir) < -.5);
                host.Key(Keys.D, Math.Sin(dir) > .5);
                host.Key(Keys.A, Math.Sin(dir) < -.5);
                Step();
            }
            throw new Exception("Stuck walking to " + x + "/" + y + " at " + sim.Player(0).Position);
        }

        private void Deliver(int index, double x, double y, double lane)
        {
            if (index != 0) Walk(12, lane, 0);
            Walk(x, y, 0);
            var rider = sim.Passenger(index);
            var d = rider.Position - sim.Player(0).Position;
            Face(Math.Atan2(d.X, -d.Y));
            host.Key(Keys.LButton, true);
            Step();
            string held;
            Check.That(State.Holders.TryGetValue(0, out held) && held == rider.Id,
                "Pickup " + rider.Id + " got " + held + " at " + sim.Player(0).Position + " focus " + sim.Player(0).Focus.Prompt);
            for (int i = 0; i < 10; ++i) Step();
            if (index != 0) Walk(12, lane, (x < 12 ? 1 : -1) * Math.PI / 2);
            Walk(12, 3.64, 0);
            for (int i = 0; i < 100 && !State.Delivered.Contains(rider.Id); ++i) Step();
            host.Key(Keys.LButton, false);
            Check.That(State.Delivered.Contains(rider.Id), "Missed stamp " + rider.Id + " " + sim.Passenger(index).Position);
            if (!State.Finished) Step();
        }

        internal void ReachPanel()
        {
            Deliver(0, 11.55, 12, 12);
            Deliver(1, 5.48, 4, 4);
            Deliver(3, 19.17, 3.93, 4);
            Deliver(4, 4, 8.29, 8);
            if (State.Need >= 5) Deliver(5, 9.6, 13.8, 13.8);
            if (State.Need >= 6) Deliver(6, 19.95, 7.24, 8);
            Check.That(State.Passed && sim.Player(0).Focus.AtPanel, "Missed quota or panel");
        }

        internal void LastTrip()
        {
            Deliver(2, 19.68, State.Total == 7 ? 8.54 : 8.25, 8);
        }

        internal void BoardLastAndReturnToPanel()
        {
            Walk(12, 8, 0);
            Walk(19.68, 8.25, 0);
            var rider = sim.Passenger(2);
            var d = rider.Position - sim.Player(0).Position;
            Face(Math.Atan2(d.X, -d.Y));
            host.Key(Keys.LButton, true);
            for (int i = 0; i < 12; ++i) Step();
            Check.That(State.Holders[0] == rider.Id, "wrong final rider");
            Walk(12, 8, Math.PI / 2);
            Walk(12, 13.8, 0);
            Walk(12.45, 13.8, Math.PI / 2);
            for (int i = 0; i < 34; ++i) Step();
            host.Key(Keys.LButton, false);
            Step();
            Walk(12, 3.64, 0);
            Check.That(State.Seats.Contains(rider.Id) && sim.Player(0).Focus.AtPanel &&
                State.Total == State.Delivered.Count + 1, "last rider aboard while host is at panel");
        }
    }
}
