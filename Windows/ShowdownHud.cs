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
            if(!busy)
            {
                bool fightShown=FightBanner(centerFeedback?48:0);
                FloorComedy(room,fightShown);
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

        private bool FightBanner(int offset=0)
        {
            if(fx.Showdown==null) return false;
            var room=fx.Showdown.Floor(player.Floor);
            if(fx.Showdown.Kit(slot).RailAt!=0) return false;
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
