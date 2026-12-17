using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OffDuty.Play
{
    // One world-space path drives the studio dolly, map line, chair and decals.
    // Metres along the rounded centre line, irrespective of how many corners
    // are visible to the client. The loading platform stays at desk 6.
    public sealed class CameraRail
    {
        public const double Step = .24, Boarding = 1.65;
        public readonly ReadOnlyCollection<PlanPoint> Path;
        private readonly double[] arc;
        public double Length { get { return arc[arc.Length - 1]; } }
        public PlanPoint Start { get { return Path[0]; } }
        public PlanPoint End { get { return Path[Path.Count - 1]; } }

        internal CameraRail(double side)
        {
            var corners = new[] {
                new PlanPoint(18, 32.65), new PlanPoint(12 + side * 10, 33.60),
                new PlanPoint(12 + side * 15.9, 33.60), new PlanPoint(12 + side * 18, 32.70),
                new PlanPoint(12 + side * 18, 25.75), new PlanPoint(12 + side * 5.3, 25.75),
                new PlanPoint(12 + side * 5.3, 17.50), new PlanPoint(12, 17.50), new PlanPoint(12, 5.25)
            };
            var points = new List<PlanPoint> { corners[0] };
            for (int i = 1; i < corners.Length - 1; ++i)
            {
                var a = corners[i];
                var before = a + GroundMotion.Limit(corners[i - 1] - a, 1.04);
                var after = a + GroundMotion.Limit(corners[i + 1] - a, 1.04);
                for (int n = 0; n <= 6; ++n)
                {
                    double t = n / 6.0;
                    points.Add(before * ((1 - t) * (1 - t)) + a * (2 * t * (1 - t)) + after * (t * t));
                }
            }
            points.Add(corners[corners.Length - 1]);
            arc = new double[points.Count];
            for (int i = 1; i < arc.Length; ++i)
                arc[i] = arc[i - 1] + points[i].DistanceTo(points[i - 1]);
            Path = points.AsReadOnly();
        }

        // Predict the centre crossing, leaving a little room for a single
        // delayed input sample. It is still the actual moving lens that scores.
        public int LensWait(int tick, int lastLive, bool chairOnly)
        {
            int travel = 9 + (int)Math.Round((Length - 2.8 - (chairOnly ? 0 : 1.26)) / Step);
            int next = lastLive == 0 ? 0 : lastLive + 350;
            for (int wait = 0; wait <= 520; ++wait)
            {
                int crossing = tick + wait + travel;
                if (crossing >= next && Math.Abs(7.3 * Math.Sin(crossing * .02)) <= 1.44) return wait;
            }
            return -1;
        }

        public PlanPoint At(double metres)
        {
            if (metres <= 0) return Start;
            if (metres >= Length) return End;
            int k = Array.BinarySearch(arc, metres);
            if (k >= 0) return Path[k];
            k = ~k;
            double f = (metres - arc[k - 1]) / (arc[k] - arc[k - 1]);
            return Path[k - 1] * (1 - f) + Path[k] * f;
        }
    }
}
