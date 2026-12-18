using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class DepartmentCase
    {
        private const int W=720,H=405;
        [DllImport("opengl32")]
        private static extern void glReadPixels(int x,int y,int w,int h,uint format,uint type,[Out] float[] depth);
        [DllImport("opengl32",EntryPoint="glReadPixels")]
        private static extern void ReadRgb(int x,int y,int w,int h,uint format,uint type,[Out] byte[] colors);

        public static void Run()
        {
            var assets=OfficeAssets.Load();
            var themes=new HashSet<int>();
            var variations=new HashSet<int>();
            var shapes=new List<bool[]>();
            var light=new Dictionary<int,Color>();
            var cues=new Dictionary<int,Color>();
            int missingLandmarks=0;
            using (var window=new OfficeWindow{FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,
                ClientSize=new Size(W,H)})
            using (var surface=new WglSurface(window,0))
            using (var canvas=new Canvas3D(assets))
            using (var cast=new OfficeCast(canvas))
            using (var game=new OfficeScene(canvas))
            using (var plain=new OfficeScene(canvas))
            {
                FrameCapture.CheckContext();
                for(int seed=0;seed<512 && variations.Count<18;seed++)
                {
                    var shift=Deck.ForTower(assets.Roster,seed).Draw(1);
                    var sim=OfficeSimulation.Open(shift,2001+seed);
                    var map=sim.Effects.Tower.Map(0);
                    if(!variations.Add(10*map.Number+map.Layout)) continue;
                    CheckHeading(map.Number);
                    CheckShortcut(map);
                    CheckBounds(map,canvas);
                    if(map.Number==38 && map.Layout==0) FlowerAboveLeaves(map,canvas);
                    var test=new Survey(sim,shift.Tower.Floors[0],window,canvas,cast,game,plain);
                    if(!test.SeenFromHallAndAcrossRoom()) ++missingLandmarks;
                    if(themes.Add(map.Number))
                    {
                        shapes.Add(test.Silhouette);
                        light.Add(map.Number,test.LandingLight());
                        if(map.Number==3 || map.Number==8 || map.Number==12 || map.Number==16)
                            cues.Add(map.Number,test.SideMark());
                    }
                }
                surface.Present();
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            for(int i=1;i<shapes.Count;i++)
            for(int j=0;j<i;j++)
            {
                int area=0,different=0;
                for(int k=0;k<shapes[i].Length;k++)
                {
                    if(shapes[i][k] || shapes[j][k]) ++area;
                    if(shapes[i][k]!=shapes[j][k]) ++different;
                }
                Check.That(different>area*.12,"Landmark profiles indistinguishable without colour");
            }
            Console.WriteLine("Department themes={0}, variations={1}, missingLandmarks={2}",
                themes.Count,variations.Count,missingLandmarks);
            Check.That(themes.Count==9 && variations.Count==18 && missingLandmarks==0,
                "Missing tall, animated department artwork or arrival feature");
            Check.That((light[3].R-light[3].B)-(light[12].R-light[12].B)>18,
                "The night kitchen and quiet lounge have indistinguishable floor light");
            Check.That((light[23].R-light[23].G)-(light[38].R-light[38].G)>18,
                "Missing reflected colour from studio and greenhouse fixtures");
            Check.That(cues[3].G>cues[3].R && cues[8].R>cues[8].B+20,
                "The two belts need different food and parcel cues");
            Check.That(cues[12].R>cues[12].B+10 && cues[16].R>cues[16].B+10,
                "Missing warm spring cushions beside the arrows");
        }

        private static void FlowerAboveLeaves(FloorMap map,Canvas3D canvas)
        {
            // Draw the potted plant on its own. Sunlit windows, lamps and
            // flowers on the arch must not be counted as visible petals.
            var view=new View(new V3(9.475,1.55,13.7),-.801,0,85);
            int minimum=int.MaxValue;
            var rgb=new byte[192*144*3];
            for(int tick=0;tick<150;tick++)
            {
                canvas.World(W,H,view,0);
                GL.glBegin(GL.Triangles);
                try { DepartmentArt.Motion(new OfficeMesh(canvas.Assets),map,tick); }
                finally { GL.glEnd(); }
                ReadRgb(308,203,192,144,0x1907,0x1401,rgb);
                FrameCapture.CheckGl();
                int petals=0;
                for(int i=0;i<rgb.Length;i+=3)
                    if(rgb[i]>215 && rgb[i]>rgb[i+1]+18 && rgb[i+1]>rgb[i+2]+35) ++petals;
                minimum=Math.Min(minimum,petals);
            }
            Console.WriteLine("  38F flower minimum pixels="+minimum);
            // A 44 cm flower head at four metres spans about 43 pixels.
            Check.That(minimum>810,"The central flower is hidden under its own foliage");
        }

        private static void CheckHeading(int number)
        {
            string name=number==1?"地下停车场":number==3?"深夜食堂":number==8?"快递部":number==12?"午休中心":
                number==16?"大会场":number==23?"直播间":number==28?"公司中庭":number==38?"空中花园":"屋顶停机坪";
            string code=number==1?"B1":number.ToString("00")+"F";
            string heading=SignPainter.Department(number);
            Check.That(heading.Contains(name) && heading.Contains(code),
                "Wrong floor label "+heading);
        }

        private static void CheckBounds(FloorMap map,Canvas3D canvas)
        {
            // Orthographic plan at 1 cm per pixel, clipped at head height.
            // Include the start and two off-centre poses of the ornaments.
            var b=map.Landmark;
            canvas.World(W,H,new View(V3.At(b.Center,3),0,-Math.PI*.5,85));
            GL.glMatrixMode(GL.Projection);
            GL.glLoadIdentity();
            GL.glOrtho(-W*.005,W*.005,-H*.005,H*.005,1.1,3.01);
            GL.glMatrixMode(GL.ModelView);
            var mesh=new OfficeMesh(canvas.Assets);
            GL.glBegin(GL.Triangles);
            try
            {
                DepartmentArt.Landmark(mesh,map);
                foreach(int tick in new[]{0,38,116}) DepartmentArt.Motion(mesh,map,tick);
            }
            finally { GL.glEnd(); }
            var depth=new float[W*H];
            glReadPixels(0,0,W,H,0x1902,0x1406,depth);
            FrameCapture.CheckGl();
            int outside=0,solid=0;
            for(int j=0;j<H;j++)
            for(int i=0;i<W;i++)
            {
                if(depth[j*W+i]>=1) continue;
                double dx=Math.Abs(i+.5-W*.5)*.01-b.Width*.5;
                double dz=Math.Abs(j+.5-H*.5)*.01-b.Depth*.5;
                if(dx>.05 || dz>.05) ++outside;
                if(dx<0 && dz<0) ++solid;
            }
            Check.That(outside==0 && solid>b.Width*b.Depth*9200,
                map.Number+"F exhibit leaves its footprint or looks walkable: outside="+outside+" solid="+solid);
        }

        // Test a real, cart-width trip through the moving partition in each department.
        private static void CheckShortcut(FloorMap map)
        {
            PlanPoint from,to;
            switch(map.Number)
            {
                case 1: from=new PlanPoint(1.5,5); to=new PlanPoint(1.5,19); break;
                case 3: from=new PlanPoint(-4,13.5); to=new PlanPoint(12,13.5); break;
                case 8: from=new PlanPoint(1.5,5); to=new PlanPoint(1.5,19); break;
                case 12: from=new PlanPoint(3,17.5); to=new PlanPoint(3,26); break;
                case 16: from=new PlanPoint(2,2); to=new PlanPoint(2,10); break;
                case 23: from=new PlanPoint(-4,6); to=new PlanPoint(3.5,6); break;
                case 28: from=new PlanPoint(2,2); to=new PlanPoint(2,10); break;
                case 38: from=new PlanPoint(21,13.5); to=new PlanPoint(28,13.5); break;
                case 50: from=new PlanPoint(21,13.5); to=new PlanPoint(28,13.5); break;
                default: throw new InvalidOperationException("Unknown floor");
            }
            double r=OfficeLayout.CartRadius;
            Check.That(map.CanStand(from,r) && map.CanStand(to,r) && map.CanPass(from,to,r)==(map.Layout==0),
                "Shortcut doesn't match selected floor plan "+map.Number);
        }

        private sealed class Survey
        {
            private readonly OfficeSimulation sim;
            private readonly FloorMap map;
            private readonly OfficeWindow window;
            private readonly Canvas3D canvas;
            private readonly OfficeCast cast;
            private readonly OfficeScene game,plain;
            private readonly OfficeEffects without;
            private readonly string prefix;
            internal bool[] Silhouette;

            public Survey(OfficeSimulation sim,TowerFloor floor,OfficeWindow window,Canvas3D canvas,OfficeCast cast,
                OfficeScene game,OfficeScene plain)
            {
                this.sim=sim;
                this.window=window;
                this.canvas=canvas;
                this.cast=cast;
                this.game=game;
                this.plain=plain;
                map=sim.Effects.Tower.Map(0);
                prefix="D8-"+map.Number.ToString("00")+"-"+map.Layout+"-";
                // A second renderer gets an independent guest map. Omit only the
                // sculpture and its companion furniture facing the passenger lift.
                var keep=map.Blocks.Where(b=>b.Kind!=BlockKind.Landmark &&
                    !b.Contains(new PlanPoint(16.9,10.4)));
                var stripped=new FloorMap(floor,keep,map.Stations,map.Toys,map.Signs);
                var riders=Enumerable.Range(0,sim.Current.Total).Select(sim.Passenger).ToArray();
                var counts=Enumerable.Range(0,4).Select(sim.Effects.Tower.Remaining).ToArray();
                var tower=new TowerState(new[]{stripped,null,null,null},1,counts,riders,null,null);
                without=new OfficeEffects(sim.Current,sim.Effects.Gear,sim.Cart,riders,null,tower);
            }

            private View Look(double x,double z)
            {
                var point=map.Landmark.Center;
                return new View(new V3(x,1.55,z),Math.Atan2(point.X-x,z-point.Y),0,85);
            }

            public Color LandingLight()
            {
                var view=new View(new V3(12,1.55,14.4),0,-Math.PI*.5,75);
                return Swatch(view,"landing light",344,188);
            }

            public Color SideMark()
            {
                var pad=map.Toys[0];
                var view=new View(V3.At(pad.Center,1.55),Math.Atan2(pad.Direction.X,-pad.Direction.Y),
                    -Math.PI*.5,85);
                return Swatch(view,"main pad",548,186);
            }

            private Color Swatch(View view,string title,int left,int top)
            {
                game.Draw(W,H,sim,view,0);
                int r=0,g=0,b=0;
                using(var picture=FrameCapture.Read(window))
                for(int y=top;y<top+32;y++)
                for(int x=left;x<left+32;x++)
                {
                    var c=picture.GetPixel(x,y);
                    r+=c.R;g+=c.G;b+=c.B;
                }
                var result=Color.FromArgb(r/1024,g/1024,b/1024);
                Console.WriteLine("  {0}{1} {2}",prefix,title,result);
                return result;
            }

            // Compare only the area above eye level. Floor reflections, ambient
            // shadows and a new paint colour on the same cubicle don't count.
            private float[] Draw(View view,bool omit,string photo=null)
            {
                Check.That(map.CanStand(new PlanPoint(view.Eye.X,view.Eye.Z),OfficeLayout.PlayerRadius),
                    "Camera in a solid "+prefix+photo);
                var frame=omit?without:sim.Effects;
                var pose=(omit?plain:game).Draw(W,H,sim.Current,frame,sim.Cart,view,0);
                int rows=(int)(H*.5+W*.5*Math.Tan(view.Pitch)/Math.Tan(view.Fov*Math.PI/360));
                var depth=new float[W*rows];
                glReadPixels(0,H-rows,W,rows,0x1902,0x1406,depth);
                FrameCapture.CheckGl();
                if(photo!=null)
                {
                    cast.Reset();
                    cast.Draw(sim,pose,0);
                    using(FrameCapture.Read(window,prefix+photo+".png")) {}
                }
                return depth;
            }

            // Removing a block can also change the detail on neighbouring
            // furniture. Match the isolated sculpture (or lift canopy) at the
            // same depth before crediting any newly visible surface to it.
            private float[] Isolated(View view,bool arrival,int length)
            {
                canvas.World(W,H,view,0);
                var mesh=new OfficeMesh(canvas.Assets);
                GL.glBegin(GL.Triangles);
                try
                {
                    if(arrival)
                    {
                        var station=map.Blocks.Single(block=>block.Contains(new PlanPoint(16.9,10.4)));
                        DepartmentArt.For(map.Number).Canopy(mesh,station);
                    }
                    else
                    {
                        DepartmentArt.Landmark(mesh,map);
                        DepartmentArt.Motion(mesh,map,0);
                    }
                }
                finally { GL.glEnd(); }
                var depth=new float[length];
                glReadPixels(0,H-length/W,W,length/W,0x1902,0x1406,depth);
                FrameCapture.CheckGl();
                return depth;
            }

            private int Visible(View view,string photo,int left,int right)
            {
                var image=Draw(view,false,photo);
                var removed=Draw(view,true);
                var target=Isolated(view,photo=="arrival",image.Length);
                if(photo=="close") Silhouette=new bool[image.Length];
                int landmarkPixels=0;
                for(int i=left;i<image.Length;i+=W)
                for(int j=i;j<i+right-left;j++)
                    if(image[j]+.00001f<removed[j] && Math.Abs(image[j]-target[j])<.000001f)
                    {
                        ++landmarkPixels;
                        if(photo=="close") Silhouette[j]=true;
                    }
                return landmarkPixels;
            }

            private byte[] UpperColors(View view,bool reduced)
            {
                game.Draw(W,H,sim,view,0,reduced);
                using(var picture=FrameCapture.Read(window))
                {
                    var region=new Rectangle(190,36,340,166);
                    var bits=picture.LockBits(region,System.Drawing.Imaging.ImageLockMode.ReadOnly,picture.PixelFormat);
                    var pixels=new byte[region.Width*region.Height*3];
                    try
                    {
                        for(int y=0;y<region.Height;y++)
                            Marshal.Copy(IntPtr.Add(bits.Scan0,y*bits.Stride),pixels,region.Width*3*y,region.Width*3);
                    }
                    finally { picture.UnlockBits(bits); }
                    return pixels;
                }
            }

            public bool SeenFromHallAndAcrossRoom()
            {
                var close=Look(map.Landmark.Center.X+3.3,map.Landmark.Center.Y+3.2);
                int first=Visible(new View(sim.Player(0),75),"first",0,306);
                int arrival=Visible(new View(V3.At(map.BlueArrival,1.55),Math.PI,-.10,85),"arrival",178,498);
                int across=Visible(Look(22.3,17.5),"far",289,431);
                int rear=Visible(Look(2.1,8.1),"rear",166,554);
                int hero=Visible(close,"close",182,538);
                bool legible=LitNameAndNumber();
                int detail=BackOfDepartment();
                var before=UpperColors(close,false);
                var still=UpperColors(close,true);
                for(int i=0;i<43;i++) sim.Tick(null);
                var after=UpperColors(close,false);
                int motion=0;
                for(int i=0;i<after.Length;i+=3)
                    if(Math.Abs(after[i]-before[i])+Math.Abs(after[i+1]-before[i+1])+
                        Math.Abs(after[i+2]-before[i+2])>48) ++motion;
                Check.That(still.SequenceEqual(UpperColors(close,true)),"Moving sculpture in reduced motion "+prefix);
                Console.WriteLine("  {0}first={1} arrival={2} far={3} rear={4} close={5} motion={6} litTitle={7} wing={8}",
                    prefix,first,arrival,across,rear,hero,motion,legible,detail);
                return first>275 && arrival>220 && across>115 && rear>550 && hero>7000 && motion>16 && legible && detail>180;
            }

            private int BackOfDepartment()
            {
                var b=map.Blocks.First(block=>map.Number==3?block.Kind==BlockKind.Bench:
                    map.Number==12||map.Number==16||map.Number==28?block.Kind==BlockKind.Stage:block.Kind==BlockKind.Partition);
                double yaw=map.Number==23?-Math.PI*.5:(map.Number==38||map.Number==50)?Math.PI*.5:(map.Number==8||map.Number==1)?0:Math.PI;
                var eye=V3.At(b.Center,1.55)+new V3(-Math.Sin(yaw),0,Math.Cos(yaw))*3.65;
                var view=new View(eye,yaw,0,85);
                // Look for the lighting and overhead geometry of the dining
                // tables, sorting gantry, quiet wing, dais, set or trellis.
                var pixels=Draw(view,false,"wing");
                int total=0;
                for(int y=84;y<122;y++)
                for(int x=180;x<540;x++)
                {
                    float raw=pixels[y*W+x];
                    double m=View.Near*View.Far/(View.Far-raw*(View.Far-View.Near));
                    if(m>2.31 && m<4.2) ++total;
                }
                return total;
            }

            private bool LitNameAndNumber()
            {
                var b=map.Blocks.Single(block=>block.Contains(new PlanPoint(16.9,10.4)));
                var eye=new V3(b.Center.X,1.55,b.MinY-3.8);
                var view=new View(eye,Math.PI,Math.Atan2(.88,3.91),75);
                Draw(view,false,"sign");
                using(var picture=FrameCapture.Read(window))
                {
                    // The title has a luminous number at the left and a name
                    // at the right. A blank lightbox or a blocked sign fails.
                    for(int x=274;x<=366;x+=92)
                    {
                        int ink=0,light=0;
                        for(int j=188;j<217;j++)
                        for(int i=x;i<x+79;i++)
                        {
                            var c=picture.GetPixel(i,j);
                            if(c.R+c.G+c.B<371) ++ink;
                            if(c.R>221 && c.G>215 && c.B>174) ++light;
                        }
                        if(light<146 || ink<360) return false;
                    }
                }
                return true;
            }
        }
    }
}
