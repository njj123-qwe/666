using System;

namespace OffDuty.Play
{
    public enum BlockKind
    {
        Wall, Island, LiftWall, Tea, Workstation, Print, Meeting, Delivery,
        BlueLift, Wax, Toy, Landmark, Partition, Cabinet, Counter, Rack, Pod, Bench, Stage, Planter, Archive, Crate, VoidGap
    }

    // Axis-aligned footprint. Only entries in FloorMap.Blocks are solid.
    public struct FloorBlock
    {
        public readonly BlockKind Kind;
        public readonly double MinX, MinY, MaxX, MaxY, Height;
        public double Width { get { return MaxX - MinX; } }
        public double Depth { get { return MaxY - MinY; } }
        public PlanPoint Center { get { return new PlanPoint((MinX + MaxX) / 2, (MinY + MaxY) / 2); } }

        internal FloorBlock(BlockKind kind, double minX, double minY, double maxX, double maxY, double height)
        {
            Kind = kind;
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
            Height = height;
        }

        public bool Contains(PlanPoint p)
        {
            return MinX <= p.X && p.X <= MaxX && MinY <= p.Y && p.Y <= MaxY;
        }

        // Sweep a disk by intersecting the segment with the box expanded on
        // each axis and four circular caps. This keeps the true rounded corners.
        internal bool IntersectsSweep(PlanPoint a, PlanPoint b, double radius)
        {
            if ((a.X < MinX - radius && b.X < MinX - radius) ||
                (a.X > MaxX + radius && b.X > MaxX + radius) ||
                (a.Y < MinY - radius && b.Y < MinY - radius) ||
                (a.Y > MaxY + radius && b.Y > MaxY + radius)) return false;

            var delta = b - a;
            if (Crosses(a, delta, radius, 0)) return true;
            if (radius == 0) return false;
            if (Crosses(a, delta, 0, radius)) return true;
            double lengthSq = delta.X * delta.X + delta.Y * delta.Y;
            return HitsCorner(a, delta, lengthSq, MinX, MinY, radius) ||
                   HitsCorner(a, delta, lengthSq, MaxX, MinY, radius) ||
                   HitsCorner(a, delta, lengthSq, MinX, MaxY, radius) ||
                   HitsCorner(a, delta, lengthSq, MaxX, MaxY, radius);
        }

        private bool Crosses(PlanPoint a, PlanPoint d, double growX, double growY)
        {
            double enter = 0, leave = 1;
            return Clip(a.X, d.X, MinX - growX, MaxX + growX, ref enter, ref leave) &&
                   Clip(a.Y, d.Y, MinY - growY, MaxY + growY, ref enter, ref leave);
        }

        private static bool Clip(double start, double delta, double min, double max,
            ref double enter, ref double leave)
        {
            if (delta == 0) return min <= start && start <= max;
            double first = (min - start) / delta, last = (max - start) / delta;
            enter = Math.Max(enter, Math.Min(first, last));
            leave = Math.Min(leave, Math.Max(first, last));
            return enter <= leave;
        }

        private static bool HitsCorner(PlanPoint a, PlanPoint d, double lengthSq, double x, double y, double radius)
        {
            double dx = x - a.X, dy = y - a.Y;
            double t = lengthSq == 0 ? 0 : Math.Max(0, Math.Min(1, (dx * d.X + dy * d.Y) / lengthSq));
            dx -= d.X * t;
            dy -= d.Y * t;
            return dx * dx + dy * dy <= radius * radius;
        }
    }
}
