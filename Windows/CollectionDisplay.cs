using System;
using System.Drawing;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private static readonly int[] Inks={0x186f94,0x68498e,0x9a580a,0x0d7766,0x944c2d,0xaf3e48};

        private static Rectangle AlbumCloseRect()
        {
            return new Rectangle(1140,20,36,36);
        }

        private static Rectangle AlbumTabRect(int tab)
        {
            if(tab==0) return new Rectangle(290,17,166,44);
            if(tab==1) return new Rectangle(464,17,166,44);
            return new Rectangle(638,17,166,44);
        }

        private static Rectangle SkinCardRect(int i)
        {
            return new Rectangle(18+(i%3)*390,206+(i/3)*84,376,74);
        }

        private static Rectangle TitleCardRect(int i)
        {
            return new Rectangle(18+(i%3)*390,414+(i/3)*80,376,70);
        }

        private static Rectangle HeadgearCardRect(int i)
        {
            return new Rectangle(18+i*160,156,152,86);
        }

        private static Rectangle CartCardRect(int i)
        {
            return new Rectangle(18+i*200,272,192,86);
        }

        private static Rectangle PerkCardRect(int i)
        {
            return new Rectangle(18+i*160,390,152,188);
        }

        internal static Rectangle WardrobeStageRect()
        {
            return new Rectangle(826,88,348,490);
        }

        internal static bool AlbumHit(int x,int y,int width,int height,int page,out int kind,out int index)
        {
            kind=0; index=-1;
            double scale=Math.Min(Math.Max(1,width)/1248.0,Math.Max(1,height)/704.0);
            double w=width/scale, h=height/scale;
            int lx=(int)(x/scale-(w*.5-596));
            int ly=(int)(y/scale-(h*.5-329));
            if(AlbumCloseRect().Contains(lx,ly)) { kind=7; index=0; return true; }
            for(int t=0;t<3;++t)
            {
                if(AlbumTabRect(t).Contains(lx,ly)) { kind=1; index=t; return true; }
            }
            if(page==1)
            {
                for(int i=0;i<CareerBook.Skins.Length;++i)
                    if(SkinCardRect(i).Contains(lx,ly)) { kind=2; index=i; return true; }
                for(int i=0;i<CareerBook.Titles.Length;++i)
                    if(TitleCardRect(i).Contains(lx,ly)) { kind=3; index=i; return true; }
            }
            else if(page==2)
            {
                for(int i=0;i<CareerBook.Headgears.Length;++i)
                    if(HeadgearCardRect(i).Contains(lx,ly)) { kind=4; index=i; return true; }
                for(int i=0;i<CareerBook.CartSkins.Length;++i)
                    if(CartCardRect(i).Contains(lx,ly)) { kind=5; index=i; return true; }
                for(int i=0;i<CareerBook.Perks.Length;++i)
                    if(PerkCardRect(i).Contains(lx,ly)) { kind=6; index=i; return true; }
            }
            return false;
        }

        internal void Collection(GameFlow flow)
        {
            Loc.Sync(flow.Client);
            Begin(Math.Min(G.Width/1248.0,G.Height/704.0));
            Box(0,0,W,H,0x021922,0,.84);
            At(Mid-596,H*.5-329);
            Box(3,8,1192,658,0x051820,24,.76);
            Box(0,0,1192,658,0xe7be82,23);
            Box(0,0,1192,651,Paper,23);
            Box(0,0,1192,78,Ink,22);
            Box(0,52,1192,26,Ink);
            Symbol("badge",50,39,40,Gold);
            Type(Loc.T("COLLECTION","下班收藏册"),84,38,26,White,0,limit:194);
            int total=StampBook.Size(flow.AlbumMask);
            var career=flow.Career;
            int avail=career!=null?career.AvailableCoins:0;
            for(int t=0;t<3;++t)
            {
                var r=AlbumTabRect(t);
                bool on=flow.AlbumPage==t;
                Box(r.X,r.Y,r.Width,r.Height,on?Gold:0x1b4e57,12);
                string label=t==0
                    ?Loc.T("[1] Stamps ("+total+")","[1] 纪念章 ("+total+")")
                    :t==1
                    ?Loc.T("[2] Gloves","[2] 手套称号")
                    :Loc.T("[3] Gear & Perks","[3] 装扮与天赋");
                Type(label,r.X+r.Width*.5,r.Y+r.Height*.5,15,on?Ink:White,limit:r.Width-12);
            }
            // Crisp top-right [×] close button so mouse users never need to hold [B]
            var closeR=AlbumCloseRect();
            Box(closeR.X,closeR.Y,closeR.Width,closeR.Height,0x274c56,10);
            Type("×",closeR.X+closeR.Width*.5,closeR.Y+closeR.Height*.5-1,22,Paper);
            if(flow.AlbumPage==1 && career!=null)
            {
                WardrobePage(flow,career);
                Back();
                return;
            }
            if(flow.AlbumPage==2 && career!=null)
            {
                GearAndCartPage(flow,career);
                Back();
                return;
            }
            int level=StampBook.Level(flow.AlbumMask);
            int ink=level>0?OfficeCast.Enamels[level]:Green;
            Type(Loc.StampGrade(level),818,28,18,ink,0,limit:220);
            Type(level<5?Loc.T(StampBook.Needed(level)+" stamps to next badge",StampBook.Needed(level)+" 枚解锁新手套徽章")
                :Loc.T("All glove badges unlocked!","手套徽章已全部解锁"),818,53,13,Paper,0,bold:false,limit:230);
            Type(total+" / "+StampBook.Count,1124,38,26,Gold,1);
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
                double cx=x+28,cy=y+36;
                if(unlocked)
                {
                    At(cx,cy,-.19);
                    Disk(0,0,21,accent);
                    Arc(0,0,18,1,0,Math.PI*2,White,.94);
                    Check(0,-5,.78,White);
                    Type((index+1).ToString("00"),0,9,12,White);
                    Back();
                }
                else if(here)
                {
                    GoldStar(cx,cy-6,15);
                    Type((index+1).ToString("00"),cx,cy+17,13,Ink);
                }
                else
                {
                    Arc(cx,cy-5,7,2.8,Math.PI,Math.PI,0x8c8774);
                    Box(cx-11,cy-6,22,19,0x8c8774,5);
                    Type((index+1).ToString("00"),cx,cy+4,12,White);
                }
                Type(Loc.StampTitle(i),x+55,y+22,16,unlocked||here?Ink:0x605e55,0,limit:110);
                Box(x+170,y+10,46,22,accent,6,unlocked?1:.8);
                Type(Loc.StampSet(group),x+193,y+21,12,White);
                Type(unlocked?Loc.StampNote(i):Loc.StampClue(i),x+55,y+50,13,unlocked?accent:0x655f53,0,bold:false,limit:161);
            }
            for(int i=0;i<67;++i) Box(21+i*17.2,595,10,2,0xd4b68f);
            string save=flow.AlbumUnsaved?Loc.T("Temporary this session — check save folder permissions","收藏暂存本次运行 · 检查本机存储权限"):
                inRound && flow.NewStamps!=0?Loc.T("Gold = new this shift (+"+StampBook.Size(flow.NewStamps)+") · Auto-saved","金底是本局新章  +"+StampBook.Size(flow.NewStamps)+"  ·  已存本机"):
                Loc.T("[1] / [2] / [3] Switch tabs · Stamps save automatically","按 1 / 2 / 3 切换页签 · 纪念章自动保存");
            Type(save,30,622,16,flow.AlbumUnsaved?0xa73e32:Ink,0,bold:false);
            if(hints!=0)
            {
                GoldStar(564,622,11);
                Type(Loc.T("On this floor: ","本层线索 ")+StampBook.Size(hints),588,622,16,0x0d6255,0);
            }
            if(flow.Playing || (flow.Room!=null && flow.Page==GamePage.Pause))
                Type(Loc.T("Timer Live","计时继续"),888,622,16,0xa73e32);
            Type(flow.Client.ToggleOverlays?Loc.T("Press","再按"):Loc.T("Release","松开"),998,622,16,Ink,bold:false);
            Key("B",1053,623,32,25,Ink,White);
            Type(Loc.T("Close","收起"),1104,622,16,Ink,bold:false);
            Back();
        }

        private void WardrobePage(GameFlow flow,CareerBook career)
        {
            Type(Loc.T("COINS  ","可用摸鱼币  ")+career.AvailableCoins,1124,29,19,Gold,1);
            Type(Loc.T("Lifetime ","累计赚取 ")+career.LifetimeCoins,1124,53,12.5,Paper,1,bold:false);

            double cardW=278, gap=14;
            for(int c=0;c<4;++c)
            {
                double x=18+c*(cardW+gap);
                Box(x,95,cardW,72,0xd5bf99,12,.75);
                Box(x,92,cardW,72,0xfffdf6,12);
            }
            Type(Loc.T("COIN BANK","摸鱼币账户"),32,111,13,0x645b4f,0);
            Type(career.AvailableCoins+Loc.T(" coins"," 币"),32,139,23,0xb86614,0);
            Type(Loc.T("Total ","累计 ")+career.LifetimeCoins,282,140,13,0x6d6356,1,bold:false);

            double x1=18+(cardW+gap);
            Type(Loc.T("DEPARTMENTS","九层部门探索"),x1+14,111,13,0x645b4f,0);
            Type(career.VisitedFloorCount()+" / "+TowerFloor.Numbers.Count,x1+cardW-14,111,16,0x0d7766,1);
            for(int fi=0;fi<TowerFloor.Numbers.Count;++fi)
            {
                int num=TowerFloor.Numbers[fi];
                bool seen=(career.VisitedFloorsMask&(1<<fi))!=0;
                double px=x1+12+fi*28;
                Box(px,129,25,24,seen?0x148272:0xe6d9c2,6);
                Type(num==1?"B1":num.ToString("00"),px+12.5,141,11,seen?White:0x8c8172);
            }

            double x2=18+2*(cardW+gap);
            Type(Loc.T("COMBO MODS","四大改装组合"),x2+14,111,13,0x645b4f,0);
            Type(career.DiscoveredModCount()+" / 4",x2+cardW-14,111,16,0x186f94,1);
            ComboMod[] modOrder={ComboMod.StunStapler,ComboMod.RicochetPan,ComboMod.RocketChair,ComboMod.JetCart};
            int[] modHues={0x1b8fa8,0xc47e11,0xd45b23,0x138c76};
            for(int mi=0;mi<4;++mi)
            {
                bool got=(career.DiscoveredModsMask&(1<<mi))!=0;
                double px=x2+12+mi*64;
                Box(px,129,59,24,got?modHues[mi]:0xe6d9c2,6);
                Type(Loc.ModShort(modOrder[mi]),px+29.5,141,11,got?White:0x8c8172);
            }

            double x3=18+3*(cardW+gap);
            Type(Loc.T("CAREER STATS","累计业绩"),x3+14,111,13,0x645b4f,0);
            Type(Loc.T("Saved ","送达 ")+career.TotalDelivered+"  ·  "+Loc.T("PTO ","批假 ")+career.TotalApprovals,
                x3+14,132,14,Ink,0,limit:cardW-24);
            Type(Loc.T("KPI Directors KO'd: ","击退 KPI 总监 ")+career.TotalDirectors,
                x3+14,152,13,0x9e3529,0,bold:false,limit:cardW-24);

            // Row 2: 6 First-Person 3D Glove Skins (clean uncluttered cards — no repetitive boilerplate)
            Type(Loc.T("3D GLOVE SKINS  ·  Click to unlock or equip","第一人称 3D 手套皮肤  ·  点击解锁或实时换色"),
                20,188,16,Ink,0);
            for(int i=0;i<CareerBook.Skins.Length;++i)
            {
                var skin=CareerBook.Skins[i];
                var r=SkinCardRect(i);
                bool unlocked=(career.UnlockedSkinsMask&(1<<i))!=0;
                bool equipped=career.EquippedSkin==i;
                bool afford=career.AvailableCoins>=skin.Cost;
                Box(r.X,r.Y+3,r.Width,r.Height,0xd1ba93,12,.78);
                Box(r.X,r.Y,r.Width,r.Height,equipped?0xd6f7eb:unlocked?0xfffefb:0xeee2ca,12);
                if(equipped) Box(r.X,r.Y,5,r.Height,0x0e8772,3);
                Box(r.X+14,r.Y+12,48,50,Ink,10);
                Box(r.X+17,r.Y+15,42,20,skin.Primary,7);
                Box(r.X+17,r.Y+35,42,10,skin.Secondary,3);
                Box(r.X+17,r.Y+45,42,14,skin.Cuff,4);
                Type(Loc.SkinName(i),r.X+74,r.Y+27,18,Ink,0,limit:184);
                string sub=equipped?Loc.T("Equipped","当前装备"):unlocked?Loc.T("Unlocked","已解锁"):Loc.T("Locked","未解锁");
                Type(sub,r.X+74,r.Y+51,13,equipped?0x0d7a66:0x786d5f,0,bold:false,limit:184);
                int btnBg=equipped?0x11826e:unlocked?0x265b63:afford?Gold:0xd8cbb2;
                int btnFg=equipped||unlocked?White:afford?Ink:0x7c7163;
                string btnText=equipped?Loc.T("ACTIVE","已装备"):unlocked?Loc.T("EQUIP","换上"):skin.Cost.ToString();
                Box(r.Right-100,r.Y+19,88,36,btnBg,9);
                Type(btnText,r.Right-56,r.Y+37,15,btnFg,limit:80);
            }

            // Row 3: 6 Bonus Titles
            Type(Loc.T("BADGE TITLES  ·  Shown on Menu & Results","工牌荣誉称号  ·  主菜单与结算单展示"),
                20,396,16,Ink,0);
            for(int i=0;i<CareerBook.Titles.Length;++i)
            {
                var t=CareerBook.Titles[i];
                var r=TitleCardRect(i);
                bool unlocked=(career.UnlockedTitlesMask&(1<<i))!=0;
                bool equipped=career.EquippedTitle==i;
                bool afford=career.AvailableCoins>=t.Cost;
                Box(r.X,r.Y+3,r.Width,r.Height,0xd1ba93,12,.78);
                Box(r.X,r.Y,r.Width,r.Height,equipped?0xfff1bf:unlocked?0xfffefb:0xeee2ca,12);
                if(equipped) Box(r.X,r.Y,5,r.Height,0xd98a1e,3);
                if(unlocked) GoldStar(r.X+31,r.Y+35,12);
                else
                {
                    Arc(r.X+31,r.Y+30,6.5,2.5,Math.PI,Math.PI,0x8c8774);
                    Box(r.X+22,r.Y+29,18,16,0x8c8774,4);
                }
                Type(Loc.TitleName(i),r.X+56,r.Y+25,18,unlocked?Ink:0x686055,0,limit:196);
                Type(equipped?Loc.T("Active on badge","正在佩戴"):unlocked?Loc.T("Click to toggle","点击佩戴或卸下"):Loc.T("Career title","荣誉称号"),
                    r.X+56,r.Y+48,13,equipped?0xa85f10:0x786d5f,0,bold:false,limit:196);
                int btnBg=equipped?0xc97b12:unlocked?0x265b63:afford?Gold:0xd8cbb2;
                int btnFg=equipped||unlocked?White:afford?Ink:0x7c7163;
                string btnText=equipped?Loc.T("ACTIVE","佩戴中"):unlocked?Loc.T("EQUIP","佩戴"):t.Cost.ToString();
                Box(r.Right-100,r.Y+17,88,36,btnBg,9);
                Type(btnText,r.Right-56,r.Y+35,15,btnFg,limit:80);
            }

            for(int i=0;i<67;++i) Box(21+i*17.2,595,10,2,0xd4b68f);
            string foot=!string.IsNullOrEmpty(flow.WardrobeNotice)?flow.WardrobeNotice
                :career.Unsaved?Loc.T("Career save unavailable — check storage permissions","生涯存档暂不可写 · 检查本机存储权限")
                :Loc.T("[1] Stamps · [2] Gloves & Titles · [3] 3D Headgear & Cart Skins","[1] 纪念章 · [2] 手套与称号 · [3] 3D 头饰与推车涂装");
            Type(foot,30,622,16,career.Unsaved?0xa73e32:Ink,0,bold:false,limit:920);
            Type(flow.Client.ToggleOverlays?Loc.T("Press","再按"):Loc.T("Release","松开"),998,622,16,Ink,bold:false);
            Key("B",1053,623,32,25,Ink,White);
            Type(Loc.T("Close","收起"),1104,622,16,Ink,bold:false);
        }

        private void GearAndCartPage(GameFlow flow,CareerBook career)
        {
            Type(Loc.T("COINS  ","可用摸鱼币  ")+career.AvailableCoins,1124,29,19,Gold,1);
            Type(Loc.T("Lifetime ","累计赚取 ")+career.LifetimeCoins,1124,53,12.5,Paper,1,bold:false);

            // Compact Left-Column Loadout Summary Banner
            Box(18,90,794,42,0xd5bf99,11,.75);
            Box(18,88,794,42,0xfffdf6,11);
            Type(Loc.T("LOADOUT: ","当前出装：")+Loc.HeadgearName(career.EquippedHeadgear)+" · "+
                Loc.CartSkinName(career.EquippedCart)+" · ★ "+Loc.PerkName(career.EquippedPerk),
                32,109,14.5,Ink,0,limit:766);

            // Right-Column LIVE 3D Studio Turntable Frame (real 3D viewport overlaid cleanly by GameScreen!)
            var stage=WardrobeStageRect();
            Box(stage.X,stage.Y+4,stage.Width,stage.Height,0xbca57f,16,.75);
            Box(stage.X,stage.Y,stage.Width,stage.Height,0x0b1f2c,16);
            Box(stage.X+4,stage.Y+4,stage.Width-8,stage.Height-8,0x0f2b3a,13);
            Box(stage.X+4,stage.Y+4,stage.Width-8,34,0x143848,11);
            Box(stage.X+14,stage.Y+36,stage.Width-28,2,Gold,1,.85);
            Type(Loc.T("★ LIVE 3D SHOWCASE","★ 3D 实时试衣间"),stage.X+stage.Width*.5,stage.Y+21,14,Gold);
            // Bottom studio readout strip beneath the 3D turntable viewport
            Box(stage.X+12,stage.Bottom-62,stage.Width-24,50,0x081620,10,.92);
            Type(Loc.HeadgearName(career.EquippedHeadgear)+"  +  "+Loc.CartSkinName(career.EquippedCart),
                stage.X+stage.Width*.5,stage.Bottom-44,13.5,White,limit:stage.Width-36);
            Type(Loc.T("Glove: ","手套：")+Loc.SkinName(career.EquippedSkin)+"  ·  ★ "+Loc.PerkName(career.EquippedPerk),
                stage.X+stage.Width*.5,stage.Bottom-23,12,0x7df9ff,bold:false,limit:stage.Width-36);

            // Row 1: 5 3D Crew Headgear Accessories (clean compact row on left)
            Type(Loc.T("3D CREW HEADGEAR","3D 角色头饰"),20,144,14.5,Ink,0);
            for(int i=0;i<CareerBook.Headgears.Length;++i)
            {
                var item=CareerBook.Headgears[i];
                var r=HeadgearCardRect(i);
                bool unlocked=(career.UnlockedHeadgearMask&(1<<i))!=0;
                bool equipped=career.EquippedHeadgear==i;
                bool afford=career.AvailableCoins>=item.Cost;
                Box(r.X,r.Y+3,r.Width,r.Height,0xd1ba93,10,.78);
                Box(r.X,r.Y,r.Width,r.Height,equipped?0xd6f7eb:unlocked?0xfffefb:0xeee2ca,10);
                if(equipped) Box(r.X,r.Y,4,r.Height,0x0e8772,2);
                Box(r.X+8,r.Y+10,24,24,Ink,6);
                Box(r.X+10,r.Y+12,20,11,item.Primary,3);
                Box(r.X+12,r.Y+24,16,6,item.Accent,2);
                Type(Loc.HeadgearName(i),r.X+38,r.Y+22,12.5,Ink,0,limit:r.Width-44);
                int btnBg=equipped?0x11826e:unlocked?0x265b63:afford?Gold:0xd8cbb2;
                int btnFg=equipped||unlocked?White:afford?Ink:0x7c7163;
                string btnText=equipped?Loc.T("ACTIVE","佩戴中"):unlocked?Loc.T("EQUIP","戴上"):item.Cost+Loc.T("c"," 币");
                Box(r.X+8,r.Bottom-30,r.Width-16,23,btnBg,6);
                Type(btnText,r.X+r.Width*.5,r.Bottom-18.5,12,btnFg,limit:r.Width-22);
            }

            // Row 2: 4 3D Cart Paint Skins
            Type(Loc.T("3D CART PAINT SKINS","3D 推车涂装"),20,260,14.5,Ink,0);
            for(int i=0;i<CareerBook.CartSkins.Length;++i)
            {
                var sk=CareerBook.CartSkins[i];
                var r=CartCardRect(i);
                bool unlocked=(career.UnlockedCartMask&(1<<i))!=0;
                bool equipped=career.EquippedCart==i;
                bool afford=career.AvailableCoins>=sk.Cost;
                Box(r.X,r.Y+3,r.Width,r.Height,0xd1ba93,10,.78);
                Box(r.X,r.Y,r.Width,r.Height,equipped?0xfff1bf:unlocked?0xfffefb:0xeee2ca,10);
                if(equipped) Box(r.X,r.Y,4,r.Height,0xd98a1e,2);
                Box(r.X+10,r.Y+10,34,26,Ink,6);
                Box(r.X+12,r.Y+12,30,10,sk.Primary,3);
                Box(r.X+12,r.Y+23,30,5,sk.Accent,2);
                Box(r.X+14,r.Y+29,26,4,sk.Glow,2);
                Type(Loc.CartSkinName(i),r.X+50,r.Y+23,13,Ink,0,limit:r.Width-56);
                int btnBg=equipped?0xc97b12:unlocked?0x265b63:afford?Gold:0xd8cbb2;
                int btnFg=equipped||unlocked?White:afford?Ink:0x7c7163;
                string btnText=equipped?Loc.T("ACTIVE","已换装"):unlocked?Loc.T("EQUIP","换上"):sk.Cost+Loc.T("c"," 币");
                Box(r.X+10,r.Bottom-30,r.Width-20,23,btnBg,6);
                Type(btnText,r.X+r.Width*.5,r.Bottom-18.5,12,btnFg,limit:r.Width-26);
            }

            // Row 3: 5 Workplace Perk Loadouts (Gameplay-changing passive builds!)
            Type(Loc.T("WORKPLACE PERK LOADOUT  ·  Active passive skill!","职场人设天赋流派  ·  局内直接生效的被动技能！"),
                20,376,14.5,0x9a3412,0);
            for(int i=0;i<CareerBook.Perks.Length;++i)
            {
                var pk=CareerBook.Perks[i];
                var r=PerkCardRect(i);
                bool unlocked=(career.UnlockedPerksMask&(1<<i))!=0;
                bool equipped=career.EquippedPerk==i;
                bool afford=career.AvailableCoins>=pk.Cost;
                Box(r.X,r.Y+3,r.Width,r.Height,0xd1ba93,11,.78);
                Box(r.X,r.Y,r.Width,r.Height,equipped?0xffeec2:unlocked?0xfffefb:0xeee2ca,11);
                Box(r.X,r.Y,r.Width,5,pk.Accent,2);
                if(equipped) Box(r.X,r.Y,4,r.Height,pk.Accent,2);
                Disk(r.X+20,r.Y+28,11,pk.Accent);
                Type(i==0?"★":i.ToString(),r.X+20,r.Y+28,11,White);
                Type(Loc.PerkName(i),r.X+36,r.Y+28,13,Ink,0,limit:r.Width-42);
                string desc=Loc.PerkDesc(i);
                int sep=desc.IndexOf(" · ",StringComparison.Ordinal);
                if(sep>0)
                {
                    Type(desc.Substring(0,sep),r.X+10,r.Y+66,11.5,0x334155,0,bold:false,limit:r.Width-18);
                    Type(desc.Substring(sep+3),r.X+10,r.Y+90,11.5,pk.Accent,0,limit:r.Width-18);
                }
                else Type(desc,r.X+10,r.Y+76,11.5,0x334155,0,bold:false,limit:r.Width-18);
                int btnBg=equipped?pk.Accent:unlocked?0x265b63:afford?Gold:0xd8cbb2;
                int btnFg=equipped||unlocked?White:afford?Ink:0x7c7163;
                string btnText=equipped?Loc.T("ACTIVE","生效中"):unlocked?Loc.T("EQUIP","装备"):pk.Cost+Loc.T("c"," 币");
                Box(r.X+8,r.Bottom-34,r.Width-16,26,btnBg,7);
                Type(btnText,r.X+r.Width*.5,r.Bottom-21,12,btnFg,limit:r.Width-22);
            }

            for(int i=0;i<67;++i) Box(21+i*17.2,595,10,2,0xd4b68f);
            string foot=!string.IsNullOrEmpty(flow.WardrobeNotice)?flow.WardrobeNotice
                :Loc.T("Click any Headgear, Cart Skin or Workplace Perk to unlock & equip immediately!",
                    "点击任意 3D 头饰、推车涂装或职场天赋，即刻用摸鱼币解锁并带入下一局！");
            Type(foot,30,622,16,Ink,0,bold:false,limit:920);
            Type(flow.Client.ToggleOverlays?Loc.T("Press","再按"):Loc.T("Release","松开"),998,622,16,Ink,bold:false);
            Key("B",1053,623,32,25,Ink,White);
            Type(Loc.T("Close","收起"),1104,622,16,Ink,bold:false);
        }
    }
}
