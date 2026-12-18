using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private const int Coral=0xff846d,Lilac=0xe6bfff;
        private static readonly string[] GunUse={"纸团 · 还能帮队友解围","订书机 · 按一次连发三钉",
            "公章重炮 · 炸开一片","碎纸喷筒 · 近身散射","黄金甩锅 · 飞出去还能打回来"};
        private static readonly string[] WearUse={"","疾行跑鞋 · 跑得更快","铁饭碗工牌 · 自动挡一次","快拆手套 · 开火更快"};
        private static readonly string[] ToolUse={"","胶带 · 朝前铺条加速带","回弹盾 · 同层反弹攻击","遥控器 · 招来最近的空闲同事","特浓咖啡 · 同层解围加速"};
        private static readonly string[] FeatureUse={"碰到巡回餐盘，附近队友一起加速","把同事滑进分拣口，直达绿梯前",
            "踩月亮，让本层反派睡 6 秒","在讲台站定，召集同事去绿梯","带同事入镜，全层获得反弹盾","踩开风道，送滑椅直奔绿梯"};

        private static string FeatureUseFor(int number)
        {
            int dept=StampBook.Department(number);
            if(dept>=0) return FeatureUse[dept];
            if(number==1) return "踩过漂移充电桩，移速与推车瞬间充能加速";
            if(number==28) return "把同事滑进中庭跨层滑道，直降下一层绿梯前";
            if(number==50) return "踩开停机坪螺旋桨气流，顺风滑送直奔绿梯";
            return "触发本层特色机关";
        }

        private string UpdateLine(StaffKit k)
        {
            switch(k.Story)
            {
                case Bulletin.CalledBoss:return "老板来了 · 红圈一锁定就跑开";
                case Bulletin.Approved:return "老板已批准全员下班！侧门开了 · 加速 8 秒";
                case Bulletin.Shortcut:return "黄金甩锅代签成功！侧门开了 · 加速 8 秒";
                case Bulletin.Rail:return "摄影滑轨出发 · 穿过暗室直达绿梯前";
                case Bulletin.Alight:return "到站了 · 送进绿梯，停稳 1 秒";
                case Bulletin.RivalDown:return "少了一个绊脚石！";
                case Bulletin.Bait:return "他连废稿都要抢功！";
                case Bulletin.PassBack:return "甩锅成功 · 砸到自己人了";
                case Bulletin.Asleep:return "带薪睡神吹泡泡 · 追兵睡着了";
                case Bulletin.Hide:return "社恐钻进纸箱 · 老板暂时看不见你";
                case Bulletin.FakeWork:return "摸鱼高手装忙 · 老板收手了";
                case Bulletin.Confused:return "路痴走反了！快去拉住他";
                case Bulletin.Camera:return "摄像头拍到你了 · 右键可以打掉它";
                case Bulletin.Dash:return "被卷王撞到了！下次往旁边躲";
                case Bulletin.Archive:
                    int dept=StampBook.Department(fx.Showdown.Floor(player.Floor).Number);
                    if(dept<0) return "发现绝密档案 · 顺走摸鱼币奖金！";
                    int file=17+dept;
                    return StampBook.Title(file)+"  ·  "+StampBook.Note(file);
                case Bulletin.Jackpot:return "捡到黄金甩锅！右键扔出去，回程还能打";
                case Bulletin.Armory:return GunUse[(int)k.Weapon];
                case Bulletin.Equipped:return WearUse[(int)k.Wear];
                case Bulletin.Found:return ToolUse[(int)k.Item];
                case Bulletin.BagFull:return "道具栏已满 · 按 G 用掉手里的";
                case Bulletin.NoSpace:return "胶带还在 · 找一条 4 米长的空路";
                case Bulletin.NoTarget:return "遥控器还在 · 本层没有空闲同事";
                case Bulletin.Placed:return "传送带铺好 · 把椅子滑上去";
                case Bulletin.Guard:return "回弹盾 · 同层队友一起挡 8 秒";
                case Bulletin.Call:return "遥控成功 · 同事正坐着椅子赶来";
                case Bulletin.Rush:return "咖啡续命 · 同层队友加速 8 秒";
                case Bulletin.Secret:return "文件柜打开了！进暗室找装备";
                case Bulletin.Banquet:return "吃到夜宵 · 附近队友一起加速";
                case Bulletin.Return:return "快递已发出 · 绿梯旁签收";
                case Bulletin.Nap:return "带薪午休 · 反派睡着了";
                case Bulletin.Dismiss:return "一键散会 · 空闲同事去绿梯集合";
                case Bulletin.Live:return "同框成功 · 同层全员反弹攻击";
                case Bulletin.Gust:return "风道启动 · 椅子往中间滑";
                case Bulletin.Hit:return "被加班缠住了 · 队友可射击解围";
                case Bulletin.Reported:return "遭到举报 · 小心画饼老板";
                case Bulletin.Blocked:return "铁饭碗工牌挡住了！";
                case Bulletin.Rescued:return "解围成功 · 恢复速度";
                case Bulletin.Interrupt:return "打断了！";
                case Bulletin.SnitchDown:return "告密精溜了 · 全层解除减速";
                case Bulletin.ChiefDown:return k.Has(StampBook.Boss)?"老板溜了 · 全层加速":"老板跑了！快去捡他的黄金甩锅";
                case Bulletin.ChairHit:return "连椅带人 · 命中反派";
                case Bulletin.NoWeapon:return "按住 Tab 找武器 · 靠近就捡";
                case Bulletin.NoWear:return "到后排找黄黑地标 · 暗室藏着装备";
                case Bulletin.NoTool:return "去绿梯前或暗室捡道具";
                case Bulletin.Miss:return "前面有遮挡";
                case Bulletin.Rebound:return "原路奉还！反弹成功";
                case Bulletin.BuyMod:return "售货机改装入手！武器火力升级";
                case Bulletin.BuyMobility:return "售货机机动改装！滑椅推车起飞";
                case Bulletin.BuySupply:return "应急大补给到手！装备状态已就位";
                case Bulletin.NoCoins:return "摸鱼币不足 · 送人、打反派或开暗室赚币";
                case Bulletin.ComboStun:return "组合解锁 · 定身枪！命中原地定身";
                case Bulletin.ComboPan:return "组合解锁 · 连续反弹神锅！弹射追击";
                case Bulletin.ComboChair:return "组合解锁 · 火箭座椅！高速喷射撞飞";
                case Bulletin.ComboCart:return "组合解锁 · 喷射推车！Shift/G 灭火漂移";
                case Bulletin.JetBoost:return "灭火器喷射加速！后方泡沫让追兵打滑";
                case Bulletin.DriftPad:return "漂移充电桩充能！移速与推车瞬间加速";
                case Bulletin.ChuteSend:return "中庭跨层滑道启动！同事直降下一层";
                case Bulletin.ChuteDrop:return "跨层空降！楼上滑来的同事抵达绿梯前";
                case Bulletin.RotorWind:return "停机坪螺旋桨强风！顺风滑送直奔绿梯";
                case Bulletin.CrossHelp:return "跨层支援成功！摸鱼币奖励到账";
                case Bulletin.EventParty:return "突发事件 · 全员紧急团建！赚币 ×1.5";
                case Bulletin.EventDrill:return "突发事件 · 全楼消防演习！蓝梯极速换层";
                case Bulletin.EventAudit:return "突发事件 · 年终突击检查！KPI 总监空降";
                case Bulletin.DirectorIn:return "KPI 总监空降本层！躲避三联激光与红圈";
                case Bulletin.DirectorDown:return "击退 KPI 总监！爆出 200 摸鱼币与改装大奖";
                case Bulletin.AuditLaser:return "被 KPI 激光扫中！注意躲开红紫光束";
                case Bulletin.AuditWave:return "KPI 审计冲击波！快撤出紫金警示圈";
                case Bulletin.Taped:return "胶带定身命中！反派已被五花大绑";
            }
            return "";
        }

        // A new entry uses the same corner as the delivery receipt. Let a
        // delivery or a cart load take priority over a cosmetic award.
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
            string label=promoted?"新称号 · "+StampBook.Grade(StampBook.Level(local.AlbumMask)):
                fresh==1?"新章 · "+StampBook.Title(entry):"新收集  +"+fresh+" 枚";
            double x=Left,y=Top+72;
            if(!options.ReducedMotion && age<12) x-=15*Math.Pow(1-age/12.0,2);
            Plate(x,y,191,59,Deep,13,.92);
            Box(x+8,y+10,4,39,Gold,2);
            Type(label,x+21,y+18,18,Gold,0,limit:164);
            Key("B",x+33,y+41,25,18,Paper);
            Type("收藏册",x+51,y+41,15,Paper,0);
            Type(count+" / "+StampBook.Count,x+177,y+41,16,White,1);
        }

        private void ShiftTools()
        {
            var k=fx.Showdown.Kit(slot);
            var room=fx.Showdown.Floor(player.Floor);
            bool playingOnline=local!=null && local.Room!=null;
            bool busy=state.VoteRemaining>0 || state.HoldTicks>0 || player.RecoveryTicks>0 || voteNotice.Length>0;
            BigEventOverlay();
            CoinsAndMods(k);
            if(!busy)
            {
                double eventH=BigEventBanner(centerFeedback?48:0);
                bool fightShown=FightBanner((centerFeedback?48:0)+(int)eventH);
                FloorComedy(room,fightShown,eventH);
            }
            if(!playingOnline || (!local.Room.ExitHeld && local.Room.DepartureNotice.Length==0))
            {
                double offset=playingOnline?(state.Connected.Count<=2?55:89)+(state.ExtraTicks>0?42:0):0;
                ToolCard(k,Right-191,H-Top-93-offset);
            }
            if(k.HitAt>0 && state.Tick-k.HitAt<10)
                for(int n=0;n<4;++n)
                {
                    At(Mid,H*.5,Math.PI*(.25+n*.5));
                    Stroke(11,0,20,0,5,Deep,.82);
                    Stroke(11,0,20,0,3,Gold);
                    Back();
                }
            if(!busy) Advice(k,room);
            if(!busy && !Driving && player.Position.DistanceTo(fx.Tower.Map(player.Floor).Annex.Vending)<=AnnexPlan.VendingRadius)
                VendingBar(k);
        }

        private void CoinsAndMods(StaffKit k)
        {
            double x=Left+199, y=Top+4;
            bool beside=Mid-215>=x+100;
            if(!beside) { x=Left; y=Top+68; }
            string coins=k.Coins+" 币";
            double cw=Math.Max(92,Width(coins,18)+38);
            Plate(x,y,cw,32,Deep,11,.92);
            Disk(x+17,y+16,9,Gold);
            Disk(x+17,y+16,5,0xc97614);
            Type(coins,x+31,y+16,18,Gold,0,limit:cw-36);
            if(k.Mods==ComboMod.None) return;
            double mx=x, my=y+36;
            ComboMod[] all={ComboMod.StunStapler,ComboMod.RicochetPan,ComboMod.RocketChair,ComboMod.JetCart};
            string[] names={"定身","弹锅","火箭","喷车"};
            int[] hues={0x63f5ff,Gold,0xff8e42,0x59ffd1};
            for(int i=0;i<all.Length;++i)
            {
                if(!k.HasMod(all[i])) continue;
                Plate(mx,my,42,22,0x143849,7,.94);
                Box(mx+2,my+2,38,2,hues[i],1);
                Type(names[i],mx+21,my+12,13,hues[i]);
                mx+=46;
            }
        }

        private void VendingBar(StaffKit k)
        {
            double baseY=H-Top-(bottomPrimaryDrawn && bottomToastDrawn?174:bottomPrimaryDrawn || bottomToastDrawn?122:78);
            vendingDrawn=true;
            vendingTopY=baseY-34;
            double slotW=176, gap=10, totalW=slotW*3+gap*2;
            double x0=Mid-totalW*.5;
            Plate(x0,baseY-34,totalW,28,0x0d3847,10,.94);
            Type("自动售货机  ·  当前 "+k.Coins+" 摸鱼币",Mid,baseY-20,16,Gold,limit:totalW-24);
            string[] keys={"3","4","5"};
            string[] titles={"武器改装","滑椅·推车改装","应急大补给"};
            int[] prices={80,70,50};
            int[] accents={0x63f5ff,0xffa042,Green};
            for(int i=0;i<3;++i)
            {
                double sx=x0+i*(slotW+gap);
                bool afford=k.Coins>=prices[i];
                double alpha=afford?.95:.56;
                Plate(sx,baseY,slotW,46,afford?0x113647:Deep,11,alpha);
                if(afford) Box(sx+6,baseY+3,slotW-12,3,accents[i],1.5);
                Key(keys[i],sx+22,baseY+24,25,21,afford?accents[i]:0x637a80,afford?Ink:Paper);
                Type(titles[i],sx+40,baseY+17,15,afford?White:0x8fa4aa,0,limit:slotW-46);
                Type(prices[i]+" 币"+(afford?" · 按 "+keys[i]:" · 币不足"),sx+40,baseY+35,13,afford?Gold:0x7d9298,0,limit:slotW-46);
            }
        }

        private void ToolCard(StaffKit k,double x,double y)
        {
            Plate(x,y,191,83,Deep,13,.92);
            int weapon=k.Weapon==Weapon.Stapler?Blue:k.Weapon==Weapon.Cannon?Coral:k.Weapon==Weapon.Shredder?Lilac:k.Weapon==Weapon.Pan?Gold:White;
            Key("1",x+22,y+15,24,19,weapon);
            Type(StampBook.Title(StampBook.Gun(k.Weapon)),x+43,y+16,16,weapon,0,limit:93);
            Type(Driving?"—":hand!=null?"滑椅":"右键",x+160,y+16,15,Driving?0x7d989d:hand==null?Paper:Gold);
            if(k.ReadyAt>state.Tick)
                Box(x+43,y+26,134*(k.ReadyAt-state.Tick)/Math.Max(1.0,k.ReadyAt-k.FiredAt),2,weapon);
            Key("2",x+22,y+40,24,19,Lilac);
            bool wear=k.Wear!=Workwear.None;
            Type(wear?StampBook.Title(3+(int)k.Wear):"暗室找装备",x+43,y+41,16,wear?Lilac:0xb1c8cc,0,limit:130);
            Key("G",x+22,y+65,24,19,Gold);
            bool tool=k.Item!=Supply.None;
            Type(tool?StampBook.Title(6+(int)k.Item):"绿梯前找道具",x+43,y+66,16,tool?Gold:0xb1c8cc,0,limit:137);
            if(k.Wear==Workwear.Badge)
                Type(k.ArmorReady>state.Tick?((k.ArmorReady-state.Tick+49)/50)+"秒":"可挡",x+160,y+41,15,Green);
            if(tool) Type("使用",x+161,y+66,15,Paper);
        }

        private void Advice(StaffKit k,DepartmentState room)
        {
            if(bottomToastDrawn) return;
            int age=state.Tick-k.StoryAt;
            var map=fx.Tower.Map(player.Floor);
            var at=map.Annex;
            int visited=local==null?0:local.FloorSince;
            bool news=k.StoryAt>0 && k.StoryAt>=visited && age>=0 && age<(k.Story==Bulletin.Interrupt?40:k.Story==Bulletin.Archive||k.Story==Bulletin.Jackpot?166:98);
            string message=news?UpdateLine(k):"";
            int accent=Green;
            bool guide=false;
            if(k.Hurt(state.Tick))
            {
                message=(k.Story==Bulletin.Reported?"被告密了":"加班减速")+"   "+((k.SlowUntil-state.Tick+49)/50)+
                    " 秒"+(state.Connected.Count>1?"  ·  队友开火可解围":"  ·  还可以还击");
                accent=Coral;
            }
            else if(k.Recovering(state.Tick) && (message.Length==0 || k.Story==Bulletin.Hit || k.Story==Bulletin.Reported))
            {
                message="挣脱了！短暂免疫减速";
                accent=Green;
            }
            else if(message.Length==0)
            {
                if(room.Prize(state.Tick) && !k.Has(StampBook.Boss) && state.Tick-room.Boss.OutAt<370)
                {
                    guide=true;
                    message="黄金甩锅   "+(int)Math.Ceiling(player.Position.DistanceTo(room.Boss.Position))+" 米";
                    accent=Gold;
                }
                else if(k.GuardUntil>state.Tick || k.RushUntil>state.Tick)
                {
                    bool shield=k.GuardUntil>state.Tick;
                    int remain=(shield?k.GuardUntil:k.RushUntil)-state.Tick;
                    message=(shield?"反弹护盾":"加速中")+"  "+((remain+49)/50)+" 秒";
                    accent=shield?Blue:Green;
                }
                else if(hand==null && room.Ready(state.Tick) &&
                    player.Position.DistanceTo(at.Feature(state.Tick))<3.6)
                {
                    message=FeatureUseFor(map.Number);
                    accent=Paper;
                }
                else if((room.WeaponMask&(1<<slot))==0 && state.Tick-visited<185 && hand==null)
                {
                    guide=true;
                    message="靠近捡武器   "+(int)Math.Ceiling(player.Position.DistanceTo(at.Armory))+" 米";
                    accent=Blue;
                }
                else if(!room.Found && player.Position.Y>22 && Math.Abs(player.Position.X-at.HiddenDoor.X)<10)
                {
                    message="黄黑地标旁的文件柜有点可疑……";
                    accent=Gold;
                }
            }
            if(GuideToLeave(k,room,map,ref message,ref accent)) guide=false;
            if(message.Length==0) return;
            bottomToastDrawn=true;
            double width=Math.Min(W-2*Left-414,Width(message,18)+(guide?68:40));
            double y=bottomPrimaryDrawn?H-Top-103:H-Top-49;
            Plate(Mid-width*.5,y-18,width,36,Deep,12,.90);
            if(guide) Arrow(Mid-width*.5+22,y,PlayHints.Direction(player,accent==Gold?room.Boss.Position:at.Armory),.85,accent);
            Type(message,Mid+(guide?12:0),y,18,accent,limit:width-(guide?45:20));
        }

        private void BigEventOverlay()
        {
            if(fx.Showdown==null || !fx.Showdown.EventActive(state.Tick)) return;
            var ev=fx.Showdown.BigEvent;
            double pulse=options.ReducedMotion?.62:.48+.34*Math.Sin(state.Tick*.14);
            if(ev==BigEventKind.TeamBuilding)
            {
                double a=.08+.04*pulse;
                Box(0,0,W,16,0xffd452,0,a);
                Box(0,H-16,W,16,0xffd452,0,a);
                for(int i=0;i<10;++i)
                {
                    double cx=(i<5?Left+20+i*36:Right-20-(i-5)*36);
                    double cy=Top+74+((i*37+(options.ReducedMotion?0:state.Tick*2))%68);
                    int col=i%3==0?Gold:i%3==1?Green:0xff82b0;
                    Disk(cx,cy,3.5,col,.45);
                }
            }
            else if(ev==BigEventKind.FireDrill)
            {
                double a=.11*pulse;
                Box(0,0,22,H,0xff472d,0,a);
                Box(W-22,0,22,H,0xff472d,0,a);
                Box(0,0,W,12,0xffa638,0,a*.85);
            }
            else if(ev==BigEventKind.YearEndAudit)
            {
                double a=.14;
                Box(0,0,26,H,0x3c1b6e,0,a);
                Box(W-26,0,26,H,0x3c1b6e,0,a);
                Box(0,0,W,14,0xff2e76,0,a*.65);
                Box(0,H-14,W,14,0x3c1b6e,0,a);
            }
        }

        private double BigEventBanner(double extraOffset)
        {
            if(fx.Showdown==null || !fx.Showdown.EventActive(state.Tick)) return 0;
            var ev=fx.Showdown.BigEvent;
            int remain=(fx.Showdown.EventUntil-state.Tick+49)/50;
            string title=OfficeComedy.BigEventTitle(ev);
            string hint=OfficeComedy.BigEventHint(ev);
            int bg=ev==BigEventKind.TeamBuilding?0x3b2c0d:ev==BigEventKind.FireDrill?0x571b18:0x241347;
            int accent=ev==BigEventKind.TeamBuilding?Gold:ev==BigEventKind.FireDrill?0xff793b:0xff408c;
            double width=Math.Min(W-2*Left-430,432);
            double x=Mid-width*.5;
            double y=Top+(Warning?(fx.IncidentFloor==player.Floor?86:52):0)+extraOffset;
            double slide=!options.ReducedMotion && state.Tick-fx.Showdown.EventAt<14?
                -18*Math.Pow(1-(state.Tick-fx.Showdown.EventAt)/14.0,2):0;
            Plate(x,y+slide,width,48,bg,12,.95);
            Box(x+8,y+slide+3,width-16,3,accent,1.5);
            Type(title,x+16,y+slide+17,16,accent,0,limit:width-88);
            Type(remain+" 秒",x+width-14,y+slide+17,16,White,1);
            Type(hint,Mid,y+slide+36,14,Paper,limit:width-24);
            return 54;
        }

        private bool DirectorBanner(int offset)
        {
            var dir=fx.Showdown.Director;
            if(fx.Showdown.DirectorFloor!=player.Floor || !dir.Alive || dir.Maximum<=0) return false;
            bool ready=dir.Attack!=Strike.Waiting;
            int tone=RivalCostume.Accent[(int)Role.Director];
            bool hit=dir.HitAt!=0 && state.Tick-dir.HitAt<8;
            string tip=dir.Stunned>state.Tick?"总监被定身！趁机猛攻":
                dir.Attack==Strike.Laser?"三联激光！快向两侧闪避":
                dir.Attack==Strike.Audit?"KPI 审计冲击波！撤出紫金圈":
                OfficeComedy.Tip(Role.Director);
            double width=Math.Min(W-2*Left-430,420);
            double x=Mid-width*.5,y=Top+(Warning?(fx.IncidentFloor==player.Floor?86:52):0)+offset;
            Plate(x,y,width,60,ready?0x5c1136:0x162742,14,.96);
            Box(x+10,y+2,width-20,3,Gold,1.5);
            Disk(x+29,y+29,17,ready?tone:0x2b456b);
            Arrow(x+29,y+29,PlayHints.Direction(player,dir.Position),1.05,ready?Deep:Gold);
            Type("★ KPI 总监",x+57,y+20,19,Gold,0);
            Type(tip,x+width-14,y+20,16,White,1,limit:width-188);
            double w=(width-70)/Math.Max(1.0,dir.Maximum);
            for(int i=0;i<dir.Maximum;++i)
                Box(x+57+i*w,y+37,Math.Max(2,w-2.5),8,i<dir.Health?(hit?White:tone):0x493556,3);
            if(ready) Box(x+57,y+49,(width-73)*Math.Min(1,Math.Max(0,(dir.ImpactAt-state.Tick)/
                (double)Manager.Duration(dir.Attack))),4,Gold,2);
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
            string tip=foe.Stunned>state.Tick?"被打断了，快走！":
                foe.Attack==Strike.Seal && !room.Approved && foe.Aim.DistanceTo(fx.Tower.Map(player.Floor).Annex.Form)<1.43?
                    "锁定请假单！快跑出红圈":
                id>1?OfficeComedy.Tip(role):
                foe.Attack==Strike.Report?"打小报告！横移或还击":
                foe.Attack==Strike.Seal?"盖加班章！跑出红圈":
                foe.Attack==Strike.Pie?"画大饼！往两边躲":
                chief && room.Applause(state.Tick)?"马屁精护驾中 · 能挡一击":
                chief && foe.Health*2<=foe.Maximum?"发火了 · 留意三连饼":
                hand!=null?(Driving?"先放车，再右键还击":"右键滑椅撞他"):"瞄准后点右键还击";
            double width=Math.Min(W-2*Left-430,402);
            double x=Mid-width*.5,y=Top+(Warning?(fx.IncidentFloor==player.Floor?86:52):0)+offset;
            Plate(x,y,width,58,ready?0x4c1930:Deep,14,.94);
            Disk(x+29,y+27,17,ready?tone:0x35565e);
            Arrow(x+29,y+27,PlayHints.Direction(player,foe.Position),1.05,ready?Deep:tone);
            Type(OfficeComedy.Name(role),x+57,y+19,19,tone,0);
            Type(tip,x+width-14,y+19,17,White,1,limit:width-181);
            double w=(width-70)/foe.Maximum;
            for(int i=0;i<foe.Maximum;++i)
                Box(x+57+i*w,y+35,w-3,8,i<foe.Health?(hit?White:tone):0x724955,3);
            if(ready) Box(x+57,y+48,(width-73)*Math.Min(1,Math.Max(0,(foe.ImpactAt-state.Tick)/
                (double)Manager.Duration(foe.Attack))),4,Gold,2);
            return true;
        }
    }
}
