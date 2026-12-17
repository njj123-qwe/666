using System;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    // Test controls only. All pickups, motion and deliveries go through the live opening.
    internal sealed class TowerWalk
    {
        internal readonly OfficeSimulation Sim;
        internal readonly Shift Shift;
        internal Snapshot State { get { return Sim.Current; } }
        internal int Triggers { get; private set; }

        internal TowerWalk(int players = 1, string hazard = "W", int layout = 0)
        {
            var floors = new[] {
                new TowerFloor(3, layout, 0, ToyKind.Fan, 1),
                new TowerFloor(8, 0, 0, ToyKind.Sofa, 0),
                new TowerFloor(12, 1, 0, ToyKind.Belt, 1),
                new TowerFloor(38, 0, 0, ToyKind.Sofa, 0)
            };
            var places = new[] { new TowerPlace(0, 0), new TowerPlace(1, 3),
                new TowerPlace(2, 1), new TowerPlace(3, 5), new TowerPlace(0, 2),
                new TowerPlace(1, 4), new TowerPlace(2, 6) };
            Array.Resize(ref places, players + 3);
            Shift = TowerTicket.Create(Roster.TowerRevision, players, "K", hazard, "ABCD",
                new TowerPlan(floors, places));
            Sim = OfficeSimulation.Open(Shift, 303);
        }

        internal PlayerIntent Input(int slot = 0)
        {
            return new PlayerIntent(State.RoundId, slot, State.Tick + 1) {
                GrabHeld = State.Holders.ContainsKey(slot)
            };
        }

        private void Step(PlayerIntent input)
        {
            var state = Sim.Tick(new[] { input });
            if (state.Incident.Target != null && state.Incident.StartTick == state.Tick) ++Triggers;
        }

        internal Snapshot Wait(int ticks)
        {
            for (int i = 0; i < ticks; ++i) Sim.Tick(null);
            return State;
        }

        internal void Face(double yaw, int slot = 0)
        {
            var input = Input(slot);
            input.YawDelta = Route.Angle(yaw - Sim.Player(slot).Yaw);
            Step(input);
        }

        internal PlayerIntent GrabAt(PlanPoint target, int slot = 0)
        {
            var player = Sim.Player(slot);
            var input = Input(slot);
            input.YawDelta = Route.Angle(Route.Look(player.Position, target) - player.Yaw);
            input.GrabPressed = input.GrabHeld = true;
            return input;
        }

        internal void Grab(int index, int slot = 0)
        {
            var rider = Sim.Passenger(index);
            Step(GrabAt(rider.Position, slot));
            Check.Eq(rider.Id, State.Holders[slot]);
        }

        internal PlayerIntent Release(int slot = 0)
        {
            var command = Input(slot);
            command.GrabHeld = false;
            command.GrabReleased = true;
            return command;
        }

        internal PlayerIntent Press(int slot = 0)
        {
            var command = Input(slot);
            command.LiftPressed = true;
            return command;
        }

        internal void Ride(int slot = 0)
        {
            int floor = Sim.Player(slot).Floor;
            Sim.Tick(new[] { Press(slot) });
            Wait(34);
            Check.Eq((floor + 1) % 4, Sim.Player(slot).Floor, "F " + Sim.Player(slot).LiftReason);
            Check.Eq(0, Sim.Player(slot).RideTicks);
        }

        internal PlayerIntent Towards(PlanPoint goal, int slot = 0)
        {
            var p = Sim.Player(slot);
            var d = goal - p.Position;
            var intent = Input(slot);
            double divisor = Math.Max(intent.GrabHeld ? .052 : .09, d.Length);
            intent.Forward = (d.X * Math.Sin(p.Yaw) - d.Y * Math.Cos(p.Yaw)) / divisor;
            intent.Strafe = (d.X * Math.Cos(p.Yaw) + d.Y * Math.Sin(p.Yaw)) / divisor;
            return intent;
        }

        internal void Walk(double x, double y, int slot = 0)
        {
            var goal = new PlanPoint(x, y);
            for (int tick = 0; tick < 800 && !State.Finished; ++tick)
            {
                if (Sim.Player(slot).Position.DistanceTo(goal) < 1e-6) return;
                Step(Towards(goal, slot));
            }
            throw new Exception("Stuck walking to " + goal + " at " + Sim.Player(slot).Position);
        }

        internal void BringNearToBlue(int slot = 0)
        {
            Walk(12, 12, slot);
            Grab(0, slot);
            Face(Math.PI, slot);
            Walk(12, 5, slot);
            Walk(16.8, 5, slot);
            Walk(16.8, 2.8, slot);
            Face(0, slot);
            Wait(45);
            Check.Eq("A", State.Holders[slot]);
        }

        internal void ParkInBlue(int slot = 0, bool loaded = false)
        {
            if (loaded)
            {
                Walk(12, 12, slot);
                Grab(0, slot);
                Face(Math.PI / 2, slot);
                Walk(12.4, 13.8, slot);
                Wait(35);
                Step(Release(slot));
                Check.Eq("A", State.Seats[0]);
            }
            Walk(13.8, 14.96, slot);
            Step(GrabAt(Sim.Cart.Handle, slot));
            Check.Eq("cart", State.Holders[slot]);
            Roll(8.8, slot);
            Turn(Math.PI / 2, slot);
            Roll(3, slot);
            Turn(0, slot);
            Roll(3.37, slot);
            Route.Near(0, Sim.Cart.Position.DistanceTo(new PlanPoint(16.8, 1.63)), "park at blue lift");
        }

        private void Turn(double yaw, int slot)
        {
            double angle = Route.Angle(yaw - Sim.Cart.Yaw);
            int count = (int)Math.Ceiling(Math.Abs(angle) / .048);
            for (int i = 0; i < count; ++i)
            {
                var input = Input(slot);
                input.Strafe = angle / (.048 * count);
                input.Brake = true;
                Step(input);
            }
        }

        internal void Roll(double metres, int slot)
        {
            int count = (int)Math.Ceiling(metres * 25);
            // End below the motor's 3.5 m/s² coasting limit, including its last tick.
            for (int i = 1; i <= count + 30; ++i)
            {
                double weight = Math.Min(30, Math.Min(i, count + 30 - i)) / 30.0;
                var input = Input(slot);
                input.Forward = weight * metres * 50 / count / 5.2;
                Step(input);
            }
        }

        internal void Blue(int slot = 0)
        {
            Walk(12, 5, slot);
            Walk(16.8, 5, slot);
            Walk(16.8, 1.6, slot);
            Route.Near(0, Sim.Player(slot).Position.DistanceTo(new PlanPoint(16.8, 1.6)), "blue lift");
        }

        internal void ParcelPickup(int slot = 0)
        {
            Walk(16.8, 5, slot);
            Walk(9, 5, slot);
            Walk(9, 2, slot);
            Walk(-6, 2, slot);
            Walk(-6, 4.6, slot);
            Grab(1, slot);
        }

        internal void ParcelToHall(int slot = 0)
        {
            Walk(-6, 2, slot);
            Walk(9, 2, slot);
            Walk(9, 5, slot);
            Walk(12, 5, slot);
            Face(0, slot);
            Wait(45);
            Check.Eq("B", State.Holders[slot]);
        }

        internal void FinishDelivery(int index)
        {
            Face(0);
            Walk(12, 3.15);
            Wait(75);
            Check.Eq(false, Sim.Passenger(index).Active, "stamp at " + Sim.Passenger(index).Position);
            Check.Eq(0, Sim.Effects.Tower.Remaining(index));
        }
    }
}
