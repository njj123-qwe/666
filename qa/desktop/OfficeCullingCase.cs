using System;
using System.Drawing;

namespace OffDuty.Desktop.Tests
{
    internal static class OfficeCullingCase
    {
        public static void Run()
        {
            var random=new Random(41612);
            int visible=0,reflected=0,rejected=0;
            foreach(double fov in new[]{65.0,85,110})
            foreach(int width in new[]{960,1280,1930})
            for(int i=0;i<8000;++i)
            {
                var eye=new V3(-11+random.NextDouble()*46,1.55,random.NextDouble()*35);
                var view=new View(eye,random.NextDouble()*6.28,random.NextDouble()*2.44-1.22,fov);
                var camera=new OfficeFrustum(view,width/720.0);
                var c=new V3(-12+random.NextDouble()*48,1.35,random.NextDouble()*36);
                var span=new V3(random.NextDouble()*3,1.35,random.NextDouble()*3);
                bool mirror=(i%2)==0, draw=camera.Visible(c,span,mirror);
                if(!draw) ++rejected;
                // A section intersecting an edge with no vertex on screen
                // still has a visible interior. Include the centre as well.
                for(int j=0;j<=8;j++)
                {
                    var q=j==8 ? c:c+new V3((j%2==0?1:-1)*span.X,((j&2)==0?1:-1)*span.Y,
                        (j<4?1:-1)*span.Z);
                    PointF pixel;
                    if(!view.Project(mirror?new V3(q.X,-q.Y,q.Z):q,width,720,out pixel)) continue;
                    Check.That(draw,"Culled a visible "+(mirror?"reflected":"upright")+" object");
                    if(mirror) ++reflected; else ++visible;
                }
            }
            Check.That(visible>500 && reflected>500 && rejected>5000,"Inconclusive view coverage");
            Console.WriteLine("PASS 72000 section tests, {0} real and {1} mirrored samples, {2} sections skipped",
                visible,reflected,rejected);
        }
    }
}
