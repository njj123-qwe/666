using System;

namespace OffDuty.Play
{
    // Floor plan metres. East = +X, south = +Y. Clockwise radians start at north.
    public struct PlanPoint
    {
        public readonly double X, Y;
        public PlanPoint(double x, double y) { X = x; Y = y; }

        public double Length { get { return Math.Sqrt(X * X + Y * Y); } }
        public double DistanceTo(PlanPoint other) { return (this - other).Length; }
        public static PlanPoint Forward(double yaw) { return new PlanPoint(Math.Sin(yaw), -Math.Cos(yaw)); }
        public static PlanPoint Right(double yaw) { return new PlanPoint(Math.Cos(yaw), Math.Sin(yaw)); }
        public static PlanPoint operator +(PlanPoint a, PlanPoint b) { return new PlanPoint(a.X + b.X, a.Y + b.Y); }
        public static PlanPoint operator -(PlanPoint a, PlanPoint b) { return new PlanPoint(a.X - b.X, a.Y - b.Y); }
        public static PlanPoint operator *(PlanPoint p, double scale) { return new PlanPoint(p.X * scale, p.Y * scale); }
        public override string ToString() { return string.Format("({0}, {1})", X, Y); }
    }
}
