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

        internal static string StopName(TowerState directory,int index)
        {
            if(directory==null || !directory.Visited(index)) return "?";
            return Loc.FloorTitle(directory.Number(index));
        }

        private void Tour()
        {
            var map=fx.Tower.Map(player.Floor);
            double available=Mid-Left-36;
            double width=Math.Min(available,Math.Min(666,(H-2*Top-245)*map.Width/map.Depth+32));
            double w=Math.Min(360,available);
            if(fx.Showdown!=null) width=Math.Min(width,Right-Left-w-174);
            double m=(width-32)/map.Width;
            double h=map.Depth*m+105;
            double y=Math.Max(Top+84,(H-h)*.5);

            // Keep live center reticle uncovered between panels while giving clean unified framing.
            Glass(Left,y,width,h,Deep,16,.95,DepartmentArt.For(map.Number).Color);
            Type(Loc.FloorTitle(map.Number),Left+18,y+24,21,White,0,limit:width-180);
            if(fx.Showdown!=null && local!=null &&
                StampBook.OnFloor(fx.Showdown.Floor(player.Floor),local.AlbumMask)!=0)
            {
                GoldStar(Left+width-146,y+24,9);
                Type(Loc.T("New","未收藏"),Left+width-112,y+24,14,Gold);
            }
            Arrow(Left+width-46,y+24,0,.82,Gold);
            Type(Loc.T("N","北"),Left+width-22,y+24,15,Paper);
            At(Left+16-map.MinX*m,y+50-map.MinY*m);
            Plan(map,m);
            Back();
            double line=y+h-25;
            double unit=(width-20)/4;
            double start=Left+10+unit*.5;
            Arrow(start-24,line,0,.76,Orange);
            Type(Loc.T("You","我"),start+6,line,14,Paper,bold:false);
            Disk(start+unit-24,line,7,Gold);
            Type(Loc.T("Crew","同事"),start+unit+8,line,14,Paper,bold:false);
            Check(start+unit*2-24,line,.76,Green);
            Type(Loc.T("Exit","送人"),start+unit*2+8,line,14,Paper,bold:false);
            TwinArrows(start+unit*3-25,line,Blue);
            Type(Loc.T("Lift","换楼"),start+unit*3+8,line,14,Paper,bold:false);

            if(fx.Showdown!=null) CastList(map,Left+width+10,Right-w-10,y,h);
            Itinerary(Right-w,y,w,h,map);

            Glass(Mid-125,H-Top-44,250,38,Deep,12,.94);
            Key("Tab",Mid-84,H-Top-25,44,22);
            Type(local!=null && local.Client.ToggleOverlays?Loc.T("Toggle Map · Timer Live","再按收图 · 计时继续")
                :Loc.T("Release · Timer Live","松开收图 · 计时继续"),Mid+24,H-Top-25,14,White,bold:false);
            if(!SlipWarning && fx.Showdown!=null) SupplyLegend(map);
            if(SlipWarning)
            {
                double side=fx.SlipSide>0?W-Left/2:Left/2;
                Plate(side-16,H*.65-72,32,89,Deep,10);
                SlipStripes(side-7.5);
                double x=Mid+fx.SlipSide*250;
                Glass(x-116,H-Top-45,232,42,Deep,12,.97,Gold);
                Box(x-106,H-Top-42,212,3,Gold,1.5);
                Type(BrakeWarningText,x,H-Top-24,20,Gold,limit:216);
            }
        }

        private void TwinArrows(double x,double y,int color)
        {
            Arrow(x-7,y-1,0,.56,color);
            Arrow(x+7,y+1,Math.PI,.56,color);
        }

        private static int ToyColor(ToyPad pad)
        {
            return pad.Kind==ToyKind.Belt?0x966517:pad.Kind==ToyKind.Fan?0x6950b2:0xc84950;
        }

        private string ToyName(ToyPad pad)
        {
            if(pad.Kind==ToyKind.Belt) return Loc.T("Speed Belt","传送带");
            if(pad.Kind==ToyKind.Sofa) return Loc.T("Bounce Sofa","弹力沙发");
            var phase=pad.Phase(state.Tick);
            return phase==ToyPhase.Idle?Loc.T("Fan Idle","风机休息")
                :phase==ToyPhase.Warning?Loc.T("Fan Warming","马上起风")
                :Loc.T("Fan Blowing","正在吹风");
        }

        private void Itinerary(double x,double y,double w,double h,FloorMap map)
        {
            var book=fx.Tower;
            int count=Math.Max(1,book.FloorCount);
            bool compact=count>4;
            Glass(x,y,w,h,Deep,16,.95,Blue);
            Type(compact?Loc.T("9-FLOOR ROUTE","9层畅游顺序"):Loc.T("FLOOR ROUTE","换楼顺序"),x+18,y+24,19,White,0);
            Key("F",x+w-92,y+24,26,22,Blue);
            Type(Loc.T("Lift","换楼"),x+w-44,y+24,15,Blue);
            double row=(h-138)/count;
            int next=(player.Floor+1)%count;
            if(count>1) Box(x+40,y+50+row*.5,3.5,row*(count-1),0x5a858d);
            for(int i=0;i<count;i++)
            {
                bool here=i==player.Floor,seen=book.Visited(i);
                double cy=y+50+row*(i+.5);
                int number=book.Number(i);
                int left=book.Remaining(i);
                if(here) Box(x+68,cy-row*.5+2,w-80,Math.Max(18,row-4),0x1f525a,compact?7:10);
                else if(i!=count-1) Box(x+72,cy+row*.5-1,w-92,1,0x2a4c54);
                int accent=here?Gold:i==next?Blue:Paper;
                if(here || i==next)
                {
                    double pillH=compact?Math.Min(22,row-4):28;
                    Box(x+10,cy-pillH*.5,62,pillH,accent,compact?6:9);
                    Type(here?Loc.T("HERE","这里"):Loc.T("NEXT","下站"),x+41,cy,compact?12:14,Ink);
                }
                else
                {
                    Disk(x+41,cy,compact?7:9,Deep);
                    Disk(x+41,cy,compact?4.5:5.5,seen?Green:0x9eb8b7);
                }
                double label=x+88;
                int peers=0;
                foreach(int other in state.Connected)
                    if(Peer(other).Floor==i) ++peers;
                bool parked=cart.Floor==i && !cart.Riding;
                double baseline=compact?cy:cy-(peers>0 || parked?11:0);
                if(seen) Box(label-6,baseline-(compact?7:9),4,compact?14:18,DepartmentArt.For(number).Color,2);
                Type(StopName(book,i),label+3,baseline,compact?14:18,accent,0,limit:w-(compact?156:162));
                string countTxt=left==0?Loc.T("CLEAR","已清空"):Loc.T(left+" left",left+" 人");
                Type(countTxt,x+w-18,cy,compact?13:16,left==0?Green:White,1);
                if(!compact)
                {
                    double mark=label+12;
                    foreach(int other in state.Connected)
                    {
                        var p=Peer(other);
                        if(p.Floor!=i) continue;
                        Disk(mark,cy+11,9,CrewColors[other]);
                        Type((other+1).ToString(),mark,cy+11,13,Ink);
                        mark+=24;
                    }
                    if(parked) Symbol("cart",mark+4,cy+10,22,Blue);
                }
                else if(parked) Symbol("cart",x+w-84,cy,16,Blue);
            }
            double bottom=y+h;
            int driver=Reach.Owner(state,Reach.Handle);
            string car=cart.Riding?Loc.T("In Lift","换楼中"):driver<0?Loc.T("Available","可接手"):Loc.T("P"+(driver+1)+" Driving",(driver+1)+" 号在推");
            if(!cart.Riding) car=DepartmentArt.For(book.Number(cart.Floor)).Code+" · "+car;
            Symbol("cart",x+28,bottom-66,24,Blue);
            Type(Loc.T("Cart  ","推车  ")+car,x+52,bottom-66,15,Paper,0,bold:false,limit:w-64);
            for(int i=0;i<2;++i)
            {
                var pad=map.Toys[i];
                double u=x+16+i*w*.5;
                Box(u,bottom-42,w*.5-24,30,ToyColor(pad),8);
                Arrow(u+16,bottom-27,Math.Atan2(pad.Direction.X,-pad.Direction.Y),.64,White);
                Type(ToyName(pad),u+w*.25,bottom-27,14,White,limit:w*.5-60);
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
