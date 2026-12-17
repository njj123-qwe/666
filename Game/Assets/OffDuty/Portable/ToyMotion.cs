using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // One instance per moving body, kept only by the authority. A free trip
    // gets one impulse per pad, even if a wall sends it straight back. Only a
    // deliberate trip clear of the pads can start another circuit.
    internal sealed class ToyMotion
    {
        private FloorMap previous;
        private readonly int[] ready = new int[2];
        private int spent;
        internal int HitTick { get; private set; }
        internal int HitPad { get; private set; }
        internal PlanPoint Drift;

        internal void Contact(FloorMap map, PlanPoint position, int tick, bool enabled, bool controlled)
        {
            if (previous == null || previous.Number != map.Number || previous.Layout != map.Layout ||
                previous.IsTower != map.IsTower)
            {
                spent = 0;
                Array.Clear(ready, 0, ready.Length);
                Drift = new PlanPoint();
            }
            previous = map;
            HitPad = -1;
            bool clear = true;
            for (int i = 0; i < map.Toys.Count; ++i)
            {
                var pad = map.Toys[i];
                var area = pad.Area;
                if (position.X < area.MinX - .18 || position.X > area.MaxX + .18 ||
                    position.Y < area.MinY - .18 || position.Y > area.MaxY + .18) continue;
                clear = false;
                if (!enabled || (spent & (1 << i)) != 0 || tick < ready[i] ||
                    !pad.Contains(position) || pad.Phase(tick) != ToyPhase.Active) continue;
                HitPad = i;
                HitTick = tick;
                ready[i] = tick + Round.TicksPerSecond;
                spent |= 1 << i;
                return;
            }
            if (clear && controlled) spent = 0;
        }

        // A belt adds speed along its arrow. A gust retains the incoming
        // sideways velocity. A spring sends the rider back along its normal,
        // absorbing more skid on a broadside hit than on a glancing strike.
        internal PlanPoint Boost(PlanPoint velocity, bool cart)
        {
            var pad = previous.Toys[HitPad];
            var arrow = pad.Direction;
            double speed = velocity.Length;
            double along = velocity.X * arrow.X + velocity.Y * arrow.Y;
            var tangent = velocity - arrow * along;
            PlanPoint result;
            switch (pad.Kind)
            {
                case ToyKind.Belt:
                    result = tangent * .86 + arrow * Math.Max(cart ? 2.8 : 4.8, along + (cart ? 1.8 : 2.4));
                    break;
                case ToyKind.Fan:
                    result = velocity + arrow * (cart ? 3.2 : 4.2);
                    break;
                default:
                    double carry = .11 + .74 * Math.Abs(along) / Math.Max(.01, speed);
                    result = arrow * Math.Max(4.5, speed + 3.1) + tangent * carry;
                    break;
            }
            return GroundMotion.Limit(result, cart ? CartMotor.Top : 12.8);
        }

        internal void Park(FloorMap map, PlanPoint position, int tick)
        {
            Contact(map, position, tick, false, false);
            Drift = new PlanPoint();
            // A reset on a pad must remain at rest until the driver leaves it.
            spent = 3;
        }
    }
}
