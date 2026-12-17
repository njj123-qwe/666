using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    internal static class GroundMotion
    {
        internal const double Step = 1.0 / Round.TicksPerSecond;

        internal static double Wrap(double angle)
        {
            if (angle > Math.PI) return angle - 2 * Math.PI;
            if (angle < -Math.PI) return angle + 2 * Math.PI;
            return angle;
        }

        internal static PlanPoint Limit(PlanPoint v, double max)
        {
            double length = v.Length;
            return length > max ? v * (max / length) : v;
        }

        internal static void Walk(ref PlayerBody p, PlayerIntent input, bool hauling, FloorMap map = null, double speedScale = 1)
        {
            p.Yaw = Wrap(p.Yaw + input.YawDelta);
            p.Pitch = Math.Max(-1.22, Math.Min(1.22, p.Pitch + input.PitchDelta));
            var d = PlanPoint.Forward(p.Yaw) * input.Forward + PlanPoint.Right(p.Yaw) * input.Strafe;
            var movement = Limit(d, 1) * ((hauling ? 2.6 : 4.5) * Step * speedScale);
            var position = Slide(p.Position, movement, OfficeLayout.PlayerRadius, map);
            p.Velocity = (position - p.Position) * Round.TicksPerSecond;
            p.Position = position;
        }

        // Every returned chord is swept. At a wall preserve the tangential
        // component, including at rounded corners where both axes may be free.
        internal static PlanPoint Slide(PlanPoint from, PlanPoint delta, double radius, FloorMap map = null)
        {
            if (map == null) map = OfficeLayout.Classic;
            if (delta.X == 0 && delta.Y == 0) return from;
            if (map.CanPass(from, from + delta, radius)) return from + delta;
            double fraction = Fraction(from, delta, radius, map);
            var partial = from + delta * fraction;
            // Both axis-aligned components may aim into a convex corner.
            // Remove only the part of the remaining push into its contact normal.
            var remainder = delta * (1 - fraction);
            for (int i = 0; i < map.Blocks.Count; ++i)
            {
                var b = map.Blocks[i];
                var closest = new PlanPoint(Math.Max(b.MinX, Math.Min(partial.X, b.MaxX)),
                                            Math.Max(b.MinY, Math.Min(partial.Y, b.MaxY)));
                var normal = partial - closest;
                double sq = normal.X * normal.X + normal.Y * normal.Y;
                double dot = remainder.X * normal.X + remainder.Y * normal.Y;
                if (dot >= 0 || sq > (radius + .0001) * (radius + .0001)) continue;
                var tangent = partial + (remainder - normal * (dot / sq));
                if (map.CanPass(from, tangent, radius)) return tangent;
            }
            var alongX = new PlanPoint(delta.X, 0);
            var alongY = new PlanPoint(0, delta.Y);
            var x = from + alongX * Fraction(from, alongX, radius, map);
            var y = from + alongY * Fraction(from, alongY, radius, map);
            var slide = x.DistanceTo(from) > y.DistanceTo(from) ? x : y;
            return slide.DistanceTo(from) > partial.DistanceTo(from) ? slide : partial;
        }

        private static double Fraction(PlanPoint from, PlanPoint delta, double radius, FloorMap map)
        {
            if (map.CanPass(from, from + delta, radius)) return 1;
            double low = 0, high = 1;
            for (int i = 0; i < 13; ++i)
            {
                double mid = (low + high) / 2;
                if (map.CanPass(from, from + delta * mid, radius)) low = mid;
                else high = mid;
            }
            return low;
        }
    }
}
