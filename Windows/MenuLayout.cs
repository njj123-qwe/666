using System;
using System.Drawing;

namespace OffDuty.Desktop
{
    public enum GamePage { Door, Playing, Pause, Settings, Results, Reopen, Lan, Host, Join, Connecting, Room }

    // One source of bounds for painting, pointer hit tests and dragging.
    internal struct MenuLayout
    {
        internal readonly GamePage Page;
        internal readonly double Scale, X, Y;
        internal const int BarX=625, BarWidth=191;

        private readonly bool host;
        private readonly int settingsTab;

        internal MenuLayout(GamePage page,int width,int height,bool host=false,int settingsTab=0)
        {
            this.host=host;
            this.settingsTab=settingsTab;
            Page=page;
            double minimum=page==GamePage.Door || page==GamePage.Reopen ? 1280 : 860;
            Scale=Math.Min(Math.Max(1,width)/minimum,Math.Max(1,height)/720.0);
            X=width*.5/Scale-640;
            Y=height*.5/Scale-360;
        }

        internal static int Count(GamePage page,bool host=false)
        {
            switch(page)
            {
                case GamePage.Door:
                case GamePage.Host:return 4;
                case GamePage.Room:return host?3:2;
                case GamePage.Connecting:return 1;
                case GamePage.Lan:
                case GamePage.Join:
                case GamePage.Pause:return 3;
                case GamePage.Settings:return 14;
                case GamePage.Results:return 2;
                default:return 0;
            }
        }

        internal static Rectangle SettingsTabRect(int tab)
        {
            return tab==0 ? new Rectangle(428,60,148,42) : new Rectangle(586,60,214,42);
        }

        internal static Rectangle DoorLangRect() { return new Rectangle(1118,22,130,38); }
        internal static Rectangle DoorCollectionRect() { return new Rectangle(922,22,184,38); }
        internal static Rectangle SettingsLangRect() { return new Rectangle(836,60,126,42); }

        internal bool OnLanguage(int x,int y)
        {
            int localX=(int)LocalX(x), localY=(int)(y/Scale-Y);
            if(Page==GamePage.Door) return DoorLangRect().Contains(localX,localY);
            if(Page==GamePage.Settings) return SettingsLangRect().Contains(localX,localY);
            return false;
        }

        internal bool OnCollection(int x,int y)
        {
            if(Page!=GamePage.Door) return false;
            int localX=(int)LocalX(x), localY=(int)(y/Scale-Y);
            return DoorCollectionRect().Contains(localX,localY);
        }

        internal int SettingsTabAt(int x,int y)
        {
            if(Page!=GamePage.Settings) return -1;
            int localX=(int)LocalX(x), localY=(int)(y/Scale-Y);
            if(SettingsTabRect(0).Contains(localX,localY)) return 0;
            if(SettingsTabRect(1).Contains(localX,localY)) return 1;
            return -1;
        }

        internal static Rectangle HostPasscodeRect() { return new Rectangle(340,282,344,46); }
        internal static Rectangle HostGenerateRect() { return new Rectangle(696,282,130,46); }
        internal static Rectangle HostClearRect() { return new Rectangle(838,282,102,46); }
        internal static Rectangle HostPublicRect() { return new Rectangle(340,340,600,46); }
        internal static Rectangle JoinPublicRect() { return new Rectangle(340,384,600,48); }
        internal static Rectangle RoomCopyRect() { return new Rectangle(682,175,118,44); }
        internal static Rectangle RoomSteamInviteRect() { return new Rectangle(808,175,146,44); }
        internal static Rectangle RoomWardrobeRect() { return new Rectangle(584,88,114,38); }
        internal static Rectangle RoomPlaygroundRect() { return new Rectangle(706,88,180,38); }
        internal static Rectangle RoomModeRect() { return new Rectangle(337,254,386,34); }
        internal static Rectangle RoomFfRect() { return new Rectangle(735,254,219,34); }
        internal static Rectangle SettingsFfRect() { return new Rectangle(320,472,312,56); }
        internal static Rectangle SettingsVoiceRect() { return new Rectangle(648,472,312,56); }

