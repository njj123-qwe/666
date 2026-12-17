using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private static readonly string[] Sets={"武器","装备","道具","部门","暗室","挑战"};
        private static readonly int[] Inks={0x186f94,0x68498e,0x9a580a,0x0d7766,0x944c2d,0xaf3e48};

        // Six rows keep every clue visible while holding one key. No input
        // focus or pause state is needed to read the page during a LAN game.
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
            Type("下班收藏册",92,37,35,White,0);
            int level=StampBook.Level(flow.AlbumMask);
            int ink=level>0?OfficeCast.Enamels[level]:Green;
            Type(StampBook.Grade(level),295,28,21,ink,0);
            Type(level<5?StampBook.Needed(level)+" 枚 · 解锁新手套徽章":"手套徽章已全部解锁",295,53,15,Paper,0);
            int total=StampBook.Size(flow.AlbumMask);
            for(int i=0;i<StampBook.Count;++i)
                Box(514+15*i,33,12,16,i<total?Gold:0x416066,3);
            Type(total+" / "+StampBook.Count,1068,38,32,Gold);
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
                "纪念章自动保存在本机   ·   新一局重新捡装备";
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
    }
}
