using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        // Iconic Silicon Valley / Googleplex campus 4-color acoustic felt & mug palette (Blue, Green, Yellow, Red + Slate).
        private static readonly int[] Panels = { 0x4285f4, 0x34a853, 0xfbbc05, 0xea4335, 0x3ab0c9 };
        private static readonly int[] Mugs = { 0xfbbc05, 0x34a853, 0xffffff, 0xea4335, 0x4285f4 };
        private static readonly int[] Covers = { 0x34a853, 0xfbbc05, 0xea4335, 0x4285f4, 0xff8a42, 0x7bc8ff };

        private static void Island(OfficeMesh t, FloorBlock block, int number)
        {
            bool narrow = block.Kind==BlockKind.Workstation;
            int count = narrow ? 3 : 2;
            for (int j=0; j<2; ++j)
            for (int i=0; i<count; ++i)
            {
                double x = (.5+i-count*.5)*1.6;
                int seed = number*5 + i + 2*j;
                bool chair = !narrow && (i+j+number)%4!=1;
                double sign = j==0 ? 1 : -1;
                var station = t.Place(x,0,sign*.314,Math.PI*j);
                int screen = Panels[(seed+number)%Panels.Length], mug = Mugs[(i+number+3*j)%Mugs.Length];
                Desk(station.Scale(1,1,.787),screen,mug,seed);
                if (chair)
                {
                    double turn = ((seed*3)%7-3)*.035;
                    var seat = station.Place(seed%2==0?-.045:.026,0,.402,Math.PI+turn).Scale(.91,.922,.816);
                    seat.Kit("PR_Chair",p=>p.Material=="Teal" ? (seed%2==0 ? 0x6d5952 : 0x545365) :
                        p.Material=="Dark" ? 0x4c4345 : p.Material=="Rubber" ? 0x392f38 : -1);
                }
                else
                {
                    // A bag or bin stays tucked inside the solid footprint.
                    station.Rod(new V3(-.427,.02,-.018),new V3(-.427,.30,-.018),.115,0x366765,10,.143);
                    station.Rod(new V3(-.427,.299,-.018),new V3(-.427,.305,-.018),.123,0x292d38);
                }
            }

            // Storage faces alternate drawers, binders and a planter on the endcap.
            for (int s=-1; s<=1; s+=2)
            {
                double span = (block.Width-count*1.6)*.5;
                var end = t.Place((block.Width-span)*.5*s,0,0,s*Math.PI*.5);
                double w = block.Depth-.021;
                for (int i=0; i<5; ++i) end.Contact(w*(i-2)*.184,.005,0,w*.278,span*.98,.62);
                end.SoftBox(0,.067,0,w-.048,.134,span-.071,0x504446);
                end.SoftBox(0,.469,0,w,.787,span-.007,0xf5dfbe,.022);
                end.SoftBox(0,.878,0,w,.057,span-.004,0xffddb5,.02);
                double front = span*.5;
                end.Panel(0,.475,front-.002,w-.069,.709,0x684d46,0x574445);
                const int parts = 3;
                for (int i=0; i<parts; ++i)
                {
                    double part = (w-.079)/parts;
                    double x = (i-1)*part;
                    if ((number+i+(s+1)/2)%3==1)
                    {
                        for (int k=0; k<3; ++k)
                            Drawer(end,x,.241+.233*k,front,part-.013,.222,0xf2dab8);
                    }
                    else
                    {
                        int tint = Panels[(number+2*i)%Panels.Length];
                        end.SoftBox(x,.476,front-.009,part-.012,.69,.018,tint,.006);
                        end.Panel(x,.476,front+.001,part-.038,.664,
                            OfficeMesh.Mix(tint,0xffc889,.17),OfficeMesh.Mix(tint,Ink,.34));
                        end.Box(x,.731,front+.005,.136,.061,.012,0xf4deaf);
                        end.Panel(x,.73,front+.012,.109,.032,0x50625a);
                        end.Box(x,.61,front+.013,.115,.025,.02,0x3e3a35);
                    }
                }
                for (int j=-1; j<=1; j+=2)
                {
                    var side = end.Place(j*(w*.5-.004),0,0,j*Math.PI*.5);
                    side.Panel(0,.471,.005,span-.045,.691,0x467972,0x27625e);
                    side.Panel(0,.711,.008,span-.094,.028,0xefaf73);
                }
                double plantX = ((number+s+2)%2==0 ? 1 : -1)*w*.256;
                if (number!=3 || s==1) Plant(end.Place(plantX,.908,0),narrow?.79:.69,number+s+2);
                if ((number+s)%3!=0)
                    Binders(end.Place(-plantX,.907,0),number+1);
                else Papers(end.Place(-plantX,.907,0),number);
            }
        }

        private static void Drawer(OfficeMesh t,double x,double y,double z,double w,double h,int tint)
        {
            t.SoftBox(x,y,z-.011,w,h,.027,tint,.008);
            t.Panel(x,y,z+.004,w-.008,h-.013,OfficeMesh.Mix(tint,0xffefdc,.27),
                OfficeMesh.Mix(tint,0xa9674d,.18));
            t.Panel(x,y+h*.278,z+.006,w*.334,.032,0x49393d);
            t.Box(x,y+h*.249,z+.014,w*.316,.019,.016,0xb6b8a9);
        }

        private static void Desk(OfficeMesh t,int screen,int mug,int seed)
        {
            // Bright Scandinavian/Mountain View birch-and-white standing desk with vibrant 4-color acoustic felt panel.
            t.Kit("EN_Desk",p=>Is(p,"panel_") ? screen : Is(p,"cup_") ? mug :
                 Is(p,"row_") ? -2 : Is(p,"top_") ? 0xf7efe0 : Is(p,"frame_") ? 0xf2f6fa : -1);
            // Live Silicon Valley Big Tech screens: GitHub CI prod alert, Slack #prod-incidents, 4-color Analytics, Google Calendar 5:55 sync.
            t.Panel(0,1.08,-.118,.614,.326,0x111a26,0x182636);
            if (seed%4==0)
            {
                // Dark-mode IDE + red GitHub PR "FRI 17:58 MERGE FAILED" toast
                t.Panel(-.18,1.08,-.115,.22,.28,0x0c131d);
                for (int i=0; i<6; ++i)
                {
                    int col = i%4==0 ? 0x4285f4 : i%4==1 ? 0x34a853 : i%4==2 ? 0xfbbc05 : 0xff7866;
                    double len = .09 + ((seed+i*5)%4)*.032;
                    t.Panel(-.25+len*.5,1.18-i*.038,-.112,len,.014,col);
                }
                t.Panel(.14,1.11,-.113,.24,.15,0xea4335);
                t.Panel(.14,1.15,-.110,.18,.024,0xffffff);
                t.Panel(.14,1.09,-.110,.16,.018,0xffe49c);
                t.Panel(.14,1.00,-.113,.24,.04,0x4285f4);
            }
            else if (seed%4==1)
            {
                // Silicon Valley Workspace/Slack feed with colorful channel dots & @channel red ping
                t.Panel(-.21,1.08,-.115,.16,.29,0x1f2b3d);
                t.Panel(.09,1.08,-.115,.40,.29,0xffffff,0xedf2f7);
                int[] dots = {0xea4335, 0xfbbc05, 0x34a853, 0x4285f4};
                for (int i=0; i<4; ++i)
                {
                    double rowY = 1.17 - i*.058;
                    t.Disk(-.25,rowY,-.112,.016,.016,dots[i],10);
                    t.Panel(-.18,rowY,-.112,.08,.015,0xa9bed4);
                    t.Panel(.07,rowY,-.112,.30,.034,i==0?0xfff0c2:0xf7f9fc);
                    t.Panel(.04,rowY,-.110,.20,.012,i==0?0xd93025:0x4b5c6e);
                }
                t.Disk(.24,1.18,-.109,.028,.028,0xea4335,12);
            }
            else if (seed%4==2)
            {
                // Iconic 4-color Google-style OKR / Telemetry analytics dashboard
                t.Panel(0,1.08,-.116,.58,.29,0xf8fafc,0xeef3f8);
                t.Panel(0,1.195,-.114,.58,.055,0xffffff);
                t.Disk(-.23,1.195,-.111,.015,.015,0x4285f4,8);
                t.Disk(-.19,1.195,-.111,.015,.015,0xea4335,8);
                t.Disk(-.15,1.195,-.111,.015,.015,0xfbbc05,8);
                t.Disk(-.11,1.195,-.111,.015,.015,0x34a853,8);
                int[] bars = {0x4285f4, 0xea4335, 0xfbbc05, 0x34a853, 0x4285f4, 0x34a853};
                for (int i=0; i<bars.Length; ++i)
                {
                    double bh = .05 + ((seed+i*3)%5)*.032;
                    t.Panel(-.21+i*.084,.96+bh*.5,-.113,.054,bh,bars[i]);
                }
            }
            else
            {
                // Bright Calendar Friday 5:55 PM "Quick Sync" invite card with 4-color event strip
                t.Panel(0,1.08,-.115,.48,.24,0xffffff,0xf1f5f9);
                t.Panel(0,1.17,-.112,.48,.055,0x4285f4);
                t.Panel(-.07,1.17,-.109,.24,.018,0xffffff);
                t.Panel(-.18,1.08,-.112,.08,.075,0xfbbc05);
                t.Panel(.04,1.10,-.112,.30,.018,0x1f2d3d);
                t.Panel(.02,1.06,-.112,.24,.015,0x64748b);
                t.Panel(-.08,.995,-.111,.13,.032,0x34a853);
                t.Panel(.11,.995,-.111,.13,.032,0xea4335);
            }
            // Bright Post-it note on monitor corner & status LED
            if (seed%2==0)
                t.Place(.27,1.185,-.110).Tilt(.14).Panel(0,0,0,.072,.072,0xfbbc05);
            t.Panel(0,.912,-.113,.049,.008,seed%3==0?0xea4335:0x34a853);
            // Tiny keys remain joined into muted groups at a distance.
            for (int row=0; row<4; ++row)
            for (int i=0; i<12; ++i)
            {
                if (row==3 && i>=3 && i<=8) continue;
                t.Tile(-.1815+i*.033,.805,.122+row*.031,.028,.022,
                    (row==2 && i==11) ? 0xff9951 : 0xb5b7b2);
            }
            t.Tile(0,.805,.215,.19,.021,0xdfd5c9);
            t.Tile(.356,.766,.166,.201,.225,seed%2==0 ? 0x376f6d : 0x535268);
            t.Tile(.354,.816,.135,.009,.023,Ink);
            // Cup rim, handle, worktop contact patches.
            t.Rod(new V3(-.52,.906,.009),new V3(-.52,.91,.009),.065,0xffdca9,14);
            CupHandle(t,-.52,.836,.009,.064,mug);
            t.Contact(-.503,.766,.018,.155,.16,.66);
            t.Contact(-.463,.766,.03,.229,.101,.26);
            t.Contact(.011,.766,.17,.316,.145,.54);
            t.Contact(.014,.766,-.157,.239,.159,.59);
            t.Contact(.356,.768,.166,.073,.082,.48);
            t.Contact(.521,.005,.009,.348,.574,.79);
            t.Contact(-.725,.005,0,.139,.521,.78);
            if (seed%3==0) Papers(t.Place(.601,.765,-.02,.08),seed);
            if (seed%3==1) Pencils(t.Place(.589,.765,-.083),seed);
            if (seed%3==2) Plant(t.Place(.598,.765,-.064),.466,seed);
            t.Box(.515,.338,0,.352,.655,.573,0xc1aa96);
            t.Box(.515,.048,0,.317,.088,.552,0x594d4e);
            for (int i=0; i<3; ++i) Drawer(t,.515,.192+i*.19,.297,.344,.181,0xffe6c9);
            for (int s=-1; s<=1; s+=2)
            {
                t.Box(.773*s,1.035,-.353,.016,.56,.045,0xffe5bf);
                t.Panel(.514*s,1.173,-.34,.073,.014,0xffd987);
            }
        }

        private static void CupHandle(OfficeMesh t,double x,double y,double z,double r,int tint)
        {
            for (int i=0; i<3; ++i)
            {
                double a=(i-1.5)*Math.PI/3, b=(i-.5)*Math.PI/3;
                t.Rod(new V3(x+r*(.9+.601*Math.Cos(a)),y+r*.601*Math.Sin(a),z),
                      new V3(x+r*(.9+.601*Math.Cos(b)),y+r*.601*Math.Sin(b),z),r*.146,tint,7);
            }
        }

        private static void Pencils(OfficeMesh t,int seed)
        {
            t.Contact(.01,.003,.01,.111,.114,.63);
            t.Rod(new V3(),new V3(0,.135,0),.054,0xf2dcad,9,.066);
            t.Rod(new V3(0,.135,0),new V3(0,.137,0),.055,Ink);
            for (int i=0; i<5; ++i)
            {
                var a = new V3((i-2)*.012,.133,(i%2-.5)*.032);
                var b = new V3((i-2)*.032,.18+.022*((seed+i*7)%4),(i%2-.5)*.044);
                t.Rod(a,b,.009,Covers[(i+seed)%Covers.Length],6);
            }
        }

        private static void Papers(OfficeMesh t,int seed)
        {
            t.Contact(.026,.002,.006,.178,.128,.86);
            int n=2+seed%3;
            for (int i=0; i<n; ++i)
            {
                var b = t.Place(.016*i,.049*i,0,(i%2-.5)*.209);
                b.Box(0,.024,0,.244,.046,.18,Covers[(seed+i)%Covers.Length]);
                b.Box(0,.024,.002,.237,.033,.179,Ivory);
            }
        }

        private static void Binders(OfficeMesh t,int seed)
        {
            t.Contact(0,.002,0,.206,.164,.89);
            for (int i=0; i<5; ++i)
            {
                double x = (i-2)*.058, h=.249+.025*((seed+i)%3);
                var book = t.Place(x,0,0).Tilt(i==4 ? -.142 : 0);
                book.Box(0,h*.5,0,.055,h,.228,Covers[(i+seed)%Covers.Length]);
                book.Panel(0,.171,.115,.033,.094,Ivory);
                book.Disk(0,.069,.115,.011,.011,Ink,8);
            }
        }
    }
}
