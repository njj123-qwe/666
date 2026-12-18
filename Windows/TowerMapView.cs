using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private PlayerBody[] peersInView;
        private PassengerBody[] ridersInView;
        private PlayerBody Peer(int i) {return peersInView==null?local.Session.Simulation.Player(i):peersInView[i];}
        private PassengerBody Rider(int i) {return ridersInView==null?local.Session.Simulation.Passenger(i):ridersInView[i];}

        // Both views use the published directory. In particular index 3 need
        // not be the canteen. A guest has no map at all for an unvisited stop.
        internal static string StopName(TowerState directory,int index)
        {
            if(directory==null || !directory.Visited(index)) return "?";
            return OfficeComedy.FloorTitle(directory.Number(index));
        }

        private void Tour()
        {
            var map=fx.Tower.Map(player.Floor);
            double available=Mid-Left-36;
            // Reserve the footer even on wide screens. Do not resize the
            // map when a turn starts or ends.
            double width=Math.Min(available,Math.Min(666,(H-2*Top-245)*map.Width/map.Depth+32));
            double w=Math.Min(360,available);
            if(fx.Showdown!=null) width=Math.Min(width,Right-Left-w-174);
            double m=(width-32)/map.Width;
            double h=map.Depth*m+105;
            double y=Math.Max(Top+90,(H-h)*.5);
            // Keep the live reticle, clock and phone visible between the two
            // panels. The north side stays fixed when the viewer turns.
            Plate(Left,y,width,h,Deep,18,.97);
            Type(OfficeComedy.FloorTitle(map.Number),Left+18,y+25,23,White,0);
            if(fx.Showdown!=null && local!=null &&
                StampBook.OnFloor(fx.Showdown.Floor(player.Floor),local.AlbumMask)!=0)
            {
                GoldStar(Left+width-168,y+25,11);
                Type("未收藏",Left+width-121,y+25,16,Gold);
            }
            Arrow(Left+width-57,y+25,0,.92,Gold);
            Type("北",Left+width-29,y+24,18,Paper);
            At(Left+16-map.MinX*m,y+52-map.MinY*m);
            Plan(map,m);
            Back();
            double line=y+h-26;
            double unit=(width-20)/4;
            double start=Left+10+unit*.5;
            Arrow(start-24,line,0,.83,Orange);
            Type("我",start+5,line,17,Paper);
            Disk(start+unit-25,line,8,Gold);
            Type("同事",start+unit+9,line,17,Paper);
            Check(start+unit*2-25,line,.84,Green);
            Type("送人",start+unit*2+9,line,17,Paper);
            TwinArrows(start+unit*3-26,line,Blue);
            Type("换楼",start+unit*3+9,line,17,Paper);
            if(fx.Showdown!=null) CastList(map,Left+width+9,Right-w-9,y,h);
            Itinerary(Right-w,y,w,h,map);
            Plate(Mid-125,H-Top-45,250,42,Deep,13,.95);
            Key("Tab",Mid-82,H-Top-25,48,25);
            Type(local!=null && local.Client.ToggleOverlays?"再按收图 · 计时继续":"松开收图 · 计时继续",Mid+27,H-Top-25,17,White);
            if(!SlipWarning && fx.Showdown!=null) SupplyLegend(map);
            if(SlipWarning)
            {
                double side=fx.SlipSide>0?W-Left/2:Left/2;
                Plate(side-16,H*.65-72,32,89,Deep,10);
                SlipStripes(side-7.5);
                double x=Mid+fx.SlipSide*250;
                Plate(x-114,H-Top-45,228,42,Deep,13,.97);
                Type(BrakeWarning,x,H-Top-25,21,Gold);
            }
        }

        private void TwinArrows(double x,double y,int color)
        {
            Arrow(x-7,y-1,0,.59,color);
            Arrow(x+7,y+1,Math.PI,.59,color);
        }

        private static int ToyColor(ToyPad pad)
        {
            return pad.Kind==ToyKind.Belt?0x966517:pad.Kind==ToyKind.Fan?0x6950b2:0xc84950;
        }

        private string ToyName(ToyPad pad)
        {
            if(pad.Kind==ToyKind.Belt) return "传送带";
            if(pad.Kind==ToyKind.Sofa) return "弹力沙发";
            var phase=pad.Phase(state.Tick);
            return phase==ToyPhase.Idle?"风机休息":phase==ToyPhase.Warning?"马上起风":"正在吹风";
        }

        private void Itinerary(double x,double y,double w,double h,FloorMap map)
        {
            var book=fx.Tower;
            int count=Math.Max(1,book.FloorCount);
            bool compact=count>4;
            Plate(x,y,w,h,Deep,18,.97);
            Type(compact?"9层畅游顺序":"换楼顺序",x+19,y+26,22,White,0);
            Key("F",x+w-115,y+25,30,26,Blue);
            Type("蓝梯换楼",x+w-58,y+25,18,Blue);
            double row=(h-142)/count;
            int next=(player.Floor+1)%count;
            if(count>1) Box(x+41,y+52+row*.5,4,row*(count-1),0x67939a);
            for(int i=0;i<count;i++)
            {
                bool here=i==player.Floor,seen=book.Visited(i);
                double cy=y+52+row*(i+.5);
                int number=book.Number(i);
                int left=book.Remaining(i);
                if(here) Box(x+66,cy-row*.5+2,w-78,Math.Max(18,row-4),0x23575c,compact?7:10);
                else if(i!=count-1) Box(x+71,cy+row*.5-1,w-95,1,0x32555c);
                int accent=here?Gold:i==next?Blue:Paper;
                if(here || i==next)
                {
                    double pillH=compact?Math.Min(24,row-4):31;
                    Box(x+9,cy-pillH*.5,68,pillH,accent,compact?7:10);
                    Type(here?"这里":"下一站",x+43,cy,compact?14:17,Ink);
                }
                else
                {
                    Disk(x+43,cy,compact?8:10,Deep);
                    Disk(x+43,cy,compact?5:6,seen?Green:0x9eb8b7);
                }
                double label=x+91;
                int peers=0;
                foreach(int other in state.Connected)
                    if(Peer(other).Floor==i) ++peers;
                bool parked=cart.Floor==i && !cart.Riding;
                double baseline=compact?cy:cy-(peers>0 || parked?12:0);
                if(seen) Box(label-6,baseline-(compact?7:9),4,compact?14:19,DepartmentArt.For(number).Color,2);
                Type(StopName(book,i),label+3,baseline,compact?16:21,accent,0,limit:w-(compact?166:170));
                Type(left==0?"已清空":left+" 人",x+w-24,cy,compact?15:19,left==0?Green:White,1);
                if(!compact)
                {
                    double mark=label+13;
                    foreach(int other in state.Connected)
                    {
                        var p=Peer(other);
                        if(p.Floor!=i) continue;
                        Disk(mark,cy+12,10,CrewColors[other]);
                        Type((other+1).ToString(),mark,cy+12,15,Ink);
                        mark+=26;
                    }
                    if(parked) Symbol("cart",mark+4,cy+11,25,Blue);
                }
                else if(parked) Symbol("cart",x+w-74,cy,18,Blue);
            }
            double bottom=y+h;
            int driver=Reach.Owner(state,Reach.Handle);
            string car=cart.Riding?"换楼中":driver<0?"可接手":(driver+1)+" 号在推";
            if(!cart.Riding) car=DepartmentArt.For(book.Number(cart.Floor)).Code+" · "+car;
            Symbol("cart",x+32,bottom-68,27,Blue);
            Type("推车    "+car,x+58,bottom-68,18,Paper,0,limit:w-72);
            for(int i=0;i<2;++i)
            {
                var pad=map.Toys[i];
                double u=x+17+i*w*.5;
                Box(u,bottom-44,w*.5-28,32,ToyColor(pad),9);
                Arrow(u+19,bottom-28,Math.Atan2(pad.Direction.X,-pad.Direction.Y),.71,White);
                Type(ToyName(pad),u+w*.25,bottom-28,17,White,limit:w*.5-68);
            }
        }

        private void Tile(FloorBlock b,double m,int fill)
        {
            Box(b.MinX*m,b.MinY*m,b.Width*m,b.Depth*m,fill);
        }

        private void Plan(FloorMap map,double m)
        {
            Box(map.MinX*m,map.MinY*m,map.Width*m,map.Depth*m,0xf6e6c6);
            for(double x=map.MinX+2;x<map.MaxX;x+=2) Box(x*m,0,1,map.Depth*m,0xe8d8ba);
            for(double y=2;y<map.MaxY;y+=2) Box(map.MinX*m,y*m,map.Width*m,1,0xe8d8ba);
            if(Warning && fx.IncidentFloor==player.Floor)
            {
                if(fx.Incident.Hazard=="W") Tile(map.Wax,m,0xfeb86d);
                if(fx.Incident.Hazard=="T")
                    Stroke(map.TrainStart.X*m,map.TrainStart.Y*m,map.TrainEnd.X*m,map.TrainEnd.Y*m,9,Red,.58);
            }
            foreach(var b in map.Blocks)
            {
                bool landmark=b.Kind==BlockKind.Landmark;
                bool wall=b.Kind==BlockKind.Wall || b.Kind==BlockKind.LiftWall;
                Tile(b,m,wall?Deep:landmark?DepartmentArt.For(map.Number).Color:0x416468);
                if(!wall) Box(b.MinX*m,b.MinY*m,b.Width*m,2,0xffffff,0,.18);
            }
            Tile(map.Delivery,m,0x098264);
            Tile(map.BlueLift,m,0x1d6bbc);
            Check(map.Delivery.Center.X*m,map.Delivery.Center.Y*m,1,White);
            TwinArrows(map.BlueLift.Center.X*m,map.BlueLift.Center.Y*m,White);
            foreach(var pad in map.Toys)
            {
                Tile(pad.Area,m,ToyColor(pad));
                int highlight=pad.Phase(state.Tick)==ToyPhase.Warning?Gold:White;
                Arrow(pad.Center.X*m,pad.Center.Y*m,Math.Atan2(pad.Direction.X,-pad.Direction.Y),m*.073,highlight);
            }
            if(fx.Showdown!=null) {CoverAnnex(map,m);RailRoute(map,m);}
            placed=0;
            Mark(player.Position,map,m,slot,true);
            foreach(int other in state.Connected)
            {
                var peer=Peer(other);
                if(other!=slot && peer.Floor==player.Floor && peer.RideTicks==0)
                    Mark(peer.Position,map,m,other,false);
            }
            if(LocalCart) Mark(cart.Position,map,m,-1,false);
            for(int i=0;i<state.Total;i++)
            {
                var rider=Rider(i);
                if(!rider.Active || rider.Floor!=player.Floor) continue;
                Mark(rider.Position,map,m,-2,false);
            }
            if(fx.Showdown!=null) ExtraPins(map,m);
        }

        // At spawn, or with a full cart, several icons can be within a metre.
        // Keep a dot on the real coordinate and lead to the closest free slot.
        private readonly double[] pinsX=new double[32],pinsY=new double[32];
        private int placed;
        private bool Available(double x,double y)
        {
            for(int i=0;i<placed;i++)
            {
                double dx=pinsX[i]-x,dy=pinsY[i]-y;
                if(dx*dx+dy*dy<22*22) return false;
            }
            return true;
        }

        private void Place(PlanPoint at,FloorMap map,double m,out double x,out double y)
        {
            x=at.X*m; y=at.Y*m;
            if(!Available(x,y))
            {
                for(int i=0;i<32;i++)
                {
                    double a=i*Math.PI*.75;
                    double radius=24+(i/8)*12;
                    double x1=x+Math.Cos(a)*radius,y1=y+Math.Sin(a)*radius;
                    if(x1<map.MinX*m+9 || x1>map.MaxX*m-9 || y1<9 || y1>map.MaxY*m-9 || !Available(x1,y1))
                        continue;
                    Stroke(x,y,x1,y1,2.4,Deep);
                    Disk(x,y,3.8,Deep);
                    x=x1; y=y1;
                    break;
                }
            }
            pinsX[placed]=x;
            pinsY[placed++]=y;
        }

        private void Mark(PlanPoint at,FloorMap map,double m,int index,bool self)
        {
            double x,y;
            Place(at,map,m,out x,out y);
            if(self)
            {
                Disk(x,y,12,White);
                Disk(x,y,10,Deep);
                Arrow(x,y,player.Yaw,.84,Orange);
            }
            else if(index>=0)
            {
                Disk(x,y,11,Deep);
                Disk(x,y,9,CrewColors[index]);
                Type((index+1).ToString(),x,y,15,Ink);
            }
            else if(index==-1)
            {
                Disk(x,y,11,Deep);
                Symbol("cart",x,y,22,Blue);
            }
            else
            {
                Disk(x,y,10,0x713b17);
                Disk(x,y,8,Gold);
                Disk(x,y-2,3,Ink);
                Box(x-4,y+1,8,4,Ink,2);
            }
        }
    }
}
