using System;
using System.Collections.Generic;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class Canvas3D
    {
        private DrawList cube, sphere, lowSphere, cylinder;
        private readonly Dictionary<string, DrawList> kit = new Dictionary<string, DrawList>();

        private void BuildShapes()
        {
            cube = Compile(UnitBox);
            sphere = Compile(() => UnitSphere(18, 12));
            lowSphere = Compile(() => UnitSphere(10, 6));
            cylinder = Compile(() => UnitCylinder(14));
            foreach (var name in Assets.ModelNames)
                kit.Add(name, Compile(() => KitParts(name)));
        }

        public void Kit(string name) { kit[name].Draw(); }

        // For custom groups, e.g. animate the handle independent of the deck. Compile these calls once.
        public void KitParts(string name, Predicate<KitPart> include = null, Func<KitVector, V3> position = null,
            Func<KitPart, int> color = null)
        {
            var mesh = Assets.Mesh(name);
            GL.glEnable(GL.Lighting);
            GL.glBegin(GL.Triangles);
            try
            {
                foreach (var part in mesh.Parts)
                {
                    if (include != null && !include(part)) continue;
                    if (color == null) GL.glColor4d(part.Color.X, part.Color.Y, part.Color.Z, 1);
                    else Tint(color(part), 1);
                    for (int i = 0; i < part.Indices.Length; ++i)
                    {
                        var n = mesh.Normals[part.NormalIndices[i]];
                        GL.glNormal3d(n.X, n.Y, n.Z);
                        var v = mesh.Vertices[part.Indices[i]];
                        if (position == null) GL.glVertex3d(v.X, v.Y, v.Z);
                        else Vertex(position(v));
                    }
                }
            }
            finally
            {
                GL.glEnd();
                GL.glDisable(GL.Lighting);
            }
        }

        private static void Lit(DrawList list, int rgb, double opacity)
        {
            if (opacity < 1) GL.glDepthMask(0);
            GL.glEnable(GL.Lighting);
            Tint(rgb, opacity);
            list.Draw();
            GL.glDisable(GL.Lighting);
            if (opacity < 1) GL.glDepthMask(1);
        }

        // Centred at x,y,z. The last three distances are full widths, in metres.
        public void Box(double x, double y, double z, double width, double height, double depth, int rgb, double opacity = 1)
        {
            Push();
            Move(x, y, z);
            Scale(width, height, depth);
            Lit(cube, rgb, opacity);
            Pop();
        }

        // Radii, not diameters. Use lowDetail on distant hands and small accessories.
        public void Oval(double x, double y, double z, double rx, double ry, double rz, int rgb,
            bool lowDetail = false, double opacity = 1)
        {
            Push();
            Move(x, y, z);
            Scale(rx, ry, rz);
            Lit(lowDetail ? lowSphere : sphere, rgb, opacity);
            Pop();
        }

        public void Rod(V3 a, V3 b, double radius, int rgb, double opacity = 1)
        {
            var d = b - a;
            double length = d.Length;
            if (length <= 1e-8) return;
            Push();
            Move(a);
            double horizontal = Math.Sqrt(d.X * d.X + d.Z * d.Z);
            if (horizontal > 1e-8) GL.glRotated(Math.Atan2(horizontal, d.Y) * Degrees, d.Z, 0, -d.X);
            else if (d.Y < 0) RotateX(Math.PI);
            Scale(radius, length, radius);
            Lit(cylinder, rgb, opacity);
            Pop();
        }

        public void Shadow(double x, double y, double z, double rx, double rz, int rgb = 0x35203b, double opacity = .35)
        {
            GL.glDepthMask(0);
            GL.glBegin(GL.Fan);
            Tint(rgb, opacity);
            GL.glVertex3d(x, y, z);
            Tint(rgb, 0);
            for (int i = 0; i <= 28; i++)
            {
                double a = i * 2 * Math.PI / 28;
                GL.glVertex3d(x + Math.Cos(a) * rx, y, z + Math.Sin(a) * rz);
            }
            GL.glEnd();
            GL.glDepthMask(1);
        }

        private static void UnitBox()
        {
            V3 x = new V3(.5, 0, 0), y = new V3(0, .5, 0), z = new V3(0, 0, .5);
            GL.glBegin(GL.Quads);
            Square(x, y, z); Square(x * -1, z, y);
            Square(y, z, x); Square(y * -1, x, z);
            Square(z, x, y); Square(z * -1, y, x);
            GL.glEnd();
        }

        private static void Square(V3 n, V3 u, V3 v)
        {
            GL.glNormal3d(n.X * 2, n.Y * 2, n.Z * 2);
            Vertex(n - u - v); Vertex(n + u - v); Vertex(n + u + v); Vertex(n - u + v);
        }

        private static void UnitSphere(int slices, int rings)
        {
            for (int i = 0; i < rings; i++)
            {
                GL.glBegin(GL.QuadStrip);
                for (int j = 0; j <= slices; j++)
                {
                    double lon = 2 * Math.PI * j / slices;
                    for (int k = i; k <= i + 1; ++k)
                    {
                        double lat = Math.PI * ((double)k / rings - .5);
                        double x = Math.Cos(lat) * Math.Cos(lon), y = Math.Sin(lat), z = Math.Cos(lat) * Math.Sin(lon);
                        GL.glNormal3d(x, y, z);
                        GL.glVertex3d(x, y, z);
                    }
                }
                GL.glEnd();
            }
        }

        private static void UnitCylinder(int segments)
        {
            GL.glBegin(GL.QuadStrip);
            for (int i = 0; i <= segments; ++i)
            {
                double a = i * 2 * Math.PI / segments;
                double x = Math.Cos(a), z = Math.Sin(a);
                GL.glNormal3d(x, 0, z);
                GL.glVertex3d(x, 0, z);
                GL.glVertex3d(x, 1, z);
            }
            GL.glEnd();
            for (int y = 0; y <= 1; ++y)
            {
                int sign = y * 2 - 1;
                GL.glNormal3d(0, sign, 0);
                GL.glBegin(GL.Fan);
                GL.glVertex3d(0, y, 0);
                for (int i = 0; i <= segments; ++i)
                {
                    double a = -sign * i * 2 * Math.PI / segments;
                    GL.glVertex3d(Math.Cos(a), y, Math.Sin(a));
                }
                GL.glEnd();
            }
        }
    }
}
