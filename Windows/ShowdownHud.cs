using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private const int Coral=0xff846d,Lilac=0xe6bfff;

        private string UpdateLine(StaffKit k)
        {
            return Loc.BulletinText(k.Story,k,fx.Showdown.Floor(player.Floor));
        }

        private void StampNotice()
        {
            if(local==null || local.StampIds==0 || local.StampAt<local.FloorSince) return;
            int age=state.Tick-local.StampAt;
            if(age<0 || age>=134) return;
            int count=StampBook.Size(local.AlbumMask);
            int fresh=StampBook.Size(local.StampIds);
            int entry=0;
            for(int i=0;i<StampBook.Count;++i)
                if((local.StampIds&(1<<i))!=0) entry=i;
            bool promoted=state.Tick-local.GradeAt<125;
            string label=promoted?Loc.T("RANK UP · ","新称号 · ")+Loc.StampGrade(StampBook.Level(local.AlbumMask)):
                fresh==1?Loc.T("NEW · ","新章 · ")+Loc.StampTitle(entry):Loc.T("NEW STAMPS +","新收集 +")+fresh;
            bool hasMods=fx.Showdown!=null && fx.Showdown.Kit(slot).Mods!=ComboMod.None;
            double x=Left,y=Top+(hasMods?84:60);
            if(!options.ReducedMotion && age<12) x-=15*Math.Pow(1-age/12.0,2);
            Glass(x,y,212,48,Deep,11,.90,Gold);
            Box(x+7,y+8,4,32,Gold,2);
            Type(label,x+18,y+16,15,Gold,0,limit:186);
            Key("B",x+28,y+35,22,16,Paper);
            Type(Loc.T("Book","收藏册"),x+45,y+35,13,Paper,0,bold:false);
            Type(count+"/"+StampBook.Count,x+200,y+35,14,White,1);
        }

        private void ShiftTools()
        {
            var k=fx.Showdown.Kit(slot);
            var room=fx.Showdown.Floor(player.Floor);
            bool playingOnline=local!=null && local.Room!=null;
            bool busy=state.VoteRemaining>0 || state.HoldTicks>0 || player.RecoveryTicks>0 || voteNotice.Length>0;
            BigEventOverlay();
            ModStrip(k);
            if(!busy)
            {
                double eventH=BigEventBanner(centerFeedback?44:0);
                bool fightShown=FightBanner((centerFeedback?44:0)+(int)eventH);
                FloorComedy(room,fightShown,eventH);
            }
            if(!playingOnline || (!local.Room.ExitHeld && local.Room.DepartureNotice.Length==0))
            {
                double offset=playingOnline?(state.Connected.Count<=2?46:76)+(state.ExtraTicks>0?36:0):0;
                ToolCard(k,Right-270,H-Top-60-offset);
            }
            if(k.HitAt>0 && state.Tick-k.HitAt<10)
                for(int n=0;n<4;++n)
                {
                    At(Mid,H*.5,Math.PI*(.25+n*.5));
                    Stroke(10,0,19,0,4.5,Deep,.82);
                    Stroke(10,0,19,0,2.8,Gold);
                    Back();
                }
            if(!busy && nearVending) VendingBar(k);
            else if(!busy) Advice(k,room);
        }

        // Compact combo mod micro-badges tucked cleanly beneath the unified Top-Left Mission Pill.
        private void ModStrip(StaffKit k)
        {
            if(k.Mods==ComboMod.None) return;
            double mx=Left, my=Top+58;
            ComboMod[] all={ComboMod.StunStapler,ComboMod.RicochetPan,ComboMod.RocketChair,ComboMod.JetCart};
            int[] hues={0x63f5ff,Gold,0xff8e42,0x59ffd1};
            for(int i=0;i<all.Length;++i)
            {
                if(!k.HasMod(all[i])) continue;
                string tag=Loc.ModShort(all[i]);
                double mw=Math.Max(46,Width(tag,11)+16);
                Box(mx,my,mw,20,0x0c2c38,6,.90);
                Box(mx+3,my+1.5,mw-6,2,hues[i],1);
                Type(tag,mx+mw*.5,my+11,11,hues[i]);
                mx+=mw+5;
            }
        }

        // Clean single-focus Vending Shop bar at bottom-center (suppresses Prompt & Advice so nothing stacks).
        private void VendingBar(StaffKit k)
        {
            double baseY=H-Top-62;
            vendingDrawn=true;
            vendingTopY=baseY-30;
            double slotW=172, gap=10, totalW=slotW*3+gap*2;
            double x0=Mid-totalW*.5;
            Glass(x0,baseY-30,totalW,25,0x0b3240,9,.94,Gold);
            string header=Loc.T("VENDING SHOP  ·  "+k.Coins+" COINS","自动售货机  ·  当前 "+k.Coins+" 摸鱼币");
            Type(header,Mid,baseY-17.5,14,Gold,limit:totalW-24);
            string[] keys={"3","4","5"};
            string[] titles={
                Loc.T("Weapon Mod","武器改装"),
                Loc.T("Mobility Mod","滑椅·推车改装"),
                Loc.T("Supply Pack","应急大补给")
            };
            int[] prices={80,70,50};
            int[] accents={0x63f5ff,0xffa042,Green};
            for(int i=0;i<3;++i)
            {
                double sx=x0+i*(slotW+gap);
                bool afford=k.Coins>=prices[i];
                double alpha=afford?.94:.58;
                Glass(sx,baseY,slotW,50,afford?0x0f3242:Deep,11,alpha,afford?accents[i]:0);
                Key(keys[i],sx+22,baseY+25,25,22,afford?accents[i]:0x5a7278,afford?Ink:Paper);
                Type(titles[i],sx+40,baseY+17,14,afford?White:0x8fa4aa,0,limit:slotW-46);
                string sub=afford
                    ?Loc.T(prices[i]+" coins · ["+keys[i]+"]",prices[i]+" 币 · 按 "+keys[i])
                    :Loc.T("Need "+prices[i],prices[i]+" 币不足");
                Type(sub,sx+40,baseY+35,12,afford?Gold:0x7d9298,0,bold:false,limit:slotW-46);
            }
        }

        // Sleek horizontal 3-slot party-game hotbar (Weapon / Gear / Tool), symmetric 58px height to Bottom-Left Floor Badge.
        private void ToolCard(StaffKit k,double x,double y)
        {
            const double slotW=86, gap=6, h=58;
            int weaponHue=k.Weapon==Weapon.Stapler?Blue:k.Weapon==Weapon.Cannon?Coral:
                k.Weapon==Weapon.Shredder?Lilac:k.Weapon==Weapon.Pan?Gold:White;
            bool wear=k.Wear!=Workwear.None;
            bool tool=k.Item!=Supply.None;

            // Slot 1: Weapon [1] / [RMB]
            Glass(x,y,slotW,h,Deep,11,.90,weaponHue);
            Key("1",x+14,y+15,18,16,weaponHue,Ink);
            Type(Driving?"—":hand!=null?Loc.T("SLIDE","滑椅"):Loc.T("RMB","右键"),
                x+slotW-8,y+15,11,Driving?0x6f8b92:hand!=null?Gold:Paper,1,bold:false);
            Type(Loc.WeaponShort(k.Weapon),x+slotW*.5,y+38,14,weaponHue,limit:slotW-10);
            if(k.ReadyAt>state.Tick)
            {
                double frac=(k.ReadyAt-state.Tick)/Math.Max(1.0,k.ReadyAt-k.FiredAt);
                Box(x+8,y+h-6,(slotW-16)*frac,3,weaponHue,1.5);
            }

            // Slot 2: Workwear [2]
            double x2=x+slotW+gap;
            Glass(x2,y,slotW,h,Deep,11,wear?.90:.68,wear?Lilac:0);
            Key("2",x2+14,y+15,18,16,wear?Lilac:0x4e6770,wear?Ink:Paper);
            if(k.Wear==Workwear.Badge)
            {
                string shieldTxt=k.ArmorReady>state.Tick?((k.ArmorReady-state.Tick+49)/50)+"s":Loc.T("RDY","可挡");
                Type(shieldTxt,x2+slotW-8,y+15,11,k.ArmorReady>state.Tick?Paper:Green,1);
            }
            Type(wear?Loc.WearShort(k.Wear):Loc.T("Gear","装备"),x2+slotW*.5,y+38,14,wear?Lilac:0x6d8990,limit:slotW-10);

            // Slot 3: Supply Tool [G]
            double x3=x2+slotW+gap;
            Glass(x3,y,slotW,h,Deep,11,tool?.90:.68,tool?Gold:0);
            Key("G",x3+14,y+15,18,16,tool?Gold:0x4e6770,tool?Ink:Paper);
            if(tool) Type(Loc.T("USE","可用"),x3+slotW-8,y+15,11,Green,1);
            Type(tool?Loc.ToolShort(k.Item):Loc.T("Tool","道具"),x3+slotW*.5,y+38,14,tool?Gold:0x6d8990,limit:slotW-10);
        }

        private void Advice(StaffKit k,DepartmentState room)
        {
            if(bottomToastDrawn) return;
            int age=state.Tick-k.StoryAt;
            var map=fx.Tower.Map(player.Floor);
            var at=map.Annex;
            int visited=local==null?0:local.FloorSince;
            bool news=k.StoryAt>0 && k.StoryAt>=visited && age>=0 && age<(k.Story==Bulletin.Interrupt?40:k.Story==Bulletin.Archive||k.Story==Bulletin.Jackpot?160:92);
            string message=news?UpdateLine(k):"";
            int accent=Green;
            bool guide=false;
            if(k.Hurt(state.Tick))
            {
                int sec=(k.SlowUntil-state.Tick+49)/50;
                message=(k.Story==Bulletin.Reported?Loc.T("SNITCHED · ","被告密 · "):Loc.T("SLOWED · ","加班减速 · "))+
                    sec+"s"+(state.Connected.Count>1?Loc.T(" (Ally can shoot to cure)","（队友射击可解）"):"");
                accent=Coral;
            }
            else if(k.Recovering(state.Tick) && (message.Length==0 || k.Story==Bulletin.Hit || k.Story==Bulletin.Reported))
            {
                message=Loc.T("Slow cleared! Brief immunity","挣脱减速！短暂免疫");
                accent=Green;
            }
            else if(message.Length==0)
            {
                if(room.Prize(state.Tick) && !k.Has(StampBook.Boss) && state.Tick-room.Boss.OutAt<370)
                {
                    guide=true;
                    message=Loc.T("Golden Pan  ","黄金甩锅  ")+(int)Math.Ceiling(player.Position.DistanceTo(room.Boss.Position))+"m";
                    accent=Gold;
                }
                else if(k.GuardUntil>state.Tick || k.RushUntil>state.Tick)
                {
                    bool shield=k.GuardUntil>state.Tick;
                    int remain=(shield?k.GuardUntil:k.RushUntil)-state.Tick;
                    message=(shield?Loc.T("SHIELD ","反弹护盾 "):Loc.T("BOOST ","加速中 "))+((remain+49)/50)+"s";
                    accent=shield?Blue:Green;
                }
                else if(hand==null && room.Ready(state.Tick) &&
                    player.Position.DistanceTo(at.Feature(state.Tick))<3.6)
                {
                    message=Loc.FeatureHint(map.Number);
                    accent=Paper;
                }
                else if((room.WeaponMask&(1<<slot))==0 && state.Tick-visited<165 && hand==null)
                {
                    guide=true;
                    message=Loc.T("Weapon nearby  ","靠近捡武器  ")+(int)Math.Ceiling(player.Position.DistanceTo(at.Armory))+"m";
                    accent=Blue;
                }
                else if(!room.Found && player.Position.Y>22 && Math.Abs(player.Position.X-at.HiddenDoor.X)<10)
                {
                    message=Loc.T("Suspicious cabinet near yellow stripes...","黄黑地标旁的文件柜有点可疑……");
                    accent=Gold;
                }
            }
            if(GuideToLeave(k,room,map,ref message,ref accent)) guide=false;
            if(message.Length==0) return;
            bottomToastDrawn=true;
            double width=Math.Min(W-2*Left-480,Width(message,15)+(guide?56:32));
            if(width<160) width=Math.Min(W-2*Left-300,Width(message,15)+(guide?56:32));
            double y=bottomPrimaryDrawn?H-Top-92:H-Top-48;
            Glass(Mid-width*.5,y-15,width,30,Deep,10,.86);
            if(guide) Arrow(Mid-width*.5+18,y,PlayHints.Direction(player,accent==Gold?room.Boss.Position:at.Armory),.72,accent);
            Type(message,Mid+(guide?10:0),y,15,accent,limit:width-(guide?38:18));
        }

        private void BigEventOverlay()
        {
            if(fx.Showdown==null || !fx.Showdown.EventActive(state.Tick)) return;
            var ev=fx.Showdown.BigEvent;
            double pulse=options.ReducedMotion?.62:.48+.34*Math.Sin(state.Tick*.14);
            if(ev==BigEventKind.TeamBuilding)
            {
                double a=.07+.04*pulse;
                Box(0,0,W,12,0xffd452,0,a);
                Box(0,H-12,W,12,0xffd452,0,a);
                for(int i=0;i<10;++i)
                {
                    double cx=(i<5?Left+20+i*36:Right-20-(i-5)*36);
                    double cy=Top+74+((i*37+(options.ReducedMotion?0:state.Tick*2))%68);
                    int col=i%3==0?Gold:i%3==1?Green:0xff82b0;
                    Disk(cx,cy,3.2,col,.42);
                }
            }
            else if(ev==BigEventKind.FireDrill)
            {
                double a=.10*pulse;
                Box(0,0,18,H,0xff472d,0,a);
                Box(W-18,0,18,H,0xff472d,0,a);
                Box(0,0,W,10,0xffa638,0,a*.85);
            }
            else if(ev==BigEventKind.YearEndAudit)
            {
                double a=.12;
                Box(0,0,20,H,0x3c1b6e,0,a);
                Box(W-20,0,20,H,0x3c1b6e,0,a);
                Box(0,0,W,10,0xff2e76,0,a*.65);
                Box(0,H-10,W,10,0x3c1b6e,0,a);
            }
        }

        // Ultra-slim single-line Big Event ribbon (replaces bloated 2-line top box).
        private double BigEventBanner(double extraOffset)
        {
            if(fx.Showdown==null || !fx.Showdown.EventActive(state.Tick)) return 0;
            var ev=fx.Showdown.BigEvent;
            int remain=(fx.Showdown.EventUntil-state.Tick+49)/50;
            string title=Loc.BigEventTitle(ev)+"  ·  "+Loc.BigEventShortHint(ev);
            int bg=ev==BigEventKind.TeamBuilding?0x36280c:ev==BigEventKind.FireDrill?0x4f1816:0x211142;
            int accent=ev==BigEventKind.TeamBuilding?Gold:ev==BigEventKind.FireDrill?0xff793b:0xff408c;
            double width=Math.Min(W-2*Left-480,388);
            double x=Mid-width*.5;
            double y=Top+(Warning?(fx.IncidentFloor==player.Floor?74:44):0)+extraOffset;
            double slide=!options.ReducedMotion && state.Tick-fx.Showdown.EventAt<14?
                -14*Math.Pow(1-(state.Tick-fx.Showdown.EventAt)/14.0,2):0;
            Glass(x,y+slide,width,30,bg,10,.92,accent);
            Type(title,x+14,y+slide+15,13,accent,0,limit:width-66);
            Type(remain+"s",x+width-12,y+slide+15,14,White,1);
            return 36;
        }

        private bool DirectorBanner(int offset)
        {
            var dir=fx.Showdown.Director;
            if(fx.Showdown.DirectorFloor!=player.Floor || !dir.Alive || dir.Maximum<=0) return false;
            bool ready=dir.Attack!=Strike.Waiting;
            int tone=RivalCostume.Accent[(int)Role.Director];
            bool hit=dir.HitAt!=0 && state.Tick-dir.HitAt<8;
            string tip=dir.Stunned>state.Tick?Loc.T("STUNNED!","定身中！"):
                dir.Attack==Strike.Laser?Loc.T("3x LASER!","三联激光！"):
                dir.Attack==Strike.Audit?Loc.T("SHOCKWAVE!","审计冲击波！"):
                Loc.T("BOSS · +200 COINS","打跑爆 200 币");
            double width=Math.Min(W-2*Left-480,388);
            double x=Mid-width*.5,y=Top+(Warning?(fx.IncidentFloor==player.Floor?74:44):0)+offset;
            Glass(x,y,width,48,ready?0x521030:0x13243e,12,.94,Gold);
            Disk(x+24,y+24,14,ready?tone:0x274166);
            Arrow(x+24,y+24,PlayHints.Direction(player,dir.Position),.88,ready?Deep:Gold);
            Type("★ "+Loc.RoleName(Role.Director),x+46,y+16,16,Gold,0,limit:175);
            Type(tip,x+width-12,y+16,13,ready?Gold:Paper,1,limit:155);
            double w=(width-58)/Math.Max(1.0,dir.Maximum);
            for(int i=0;i<dir.Maximum;++i)
                Box(x+46+i*w,y+30,Math.Max(2,w-2.5),7,i<dir.Health?(hit?White:tone):0x412e4f,3);
            if(ready) Box(x+46,y+40,(width-60)*Math.Min(1,Math.Max(0,(dir.ImpactAt-state.Tick)/
                (double)Manager.Duration(dir.Attack))),3.5,Gold,1.8);
            return true;
        }

        private bool FightBanner(int offset=0)
        {
            if(fx.Showdown==null) return false;
            var room=fx.Showdown.Floor(player.Floor);
            if(fx.Showdown.Kit(slot).RailAt!=0) return false;
            if(DirectorBanner(offset)) return true;
            int id=MainThreat(room);
            if(id<0) return false;
            var foe=room.Actor(id);
            Role role=room.Job(id);
            bool chief=id==1;
            bool ready=foe.Attack!=Strike.Waiting;
            int tone=chief?Coral:id==0?Lilac:RivalCostume.Accent[(int)role];
            bool hit=foe.HitAt!=0 && state.Tick-foe.HitAt<8;
            string tip=foe.Stunned>state.Tick?Loc.T("STUNNED!","被打断！"):
                foe.Attack==Strike.Seal && !room.Approved && foe.Aim.DistanceTo(fx.Tower.Map(player.Floor).Annex.Form)<1.43?
                    Loc.T("STEP OUT NOW!","快跑出红圈！"):
                id>1?Loc.RoleShortTip(role):
                foe.Attack==Strike.Report?Loc.T("SNAPPING PHOTO!","正在拍照！"):
                foe.Attack==Strike.Seal?Loc.T("OVERTIME STAMP!","盖加班章！"):
                foe.Attack==Strike.Pie?Loc.T("INCOMING PIE!","扔大饼！"):
                chief && room.Applause(state.Tick)?Loc.T("SHIELDED","护驾中"):
                chief && foe.Health*2<=foe.Maximum?Loc.T("ENRAGED · 3x PIE","发火 · 三连饼"):
                Loc.T("RMB to shoot","右键还击");
            double width=Math.Min(W-2*Left-480,368);
            double x=Mid-width*.5,y=Top+(Warning?(fx.IncidentFloor==player.Floor?74:44):0)+offset;
            Glass(x,y,width,46,ready?0x46162b:Deep,12,.90,tone);
            Disk(x+23,y+23,13,ready?tone:0x2b4a54);
            Arrow(x+23,y+23,PlayHints.Direction(player,foe.Position),.84,ready?Deep:tone);
            Type(Loc.RoleName(role),x+44,y+15,16,tone,0,limit:155);
            Type(tip,x+width-12,y+15,13,ready?Gold:Paper,1,limit:160);
            double w=(width-56)/foe.Maximum;
            for(int i=0;i<foe.Maximum;++i)
                Box(x+44+i*w,y+29,Math.Max(2,w-3),7,i<foe.Health?(hit?White:tone):0x633f4d,3);
            if(ready) Box(x+44,y+39,(width-58)*Math.Min(1,Math.Max(0,(foe.ImpactAt-state.Tick)/
                (double)Manager.Duration(foe.Attack))),3.5,Gold,1.8);
            return true;
        }
    }
}
