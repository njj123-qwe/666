using System;
using System.Drawing;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private bool LeavePrompt(double y,bool nearDriver)
        {
            var room=fx.Showdown.Floor(player.Floor);
            var kit=fx.Showdown.Kit(slot);
            var site=fx.Tower.Map(player.Floor).Annex;
            var rail=site.Rail;
            int tick=state.Tick;
            double distance=player.Position.DistanceTo(site.Form);
            bool lesson=local!=null && local.Rehearsal && player.Floor==0;
            if(!room.Approved)
            {
                bool otherAction=nearDriver || hints.HighlightTarget!=null || player.Focus.Hand==HandAction.Seat;
                if(!IsSigning(room) && (otherAction || distance>3.3 && !lesson)) return false;
                string msg=null;
                if(IsSigning(room))
                {
                    bool clear=player.Position.DistanceTo(room.Boss.Aim)>2.45;
                    Hint(clear?"躲开了，等老板落章":"跑出红圈！让老板盖在纸上",y,clear?Green:Coral);
                    return true;
                }
                if(kit.Weapon==Weapon.Pan && hand==null) msg="对准请假单 · 右键甩锅代签";
                else if(room.Boss.OutAt>0) return false;
                else if(distance<=AnnexPlan.SignRadius) msg="站稳别动  ·  红圈锁定后马上跑";
                else if(lesson || hand==null) msg="站上走廊里的请假单，把老板引来";
                if(msg==null) return false;
                Hint(msg,y,Gold);
                return true;
            }
            if(rail==null) return false;
            if(kit.RailAt!=0)
            {
                Hint("摄影滑轨   ·   空格下车",y,Green);
                return true;
            }
            if(nearDriver || player.Focus.Hand==HandAction.Seat) return false;
            double away=player.Position.DistanceTo(rail.Start);
            if(away<=CameraRail.Boarding)
            {
                Hint(hand==null?(player.Focus.Target==null?"按 E 搭滑轨，直达绿梯前":"左键先拖住同事，再按 E 搭滑轨"):
                    "E 一起坐滑轨   ·   右键只送椅子",y,Gold);
                return true;
            }
            if(away<4.2 && hand!=null) {Hint("带同事站上滑轨起点，再按 E",y,Gold);return true;}
            if(lesson && hand==null && fx.Tower.Remaining(player.Floor)>0 && Rider(0).Position.Y>27)
            {
                Hint("沿过道去后排，左键拖住同事",y,Gold);
                return true;
            }
            return false;
        }

        private bool IsSigning(DepartmentState d)
        {
            return d.Boss.Attack==Strike.Seal && d.Boss.Aim.DistanceTo(fx.Tower.Map(player.Floor).Annex.Form)<=1.43;
        }

        private bool GuideToLeave(StaffKit k,DepartmentState d,FloorMap map,ref string line,ref int ink)
        {
            int t=state.Tick;
            var rail=map.Annex.Rail;
            var pos=player.Position;
            bool lesson=local!=null && local.Rehearsal && player.Floor==0;
            if(k.RailAt>0)
            {
                int left=(int)Math.Ceiling(rail.Length/CameraRail.Step)+10-(t-k.RailAt);
                line=(k.GuardUntil>t?"同框反弹！":k.Wear==Workwear.None?"途经暗室":"已穿上"+StampBook.Title(3+(int)k.Wear))+
                    "   ·   绿梯还有 "+Math.Max(1,(left+49)/50)+" 秒";
                ink=Green;
                return true;
            }
            if(d.Approved && rail!=null && pos.DistanceTo(rail.Start)<=CameraRail.Boarding && hand!=null && !Driving)
            {
                int wait=rail.LensWait(t+1,d.FeatureAt,false);
                line=wait<=0?"现在按 E 出发，入镜拿反弹盾！":
                     "想拿反弹盾？等 "+(wait/50.0).ToString("0.0")+" 秒再按 E";
                ink=wait==0?Green:Gold;
                return true;
            }
            if(d.Approved && t-d.SignedAt<145)
            {
                line=d.Forged?"黄金甩锅代签！":"老板已批准全员下班！";
                line+=rail==null?"侧门已开  ·  同层加速 8 秒":"后排滑轨已开";
                ink=Green;
                return true;
            }
            if(!d.Approved && (lesson || pos.DistanceTo(map.Annex.Form)<3.3) && d.Boss.OutAt==0)
            {
                if(IsSigning(d)) {line="";return true;}
                line=d.Boss.Attack==Strike.Pie?"先躲饼，再站回请假单":
                    pos.DistanceTo(map.Annex.Form)<=AnnexPlan.SignRadius?"等老板举起红章":"请假单   "+(int)Math.Ceiling(pos.DistanceTo(map.Annex.Form))+" 米  ·  批准后开近路";
                ink=IsSigning(d)?Coral:Gold;
                return true;
            }
            if(lesson && d.Approved && hand==null && fx.Tower.Remaining(player.Floor)>0 &&
                Rider(0).Position.Y>27 && pos.DistanceTo(rail.Start)>CameraRail.Boarding)
            {
                line="后排滑轨   "+(int)Math.Ceiling(pos.DistanceTo(rail.Start))+" 米  ·  按住 Tab 看图";
                ink=Gold;
                return true;
            }
            if(k.Hurt(t) || k.StoryAt>0 && t-k.StoryAt<96) return false;
            for(int i=0;i<state.Total;++i)
            {
                var person=Rider(i);
                if(!person.Active || person.Floor!=player.Floor || person.Trait==Trait.None) continue;
                if(person.Id!=hand && person.Id!=player.Focus.Target) continue;
                if(person.Id==hand && t%290>126 && !person.Showing(t)) return false;
                line=OfficeComedy.Nick(person.Trait)+"  ·  "+OfficeComedy.Habit(person.Trait);
                ink=Gold;
                return true;
            }
            return false;
        }

        private int MainThreat(DepartmentState d)
        {
            int best=-1;
            double prior=500;
            for(int j=0;j<4;++j)
            {
                var a=d.Actor(j);
                if(!a.Alive) continue;
                if(j==1 && IsSigning(d)) return 1;
                double range=a.Position.DistanceTo(player.Position);
                bool warn=a.Attack!=Strike.Waiting;
                bool aiming=Math.Abs(PlayHints.Direction(player,a.Position))<.142 && range<15;
                if(!warn && ((!a.Active(state.Tick) && !aiming) || range>14 ||
                    j>1 && !aiming && range>5.5 && !a.Walking)) continue;
                double value=warn?a.ImpactAt-state.Tick:aiming?82+range:110+range+(j==1?-4:0);
                if(value<prior) { prior=value;best=j; }
            }
            return best;
        }

        private void FloorComedy(DepartmentState d,bool fightShown,double extraOffset=0)
        {
            int t=state.Tick;
            bool news=d.ClashAt>0 && t-d.ClashAt<101 && (local==null || d.ClashAt>=local.FloorSince);
            double band=Top+(Warning?(fx.IncidentFloor==player.Floor?86:52):0)+(centerFeedback?48:0)+extraOffset+(fightShown?66:0);
            if(news && !(Warning && fightShown) && band<H*.34 && (!d.Approved || t-d.SignedAt>56))
            {
                string message=OfficeComedy.Punchline(d);
                double w=Math.Min(W-2*Left-432,Width(message,18)+42);
                Plate(Mid-w*.5,band,w,35,0x522341,12,.95);
                Type(message,Mid,band+17,18,0xffdb94,limit:w-20);
            }
            var map=fx.Tower.Map(player.Floor);
            double oldX=-300,oldY=0;
            for(int i=0;i<state.Total;++i)
            {
                var p=Rider(i);
                if(!p.Active || p.Floor!=player.Floor || p.Trait==Trait.None || p.Id==hand) continue;
                double distance=p.Position.DistanceTo(player.Position);
                if(distance<1.78 || distance>15 || !map.Visible(player.Position,p.Position)) continue;
                PointF point;
                if(!G.Camera.Project(V3.At(p.Position,p.OnChair?1.87:1.955),G.Width,G.Height,out point)) continue;
                double x=point.X/Scale,y=point.Y/Scale-14;
                if(x<Left+60 || x>Right-60 || y<band+(news?43:6) || y>H-Top-151 ||
                    Math.Abs(x-Mid)<85 && Math.Abs(y-H*.5)<42 ||
                    Math.Abs(x-oldX)<138 && Math.Abs(y-oldY)<34 || y<Top+159 && (x<Left+245 || x>Right-250)) continue;
                oldX=x;oldY=y;
                string label=p.Detour==Detour.Meeting?"被拉去开会":p.Detour==Detour.Credit?"抢功精送人":
                    p.Detour==Detour.WrongLift?"走反了！":OfficeComedy.Nick(p.Trait);
                double w=Width(label,17)+28;
                Plate(x-w*.5,y-15,w,30,Deep,10,.89);
                Type(label,x,y,17,p.Showing(t)?Green:Gold);
            }
        }
    }
}
