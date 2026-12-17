using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private static void Shell(OfficeMesh m)
        {
            Glass(m.Place(0,0,16,Math.PI*.5),16,8,true);
            Glass(m.Place(24,0,0,-Math.PI*.5),16,8,false);
            Glass(m,24,12,false,true);
            Glass(m.Place(24,0,16,Math.PI),24,12,false);
            // South service lobby, remaining windows continue behind the meeting area.
            var south = m.Place(12,0,16,Math.PI).Scale(1,1,.6);
            south.Panel(0,1.6,.04,7.5,3.2,0xa99889,0xe2b18a);
            south.Panel(0,.63,.048,7.5,1.26,0x52847e,0x395b62);
            south.Box(0,1.36,.1,2.77,2.72,.19,0x306164);
            south.SoftBox(0,2.531,.258,1.659,.476,.103,Ink);
            for (int s=-1; s<=1; s+=2)
            {
                south.Panel(.61*s,1.29,.21,1.21,2.58,0xb36a44,0x8c584e);
                south.Panel(.61*s,1.67,.22,.93,.95,0x365a60,0x79918a);
                south.Box(.16*s,1.08,.24,.055,.4,.06,0xffcb74);
                south.Panel(1.34*s,1.303,.215,.033,2.606,0x8c8063);
                south.Panel(.61*s,.294,.214,1.124,.244,0x956956,0x664238);
                south.Panel(.61*s,1.187,.226,.963,.017,0xedd49c);
                var art=south.Place(2.545*s,1.708,.135);
                art.SoftBox(0,0,0,.872,1.004,.088,0x744838);
                art.Panel(0,0,.047,.83,.956,0xefd5a1);
                art.Panel(0,0,.052,.751,.862,s==1 ? 0xc76c54 : 0x3c7881,0xf5c584);
                art.Disk(.152*s,.16,.056,.127,.127,0xffd179);
                art.Tri(new V3(-.375,-.429,.059),new V3(-.144,.036,.059),new V3(.249,-.429,.059),0x35776b);
                art.Tri(new V3(-.30,-.429,.063),new V3(.26,.073,.063),new V3(.375,-.429,.063),0x275457);
            }
            for (int i=0; i<8; ++i)
            {
                double x = i*3;
                int c0 = OfficeMesh.Mix(0x865952,0x284447,Math.Min(1,x*.12));
                int c1 = OfficeMesh.Mix(0x865952,0x284447,Math.Min(1,(x+3)*.12));
                m.Quad(new V3(x,3.2,0),new V3(x+3,3.2,0),new V3(x+3,3.2,16),new V3(x,3.2,16),c0,c1,c1,c0);
                m.Box(x,3.15,8,.086,.10,16,i<2 ? 0xb77854 : 0x6a726e);
                if (i%2==1)
                    m.Rod(new V3(x+.15,3.129,0),new V3(x+.15,3.129,16),.048,0x975747,8);
            }
            for (int i=0; i<=8; ++i)
            {
                double z = i*2;
                m.Box(12,3.045,z,24,.054,.054,0x848682);
                if (i%3==0) m.Box(12,3.106,z+.29,24,.138,.3,0x686b66);
            }
            for (int i=0; i<8; ++i)
            for (int j=0; j<5; ++j)
            {
                double x=1.5+3*i, z=1.6+j*3.2;
                var lamp = m.Place(x,0,z);
                for (int s=-1; s<=1; s+=2)
                    lamp.Box(0,3.042,.56*s,.029,.31,.026,0x8a8882);
                lamp.Box(0,2.884,0,.231,.081,1.36,0x658583);
                lamp.Tile(0,2.84,0,.208,1.34,0x5be5d2,0x77f0d7);
                lamp.Tile(0,2.835,0,.173,1.3,0xd7fff6,0xdaf8f1);
            }
        }

        private static void Glass(OfficeMesh t, double w, int panes, bool west, bool north = false)
        {
            t.Box(w*.5,.205,-.05,w,.41,.19,west ? 0xf3b080 : 0xe7d2af);
            t.Box(w*.5,.43,.01,w,.063,.17,0xe6ceaa);
            t.Box(w*.5,.057,.05,w,.114,.05,0x624b4b);
            t.Box(w*.5,3.09,-.03,w,.22,.27,west ? 0xc7865d : 0x726760);
            double dw=w/panes;
            for (int i=0; i<=panes; ++i)
            {
                double x = i*dw;
                if (north && x>=8 && x<16) continue;
                bool column = (i%4)==0;
                t.Box(x,1.62,0,column?.23:.065,3.2,column?.22:.083,west ? 0x93604c : 0x745a55);
                t.Panel(x,1.71,column?.119:.05,column?.212:.05,2.58,
                    west ? 0xbc714c : 0x574649,west ? 0xffae6a : 0x8f6e5d);
                if (i==panes) continue;
                int slats = west ? 6+(i%3) : 5+(i%2);
                for (int j=0; j<slats; ++j)
                {
                    double y=2.958-j*.091;
                    t.Box(x+dw*.5,y,.102,dw-.028,.043,.08,west ? 0x975e49 : 0x806059);
                    t.Panel(x+dw*.5,y-.018,.147,dw-.028,.013,west ? 0xffbb72 : 0xeea475);
                }
                for (int s=-1; s<=1; s+=2)
                    t.Box(x+dw*.5+dw*s*.36,3.017-slats*.045,.142,.019,slats*.092,.023,0x73544a);
            }
        }

        private static void Reflections(OfficeMesh m)
        {
            // Simplified inverted silhouettes behind the translucent polished surface.
            m.Tile(12,-3.23,8,24,16,0x4c4949,0x625161);
            // Close the reflection volume only beneath the room. Rays through
            // the glass keep their street view, rays into the floor see a soft
            // reflection of the walls rather than the city below.
            m.Panel(12,-1.615,0,24,3.23,0x695a72,0x927077);
            m.Panel(12,-1.615,16,24,3.23,0x695a72,0x846170);
            m.Place(24,0,16,Math.PI*.5).Panel(8,-1.615,0,16,3.23,0x5c536c,0x987778);
            var west = m.Place(0,0,16,Math.PI*.5);
            west.Panel(8,-1.615,0,16,3.23,0xffb378,0xffda92);
            for (int i=0; i<=8; ++i) west.Panel(i*2,-1.6,.025,.17,3.2,0x583648);
            for (int i=0; i<8; ++i)
            for (int j=0; j<5; ++j)
                m.Tile(1.5+3*i,-2.83,1.6+j*3.2,.36,1.57,0xb4cbc7);
            foreach (var b in OfficeLayout.Blocks)
            {
                if (b.Kind==BlockKind.Wall || b.Kind==BlockKind.LiftWall) continue;
                m.Box(b.Center.X,-b.Height*.5-.035,b.Center.Y,b.Width,b.Height,b.Depth,0x715863);
            }
            m.Panel(12,-1.37,3,2.53,2.75,0x52d8a8,0x99feba);
            m.Panel(10.78,-1.37,3.01,.26,2.75,0xffbe6a,0xffdf8d);
            m.Panel(13.22,-1.37,3.01,.26,2.75,0xffbe6a,0xffdf8d);
        }


        private void Workspaces(OfficeMesh m, FloorLighting shadows)
        {
            Landmarks(m);
            var props = new OfficeMesh(g.Assets,shadows);
            int number = 0;
            foreach (var b in OfficeLayout.Blocks)
            {
                if (b.Kind==BlockKind.Wall || b.Kind==BlockKind.LiftWall) continue;
                var t = props.Place(b.Center.X,0,b.Center.Y);
                if (b.Kind==BlockKind.Island || b.Kind==BlockKind.Workstation) Island(t,b,number++);
                else if (b.Kind==BlockKind.Tea) TeaRoom(t);
                else if (b.Kind==BlockKind.Print) PrintRoom(t.Place(0,0,0,Math.PI));
                else if (b.Kind==BlockKind.Meeting) MeetingRoom(t.Place(0,0,0,Math.PI));
            }
        }
    }
}