        internal int LanExtraAt(int x,int y)
        {
            int localX=(int)LocalX(x), localY=(int)(y/Scale-Y);
            if(Page==GamePage.Host)
            {
                if(HostPasscodeRect().Contains(localX,localY)) return 10;
                if(HostGenerateRect().Contains(localX,localY)) return 11;
                if(HostClearRect().Contains(localX,localY)) return 12;
                if(HostPublicRect().Contains(localX,localY)) return 13;
            }
            else if(Page==GamePage.Join)
            {
                if(JoinPublicRect().Contains(localX,localY)) return 14;
            }
            else if(Page==GamePage.Room)
            {
                if(RoomCopyRect().Contains(localX,localY)) return 15;
                if(RoomSteamInviteRect().Contains(localX,localY)) return 18;
                if(RoomWardrobeRect().Contains(localX,localY)) return 22;
                if(RoomPlaygroundRect().Contains(localX,localY)) return 20;
                if(host && RoomModeRect().Contains(localX,localY)) return 16;
                if(host && RoomFfRect().Contains(localX,localY)) return 17;
            }
            else if(Page==GamePage.Settings && settingsTab==1)
            {
                if(SettingsFfRect().Contains(localX,localY)) return 19;
                if(SettingsVoiceRect().Contains(localX,localY)) return 21;
            }
            return -1;
        }

        internal Rectangle Item(int i)
        {
            switch(Page)
            {
                case GamePage.Door:
                    return i<2?new Rectangle(145,417+i*79,376,60):new Rectangle(146+(i-2)*195,575,180,54);
                case GamePage.Lan:
                    return new Rectangle(450,296+i*83,380,63);
                case GamePage.Host:
                    return new Rectangle(340+(i%2)*314,412+(i/2)*78,286,58);
                case GamePage.Join:
                    return i==0?new Rectangle(340,266,600,68):new Rectangle(340+(i-1)*314,474,286,60);
                case GamePage.Connecting:
                    return new Rectangle(450,435,380,62);
                case GamePage.Room:
                    return i==2?new Rectangle(750,478,190,49):new Rectangle(340+i*314,548,286,62);
                case GamePage.Pause:return new Rectangle(451,297+i*78,378,62);
                case GamePage.Settings:
                    if(i<7) return new Rectangle(320,135+i*53,640,50);
                    if(i<12) return new Rectangle(320,135+(i-7)*66,640,58);
                    return new Rectangle(320+(i-12)*330,544,310,64);
                case GamePage.Results:return new Rectangle(328+i*328,544,296,64);
                default:return Rectangle.Empty;
            }
        }

        internal bool OnSlice(int x,int y)
        {
            double u=x/Scale-X-836,v=y/Scale-Y-146;
            return Page==GamePage.Door && Math.Abs(u-.048*v)<=162 && Math.Abs(v+.048*u)<=34;
        }

        internal bool OnCampaign(int x,int y)
        {
            double u=x/Scale-X-836,v=y/Scale-Y-370;
            return Page==GamePage.Door && Math.Abs(u-.048*v)<=162 && Math.Abs(v+.048*u)<=40;
        }

        internal bool OnRehearsal(int x,int y)
        {
            double u=x/Scale-X-836,v=y/Scale-Y-472;
            return Page==GamePage.Door && Math.Abs(u-.048*v)<=162 && Math.Abs(v+.048*u)<=42;
        }

        internal bool OnExplore(int x,int y)
        {
            double u=x/Scale-X-836,v=y/Scale-Y-574;
            return Page==GamePage.Door && Math.Abs(u-.048*v)<=162 && Math.Abs(v+.048*u)<=39;
        }

        internal double LocalX(int x) { return x/Scale-X; }
        internal int Hit(int x,int y)
        {
            int localX=(int)LocalX(x),localY=(int)(y/Scale-Y);
            int total=Count(Page,host);
            for(int i=0;i<total;++i)
            {
                if(Page==GamePage.Settings)
                {
                    if(settingsTab==0 && i>=7 && i<12) continue;
                    if(settingsTab==1 && i<7) continue;
                }
                if(Item(i).Contains(localX,localY)) return i;
            }
            return -1;
        }
    }
}
