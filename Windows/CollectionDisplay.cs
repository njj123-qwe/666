using System;
using System.Drawing;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private static readonly string[] Sets={"武器","装备","道具","部门","暗室","挑战"};
        private static readonly int[] Inks={0x186f94,0x68498e,0x9a580a,0x0d7766,0x944c2d,0xaf3e48};

        private static Rectangle AlbumTabRect(int tab)
        {
            return tab==0?new Rectangle(304,17,208,44):new Rectangle(524,17,242,44);
        }

        private static Rectangle SkinCardRect(int i)
        {
            return new Rectangle(18+(i%3)*390,206+(i/3)*84,376,74);
        }

        private static Rectangle TitleCardRect(int i)
        {
            return new Rectangle(18+(i%3)*390,414+(i/3)*80,376,70);
        }

        // Shared coordinate math with Collection() so mouse clicks always land cleanly.
        internal static bool AlbumHit(int x,int y,int width,int height,int page,out int kind,out int index)
        {
            kind=0; index=-1;
            double scale=Math.Min(Math.Max(1,width)/1248.0,Math.Max(1,height)/704.0);
            double w=width/scale, h=height/scale;
            int lx=(int)(x/scale-(w*.5-596));
            int ly=(int)(y/scale-(h*.5-329));
            for(int t=0;t<2;++t)
            {
                if(AlbumTabRect(t).Contains(lx,ly)) { kind=1; index=t; return true; }
            }
            if(page!=1) return false;
            for(int i=0;i<CareerBook.Skins.Length;++i)
            {
                if(SkinCardRect(i).Contains(lx,ly)) { kind=2; index=i; return true; }
            }
            for(int i=0;i<CareerBook.Titles.Length;++i)
            {
                if(TitleCardRect(i).Contains(lx,ly)) { kind=3; index=i; return true; }
            }
            return false;
        }

        // Six rows keep every clue visible while holding one key. Page 2 opens the
        // Wardrobe & Career tracker for skins, titles, 9 departments and 4 combos.
        internal void Collection(GameFlow flow)
        {
            Begin(Math.Min(G.Width/1248.0,G.Height/704.0));
            Box(0,0,W,H,0x021922,0,.84);
            At(Mid-596,H*.5-329);
            Box(3,8,1192,658,0x051820,24,.76);
            Box(0,0,1192,658,0xe7be82,23);
            Box(0,0,1192,651,Paper,23);
            Box(0,0,1192,78,Ink,22);
            Box(0,52,1192,26,Ink);
            Symbol("badge",53,39,45,Gold);
            Type("下班收藏册",92,37,33,White,0);
            int total=StampBook.Size(flow.AlbumMask);
            var career=flow.Career;
            int avail=career!=null?career.AvailableCoins:0;
            for(int t=0;t<2;++t)
            {
                var r=AlbumTabRect(t);
                bool on=flow.AlbumPage==t;
                Box(r.X,r.Y,r.Width,r.Height,on?Gold:0x1b4e57,12);
                string label=t==0?"[1] 纪念章 ("+total+"/30)":"[2] 工牌衣橱 ("+avail+"币)";
                Type(label,r.X+r.Width*.5,r.Y+r.Height*.5,18,on?Ink:Paper,limit:r.Width-16);
            }
            if(flow.AlbumPage==1 && career!=null)
            {
                WardrobePage(flow,career);
                Back();
                return;
            }
            int level=StampBook.Level(flow.AlbumMask);
            int ink=level>0?OfficeCast.Enamels[level]:Green;
            Type(StampBook.Grade(level),790,28,20,ink,0);
            Type(level<5?StampBook.Needed(level)+" 枚解锁新手套徽章":"手套徽章已全部解锁",790,53,15,Paper,0);
            Type(total+" / "+StampBook.Count,1164,38,29,Gold,1);
            bool inRound=flow.Page!=GamePage.Door;
            int hints=0;
            if(flow.Playing || flow.Page==GamePage.Pause)
            {
                var sim=flow.Session.Simulation;
                var frame=flow.Room==null?null:flow.Room.Frame;
                if(frame!=null && frame.Effects.Showdown!=null)
                    hints=StampBook.OnFloor(frame.Effects.Showdown.Floor(frame.People[flow.Room.Slot].Floor),flow.AlbumMask);
                else if(sim!=null && sim.Effects.Showdown!=null)
                    hints=StampBook.OnFloor(sim.Effects.Showdown.Floor(sim.Player(0).Floor),flow.AlbumMask);
            }
            for(int index=0;index<StampBook.Count;++index)
            {
                int i=index==4?StampBook.Boss:index>4 && index<=StampBook.Boss?index-1:index;
                double x=18+232*(index%5),y=93+83*(index/5);
                bool unlocked=(flow.AlbumMask&(1<<i))!=0;
                bool fresh=inRound && (flow.NewStamps&(1<<i))!=0;
                int group=i<4 || i==StampBook.Boss?0:i<7?1:i<11?2:i<17?3:i<23?4:5;
                bool here=(hints&(1<<i))!=0;
                int accent=Inks[group];
                Box(x,y+3,224,74,0xcfb992,11,.75);
                Box(x,y,224,74,fresh?0xffdd84:unlocked?0xfffefa:here?0xc2eedb:0xeee2ca,11);
                double cx=x+30,cy=y+36;
                if(unlocked)
                {
                    At(cx,cy,-.19);
                    Disk(0,0,23,accent);
                    Arc(0,0,20,1,0,Math.PI*2,White,.94);
                    Check(0,-6,.83,White);
                    Type((index+1).ToString("00"),0,9,13,White);
                    Back();
                }
                else if(here)
                {
                    GoldStar(cx,cy-7,16);
                    Type((index+1).ToString("00"),cx,cy+18,14,Ink);
                }
                else
                {
                    Arc(cx,cy-5,8,3,Math.PI,Math.PI,0x8c8774);
                    Box(cx-12,cy-6,24,21,0x8c8774,5);
                    Type((index+1).ToString("00"),cx,cy+4,13,White);
                }
                Type(StampBook.Title(i),x+58,y+22,19,unlocked||here?Ink:0x605e55,0,limit:111);
                Box(x+175,y+10,41,24,accent,7,unlocked?1:.8);
                Type(Sets[group],x+195,y+22,15,White);
                Type(unlocked?StampBook.Note(i):StampBook.Clue(i),x+58,y+51,16,unlocked?accent:0x655f53,0,bold:false,limit:158);
            }
            for(int i=0;i<67;++i) Box(21+i*17.2,595,10,2,0xd4b68f);
            string save=flow.AlbumUnsaved?"收藏暂存本次运行 · 检查本机存储权限":
                inRound && flow.NewStamps!=0?"金底是本局新章    +"+StampBook.Size(flow.NewStamps)+"    ·    已存到本机":
                "按 1 / 2 或 ← / → 切至工牌衣橱   ·   纪念章自动保存";
            Type(save,30,622,18,flow.AlbumUnsaved?0xa73e32:Ink,0);
            if(hints!=0)
            {
                GoldStar(559,622,12);
                Type("本层线索  "+StampBook.Size(hints)+" 枚",585,622,18,0x0d6255,0);
            }
            if(flow.Playing || (flow.Room!=null && flow.Page==GamePage.Pause))
                Type("计时继续",888,622,18,0xa73e32);
            Type(flow.Client.ToggleOverlays?"再按":"松开",1004,622,19,Ink);
            Key("B",1053,623,35,27,Ink,White);
            Type("收起",1104,622,19,Ink);
            Back();
        }

        private void WardrobePage(GameFlow flow,CareerBook career)
        {
            Type("可用摸鱼币  "+career.AvailableCoins+" 币",1164,29,21,Gold,1);
            Type("累计赚取  "+career.LifetimeCoins+" 币",1164,54,15,Paper,1);

            // Row 1: Career & Exploration Trackers
            double cardW=278, gap=14;
            for(int c=0;c<4;++c)
            {
                double x=18+c*(cardW+gap);
                Box(x,95,cardW,72,0xd5bf99,12,.75);
                Box(x,92,cardW,72,0xfffdf6,12);
            }
            Type("摸鱼币账户",32,112,15,0x645b4f,0);
            Type(career.AvailableCoins+" 币可用",32,140,24,0xb86614,0);
            Type("累计 "+career.LifetimeCoins,282,140,14,0x6d6356,1);

            double x1=18+(cardW+gap);
            Type("九层部门探索",x1+14,112,15,0x645b4f,0);
            Type(career.VisitedFloorCount()+" / "+TowerFloor.Numbers.Count+" 层",x1+cardW-14,112,17,0x0d7766,1);
            for(int fi=0;fi<TowerFloor.Numbers.Count;++fi)
            {
                int num=TowerFloor.Numbers[fi];
                bool seen=(career.VisitedFloorsMask&(1<<fi))!=0;
                double px=x1+12+fi*28;
                Box(px,129,25,24,seen?0x148272:0xe6d9c2,6);
                Type(num==1?"B1":num.ToString("00"),px+12.5,141,11,seen?White:0x8c8172);
            }

            double x2=18+2*(cardW+gap);
            Type("四大改装组合",x2+14,112,15,0x645b4f,0);
            Type(career.DiscoveredModCount()+" / 4 种",x2+cardW-14,112,17,0x186f94,1);
            string[] modTags={"定身","弹锅","火箭","喷车"};
            for(int mi=0;mi<4;++mi)
            {
                bool found=(career.DiscoveredModsMask&(1<<mi))!=0;
                double px=x2+14+mi*63;
                Box(px,129,58,24,found?0x1b6d91:0xe6d9c2,6);
                Type(modTags[mi],px+29,141,13,found?White:0x8c8172);
            }

            double x3=18+3*(cardW+gap);
            Type("累计下班业绩",x3+14,112,15,0x645b4f,0);
            Type("送达 "+career.TotalDelivered+"  ·  批假 "+career.TotalApprovals,x3+14,136,15,Ink,0,limit:250);
            Type("击退 KPI 总监 "+career.TotalDirectors+" 次",x3+14,154,14,0x9e3529,0,limit:250);

            // Row 2: 6 Clickable Glove Skins
            Type("第一人称手套皮肤  ·  点击购买或立即装备（3D 手套实时换色）",22,186,18,Ink,0);
            for(int i=0;i<CareerBook.Skins.Length;++i)
            {
                var r=SkinCardRect(i);
                var skin=CareerBook.Skins[i];
                bool unlocked=(career.UnlockedSkinsMask&(1<<i))!=0;
                bool equipped=career.EquippedSkin==i;
                bool afford=career.AvailableCoins>=skin.Cost;
                Box(r.X,r.Y+3,r.Width,r.Height,0xcfb992,11,.75);
                Box(r.X,r.Y,r.Width,r.Height,equipped?0xd6f7ea:unlocked?0xfffefa:0xeee2ca,11);
                if(equipped) Box(r.X,r.Y,6,r.Height,0x109476,3);
                // Live 3-color glove & sleeve swatch
                Box(r.X+14,r.Y+12,50,50,Ink,10);
                Box(r.X+17,r.Y+15,44,24,skin.Primary,7);
                Box(r.X+17,r.Y+37,44,10,skin.Secondary,3);
                Box(r.X+17,r.Y+47,44,12,skin.Cuff,4);
                Type(skin.Name,r.X+78,r.Y+26,19,Ink,0,limit:174);
                Type(equipped?"当前 3D 手套已装备":unlocked?"已拥有 · 点击立即切换":"售货机与业绩币解锁",
                    r.X+78,r.Y+51,14,equipped?0x0d7766:0x665e52,0,bold:false,limit:174);
                int pillBg=equipped?0x0e876e:unlocked?0x226875:afford?Gold:0xcabca4;
                int pillFg=equipped||unlocked?White:afford?Ink:0x665e52;
                string btn=equipped?"已装备":unlocked?"点击装备":skin.Cost+" 币";
                Box(r.X+r.Width-106,r.Y+20,94,34,pillBg,9);
                Type(btn,r.X+r.Width-59,r.Y+37,15,pillFg);
            }

            // Row 3: 6 Clickable Bonus Titles
            Type("工牌荣誉称号  ·  点击购买或切换佩戴（主菜单与结算单展示）",22,394,18,Ink,0);
            for(int i=0;i<CareerBook.Titles.Length;++i)
            {
                var r=TitleCardRect(i);
                var title=CareerBook.Titles[i];
                bool unlocked=(career.UnlockedTitlesMask&(1<<i))!=0;
                bool equipped=career.EquippedTitle==i && unlocked;
                bool afford=career.AvailableCoins>=title.Cost;
                Box(r.X,r.Y+3,r.Width,r.Height,0xcfb992,11,.75);
                Box(r.X,r.Y,r.Width,r.Height,equipped?0xfff0be:unlocked?0xfffefa:0xeee2ca,11);
                if(equipped) Box(r.X,r.Y,6,r.Height,Gold,3);
                if(equipped || unlocked) GoldStar(r.X+34,r.Y+35,equipped?15:11);
                else
                {
                    Arc(r.X+34,r.Y+30,7,3,Math.PI,Math.PI,0x8c8774);
                    Box(r.X+23,r.Y+30,22,19,0x8c8774,5);
                }
                Type(title.Name,r.X+64,r.Y+25,19,Ink,0,limit:185);
                Type(equipped?"佩戴中 · 再点可卸下":unlocked?"已解锁 · 点击佩戴":"业绩币兑换称号",
                    r.X+64,r.Y+49,14,equipped?0x9a580a:0x665e52,0,bold:false,limit:185);
                int pillBg=equipped?0xb86614:unlocked?0x226875:afford?Gold:0xcabca4;
                int pillFg=equipped||unlocked?White:afford?Ink:0x665e52;
                string btn=equipped?"已佩戴":unlocked?"点击佩戴":title.Cost+" 币";
                Box(r.X+r.Width-106,r.Y+18,94,34,pillBg,9);
                Type(btn,r.X+r.Width-59,r.Y+35,15,pillFg);
            }

            for(int i=0;i<67;++i) Box(21+i*17.2,595,10,2,0xd4b68f);
            string foot=!string.IsNullOrEmpty(flow.WardrobeNotice)?flow.WardrobeNotice:
                career.Unsaved?"衣橱暂存本次运行 · 请检查存储权限":
                "点击任意皮肤或称号即可购买/装备   ·   按 1 / ← 返回纪念章";
            Type(foot,30,622,18,!string.IsNullOrEmpty(flow.WardrobeNotice)?0x0d6b5c:Ink,0,limit:920);
            Type(flow.Client.ToggleOverlays?"再按":"松开",1004,622,19,Ink);
            Key("B",1053,623,35,27,Ink,White);
            Type("收起",1104,622,19,Ink);
        }
    }
}
