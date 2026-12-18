using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private static void Landmarks(OfficeMesh m)
        {
            Hanging(m.Place(4.3,2.28,2.39),BlockKind.Tea);
            Hanging(m.Place(3.6,2.28,13.18,Math.PI),BlockKind.Print);
            Hanging(m.Place(20.02,2.28,13.14,Math.PI),BlockKind.Meeting);
            Hanging(m.Place(19.75,2.28,1.97),BlockKind.Workstation);
        }

        private void SignLetters()
        {
            Letter(Loc.T("PANTRY","茶水间"),4.466,2.29,2.45,.34,Ivory);
            Letter(Loc.T("PRINT BAY","打印区"),3.434,2.29,13.12,.34,Ivory,Math.PI);
            Letter(Loc.T("MEETING","会议室"),19.854,2.29,13.08,.34,Ivory,Math.PI);
            Letter(Loc.T("DESKS","办公区"),19.916,2.29,2.03,.34,Ivory);
            Letter(Loc.T("PANTRY","茶水间"),4.134,2.29,2.33,.34,Ivory,Math.PI);
            Letter(Loc.T("PRINT BAY","打印区"),3.766,2.29,13.24,.34,Ivory);
            Letter(Loc.T("MEETING","会议室"),20.186,2.29,13.20,.34,Ivory);
            Letter(Loc.T("DESKS","办公区"),19.584,2.29,1.91,.34,Ivory,Math.PI);
            Letter(Loc.T("FLOOR 16","摸鱼部"),12,2.531,15.804,.35,0xffddb4,Math.PI);
        }

        private static void Hanging(OfficeMesh t,BlockKind kind)
        {
            for (int s=-1; s<=1; s+=2)
            {
                t.Box(.486*s,.566,0,.026,.713,.029,0x44484a);
                t.Box(.486*s,.224,0,.091,.132,.066,0xb39067);
            }
            t.SoftBox(0,0,0,1.438,.448,.11,0xf2bc76);
            BoardFace(t,kind);
            BoardFace(t.Place(0,0,0,Math.PI),kind);
        }

        private static void BoardFace(OfficeMesh t,BlockKind kind)
        {
            t.Panel(0,0,.056,1.391,.409,0x2a6662,0x143845);
            t.Panel(-.27,0,.057,.009,.265,0xffb871);
            t.Panel(0,-.225,.057,1.384,.01,0xffca80);
            var icon = t.Place(-.464,.013,.059);
            const int honey = 0xffc763;
            if (kind==BlockKind.Tea)
            {
                icon.Panel(-.012,-.009,0,.189,.119,honey);
                icon.Disk(.087,.004,0,.058,.051,honey);
                icon.Disk(.092,.007,.004,.027,.026,0x205252);
                icon.Panel(0,-.097,0,.25,.018,Ivory);
                for (int i=0; i<3; ++i) icon.Panel(-.06+i*.052,.089,0,.016,.047,Ivory);
            }
            else if (kind==BlockKind.Print)
            {
                icon.Panel(0,.068,0,.139,.08,Ivory);
                icon.Panel(0,-.009,.002,.24,.122,honey);
                icon.Panel(0,-.031,.003,.166,.037,Ink);
                icon.Panel(0,-.07,.004,.139,.088,Ivory);
                icon.Panel(0,-.069,.005,.111,.011,Ink);
            }
            else if (kind==BlockKind.Meeting)
            {
                icon.Panel(0,.025,0,.235,.161,honey);
                icon.Tri(new V3(-.097,-.037,0),new V3(-.039,-.041,0),new V3(-.097,-.10,0),honey);
                for (int i=0; i<3; ++i) icon.Disk(-.058+i*.058,.025,.002,.015,.015,Ink,8);
            }
            else
            {
                icon.Panel(0,.026,0,.236,.153,honey);
                icon.Panel(0,.026,.003,.195,.119,Ink);
                icon.Panel(0,-.091,0,.165,.028,honey);
                icon.Panel(0,-.072,0,.042,.044,honey);
            }
        }

        private static void TeaRoom(OfficeMesh t)
        {
            t.SoftBox(0,.072,0,6.419,.144,1.827,0x554042);
            t.SoftBox(0,.523,0,6.558,.844,1.886,0x835240,.046);
            t.SoftBox(0,.966,0,6.594,.068,1.99,0xf4bf89,.036);
            for (int s=-1; s<=1; s+=2)
            {
                var face=t.Place(0,0,s*.947,s==1 ? 0 : Math.PI);
                for (int i=0; i<10; ++i)
                {
                    double x=(i-4.5)*.643;
                    face.Panel(x,.518,0,.632,.805,i==3 || i==4 ? 0x439488 : 0xf3cb97,
                        i==3 || i==4 ? 0x246764 : 0xc98e6d);
                    face.Box(x,.822,.013,.179,.023,.022,0x6a483d);
                    face.Box(x,.829,.021,.163,.01,.017,0xcca180);
                }
                face.Box(0,.934,.014,6.521,.021,.022,0xffdf98);
            }
            var machine = t.Place(-.15,1,.43);
            machine.Contact(.068,.004,.024,.72,.487,.67);
            machine.SoftBox(0,.338,-.051,.755,.676,.474,0x214444,.057);
            machine.SoftBox(0,.573,.117,.729,.19,.334,0xbc6c43,.046);
            machine.Panel(0,.582,.286,.406,.122,0x173b40);
            for (int i=0; i<3; ++i) machine.Disk(-.121+i*.121,.581,.289,.032,.032,i==1?0x9ffff4:0xffbb5e,16);
            machine.SoftBox(0,.05,.22,.711,.086,.36,0x4c4946);
            machine.Box(0,.438,.225,.369,.068,.123,0xd7d8c6);
            for (int s=-1; s<=1; s+=2)
            {
                machine.Rod(new V3(.119*s,.418,.242),new V3(.119*s,.36,.242),.033,0x463c3d);
                Cup(machine.Place(.119*s,.093,.267),s<0?Ivory:0xf16a3a);
                machine.SoftBox(.303*s,.315,.181,.039,.334,.04,0xc3ac91);
            }
            // Stainless sink, arched faucet and a blue water dispenser.
            var sink = t.Place(1.386,1,.357);
            sink.Tile(0,.002,0,.855,.639,0xaaa79a);
            sink.Tile(0,.004,0,.744,.515,0x455b60,0x657f7c);
            sink.Tile(0,.006,.02,.66,.421,0x31464b,0x779394);
            sink.Rod(new V3(0,0,-.352),new V3(0,.349,-.352),.03,0xc5c8bf);
            sink.Rod(new V3(0,.333,-.352),new V3(0,.333,-.11),.032,0xf1d1ac);
            sink.Rod(new V3(0,.35,-.11),new V3(0,.239,-.11),.031,0xc5c8bf);
            var water=t.Place(-2.2,1,-.04);
            water.Contact(.062,.004,.066,.542,.533,.65);
            water.SoftBox(0,.233,0,.496,.466,.419,0xf4e5cf,.056);
            water.Panel(0,.217,.211,.342,.259,0x436575,0x1e4350);
            water.Rod(new V3(0,.46,0),new V3(0,.514,0),.142,0x326e86);
            water.Rod(new V3(0,.514,0),new V3(0,.577,0),.127,0x61b4c6,14,.179);
            water.Rod(new V3(0,.577,0),new V3(0,.921,0),.179,0x65b3cb,14);
            water.Rod(new V3(0,.921,0),new V3(0,.958,0),.179,0x8dd4d8,14,.137);
            for (int i=0; i<3; ++i)
                water.Rod(new V3(0,.613+.11*i,0),new V3(0,.638+.11*i,0),.184,0x94d8d1,14);
            water.Box(-.074,.301,.237,.089,.059,.067,0xee6954);
            water.Box(.074,.301,.237,.089,.059,.067,0x4b9ccb);
            for (int i=0; i<4; ++i) Cup(t.Place(-1.68+.266*i,1,.68),Mugs[i]);
            Plant(t.Place(2.568,1,.091),1.21,6);
            Plant(t.Place(-2.766,1,.32),.918,3);
            // Counter-height backsplash with an amber rail.
            t.SoftBox(0,1.176,-.565,5.843,.352,.125,0x38766d);
            t.Box(0,1.364,-.565,5.846,.03,.13,0xc88549);
        }

        private static void Cup(OfficeMesh t,int color)
        {
            t.Contact(.014,.003,.012,.148,.142,.66);
            t.Contact(.113,.003,.046,.179,.104,.28);
            t.Rod(new V3(),new V3(0,.134,0),.056,color,12,.069);
            t.Rod(new V3(0,.13,0),new V3(0,.137,0),.071,Ivory,12);
            t.Rod(new V3(0,.137,0),new V3(0,.14,0),.061,0x442f30,12);
            CupHandle(t,0,.069,0,.068,color);
        }
    }
}
