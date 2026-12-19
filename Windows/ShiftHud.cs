using System;
using System.Drawing;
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
        private bool nearVending;
        private bool gearDrawn;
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
            if(flow!=null) Loc.Sync(flow.Client);
            state=snapshot; fx=effects; cart=board; player=viewer; slot=index;
            hints=messages; options=settings; local=flow;
            bottomPrimaryDrawn=bottomToastDrawn=vendingDrawn=gearDrawn=false;
            vendingTopY=0;
            voteNotice=local!=null && local.Room!=null?local.Room.VoteNotice:"";
            state.Holders.TryGetValue(index,out hand);
            bool busy=state.VoteRemaining>0 || state.HoldTicks>0 || player.RecoveryTicks>0 || voteNotice.Length>0;
            nearVending=fx.Showdown!=null && fx.Tower!=null && !busy && !Driving &&
                player.Position.DistanceTo(fx.Tower.Map(player.Floor).Annex.Vending)<=AnnexPlan.VendingRadius;
            double design=Math.Min(G.Width/1070.0,G.Height/720.0);
            Begin(Math.Max(design,Math.Min(1,Math.Min(G.Width/940.0,G.Height/580.0))));
            if(local!=null && local.AlbumOpen)
            {
                Collection(local);
                if(state.VoteRemaining>0) { Vote(); }
                return;
            }
            if(fx.Showdown!=null && fx.Showdown.SliceMode)
            {
                DrawSliceHud();
                return;
            }
            // Dim the office behind the map so bright props do not read like edge warnings.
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
                double y=Top+(Warning?82:0);
                string vn=Loc.TranslatePortable(voteNotice);
                double width=Width(vn,18)+48;
                Glass(Mid-width/2,y,width,42,Deep,12,.90,Green);
                Type(vn,Mid,y+21,18,Green);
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
            if(!nearVending) Prompt();
            Feedback(progress,showSeats);
            if(fx.Showdown!=null)
            {
                if(!showSeats && progress==0) StampNotice();
                ShiftTools(practice);
            }
            DrawSubtitles(false);
        }

        // Ultra-clean, diegetic minimal HUD for Vertical Slice ("Extraction Slice"):
        // Top-Left Quota ONLY, Top-Right Clock + Elevator Door pill, minimal crosshair,
        // and a soft-fading 1-line control bar. Zero shooter/vending/text clutter!
        private void DrawSliceHud()
        {
            var slice=fx.Showdown.Slice;
            var k=fx.Showdown.Kit(slot);
            double x=Left, y=Top;
            int accent=state.Passed?Green:Gold;

            // 1. Top-Left: Pure Quota Pill (NO coins, NO style rank, NO mod strip)
            Glass(x,y,176,54,Deep,14,.88,accent);
            Box(x+5,y+5,44,44,accent,11);
            Symbol("badge",x+27,y+27,30,Deep);
            Type(state.Delivered.Count.ToString(),x+64,y+21,26,accent,0);
            Type("/ "+state.Need,x+88,y+23,16,Paper,0);
            double gap=104.0/Math.Max(1,state.Need);
            for(int i=0;i<state.Need;++i)
                Box(x+58+i*gap,y+40,Math.Max(4,gap-3.5),5,i<state.Delivered.Count?accent:0x365963,2.2);

            // Minimal stamp progress bar if a coworker is currently clocking out in the lift
            StampProgress();

            // 2. Top-Right: Clean Clock + Compact Elevator Door Cycle Pill
            double rx=Right-192;
            bool low=state.Remaining<=30*Round.TicksPerSecond;
            Glass(rx,y,192,54,low?0x57181e:0x0c1a26,14,.92,low?Red:0xf59e0b);
            Symbol("clock",rx+26,y+28,26,low?Gold:0xffc24d);
            int secLeft=(state.Remaining+49)/50;
            Type(low?Loc.T("LOCKDOWN SOON!","即将锁梯!"):Loc.T("FRI · 18:00","周五 · 18:00"),rx+48,y+15,11,low?Gold:0xffcf73,0,limit:88);
            Type("-"+(secLeft/60).ToString("00")+":"+(secLeft%60).ToString("00"),rx+182,y+15,11,Paper,1,bold:false,limit:52);
            Type(Loc.CorporateClock(state.Remaining),rx+115,y+37,24,low?0xffad81:White,limit:132);

            int doorSec=Math.Max(1,(slice.DoorRemainTicks+49)/50);
            bool blink=!options.ReducedMotion && ((state.Tick/6)%2==0);
            int doorFill=slice.DoorState==0?0x0b3a32:slice.DoorState==1?(blink?0x662218:0x4a2e10):slice.DoorCalling?0x4a3b0e:0x4a161c;
            int doorCol=slice.DoorState==0?Green:slice.DoorState==1?(blink?0xff5c48:Gold):slice.DoorCalling?Gold:Red;
            string doorTxt=slice.DoorState==0?Loc.T("LIFT OPEN · ","绿梯开门 · ")+doorSec+"s":
                slice.DoorState==1?Loc.T("CLOSING · ","即将关门 · ")+doorSec+"s!":
                slice.DoorCalling?Loc.T("CALLING · ","加速叫梯 · ")+doorSec+"s":
                Loc.T("CLOSED · ","已关门 · ")+doorSec+"s";
            Glass(rx,y+62,192,32,doorFill,10,.92,doorCol);
            Disk(rx+18,y+78,5.5,doorCol);
            Type(doorTxt,rx+32,y+78,13.5,doorCol,0,limit:152);

            // 3. Center Crosshair + Boss-Stun Hitmarker + Tiny Contextual Prompt
            Aim();
            if(k.HitAt>0 && state.Tick-k.HitAt<14)
            {
                double age=(state.Tick-k.HitAt)/14.0;
                double alpha=Math.Min(1.0,(1-age)*1.4);
                for(int n=0;n<4;++n)
                {
                    At(Mid,H*.5,Math.PI*(.25+n*.5));
                    Stroke(9,0,22+age*5,0,4.8,Deep,.82*alpha);
                    Stroke(9,0,22+age*5,0,2.8,Gold,alpha);
                    Back();
                }
            }

            if(hand!=null && hand!=Reach.Handle && !player.Focus.Stamping)
            {
                string tag=Loc.T("RMB · THROW","右键 · 扔出");
                double tw=Width(tag,13)+18;
                Box(Mid-tw*.5,H*.5+32,tw,20,0x061924,7,.78);
                Type(tag,Mid,H*.5+42,13,Gold);
            }
            else if(slice.DoorState==2 && player.Position.DistanceTo(OfficeSimulation.Panel)<=2.6)
            {
                string tag=slice.DoorCalling?Loc.T("CALLING LIFT...","正在加速叫梯..."):Loc.T("HOLD [E] · CALL LIFT","按住 E · 加速叫梯");
                double tw=Width(tag,14)+24;
                Glass(Mid-tw*.5,H*.5+34,tw,28,0x3a2a0b,9,.90,Gold);
                Type(tag,Mid,H*.5+48,14,Gold);
            }
            else if(state.Passed && slice.DoorState!=2 && player.Focus.AtPanel)
            {
                string tag=Loc.T("HOLD [E] · CLOCK OUT","长按 E · 打卡下班");
                double tw=Width(tag,14)+24;
                Glass(Mid-tw*.5,H*.5+34,tw,28,0x0b4340,9,.92,Green);
                Type(tag,Mid,H*.5+48,14,Green);
                if(state.HoldTicks>0)
                    Box(Mid-tw*.5+10,H*.5+58,(tw-20)*state.HoldTicks/Round.ClockOutTicks,3.5,Green,1.5);
            }

            // Subtle Green Exit directional pip ONLY when carrying a coworker & looking away from the lift
            if(hand!=null && hand!=Reach.Handle && fx.Tower!=null)
            {
                var exitPt=fx.Tower.Map(0).Delivery.Center;
                PointF pt;
                if(!G.Camera.Project(V3.At(exitPt,1.7),G.Width,G.Height,out pt))
                {
                    double ang=PlayHints.Direction(player,exitPt);
                    int side=ang>=0?1:-1;
                    double ex=side<0?Left+42:Right-42, ey=H*.48;
                    int eCol=slice.DoorState==2?Red:slice.DoorState==1?Gold:Green;
                    Glass(ex-42,ey-17,84,34,0x0b3332,11,.88,eCol);
                    Arrow(ex+24*side,ey,ang,.74,eCol);
                    Type(Loc.T("EXIT","绿梯"),ex-12*side,ey,15,White);
                }
            }

            // 4. Compact 1-Line Translucent Bottom Key Strip (fades softly after first interaction)
            double barAlpha=(local!=null && local.Touched)?0.46:0.86;
            string keysLine=Loc.T(
                "LMB Grab  ·  RMB Throw / Paper Decoy  ·  E Call Lift / Clock Out  ·  Space Hop",
                "左键 捞人  ·  右键 扔人 / 丢纸团引怪  ·  E 叫梯 / 下班  ·  空格 跳");
            double kw=Math.Min(W-2*Left,Width(keysLine,13.5,false)+32);
            Box(Mid-kw*.5,H-Top-30,kw,28,0x071a24,10,.78*barAlpha);
            Type(keysLine,Mid,H-Top-16,13.5,Paper,bold:false,alpha:barAlpha,limit:kw-20);
        }

        private void DrawSubtitles(bool riding)
        {
            if(!options.Subtitles || local==null || local.MapOpen || local.AlbumOpen) return;
            int count=local.Subtitles.CopyActive(state.Tick,activeSubtitles);
            if(count==0) return;
            double baseY=riding
                ?H-Top-32
                :vendingDrawn?vendingTopY-18
                :bottomPrimaryDrawn && bottomToastDrawn?H-Top-126
                :bottomPrimaryDrawn || bottomToastDrawn?H-Top-86
                :H-Top-40;
            double maxWidth=riding?280:Math.Min(420,W-2*Left-430);
            if(maxWidth<180) maxWidth=Math.Min(280,W-2*Left);
            for(int i=0;i<count;++i)
            {
                var entry=activeSubtitles[count-1-i];
                double alpha=SubtitleQueue.AlphaOf(entry,state.Tick,options.ReducedMotion);
                if(alpha<=.02) continue;
                double y=baseY-i*25;
                double w=Math.Min(maxWidth,Width(entry.Text,14,false)+28);
                Box(Mid-w*.5,y-11,w,22,0x061822,8,.72*alpha);
                Disk(Mid-w*.5+10,y,2.8,entry.Accent,alpha);
                Type(entry.Text,Mid+4,y,14,entry.Accent,bold:false,alpha:alpha,limit:w-22);
            }
        }

        private void Crew()
        {
            double x=Right-108, y=H-Top-46;
            if(fx.Tower==null)
            {
                Glass(x,y-19,108,38,Deep,12,.86);
                Disk(x+21,y,12,CrewColors[slot]);
                Type((slot+1).ToString(),x+21,y,16,Ink);
                Type(slot==0?Loc.T("Host","房主"):Loc.T("Crew","队员"),x+68,y,16,White);
            }
            else TeamFloors();
            var room=local.Room;
            string news=room.DepartureNotice;
            if(room.ExitHeld || news.Length!=0)
            {
                if(news.Length==0) news=Loc.T("Bonus +"+state.ExtraTicks/50+"s","补时 +"+state.ExtraTicks/50+" 秒");
                else news=Loc.TranslatePortable(news);
                double width=Math.Max(212,Math.Min(330,Width(news,16)+28));
                double cx=Right-width/2, by=y-(fx.Tower==null?102:130);
                Glass(Right-width,by,width,68,Deep,12,.92,Gold);
                Type(news,cx,by+18,16,Gold,limit:width-18);
                string action=room.ConfirmExit?Loc.T("Hold 1s to Close","按住 1 秒解散"):Loc.T("Leave","回门外");
                double start=cx-(Width(action,15)+44)/2;
                Key("F9",start+17,by+44,34,22);
                Type(action,start+42,by+44,15,Paper,0);
                if(room.ExitHeld) Box(Right-width+12,by+60,(width-24)*room.ExitTicks/50,4,Gold,2);
            }
            else if(state.ExtraTicks>0)
            {
                double extraY=fx.Tower==null ? y-44 : H-Top-(state.Connected.Count<=2?126:156);
                Glass(x,extraY-16,108,32,Deep,10,.86);
                Type("+"+state.ExtraTicks/50+"s",x+54,extraY,15,Gold,limit:96);
            }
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
                if(fx.Tower!=null && (cx<Left+160 || cx>Right-160)) continue;
                Glass(cx-34,cy-13,68,26,Deep,9,.88);
                Tri(cx-5,cy+12,cx+5,cy+12,cx,cy+18,Deep);
                Type("P"+(other+1)+(other==0?" ★":""),cx,cy,14,CrewColors[other]);
            }
        }

        private void Plate(double x,double y,double w,double h,int fill=Ink,double r=12,double alpha=.88)
        {
            Box(x,y+2.5,w,h,0x05141c,r,.26*alpha);
            Box(x,y,w,h,fill,r,alpha);
        }

        // Clean unified Top-Left Mission Pill (Delivery + Coins) and symmetric Top-Right Timer/Mode Pill.
        private void Counter(bool practice)
        {
            double x=Left,y=Top;
            int accent=state.Passed?Green:Gold;
            bool hasCoins=fx.Showdown!=null;
            double missionW=hasCoins?258:174;
            Glass(x,y,missionW,54,Deep,14,.88,accent);
            Box(x+5,y+5,44,44,accent,11);
            Symbol("badge",x+27,y+27,30,Deep);
            Type(state.Delivered.Count.ToString(),x+64,y+21,26,accent,0);
            Type("/ "+state.Need,x+88,y+23,16,Paper,0);
            double barW=hasCoins?84:96;
            double gap=barW/state.Need;
            for(int i=0;i<state.Need;i++)
                Box(x+58+i*gap,y+40,Math.Max(4,gap-3.5),5,i<state.Delivered.Count?accent:0x365963,2.2);
            if(hasCoins)
            {
                var k=fx.Showdown.Kit(slot);
                Box(x+156,y+11,1.5,32,0x2a4f5c,1);
                Disk(x+176,y+27,8.5,Gold);
                Disk(x+176,y+27,4.5,0xc97614);
                Type(k.Coins.ToString(),x+191,y+27,21,Gold,0,limit:58);
            }
            bool explore=local!=null && local.FreeExplore;
            if(explore)
            {
                double ex=Right-196;
                int totalFloors=fx.Tower!=null?fx.Tower.FloorCount:TowerFloor.Numbers.Count;
                int visited=0;
                if(fx.Tower!=null)
                {
                    int mask=fx.Tower.VisitedMask;
                    for(;mask!=0;mask&=mask-1) ++visited;
                }
                Glass(ex,y,196,52,0x0b4342,14,.90,Green);
                Type(Loc.T("FREE ROAM","自由探索"),ex+98,y+18,15,Green,limit:182);
                Type(visited+" / "+totalFloors+" "+Loc.T("FLOORS","层"),ex+98,y+37,15,Gold,limit:182);
                return;
            }
            x=Right-192;
            bool low=state.Remaining<=30*Round.TicksPerSecond;
            int digits=low?0xffad81:White;
            Glass(x,y,192,54,low?0x57181e:0x0c1a26,14,.92,low?Red:0xf59e0b);
            if(!low)
            {
                // Sharp Fortune-500 corporate amber/crimson warning bar along the top of the punch clock.
                Box(x+12,y+1,118,2.4,0xf59e0b,1,.92);
                Box(x+132,y+1,48,2.4,0xe63939,1,.92);
            }
            Symbol("clock",x+26,y+28,26,low?Gold:0xffc24d);
            int seconds=(state.Remaining+49)/50;
            string remainStr="-"+(seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
            Type(low?Loc.T("OVERTIME LOCK!","强制加班锁定!"):Loc.T("FRI · 18:00 LOCK","周五 · 18:00 锁梯"),
                x+48,y+15,11,low?Gold:0xffcf73,0,limit:88);
            Type(remainStr,x+182,y+15,11,low?0xffb894:Paper,1,bold:false,limit:52);
            Type(Loc.CorporateClock(state.Remaining),x+115,y+37,24,digits,limit:132);
            bool inCampaign=local!=null && local.InCampaign && local.Session.Shift!=null;
            if((practice || inCampaign) && (local==null || !local.MapOpen))
            {
                double tip=Top+60+(Driving?76:0);
                if(inCampaign)
                {
                    int runTicks=local.CampaignTotalTicks;
                    int runSec=Math.Max(0,runTicks/50);
                    string runStr=(runSec/60).ToString("00")+":"+(runSec%60).ToString("00");
                    string grade=GameFlow.SpeedrunGrade(runTicks);
                    int gradeCol=grade=="S+"?Gold:grade=="S"?Green:grade=="A"?0x63f5ff:Paper;
                    Glass(Right-192,tip,192,48,0x341319,10,.92,0xe63939);
                    string tag=Loc.T("996 ESCAPE "+local.Session.Shift.CampaignStage+"/5","逃离大厂 "+local.Session.Shift.CampaignStage+"/5");
                    Type(tag,Right-96,tip+15,13.5,0xffa88f,limit:178);
                    Box(Right-182,tip+26,172,1,0x5e252e,.5,.75);
                    Type(Loc.T("RUN ","速通 ")+runStr,Right-178,tip+37,12.5,Paper,0,bold:false,limit:110);
                    Box(Right-44,tip+29,34,15,gradeCol,5);
                    Type(grade,Right-27,tip+36.5,11,Ink);
                }
                else
                {
                    Glass(Right-192,tip,192,30,Deep,10,.92,0);
                    Type(Loc.T("PRACTICE","练习模式"),Right-96,tip+15,14,Gold,limit:180);
                }
            }
        }

        private void Gear(bool practice)
        {
            if(hand!=null || hints.StampTicks>0 || hints.StampedCount>0 ||
                player.Focus.Hand==HandAction.Seat || state.VoteRemaining>0) return;
            bool rail=player.Focus.Target==Reach.Handle;
            string hint=rail?fx.GearHint(player):player.Focus.Target==null?hints.Gear:"";
            if(hint.Length==0) return;
            gearDrawn=true;
            double x=Right-192, y=Top+60+(practice?36:0);
            bool brake=fx.Gear=="K";
            Glass(x,y,192,48,Deep,11,.86,brake?Blue:Gold);
            Symbol(brake?"brake":"mat",x+23,y+24,22,brake?Blue:Gold);
            Type(brake?Loc.T("Quick Brake","快刹配件"):Loc.T("Grip Mat","防滑垫"),x+42,y+16,15,brake?Blue:Gold,0,limit:134);
            Type(brake?Loc.T("Shorter stop","刹车距离更短"):Loc.T("Safer turns","转弯更稳"),x+42,y+34,13,Paper,0,bold:false,limit:134);
        }

        private void Aim()
        {
            double x=Mid,y=H*.5;
            bool marked=hints.HighlightTarget!=null || player.Focus.Hand==HandAction.Seat;
            int accent=player.Focus.Hand==HandAction.Seat?Green:Gold;
            double bloom=0;
            if(!options.ReducedMotion && fx.Showdown!=null && slot>=0 && slot<fx.Showdown.Count)
            {
                var k=fx.Showdown.Kit(slot);
                int age=k.FiredAt>0?state.Tick-k.FiredAt:99;
                if(age>=0 && age<8) bloom=(1-age/8.0)*(k.Weapon==Weapon.Cannon?9.5:k.Weapon==Weapon.Shredder?6.5:4.2);
            }
            double radius=(marked?11:5.5)+bloom;
            if(marked)
            {
                for(int i=0;i<4;i++)
                {
                    double a=Math.PI*(.1+.5*i);
                    Arc(x,y,radius,5.5,a,.91,Deep,.78);
                    Arc(x,y,radius,2.8,a,.91,accent);
                }
            }
            else
            {
                Arc(x,y,radius,3.4,0,Math.PI*2,Deep,.68);
                Arc(x,y,radius,1.7,0,Math.PI*2,White,.96);
            }
            Disk(x,y,marked?3.6:2.4,Deep,.75);
            Disk(x,y,marked?2.5:1.5,marked?accent:White);
        }

        // Only show a compact crosshair badge when holding a coworker (keeps center viewport clean while walking/shooting).
        private void RightClickBadge()
        {
            if(fx.Tower==null || Driving || hand==null || player.Focus.Stamping) return;
            bool railStart=false;
            if(fx.Showdown!=null)
            {
                var room=fx.Showdown.Floor(player.Floor);
                var rail=fx.Tower.Map(player.Floor).Annex.Rail;
                railStart=room.Approved && rail!=null && player.Position.DistanceTo(rail.Start)<=CameraRail.Boarding;
            }
            string text=railStart?Loc.T("RMB · Chair Only","右键 · 只送椅子"):Loc.T("RMB · Slide","右键 · 滑椅");
            double w=Width(text,13)+18;
            double y=H*.5+34;
            Box(Mid-w*.5,y-10,w,20,0x061924,7,.76);
            Type(text,Mid,y,13,Gold);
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
                Glass(x-42,y-18,84,36,0x0b413f,12,.88);
                Arrow(x+24*side,y,angle,.78,Green);
                Type(Loc.T("EXIT","电梯"),x-12*side,y,16,White);
            }
            if(!LocalCart || Warning || state.VoteRemaining>0 || Driving || state.Delivered.Count>0 ||
                (local!=null && local.Touched && hand==null) || state.Seats[0]!=null ||
                state.Seats[1]!=null || state.Tick>450) return;
            if(G.Camera.Project(V3.At(cart.Position,.76),G.Width,G.Height,out pt)) return;
            double bearing=PlayHints.Direction(player,cart.Position);
            int dir=bearing>0?1:-1;
            double cx=dir>0?Right-35:Left+35,cy=H*.631;
            Glass(cx-35,cy-17,70,34,Deep,12,.84);
            Symbol("cart",cx-dir*11,cy-1,24,Gold);
            Arrow(cx+dir*16,cy,bearing,.68,Paper);
        }

        private int StampProgress()
        {
            int rows=0;
            bool hasMods=fx.Showdown!=null && fx.Showdown.Kit(slot).Mods!=ComboMod.None;
            double baseY=Top+(hasMods?88:70);
            foreach(var pair in state.Progress)
            {
                if(fx.Tower!=null && fx.Tower.FloorOf(pair.Key)!=player.Floor) continue;
                if(pair.Value<=0 || pair.Value>=Round.DeliveryTicks) continue;
                double x=Left,y=baseY+rows*44;
                Glass(x,y,192,40,0x0b4340,10,.92,Green);
                Type(Loc.Coworker(pair.Key),x+11,y+14,15,White,0,limit:92);
                Type(Loc.T("STAMPING","盖章中"),x+180,y+14,13,Green,1);
                Box(x+11,y+29,170,5,0x2e6a6a,2);
                Box(x+11,y+29,170.0*pair.Value/Round.DeliveryTicks,5,Green,2);
                ++rows;
            }
            return rows;
        }

        private void Seats(int offset)
        {
            if(offset>2) return;
            bool hasMods=fx.Showdown!=null && fx.Showdown.Kit(slot).Mods!=ComboMod.None;
            double x=Left,y=Top+(hasMods?84:60)+offset*42;
            var pulse=fx.Latest(Cue.Load,player.Floor);
            int since=state.Tick-(local==null?pulse.Tick:local.SeatTick);
            double t=since>=0 && since<13 && pulse.Flags!=Cue.None && !options.ReducedMotion?
                4*Math.Sin(since*Math.PI/13):0;
            for(int i=0;i<2;++i)
            {
                string id=state.Seats[i];
                bool board=player.Focus.Hand==HandAction.Seat && player.Focus.Seat==i;
                int accent=board?Green:id==null?0x9ab8b5:Gold;
                double cy=y-(id!=null?t:0);
                Glass(x+i*98,cy,92,34,board?0x0c4c43:Deep,10,.88);
                Symbol("seat",x+i*98+16,cy+17,17,accent);
                Type(id==null?(board?Loc.T("Load","装车"):Loc.T("Empty","空座")):Loc.Coworker(id),
                    x+i*98+58,cy+17,14,accent,limit:58);
            }
            if(offset==0 && !Warning && !Driving && hints.StampedCount==0 && state.Seats[0]!=null &&
                state.Tick-pulse.Tick<36 && pulse.Flags!=Cue.None)
            {
                Glass(x,y+40,190,28,Deep,9,.86);
                Type(Loc.T("2x Pair Bonus +30","同车双人 +30"),x+95,y+54,14,Gold,limit:178);
            }
        }

        private void Vote()
        {
            double y=Top+24+(Warning?78:0);
            Glass(Mid-178,y-24,356,50,Deep,13,.92,Gold);
            Type(Loc.T("CLOCKING OUT  ","准备收工  ")+((state.VoteRemaining+49)/50)+"s",
                Mid+(slot==0?0:-66),y-2,19,Gold);
            if(slot!=0)
            {
                Key("Q",Mid+40,y-2,30,24);
                Type(Loc.T("Keep Going","继续"),Mid+104,y-2,16,White);
            }
            Box(Mid-162,y+16,324,4,0x366363,2);
            Box(Mid-162,y+16,324.0*state.VoteRemaining/Round.VoteTicks,4,Gold,2);
        }

        private void Hazard()
        {
            if(fx.IncidentFloor!=player.Floor)
            {
                Glass(Mid-124,Top,248,38,Deep,12,.90,Gold);
                Type(Loc.T("Incident on another floor","其他楼层有突发状况"),Mid,Top+19,16,Gold,limit:230);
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
                title=Loc.Coworker(fx.Incident.Target)+Loc.T("'s Phone Ringing!"," 的手机响了");
                detail=near?Loc.T("Press [E] to Mute","按 E 静音"):Loc.T("Get close & press [E]","靠近按 E 静音");
                symbol="phone";
            }
            else if(train)
            {
                title=warning?Loc.T("Chair Train Incoming!","转椅列队出发"):Loc.T("Chair Train!","转椅列队");
                detail=warning?Loc.T("Watch the lane","留意虚线"):near?Loc.T("[E] Stop Chairs","按 E 叫停"):Loc.T("Stop lead chair [E]","头椅按 E 叫停");
                symbol="train";
            }
            else
            {
                title=warning?Loc.T("Floor Waxing Soon","右横道要打蜡"):Loc.T("Slippery Wax!","地面打滑");
                detail=Loc.T("Brake early or go south","提前刹车或绕南侧");
                symbol="wax";
            }
            double w=Math.Min(390,W*.88-430);
            double x=Mid-w/2,y=Top;
            Glass(x,y,w,68,Deep,14,.92,accent);
            Box(x+6,y+6,54,56,call?0x9f3730:0x734b29,11);
            Symbol(symbol,x+33,y+34,30,White);
            Arrow(x+76,y+21,fx.DirectionFrom(player),.70,accent);
            Type(title,x+94,y+20,18,accent,0,limit:w-164);
            Type(detail,x+72,y+44,15,Paper,0,bold:false,limit:w-84);
            int tenth=(fx.RemainingTicks+4)/5;
            Type((tenth/10)+"."+(tenth%10)+"s",x+w-14,y+20,16,White,1);
            Box(x+72,y+58,w-86,4,0x3c5861,2);
            Box(x+72,y+58,(w-86)*(1-fx.Progress),4,accent,2);
        }
    }
}
