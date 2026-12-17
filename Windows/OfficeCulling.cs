using System;
using System.Collections.Generic;

namespace OffDuty.Desktop
{
    // Frustum planes through the eye, in the same east / up / south axes and
    // horizontal field of view as Canvas3D.Perspective. There are no frame-time
    // allocations. Reflected furniture is tested at its mirrored height.
    internal struct OfficeFrustum
    {
        private readonly V3 eye, left, right, top, bottom;
        internal OfficeFrustum(View view,double aspect)
        {
            double c=Math.Cos(view.Yaw),s=Math.Sin(view.Yaw);
            double cp=Math.Cos(view.Pitch),sp=Math.Sin(view.Pitch);
            var f=new V3(s*cp,sp,-c*cp);
            var x=new V3(c,0,s);
            var y=new V3(-s*sp,cp,c*sp);
            double w=Math.Tan(view.Fov*Math.PI/360);
            eye=view.Eye;
            left=f*w+x;
            right=f*w-x;
            top=f*(w/aspect)-y;
            bottom=f*(w/aspect)+y;
        }

        private static bool Behind(V3 n,V3 d,V3 size)
        {
            return n.X*d.X+n.Y*d.Y+n.Z*d.Z+Math.Abs(n.X*size.X)+
                Math.Abs(n.Y*size.Y)+Math.Abs(n.Z*size.Z)<-.02;
        }

        internal bool Visible(V3 center,V3 half,bool reflection)
        {
            if(reflection) center=new V3(center.X,-center.Y,center.Z);
            var d=center-eye;
            return !Behind(left,d,half) && !Behind(right,d,half) &&
                !Behind(top,d,half) && !Behind(bottom,d,half);
        }
    }

    // The limit is measured from emitted world vertices, including
    // overhanging lamps, plant leaves and chairs outside collision bounds.
    internal sealed class OfficeSection
    {
        private double x0=double.MaxValue,y0=double.MaxValue,z0=double.MaxValue;
        private double x1=double.MinValue,y1=double.MinValue,z1=double.MinValue;
        private V3 center,size;
        internal Canvas3D.DrawList Mesh;
        internal void Include(V3 p)
        {
            if(p.X<x0) x0=p.X;
            if(p.Y<y0) y0=p.Y;
            if(p.Z<z0) z0=p.Z;
            if(p.X>x1) x1=p.X;
            if(p.Y>y1) y1=p.Y;
            if(p.Z>z1) z1=p.Z;
        }
        internal void Finish()
        {
            center=new V3((x1+x0)*.5,(y1+y0)*.5,(z1+z0)*.5);
            size=new V3((x1-x0)*.5,(y1-y0)*.5,(z1-z0)*.5);
        }
        internal void Draw(ref OfficeFrustum camera,bool mirror)
        {
            if(camera.Visible(center,size,mirror)) Mesh.Draw();
        }
    }

    internal sealed class OfficeFurniture : IDisposable
    {
        private readonly List<OfficeSection> pieces=new List<OfficeSection>();
        internal void Bake(Canvas3D g,TowerLighting light,Action<OfficeMesh> draw)
        {
            var section=new OfficeSection();
            light.Section=section;
            try
            {
                section.Mesh=g.Compile(delegate
                {
                    GL.glBegin(GL.Triangles);
                    try { draw(new OfficeMesh(g.Assets,null,light)); }
                    finally { GL.glEnd(); }
                });
            }
            finally { light.Section=null; }
            section.Finish();
            pieces.Add(section);
        }
        internal void Draw(ref OfficeFrustum camera,bool mirror)
        {
            for(int i=0;i<pieces.Count;i++) pieces[i].Draw(ref camera,mirror);
        }
        public void Dispose()
        {
            foreach(var section in pieces) section.Mesh.Dispose();
            pieces.Clear();
        }
    }
}
