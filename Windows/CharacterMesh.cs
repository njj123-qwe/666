using System;
using System.Runtime.InteropServices;

namespace OffDuty.Desktop
{
    // A joint's local +Z is the front. X therefore points to the character's left.
    // The same transforms drive the meshes and the attachments used by the other actors.
    internal struct Joint
    {
        internal V3 P, X, Y, Z;
        internal static readonly V3 Up = new V3(0,1,0), Right = new V3(1,0,0), Front = new V3(0,0,1);
        internal static readonly Joint Identity = new Joint(new V3(),Right,Up,Front);

        internal Joint(V3 p, V3 x, V3 y, V3 z) { P=p; X=x; Y=y; Z=z; }
        internal static V3 Unit(V3 v) { double n=v.Length; return n<.000001 ? new V3() : v*(1/n); }
        internal static V3 Cross(V3 a, V3 b)
        {
            return new V3(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);
        }
        internal static double Dot(V3 a,V3 b) { return a.X*b.X+a.Y*b.Y+a.Z*b.Z; }

        internal static Joint From(V3 p) { return new Joint(p,Right,Up,Front); }
        internal static Joint At(V3 p,double heading) { return From(p).Turn(Math.PI-heading); }

        // +Y along the bone, +Z as close as possible to the front of the cloth.
        internal static Joint Bone(V3 from,V3 to,V3 front)
        {
            V3 axis=Unit(to-from), side=Cross(axis,front);
            if (side.Length<.001) side=Cross(axis,Math.Abs(axis.Y)<.8 ? Up : Front);
            side=Unit(side);
            return new Joint(from,side,axis,Cross(side,axis));
        }

        internal V3 Point(double x,double y,double z) { return P+X*x+Y*y+Z*z; }
        internal Joint Move(double x,double y,double z) { return new Joint(Point(x,y,z),X,Y,Z); }
        internal Joint Size(double x,double y,double z) { return new Joint(P,X*x,Y*y,Z*z); }

        internal Joint Nod(double r)
        {
            double c=Math.Cos(r),s=Math.Sin(r);
            return new Joint(P,X,Y*c+Z*s,Z*c-Y*s);
        }
        internal Joint Turn(double r)
        {
            double c=Math.Cos(r),s=Math.Sin(r);
            return new Joint(P,X*c-Z*s,Y,Z*c+X*s);
        }
        internal Joint Lean(double r)
        {
            double c=Math.Cos(r),s=Math.Sin(r);
            return new Joint(P,X*c+Y*s,Y*c-X*s,Z);
        }

        [DllImport("opengl32")] private static extern void glMultMatrixd(double[] matrix);

        internal void Place(double[] m,Canvas3D.DrawList mesh)
        {
            m[0]=X.X; m[1]=X.Y; m[2]=X.Z;
            m[4]=Y.X; m[5]=Y.Y; m[6]=Y.Z;
            m[8]=Z.X; m[9]=Z.Y; m[10]=Z.Z;
            m[12]=P.X; m[13]=P.Y; m[14]=P.Z; m[15]=1;
            GL.glPushMatrix();
            glMultMatrixd(m);
            mesh.Draw();
            GL.glPopMatrix();
        }
    }

    // Made once on creation of the WGL context. Profiles and swept, tapered paths
    // give faces, hair, cloth, shoes and fingers different silhouettes at every angle.
    internal sealed class CharacterMesh
    {
        internal readonly bool Far;
        internal CharacterMesh(bool far) { Far=far; }

        internal struct Ring
        {
            internal readonly double Y, W, D, Z, X;
            internal Ring(double y,double rx,double rz,double z=0,double x=0)
            { Y=y; W=rx; D=rz; Z=z; X=x; }
        }

        internal static int Tint(int c,double k)
        {
            return ((int)Math.Min(255,(c>>16)*k)<<16) |
                ((int)Math.Min(255,(c>>8&255)*k)<<8) | (int)Math.Min(255,(c&255)*k);
        }

        private static void Vertex(V3 p,V3 n,int c)
        {
            GL.glColor4d((c>>16)/255.0,(c>>8&255)/255.0,(c&255)/255.0,1);
            GL.glNormal3d(n.X,n.Y,n.Z);
            GL.glVertex3d(p.X,p.Y,p.Z);
        }

        internal static void Triangle(V3 a,V3 b,V3 c,int tint,V3 outwards)
        {
            V3 n=Joint.Unit(Joint.Cross(b-a,c-a));
            if (Joint.Dot(outwards,n)<0) n=n*(-1);
            Vertex(a,n,tint); Vertex(b,n,tint); Vertex(c,n,tint);
        }

        internal static void Panel(V3 a,V3 b,V3 c,V3 d,int tint,V3 outwards)
        {
            Triangle(a,b,c,tint,outwards);
            Triangle(c,d,a,tint,outwards);
        }

        private static double Power(double x,double e) { return Math.Sign(x)*Math.Pow(Math.Abs(x),e); }

