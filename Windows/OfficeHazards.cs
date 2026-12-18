using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private Canvas3D.DrawList forecast, wax, routeMarks, leadBadge;

        private void BuildHazards()
        {
            forecast = Own(g.Compile(() => WaxMarking(true)));
            wax = Own(g.Compile(() => WaxMarking(false)));
            routeMarks = Own(g.Compile(TrainMarking));
            leadBadge = Bake(t =>
            {
                t.Box(0,0,0,.303,.236,.034,0xff842e);
                t.Panel(0,0,.019,.287,.225,0xff9a32,0xfb582b);
                t.Panel(0,.098,.022,.268,.017,Ivory);
                t.Box(0,.122,.021,.081,.045,.02,Ink);
                for (int s=-1; s<=1; s+=2) t.Panel(.042*s,-.013,.024,.044,.123,0xfff9d1);
            });
        }

        private void GroundRect(double x, double z, double w, double d, int color, double opacity, double y=.008)
        {
            g.Quad(new V3(x,y,z),new V3(x+w,y,z),new V3(x+w,y,z+d),new V3(x,y,z+d),color,opacity);
        }

        private void WaxMarking(bool warning)
        {
            const double left = WaxLane.West, right = WaxLane.East;
            const double top = WaxLane.North, bottom = WaxLane.South;
            double width = right-left, depth = bottom-top;
            int edge = warning ? 0xffc951 : 0x9ffff2;
            GroundRect(left,top,width,depth,warning ? 0x754130 : 0x219fa9,.66);
            GroundRect(left,top,width,.046,edge,1,.011);
            GroundRect(left,bottom-.046,width,.046,edge,1,.011);
            GroundRect(left,top,.046,depth,edge,1,.011);
            GroundRect(right-.046,top,.046,depth,edge,1,.011);
            if (warning)
            {
                for (int i=0; i<10; ++i)
                {
                    double x = left+.062+i*.589;
                    g.Quad(new V3(x,.012,top+.066),new V3(x+.26,.012,top+.066),
                           new V3(x+1.24,.012,bottom-.066),new V3(x+.98,.012,bottom-.066),0xffb636,.81);
                }
            }
            else
            {
                for (int i=0; i<7; ++i)
                {
                    double x = left+.49+.956*i;
                    g.Shadow(x,.013,8,.39,.938,0xd1ffec,.43);
                    g.Shadow(x+.07,.014,7.77,.091,.65,0xeefffa,.76);
                }
            }
            // Give the player at the west entrance a southbound bypass arrow.
            GroundRect(12.063,7.65,.45,1.116,0x174c50,.88,.016);
            GroundRect(12.216,7.734,.14,.548,0xffedb5,1,.017);
            g.Triangle(new V3(12.014,.018,8.231),new V3(12.569,.018,8.231),new V3(12.289,.018,8.728),0xffd961);
            g.Push();
            g.Move(12.287,.017,7.267);
            g.RotateX(-Math.PI*.5);
            Letter(Loc.T("DETOUR","绕行"),0,0,0,.38,0xffefb7);
            g.Pop();
        }

        private void TrainMarking()
        {
            for (double x = TrainCourse.StartX; x<TrainCourse.EndX-.3; x+=.74)
            {
                GroundRect(x-.021,TrainCourse.LaneY-.061,.453,.121,0x20363c,.79);
                GroundRect(x,TrainCourse.LaneY-.036,.414,.072,0xffdb77,1,.011);
            }
            for (double x=TrainCourse.StartX+.22; x<TrainCourse.EndX-.2; x+=2.67)
            {
                double z=TrainCourse.LaneY;
                for (int s=-1; s<=1; s+=2)
                    g.Triangle(new V3(x,.013,z+.19*s),new V3(x+.348,.013,z+.19*s),
                        new V3(x,.013,z+.439*s),0xffb441);
            }
        }

        // A train crosses even when a trolley stays parked on the line. Fold
        // its body below the bumper and keep the pause marker visible above the
        // riders. This uses the presented poses only; no extra collision or clock.
        private static double Duck(PlanPoint at, CartBody cart)
        {
            var delta=at-cart.Position;
            var right=PlanPoint.Right(cart.Yaw);
            var forward=PlanPoint.Forward(cart.Yaw);
            double across=Math.Abs(delta.X*right.X+delta.Y*right.Y)-OfficeLayout.CartWidth*.5;
            double ahead=Math.Abs(delta.X*forward.X+delta.Y*forward.Y)-OfficeLayout.CartDepth*.5;
            double t=Math.Max(0,Math.Min(1,(.754-Math.Max(across,ahead))/.405));
            return t*t*(3-2*t);
        }

        private void DrawHazards(OfficeEffects fx, CartBody cart, bool reduced, int floor=0)
        {
            if (fx.Finished || fx.RemainingTicks<=0 || fx.IncidentFloor!=floor) return;
            if (fx.Incident.Hazard=="W")
            {
                bool warning = fx.Incident.Phase==IncidentPhase.Warning;
                (warning ? forecast : wax).Draw();
                if (warning || reduced) return;
                for (int i=0; i<6; ++i)
                {
                    double x = WaxLane.West+.58+i*1.12;
                    double z = 8+.52*Math.Sin(fx.Tick*.037+i*4.06);
                    double w = .014+.016*(1+Math.Cos(fx.Tick*.10+i));
                    GroundRect(x-w*.5,z-.127,w,.254,0xeaffeb,.91,.016);
                    GroundRect(x-.103,z-w*.5,.206,w,0xeaffeb,.88,.016);
                }
            }
            if (fx.Incident.Hazard!="T") return;
            routeMarks.Draw();
            int first = Math.Max(0,fx.Leader);
            for (int i=0; i<TrainCourse.Count; ++i)
            {
                var chair = fx.Chair(i,floor);
                if (!chair.Visible) continue;
                double duck = !cart.Riding && cart.Floor==floor ? Duck(chair.Position,cart) : 0;
                g.Push();
                g.Move(V3.At(chair.Position,0));
                g.Shadow(.073,.017,.041,.568,.486,0x261731,.58);
                g.Shadow(0,.018,0,.345,.328,0x20182d,.65);
                g.Push();
                double sway = !reduced && chair.Moving ? .067*Math.Sin(fx.TrainTick*.21+i) : 0;
                g.Face(Math.PI*.5+sway);
                g.Scale(1,1-.892*duck,1);
                g.Kit("PR_Chair");
                g.Pop();
                if (i==first)
                {
                    g.Move(-.245,1.207+.361*duck,0);
                    g.RotateY(-g.Camera.Yaw);
                    double size=1-.337*duck;
                    g.Scale(size,size,size);
                    if (duck<.07) g.Box(0,-.153,0,.048,.155,.037,Ink);
                    else g.Triangle(new V3(-.064,-.141,0),new V3(.064,-.141,0),new V3(0,-.212,0),0xff8e32);
                    g.RotateZ(sway);
                    leadBadge.Draw();
                    Halo(0,0,.026,.29,.26,0xff9e36,.23);
                }
                g.Pop();
            }
        }
    }
}
