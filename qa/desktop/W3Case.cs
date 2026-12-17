using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class W3Case
    {
        private static readonly List<string> failures = new List<string>();
        private static OfficeWindow window;
        private static OfficeScene scene;
        private static OfficeCast cast;

        public static void Run()
        {
            failures.Clear();
            var assets = OfficeAssets.Load();
            using (window = new OfficeWindow { FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false, ClientSize=new Size(1280,720) })
            using (var surface = new WglSurface(window))
            using (var canvas = new Canvas3D(assets))
            using (scene = new OfficeScene(canvas))
            using (cast = new OfficeCast(canvas))
            {
                FrameCapture.CheckContext();
                var room = new LocalSession(new Deck(assets.Roster,171));
                room.Open();
                Opening(room.Simulation);
                var route = new W2Route(assets.Roster.Create("M1","K",1),302);
                route.Drive();
                Driver(route.Sim);
                var eyes=new W3Ride(assets.Roster.Create("W2","K",1),314);
                eyes.Drive();
                eyes.Step(12,pitch:.68);
                Check.That(eyes.State.Holders[0]=="cart" && eyes.Player.Pitch>.61,"Cannot look up while driving");
                using (var baseView=Frame(eyes.Sim,null,false))
                using (var up=Frame(eyes.Sim,"driver-up"))
                    Require(Count(up,baseView,0,410,1280,720,Orange)<30,"Hands stuck to screen while looking up");
                Portraits(assets);
                Actions(assets.Roster);
                Crowd(assets.Roster);
                surface.Present();
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            Check.That(failures.Count==0,string.Join(", ",failures));
        }

        private static void Require(bool good, string note)
        {
            if (!good) { failures.Add(note); Console.WriteLine("FAIL " + note); }
        }

        private static Bitmap Frame(OfficeSimulation sim, string name, bool draw = true, int viewer = 0, int fov = 85)
        {
            var size = window.ClientSize;
            var view = new View(sim.Player(viewer),fov);
            var pose = scene.Draw(size.Width,size.Height,sim,view,viewer);
            if (draw) cast.Draw(sim,pose,viewer);
            return FrameCapture.Read(window,name==null ? null : "W3-" + name + ".png");
        }

        private static int Count(Bitmap a, Bitmap b, int left, int top, int right, int bottom, Predicate<Color> filter=null)
        {
            int n=0;
            for (int y=top; y<bottom; y+=2)
            for (int x=left; x<right; x+=2)
            {
                Color c=a.GetPixel(x,y), d=b.GetPixel(x,y);
                if (Math.Abs(c.R-d.R)+Math.Abs(c.G-d.G)+Math.Abs(c.B-d.B)>45 && (filter==null || filter(c))) ++n;
            }
            return n;
        }

        private static bool Orange(Color c) { return c.R>140 && c.R>c.G*1.35 && c.G>c.B*1.8; }
        private static bool White(Color c) { return c.R>180 && c.G>170 && c.B>135; }
        private static bool Teal(Color c) { return c.G>72 && c.G>c.R*2 && c.B>c.R*2; }

        private static void Sleeve(Bitmap frame,Bitmap bare)
        {
            foreach (int x in new[] {0,1040})
            {
                int band=Count(frame,bare,x,580,x+240,720,White);
                int cuff=Count(frame,bare,x,580,x+240,720,Teal);
                Console.WriteLine("Sleeve {0} reflector={1} teal={2}",x,band,cuff);
                Require(cuff>140 && band>100,"Sleeve or band out of shot");
            }
        }

        private static void Opening(OfficeSimulation sim)
        {
            // Fixed opening bearing and eye. A's face should be at x~428, the lift at x~1015.
            using (var bare = Frame(sim,null,false))
            using (var frame = Frame(sim,"entry"))
            {
                int head = Count(frame,bare,338,206,518,414);
                int lift = Count(frame,bare,932,240,1084,356);
                int left = Count(frame,bare,0,500,425,720,Orange);
                int right = Count(frame,bare,855,500,1280,720,Orange);
                Console.WriteLine("Opening: face/hair {0}, covered lift {1}, left {2}, right {3}",head,lift,left,right);
                Require(head>1200,"Opening lacks a visible coworker on the left");
                Require(lift<120,"Actor blocks the exit");
                Require(left>400 && right>400,"Orange gloves missing");
                Require(left<6600 && right<6600,"Idle hands cover lower play area");
                Sleeve(frame,bare);
            }
        }

        private static void Driver(OfficeSimulation sim)
        {
            foreach (int fov in new[] {75,85,105})
            using (var bare = Frame(sim,null,false,0,fov))
            using (var frame = Frame(sim,"driver-"+fov,true,0,fov))
            {
                // Check around the two actual grips, not just anywhere along the screen bottom.
                int offset = fov==75 ? 342 : fov==85 ? 283 : 196;
                foreach (int sign in new[] {-1,1})
                {
                    int x = 640+offset*sign;
                    int fingers = Count(frame,bare,x-65,542,x+65,680,Orange);
                    Console.WriteLine("Grip FOV={0} side={1} orange={2}",fov,sign,fingers);
                    Require(fingers>550,"Empty handle at "+fov+" degrees, side "+sign);
                }
                Require(Count(frame,bare,520,600,760,667)<120,"Hands fused across centre of handle");
                if (fov==85) Sleeve(frame,bare);
            }
        }

        private static void Aim(OfficeSimulation sim,PlanPoint target,double pitch=-.22)
        {
            var p=sim.Player(0);
            var d=target-p.Position;
            sim.Tick(new[]{new PlayerIntent(sim.Current.RoundId,0,sim.Current.Tick+1) {
                YawDelta=Math.Atan2(d.X,-d.Y)-p.Yaw, PitchDelta=pitch-p.Pitch
            }});
        }

        private static void Face(W2Route route,int index,double x,double z, string name=null)
        {
            var sim=route.Sim;
            var body=sim.Passenger(index);
            route.Walk(x,z);
            Aim(sim,body.Position);
            route.Step(10);
            using (var bare=Frame(sim,null,false))
            using (var portrait=Frame(sim,"portrait-"+(name??body.Id)))
            {
                int visible=Count(portrait,bare,464,121,816,521);
                int skin=Count(portrait,bare,475,153,805,445,c=>c.R>203 && c.R>c.G+31 && c.G>c.B+18);
                Console.WriteLine("Portrait {0}: head/torso {1}, lit skin {2}",body.Id,visible,skin);
                Require(visible>5200,"Missing head and chest on "+body.Id);
                Require(skin>1000,"Face too dark to read on "+body.Id);
            }
        }

        private static void Portraits(OfficeAssets assets)
        {
            var roster=assets.Roster;
            var tour=new W2Route(roster.Create("M1","K",4),303);
            var sim=tour.Sim;
            using (var bare=Frame(sim,null,false))
            using (var opening=Frame(sim,"team"))
                Require(Count(opening,bare,0,320,84,510)<400,"Teammate head inside opening camera");
            tour.Walk(12,11.97);
            Aim(sim,sim.Player(1).Position);
            using (var crew=Frame(sim,"helper"))
            {
                sim.Tick(null,new[] {1,2,3});
                using (var after=Frame(sim,null))
                {
                    int teammate=Count(crew,after,460,157,830,601);
                    Console.WriteLine("Teammates before vs after disconnect: "+teammate);
                    Require(teammate>3150,"No teammate visible or still visible after disconnect");
                }
            }
            Face(tour,0,10.78,12.78);
            Face(tour,5,9.29,14.53);
            tour.Walk(8.9,12.05);
            Face(tour,4,5.14,10.82);
            Face(tour,1,5.04,4.95);
            tour.Walk(5.1,8.04);
            tour.Walk(19.2,8.04);
            Face(tour,6,18.99,7.99);
            Face(tour,2,18.84,11.11);
            Face(tour,3,19.93,4.89);
            var leaf=new W2Route(roster.Create("M2","P",1),304);
            leaf.Walk(12,12);
            leaf.Walk(19,12);
            Face(leaf,2,18.85,11.08);
        }
    }
}
