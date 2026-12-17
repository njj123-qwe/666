using System;
using OffDuty.Rules;

namespace OffDuty.Play
{
    // Time on the crossing starts at the end of the warning. No client clock.
    public static class TrainCourse
    {
        public const int Count = 3;
        public const double StartX = 4, EndX = 20, LaneY = 8;
        private const int Interval = Round.TicksPerSecond;
        private const int CrossingTicks = Incident.TrainTicks - (Count - 1) * Interval;
        private const double DistancePerTick = (EndX - StartX) / CrossingTicks;

        public static PlanPoint Sample(int elapsedTicks, int chair)
        {
            if (chair < 0 || chair >= Count) throw new ArgumentOutOfRangeException("chair");
            int age = Math.Max(0, Math.Min(Incident.TrainTicks, elapsedTicks) - chair * Interval);
            return new PlanPoint(StartX + Math.Min(CrossingTicks, age) * DistancePerTick, LaneY);
        }

        internal static int Clock(IncidentState incident, int offset)
        {
            if (incident.Hazard != "T" ||
                (incident.Phase != IncidentPhase.Active && incident.Phase != IncidentPhase.Warning))
                return -1;
            int time = incident.Elapsed + offset - Incident.WarningTicks;
            return time >= 0 && time < Incident.TrainTicks ? time : -1;
        }

        internal static int Leader(int time)
        {
            if (time < 0 || time >= Incident.TrainTicks) return -1;
            return time < CrossingTicks ? 0 : 1 + (time - CrossingTicks) / Interval;
        }

        internal static ChairPose Pose(int time, int index, bool queued)
        {
            var point = Sample(time, index);
            int age = Math.Max(0, time) - index * Interval;
            if ((!queued && time < 0) || age >= CrossingTicks) return default(ChairPose);
            // Waiting chairs line up behind the starting mark. Only casters
            // that have crossed it can bump a cart or accept a stop request.
            if (age < 0) point -= new PlanPoint(Math.Min(index * .82, -age * DistancePerTick), 0);
            return new ChairPose(point, time >= 0 && age >= 0);
        }

        internal static double Deflection(CartBody cart, int time, int incidentFloor = 0)
        {
            if (cart.Floor != incidentFloor || cart.Riding) return 0;
            int lead = Leader(time);
            if (lead < 0) return 0;
            var right = PlanPoint.Right(cart.Yaw);
            var forward = PlanPoint.Forward(cart.Yaw);
            for (int i = lead; i < Count && time >= i * Interval; ++i)
            {
                // A caster circle against the actual rotated trolley rectangle.
                // The wider turning envelope used for furniture would catch
                // chairs in the other lane before they reached the cart.
                const double radius = .32;
                var offset = Sample(time, i) - cart.Position;
                double x = Math.Max(0, Math.Abs(right.X * offset.X + right.Y * offset.Y) - OfficeLayout.CartWidth / 2);
                double z = Math.Max(0, Math.Abs(forward.X * offset.X + forward.Y * offset.Y) - OfficeLayout.CartDepth / 2);
                if (x * x + z * z > radius * radius) continue;
                var head = Sample(time, lead) - cart.Position;
                double side = right.X * head.X + right.Y * head.Y;
                return (side > 1e-9 ? -1 : 1) * (Math.PI / 15);
            }
            return 0;
        }
    }
}
