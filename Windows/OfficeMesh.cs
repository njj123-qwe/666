using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    // One colour batch per static section. Transform and shade once at build time.
    // No driver-side dependency on modern buffer, shader or shadow-map extensions.
    internal sealed class OfficeMesh
    {
        private readonly V3 origin, right, up, front;
        private readonly OfficeAssets assets;
        private readonly FloorLighting shadows;
        private readonly TowerLighting tower;
        private static readonly V3 X = new V3(1, 0, 0), Y = new V3(0, 1, 0), Z = new V3(0, 0, 1);

        internal OfficeMesh(OfficeAssets assets, FloorLighting shadows = null, TowerLighting tower = null)
        {
            right = X; up = Y; front = Z;
            this.assets = assets;
            this.shadows = shadows;
            this.tower = tower;
        }

        private OfficeMesh(OfficeMesh parent, V3 p, V3 x, V3 y, V3 z)
        {
            origin = parent.P(p);
            right = parent.Direction(x);
            up = parent.Direction(y);
            front = parent.Direction(z);
            assets = parent.assets;
            shadows = parent.shadows;
            tower = parent.tower;
        }

        public OfficeMesh Place(double x, double y, double z, double yaw = 0)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw);
            return new OfficeMesh(this, new V3(x, y, z), new V3(c, 0, -s), Y, new V3(s, 0, c));
        }

        public OfficeMesh Scale(double x, double y, double z) { return new OfficeMesh(this, new V3(), X*x, Y*y, Z*z); }
        public OfficeMesh Tilt(double a)
        {
            double c = Math.Cos(a), s = Math.Sin(a);
            return new OfficeMesh(this, new V3(), new V3(c, s, 0), new V3(-s, c, 0), Z);
        }

        private V3 Direction(V3 n) { return right * n.X + up * n.Y + front * n.Z; }
        private V3 P(V3 p) { return origin + Direction(p); }
        public void Contact(double x,double y,double z,double rx,double rz,double opacity=.55)
        {
            if (shadows!=null) shadows.Stamp(P(new V3(x,y,z)),right*rx,front*rz,opacity);
            if (tower!=null) tower.Stamp(P(new V3(x,y,z)),right*rx,front*rz,opacity);
        }
        private static V3 Unit(V3 v) { return v * (1 / Math.Max(1e-10, v.Length)); }
        private static V3 Cross(V3 a, V3 b)
        {
            return new V3(a.Y*b.Z - b.Y*a.Z, a.Z*b.X - a.X*b.Z, a.X*b.Y - a.Y*b.X);
        }

        internal static int Rgb(double r, double g, double b)
        {
            return Math.Min(255, Math.Max(0, (int)r)) << 16 | Math.Min(255, Math.Max(0, (int)g)) << 8 |
                Math.Min(255, Math.Max(0, (int)b));
        }

        internal static int Mix(int a, int b, double t)
        {
            return Rgb((a >> 16)*(1-t) + (b >> 16)*t + .5, (a>>8&255)*(1-t) + (b>>8&255)*t + .5,
                (a&255)*(1-t) + (b&255)*t + .5);
        }

        private static int Shade(V3 p, V3 n, int rgb)
        {
            // Skylight from the tall western windows. Dark plum bounce at the skirting,
            // cooler fill on the reverse side and a thin golden rim on tilted edges.
            double exposure = Math.Max(0, Math.Min(1, 1.15 - p.X*.052));
            double baseLight = .605 + .25*n.Y + .08*n.Z + Math.Min(.13, p.Y*.13);
            double fill = Math.Max(0, n.X*.54 - n.Z*.65 + n.Y*.33);
            double light = Math.Max(0, -n.X*.87 + n.Y*.32 - n.Z*.38) * (.36 + .64*exposure);
            double edge = Math.Max(0, light-.36)*Math.Min(1,.21+p.Y);
            // Reflect warm window light on the upper edge of each chamfer.
            if (n.Y>.15 && n.Y<.971 && n.X<.48)
                edge += exposure*(.35+.52*light);
            return Rgb(Shoulder((rgb >> 16)*(baseLight+.67*light+.1*fill+.079*exposure)+edge*116+6),
                       Shoulder((rgb>>8&255)*(baseLight+.235*light+.175*fill)+edge*58+1),
                       Shoulder((rgb&255)*(baseLight+.081*light+.219*fill-.091*exposure)+edge*17+6));
        }

        private static double Shoulder(double v) { return v<222 ? v : 222+(v-222)*.43; }

        private static void Vertex(V3 v, int rgb)
        {
            GL.glColor4d((rgb>>16)/255.0, (rgb>>8&255)/255.0, (rgb&255)/255.0, 1);
            GL.glVertex3d(v.X, v.Y, v.Z);
        }

        private void Emit(V3 a, V3 b, V3 c, int ca, int cb, int cc)
        {
            Vertex(a, ca); Vertex(b, cb); Vertex(c, cc);
            if (shadows != null) shadows.Cast(a, b, c);
            if (tower != null) tower.Cast(a,b,c);
        }

        public void Tri(V3 a, V3 b, V3 c, int rgb)
        {
            Emit(P(a), P(b), P(c), rgb, rgb, rgb);
        }

        public void Quad(V3 a, V3 b, V3 c, V3 d, int rgb)
        {
            Quad(a, b, c, d, rgb, rgb, rgb, rgb);
        }

        public void Quad(V3 a, V3 b, V3 c, V3 d, int ca, int cb, int cc, int cd)
        {
            a = P(a); b = P(b); c = P(c); d = P(d);
            Emit(a,b,c,ca,cb,cc);
            Emit(a,c,d,ca,cc,cd);
        }

        // Flat graphic or vertical gradient on the local +Z plane.
        public void Panel(double x, double y, double z, double width, double height, int color, int bottom = -1)
        {
            if (bottom < 0) bottom = color;
            double l = x-width*.5, r = x+width*.5, t = y+height*.5, b = y-height*.5;
            Quad(new V3(l,t,z), new V3(r,t,z), new V3(r,b,z), new V3(l,b,z), color,color,bottom,bottom);
        }

        public void Tile(double x, double y, double z, double width, double depth, int color, int end = -1)
        {
            if (end < 0) end = color;
            double l = x-width*.5, r = x+width*.5, n = z-depth*.5, s = z+depth*.5;
            Quad(new V3(l,y,n), new V3(r,y,n), new V3(r,y,s), new V3(l,y,s), color,color,end,end);
        }

        private void Face(V3 a, V3 b, V3 c, V3 d, V3 normal, int rgb)
        {
            a = P(a); b = P(b); c = P(c); d = P(d);
            var n = Unit(Direction(normal));
            int ca = Shade(a,n,rgb), cb = Shade(b,n,rgb), cc = Shade(c,n,rgb), cd = Shade(d,n,rgb);
            Emit(a,b,c,ca,cb,cc); Emit(a,c,d,ca,cc,cd);
        }

        private void End(V3 center, V3 u, V3 v, V3 normal, int rgb)
        {
            Face(center-u-v, center+u-v, center+u+v, center-u+v, normal, rgb);
        }

        public void Box(double x, double y, double z, double w, double h, double d, int rgb)
        {
            V3 c = new V3(x,y,z), dx = X*(w*.5), dy = Y*(h*.5), dz = Z*(d*.5);
            End(c+dx, dy,dz,X,rgb); End(c-dx, dz,dy,X*-1,rgb);
            End(c+dy, dz,dx,Y,rgb); End(c-dy, dx,dz,Y*-1,rgb);
            End(c+dz, dx,dy,Z,rgb); End(c-dz, dy,dx,Z*-1,rgb);
        }

        // Eight-sided plan, bevelled shoulder, softly chamfered top rim.
        public void SoftBox(double x, double y, double z, double w, double h, double d, int rgb, double edge=.019)
        {
            double a=w*.5, b=d*.5, v=Math.Min(h*.18,edge*.37);
            edge=Math.Min(edge,.8*Math.Min(a,b));
            var bottom=new V3(x,y-h*.5,z);
            var top=new V3(x,y+h*.5,z);
            V3[] ring = { new V3(-a+edge,0,-b),new V3(a-edge,0,-b),new V3(a,0,-b+edge),new V3(a,0,b-edge),
                new V3(a-edge,0,b),new V3(-a+edge,0,b),new V3(-a,0,b-edge),new V3(-a,0,-b+edge) };
            int light=Shade(P(top),Unit(up),rgb), dark=Shade(P(bottom),Unit(up)*-1,rgb);
            for (int i=0; i<8; ++i)
            {
                var p=ring[i];
                var q=ring[(i+1)%8];
                var normal=Unit(Cross(Y,q-p));
                var rimA=top+p-Y*v;
                var rimB=top+q-Y*v;
                var crownA=top+new V3(p.X*(1-v/a),0,p.Z*(1-v/b));
                var crownB=top+new V3(q.X*(1-v/a),0,q.Z*(1-v/b));
                Face(bottom+p,rimA,rimB,bottom+q,normal,rgb);
                Face(rimA,crownA,crownB,rimB,normal+Y,rgb);
                Tri(top,crownB,crownA,light);
                Tri(bottom,bottom+p,bottom+q,dark);
            }
        }

        public void Disk(double x, double y, double z, double rx, double ry, int rgb, int sides = 24)
        {
            var c = new V3(x,y,z);
            var last = c + X*rx;
            for (int i = 1; i <= sides; ++i)
            {
                double a = i * 2*Math.PI/sides;
                var next = c + X*(rx*Math.Cos(a)) + Y*(ry*Math.Sin(a));
                Tri(c,last,next,rgb);
                last = next;
            }
        }

        public void Rod(V3 a, V3 b, double radius, int rgb, int sides = 10, double endRadius = -1)
        {
            if (endRadius < 0) endRadius = radius;
            var axis = Unit(b-a);
            var u = Unit(Cross(axis, Math.Abs(axis.X) > .9 ? Y : X));
            var v = Cross(axis,u);
            V3 p = u, start = P(a), end = P(b);
            int c0 = Shade(start,Unit(Direction(axis))*-1,rgb), c1 = Shade(end,Unit(Direction(axis)),rgb);
            for (int i = 1; i <= sides; ++i)
            {
                double angle = i * 2*Math.PI/sides;
                var q = u*Math.Cos(angle) + v*Math.Sin(angle);
                V3 aa = a+p*radius, ab = a+q*radius, ba = b+p*endRadius, bb = b+q*endRadius;
                Face(aa,ab,bb,ba,p+q,rgb);
                Emit(start,P(ab),P(aa),c0,c0,c0);
                Emit(end,P(ba),P(bb),c1,c1,c1);
                p = q;
            }
        }

        public void Kit(string name, Func<KitPart,int> overrideColor = null)
        {
            if (name=="PR_Chair")
            {
                Contact(.045,.004,.03,.528,.49,.64);
                for (int i=0; i<5; ++i)
                {
                    double a=i*Math.PI*.4;
                    Contact(.273*Math.Sin(a),.005,.273*Math.Cos(a),.107,.11,.84);
                }
            }
            var mesh = assets.Mesh(name);
            foreach (var part in mesh.Parts)
            {
                int rgb = overrideColor == null ? -1 : overrideColor(part);
                if (rgb == -2) continue;
                if (rgb < 0) rgb = Rgb(part.Color.X*255+.5,part.Color.Y*255+.5,part.Color.Z*255+.5);
                for (int i=0; i<part.Indices.Length; i+=3)
                {
                    var normal = mesh.Normals[part.NormalIndices[i]];
                    var n = Unit(Direction(new V3(normal.X,normal.Y,normal.Z)));
                    var a = Map(mesh.Vertices[part.Indices[i]]);
                    var b = Map(mesh.Vertices[part.Indices[i+1]]);
                    var c = Map(mesh.Vertices[part.Indices[i+2]]);
                    Emit(a,b,c,Shade(a,n,rgb),Shade(b,n,rgb),Shade(c,n,rgb));
                }
            }
        }

        private V3 Map(KitVector v) { return P(new V3(v.X, v.Y, v.Z)); }
    }
}
