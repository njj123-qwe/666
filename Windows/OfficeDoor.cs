using System;

namespace OffDuty.Desktop
{
    // Private entrance set. Shares the fixed skyline and materials, never reads
    // a shift, actor list, event or simulation clock behind the closed leaves.
    public sealed partial class OfficeScene
    {
        private Canvas3D.DrawList entrance;
        private Canvas3D.Texture floorSign, officeSignEn, officeSignZh, hiddenFloor, towerSignEn, towerSignZh;
        internal void BuildDoor()
        {
            entrance=Bake(BuildEntrance);
            floorSign=Own(g.MakeLabel("16",122,true));
            officeSignEn=Own(g.MakeLabel("FLOOR 16",54,true));
            officeSignZh=Own(g.MakeLabel("摸鱼部",61,true));
            hiddenFloor=Own(g.MakeLabel("??",122,true));
            towerSignEn=Own(g.MakeLabel("CLOCK OUT",54,true));
            towerSignZh=Own(g.MakeLabel("下班梯",61,true));
        }

        private static void BuildEntrance(OfficeMesh m)
        {
            const double wall=-3.35;
            var t=m.Place(.947,0,wall,-.14);
            t.Panel(2.98,1.8,-.012,8.5,4.2,0x215458,0x8caa86);
            t.Panel(2.98,.49,.001,8.5,.98,0x245d5a,0x192f3b);
            t.Box(2.98,.98,.004,8.5,.026,.031,0xe69d55);
            t.Box(2.98,.084,.013,8.5,.168,.044,0x20333b);
            for(int i=1;i<=5;i++)
                t.Panel(i*1.1+.77,1.9,.012,.014,1.8,0x456b65);
            // The western glass wall leads to the same skyline as the interior.
            t.Box(-1.217,1.64,.01,.14,3.28,.22,0xffcb89);
            t.Panel(-1.18,1.45,.125,.043,2.9,0xffdd9d,0xc45c34);
            t.Box(-5.3,.16,0,8.09,.32,.14,0x725049);
            t.Box(-5.3,.37,.025,8.09,.1,.24,0xffc591);
            for(int i=0;i<8;i++)
            {
                double x=-2.03-i*1.11;
                t.Box(x,1.69,0,.063,2.64,.093,0x5d4141);
                t.Panel(x+.035,1.69,.062,.015,2.62,0xffcf88,0xcd6154);
                t.Panel(x+.083,2.45,.128,.004,.88,0x6a4846);
            }
            for(int i=0;i<14;i++)
            {
                t.Box(-5.2,2.84-.065*i,.101,7.81,.026,.058,0x9c4a31);
                t.Panel(-5.2,2.83-.065*i,.137,7.8,.008,0xffb95d);
            }
            t.Box(0,3.08,.24,20,.26,2,0x1e4d54);
            t.Box(0,2.921,.136,20,.096,.2,0xaf7251);
            t.Box(0,2.874,.143,20,.012,.21,0xffbc69);
            t.Box(.15,2.935,1.03,1.24,.099,.31,0x304f53);
            t.Tile(.15,2.883,1.03,1.19,.25,0xffefb8);
            t.Tile(0,-.013,3,20,7,0xc17c65,0x433745);
            t.Tile(0,-.012,1.08,2.05,2.19,0x376f69,0x586168);
            t.Tile(-2.94,-.01,2.6,.12,5.25,0xffd388,0xad6d59);
            for(int i=-24;i<=24;i++) t.Tile(i*.47,-.009,3,.006,6,0x785255,0x383440);
            for(int i=0;i<9;i++) t.Tile(0,-.008,i*.47,20,.007,0x63424a,0x63424a);
            for(int i=0;i<5;i++)
            {
                double x=-2.84+i*.195;
                t.Quad(new V3(x,-.007,0),new V3(x+.044,-.007,0),new V3(x+2.01,-.007,2),
                    new V3(x+1.96,-.007,2),0xffbd6f,0xffcd86,0xf28552,0xef985c);
            }
            t.Tile(0,.002,.048,2.23,.19,0xffd8a5,0xbf704c);
            t.Tile(0,.005,.092,2.23,.018,0x7d503e);
            // Layered bronze architrave: shaded jamb, sunrise reflection and lit rebate.
            t.Box(0,1.242,.037,2.16,2.49,.117,0x373136);
            t.Panel(0,2.42,.12,2.17,.155,0xcc7740,0xffcf8a);
            t.Panel(0,2.49,.125,2.17,.015,0xffe6a3);
            t.Panel(0,2.307,.125,1.92,.078,0x603a32,0xad714e);
            t.Panel(0,2.284,.13,1.96,.021,0xffdb8a);
            t.Panel(0,1.135,.121,1.93,2.272,0x195256,0x143439);
            for(int s=-1;s<=1;s+=2)
            {
                double x=s*.48;
                t.Panel(x,1.137,.128,.931,2.251,s==1?0x07675f:0x117769,s==1?0x10363e:0x144551);
                t.Panel(x,1.822,.13,.887,.795,s==1?0x125559:0x1b6161,s==1?0x278271:0x359873);
                t.Panel(x,1.433,.136,.91,.016,0x71af85);
                t.Panel(x,1.412,.136,.91,.019,0x124f56);
                t.Panel(x,.572,.134,.87,.988,0x1f595b,0x183f47);
                t.Panel(x,.541,.136,.82,.863,0x24656a,0x12404a);
                t.Panel(x,.09,.138,.923,.089,0x33766d,0x194243);
                t.Panel(x,.012,.142,.91,.026,0xf8cb80);
                t.Panel(x,1.23,.141,.87,.108,0xec985a,0xffe2a8);
                t.Panel(x,1.127,.137,.887,.013,0xe9a75d);
                // Reflected strips on the glazed upper panels.
                for(int i=0;i<6;i++)
                {
                    double y=1.57+i*.09;
                    t.Quad(new V3(x-.436,y,.145),new V3(x+.436,y-.108,.145),
                        new V3(x+.436,y-.073,.145),new V3(x-.436,y+.035,.145),
                        0x52a08b,0x468f7e,0x4a9881,0x569f86);
                }
                t.Panel(x+.415*s,1.139,.145,.022,2.256,0x4a9182,0x155558);
                t.Panel(x-.357*s,.556,.142,.017,.813,0x30736a,0x2d595b);
                t.Panel(x-.34*s,1.907,.15,.01,.597,0x64aa89,0x52a08b);
                t.Panel(x+.36*s,1.876,.15,.025,.66,0x50a18f,0x307c74);
                t.Panel(.027*s,1.139,.147,.024,2.258,0x93d37d,0xc69053);
                t.Panel(.044*s,1.139,.149,.007,2.258,0xffd475,0x976f43);
                double[] levels={0,.17,.81,1.24,1.34,1.67,2.01,2.36,2.497};
                int[] bronze={0x8c4c39,0xd77746,0x9e5140,0xffd684,0xffedb5,0xd5743e,0x954e37,0xffb854,0xffe395};
                for(int i=1;i<levels.Length;i++)
                    t.Panel(s*1.017,(levels[i-1]+levels[i])*.5,.17,.131,levels[i]-levels[i-1],bronze[i],bronze[i-1]);
                t.Panel(s*1.078,1.24,.173,.018,2.489,0xffcb68,0xffe8a4);
                t.Panel(s*.961,1.147,.174,.017,2.294,0xffdc90,0xac6145);
                t.Box(s*1.010,.061,.17,.171,.122,.041,0x8b513c);
                t.SoftBox(s*.118,1.202,.202,.045,.376,.059,0x343b3c);
                t.Panel(s*.119,1.22,.234,.024,.293,0xffca79,0xdb793f);
                for(int n=-1;n<=1;n+=2)
                    t.Rod(new V3(s*.118,1.202+n*.162,.163),
                        new V3(s*.118,1.202+n*.162,.219),.032,0xf8ad65);
            }
            t.Panel(0,1.141,.163,.028,2.258,0xffdf8a,0xffe0a4);
            t.SoftBox(0,2.522,.205,.817,.276,.063,0x153844);
            t.Panel(0,2.524,.239,.783,.245,0x296060,0x174349);
            // Subtle 4-color Silicon Valley campus accent strip framing the lift header sign.
            int[] gbar={0x4285f4,0xea4335,0xfbbc05,0x34a853};
            for(int c=0;c<4;++c)
                t.Panel(-.286+c*.191,2.408,.241,.185,.018,gbar[c]);
            t.Panel(0,2.642,.24,.763,.013,0xffc779);
            var side=t.Place(1.399,0,.041);
            WallClock(side.Place(0,2.087,.043).Scale(.411,.411,.411));
            side.SoftBox(0,1.26,.032,.24,.407,.132,0x153540);
            side.Panel(0,1.325,.101,.21,.23,0x103038);
            side.Panel(0,1.133,.106,.157,.046,0x67ffb1);
            Up(side.Place(0,1.332,.115),.13,0xffc04b);
            side.Panel(0,1.205,.108,.143,.015,0xf28231);
            Plant(t.Place(-1.338,0,.32),1.46,29);
            Plant(t.Place(-3.346,0,1.22),1.05,32);
        }

