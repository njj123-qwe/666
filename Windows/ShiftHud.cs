using System;
using System.Drawing;
using System.Globalization;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud : SignPainter
    {
        private Snapshot state;
        private OfficeEffects fx;
        private CartBody cart;
        private PlayerBody player;
        private PlaySettings options;
        private PlayHints hints;
        private GameFlow local;
        private string hand;
        private int slot;
        private bool bottomPrimaryDrawn;
        private bool bottomToastDrawn;
        private bool vendingDrawn;
        private double vendingTopY;
        private readonly SubtitleEntry[] activeSubtitles=new SubtitleEntry[SubtitleQueue.MaxLines];
        private bool Driving {get{return hand==Reach.Handle;}}
        private bool LocalCart {get{return cart.Floor==player.Floor && !cart.Riding;}}
        private bool Warning {get{return fx.RemainingTicks>0;}}
        private string voteNotice="";
        private double Left {get{return Math.Round(W*.05);}}
        private double Right {get{return W-Left;}}
        private double Top {get{return Math.Round(H*.05);}}
        private double Mid {get{return W/2;}}

        internal ShiftHud(Canvas3D g):base(g) {}

        internal void Paint(Snapshot snapshot,OfficeEffects effects,CartBody board,PlayerBody viewer,int index,
            PlaySettings settings,PlayHints messages,bool practice,GameFlow flow=null,
            PlayerBody[] people=null,PassengerBody[] riders=null)
        {
            state=snapshot; fx=effects; cart=board; player=viewer; slot=index;
            hints=messages; options=settings; local=flow;
            bottomPrimaryDrawn=bottomToastDrawn=vendingDrawn=false;
            vendingTopY=0;
            voteNotice=local!=null && local.Room!=null?local.Room.VoteNotice:"";
            state.Holders.TryGetValue(index,out hand);
            double design=Math.Min(G.Width/1070.0,G.Height/720.0);
            Begin(Math.Max(design,Math.Min(1,Math.Min(G.Width/940.0,G.Height/580.0))));
            if(local!=null && local.AlbumOpen)
            {
                Collection(local);
                if(state.VoteRemaining>0) { Vote(); }
                return;
            }
            // Dim the office behind the map. A bright tie on the edge of
            // the screen must not read like the driver's amber slip warning.
            if(local!=null && local.MapOpen && fx.Showdown!=null)
            {
                double edge=W*.055;
                for(int i=0;i<6;++i)
                {
                    Box(0,0,edge+i*9,H,Deep,0,.078);
                    Box(W-edge-i*9,0,edge+i*9,H,Deep,0,.078);
                    Box(0,H*.875-i*9,W,H*.125+i*9,Deep,0,.078);
                }
            }
            Counter(practice);
            if(player.RideTicks>0)
            {
                if(state.VoteRemaining>0) Vote();
                DrawSubtitles(true);
                return;
            }
            if(fx.Tower!=null)
            {
                peersInView=people;
                ridersInView=riders;
                if(local!=null && local.MapOpen)
                {
                    if(Warning) Hazard();
                    if(state.VoteRemaining>0) Vote();
                    else if(!Warning) FightBanner();
                    Aim();
                    Tour();
                    return;
                }
            }
            if(local!=null && local.Room!=null) Crew();
            Gear(practice);
            if(Warning) Hazard();
            if(state.VoteRemaining>0) Vote();
            else if(voteNotice.Length>0 && player.RecoveryTicks==0)
            {
                double y=Top+(Warning?87:0);
                double width=Width(voteNotice,20)+56;
                Plate(Mid-width/2,y,width,49,Deep);
                Type(voteNotice,Mid,y+24,20,Green);
            }
            Aim();
            RightClickBadge();
            if(fx.Tower==null) Navigation();
            else TowerNavigation();
            int progress=StampProgress();
            var load=fx.Latest(Cue.Load,player.Floor);
            bool seated=state.Seats[0]!=null || state.Seats[1]!=null;
            bool showSeats=LocalCart && progress<=2 && (Driving || player.Focus.Hand==HandAction.Seat ||
                player.Focus.Target==Reach.Handle || player.Focus.Hand==HandAction.Take ||
                seated && load.Flags!=Cue.None && state.Tick-load.Tick<45);
            if(showSeats) Seats(progress);
            Prompt();
            Feedback(progress,showSeats);
            if(fx.Showdown!=null)
            {
                if(!showSeats && progress==0) StampNotice();
                ShiftTools();
            }
            DrawSubtitles(false);
        }

        private void DrawSubtitles(bool riding)
        {
            if(!options.Subtitles || local==null || local.MapOpen || local.AlbumOpen) return;
            int count=local.Subtitles.CopyActive(state.Tick,activeSubtitles);
            if(count==0) return;
            double baseY=riding
                ?H-Top-34
                :vendingDrawn?vendingTopY-22
                :bottomPrimaryDrawn && bottomToastDrawn?H-Top-144
                :bottomPrimaryDrawn || bottomToastDrawn?H-Top-96
                :H-Top-46;
            double maxWidth=riding?260:Math.Min(420,W-2*Left-420);
            if(maxWidth<160) maxWidth=Math.Min(260,W-2*Left);
            for(int i=0;i<count;++i)
            {
                var entry=activeSubtitles[count-1-i];
                double alpha=SubtitleQueue.AlphaOf(entry,state.Tick,options.ReducedMotion);
                if(alpha<=.02) continue;
                double y=baseY-i*30;
                double w=Math.Min(maxWidth,Width(entry.Text,15)+34);
                Plate(Mid-w*.5,y-13,w,26,Deep,9,.84*alpha);
                Disk(Mid-w*.5+12,y,3.2,entry.Accent,alpha);
                Type(entry.Text,Mid+4,y,15,entry.Accent,alpha:alpha,limit:w-26);
            }
        }

        private void Crew()
        {
            double x=Right-108, y=H-Top-49;
            if(fx.Tower==null)
            {
                Plate(x,y-20,108,40,Deep,13,.92);
                Disk(x+22,y,14,CrewColors[slot]);
                Type((slot+1).ToString(),x+22,y-1,18,Ink);
                Type(slot==0?"房主":"队员",x+69,y-1,19,White);
            }
            else TeamFloors();
            var room=local.Room;
            string news=room.DepartureNotice;
            if(room.ExitHeld || news.Length!=0)
            {
                if(news.Length==0) news="补时 +"+state.ExtraTicks/50+" 秒";
                double width=Math.Max(212,Math.Min(333,Width(news,18)+30));
                double cx=Right-width/2, by=y-(fx.Tower==null?105:124);
                Plate(Right-width,by,width,76,Deep,13,.95);
                Type(news,cx,by+19,18,Gold,limit:width-18);
                string action=room.ConfirmExit?"按住 1 秒解散房间":"回门外";
                double start=cx-(Width(action,17)+45)/2;
                Key("F9",start+17,by+49,34,24);
                Type(action,start+45,by+49,17,Paper,0);
                if(room.ExitHeld) Box(Right-width+12,by+66,(width-24)*room.ExitTicks/50,5,Gold,2);
            }
            else if(state.ExtraTicks>0)
            {
                double extraY=y-(fx.Tower==null?46:68);
                Plate(x,extraY-18,108,36,Deep,13);
                Type("补时 +"+state.ExtraTicks/50+" 秒",x+54,extraY,16,Gold,limit:100);
            }
            // Use the interpolated teammate pose, with the same proximity
            // cutoff as the costumes. Never place markers over menu or HUD.
            var peers=local.Room.View.People;
            var map=fx.Tower==null ? OfficeLayout.Classic : fx.Tower.Map(player.Floor);
            foreach(int other in state.Connected)
            {
                if(other==slot || peers[other].Floor!=player.Floor || peers[other].RideTicks>0) continue;
                var at=peers[other].Position;
                if(player.Position.DistanceTo(at)<OfficeCast.TeammateClearance || !map.Visible(player.Position,at)) continue;
                PointF p;
                if(!G.Camera.Project(V3.At(at,1.81),G.Width,G.Height,out p)) continue;
                double cx=p.X/Scale, cy=p.Y/Scale-18;
                bool busy=Warning || state.VoteRemaining>0 || state.HoldTicks>0 || player.RecoveryTicks>0 || voteNotice.Length>0;
                if(cx<Left+35 || cx>Right-35 || cy<Top+(busy?114:56) || cy>H-Top-115) continue;
                if(Warning && busy && cy<Top+182 || cx>Right-365 && cy>H-Top-182) continue;
                if(Math.Abs(cx-Mid)<48 && Math.Abs(cy-H*.5)<46) continue;
                if(cx<Left+245 && cy<Top+218 || cx>Right-248 && cy<Top+176) continue;
                if(fx.Tower!=null && (cx<Left+174 || cx>Right-174)) continue;
                Plate(cx-35,cy-15,70,30,Deep,11,.93);
                Tri(cx-6,cy+14,cx+6,cy+14,cx,cy+21,Deep);
                Type((other+1)+(other==0?" 房主":" 队友"),cx,cy-1,16,CrewColors[other]);
            }
        }

        private void Plate(double x,double y,double w,double h,int fill=Ink,double r=13,double alpha=.94)
        {
            Box(x+1,y+4,w,h,Deep,r,.28*alpha);
            Box(x,y,w,h,fill,r,alpha);
        }

        private void Counter(bool practice)
        {
            double x=Left,y=Top;
            int accent=state.Passed?Green:Gold;
            Plate(x,y,191,62,Deep,17);
            Box(x+5,y+5,51,52,accent,13);
            Symbol("badge",x+30,y+31,34,Deep);
            Type("送达",x+86,y+28,20,Paper);
            Type(state.Delivered.Count.ToString(),x+129,y+27,33,accent);
            Type("/ "+state.Need,x+161,y+30,22,White);
            double gap=117.0/state.Need;
            for(int i=0;i<state.Need;i++)
                Box(x+64+i*gap,y+47,gap-4,5,i<state.Delivered.Count?accent:0x507176,2.4);
            bool explore=local!=null && local.FreeExplore;
            if(explore)
            {
                double ex=Right-214;
                int totalFloors=fx.Tower!=null?fx.Tower.FloorCount:TowerFloor.Numbers.Count;
                int visited=0;
                if(fx.Tower!=null)
                {
                    int mask=fx.Tower.VisitedMask;
                    for(;mask!=0;mask&=mask-1) ++visited;
                }
                Plate(ex,y,214,58,0x0b4c49,17);
                Type("自由探索 · "+totalFloors+"层全开",ex+107,y+20,17,Green,limit:198);
                Type("已探访  "+visited+" / "+totalFloors+" 层",ex+107,y+42,16,Gold,limit:198);
                return;
            }
            x=Right-164;
            bool low=state.Remaining<=30*Round.TicksPerSecond;
            int digits=low?0xffad81:White;
            Plate(x,y,164,58,low?0x682b2a:Deep,17);
            Symbol("clock",x+31,y+29,31,low?Gold:Green);
            int seconds=(state.Remaining+49)/50;
            Type((seconds/60).ToString("00")+":"+(seconds%60).ToString("00"),x+103,y+28,33,digits,limit:108);
            if(practice && (local==null || !local.MapOpen))
            {
                double tip=Top+70+(Driving?87:0);
                Plate(Right-164,tip,164,36);
                Type("练习 · 不计纪录",Right-82,tip+17,17,Gold);
            }
        }

        private void Gear(bool practice)
        {
            if(hand!=null || hints.StampTicks>0 || hints.StampedCount>0 ||
                player.Focus.Hand==HandAction.Seat || state.VoteRemaining>0) return;
            bool rail=player.Focus.Target==Reach.Handle;
            string hint=rail?fx.GearHint(player):player.Focus.Target==null?hints.Gear:"";
            if(hint.Length==0) return;
            int divider=hint.IndexOf('·');
            if(divider<0) return;
            double x=Right-201, y=Top+70+(practice?43:0);
            bool brake=fx.Gear=="K";
            Plate(x,y,201,60,Deep,12,.91);
            Symbol(brake?"brake":"mat",x+27,y+20,26,brake?Blue:Gold);
            Type(hint.Substring(0,divider).Trim(),x+46,y+18,18,brake?Blue:Gold,0);
            Type(hint.Substring(divider+1).Trim(),x+101,y+42,16,Paper,limit:184);
        }

        private void Aim()
        {
            double x=Mid,y=H*.5;
            bool marked=hints.HighlightTarget!=null || player.Focus.Hand==HandAction.Seat;
            int accent=player.Focus.Hand==HandAction.Seat?Green:Gold;
            double radius=marked?11:6;
            if(marked)
            {
                for(int i=0;i<4;i++)
                {
                    double a=Math.PI*(.1+.5*i);
                    Arc(x,y,radius,6,a,.91,Deep,.82);
                    Arc(x,y,radius,3,a,.91,accent);
                }
            }
            else
            {
                Arc(x,y,radius,3.8,0,Math.PI*2,Deep,.74);
                Arc(x,y,radius,1.8,0,Math.PI*2,White,.98);
            }
            Disk(x,y,marked?4:2.6,Deep,.8);
            Disk(x,y,marked?2.7:1.55,marked?accent:White);
        }

        private void RightClickBadge()
        {
            if(fx.Tower==null || Driving) return;
            string text=null;
            int accent=Paper;
            if(hand!=null)
            {
                if(player.Focus.Stamping) return;
                bool railStart=false;
                if(fx.Showdown!=null)
                {
                    var room=fx.Showdown.Floor(player.Floor);
                    var rail=fx.Tower.Map(player.Floor).Annex.Rail;
                    railStart=room.Approved && rail!=null && player.Position.DistanceTo(rail.Start)<=CameraRail.Boarding;
                }
                text=railStart?"右键 · 只送椅子":"右键 · 滑椅";
                accent=Gold;
            }
            else if(fx.Showdown!=null && fx.Showdown.Kit(slot).RailAt==0)
            {
                text="右键 · 攻击";
                accent=Paper;
            }
            if(text==null) return;
            double w=Width(text,14)+18;
            double y=H*.5+38;
            Plate(Mid-w*.5,y-11,w,22,Deep,8,.76);
            Type(text,Mid,y,14,accent);
        }

        private void Navigation()
        {
            PointF pt;
            double distance=player.Position.DistanceTo(OfficeSimulation.Panel);
            bool seesLift=G.Camera.Project(V3.At(OfficeSimulation.Panel,1.71),G.Width,G.Height,out pt);
            if(!seesLift && distance>1.3)
            {
                double angle=PlayHints.Direction(player,OfficeSimulation.Panel);
                int side=angle>=0?1:-1;
                double x=side<0?Left+42:Right-42,y=H*.465;
                Plate(x-42,y-20,84,40,0x0b413f,14);
                Arrow(x+24*side,y,angle,.82,Green);
                Type("电梯",x-12*side,y,18,White);
            }
            if(!LocalCart || Warning || state.VoteRemaining>0 || Driving || state.Delivered.Count>0 ||
                (local!=null && local.Touched && hand==null) || state.Seats[0]!=null ||
                state.Seats[1]!=null || state.Tick>450) return;
            if(G.Camera.Project(V3.At(cart.Position,.76),G.Width,G.Height,out pt)) return;
            double bearing=PlayHints.Direction(player,cart.Position);
            int dir=bearing>0?1:-1;
            double cx=dir>0?Right-35:Left+35,cy=H*.631;
            Plate(cx-35,cy-19,70,38,Deep,17,.86);
            Symbol("cart",cx-dir*11,cy-1,28,Gold);
            Arrow(cx+dir*16,cy,bearing,.71,Paper);
        }

        private int StampProgress()
        {
            int rows=0;
            foreach(var pair in state.Progress)
            {
                if(fx.Tower!=null && fx.Tower.FloorOf(pair.Key)!=player.Floor) continue;
                if(pair.Value<=0 || pair.Value>=Round.DeliveryTicks) continue;
                double x=Left,y=Top+72+rows*47;
                Plate(x,y,195,43,0x0c4744,11);
                Type(PlayHints.NameOf(pair.Key),x+12,y+16,17,White,0);
                Type("停稳盖章",x+181,y+16,16,Green,1);
                Box(x+12,y+31,171,5,0x377776,2);
                Box(x+12,y+31,171.0*pair.Value/Round.DeliveryTicks,5,Green,2);
                ++rows;
            }
            return rows;
        }

        private void Seats(int offset)
        {
            if(offset>2) return;
            double x=Left,y=Top+73+offset*47;
            var pulse=fx.Latest(Cue.Load,player.Floor);
            int since=state.Tick-(local==null?pulse.Tick:local.SeatTick);
            double t=since>=0 && since<13 && pulse.Flags!=Cue.None && !options.ReducedMotion?
                4*Math.Sin(since*Math.PI/13):0;
            for(int i=0;i<2;++i)
            {
                string id=state.Seats[i];
                bool board=player.Focus.Hand==HandAction.Seat && player.Focus.Seat==i;
                int accent=board?Green:id==null?0xacc7c2:Gold;
                double cy=y-(id!=null?t:0);
                Plate(x+i*98,cy,93,37,board?0x0c5046:Ink,11,.91);
                Symbol("seat",x+i*98+18,cy+18,19,accent);
                Type(id==null?(board?"装车":"空座"):PlayHints.NameOf(id),x+i*98+59,cy+18,17,
                    accent,limit:58);
            }
            if(offset==0 && !Warning && !Driving && hints.StampedCount==0 && state.Seats[0]!=null &&
                state.Tick-pulse.Tick<36 && pulse.Flags!=Cue.None)
            {
                Plate(x,y+44,203,32,Deep,10,.89);
                Type("同车两人同时送达  +30",x+101,y+60,16,Gold,limit:192);
            }
        }

        private void Vote()
        {
            double y=Top+28+(Warning?87:0);
            Plate(Mid-185,y-28,370,56,Deep);
            Type("准备收工  "+((state.VoteRemaining+49)/50)+" 秒",Mid+(slot==0?0:-73),y,22,Gold);
            if(slot!=0)
            {
                Key("Q",Mid+37,y,34,29);
                Type("继续送人",Mid+108,y,20,White);
            }
            Box(Mid-168,y+20,336,4,0x366363,2);
            Box(Mid-168,y+20,336.0*state.VoteRemaining/Round.VoteTicks,4,Gold,2);
        }

        private void Hazard()
        {
            if(fx.IncidentFloor!=player.Floor)
            {
                Plate(Mid-126,Top,252,44,Deep);
                Type(fx.MessageFor(player),Mid,Top+22,19,Gold,limit:232);
                return;
            }
            string hazard=fx.Incident.Hazard;
            bool warning=fx.Incident.Phase==IncidentPhase.Warning;
            bool near=player.Focus.UseTarget!=null;
            bool call=hazard=="M", train=hazard=="T";
            int accent=call?0xff8e72:Gold;
            string title,detail,symbol;
            if(call)
            {
                title=PlayHints.NameOf(fx.Incident.Target)+"的手机响了";
                detail=(options.Subtitles?"“在吗？”  ":"")+(near?"按 E 静音":"靠近按 E 静音");
                symbol="phone";
            }
            else if(train)
            {
                title=warning?"椅子要出发了":"椅子下班";
                detail=warning?"留意虚线 · 等它们先过":near?"按 E 停下椅子":"靠近头椅按 E 叫停";
                symbol="train";
            }
            else
            {
                title=warning?"右横道要打蜡":"右横道打滑";
                detail=warning?"可绕南侧 · 徒手不滑":"提前刹车或绕南侧";
                symbol="wax";
            }
            double w=Math.Min(425,W*.90-422);
            double x=Mid-w/2,y=Top;
            Plate(x,y,w,78,Deep,17,.96);
            Box(x+6,y+6,63,66,call?0xad3f36:0x78502d,13);
            Symbol(symbol,x+36,y+36,36,White);
            Arrow(x+85,y+23,fx.DirectionFrom(player),.78,accent);
            Type(title,x+104,y+22,21,accent,0,limit:w-184);
            Type(detail,x+80,y+51,18,White,0,limit:w-92);
            int tenth=(fx.RemainingTicks+4)/5;
            Type((tenth/10)+"."+(tenth%10)+" 秒",x+w-15,y+22,18,Paper,1);
            Box(x+81,y+66,w-99,4,0x4d636a,2);
            Box(x+81,y+66,(w-99)*(1-fx.Progress),4,accent,2);
        }
    }
}
