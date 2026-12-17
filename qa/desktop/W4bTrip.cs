using System;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Send ordinary keyboard and integer mouse input. Observe the shared
    // simulation on the host even when the keyboard belongs to a guest.
    internal sealed class W4bTrip
    {
        internal readonly GameFlow Game;
        internal readonly OfficeSimulation Sim;
        private readonly Action step;
        private readonly int slot;
        internal PlayerBody Me { get { return Sim.Player(slot); } }
        internal Snapshot State { get { return Sim.Current; } }
        internal const double East = Math.PI / 2;

        internal W4bTrip(GameFlow game, OfficeSimulation sim, Action advance)
        {
            Game = game;
            Sim = sim;
            slot = game.Room == null ? 0 : game.Room.Slot;
            step = advance;
        }

        internal void Wait(int count)
        {
            for (int i = 0; i < count; ++i) step();
        }

        internal void Face(double yaw)
        {
            double turn = yaw - Me.Yaw;
            Game.Look((int)Math.Round(Math.Atan2(Math.Sin(turn), Math.Cos(turn)) / .0025), 0);
            step();
        }

        internal void Walk(double x, double y, double yaw)
        {
            Face(yaw);
            for (int i = 0; i < 360; ++i)
            {
                var d = new PlanPoint(x, y) - Me.Position;
                bool done = d.Length < (State.Holders.ContainsKey(slot) ? .054 : .072);
                double bearing = Math.Atan2(d.X, -d.Y) - Me.Yaw;
                double angle = Math.Round(bearing * 4 / Math.PI) * Math.PI / 4;
                Game.Key(Keys.W, !done && Math.Cos(angle) > .5);
                Game.Key(Keys.S, !done && Math.Cos(angle) < -.5);
                Game.Key(Keys.D, !done && Math.Sin(angle) > .5);
                Game.Key(Keys.A, !done && Math.Sin(angle) < -.5);
                if (done) return;
                step();
            }
            throw new Exception("Stuck at " + Me.Position + " going to " + x + "/" + y);
        }

        internal void Hold(string id)
        {
            if (Game.Settings.TapMode) C1Case.Press(Game, Keys.LButton);
            else Game.Key(Keys.LButton, id != null);
            step();
            string hand;
            State.Holders.TryGetValue(slot, out hand);
            Check.That(hand == id, "Expected grip " + id + " got " + hand + " at " + Me.Position);
        }

        internal void Collect(int index)
        {
            if (index == 0) Walk(11.13, 13.13, -East / 2);
            else
            {
                Walk(12, 4, 0);
                if (index == 1) Walk(5.5, 4, -East);
                else Walk(19.2, 3.8, East);
            }
            Hold(Sim.Passenger(index).Id);
            Wait(13);
            if (index != 0) Walk(12, 4, index == 1 ? -East : East);
        }

        internal void Board(int index)
        {
            Collect(index);
            if (index != 0) Walk(12, 13.8, 0);
            Walk(12.45, 13.8, East);
            Wait(34);
            Hold(null);
            Check.That(State.Seats.Contains(Sim.Passenger(index).Id), "Wrong seat");
        }

        internal void Rail()
        {
            Walk(13.8, 14.96, 0);
            Wait(16);
            Hold("cart");
            Wait(12);
        }

        internal void Drive()
        {
            Game.Key(Keys.A, true);
            Wait(10);
            Game.Key(Keys.A, false);
            Game.Key(Keys.W, true);
            for (int i = 0; i < 125 && Sim.Cart.Position.X > 12.28; ++i) step();
            Game.Key(Keys.D, true);
            Wait(10);
            Game.Key(Keys.D, false);
        }

        internal void Park()
        {
            double lead = (Sim.Effects.Gear == "K" ? 1.125 : 1.5) * (State.Seats.Contains("C") ? 1.2 : 1);
            for (int i = 0; i < 160 && Sim.Cart.Position.Y > 1.92 + lead; ++i) step();
            Game.Key(Keys.W, false);
            Game.Key(Keys.Space, true);
            for (int i = 0; i < 90 && Sim.Cart.Speed > .0001; ++i) step();
            Check.That(OfficeLayout.Delivery.Contains(Sim.Cart.Position) && Sim.Cart.Speed == 0, "Missed lift");
        }
    }
}
