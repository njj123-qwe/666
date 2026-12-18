using System;
using System.Drawing;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private struct Guide
        {
            internal string Text;
            internal double Bearing;
            internal int Meters,Color;
            internal bool Primary;
        }

        // Two coworkers, plus two lifts, maximum. Reused across frames.
        private readonly Guide[] guides=new Guide[4];
        private int guideCount;

        private string ToyNotice(int sinceArrival)
        {
            var events=fx.Tower.Feedback;
            for(int i=events.Count-1;i>=0;i--)
            {
                var e=events[i];
                if(e.Tick<sinceArrival) break;
                if(e.Floor!=player.Floor || e.Kind==ToyCue.Launch) continue;
                switch(e.Kind)
                {
                    case ToyCue.Fan:return Loc.T("Wind Boost!","风机推了一把");
                    case ToyCue.Sofa:return Loc.T("Sofa Bounce!","沙发回弹");
                    case ToyCue.Belt:return Loc.T("Belt Boost!","传送带加速");
                    case ToyCue.Catch:return Loc.T("Clean Catch!","稳稳接住");
                    case ToyCue.Relay:return Loc.T("Chair Relay!","接力滑椅");
                    case ToyCue.WindStamp:return Loc.T("Tailwind Stamp!","顺风进绿梯");
                    case ToyCue.BounceStamp:return Loc.T("Bounce Stamp!","反弹进绿梯");
                    default:return Loc.TranslatePortable(e.Caption);
                }
            }
            return "";
        }

        private void GuideTo(PlanPoint target,string label,int color,bool primary)
        {
            double bearing=PlayHints.Direction(player,target);
            var guide=new Guide{Text=label,Bearing=bearing,Color=color,Primary=primary,
                Meters=(int)Math.Round(player.Position.DistanceTo(target))};
            int i=guideCount++;
            while(i>0 && Math.Abs(guides[i-1].Bearing)>Math.Abs(bearing))
            {
                guides[i]=guides[i-1];
                --i;
            }
            guides[i]=guide;
        }

        private void TowerNavigation()
        {
            var book=fx.Tower;
            var map=book.Map(player.Floor);
            int remaining=book.Remaining(player.Floor);
            bool full=Driving && (state.Seats[0]!=null || state.Seats[1]!=null);
            bool bring=full || hand!=null && !Driving;
            bool next=remaining==0 && !state.Passed;
            bool panel=state.Passed && slot==0 && !bring;

            guideCount=0;
            GuideTo(panel?OfficeSimulation.Panel:map.Delivery.Center,
                panel?Loc.T("Clock Out","收工"):Loc.T("Exit","绿梯"),Green,bring || panel);
            GuideTo(map.BlueLift.Center,Loc.T("Lift","蓝梯"),Blue,next);
            for(int i=0;i<state.Total;i++)
            {
                var other=Rider(i);
                if(!other.Active || other.Floor!=player.Floor || other.Id==hand ||
                    Driving && state.Seats.Contains(other.Id)) continue;
                GuideTo(other.Position,Loc.Coworker(other.Id),Gold,!bring && !panel && Reach.Owner(state,other.Id)<0);
            }
            Side(-1);
            Side(1);

            // Clean Bottom-Left Floor Badge (symmetric 58px height to Bottom-Right Hotbar)
            double y=H-Top-60;
            Glass(Left,y,196,58,Deep,13,.88,DepartmentArt.For(map.Number).Color);
            Box(Left+10,y+11,4.5,18,DepartmentArt.For(map.Number).Color,2);
            Type(Loc.FloorTitle(map.Number),Left+22,y+20,17,White,0,limit:166);
            Key("Tab",Left+28,y+43,38,19);
            Type(Loc.T("Map","地图"),Left+54,y+43,13,Paper,0,bold:false);
            string remText=remaining==0?Loc.T("CLEAR","已清空"):Loc.T(remaining+" left",remaining+" 人");
            Type(remText,Left+184,y+43,14,remaining==0?Green:Gold,1);
        }

        // Sleek, slim edge directional pips (compact footprint so they stay tucked at the frame edge).
        private void Side(int sign)
        {
            int rows=0;
            double w=108;
            for(int i=0;i<guideCount;i++)
            {
                if((guides[i].Bearing<0?-1:1)!=sign) continue;
                ++rows;
                if(guides[i].Text.Length>5) w=140;
            }
            if(rows==0) return;
            const double step=36;
            double x=sign<0?Left:Right-w;
            double height=step*rows;
            double top=H*.50-height*.5;
            for(int i=0;i<state.Total;i++)
            {
                var rider=Rider(i);
                if(!rider.Active || rider.Floor!=player.Floor) continue;
                PointF p;
                if(!G.Camera.Project(V3.At(rider.Position,rider.OnChair?1.06:1.28),G.Width,G.Height,out p)) continue;
                double r=Math.Min(80,W*.12/Math.Max(1,player.Position.DistanceTo(rider.Position)));
                double u=p.X/Scale,v=p.Y/Scale;
                if(u<x-r || u>x+w+r || v<top-r || v>top+height+r) continue;
                double below=v+r+6,above=v-r-height-6;
                if(below+height<H-Top-76) top=below;
                else if(above>Top+156) top=above;
            }
            if(fx.Showdown!=null)
            {
                double cutoff=H-Top-82;
                if(sign>0 && local!=null && local.Room!=null)
                    cutoff-=state.Connected.Count<=2?48:82;
                top=Math.Min(top,cutoff-height);
            }
            double y=top+step*.5;
            for(int i=0;i<guideCount;i++)
            {
                var g=guides[i];
                if((g.Bearing<0?-1:1)!=sign) continue;
                int fill=g.Primary?g.Color:0x081e29;
                int fg=g.Primary?Deep:White;
                Box(x,y-15.5,w,31,fill,10,g.Primary?.94:.74);
                double a=x+(sign<0?16:w-16);
                Arrow(a,y,g.Bearing,.76,g.Primary?Deep:g.Color);
                Type(g.Text,x+(sign<0?31:11),y,14,g.Primary?Deep:g.Color,0,limit:w-74);
                Type(g.Meters+"m",x+(sign<0?w-10:w-30),y,14,fg,1,limit:36);
                y+=step;
            }
        }

        private void TeamFloors()
        {
            double x=Right-178,y=H-Top-126;
            int n=0;
            int count=state.Connected.Count;
            if(count<=2) y+=30;
            Glass(x,y,178,count<=2?38:68,Deep,11,.86);
            foreach(int other in state.Connected)
            {
                var p=Peer(other);
                double u=x+19+86*(n%2),v=y+19+30*(n/2);
                Disk(u,v,11,CrewColors[other]);
                Type((other+1).ToString(),u,v,14,Ink);
                bool me=other==slot;
                string name=me?(slot==0?Loc.T("Host","房主"):Loc.T("You","我")):p.RideTicks>0?Loc.T("Lift","换楼"):
                    DepartmentArt.For(fx.Tower.Number(p.Floor)).Code;
                Type(name,u+38,v,14,me?Paper:CrewColors[other],limit:48);
                ++n;
            }
        }
    }
}
