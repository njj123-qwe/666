using System;
using System.Drawing;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class MenuDisplay : SignPainter
    {
        private readonly Canvas3D.Texture logoEn, logoZh;
        private MenuLayout layout;
        private GameFlow flow;
        private double time;
        private static readonly string[] OptionNamesEn={
            "Field of View","Mouse Sensitivity","Grab Mode","Reduced Motion","Master Volume","Mute Audio","Subtitles",
            "Invert Y-Axis","Map & Book Key","Borderless Fullscreen","VSync","Anti-Aliasing"
        };
        private static readonly string[] OptionNamesZh={
            "水平视野","鼠标灵敏度","抓取方式","减少动态","音量","静音","字幕",
            "反转 Y 轴","地图与图鉴按键","无边框全屏","垂直同步","抗锯齿"
        };

        internal MenuDisplay(Canvas3D g,Canvas3D.Texture en,Canvas3D.Texture zh):base(g) {logoEn=en; logoZh=zh;}

        internal void Paint(GameFlow game,MenuLayout grid)
        {
            Loc.Sync(game.Client);
            layout=grid;
            flow=game;
            time=flow.Settings.ReducedMotion?0:game.Seconds;
            Begin(layout.Scale);
            bool door=game.Page==GamePage.Door || game.Page==GamePage.Reopen;
            if(!door) G.Rect(0,0,W,H,0x051f2a,.72);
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

        private void LangToggle(Rectangle r)
        {
            Box(r.X,r.Y+3,r.Width,r.Height,0x05151e,11,.45);
            Box(r.X,r.Y,r.Width,r.Height,Deep,11,.94);
            double half=(r.Width-8)*.5;
            bool en=Loc.IsEn;
            Box(r.X+4+(en?0:half),r.Y+4,half,r.Height-8,Gold,8);
            Type("EN",r.X+4+half*.5,r.Y+r.Height*.5,15,en?Ink:Paper);
            Type("中文",r.X+4+half*1.5,r.Y+r.Height*.5,15,en?Paper:Ink);
        }

        private void Door()
        {
            for(int i=0;i<35;i++)
            {
                double x=(i*149%1248)+9*Math.Sin(i+time*.44);
                double y=(i*101%680)+16*Math.Cos(i*.53+time*.64);
                if(x>520 && x<1000)
                    Disk(x,y,i%3==0?2:1,0xffeba1,.39+.24*Math.Cos(i+time));
            }
            At(68,45+3*Math.Sin(time*1.72));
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
            G.Image(Loc.IsEn?logoEn:logoZh,0,0,550,348);
            Back();

            // Clean Top-Right Utility Bar: [B] Collection + [EN | 中文] Language Switcher.
            if(flow.Page!=GamePage.Reopen)
            {
                LangToggle(MenuLayout.DoorLangRect());
                if(flow.Tower)
                {
                    var col=MenuLayout.DoorCollectionRect();
                    Box(col.X,col.Y+3,col.Width,col.Height,0x05151e,11,.45);
                    Box(col.X,col.Y,col.Width,col.Height,Deep,11,.94);
                    Key("B",col.X+22,col.Y+col.Height*.5,26,22,Gold);
                    Type(Loc.T("Book","收藏册"),col.X+44,col.Y+col.Height*.5,15,White,0,limit:76);
                    Type(StampBook.Size(flow.AlbumMask)+"/30",col.Right-12,col.Y+col.Height*.5,15,Gold,1);
                    string equippedTitle=Loc.ActiveTitle(flow.Career);
                    int grade=StampBook.Level(flow.AlbumMask);
                    if(!string.IsNullOrEmpty(equippedTitle))
                    {
                        Box(col.X+8,col.Bottom+6,col.Width-16,24,Deep,8,.88);
                        Type("★ "+equippedTitle,col.X+col.Width*.5,col.Bottom+18,13,Gold,limit:col.Width-28);
                    }
                    else if(grade>0)
                    {
                        Box(col.X+16,col.Bottom+6,col.Width-32,24,Deep,8,.88);
                        Type(Loc.StampGrade(grade),col.X+col.Width*.5,col.Bottom+18,13,OfficeCast.Enamels[grade],limit:col.Width-44);
                    }
                }
            }

            // Clean Elevator Door: high-pressure domestic Fortune-500 Tech HQ security plaque + three quick-mode cards.
            if(flow.Tower)
            {
                At(836,248,-.042);
                Box(-154,-46,312,92,Deep,12,.42);
                Box(-156,-50,312,92,0x141d26,12);
                Box(-151,-45,302,82,0xf7f2e6,9);
                Box(-151,-45,302,24,0xb82226,9);
                Box(-151,-32,302,11,0xb82226);
                Box(-151,-22,302,3.5,0xf5a623);
                Disk(-138,-33,4,Gold);
                Disk(138,-33,4,Gold);
                Type(Loc.T("FORTUNE 500 TECH HQ  ·  FRI 17:59","500 强互联网大厂总部  ·  周五 17:59"),0,-33,12,White,limit:266);
                Type(Loc.T("ESCAPE 996 OVERTIME","逃离 996 · 18:00 突围下班"),0,-1,20,0x152230,limit:276);
                Type(Loc.T("4 High-Pressure Floors · Dodge KPI Reviews","随机四层高压工区 · 躲开周五复盘与加班章"),0,23,13,0x592626,bold:false,limit:278);
                Back();
            }
            if(flow.Page==GamePage.Reopen)
            {
                Box(171,428,321,58,Ink,16);
                Type(Loc.T("OPENING NEXT SHIFT...","下一班，准备开门"),331,456,22,Gold);
                return;
            }
            if(flow.Tower && !flow.PracticeOnly)
            {
                // Highlighted Vertical Slice ("Extraction Slice") card at top of right elevator stack
                At(836,146,-.042);
                Box(-155,-30,314,64,Deep,12,.45);
                Box(-158,-34,314,64,0x0b3b34,12);
                Box(-153,-29,304,54,flow.OnSliceCard?0x7df5d0:0x2fd4a8,9);
                Box(46,-45,108,20,0x0b2a24,7);
                Box(48,-43,104,16,Gold,6);
                Type(Loc.T("★ NEW SLICE","★ 全新样本关"),100,-35,11,Ink,limit:98);
                Key("J",-118,-2,36,32,Ink,Gold);
                Type(Loc.T("EXTRACTION SLICE","摸鱼捞人 · 样本关"),22,-10,19,0x072621,limit:210);
                Type(Loc.T("1 Floor · 6 Coworkers · Patrol Boss · Doors","单层 6 人 · 巡逻老板 · 物理扔人 · 关门"),22,12,12.5,0x0b3a32,bold:false,limit:216);
                Back();

                At(836,370,-.042);
                Box(-155,-34,314,76,Deep,12,.42);
                Box(-158,-38,314,76,Ink,12);
                Box(-153,-33,304,66,flow.OnCampaignCard?0xffb585:0xff8254,9);
                // Crisp gold "★ RECOMMENDED" ribbon badge pinning the marquee 5-Stage Campaign mode
                Box(42,-49,112,21,0x141d26,7);
                Box(44,-47,108,17,Gold,6);
                Type(Loc.T("★ MAIN MODE","★ 主推战役"),98,-38.5,11,Ink,limit:102);
                Key("K",-118,-1,38,34,Ink,Gold);
                int nextStage=flow.NextCampaignStage;
                Type(Loc.T("996 ESCAPE · "+flow.Career.CampaignClearedCount()+"/5","逃离大厂战役 · "+flow.Career.CampaignClearedCount()+"/5"),22,-10,20,Ink,limit:210);
                Type(Loc.CampaignStageName(nextStage),22,14,14,0x4d1709,bold:false,limit:216);
                Back();

                At(836,472,-.042);
                Box(-155,-34,314,76,Deep,12,.40);
                Box(-158,-38,314,76,Ink,12);
                Box(-153,-33,304,66,flow.OnLesson?0xffefac:0xffd06a,9);
                Key("V",-118,-1,38,34,Ink,Paper);
                Type(Loc.T("FAKE PTO DRILL","骗老板批假演练"),22,-10,20,Ink,limit:210);
                Type(Loc.T("War Room tutorial · Unranked","战情直播间演练 · 不计纪录"),22,14,14,0x68401f,bold:false,limit:216);
                Back();

                At(836,574,-.042);
                Box(-155,-33,314,74,Deep,12,.40);
                Box(-158,-37,314,74,Ink,12);
                Box(-153,-32,304,64,flow.OnExploreCard?0xa8f9e4:0x4ce3be,9);
                Key("X",-118,-1,38,34,Ink,Paper);
                Type(Loc.T("HQ FREE ROAM","大厦九层巡游"),22,-10,20,Ink,limit:210);
                Type(Loc.T("9 HQ floors · No overtime lock","九层大厂全开 · 免打卡漫游"),22,14,14,0x114942,bold:false,limit:216);
                Back();
            }
            Button(0,flow.PracticeOnly?Loc.T("PRACTICE","单人练习"):Loc.T("QUICK 4F SHIFT","随机四层速通"),"play",true);
            Button(1,Loc.T("CO-OP","一起玩"),"team");
            Button(2,Loc.T("SETTINGS","设置"),"settings");
            Button(3,Loc.T("QUIT","退出"),"exit");
            Box(127,650,412,38,Deep,16,.84);
            string note=flow.Notice.Length>0?flow.Notice:flow.SaveFailed?Loc.T("Settings temporary for this session","设置只在本次运行中生效"):
                flow.PracticeOnly?Loc.T("Roster missing — reinstall cleanly","班表缺失或损坏，请重新完整解压"):
                Loc.T("WASD Move · Mouse Look · [L] Language · Esc Help","WASD 移动 · 鼠标转向 · [L] 切换语言 · Esc 看玩法");
            Type(note,333,669,15,flow.Notice.Length>0?Gold:Paper,bold:false,limit:388);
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
                Symbol(icon,x+38,y+h/2,28,Ink);
                Type(text,center-18,y+h/2-1,26,Ink,limit:w-146);
                Key("Enter",x+w-50,y+h/2-1,68,30,Ink,White);
            }
            else
            {
                double t=small?20:23;
                double group=Width(text,t)+36;
                Symbol(icon,center-group/2+11,y+h/2,24,Ink);
                Type(text,center+17,y+h/2-1,t,Ink,limit:w-52);
            }
            if(focus)
            {
                double a=x-20-3*Math.Sin(time*5);
                Tri(a-11,y+h/2-12,a+6,y+h/2,a-11,y+h/2+12,Deep);
                Tri(a-9,y+h/2-9,a+4,y+h/2,a-9,y+h/2+9,Gold);
            }
        }

        private void PaperSheet(double x,double y,double w,double h,int stripe)
        {
            Box(x+8,y+12,w,h,Deep,24,.42);
            Box(x,y+6,w,h,0xc99c6b,23);
            Box(x,y,w,h,Paper,23);
            Box(x,y,w,92,stripe,23);
            Box(x,y+64,w,28,stripe);
            for(int i=0;i<10;i++)
            {
                double u=x+w-152+i*13;
                Stroke(u,y+86,u+34,y+18,6,Paper,.065);
            }
            Box(x+w/2-46,y+11,92,10,Deep,5,.82);
            Box(x+w/2-44,y+17,88,3,White,1,.24);
        }

        private void Pause()
        {
            if(flow.Tower) PaperSheet(360,34,560,644,Ink);
            else PaperSheet(389,110,502,485,Ink);
            bool online=flow.Room!=null;
            Type(online?Loc.T("CO-OP MENU","联机菜单"):Loc.T("PAUSED","暂停"),640,flow.Tower?84:162,32,White);
            string vote=online?flow.Room.MenuVote:"";
            Type(vote.Length>0?Loc.TranslatePortable(vote):online?Loc.T("Timer stays live in Co-op","联机时倒计时继续运行"):Loc.T("Clock paused — take a breather","时间已暂停，准备好再出发"),
                640,flow.Tower?154:238,16,0x3c5f5d,bold:false);
            if(flow.Tower)
            {
                // Clean structured 2-column quick controls reference card
                Box(390,176,500,104,0xf4dfb9,13);
                string[,] rows={
                    {Loc.T("LMB","左键"),Loc.T("Grab / Load Cart","拖同事 / 装车"),Loc.T("RMB","右键"),Loc.T("Shoot / Slide Chair","开火 / 滑送椅子")},
                    {Loc.T("Tab / B","Tab / B"),Loc.T("Floor Map / Book","楼层地图 / 收藏册"),Loc.T("F / E","F / E"),Loc.T("Blue Lift / Interact","蓝梯换楼 / 互动")},
                    {Loc.T("1 / 2 / G","1 / 2 / G"),Loc.T("Weapon / Gear / Tool","武器 / 装备 / 道具"),Loc.T("3-5 / Shift","3-5 / Shift"),Loc.T("Vending / Jet Boost","售货机 / 喷射推车")}
                };
                for(int r=0;r<3;++r)
                {
                    double ry=198+r*30;
                    Key(rows[r,0],436,ry,66,22,Ink,Paper);
                    Type(rows[r,1],478,ry,14,Ink,0,bold:false,limit:155);
                    Key(rows[r,2],686,ry,66,22,Ink,Paper);
                    Type(rows[r,3],728,ry,14,Ink,0,bold:false,limit:155);
                }
            }
            Button(0,Loc.T("RESUME","继续"),"play",true);
            Button(1,Loc.T("SETTINGS","设置"),"settings");
            Button(2,Loc.T("MAIN MENU","回门外"),"back");
            if(flow.Tower)
            {
                Type(Loc.T("Tip: Lure Big Boss onto the Leave Form to unlock shortcuts!","提示：把老板引到走廊请假单上盖章，可解锁暗室近路与滑轨！"),
                    640,564,15,0x8c3c2a,bold:false,limit:510);
                Type(Loc.T("Space Brake · Hold R Flip Cart · Hold E at Exit Lift to Clock Out","空格刹车 · 长按 R 扶正推车 · 绿梯长按 E 收工"),
                    640,594,14,0x395c5a,bold:false,limit:510);
            }
            Type(online?(flow.Room.IsHost?Loc.T("Leaving closes the room for everyone","房主离开将解散房间"):Loc.T("Leaving disconnects from the room","回门外将离开房间"))
                :Loc.T("Esc Resume · Main Menu ends this run","Esc 继续 · 回门外会结束本局"),
                640,flow.Tower?632:560,15,0x476665,bold:false);
        }

        private void Settings()
        {
            PaperSheet(285,27,710,633,Ink);
            Type(Loc.T("SETTINGS","设置"),308,81,22,White,0,limit:112);
            for(int t=0;t<2;++t)
            {
                var r=MenuLayout.SettingsTabRect(t);
                bool activeTab=flow.SettingsTab==t;
                Box(r.X,r.Y,r.Width,r.Height,activeTab?Gold:0x1b4f56,11);
                Type(t==0?Loc.T("Gameplay","基础"):Loc.T("Display & Controls","画面与操作"),
                    r.X+r.Width*.5,r.Y+r.Height*.5,16,activeTab?Ink:Paper,limit:r.Width-16);
            }
            LangToggle(MenuLayout.SettingsLangRect());
            var p=flow.Settings;
            var c=flow.Client;
            int start=flow.SettingsTab==0?0:7;
            int end=flow.SettingsTab==0?7:12;
            string[] names=Loc.IsEn?OptionNamesEn:OptionNamesZh;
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
                Type(names[i],354,y,19,fg,0,limit:220);
                if(i==0 || i==1 || i==4)
                {
                    int value=i==0?p.HorizontalFov:i==1?p.Sensitivity:p.Volume;
                    double fraction=i==0?(value-75)/30.0:i==1?(value-25)/225.0:value/100.0;
                    double w=MenuLayout.BarWidth,x=MenuLayout.BarX;
                    Box(x,y-4,w,8,on?0x427170:0xe2c69a,4);
                    Box(x,y-4,w*fraction,8,on?Gold:Teal,4);
                    Disk(x+w*fraction,y,10,on?Gold:Teal);
                    Disk(x+w*fraction,y,4,White);
                    Type(value+(i==0?"°":"%"),897,y,19,fg);
                    Tri(x-34,y,x-24,y-7,x-24,y+7,fg);
                    Tri(x+w+34,y,x+w+24,y-7,x+w+24,y+7,fg);
                }
                else if(i==11)
                {
                    string quality=c.MsaaSamples==0?Loc.T("Off","关"):c.MsaaSamples+"x";
                    bool pendingRestart=c.MsaaSamples!=flow.ActiveMsaa;
                    if(pendingRestart) Type(Loc.T("Restart req.","重启生效"),735,y,14,on?Gold:0x9b4332,1);
                    Tri(765,y,775,y-7,775,y+7,fg);
                    Type(quality,835,y,19,fg);
                    Tri(905,y,895,y-7,895,y+7,fg);
                }
                else
                {
                    bool toggle=i==2?p.TapMode:i==3?p.ReducedMotion:i==5?p.Muted:i==6?p.Subtitles:
                        i==7?c.InvertY:i==8?c.ToggleOverlays:i==9?c.BorderlessFullscreen:c.VSync;
                    string label=i==2?(toggle?Loc.T("Tap","点按切换"):Loc.T("Hold","按住拖动")):
                        i==8?(toggle?Loc.T("Toggle","按键切换"):Loc.T("Hold","按住显示")):
                        toggle?Loc.T("On","开"):Loc.T("Off","关");
                    if(i==9) Type("Alt+Enter / F11",772,y,13,on?Paper:0x476665,1,bold:false);
                    Type(label,846,y,18,fg,1);
                    Box(870,y-14,57,28,toggle?0x10867c:0x728785,14);
                    Disk(884+(toggle?29:0),y,10,toggle?Green:White);
                }
            }
            if(flow.SettingsTab==1)
            {
                var ffRect=MenuLayout.SettingsFfRect();
                bool ff=c.ChaosFriendlyFire;
                Box(ffRect.X,ffRect.Y,ffRect.Width,ffRect.Height,ff?0x4f2418:0x173e47,12);
                Type(Loc.T("Chaos Friendly Fire","友伤整活物理"),ffRect.X+16,ffRect.Y+20,16,Paper,0,limit:210);
                Type(ff?Loc.T("Blasts knock teammates!","爆炸与咖啡可坑飞队友！")
                    :Loc.T("Safe · No team knockback","安全 · 关闭队友误伤"),
                    ffRect.X+16,ffRect.Y+42,12,ff?Gold:0xa6c5c2,0,bold:false,limit:216);
                Box(ffRect.Right-64,ffRect.Y+14,50,26,ff?0xd94826:0x607a7c,13);
                Disk(ffRect.Right-51+(ff?24:0),ffRect.Y+27,9,ff?Gold:White);

                var vxRect=MenuLayout.SettingsVoiceRect();
                bool vx=c.ProximityVoice;
                string vMode=!vx?Loc.T("Muted","静音"):c.VoiceOpenMic?Loc.T("Open Mic","自由麦"):Loc.T("PTT [Z]","按键 [Z]");
                Box(vxRect.X,vxRect.Y,vxRect.Width,vxRect.Height,vx?0x114541:0x2c242e,12);
                Type(Loc.T("3D Proximity Voice","3D 近场语音"),vxRect.X+16,vxRect.Y+20,16,Paper,0,limit:190);
                Type(vx?Loc.T("Click or [M] · Mode: ","点击或 [M] 切麦 · ")+vMode
                    :Loc.T("Click or [M] to enable mic","点击或按 [M] 开启近场语音"),
                    vxRect.X+16,vxRect.Y+42,12,vx?Green:0xd4a3a3,0,bold:false,limit:204);
                // Mode badge + live mic meter bar
                Box(vxRect.Right-84,vxRect.Y+10,72,22,vx?(c.VoiceOpenMic?0x0f766e:0x1b5e63):0x5c2c33,8);
                Type(vMode,vxRect.Right-48,vxRect.Y+21,12,vx?Gold:0xfca5a5,limit:66);
                Box(vxRect.Right-84,vxRect.Y+38,72,8,Deep,4);
                double meter=vx?Math.Max(0.12,Math.Min(1.0,flow.MicInputLevel)):0;
                if(meter>0) Box(vxRect.Right-84,vxRect.Y+38,72*meter,8,meter>0.35?Green:Gold,4);
            }
            Button(12,Loc.T("RESET","恢复默认"),"repeat");
            Button(13,Loc.T("DONE","完成"),"back");
            string vote=flow.Room==null?"":flow.Room.MenuVote;
            string padTag=flow.GamepadConnected?Loc.T(" · 🎮 Gamepad Active"," · 🎮 手柄已连接"):"";
            Type(vote.Length>0?Loc.TranslatePortable(vote)
                :Loc.T("Arrows adjust · [L] Language · [M] Voice · Esc Back","方向键调整 · [L] 语言 · [M] 语音 · Esc 返回")+padTag,
                640,636,15,0x375955,bold:false);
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
            if(flow.Tower)
                Box(280,132,720,4,r.Passed?0xf5a623:0xe62e2e);
            Type(flow.InCampaign?Loc.T("996 ESCAPE  /  "+Loc.CampaignStageName(flow.Session.Shift.CampaignStage),
                    "逃离大厂  /  "+Loc.CampaignStageName(flow.Session.Shift.CampaignStage)):
                flow.FreeExplore?Loc.T("HQ FREE ROAM  /  TOUR LOG","大厦巡游  /  摸鱼手记"):
                flow.Tower?Loc.T("FRI 18:00  /  HQ TIME CARD","周五 18:00  /  大厂考勤打卡单"):Loc.T("FLOOR 16  /  TIME CARD","十六楼  /  下班打卡单"),
                326,100,22,White,0,limit:360);
            string activeTitle=Loc.ActiveTitle(flow.Career);
            if(flow.Tower && !string.IsNullOrEmpty(activeTitle))
                Type("★ "+activeTitle,326,68,15,Gold,0,limit:260);
            if(flow.Tower)
            {
                Key("B",702,100,32,25,Gold);
                string delta=flow.AlbumUnsaved?Loc.T("Session","仅本次"):flow.NewStamps!=0?"+"+StampBook.Size(flow.NewStamps):"";
                Type(Loc.T("Book ","收藏册 ")+StampBook.Size(flow.AlbumMask)+"/30  "+delta,734,100,16,Paper,0,limit:215);
            }
            Type(flow.FreeExplore?Loc.T("TOUR COMPLETE!","大厦巡游收工！")
                :r.Passed?r.Delivered==r.Total?Loc.T("ESCAPED 996!","全员逃离 996！"):Loc.T("CLOCKED OUT!","准点打卡跑路！")
                :Loc.T("TRAPPED IN 996!","加班锁死了！"),
                326,198,34,color,0,limit:278);
            string left=r.Passed
                ?Loc.T("Delivered "+r.Delivered+"  ·  Quota "+r.Need,"送达 "+r.Delivered+" 人 · 目标 "+r.Need+" 人")
                :Loc.T("Delivered "+r.Delivered+"  ·  Short by "+(r.Need-r.Delivered),"送达 "+r.Delivered+" 人，还差 "+(r.Need-r.Delivered)+" 人");
            Type(left,329,244,20,Ink,0,limit:310);
            if(flow.Tower && !flow.Rehearsal && !flow.FreeExplore && (flow.EarnedCoins>0 || flow.FinalAward.StylePoints>0))
            {
                if(flow.EarnedCoins>0)
                {
                    Box(616,227,150,34,Ink,11);
                    Box(618,229,146,30,0xffe48c,9);
                    Type("+"+flow.EarnedCoins+Loc.T(" COINS"," 币"),691,244,16,Ink,limit:136);
                }
                var aw=flow.FinalAward;
                if(aw.StylePoints>0)
                {
                    Box(616,186,150,32,Deep,10);
                    Type(StaffKit.StyleGradeName(aw.StyleGrade)+" · "+aw.StylePoints+"SP",691,202,14,Gold,limit:138);
                }
            }
            double appear=Math.Max(0,1-flow.Seconds/.27);
            double scale=flow.Settings.ReducedMotion?1:1+.12*appear*appear;
            At(868,204,-.172,scale);
            int mySlot=flow.Room!=null?flow.Room.Slot:0;
            bool leftBehind=flow.FinalBetrayal.IsAbandoned(mySlot);
            int stamp=leftBehind?0xb91c1c:r.Passed?0xc94123:0x8c4d48;
            Disk(0,0,78,Paper);
            Arc(0,0,71,5,0,Math.PI*2,stamp);
            Arc(0,0,63,2,0,Math.PI*2,stamp);
            Type(flow.Tower?(r.Total-3)+"P":"16F",0,-37,17,stamp);
            Type(leftBehind?Loc.T("LEFT BEHIND","留守加班"):r.Passed?Loc.T("OFF DUTY","已下班"):Loc.T("OVERTIME","未达标"),0,-1,23,stamp,limit:118);
            Stroke(-44,22,44,22,3,stamp);
            if(leftBehind) Type("996!",0,40,17,stamp);
            else if(r.Passed) Check(0,40,1.0,stamp);
            else Type(Loc.T("RETRY","重试"),0,40,16,stamp);
            Back();
            Box(323,296,633,96,0xf5dfb8,14);
            string[] name={Loc.T("SCORE","得分"),Loc.T("TIME","用时"),Loc.T("RETURNS","返岗"),Loc.T("DROPS","滑落")};
            string[] value={r.Points.ToString(),Time(r.Ticks),r.Returns.ToString(),r.Drops.ToString()};
            double[] at={395,566,741,884};
            for(int i=0;i<4;i++)
            {
                Type(name[i],at[i],320,15,0x526557);
                Type(value[i],at[i],361,25,Ink);
                if(i<3) Box(i==0?465:i==1?668:811,316,2,54,0xd5b98f);
            }
            if(flow.Tower && (flow.FinalBetrayal.Happened || flow.RoundHighlight!=HighlightKind.None || flow.FinalAward.StylePoints>0 ||
                flow.RunBlasts>0 || flow.RunSlips>0 || flow.RunGachaSpins>0 || flow.RunBossHits>0 || flow.RunBurnouts>0))
            {
                bool betray=flow.FinalBetrayal.Happened;
                Box(323,402,633,56,betray?0x7f1d1d:Ink,12);
                Box(326,405,627,50,betray?0xfecaca:0xffdf7a,10);
                string awardTag=betray
                    ?(flow.FinalBetrayal.IsAbandoned(mySlot)
                        ?Loc.T("⚠ LEFT BEHIND IN 996","⚠ 绿梯关门惨遭抛弃")
                        :Loc.T("😈 DOOR SLAMMER BETRAYAL","😈 塑料同事关门卖队友"))
                    :"★ "+Loc.AwardTitle(flow.FinalAward.Kind);
                string lineText=betray
                    ? awardTag+"  ·  "+Loc.T("Escaped: "+ExitBetrayal.FormatCrewList(flow.FinalBetrayal.EscapedMask)+" · Stranded: "+ExitBetrayal.FormatCrewList(flow.FinalBetrayal.AbandonedMask),
                        "成功逃生："+ExitBetrayal.FormatCrewList(flow.FinalBetrayal.EscapedMask)+" · 留守 996："+ExitBetrayal.FormatCrewList(flow.FinalBetrayal.AbandonedMask))
                    : flow.RoundHighlight!=HighlightKind.None
                        ? awardTag+"  ·  "+Loc.HighlightText(flow.RoundHighlight,flow.RoundHighlightCount)
                        : awardTag+"  ·  "+Loc.T("Style "+StaffKit.StyleGradeName(flow.FinalAward.StyleGrade)+" (×"+flow.FinalAward.StyleMultiplier.ToString("0.00")+")",
                            "花式评级 "+StaffKit.StyleGradeName(flow.FinalAward.StyleGrade)+"（×"+flow.FinalAward.StyleMultiplier.ToString("0.00")+"）");
                Type(lineText,640,420,15,betray?0x7f1d1d:Ink,limit:604);
                string roast=BuildRoastSuperlative(flow,r);
                Type(roast,640,442,13,0x7c2d12,bold:false,limit:604);
            }
            else
            {
                bool neutral=r.Story=="本班 "+r.Total+" 人";
                Type(neutral?Loc.T("CREW SIZE","本班人数"):Loc.T("HIGHLIGHT","本班趣事"),332,434,17,0x376f66,0);
                Type(neutral?Loc.T(r.Total+" coworkers",r.Total+" 人出勤"):Loc.TranslatePortable(r.Story),465,434,20,Ink,0,limit:480);
            }
            for(int i=0;i<40;i++) Box(327+i*15.65,468,9,2,0xc7ab83);
            bool closed=flow.Room!=null && flow.Room.Closed;
            string line=r.ExtraTicks>0?Loc.TranslatePortable(r.BonusNotice):
                flow.Room!=null && !flow.Room.IsHost?Loc.T("Team record saved by Host","团队成绩由房主记录"):
                flow.Session.Shift.Practice?Loc.T("Practice shift · Unranked","练习班 · 不计纪录"):
                flow.SaveFailed?Loc.T("Could not save record","本次成绩未能保存"):
                best==null?Loc.T("Clear quota to set a personal best","下班达标后记录最快用时和最高分"):
                Loc.T("Best  "+Time(best.FastestTicks)+"  /  "+best.HighScore+" pts","最好  "+Time(best.FastestTicks)+"  /  "+best.HighScore+" 分");
            if(flow.Tower)
            {
                bool guest=flow.Room!=null && !flow.Room.IsHost;
                string record=guest?Loc.T("Team record saved by Host","团队成绩由房主记录")
                    :flow.ScoreFailed && best==null?Loc.T("Could not load or save best record","本次无法读取或保存纪录")
                    :best==null?Loc.T("Clear quota to set your best time & score","达标后记录最高分和最快用时")
                    :Loc.T("Personal Best  "+Time(best.FastestTicks)+"  /  "+best.HighScore+" pts","最好成绩  "+Time(best.FastestTicks)+"  /  "+best.HighScore+" 分");
                string note=closed?flow.Notice:r.ExtraTicks>0?Loc.TranslatePortable(r.BonusNotice):
                    !r.Passed?Loc.T("Quota missed · Unranked","本局未达标，不计纪录")
                    :guest?Loc.T("Ready up with Host for another shift","可和房主一起再开一局")
                    :Loc.T("Shift replay ticket saved","已保存本局复测单");
                if(flow.InSlice)
                {
                    record=Loc.T("Extraction Slice · 1 Floor · "+r.Delivered+"/"+r.Need+" Escaped",
                        "摸鱼捞人样本关 · 单层 · 成功送出 "+r.Delivered+"/"+r.Need+" 人");
                    note=r.Passed
                        ?Loc.T("Clean escape! Play Again to retry the single-floor slice","顺利溜号下班！点“再来一班”立刻重开样本关")
                        :Loc.T("Watch the Boss vision cone & elevator doors — toss paper [RMB] to distract!","注意老板视锥与绿梯开关门节奏，空手右键丢纸团可引开老板！");
                }
                else if(flow.Rehearsal)
                {
                    record=Loc.T("Live Studio Practice · Unranked","直播间练习 · 不计成绩和收藏");
                    note=Loc.T("Play Again enters a random 4-floor shift (Press [V] on menu to replay tutorial)","再来一局进入随机四层，回门外按 V 可重练");
                }
                else if(flow.FreeExplore)
                {
                    record=Loc.T("Free Roam · Explored "+flow.Career.VisitedFloorCount()+" / "+TowerFloor.Numbers.Count+" floors",
                        "九层自由探索 · 已打卡 "+flow.Career.VisitedFloorCount()+" / "+TowerFloor.Numbers.Count+" 层");
                    note=Loc.T("Exploration progress saved to Wardrobe · Unranked","探索进度已记入工牌衣橱，不计正式排名");
                }
                else if(flow.InCampaign && flow.Session.Shift!=null)
                {
                    int st=flow.Session.Shift.CampaignStage;
                    int runTicks=flow.CampaignRunTicks>0?flow.CampaignRunTicks:r.Ticks;
                    string runStr=Time(runTicks);
                    if(r.Passed && st<5 && flow.CampaignCarry!=null && flow.CampaignCarry.Length>0)
                    {
                        var c=flow.CampaignCarry[0];
                        record=Loc.T("CARRYING TO STAGE "+(st+1)+": "+Loc.WeaponShort(c.Weapon)+(c.WeaponTier>0?" +"+c.WeaponTier:"")+" · "+c.Coins+" Coins",
                            "携装挺进第 "+(st+1)+" 关："+Loc.WeaponShort(c.Weapon)+(c.WeaponTier>0?" +"+c.WeaponTier:"")+" · "+c.Coins+" 摸鱼币");
                        note=Loc.T("Speedrun "+runStr+" · All weapons, mods & coins carry over!",
                            "当前 5 关速通累计 "+runStr+" · 本局武器、改装与摸鱼币完整继承进下一关！");
                    }
                    else if(r.Passed && st>=5)
                    {
                        string grade=GameFlow.SpeedrunGrade(runTicks);
                        record=Loc.T("★ 5-STAGE CLEAR · SPEEDRUN "+runStr+" · RANK ["+grade+"]",
                            "★ 逃离大厂 5 关全通关 · 速通 "+runStr+" · 评级 ["+grade+"]");
                        note=grade=="S+"
                            ?Loc.T("S+ ANTI-996 SPEEDRUN LEGEND — Chairman Mech dismantled!",
                                "S+ 反卷速通传说 — 终极董事长机甲已宕机，全员光荣下班！")
                            :Loc.T("Chairman Mech defeated — clear under 09:00 for S+ Speedrun Medal!",
                                "终极董事长机甲已宕机 — 5 关总耗时 9 分钟内可斩获 S+ 速通勋章！");
                    }
                    else
                    {
                        record=Loc.T("Stage "+st+" Failed — Retry keeping your stage-entry loadout",
                            "第 "+st+" 关未通过 — 重试将保留进关前装备");
                        note=Loc.T("Exploit the floor Boss's weak-point first to unlock the Green Lift Keycard!",
                            "提示：善用本关 Boss 弱点机制先夺门禁卡，再带同事刷绿梯收工！");
                    }
                }
                else if(!string.IsNullOrEmpty(flow.StorageNotice)) note=flow.StorageNotice;
                else if(flow.SaveFailed) note=Loc.T("Settings failed to save — check storage permissions","设置未保存，请检查存储空间和写入权限");
                Type(record,640,489,17,0x365856,limit:615);
                Type(note,640,518,15,flow.SaveFailed?0x9e3529:0x476665,bold:false,limit:615);
            }
            else Type(closed?flow.Notice+" · "+line:line,640,501,17,0x365856,limit:615);
            string primaryBtn=closed?Loc.T("NEW LOBBY","重新组队"):
                flow.Room!=null?(flow.InCampaign && r.Passed && flow.PendingCampaignStage>0?Loc.T("NEXT STAGE · LOBBY","回房冲第 "+flow.PendingCampaignStage+" 关"):Loc.T("BACK TO LOBBY","回房再玩")):
                flow.PendingCampaignStage>0?(r.Passed?Loc.T("STAGE "+flow.PendingCampaignStage+" · KEEP GEAR","携装冲第 "+flow.PendingCampaignStage+" 关"):Loc.T("RETRY STAGE "+flow.PendingCampaignStage,"重战第 "+flow.PendingCampaignStage+" 关")):
                Loc.T("PLAY AGAIN","再来一班");
            Button(0,primaryBtn,"repeat",true);
            Button(1,Loc.T("MAIN MENU","回门外"),"back");
        }

        private static string BuildRoastSuperlative(GameFlow flow,RoundSummary r)
        {
            if(flow.FinalBetrayal.Happened)
            {
                int mySlot=flow.Room!=null?flow.Room.Slot:0;
                if(flow.FinalBetrayal.IsAbandoned(mySlot))
                    return Loc.T("ROAST: 996 Left-Behind Intern — crew slammed the green lift doors on you!",
                        "黑料鉴定：大厂留守儿童！被塑料同事关在绿梯门外继续 996 加班！");
                return Loc.T("ROAST: Certified Door Slammer — abandoned "+ExitBetrayal.FormatCrewList(flow.FinalBetrayal.AbandonedMask)+" to 996!",
                    "黑料鉴定：塑料同事认证！亲手把 "+ExitBetrayal.FormatCrewList(flow.FinalBetrayal.AbandonedMask)+" 关在门外自己先跑了！");
            }
            if(flow.RunBurnouts>0)
                return Loc.T("ROAST: 996 Crash Test Dummy ("+flow.RunBurnouts+" burnout) · Blasts "+flow.RunBlasts+" · Boss Hits "+flow.RunBossHits,
                    "黑料鉴定：996 猝死体验官（过劳倒地 "+flow.RunBurnouts+" 次）· 爆破 "+flow.RunBlasts+" 次 · 暴打 Boss "+flow.RunBossHits+" 次");
            if(flow.RunGachaSpins>0)
                return Loc.T("ROAST: Corporate Gacha Addict ("+flow.RunGachaSpins+" pulls) · Blasts "+flow.RunBlasts+" · Slips "+flow.RunSlips,
                    "黑料鉴定：大厂盲盒赌神（抽卡 "+flow.RunGachaSpins+" 次）· 爆破 "+flow.RunBlasts+" 次 · 打滑 "+flow.RunSlips+" 次");
            if(flow.RunBlasts>=2)
                return Loc.T("ROAST: Office Demolition Squad ("+flow.RunBlasts+" explosions!) · Boss Hits "+flow.RunBossHits,
                    "黑料鉴定：办公室拆迁大队长（炸翻 "+flow.RunBlasts+" 次！）· 狂殴 Boss "+flow.RunBossHits+" 次");
            if(flow.RunSlips>=2)
                return Loc.T("ROAST: Floor Quality Inspector (slipped "+flow.RunSlips+" times!) · Drops "+r.Drops,
                    "黑料鉴定：大厂地板质检员（滑倒 "+flow.RunSlips+" 次！）· 滑落 "+r.Drops+" 次");
            if(r.Delivered==0 && flow.RunBossHits==0)
                return Loc.T("ROAST: Chief Paid-Slacking Officer (0 deliveries, 0 boss hits!)",
                    "黑料鉴定：首席带薪摸鱼王（0 送达、0 输出，纯逛街！）");
            return Loc.T("ROAST: Anti-996 Troublemaker · Boss Hits "+flow.RunBossHits+" · Blasts "+flow.RunBlasts+" · Perk: "+Loc.PerkName(flow.Career.EquippedPerk),
                "黑料鉴定：反卷整活先锋 · 击打 Boss "+flow.RunBossHits+" 次 · 爆破 "+flow.RunBlasts+" 次 · 天赋："+Loc.PerkName(flow.Career.EquippedPerk));
        }
    }
}
