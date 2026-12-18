using System;
using System.Drawing;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class MenuDisplay : SignPainter
    {
        private readonly Canvas3D.Texture logo;
        private MenuLayout layout;
        private GameFlow flow;
        private double time;
        private static readonly string[] OptionNames={
            "水平视野","鼠标灵敏度","抓取方式","减少动态","音量","静音","字幕",
            "反转 Y 轴","地图与图鉴按键","无边框全屏","垂直同步","抗锯齿"
        };

        internal MenuDisplay(Canvas3D g,Canvas3D.Texture logo):base(g) {this.logo=logo;}

        internal void Paint(GameFlow game,MenuLayout grid)
        {
            layout=grid;
            flow=game;
            time=flow.Settings.ReducedMotion?0:game.Seconds;
            Begin(layout.Scale);
            bool door=game.Page==GamePage.Door || game.Page==GamePage.Reopen;
            if(!door) G.Rect(0,0,W,H,0x051f2a,.68);
            At(layout.X,layout.Y);
            switch(game.Page)
            {
                case GamePage.Door:
                case GamePage.Reopen: Door();break;
                case GamePage.Settings: Settings();break;
                case GamePage.Pause: Pause();break;
                case GamePage.Results: Results();break;
                default: LanMenu();break;
            }
            Back();
        }

        private void Door()
        {
            // Gate the background shimmer and floating specks independently
            // of the camera. The keyboard focus remains perfectly stationary.
            for(int i=0;i<35;i++)
            {
                double x=(i*149%1248)+9*Math.Sin(i+time*.44);
                double y=(i*101%680)+16*Math.Cos(i*.53+time*.64);
                if(x>520 && x<1000)
                    Disk(x,y,i%3==0?2:1,0xffeba1,.39+.24*Math.Cos(i+time));
            }
            At(68,45+3*Math.Sin(time*1.72));
            // Wheels and swept trolley deck beneath the heavy lettering.
            At(99,327,-.074);
            foreach(int x in new[]{71,320})
            {
                Box(x-10,-12,20,25,Ink,3);
                Disk(x,15,17,Paper); Disk(x,15,14,Ink);Disk(x,15,6,0x45b2a1);
            }
            Box(-17,-18,395,29,Paper,14);
            Box(-13,-15,387,23,Ink,11);
            Box(-7,-8,369,8,Green,4);
            Back();
            for(int i=0;i<3;i++)
            {
                At(12-i*4,208+i*22,-.084);
                Box(0,-6,139-i*21,14,Ink,7);
                Box(4,-3,120-i*21,7,i==1?Gold:Paper,3);
                Back();
            }
            At(455,64,.165);
            Disk(0,0,45,Paper);Disk(0,0,41,Ink);Disk(0,0,33,Gold);Disk(0,0,27,Paper);
            Stroke(0,0,0,-23,5,Ink);Stroke(0,0,0,17,6,Ink);Disk(0,0,5,Orange);
            Box(-6,-46,12,10,Ink,3); Box(-12,-54,24,10,Ink,3);Box(-9,-54,18,6,Orange,2);
            Back();
            G.Image(logo,0,0,550,348);
            Back();
            if(flow.Tower)
            {
                At(841,245,-.048);
                Box(-159,-45,321,103,Deep,13,.44);
                Box(-162,-50,324,100,Ink,13);
                Box(-157,-45,314,90,Paper,10);
                Disk(-144,-31,5,0xba9360);
                Disk(144,-31,5,0xba9360);
                Type("每局随机抽四层",0,-14,31,Ink);
                Type("想先接谁，都听你的",0,21,19,0x23615d);
                Back();
            }
            if(flow.Page==GamePage.Reopen)
            {
                Box(171,428,321,58,Ink,16);
                Type("下一班，准备开门",331,456,24,Gold);
                return;
            }
            if(flow.Tower)
            {
                At(836,356,-.048);
                Box(-144,-23,288,50,Deep,13,.4);
                Box(-144,-26,288,49,Deep,13,.97);
                Key("B",-92,-2,32,27,Gold);
                Type(flow.Client.ToggleOverlays?"按键":"按住",-124,-2,15,Paper);
                Type("下班收藏册",-10,-2,20,White);
                Type(StampBook.Size(flow.AlbumMask)+" / 30",94,-2,19,Gold);
                int grade=StampBook.Level(flow.AlbumMask);
                string equippedTitle=flow.Career!=null?flow.Career.ActiveTitleOrNull():null;
                if(!string.IsNullOrEmpty(equippedTitle))
                {
                    Box(-94,25,188,30,Ink,10);
                    Type("★ "+equippedTitle,0,40,17,Gold,limit:174);
                }
                else if(grade>0)
                {
                    Box(-79,25,158,30,Ink,10);
                    Type(StampBook.Grade(grade),0,40,17,OfficeCast.Enamels[grade]);
                }
                Back();
            }
            if(flow.Tower && !flow.PracticeOnly)
            {
                At(836,472,-.048);
                Box(-159,-36,324,85,Deep,13,.44);
                Box(-162,-41,324,84,Ink,12);
                Box(-157,-36,314,74,flow.OnLesson?0xffefac:0xffd06a,9);
                Key("V",-119,-3,42,38,Ink,Paper);
                Type("骗老板批假",24,-11,25,Ink);
                Type("直播间练习  ·  不计纪录",24,16,16,0x68401f);
                Back();

                At(836,574,-.048);
                Box(-159,-34,324,80,Deep,13,.44);
                Box(-162,-39,324,78,Ink,12);
                Box(-157,-34,314,68,flow.OnExploreCard?0xa8f9e4:0x4ce3be,9);
                Key("X",-119,-2,42,36,Ink,Paper);
                Type("自由探索",24,-10,24,Ink);
                Type("九层全开  ·  无限时漫游",24,15,16,0x114942);
                Back();
            }
            Button(0,flow.PracticeOnly?"单人练习":"一人下班","play",true);
            Button(1,"一起玩","team");
            Button(2,"设置","settings");
            Button(3,"退出","exit");
            Box(127,650,412,42,Deep,18,.86);
            string note=flow.Notice.Length>0?flow.Notice:flow.SaveFailed?"设置只在本次运行中生效":
                flow.PracticeOnly?"班表缺失或损坏，请重新完整解压":
                flow.Tower?"WASD 移动   鼠标转向   局内 Esc 看玩法":"WASD 移动     鼠标转向     Esc 菜单";
            Type(note,333,671,18,flow.Notice.Length>0?Gold:Paper,limit:384);
        }

        private void Button(int id,string text,string icon,bool main=false)
        {
            var b=layout.Item(id);
            bool focus=id==flow.Selection;
            double nudge=focus && flow.Pressing?4:0;
            double x=b.X,y=b.Y+nudge,w=b.Width,h=b.Height;
            bool small=w<215;
            int face=focus?Gold:Paper;
            int edge=focus?0xd4641b:0xbb9268;
            if(focus)
            {
                Box(x-7,y-7,w+14,h+19,Deep,23,.9);
                Box(x-5,y-5,w+10,h+15,White,20);
            }
            Box(x-2,y-2,w+4,h+10,Deep,17);
            Box(x,y+5-nudge,w,h,edge,15);
            Box(x,y,w,h,face,15);
            Box(x+12,y+2,w-24,3,White,1,.54);
            double center=x+w/2;
            if(main && !small)
            {
                Symbol(icon,x+39,y+h/2,31,Ink);
                Type(text,center-19,y+h/2-1,31,Ink,limit:w-138);
                Key("Enter",x+w-52,y+h/2-1,71,33,Ink,White);
            }
            else
            {
                double t=small?24:25;
                double group=Width(text,t)+39;
                Symbol(icon,center-group/2+12,y+h/2,28,Ink);
                Type(text,center+19,y+h/2-1,t,Ink,limit:w-54);
            }
            if(focus)
            {
                double a=x-21-3*Math.Sin(time*5);
                Tri(a-12,y+h/2-14,a+7,y+h/2,a-12,y+h/2+14,Deep);
                Tri(a-10,y+h/2-10,a+4,y+h/2,a-10,y+h/2+10,Gold);
            }
        }

        private void PaperSheet(double x,double y,double w,double h,int stripe)
        {
            Box(x+8,y+12,w,h,Deep,26,.42);
            Box(x,y+6,w,h,0xc99c6b,25);
            Box(x,y,w,h,Paper,25);
            Box(x,y,w,97,stripe,25);
            Box(x,y+68,w,29,stripe);
            for(int i=0;i<10;i++)
            {
                double u=x+w-152+i*13;
                Stroke(u,y+92,u+34,y+19,6,Paper,.069);
            }
            Box(x+w/2-46,y+12,92,11,Deep,6,.83);
            Box(x+w/2-44,y+19,88,3,White,1,.26);
        }

        private void Pause()
        {
            if(flow.Tower) PaperSheet(389,21,502,677,Ink);
            else PaperSheet(389,110,502,485,Ink);
            bool online=flow.Room!=null;
            Type(online?"联机菜单":"暂停一下",640,flow.Tower?77:167,34,White);
            if(flow.Tower)
            {
                string grip=flow.Settings.TapMode?"点左键拖人，再点放下或装车":"按住左键拖人，松开放下或装车";
                Type(grip,640,150,20,Ink);
                Type("右键扔纸团或开火   ·   拖人时右键滑送",640,185,20,0x087162);
                string hold=flow.Client.ToggleOverlays?"按 ":"按住 ";
                Type(hold+"Tab 看图和性格   ·   蓝梯按 F 换楼",640,217,19,0x175b86);
                Type("站请假单，红圈一锁就跑   ·   直播间按 E 搭滑轨",640,552,18,0x9b4332);
                Type("1/2 换装 · G 道具 · 3/4/5 售货机 · Shift 喷射 · "+hold+"B 收藏册",640,595,17,Ink,limit:470);
                Type("空格刹车   ·   长按 R 扶正   ·   绿梯停稳 1 秒送达",640,625,18,Ink);
                Type(online?"达标后房主在绿梯长按 E 收工，队友按 Q 取消":
                    "达标后在绿梯面板长按 E 收工，也能继续接人",640,659,18,0x087162);
            }
            string vote=online?flow.Room.MenuVote:"";
            Type(vote.Length>0?vote:online?"联机时，倒计时仍会继续":"时间停住了，准备好再走。",640,flow.Tower?261:252,20,Ink,bold:false);
            Button(0,"继续","play",true);
            Button(1,"设置","settings");
            Button(2,"回门外","back");
            Type(online?(flow.Room.IsHost?"房主离开将解散房间":"回门外将离开房间"):"Esc 继续    ·    回门外会结束本局",640,561,17,0x476665);
        }

        private void Settings()
        {
            PaperSheet(285,27,710,633,Ink);
            Type("设置",326,84,33,White,0);
            for(int t=0;t<2;++t)
            {
                var r=MenuLayout.SettingsTabRect(t);
                bool activeTab=flow.SettingsTab==t;
                Box(r.X,r.Y,r.Width,r.Height,activeTab?Gold:0x1b4f56,11);
                Type(t==0?"基础":"画面与操作",r.X+r.Width*.5,r.Y+r.Height*.5,19,activeTab?Ink:Paper);
            }
            Type("方向键调整  Esc 返回",962,84,16,Paper,1);
            var p=flow.Settings;
            var c=flow.Client;
            int start=flow.SettingsTab==0?0:7;
            int end=flow.SettingsTab==0?7:12;
            for(int i=start;i<end;i++)
            {
                var b=layout.Item(i);
                bool on=flow.Selection==i;
                int fg=on?Paper:Ink;
                double y=b.Y+b.Height*.5;
                if(on)
                {
                    Box(b.X,b.Y,b.Width,b.Height,Ink,12);
                    Tri(b.X+12,y-8,b.X+22,y,b.X+12,y+8,Gold);
                }
                else Box(b.X+24,b.Bottom,b.Width-48,1,0xd1bb93);
                Type(OptionNames[i],355,y,21,fg,0);
                if(i==0 || i==1 || i==4)
                {
                    int value=i==0?p.HorizontalFov:i==1?p.Sensitivity:p.Volume;
                    double fraction=i==0?(value-75)/30.0:i==1?(value-25)/225.0:value/100.0;
                    double w=MenuLayout.BarWidth,x=MenuLayout.BarX;
                    Box(x,y-4,w,8,on?0x427170:0xe2c69a,4);
                    Box(x,y-4,w*fraction,8,on?Gold:Teal,4);
                    Disk(x+w*fraction,y,10,on?Gold:Teal);
                    Disk(x+w*fraction,y,4,White);
                    Type(value+(i==0?"°":"%"),897,y,21,fg);
                    Tri(x-34,y,x-24,y-7,x-24,y+7,fg);
                    Tri(x+w+34,y,x+w+24,y-7,x+w+24,y+7,fg);
                }
                else if(i==11)
                {
                    string quality=c.MsaaSamples==0?"关":c.MsaaSamples+"×";
                    bool pendingRestart=c.MsaaSamples!=flow.ActiveMsaa;
                    if(pendingRestart) Type("重启生效",735,y,16,on?Gold:0x9b4332,1);
                    Tri(765,y,775,y-7,775,y+7,fg);
                    Type(quality,835,y,21,fg);
                    Tri(905,y,895,y-7,895,y+7,fg);
                }
                else
                {
                    bool toggle=i==2?p.TapMode:i==3?p.ReducedMotion:i==5?p.Muted:i==6?p.Subtitles:
                        i==7?c.InvertY:i==8?c.ToggleOverlays:i==9?c.BorderlessFullscreen:c.VSync;
                    string label=i==2?(toggle?"点按切换":"按住拖动"):
                        i==8?(toggle?"按键切换":"按住显示"):toggle?"开":"关";
                    if(i==9) Type("Alt+Enter / F11",775,y,15,on?Paper:0x476665,1);
                    Type(label,842,y,20,fg,1);
                    Box(870,y-14,57,28,toggle?0x10867c:0x728785,14);
                    Disk(884+(toggle?29:0),y,10,toggle?Green:White);
                }
            }
            if(flow.SettingsTab==1)
                Type("向下或点击页签可在「基础」与「画面与操作」之间切换",640,498,16,0x476665);
            Button(12,"恢复默认","repeat");
            Button(13,"完成","back");
            string vote=flow.Room==null?"":flow.Room.MenuVote;
            Type(vote.Length>0?vote:flow.Tower?"右键攻击或滑送   ·   1 / 2 换装   ·   G 道具   ·   B 收藏册":
                "左键抓放    ·    空格刹车    ·    E 互动    ·    长按 R 扶正推车",640,636,
                vote.Length>0?20:17,0x375955);
        }

        private static string Time(int ticks)
        {
            return (ticks/3000).ToString("00")+":"+(ticks/50%60).ToString("00")+"."+(ticks%50*2).ToString("00");
        }

        private void Results()
        {
            var r=flow.Summary;
            var best=flow.Best;
            int color=r.Passed?0x087162:0x803c37;
            PaperSheet(280,44,720,603,color);
            Type(flow.FreeExplore?"九层自由探索    /    漫游手记":
                flow.Tower?"四层随机局    /    下班打卡单":"十六楼    /    下班打卡单",326,103,26,White,0);
            string activeTitle=flow.Career!=null?flow.Career.ActiveTitleOrNull():null;
            if(flow.Tower && !string.IsNullOrEmpty(activeTitle))
                Type("★ "+activeTitle,326,68,16,Gold,0,limit:260);
            if(flow.Tower)
            {
                Key("B",694,103,34,27,Gold);
                string delta=flow.AlbumUnsaved?"仅本次运行":flow.NewStamps!=0?"本局 +"+StampBook.Size(flow.NewStamps):"";
                Type("收藏册  "+StampBook.Size(flow.AlbumMask)+" / 30    "+delta,728,103,18,Paper,0,limit:223);
            }
            Type(flow.FreeExplore?"探索收工！":r.Passed?r.Delivered==r.Total?"全员下班！":"准点收工！":"时间到了",326,197,40,color,0);
            string left=r.Passed?"送达 "+r.Delivered+" 人    ·    目标 "+r.Need+" 人":"送达 "+r.Delivered+" 人，还差 "+(r.Need-r.Delivered)+" 人";
            Type(left,329,248,23,Ink,0);
            if(flow.Tower && !flow.Rehearsal && !flow.FreeExplore && flow.EarnedCoins>0)
            {
                Box(612,230,156,34,Ink,11);
                Box(614,232,152,30,0xffe48c,9);
                Type("本局 +"+flow.EarnedCoins+" 币",690,247,17,Ink,limit:142);
            }
            double appear=Math.Max(0,1-flow.Seconds/.27);
            double scale=flow.Settings.ReducedMotion?1:1+.12*appear*appear;
            At(868,206,-.172,scale);
            int stamp=r.Passed?0xc94123:0x8c4d48;
            Disk(0,0,81,Paper);
            Arc(0,0,74,5,0,Math.PI*2,stamp);
            Arc(0,0,66,2,0,Math.PI*2,stamp);
            Type(flow.Tower?(r.Total-3)+" 人局":"16 F",0,-39,19,stamp);
            Type(r.Passed?"已下班":"未达标",0,-1,31,stamp);
            Stroke(-46,23,46,23,3,stamp);
            if(r.Passed) Check(0,42,1.1,stamp);
            else Type("重试",0,42,17,stamp);
            Back();
            Box(323,298,633,97,0xf5dfb8,15);
            string[] name={"得分","用时","返岗","滑落"};
            string[] value={r.Points.ToString(),Time(r.Ticks),r.Returns+" 次",r.Drops+" 次"};
            double[] at={395,566,741,884};
            for(int i=0;i<4;i++)
            {
                Type(name[i],at[i],322,17,0x526557);
                Type(value[i],at[i],363,27,Ink);
                if(i<3) Box(i==0?465:i==1?668:811,318,2,54,0xd5b98f);
            }
            if(flow.Tower && flow.RoundHighlight!=HighlightKind.None)
            {
                Box(323,406,633,54,Ink,13);
                Box(326,409,627,48,0xffdf7a,11);
                Type(OfficeComedy.HighlightText(flow.RoundHighlight,flow.RoundHighlightCount),
                    640,433,19,Ink,limit:600);
            }
            else
            {
                bool neutral=r.Story=="本班 "+r.Total+" 人";
                Type(neutral?"本班人数":"本班趣事",332,437,19,0x376f66,0);
                Type(neutral?r.Total+" 人出勤":r.Story,457,437,23,Ink,0,limit:490);
            }
            for(int i=0;i<40;i++) Box(327+i*15.65,469,9,2,0xc7ab83);
            bool closed=flow.Room!=null && flow.Room.Closed;
            string line=r.ExtraTicks>0?r.BonusNotice:
                flow.Room!=null && !flow.Room.IsHost?"团队成绩由房主记录":
                flow.Session.Shift.Practice?"练习班 · 不计纪录":
                flow.SaveFailed?"本次成绩未能保存":
                best==null?"下班达标后，记录本班最快时间和最高分":
                "同班最好    "+Time(best.FastestTicks)+"     /     "+best.HighScore+" 分";
            if(flow.Tower)
            {
                bool guest=flow.Room!=null && !flow.Room.IsHost;
                string record=guest?"团队成绩由房主记录":flow.ScoreFailed && best==null?"同人数随机局 · 本次无法读取或保存纪录":
                    best==null?"同人数随机局 · 达标后记录最高分和最快时间":
                    "同人数随机局最好    "+Time(best.FastestTicks)+"     /     "+best.HighScore+" 分";
                string note=closed?flow.Notice:r.ExtraTicks>0?r.BonusNotice:
                    !r.Passed?"本局未达标，不计纪录":guest?"可和房主一起再开一局":"已保存本局复测单";
                if(flow.Rehearsal)
                {
                    record="直播间练习  ·  不计成绩和收藏";
                    note="再来一局会进入随机四层，回主菜单按 V 可重练";
                }
                else if(flow.FreeExplore)
                {
                    record="九层自由探索  ·  已打卡 "+flow.Career.VisitedFloorCount()+" / "+TowerFloor.Numbers.Count+" 层";
                    note="探索进度已记入工牌衣橱，不计正式排名";
                }
                else if(!string.IsNullOrEmpty(flow.StorageNotice)) note=flow.StorageNotice;
                else if(flow.SaveFailed) note="设置未保存，请检查存储空间和写入权限";
                Type(record,640,489,19,0x365856,limit:615);
                Type(note,640,518,17,flow.SaveFailed?0x9e3529:0x476665,limit:615);
            }
            else Type(closed?flow.Notice+"   ·   "+line:line,640,501,19,0x365856,limit:615);
            Button(0,closed?"重新组队":flow.Room!=null?"回房再玩":"再来一班","repeat",true);
            Button(1,"回门外","back");
        }
    }
}
