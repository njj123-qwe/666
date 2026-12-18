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
            // These are short, already-confirmed outcomes. Retained edges let
            // a slow frame show a contact once, without restarting its clock.
            var events=fx.Tower.Feedback;
            for(int i=events.Count-1;i>=0;i--)
            {
                var e=events[i];
                if(e.Tick<sinceArrival) break;
                if(e.Floor!=player.Floor || e.Kind==ToyCue.Launch) continue;
                if(options.Subtitles) return e.Caption;
                switch(e.Kind)
                {
                    case ToyCue.Fan:return "风机推了一把";
                    case ToyCue.Sofa:return "沙发回弹";
                    case ToyCue.Belt:return "传送带加速";
                    default:return e.Caption;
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
            // Targets straight ahead sort above targets behind you.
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
            GuideTo(panel?OfficeSimulation.Panel:map.Delivery.Center,panel?"收工":"绿梯",Green,bring || panel);
            GuideTo(map.BlueLift.Center,"蓝梯",Blue,next);
            for(int i=0;i<state.Total;i++)
            {
                var other=Rider(i);
                if(!other.Active || other.Floor!=player.Floor || other.Id==hand ||
                    Driving && state.Seats.Contains(other.Id)) continue;
                GuideTo(other.Position,PlayHints.NameOf(other.Id),Gold,!bring && !panel && Reach.Owner(state,other.Id)<0);
            }
            Side(-1);
            Side(1);
            double y=H-Top-88;
            Plate(Left,y,193,78,Deep,15,.93);
            Box(Left+12,y+13,5,21,DepartmentArt.For(map.Number).Color,2);
            Type(OfficeComedy.FloorTitle(map.Number),Left+25,y+23,20,White,0,limit:159);
            Key("Tab",Left+37,y+55,47,24);
            Type(local!=null && local.Client.ToggleOverlays?"切换看图":"按住看图",Left+99,y+55,16,Paper);
            Type(remaining+" 人",Left+161,y+55,17,remaining==0?Green:Gold);
        }

        private void Side(int sign)
        {
            int rows=0;
            double w=134;
            for(int i=0;i<guideCount;i++)
            {
                if((guides[i].Bearing<0?-1:1)!=sign) continue;
                ++rows;
                // Keep the full numbered name (同事 3 号) separate from
                // a two-digit distance, including at the smallest HUD scale.
                if(guides[i].Text.Length>2) w=166;
            }
            if(rows==0) return;
            const double step=42;
            double x=sign<0?Left:Right-w;
            double height=step*rows;
            double top=H*.507-height*.5;
            // Keep a close face clear if a tag would land across its eyes.
            // Clamp the stack away from the clock, seats and hand controls.
            for(int i=0;i<state.Total;i++)
            {
                var rider=Rider(i);
                if(!rider.Active || rider.Floor!=player.Floor) continue;
                PointF p;
                if(!G.Camera.Project(V3.At(rider.Position,rider.OnChair?1.06:1.28),G.Width,G.Height,out p)) continue;
                double r=Math.Min(95,W*.15/Math.Max(1,player.Position.DistanceTo(rider.Position)));
                double u=p.X/Scale,v=p.Y/Scale;
                if(u<x-r || u>x+w+r || v<top-r || v>top+height+r) continue;
                double below=v+r+6,above=v-r-height-6;
                if(below+height<H-Top-96) top=below;
                else if(above>Top+172) top=above;
            }
            if(fx.Showdown!=null)
            {
                var room=fx.Showdown.Floor(player.Floor);
                double cutoff=H-Top-103;
                if(sign>0 && local!=null && local.Room!=null)
                    cutoff-=state.Connected.Count<=2?55:89;
                top=Math.Min(top,cutoff-height);
                var a=fx.Tower.Map(player.Floor).Annex;
                int bit=1<<slot;
                if(room.Found && player.Position.DistanceTo(a.HiddenDoor)<8)
                {
                    if((room.SpareMask&bit)==0) top=AvoidParcel(a.Spare,x,w,top,height,cutoff);
                    int dept=StampBook.Department(room.Number);
                    if(dept>=0 && !fx.Showdown.Kit(slot).Has(17+dept))
                        top=AvoidParcel(a.File,x,w,top,height,cutoff);
                }
                if((room.ItemMask&bit)==0) top=AvoidParcel(a.Tool,x,w,top,height,cutoff);
                for(int i=0;i<4;++i)
                {
                    var foe=room.Actor(i);
                    PointF projected;
                    if(!foe.Alive || !G.Camera.Project(V3.At(foe.Position,i==1?1.88:1.41),
                        G.Width,G.Height,out projected)) continue;
                    double radius=Math.Min(96,W*.235/Math.Max(1,player.Position.DistanceTo(foe.Position)));
                    double u=projected.X/Scale,v=projected.Y/Scale;
                    if(u<x-radius || u>x+w+radius || v<top-radius || v>top+height+radius) continue;
                    if(v+radius+7+height<=cutoff) top=v+radius+7;
                    else if(v-radius-height-7>=Top+154) top=v-radius-height-7;
                }
            }
            double y=top+step*.5;
            for(int i=0;i<guideCount;i++)
            {
                var g=guides[i];
                if((g.Bearing<0?-1:1)!=sign) continue;
                int fill=g.Primary?g.Color:Deep,fg=g.Primary?Deep:White;
                Plate(x,y-18,w,36,fill,12,g.Primary?.96:.88);
                double a=x+(sign<0?19:w-19);
                Arrow(a,y,g.Bearing,.96,g.Primary?Deep:g.Color);
                Type(g.Text,x+(sign<0?36:11),y,17,g.Primary?Deep:g.Color,0,limit:g.Text.Length>2?66:51);
                Type(g.Meters+" 米",x+(sign<0?w-10:w-34),y,16,fg,1,limit:42);
                y+=step;
            }
        }

        private double AvoidParcel(PlanPoint at,double x,double w,double top,double height,double cutoff)
        {
            if(player.Position.DistanceTo(at)>10) return top;
            PointF point;
            if(!G.Camera.Project(V3.At(at,1.2),G.Width,G.Height,out point)) return top;
            double u=point.X/Scale,v=point.Y/Scale;
            double radius=Math.Min(96,W*.37/Math.Max(1,player.Position.DistanceTo(at)));
            if(u<x-radius || u>x+w+radius || v<top-radius || v>top+height+radius) return top;
            if(v+radius+7+height<=cutoff) return v+radius+7;
            if(v-radius-height-7>=Top+154) return v-radius-height-7;
            return top;
        }

        private void TeamFloors()
        {
            double x=Right-184,y=H-Top-88;
            int n=0;
            int count=state.Connected.Count;
            if(count<=2) y+=34;
            Plate(x,y,184,count<=2?44:78,Deep);
            foreach(int other in state.Connected)
            {
                var p=Peer(other);
                double u=x+21+89*(n%2),v=y+22+34*(n/2);
                Disk(u,v,13,CrewColors[other]);
                Type((other+1).ToString(),u,v,17,Ink);
                bool me=other==slot;
                string name=me?(slot==0?"我·房主":"我"):p.RideTicks>0?"换楼":
                    DepartmentArt.For(fx.Tower.Number(p.Floor)).Code;
                Type(name,u+40,v,16,me?Paper:CrewColors[other],limit:49);
                ++n;
            }
        }
    }
}