        internal void DoorDraw(int width,int height,double scale,double time,bool tower=false)
        {
            double fov=360/Math.PI*Math.Atan(width/(1390*scale));
            var camera=new View(new V3(12,1.37,8),-.425,0,fov);
            g.World(width,height,camera,0xffb66b);
            outside.Draw();
            GL.glLoadIdentity();
            g.Move(0,-1.27,0);
            entrance.Draw();
            g.Push();
            g.Move(.947,0,-3.35);
            g.RotateY(-.14);
            var sign = tower ? (Loc.IsEn ? towerSignEn : towerSignZh) : (Loc.IsEn ? officeSignEn : officeSignZh);
            g.Image(sign,new V3(-.32,2.63,.241),new V3(.32,2.63,.241),
                new V3(.32,2.405,.241),new V3(-.32,2.405,.241),0xffedbc);
            g.Image(tower?hiddenFloor:floorSign,new V3(1.216,1.88,.085),new V3(1.551,1.88,.085),
                new V3(1.551,1.495,.085),new V3(1.216,1.495,.085),0xffe0a1);
            double beat=.65+.35*Math.Cos(time*2.15);
            Halo(0,1.15,.167,.23,1.736,0xffb52c,.35*beat);
            Halo(0,.155,.171,.49,.45,0xffdd73,.57*beat);
            Halo(-.95,1.477,.19,.822,.773,0xff9337,.19);
            Halo(.916,1.35,.191,.537,.282,0xffba57,.26);
            Halo(1.23,1.95,.18,.936,1.372,0xffb762,.15);
            g.Shadow(0,.014,.025,.66,1.23,0xffcd6a,.66*beat);
            g.Shadow(-1.36,.017,.32,.61,.41,0x41273c,.72);
            g.Shadow(-1.52,.019,.399,.83,.47,0x41273c,.38);
            g.Shadow(-2.65,.016,.41,.81,2.69,0xffcd6a,.48);
            g.Shadow(-.41,.016,.4,1.01,2.69,0xffcd6a,.14);
            g.Shadow(0,.016,.28,.16,1.55,0xffd789,.37*beat);
            Halo(1.399,1.134,.151,.22,.11,0x69ed98,.56*beat);
            g.Push();g.Move(1.399,2.087,.126);g.RotateZ(-time*Math.PI/30);
            g.Rect(-.004,-.05,.008,.221,0xbf5026);
            g.Pop();
            g.Pop();
        }
    }
}
