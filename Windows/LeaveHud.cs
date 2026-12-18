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
                    Hint(clear?Loc.T("Clear! Wait for the stamp","躲开了，等老板落章")
                        :Loc.T("DODGE OUT! Let Boss stamp the paper!","跑出红圈！让老板盖在纸上"),
                        y,clear?Green:Coral);
                    return true;
                }
                if(kit.Weapon==Weapon.Pan && hand==null) msg=Loc.T("Aim at Leave Form · [RMB] Forge PTO","对准请假单 · 右键甩锅代签");
                else if(room.Boss.OutAt>0) return false;
                else if(distance<=AnnexPlan.SignRadius) msg=Loc.T("Hold still — dodge when red ring locks!","站稳 · 红圈一锁马上跑");
                else if(lesson || hand==null) msg=Loc.T("Stand on Leave Form to lure Boss","站上走廊请假单，把老板引来");
                if(msg==null) return false;
                Hint(msg,y,Gold);
                return true;
            }
            if(rail==null) return false;
            if(kit.RailAt!=0)
            {
                Hint(Loc.T("Camera Rail · [Space] Hop Off","摄影滑轨 · 空格下车"),y,Green);
                return true;
            }
            if(nearDriver || player.Focus.Hand==HandAction.Seat) return false;
            double away=player.Position.DistanceTo(rail.Start);
            if(away<=CameraRail.Boarding)
            {
                Hint(hand==null
                    ?(player.Focus.Target==null?Loc.T("[E] Ride Camera Rail to Exit","按 E 搭滑轨直达绿梯")
                        :Loc.T("Grab coworker first, then [E] Rail","左键拖住同事，再按 E 搭滑轨"))
                    :Loc.T("[E] Ride Together · [RMB] Send Chair","E 同乘滑轨 · 右键只送椅子"),y,Gold);
                return true;
            }
            if(away<4.2 && hand!=null) {Hint(Loc.T("Step onto Rail Start, press [E]","带同事站上滑轨起点按 E"),y,Gold);return true;}
            if(lesson && hand==null && fx.Tower.Remaining(player.Floor)>0 && Rider(0).Position.Y>27)
            {
                Hint(Loc.T("Head down the aisle & Grab coworker","沿过道去后排，左键拖住同事"),y,Gold);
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
                string status=k.GuardUntil>t?Loc.T("On Air Shield!","同框反弹！")
                    :k.Wear==Workwear.None?Loc.T("Passing Vault","途经暗室")
                    :Loc.T("Equipped ","穿上 ")+Loc.WearShort(k.Wear);
                line=status+" · "+Loc.T("Exit in ","绿梯 ")+Math.Max(1,(left+49)/50)+"s";
                ink=Green;
                return true;
            }
            if(d.Approved && rail!=null && pos.DistanceTo(rail.Start)<=CameraRail.Boarding && hand!=null && !Driving)
            {
                int wait=rail.LensWait(t+1,d.FeatureAt,false);
                line=wait<=0?Loc.T("Press [E] NOW for On-Air Shield!","现在按 E 出发，入镜拿反弹盾！")
                    :Loc.T("Wait "+(wait/50.0).ToString("0.0")+"s for Shield, or [E] now","等 "+(wait/50.0).ToString("0.0")+" 秒拿盾再按 E");
                ink=wait==0?Green:Gold;
                return true;
            }
            if(d.Approved && t-d.SignedAt<145)
            {
                line=(d.Forged?Loc.T("Golden Pan Forged PTO! ","黄金甩锅代签！"):Loc.T("PTO Approved! ","老板批假成功！"))+
                    (rail==null?Loc.T("Shortcut open + 8s boost","近路已开 · 加速 8 秒"):Loc.T("Camera Rail open!","后排滑轨已开！"));
                ink=Green;
                return true;
            }
            if(!d.Approved && (lesson || pos.DistanceTo(map.Annex.Form)<3.3) && d.Boss.OutAt==0)
            {
                if(IsSigning(d)) {line="";return true;}
                line=d.Boss.Attack==Strike.Pie?Loc.T("Dodge the pie, then step back on form","先躲饼，再站回请假单")
                    :pos.DistanceTo(map.Annex.Form)<=AnnexPlan.SignRadius?Loc.T("Wait for Boss to raise the red stamp","等老板举起红章")
                    :Loc.T("Leave Form  "+(int)Math.Ceiling(pos.DistanceTo(map.Annex.Form))+"m · Unlocks shortcut",
                        "请假单  "+(int)Math.Ceiling(pos.DistanceTo(map.Annex.Form))+"m · 批准开近路");
                ink=Gold;
                return true;
            }
            if(lesson && d.Approved && hand==null && fx.Tower.Remaining(player.Floor)>0 &&
                Rider(0).Position.Y>27 && pos.DistanceTo(rail.Start)>CameraRail.Boarding)
            {
                line=Loc.T("Camera Rail "+(int)Math.Ceiling(pos.DistanceTo(rail.Start))+"m · Hold [Tab] Map",
                    "后排滑轨 "+(int)Math.Ceiling(pos.DistanceTo(rail.Start))+"m · 按住 Tab 看图");
                ink=Gold;
                return true;
            }
            if(k.Hurt(t) || k.StoryAt>0 && t-k.StoryAt<92) return false;
            for(int i=0;i<state.Total;++i)
            {
                var person=Rider(i);
                if(!person.Active || person.Floor!=player.Floor || person.Trait==Trait.None) continue;
                if(person.Id!=hand && person.Id!=player.Focus.Target) continue;
                if(person.Id==hand && t%290>126 && !person.Showing(t)) return false;
                line=Loc.TraitName(person.Trait)+" · "+Loc.TraitHabit(person.Trait);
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
            bool news=d.ClashAt>0 && t-d.ClashAt<96 && (local==null || d.ClashAt>=local.FloorSince);
            double band=Top+(Warning?(fx.IncidentFloor==player.Floor?74:44):0)+(centerFeedback?44:0)+extraOffset+(fightShown?54:0);
            // Keep top-center clean: if both BigEvent and Boss bar are already shown, render punchline as sleek shadowed arcade text without a 3rd heavy box.
            if(news && !(Warning && fightShown) && band<H*.30 && (!d.Approved || t-d.SignedAt>56))
            {
                string message=Loc.Punchline(d);
                if(extraOffset>0 && fightShown)
                {
                    Type(message,Mid,band+11,15,0xffe49e,limit:W-2*Left-480,shadow:true);
                }
                else
                {
                    double w=Math.Min(W-2*Left-480,Width(message,15)+34);
                    Glass(Mid-w*.5,band,w,28,0x491c3a,9,.90,0xff94bc);
                    Type(message,Mid,band+14,15,0xffdf99,limit:w-18);
                }
            }
            var map=fx.Tower.Map(player.Floor);
            double oldX=-300,oldY=0;
            for(int i=0;i<state.Total;++i)
            {
                var p=Rider(i);
                if(!p.Active || p.Floor!=player.Floor || p.Trait==Trait.None || p.Id==hand) continue;
                double distance=p.Position.DistanceTo(player.Position);
                if(distance<1.78 || distance>11 || !map.Visible(player.Position,p.Position)) continue;
                PointF point;
                if(!G.Camera.Project(V3.At(p.Position,p.OnChair?1.87:1.955),G.Width,G.Height,out point)) continue;
                double x=point.X/Scale,y=point.Y/Scale-14;
                if(x<Left+60 || x>Right-60 || y<band+(news?32:6) || y>H-Top-140 ||
                    Math.Abs(x-Mid)<85 && Math.Abs(y-H*.5)<42 ||
                    Math.Abs(x-oldX)<128 && Math.Abs(y-oldY)<30 || y<Top+145 && (x<Left+245 || x>Right-250)) continue;
                oldX=x;oldY=y;
                string label=p.Detour==Detour.Meeting?Loc.T("Dragged to Meeting","被拉去开会")
                    :p.Detour==Detour.Credit?Loc.T("Chair Stolen!","抢功精送人")
                    :p.Detour==Detour.WrongLift?Loc.T("Wrong Lift!","走反了！")
                    :Loc.TraitName(p.Trait);
                double w=Width(label,13)+20;
                Box(x-w*.5,y-12,w,24,0x081d28,8,.82);
                Type(label,x,y,13,p.Showing(t)?Green:Gold);
            }
        }
    }
}
