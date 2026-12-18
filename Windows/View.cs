using System;
using System.Drawing;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    // Metres, right-handed: +X east, +Y up, +Z south. At yaw zero the camera looks along -Z.
    public struct V3
    {
        public readonly double X, Y, Z;
        public V3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static V3 At(PlanPoint p, double height) { return new V3(p.X, height, p.Y); }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static V3 operator *(V3 a, double s) { return new V3(a.X * s, a.Y * s, a.Z * s); }
        public double Length { get { return Math.Sqrt(X * X + Y * Y + Z * Z); } }
    }

    public struct View
    {
        internal const double Near = .035, Far = 180;
        public readonly V3 Eye;
        public readonly double Yaw, Pitch, Fov, Roll;
        public readonly int Floor, RideTicks;

        public View(PlayerBody player, double fov)
            : this(V3.At(player.Position, 1.55), player.Yaw, player.Pitch, fov, player.Floor, player.RideTicks, 0) { }

        // Yaw clockwise from north and pitch up are radians. FOV is horizontal degrees.
        public View(V3 eye, double yaw, double pitch, double fov)
            : this(eye,yaw,pitch,fov,0,0,0) { }

        public View(V3 eye, double yaw, double pitch, double fov, int floor, int rideTicks = 0, double roll = 0)
        {
            Eye = eye;
            Yaw = yaw;
            Pitch = pitch;
            Fov = fov;
            Roll = roll;
            Floor = floor;
            RideTicks = rideTicks;
        }

        internal View OnFloorOf(PlayerBody viewer)
        {
            return new View(Eye,Yaw,Pitch,Fov,viewer.Floor,viewer.RideTicks,Roll);
        }

        // Output is top-left pixels, also available for offscreen points in front of the eye.
        public bool Project(V3 world, int width, int height, out PointF screen)
        {
            V3 d = world - Eye;
            double right = Math.Cos(Yaw) * d.X + Math.Sin(Yaw) * d.Z;
            double north = Math.Sin(Yaw) * d.X - Math.Cos(Yaw) * d.Z;
            double forward = north * Math.Cos(Pitch) + d.Y * Math.Sin(Pitch);
            if (forward < Near) { screen = PointF.Empty; return false; }
            double up = d.Y * Math.Cos(Pitch) - north * Math.Sin(Pitch);
            double scale = width / (2 * forward * Math.Tan(Fov * Math.PI / 360));
            double x = width * .5 + right * scale;
            double y = height * .5 - up * scale;
            screen = new PointF((float)x, (float)y);
            return forward <= Far && x >= 0 && x < width && y >= 0 && y < height;
        }
    }
}
