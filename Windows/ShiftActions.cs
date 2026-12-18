using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private void Prompt()
        {
            var f=player.Focus;
            bool tap=options.TapMode;
            string name=Loc.Coworker(f.Target);
            double y=H-Top-49;
            bool holding=state.HoldTicks>0;
            bool tower=fx.Tower!=null;
            if(Driving) Road();
            if(state.VoteRemaining>0) return;
            if(tower && (f.UseTarget!=null || LocalCart && fx.SlipSide!=0)) return;
            if(player.RecoveryTicks>0)
            {
                Charge("R",Loc.T("FLIPPING","扶正中"),player.RecoveryTicks/(double)CartRecovery.ChargeTicks,Gold);
                return;
            }
            if(tower && (f.Stamping || f.AtLift || !string.IsNullOrEmpty(player.LiftReason)))
            {
                if(!f.Stamping || hints.StampTicks==0)
                    Hint(Loc.TranslatePortable(hints.Prompt),y,f.Stamping?Green:!string.IsNullOrEmpty(player.LiftReason)?Gold:Blue);
                return;
            }
            if(state.Passed && f.AtPanel && slot==0 && f.UseTarget==null)
            {
                if(holding) Charge("E",Loc.T("CLOCKING OUT","收工中"),state.HoldTicks/(double)Round.ClockOutTicks,Green);
                else if(state.CooldownRemaining>0)
                {
                    if(voteNotice.Length==0) Hint(Loc.T("Clock-out ready soon","稍后可收工 · 还能再送一趟"),y);
                }
                else if(state.MustRelease) Hint(Loc.T("Release [E], then hold to Clock Out","先松开 E，再长按收工"),y);
                else
                {
                    if(tower || !Driving || !Warning)
                        Hint(Loc.T("Hold [E] to Clock Out · "+(state.Total-state.Delivered.Count)+" left",
                            "长按 E 收工 · 还剩 "+(state.Total-state.Delivered.Count)+" 人"),
                            Driving && !tower?Top+112:y,Green);
                }
                return;
            }
            int driver=hand==null && state.Connected.Count>1?Reach.Owner(state,Reach.Handle):-1;
            var floor=fx.Tower==null?OfficeLayout.Classic:fx.Tower.Map(player.Floor);
            bool nearDriver=LocalCart && driver>=0 && Reach.Near(player.Position,cart.Handle,floor) &&
                Math.Abs(PlayHints.Direction(player,cart.Handle))<.8;
            if(tower && !Driving && fx.Showdown!=null && LeavePrompt(y,nearDriver)) return;
            if(tower && hints.SlideHelp)
            {
                Hint(Loc.TranslatePortable(hints.Prompt),y,Gold);
                return;
            }
            if(state.Passed && !f.AtPanel && slot==0 && !Warning && hand==null && hints.HighlightTarget==null)
            {
                if(voteNotice.Length==0)
                    Hint(Loc.T("Quota met! Hold [E] at Exit Lift or grab more","已达标 · 去绿梯长按 E 收工，或继续接人"),y,Green);
                return;
            }
            if(Driving) return;
            string action="";
            int color=Paper;
            bool mouse=false;
            bool retry=local!=null && local.RetryGrip;
            if(tower && (f.Hand==HandAction.Seat || f.Hand==HandAction.Release))
            {
                action=f.Hand==HandAction.Seat
                    ?Loc.T((tap?"Click LMB":"Release")+" to Load Cart",(tap?"再点左键":"松手")+"装车")
                    :Loc.T("Release to Drop · RMB to Slide",(tap?"再点放下":"松手放下")+" · 右键滑送");
                color=f.Hand==HandAction.Seat?Green:Paper;
            }
            else if(f.Hand==HandAction.Seat)
            {
                action=Loc.T((tap?"Click LMB":"Release")+" to Load "+name,(tap?"再点左键":"松手")+"装车 · "+name);
                color=Green; mouse=true;
            }
            else if(f.Hand==HandAction.Release)
            {
                action=LocalCart && state.Seats[0]!=null && state.Seats[1]!=null
                    ?Loc.T("Cart full — head to Exit","车已满 · 直接送往电梯")
                    :Loc.T("Bring "+name+" to Exit or Cart",name+" · 拖往电梯或装车");
                if(player.Position.DistanceTo(OfficeSimulation.Panel)<3.1)
                    action=Loc.T("Hold 1s to deliver · "+(tap?"Click LMB to drop":"Release to drop"),
                        "绿区停稳 1 秒即送达 · "+(tap?"再点左键放下":"松手放下"));
                mouse=true;
            }
            else if(nearDriver && f.UseTarget==null && !f.Stamping &&
                (f.Target==null || f.Seat>=0 && !state.CanUnload))
            {
                action=Loc.T("P"+(driver+1)+" driving · "+(f.Seat>=0?"wait for stop":"wait to swap"),
                    (driver+1)+" 号握着车把 · "+(f.Seat>=0?"等车停稳再接人":"等对方放开再接车"));
            }
            else if(retry && hints.StampedCount==0)
            {
                action=hints.HighlightTarget==null
                    ?Loc.T("Release & aim closer to Grab","先松开，靠近瞄准再按住左键")
                    :Loc.T("Release & hold LMB · "+name,"松开再按住左键 · "+name);
                mouse=true;color=Gold;
            }
            else if(LocalCart && local!=null && state.Tick-local.SeatTick<68 && hand==null && driver<0 &&
                (state.Seats[0]!=null || state.Seats[1]!=null) &&
                (f.Hand==HandAction.Take || f.Target==null))
            {
                action=Loc.T("Loaded! Aim at Cart handle to drive","已上车 · 瞄准车把推车");
                color=Green;
            }
            else if(hints.HighlightTarget!=null)
            {
                string verb=f.Target==Reach.Handle?Loc.T("Drive Cart","推车"):
                    (f.Hand==HandAction.Take?Loc.T("Unload ","接下 "):Loc.T("Grab ","拖 "))+name;
                action=Loc.T((tap?"Click LMB · ":"Hold LMB · ")+verb,(tap?"点左键":"按住左键")+verb);
                if(nearDriver && f.Hand==HandAction.Take) action=Loc.T("P"+(driver+1)+" driving · ",""+(driver+1)+" 号握着车把 · ")+action;
                mouse=true;color=Gold;
            }
            else if(hints.StampTicks==0 && f.UseTarget==null && (!LocalCart || fx.SlipSide==0))
            {
                string raw=hints.Prompt;
                bool bossDuel=local!=null && local.InCampaign && fx.Showdown!=null &&
                    player.Floor>=0 && player.Floor<fx.Showdown.FloorCount &&
                    fx.Showdown.Floor(player.Floor).Boss.Alive &&
                    (fx.Showdown.Floor(player.Floor).Boss.Position.DistanceTo(player.Position)<10.5 ||
                     (local.Career!=null && local.Career.CampaignClearedMask!=0));
                if(IsBeginnerGrabHint(raw) && ((local!=null && local.GrabbedCoworkerInSession && !local.Rehearsal) || bossDuel))
                    action="";
                else if(IsBeginnerGrabHint(raw))
                {
                    action=Loc.T("Aim at coworker & hold LMB to Grab","靠近同事 · 瞄准按住左键拖走");
                    mouse=true;
                }
                else if(!string.IsNullOrEmpty(raw))
                {
                    action=Loc.TranslatePortable(raw);
                    if(tower) mouse=raw.Contains("左键");
                }
            }
            if(action.Length==0) return;
            double alpha=1;
            if(!tower && local!=null && !options.ReducedMotion && state.Tick>7 && !retry && !Warning)
                alpha=.67+.33*Math.Min(1,Math.Max(0,state.Tick-local.PromptTick)/6.0);
            Hint(action,y,color,mouse,alpha);
        }

        private static bool IsBeginnerGrabHint(string text)
        {
            if(string.IsNullOrEmpty(text)) return false;
            return text.StartsWith("靠近同事 · 瞄准后",StringComparison.Ordinal) ||
                text.Contains("左键拖人");
        }

        private void Hint(string action,double y,int color=Paper,bool mouse=false,double alpha=1)
        {
            if(Math.Abs(y-(H-Top-49))<1)
            {
                if(bottomPrimaryDrawn) return;
                bottomPrimaryDrawn=true;
            }
            double padding=mouse?66:36;
            double width=Math.Min(fx.Tower==null?W*.62:Math.Min(480,W-2*Left-480),Width(action,17)+padding);
            if(width<180) width=Math.Min(W*.6,Width(action,17)+padding);
            double x=Mid-width/2;
            Glass(x,y-20,width,40,Deep,12,.90*alpha);
            if(mouse) Symbol("mouse",x+23,y,24,Paper);
            Type(action,Mid+(mouse?12:0),y,17,color,alpha:alpha,limit:width-padding+12);
        }

        private void Charge(string key,string action,double fill,int color)
        {
            double x=Mid-120,y=Top+(Warning?78:0);
            Glass(x,y,240,54,Deep,13,.92,color);
            Key(key,x+32,y+23,32,25,color);
            Type(action,x+100,y+23,17,White);
            Type((int)(fill*100)+"%",x+220,y+23,17,color,1);
            Box(x+16,y+41,208,6,0x366363,3);
            Box(x+16,y+41,208*fill,6,color,3);
        }

        // Compact driving controls tucked neatly under Top-Right Timer/Mode pill.
        private void Road()
        {
            double y=Top+60;
            bool brake=local!=null && local.Brake;
            Glass(Right-204,y,204,34,Deep,10,.88);
            Key("A/D",Right-174,y+17,38,22);
            Type(Loc.T("Steer","转向"),Right-130,y+17,13,Paper,bold:false);
            Key(Loc.T("Space","空格"),Right-74,y+17,46,22,brake?Green:Gold);
            Type(Loc.T("Brake","刹车"),Right-24,y+17,13,brake?Green:White,bold:false);
            if(fx.Showdown!=null && fx.Showdown.Kit(slot).HasMod(ComboMod.JetCart))
            {
                double jetY=y+40;
                bool active=fx.Showdown.Kit(slot).JetUntil>state.Tick;
                Glass(Right-204,jetY,204,30,active?0x0c5961:0x103142,9,.94,0x63f5ff);
                if(active) Type(Loc.T("JET FOAM BOOST!","灭火器喷射加速中！"),Right-102,jetY+15,14,0x7dffff,limit:190);
                else
                {
                    Key("Shift",Right-164,jetY+15,44,20,0x63f5ff,Ink);
                    Type(Loc.T("Jet Foam Boost","灭火器喷射"),Right-72,jetY+15,13,0x8affff,limit:124);
                }
            }
        }

        private string BrakeWarningText { get { return Loc.T("BRAKE! [SPACE]","转弯太急 · 空格刹车"); } }
        private bool SlipWarning
        {
            get{return LocalCart && fx.SlipSide!=0 && (state.Seats[0]!=null || state.Seats[1]!=null);}
        }

        private void SlipStripes(double edge)
        {
            for(int i=0;i<5;i++)
            {
                double y=H*.65-65+i*16;
                Stroke(edge,y+10,edge+15,y,8,Gold);
            }
        }

        private bool centerFeedback;

        private void Feedback(int rows,bool showSeats)
        {
            centerFeedback=false;
            var stamp=fx.Latest(Cue.Delivered,player.Floor);
            int sinceArrival=local==null?0:local.FloorSince;
            if(stamp.DeliveredCount>0 && stamp.Tick>=sinceArrival)
            {
                int since=state.Tick-stamp.Tick;
                double scale=options.ReducedMotion?1:1+.16*Math.Max(0,1-since/8.0);
                bool bonus=local!=null && local.BonusTick==stamp.Tick;
                string msg;
                if(stamp.DeliveredCount>1) msg=bonus?Loc.T("2x PAIR +30","同车双人 +30"):Loc.T(stamp.DeliveredCount+" STAMPED!",stamp.DeliveredCount+" 人盖章");
                else
                {
                    int i=state.Delivered.Count-1;
                    while(i>0 && fx.Tower!=null && fx.Tower.FloorOf(state.Delivered[i])!=player.Floor) --i;
                    msg=Loc.Coworker(state.Delivered[i])+Loc.T(" OUT!"," 已送达");
                }
                bool hasMods=fx.Showdown!=null && fx.Showdown.Kit(slot).Mods!=ComboMod.None;
                double y=Top+(hasMods?108:84)+rows*42+(showSeats?40:0);
                At(Left+96,y,-.05,scale);
                Box(-92,-20,184,40,0x0e3832,11);
                Box(-90,-18,180,36,Green,9);
                Check(-64,0,1.0,Ink);
                Type(msg,14,0,18,Ink,limit:130);
                Back();
            }
            string extra="";
            int color=Paper;
            if(SlipWarning)
            {
                SlipStripes(fx.SlipSide==1?Right-14:Left);
                extra=BrakeWarningText;
                color=Gold;
            }
            if(state.VoteRemaining>0 || state.HoldTicks>0 || player.RecoveryTicks>0 || voteNotice.Length>0) return;
            var pulse=fx.Latest(Cue.Rescue|Cue.Drop|Cue.Return|Cue.Stopped|Cue.Muted|Cue.Nudge|Cue.Load,player.Floor);
            if(pulse.Tick<sinceArrival) pulse=default(CuePulse);
            if((pulse.Flags&Cue.Rescue)!=0) {extra=Loc.T("Steadied "+Loc.Coworker(pulse.SavedId)+"!","扶住了 "+Loc.Coworker(pulse.SavedId)+"！");color=Green;}
            else if((pulse.Flags&Cue.Drop)!=0) {extra=Loc.Coworker(pulse.DroppedId)+Loc.T(" slid off!"," 滑下车了");color=Gold;}
            else if((pulse.Flags&Cue.Return)!=0) extra=Loc.Coworker(pulse.Actor)+Loc.T(" ran back to desk!"," 跑回工位了");
            else if(extra.Length==0)
            {
                if(LocalCart && local!=null && state.Tick-local.RecoverTick<36) extra=Loc.T("Cart uprighted","车已扶正");
                else if(LocalCart && local!=null && local.RecoverHeld && cart.RecoveryCooldown>0)
                {
                    int wait=(cart.RecoveryCooldown+4)/5;
                    extra=Loc.T("Flip ready in "+(wait/10)+"."+(wait%10)+"s","再等 "+(wait/10)+"."+(wait%10)+" 秒可扶正");
                    color=Gold;
                }
                else if((pulse.Flags&Cue.Stopped)!=0) extra=Loc.T("Chairs stopped","椅子让路了");
                else if((pulse.Flags&Cue.Muted)!=0) extra=Loc.T("Phone muted","手机已静音");
                else if((pulse.Flags&Cue.Nudge)!=0) extra=Loc.T("Chair bumped cart","椅子顶偏了车头");
                else if(fx.Tower!=null) extra=ToyNotice(sinceArrival);
                if(extra.Length==0 && (pulse.Flags&Cue.Load)!=0 && options.Subtitles) extra=Loc.T("Loaded!","坐稳了！");
            }
            if(extra.Length==0 || fx.Tower==null && state.Passed && player.Focus.AtPanel) return;
            centerFeedback=true;
            double cy=Top+(Warning?108:25);
            double w=Math.Min(W*.42,Width(extra,17)+38);
            Glass(Mid-w/2,cy-18,w,36,Deep,11,.88);
            Type(extra,Mid,cy,17,color,limit:w-24);
        }
    }
}
