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
            string name=PlayHints.NameOf(f.Target);
            double y=H-Top-49;
            bool holding=state.HoldTicks>0;
            bool tower=fx.Tower!=null;
            if(Driving) Road();
            if(state.VoteRemaining>0) return;
            if(tower && (f.UseTarget!=null || LocalCart && fx.SlipSide!=0)) return;
            if(player.RecoveryTicks>0)
            {
                Charge("R","扶正中",player.RecoveryTicks/(double)CartRecovery.ChargeTicks,Gold);
                return;
            }
            if(tower && (f.Stamping || f.AtLift || !string.IsNullOrEmpty(player.LiftReason)))
            {
                if(!f.Stamping || hints.StampTicks==0)
                    Hint(hints.Prompt,y,f.Stamping?Green:!string.IsNullOrEmpty(player.LiftReason)?Gold:Blue);
                return;
            }
            if(state.Passed && f.AtPanel && slot==0 && f.UseTarget==null)
            {
                if(holding) Charge("E","收工中",state.HoldTicks/(double)Round.ClockOutTicks,Green);
                else if(state.CooldownRemaining>0)
                {
                    if(voteNotice.Length==0) Hint("稍后可收工 · 还能再跑一趟",y);
                }
                else if(state.MustRelease) Hint("先松开 E，再长按收工",y);
                else
                {
                    if(tower || !Driving || !Warning) Hint("长按 E 收工  ·  还剩 "+(state.Total-state.Delivered.Count)+" 人",
                        Driving && !tower?Top+122:y,Green);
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
                Hint(hints.Prompt,y,Gold);
                return;
            }
            if(state.Passed && !f.AtPanel && slot==0 && !Warning && hand==null && hints.HighlightTarget==null)
            {
                if(voteNotice.Length==0) Hint(tower?"已达标 · 去绿梯长按 E 收工，或继续接人":"已达标 · 可回电梯收工，或再送一人",y,Green);
                return;
            }
            if(Driving) return;
            string action="";
            int color=Paper;
            bool mouse=false;
            bool retry=local!=null && local.RetryGrip;
            if(tower && (f.Hand==HandAction.Seat || f.Hand==HandAction.Release))
            {
                action=hints.Prompt;
                color=f.Hand==HandAction.Seat?Green:Paper;
            }
            else if(f.Hand==HandAction.Seat)
            {
                action=(tap?"再点左键":"松手")+"装车  ·  "+name;
                color=Green; mouse=true;
            }
            else if(f.Hand==HandAction.Release)
            {
                action=LocalCart && state.Seats[0]!=null && state.Seats[1]!=null?"车已满 · 可直接送往电梯":
                    name+"  ·  拖到电梯，或靠近车"+(tap?"再点":"松手")+"装车";
                if(player.Position.DistanceTo(OfficeSimulation.Panel)<3.1)
                    action="绿区停稳 1 秒即送达 · "+(tap?"也可再点左键放下":"也可松手放下");
                mouse=true;
            }
            else if(nearDriver && f.UseTarget==null && !f.Stamping &&
                (f.Target==null || f.Seat>=0 && !state.CanUnload))
            {
                action=(driver+1)+" 号握着车把 · "+(f.Seat>=0?"等车停稳再接人":"等对方放开再接车");
            }
            else if(retry && hints.StampedCount==0)
            {
                action=hints.HighlightTarget==null?"先松开，靠近瞄准再按住左键":"松开再按住左键  ·  "+name;
                mouse=true;color=Gold;
            }
            else if(LocalCart && local!=null && state.Tick-local.SeatTick<68 && hand==null && driver<0 &&
                (state.Seats[0]!=null || state.Seats[1]!=null) &&
                (f.Hand==HandAction.Take || f.Target==null))
            {
                action="已上车  ·  瞄准车把推车";
                color=Green;
            }
            else if(hints.HighlightTarget!=null)
            {
                action=(tap?"点左键":"按住左键")+
                    (f.Target==Reach.Handle?"推车":(f.Hand==HandAction.Take?"接下 ":"拖 ")+name);
                if(nearDriver && f.Hand==HandAction.Take) action=(driver+1)+" 号握着车把 · "+action;
                mouse=true;color=Gold;
            }
            else if(hints.StampTicks==0 && f.UseTarget==null && (!LocalCart || fx.SlipSide==0))
            {
                action=hints.Prompt;
                if(IsBeginnerGrabHint(action) && local!=null && local.GrabbedCoworkerInSession && !local.Rehearsal)
                    action="";
                else if(tower) mouse=action.Contains("左键");
                else if(action.Contains("拖人")) { action="靠近瞄准 · "+action;mouse=true; }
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
            double padding=mouse?79:42;
            double width=Math.Min(fx.Tower==null?W*.65:Math.Min(530,W-2*Left-414),Width(action,21)+padding);
            double x=Mid-width/2;
            Plate(x,y-26,width,52,Deep,15,.93*alpha);
            if(mouse) Symbol("mouse",x+27,y,31,Paper);
            Type(action,Mid+(mouse?14:0),y,21,color,alpha:alpha,limit:width-padding+12);
        }

        private void Charge(string key,string action,double fill,int color)
        {
            double x=Mid-124,y=Top+(Warning?89:0);
            Plate(x,y,248,62,Deep);
            Key(key,x+36,y+27,37,29,color);
            Type(action,x+103,y+26,21,White);
            Type((int)(fill*100)+"%",x+226,y+25,20,color,1);
            Box(x+18,y+47,212,7,0x366363,3);
            Box(x+18,y+47,212*fill,7,color,3);
        }

        private void Road()
        {
            double y=Top+70;
            bool brake=local!=null && local.Brake;
            Plate(Right-209,y,209,41);
            Key("A/D",Right-177,y+20,46,26);
            Type("转向",Right-131,y+20,17,Paper);
            Key("空格",Right-77,y+20,48,26,brake?Green:Gold);
            Type("刹车",Right-28,y+20,17,brake?Green:White);
            bool showSub=!Warning && hints.StampTicks==0 && !state.Passed && !brake;
            if(showSub)
            {
                Plate(Right-209,y+47,209,36,Deep,10,.86);
                string text=player.Position.DistanceTo(OfficeSimulation.Panel)<3.9?"进绿区停稳 · 不用卸人":
                    (options.TapMode?"再点放开":"松手驻车")+
                    (cart.RecoveryCooldown>0?"  ·  扶正等待中":"  ·  长按 R 扶正");
                Type(text,Right-104,y+65,16,Paper,limit:192);
            }
            if(fx.Showdown!=null && fx.Showdown.Kit(slot).HasMod(ComboMod.JetCart))
            {
                double jetY=y+(showSub?89:47);
                bool active=fx.Showdown.Kit(slot).JetUntil>state.Tick;
                Plate(Right-209,jetY,209,36,active?0x0d5d63:0x13384a,10,.94);
                if(active) Type("灭火器喷射加速中！",Right-104,jetY+18,16,0x7dffff,limit:194);
                else
                {
                    Key("Shift / G",Right-164,jetY+18,74,23,0x63f5ff,Ink);
                    Type("灭火器喷射",Right-66,jetY+18,16,0x8affff,limit:116);
                }
            }
        }

        private const string BrakeWarning="转弯太急 · 空格刹车";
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
                if(stamp.DeliveredCount>1) msg=bonus?"同车双人  +30":stamp.DeliveredCount+" 人一起盖章";
                else
                {
                    int i=state.Delivered.Count-1;
                    while(i>0 && fx.Tower!=null && fx.Tower.FloorOf(state.Delivered[i])!=player.Floor) --i;
                    msg=PlayHints.NameOf(state.Delivered[i])+" 已送达";
                }
                double y=Top+98+rows*47;
                if(showSeats) y+=44;
                At(Left+99,y,-.061,scale);
                Box(-96,-22,192,44,0x113e36,11);
                Box(-94,-20,188,40,Green,9);
                Check(-68,0,1.1,Ink);
                Type(msg,14,0,20,Ink,limit:135);
                Back();
            }
            string extra="";
            int color=Paper;
            if(SlipWarning)
            {
                SlipStripes(fx.SlipSide==1?Right-14:Left);
                extra=BrakeWarning;
                color=Gold;
            }
            // Votes and progress bars reserve only the centre caption.
            // The driver still needs the side warning throughout the turn.
            if(state.VoteRemaining>0 || state.HoldTicks>0 || player.RecoveryTicks>0 || voteNotice.Length>0) return;
            var pulse=fx.Latest(Cue.Rescue|Cue.Drop|Cue.Return|Cue.Stopped|Cue.Muted|Cue.Nudge|Cue.Load,player.Floor);
            if(pulse.Tick<sinceArrival) pulse=default(CuePulse);
            if((pulse.Flags&Cue.Rescue)!=0) {extra="小叶扶住了"+PlayHints.NameOf(pulse.SavedId)+"！";color=Green;}
            else if((pulse.Flags&Cue.Drop)!=0) {extra=PlayHints.NameOf(pulse.DroppedId)+"滑下车了 · 可以再接";color=Gold;}
            else if((pulse.Flags&Cue.Return)!=0) extra=(options.Subtitles?"“收到！” ":"")+
                PlayHints.NameOf(pulse.Actor)+"跑回工位了";
            else if(extra.Length==0)
            {
                if(LocalCart && local!=null && state.Tick-local.RecoverTick<36) extra="车已扶正";
                else if(LocalCart && local!=null && local.RecoverHeld && cart.RecoveryCooldown>0)
                {
                    int wait=(cart.RecoveryCooldown+4)/5;
                    extra="再等 "+(wait/10)+"."+(wait%10)+" 秒可扶正";
                    color=Gold;
                }
                else if((pulse.Flags&Cue.Stopped)!=0) extra="椅子让路了";
                else if((pulse.Flags&Cue.Muted)!=0) extra="手机已静音";
                else if((pulse.Flags&Cue.Nudge)!=0) extra="椅子顶偏了车头";
                else if(fx.Tower!=null) extra=ToyNotice(sinceArrival);
                if(extra.Length==0 && (pulse.Flags&Cue.Load)!=0 && options.Subtitles) extra="咔哒 · 坐稳了";
            }
            if(extra.Length==0 || fx.Tower==null && state.Passed && player.Focus.AtPanel) return;
            centerFeedback=true;
            double cy=Top+(Warning?108:25);
            double w=Math.Min(W*.43,Width(extra,19)+44);
            Plate(Mid-w/2,cy-20,w,40,Deep,12,.87);
            Type(extra,Mid,cy,19,color,limit:w-28);
        }
    }
}
