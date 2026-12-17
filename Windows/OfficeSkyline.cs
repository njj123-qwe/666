using System;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private const double SunAngle = 1.07;
        // The most distant vertex is <166 m from any playable eye (far 180 m).
        private const double SkyRadius = 118, Crown = 100, StreetY = -27.5;
        private const int Zenith = 0x42456a;
        private static readonly double[] Levels = { -50,-4,1,5,11,22,58,Crown };
        private static readonly int[] Dusk = { 0x8d7890,0xe68c85,0xffaf7b,0xffb584,0xfa918d,0xc17b99,0x765983,Zenith };
        private static readonly int[] SunColors = { 0xfa9268,0xffb965,0xffda73,0xffd77d,0xffa473,0xeb8496,0x9f739e,Zenith };

        private void TowerSkyline(FloorMap map)
        {
            // Re-centre the authored city over the new footprint. At the top
            // floor even the far corner of the sky drum remains within 180 m.
            g.Push();
            g.Move((map.MinX+map.MaxX)*.5-12,(16-map.Number)*.285,
                (map.MinY+map.MaxY)*.5-8);
            outside.Draw();
            // The halo travels with the disc. Never bake this transform into
            // the shell shared by all floors of the next round.
            g.Move(Horizon(SunAngle,4.52,108));
            g.RotateY(SunAngle);
            GL.glBlendFunc(0x0302,1);
            Halo(0,0,0,25,17,0xff8a44,.128);
            Halo(0,0,.03,11.8,11.8,0xffb35d,.23);
            Halo(0,0,.06,5.9,5.9,0xffd671,.234);
            GL.glBlendFunc(0x0302,0x0303);
            g.Pop();
        }

        private static V3 Horizon(double a, double height, double radius)
        {
            return new V3(12-Math.Sin(a)*radius,height,8-Math.Cos(a)*radius);
        }

        private static OfficeMesh SkylineAt(OfficeMesh m, double angle, double distance)
        {
            var p = Horizon(angle,0,distance);
            return m.Place(p.X,0,p.Z,angle);
        }

        private static int SkyColor(double angle, int level)
        {
            double da = Math.Sin((angle-SunAngle)*.5);
            return OfficeMesh.Mix(Dusk[level],SunColors[level],1/(1+da*da*65));
        }

        private static void Exterior(OfficeMesh m)
        {
            var rand = new Random(516);
            for (int i=0; i<96; ++i)
            {
                double a = i*Math.PI/48, b = (i+1)*Math.PI/48;
                for (int k=1; k<Levels.Length; ++k)
                    m.Quad(Horizon(a,Levels[k],SkyRadius),Horizon(b,Levels[k],SkyRadius),
                        Horizon(b,Levels[k-1],SkyRadius),Horizon(a,Levels[k-1],SkyRadius),
                        SkyColor(a,k),SkyColor(b,k),SkyColor(b,k-1),SkyColor(a,k-1));
                m.Tri(Horizon(a,Crown,SkyRadius),Horizon(b,Crown,SkyRadius),new V3(12,Crown,8),Zenith);
                m.Tri(Horizon(a,StreetY,SkyRadius),Horizon(b,StreetY,SkyRadius),new V3(12,StreetY,8),0x6a556e);
            }
            HighClouds(m);
            Downtown(m);
            var disk = SkylineAt(m,SunAngle,109);
            disk.Disk(0,4.52,0,3.54,3.54,0xffee8d,60);
            disk.Disk(0,4.52,.05,3.3,3.3,0xfffac3,60);
            for (int i=0; i<72; ++i)
            {
                double a = rand.NextDouble()*Math.PI*2;
                var cloud = SkylineAt(m,a,104);
                double y = 3+rand.NextDouble()*21;
                double length = 2+rand.NextDouble()*11;
                int tint = OfficeMesh.Mix(y<11 ? 0xffdb94 : 0xe48694, SkyColor(a,y<11?3:4),.36);
                cloud.Quad(new V3(-length,y,0), new V3(-.2*length,y+.5,.01),
                    new V3(length,y+.15,0),new V3(length*.1,y-.2,0),tint);
            }
            // Stagger the skyline in genuine depth so the view changes along the windows.
            for (int band=0; band<3; ++band)
            {
                int count = 124-32*band;
                for (int i=0; i<count; ++i)
                {
                    double a = Math.PI*2*(i+.22*rand.NextDouble())/count;
                    double radius = 89-25*band+rand.NextDouble()*11;
                    double w = (4.4-1.09*band)*(1+.63*rand.NextDouble());
                    double h = (rand.NextDouble()-.53)*(band==0 ? 8 : band==1 ? 7 : 4);
                    if (Math.Abs(a-SunAngle)<.105) h = Math.Min(h,-.7);
                    var t = SkylineAt(m,a,radius);
                    int baseColor = band==0 ? 0xdd8981 : band==1 ? 0xb4727f : 0x735774;
                    int tint = OfficeMesh.Mix(baseColor,0x4e4b70,rand.NextDouble()*.38);
                    int lit = OfficeMesh.Mix(tint,0xffb06c,.25+rand.NextDouble()*.33);
                    Tower(t,w,h,tint,lit,rand,band);
                }
            }
            // Landmark observation tower, double deck and needle.
            var mast = SkylineAt(m,.876,52);
            for (int s=-1; s<=1; s+=2)
            {
                mast.Rod(new V3(4.86*s,StreetY,0),new V3(.33*s,1.3,0),.21,0xc97961,7);
                mast.Panel(.35*s,1.82,.12,.19,4.62,0x955574);
            }
            mast.Panel(0,(StreetY+.5)*.5,0,.431,.5-StreetY,0x70495d,0x996078);
            mast.Panel(0,-3,.03,2.38,.18,0x835673);
            mast.Disk(0,-3.04,.037,.811,.461,0x82516e);
            mast.Panel(0,4.75,.02,.15,4.82,0x795275);
            mast.Panel(0,7.75,.05,.06,2.4,0xa1556b);
            mast.Disk(0,1.08,.24,1.23,.89,0xac5369);
            mast.Panel(0,1.04,.28,2.45,.27,0x664c6d,0x985673);
            mast.Panel(0,1.21,.31,2.24,.08,0xffb96a);
            mast.Disk(0,4.9,.24,.77,.62,0xbb5c69);
            mast.Panel(0,4.92,.28,1.55,.27,0x744d72,0x5e4d72);
            mast.Panel(0,5.08,.31,1.48,.06,0xffc777);
            mast.Disk(0,7.12,.14,.21,.24,0xdc6661);
            mast.Disk(0,8.94,.16,.08,.08,0xffdd8f);
            var spire = SkylineAt(m,1.245,63);
            spire.Panel(0,(StreetY+6.3)*.5,0,2.21,6.3-StreetY,0x935772,0x795574);
            spire.Panel(-.94,(StreetY+6.3)*.5,.02,.36,6.3-StreetY,0xf69471,0xb56670);
            for (int i=0; i<12; ++i) spire.Panel(.08,5.91-i*.49,.04,1.92,.064,0xd98875);
            spire.Panel(0,6.83,0,1.41,1.07,0xd27772);
            spire.Panel(.11,7.8,0,.1,.94,0x835472);
            var arch = SkylineAt(m,.69,68);
            arch.Panel(0,(StreetY+5)*.5,0,3.15,5-StreetY,0x785773,0x975e71);
            arch.Panel(-1.32,(StreetY+5)*.5,.018,.53,5-StreetY,0xe88e73,0x925766);
            for (int i=0; i<10; ++i) arch.Panel(.15,4.65-i*.472,.032,2.265,.051,0xaf7378);
            arch.Panel(-1.32,6,0,.53,2.1,0xe88e73);
            arch.Panel(1.32,6,0,.53,2.1,0x815373);
            arch.Panel(0,7,0,3.15,.42,0x875671);
        }

        private static void HighClouds(OfficeMesh m)
        {
            // High, rose-coloured wisps and the first few evening stars.
            var random = new Random(614);
            for (int i=0; i<26; ++i)
            {
                double a = random.NextDouble()*2*Math.PI;
                double y = 33+random.NextDouble()*48;
                var cloud = SkylineAt(m,a,82);
                double l = 4+random.NextDouble()*10;
                int c = OfficeMesh.Mix(0xd886a0,0x765983,(y-33)/48);
                cloud.Quad(new V3(-l,y,0),new V3(.18*l,y+1.23,0),new V3(l,y+.34,0),new V3(-.25*l,y-.33,0),c);
                cloud.Tri(new V3(-.42*l,y-.29,.03),new V3(l,y+.34,.03),new V3(.35*l,y+.35,.03),
                    OfficeMesh.Mix(c,0xffac93,.38));
            }
            for (int i=0; i<230; ++i)
            {
                double a=random.NextDouble()*2*Math.PI, radius=Math.Sqrt(random.NextDouble())*105;
                var p=Horizon(a,93,radius);
                double r=.065+random.NextDouble()*.16;
                m.Tile(p.X,p.Y,p.Z,r,r,i%6==0 ? 0xffdfb5 : 0xb69bc4);
            }
        }

        private static void LowerFloors(OfficeMesh t, double w, double h, int lit)
        {
            // A second sequence keeps the original roofline stable when adding storeys.
            var lights=new Random((int)(w*10819));
            int glass=OfficeMesh.Mix(lit,0x514467,.63);
            for (double y=h-6; y>StreetY+.9; y-=.82)
            {
                if (lights.Next(3)==0) t.Panel(.07*w,y,.094,.72*w,.123,glass);
                for (int j=0; j<4; ++j)
                    if (lights.Next(4)==0) t.Panel(w*(j*.208-.255),y,.127,w*.128,.197,
                        lights.Next(5)==0 ? 0xffcb71 : OfficeMesh.Mix(lit,0xff9571,.36));
            }
            t.Panel(0,StreetY+.47,.138,.89*w,.85,0x473b5e);
            t.Panel(0,StreetY+.902,.143,.98*w,.123,0xff9f65);
            t.Tile(0,StreetY+.031,-.83,w+.39,2.77,0x433655);
            t.Tile(.03,StreetY+.042,1.82,w+.47,3.54,0x41354e,0x6a556e);
            // Sidewalk and a setback wing on some towers.
            if (lights.Next(3)==0)
            {
                var wing=t.Place(-.37*w,StreetY,1.31);
                double height=3.76+lights.NextDouble()*4.52;
                Block(wing,.65*w,2.27,height,lit,glass,0x413757);
                for (double y=.84; y<height-.28; y+=.73)
                    wing.Panel(0,y,1.181,.5*w,.115,lights.Next(3)==0 ? lit : 0x544364);
            }
        }

        // A miniature city below the playable volume. The street is an octagonal
        // boulevard. Each local +Z axis runs from the outer facades toward the office.
        private const double Avenue = 32.5;

        private static void Downtown(OfficeMesh m)
        {
            var random=new Random(2002);
            for (int i=0; i<8; ++i)
            {
                var place=Horizon(i*Math.PI/4,StreetY,Avenue);
                var t=m.Place(place.X,place.Y,place.Z,i*Math.PI/4);
                Strip(t,-2.76,2.76,.04,0xa47479);
                Strip(t,-2.19,2.19,.084,0x423e5d);
                Strip(t,-2.21,-2.14,.114,0xf5ab77);
                Strip(t,2.14,2.21,.114,0xe29d74);
                Strip(t,-.042,.042,.122,0xffcd86);
                // Smaller cross streets continue out among the towers.
                t.Tile(0,.154,-2.27,3.8,20.7,0x49405b);
                for (int side=-1; side<=1; side+=2)
                {
                    for (int j=0; j<7; ++j)
                    {
                        t.Tile((3.27+j*1.52)*side,.165,1.05,.72,.066,0xdfa684);
                        t.Tile((3.27+j*1.52)*side,.165,-1.05,.72,.066,0xdfa684);
                        t.Tile(2.48*side,.193,(j-3)*.466,.63,.183,0xe5b892);
                        t.Tile((j-3)*.446,.193,2.72*side,.165,.66,0xe5b892);
                    }
                    t.Tile(0,.18,4.78*side,.06,2.84,0xeab569);
                    t.Tile(2.07*side,.121,-7.26,.294,9.78,0xbe8179,0x9c6a73);
                    var lamp=t.Place(side*3.48,0,-2.46);
                    Lamp(lamp);
                    Tree(t.Place(side*2.418,0,-3.56),random);
                    for (int j=0; j<3; ++j)
                    {
                        double x=(4.8+3.41*j)*side;
                        double z=(j==1 ? 1.48 : .56)*side;
                        var car=t.Place(x+random.NextDouble(),.18,z,side>0 ? Math.PI : 0);
                        Traffic(car,random.Next(5));
                    }
                    for (int j=0; j<2; ++j)
                    {
                        double x=side*(4.68+j*5.45), depth=2.91+random.NextDouble()*.96;
                        // Warm parapets, neon shop canopies and a rooftop stairwell.
                        var shop=t.Place(x,0,-2.87-depth*.5);
                        Building(shop,4.68,depth,3.1+random.NextDouble()*9.1,random);
                        Tree(t.Place(side*(3.25+j*5.18),0,2.57),random);
                        Tree(t.Place(side*(4.47+j*5.18),0,2.57),random);
                    }
                    Building(t.Place(side*5.64,0,6.42),6.16,4.82,3+random.NextDouble()*4.44,random);
                    // The corners share a plot with the next street.
                    if (side==1) Building(t.Place(8.35,0,11.72),4,4.33,4+random.NextDouble()*6,random);
                }
            }
        }

        private static void Strip(OfficeMesh t, double a, double b, double y, int c)
        {
            double u=(Avenue-a)*Math.Tan(Math.PI/8), v=(Avenue-b)*Math.Tan(Math.PI/8);
            t.Quad(new V3(-u,y,a),new V3(u,y,a),new V3(v,y,b),new V3(-v,y,b),c);
        }

        // Explicit exterior colours preserve the purple skylight below the office floor.
        private static void Block(OfficeMesh t, double w, double d, double h, int roof, int wall, int end)
        {
            t.Panel(0,h*.5,d*.5,w,h,wall,end);
            t.Panel(0,h*.5,-d*.5,w,h,end);
            t.Place(-w*.5,0,0,-Math.PI*.5).Panel(0,h*.5,0,d,h,OfficeMesh.Mix(roof,wall,.34),wall);
            t.Place(w*.5,0,0,Math.PI*.5).Panel(0,h*.5,0,d,h,wall,end);
            t.Tile(0,h,0,w,d,roof,OfficeMesh.Mix(roof,wall,.24));
        }

        private static void Building(OfficeMesh t, double w, double d, double h, Random random)
        {
            int side=OfficeMesh.Mix(0x655477,0xb16a79,random.NextDouble());
            int top=OfficeMesh.Mix(0xc7827c,0xffbe7b,random.NextDouble());
            int glass=OfficeMesh.Mix(side,0x403858,.66);
            t.Tile(.29,.067,.186,w+.941,d+.628,0x433752);
            Block(t,w,d,h,top,side,0x53476a);
            t.Tile(0,h+.033,0,w-.33,d-.33,side,OfficeMesh.Mix(side,top,.64));
            t.Tile(.13,h+.077,-.37,w*.64,d*.4,glass);
            Block(t.Place(-w*.145,h+.078,-.36),w*.39,d*.39,.56,top,side,glass);
            for (int j=0; j<3; ++j)
                t.Tile(-w*.145,h+.676,-.59+j*.27,w*.31,.104,glass);
            if (random.Next(2)==0)
                Block(t.Place(.215*w,h+.078,.161*d),1.2,.846,.32,0xc38987,side,glass);
            else
            {
                for (int j=0; j<4; ++j)
                    t.Tile(.22*w,h+.085,.35+j*.21,w*.411,.14,0x44486a,0x648097);
                t.Panel(-w*.343,h+.43,d*.37,.067,.848,0x773c5e);
                t.Disk(-w*.343,h+.864,d*.37,.079,.084,0xff925c,7);
            }
            t.Panel(0,.562,d*.5+.027,w*.86,.855,glass);
            t.Panel(0,1.05,d*.5+.059,w*.94,.155,0xffb665);
            for (double y=h-.44; y>1.46; y-=.825)
            {
                t.Panel(0,y,d*.5+.026,w*.898,.414,glass);
                for (int k=-2; k<=2; ++k)
                    if (random.Next(2)==0) t.Panel(.173*w*k,y,d*.5+.072,w*.132,.289,
                        random.Next(3)==0 ? 0xffca7c : 0xdc8576);
            }
        }

        private static void Lamp(OfficeMesh t)
        {
            // The pavement, tarmac and kerb are separate surfaces. Fade the
            // lamp pool back into the road before it reaches the lane markings.
            t.Tile(0,.142,.305,1.927,.138,0xffcf80);
            t.Tile(0,.145,.937,1.93,1.124,0xb16957,0x423e5d);
            Block(t,.1,.1,1.866,0x724253,0x70435b,0x3e334b);
            t.Panel(0,1.85,.02,.536,.251,0xffbf5f,0xff944a);
            t.Tile(0,1.98,0,.54,.291,0xffeca3);
        }

        private static void Traffic(OfficeMesh t, int color)
        {
            int body=color==0 ? 0xffad43 : color==1 ? 0xe36c5b : color==2 ? 0x64bec2 : 0xe7bdac;
            t.Tile(.095,.012,.07,2.03,.96,0x302d46);
            Block(t,1.74,.79,.315,body,body,0x54395a);
            Block(t.Place(-.097,.315,0),1.038,.724,.201,0x4c4a69,0x363958,0x634459);
            t.Tile(-.13,.554,0,.687,.696,body);
            for (int j=-1; j<=1; j+=2)
            {
                t.Tile(.892,.263,.236*j,.184,.144,0xffe399);
                t.Tile(-.89,.252,.24*j,.112,.156,0xff5135);
            }
        }

        private static void Tree(OfficeMesh t, Random random)
        {
            bool sunny=random.Next(3)==0;
            int leaf=sunny ? 0xce6b54 : 0x43656f;
            int crown=sunny ? 0xffb154 : 0x749581;
            t.Tile(.17,.18,.01,.897,.743,0x453850);
            Block(t,.113,.113,.742,leaf,0x674357,0x514056);
            for (int j=0; j<8; ++j)
            {
                double a=j*Math.PI/4, b=(j+1)*Math.PI/4;
                V3 p=new V3(.53*Math.Cos(a),1,.53*Math.Sin(a));
                V3 q=new V3(.53*Math.Cos(b),1,.53*Math.Sin(b));
                t.Tri(p,q,new V3(0,.38,0),leaf);
                t.Tri(p,q,new V3(-.081,1.6,0),OfficeMesh.Mix(crown,leaf,.39+.32*Math.Cos(a)));
            }
        }

        private static void Tower(OfficeMesh t, double w, double h, int color, int lit, Random rand, int band)
        {
            double l = -.5*w, r = .5*w, y = h;
            double middle=(StreetY+h)*.5, height=h-StreetY;
            int baseTone=OfficeMesh.Mix(color,0x514461,band==2 ? .74 : .22);
            t.Panel(0,middle,0,w,height,color,baseTone);
            t.Panel(-w*.35,middle,.06,w*.30,height,lit,baseTone);
            t.Panel(0,h-.031,.063,w,.061,OfficeMesh.Mix(lit,0xffbd76,.22));
            if (band==2)
            {
                var side = t.Place(-w*.5,0,-.96,-Math.PI*.5);
                side.Panel(0,middle,0,1.924,height,lit,baseTone);
                var shade = t.Place(w*.5,0,-.96,Math.PI*.5);
                shade.Panel(0,middle,0,1.924,height,OfficeMesh.Mix(color,0x514761,.33),baseTone);
                t.Tile(0,h,-.96,w,1.928,lit);
                LowerFloors(t,w,h,lit);
            }
            if (rand.Next(3)==0) t.Panel(0,y+.23,0,w*.7,.46,color);
            if (rand.Next(4)==0) t.Panel(w*.12,y+.65,0,.06,1.35,color);
            if (band==0) return;
            for (int j=0; j<14; ++j)
            {
                double row = y-.28-.40*j;
                if (rand.Next(4)==0) t.Panel(0,row,.09,w*.91,.06,lit);
                else for (int k=0; k<5; ++k)
                    if (rand.Next(3)==0) t.Panel(l+(r-l)*(.11+k*.193),row,.09,w*.107,.14,
                        rand.Next(3)==0 ? 0xffcb76 : OfficeMesh.Mix(lit,0xffaf81,.46));
            }
        }
    }
}