        // Closed superellipse rings, in increasing order along Y. Exponent 1 is
        // circular. Lower exponents give a squarer cross section with soft corners.
        internal void Loft(Joint j,int color,int steps,double exponent,double softness,params Ring[] rings)
        {
            if (Far) steps = steps<=8 ? 6 : steps<=12 ? 8 : 10;
            int length=rings.Length;
            V3[,] pos=new V3[length,steps], normals=new V3[length,steps];
            for (int i=0;i<steps;i++)
            {
                double r=2*Math.PI*i/steps;
                double x=Power(Math.Sin(r),exponent), z=Power(Math.Cos(r),exponent);
                for (int t=0;t<length;t++)
                {
                    Ring b=rings[t];
                    pos[t,i]=j.Point(b.X+b.W*x,b.Y,b.Z+b.D*z);
                }
            }

            for (int t=0;t<length;t++)
            for (int i=0;i<steps;i++)
            {
                int next=(i+1)%steps, prev=(i+steps-1)%steps;
                V3 p=pos[t,i];
                V3 side=Joint.Unit(pos[t,next]-p)+Joint.Unit(p-pos[t,prev]);
                V3 up=(t==length-1 ? j.Point(rings[t].X,rings[t].Y,rings[t].Z)-p : pos[t+1,i]-p);
                V3 down=(t==0 ? p-j.Point(rings[t].X,rings[t].Y,rings[t].Z) : p-pos[t-1,i]);
                normals[t,i]=Joint.Unit(Joint.Cross(side,Joint.Unit(up)+Joint.Unit(down)));
            }

            for (int t=0;t<length-1;t++)
            for (int i=0;i<steps;i++)
            {
                int k=(i+1)%steps;
                V3 a=pos[t,i],b=pos[t,k],c=pos[t+1,k],d=pos[t+1,i];
                V3 flat=Joint.Unit(Joint.Cross(b-d,c-a))*(1-softness);
                V3 na=normals[t,i]*softness+flat, nb=normals[t,k]*softness+flat;
                V3 nc=normals[t+1,k]*softness+flat, nd=normals[t+1,i]*softness+flat;
                Vertex(a,na,color); Vertex(b,nb,color); Vertex(c,nc,color);
                Vertex(c,nc,color); Vertex(d,nd,color); Vertex(a,na,color);
            }
            for (int top=0;top<=1;top++)
            {
                int t=top*(length-1);
                V3 n=j.Y*(2*top-1);
                for (int i=1;i<steps-1;i++)
                    Triangle(pos[t,0],pos[t,i],pos[t,i+1],color,n);
            }
        }

        internal void SoftBox(Joint j,int c,double w,double h,double d,double bevel)
        {
            double x=w*.5, y=h*.5, z=d*.5, k=Math.Min(bevel,.84*Math.Min(x,Math.Min(y,z)));
            Loft(j,c,12,.31,.15,
                new Ring(-y,x-k,z-k),new Ring(-y+k,x,z),
                new Ring(y-k,x,z),new Ring(y,x-k,z-k));
        }

        internal void Oval(Joint j,int c,double w,double h,double d,int steps=10)
        {
            Loft(j,c,steps,.94,.82,new Ring(-h,w*.25,d*.25),
                new Ring(-.73*h,w*.71,d*.71),new Ring(-.32*h,w*.956,d*.956),
                new Ring(.32*h,w*.956,d*.956),new Ring(.73*h,w*.71,d*.71),new Ring(h,w*.25,d*.25));
        }

        internal void Rod(V3 a,V3 b,int c,double radius,double breadth=1,double power=.94,int steps=8)
        {
            var j=Joint.Bone(a,b,Joint.Front);
            Loft(j,c,steps,power,.44,new Ring(0,radius,radius*breadth),
                new Ring((b-a).Length,radius,radius*breadth));
        }

        // Sweep from root to tip, orienting each cross section to the path tangent.
        internal void Sweep(int tint,V3 front,V3[] points,double[] widths,double depth,double power=.75,int sides=8)
        {
            if (Far) sides=6;
            V3[] ring=new V3[sides],last=new V3[sides],normal=new V3[sides],oldNormal=new V3[sides];
            for (int t=0;t<points.Length;t++)
            {
                V3 p=points[t];
                V3 tangent=points[Math.Min(t+1,points.Length-1)]-points[Math.Max(0,t-1)];
                var j=Joint.Bone(p,p+tangent,front);
                for (int i=0;i<sides;i++)
                {
                    double a=2*Math.PI*i/sides;
                    ring[i]=j.Point(Power(Math.Sin(a),power)*widths[t],0,Power(Math.Cos(a),power)*widths[t]*depth);
                    normal[i]=Joint.Unit(j.X*Math.Sin(a)+j.Z*(Math.Cos(a)/depth));
                }
                if (t>0)
                for (int i=0;i<sides;i++)
                {
                    int k=(i+1)%sides;
                    V3 n=Joint.Unit(normal[i]+normal[k]+oldNormal[i]+oldNormal[k])*.74;
                    V3 a=oldNormal[i]*.26+n,b=oldNormal[k]*.26+n,c=normal[k]*.26+n,d=normal[i]*.26+n;
                    Vertex(last[i],a,tint); Vertex(last[k],b,tint); Vertex(ring[k],c,tint);
                    Vertex(ring[k],c,tint); Vertex(ring[i],d,tint); Vertex(last[i],a,tint);
                }
                if (t==0 || t==points.Length-1)
                for (int i=1;i<sides-1;i++) Triangle(ring[0],ring[i],ring[i+1],tint,j.Y*(t==0?-1:1));
                var tmp=last; last=ring; ring=tmp;
                tmp=oldNormal; oldNormal=normal; normal=tmp;
            }
        }
    }
}
