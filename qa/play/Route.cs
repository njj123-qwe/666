using System;
using System.IO;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    // Test driving uses only controls and public observations. No scene edits or warps.
    internal sealed class Route
    {
        private static readonly Roster Shifts = Roster.Parse(File.ReadAllText("../../Rules/Content/shifts.csv"));
        public readonly OfficeSimulation Sim;
        private readonly LocalSession session;
        public Snapshot State { get { return Sim.Current; } }
        public PlayerBody Player { get { return Sim.Player(0); } }

        public Route(string key = "W1", string gear = "K", int players = 1, long id = 42)
        {
            Sim = new OfficeSimulation(Shifts.Create(key, gear, players), id);
        }

        public Route(LocalSession opened)
        {
            session = opened;
            Sim = opened.Simulation;
        }

        private Snapshot DriveStep(PlayerIntent input)
        {
            var sample = new[] { input };
            return session == null ? Sim.Tick(sample) : session.Tick(sample);
        }

        public PlayerIntent Intent(int slot = 0)
        {
            return new PlayerIntent(State.RoundId, slot, State.Tick + 1);
        }

        public Snapshot Step(int count = 1, double forward = 0, double strafe = 0,
            bool brake = false, bool recover = false, bool use = false, int slot = 0)
        {
            for (int i = 0; i < count; ++i)
            {
                var input = Intent(slot);
                input.Forward = forward;
                input.Strafe = strafe;
                input.Brake = brake;
                input.RecoverHeld = recover;
                input.UseHeld = use;
                input.GrabHeld = State.Holders.ContainsKey(slot);
                DriveStep(input);
            }
            return State;
        }

        public static double Look(PlanPoint from, PlanPoint to)
        {
            return Math.Atan2(to.X - from.X, from.Y - to.Y);
        }

        public static double Angle(double yaw)
        {
            return Math.Atan2(Math.Sin(yaw), Math.Cos(yaw));
        }

        public void Face(double yaw, int slot = 0)
        {
            var input = Intent(slot);
            input.YawDelta = Angle(yaw - Sim.Player(slot).Yaw);
            input.GrabHeld = State.Holders.ContainsKey(slot);
            DriveStep(input);
        }

        public PlayerIntent Reach(PlanPoint target, int slot = 0)
        {
            var player = Sim.Player(slot);
            var input = Intent(slot);
            input.GrabPressed = input.GrabHeld = true;
            input.YawDelta = Angle(Look(player.Position, target) - player.Yaw);
            return input;
        }

        public Snapshot Grab(PlanPoint target, int slot = 0)
        {
            return DriveStep(Reach(target, slot));
        }

        public Snapshot Release(int slot = 0)
        {
            var input = Intent(slot);
            input.GrabReleased = true;
            return DriveStep(input);
        }

        public void Walk(double x, double y, int slot = 0)
        {
            var goal = new PlanPoint(x, y);
            for (int i = 0; i < 400; ++i)
            {
                var p = Sim.Player(slot);
                var delta = goal - p.Position;
                if (delta.Length < .000001) return;
                double stride = State.Holders.ContainsKey(slot) ? .052 : .09;
                double scale = 1 / Math.Max(stride, delta.Length);
                Step(1, (delta.X * Math.Sin(p.Yaw) - delta.Y * Math.Cos(p.Yaw)) * scale,
                     (delta.Y * Math.Sin(p.Yaw) + delta.X * Math.Cos(p.Yaw)) * scale, slot: slot);
            }
            throw new Exception("Stuck walking to " + goal + " at " + Sim.Player(slot).Position);
        }

        public static void Near(double expected, double actual, string label = "")
        {
            Check.Eq(true, Math.Abs(expected - actual) < .001,
                label + " expected " + expected + ", got " + actual);
        }

        public void FirstPickup()
        {
            Walk(12, 12);
            Check.Eq("A", Grab(new PlanPoint(10, 12)).Holders[0]);
        }

        public void SeatFromWest(string id)
        {
            Face(Math.PI / 2);
            Walk(12.4, 13.8);
            Step(35);
            Release();
            Check.Eq(true, State.Seats.Contains(id), id + " did not board at " + Sim.Cart.Position);
        }

        public void Drive()
        {
            Walk(13.8, 14.96);
            Check.Eq("cart", Grab(Sim.Cart.Handle).Holders[0]);
            Step(2);
        }

        public void Pivot(double heading)
        {
            double angle = Angle(heading - Sim.Cart.Yaw);
            int count = Math.Max(1, (int)Math.Ceiling(Math.Abs(angle) / .048));
            Step(count, strafe: angle / (.048 * count), brake: true);
            Near(0, Angle(Sim.Cart.Yaw - heading), "pivot to heading");
        }

        // A gentle trapezoid of real throttle samples. The twenty-step ramps
        // fit the motor limits and leave the cart at rest at both endpoints.
        public void Roll(double metres)
        {
            int count = Math.Max(20, (int)Math.Ceiling(Math.Abs(metres) * 50));
            double peak = metres * 50 / count;
            for (int i = 1; i <= count + 20; ++i)
            {
                double weight = Math.Min(20, Math.Min(i, count + 20 - i)) / 20.0;
                Step(1, weight * peak / (metres > 0 ? 5.2 : 2));
            }
            Near(0, Sim.Cart.Speed, "rolling endpoint");
        }
    }
}
