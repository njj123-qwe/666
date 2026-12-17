using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W2Case
    {
        private static readonly List<string> failures = new List<string>();
        private static OfficeScene scene;
        private static OfficeWindow window;

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            failures.Clear();
            using (window = new OfficeWindow { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, ClientSize = new Size(1280, 720) })
            using (var surface = new WglSurface(window))
            using (var canvas = new Canvas3D(assets))
            using (scene = new OfficeScene(canvas))
            {
                FrameCapture.CheckContext();
                var room = new LocalSession(new Deck(assets.Roster, 171));
                room.Open();
                var sim = room.Simulation;
                VerifyRoom(sim);
                VerifyWindows(sim);
                VerifyIdle(assets);
                VerifyVehicle(assets);
                VerifyPhone(assets);
                VerifyWaxAndDelivery(assets);
                VerifyChairs(assets);
                VerifyCrossing(assets);
                surface.Present();
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            Check.That(failures.Count==0,string.Join(", ",failures));
        }

        private static View At(double x, double z, double bearing, double up = -7, double y = 1.55)
        {
            Check.That(OfficeLayout.CanStand(new PlanPoint(x,z),.31),"Unreachable camera at " + x + " " + z);
            return new View(new V3(x,y,z),bearing*Math.PI/180,up*Math.PI/180,85);
        }

        private static Bitmap Capture(OfficeSimulation sim, View view, string name, int slot = -1)
        {
            var size = window.ClientSize;
            scene.Draw(size.Width,size.Height,sim,view,slot);
            return FrameCapture.Read(window,name==null ? null : "W2-" + name + ".png");
        }

        private static void Require(bool good, string note)
        {
            if (good) return;
            failures.Add(note);
            Console.WriteLine("FAIL " + note);
        }

        private static void VerifyRoom(OfficeSimulation sim)
        {
            foreach (int width in new[] {1920,1280})
            {
                window.ClientSize = new Size(width,width*9/16);
                Check.That(window.ClientSize.Width==width,"Viewport unexpectedly resized");
                using (var frame = Capture(sim,new View(sim.Player(0),85),"entry-"+width,0)) VerifyEntry(frame);
            }
            Photo(sim,At(12,10,0),"aisle");
            Photo(sim,At(12,1,180),"reverse");
            Photo(sim,At(4.7,10,-67,-1),"west");
            Photo(sim,At(8.7,12.35,-14,-21),"desk");
            Photo(sim,At(4.3,5,0,-2),"tea");
            Photo(sim,At(4,10.7,180,-3),"print");
            Photo(sim,At(19.2,10.3,173,-5),"meeting");
            Photo(sim,At(23.62,.42,-137,14),"corner");
            Wayfinding(sim,At(4.3,5,0),new V3(4.3,2.28,2.39),"Tea");
            Wayfinding(sim,At(4,10.7,180),new V3(3.6,2.28,13.18),"Printer");
            Wayfinding(sim,At(19.2,10.3,173),new V3(20.02,2.28,13.14),"Meeting");
            var teaView = At(4.3,5,0,-2);
            using (var picture=Capture(sim,teaView,null))
            {
                var contact=Sample(picture,teaView,new V3(2.701,1.003,2.455));
                var open=Sample(picture,teaView,new V3(2.701,1.003,2.622));
                Console.WriteLine("Cup contact green="+contact.G+", open counter="+open.G);
                Require(open.G>contact.G+12,"Cup loses its contact shadow");
            }
            using (var picture = Capture(sim,new View(sim.Player(0),85),null))
            {
                int leaves = 0;
                for (int j=238; j<415; j+=2)
                for (int i=118; i<616; i+=2)
                {
                    var c = picture.GetPixel(i,j);
                    if (c.G>c.R+9 && c.G>c.B+39 && c.G>82) ++leaves;
                }
                Console.WriteLine("Entry greenery " + leaves);
                Require(leaves>125,"No green planting on the entrance island");
            }
        }

        // The entire ray through a window must end on geometry, even from a
        // legal standing position almost against the sill. Keep street detail
        // in the test too, so a plain backdrop cannot hide floating towers.
        private static void VerifyWindows(OfficeSimulation sim)
        {
            Photo(sim,At(.5,9,-90,-45),"street");
            Photo(sim,At(.5,9,-90,45),"sky");
            Photo(sim,At(.5,9,-90,-22),"rooftops");
            Photo(sim,At(.32,9,-90,-69.85),"sill");
            Photo(sim,At(23.68,9,119,-48),"east-street");
            VerifySolidFloor(sim);
            using (var street=Capture(sim,At(.5,9,-90,-45),null))
            {
                int highlights=0, shadows=0;
                for (int j=352; j<545; j+=2)
                for (int i=200; i<1080; i+=2)
                {
                    var c=street.GetPixel(i,j);
                    if (c.R>=209 && c.G>=122 && c.R>c.B+60) ++highlights;
                    if (c.R<117 && c.G<101 && c.B<136) ++shadows;
                }
                Console.WriteLine("Street highlights "+highlights+", shadows "+shadows);
                Require(highlights>100 && shadows>1500,"No lit street and shadow detail beneath the window");
            }

            var angles = new[] { At(.32,9,-90), At(23.68,9,90), At(5,.32,0), At(7,15.68,180),
                At(.32,.32,-45), At(23.68,.32,45), At(.32,15.68,-135), At(23.68,15.68,135) };
            window.ClientSize=new Size(512,320);
            int views=0, leaks=0, pixels=0;
            foreach (var v in angles)
            foreach (double pitch in new[] {-1.22,-.785,-.38,.38,.785,1.22})
            for (int i=-1; i<=1; ++i)
            {
                var view=new View(v.Eye,v.Yaw+.61*i,pitch,i<0 ? 75 : i>0 ? 105 : 85);
                scene.Draw(window.ClientSize.Width,window.ClientSize.Height,sim,view);
                int clear=FrameCapture.Uncovered(window);
                if (clear!=0) ++leaks;
                pixels+=clear;
                ++views;
            }
            Console.WriteLine("Window edges: "+leaks+"/"+views+" views with gaps, uncovered "+pixels);
            Require(leaks==0,"Window edges expose the clear colour");
            window.ClientSize=new Size(1280,720);
        }

        private static void VerifySolidFloor(OfficeSimulation sim)
        {
            // This patch beside the lift contains no reflected fixture. Track
            // floor points while sidestepping. Street lights below the floor
            // would shift with a very different parallax from the tile grain.
            var camera=At(12,6,0,-13);
            const double move=.32;
            using (var left=Capture(sim,camera,null))
            using (var right=Capture(sim,At(12+move,6,0,-13),null))
            {
                double f=640/Math.Tan(camera.Fov*Math.PI/360);
                int mismatched=0, samples=0;
                for (int j=435; j<=520; ++j)
                {
                    double depth=camera.Eye.Y/(-Math.Sin(camera.Pitch)+(j+.5-360)/f*Math.Cos(camera.Pitch));
                    double shift=f*move/depth;
                    for (int i=200; i<=338; ++i)
                    {
                        double coord=i-shift;
                        int k=(int)coord;
                        double a=right.GetPixel(k,j).R, b=right.GetPixel(k+1,j).R;
                        ++samples;
                        if (Math.Abs(left.GetPixel(i,j).R-(a+(b-a)*(coord-k)))>=8) ++mismatched;
                    }
                }
                // Allow a few subpixel differences at diagonal grout and shadow edges.
                Console.WriteLine("Lift approach floor reprojection outliers "+mismatched+"/"+samples);
                Require(mismatched<12,"Exterior lights show through the polished floor");
            }
        }

        private static Color Sample(Bitmap picture, View view, V3 p)
        {
            PointF point;
            Check.That(view.Project(p,picture.Width,picture.Height,out point),"Material out of frame");
            return picture.GetPixel((int)point.X,(int)point.Y);
        }

        private static void VerifyIdle(OfficeAssets assets)
        {
            var camera=At(12,10.6,1,-12);
            var a=OfficeSimulation.Open(assets.Roster.Create("W2","K",1),92);
            using (var expected=Capture(a,camera,null))
            foreach (var name in new[] {"M1","T2"})
            {
                var test=OfficeSimulation.Open(assets.Roster.Create(name,"K",1),93);
                using (var frame=Capture(test,camera,null))
                    Check.That(Changed(expected,frame)==0,"A dormant incident changed its surroundings");
            }
        }

        private static void Wayfinding(OfficeSimulation sim, View camera, V3 p, string name)
        {
            PointF point;
            Check.That(camera.Project(p,1280,720,out point),"Landmark out of frame");
            using (var picture = Capture(sim,camera,null))
            {
                int lit = 0, dark = 0;
                for (int j=(int)point.Y-24; j<(int)point.Y+24; ++j)
                for (int i=(int)point.X-74; i<(int)point.X+74; ++i)
                {
                    var c = picture.GetPixel(i,j);
                    if (c.R>=209 && c.G>201 && c.B>151) ++lit;
                    if (c.R<93 && c.G<130 && c.B<136) ++dark;
                }
                Console.WriteLine(name+" sign foreground " + lit + ", background " + dark);
                Require(lit>350 && dark>1000,name+" missing readable lettering");
            }
        }

        private static void Photo(OfficeSimulation sim, View view, string name)
        {
            using (var shot = Capture(sim,view,name))
            {
                var colors = new HashSet<int>();
                int clear = FrameCapture.Uncovered(window);
                for (int j=0; j<shot.Height; j+=6)
                for (int i=0; i<shot.Width; i+=6)
                {
                    int c = shot.GetPixel(i,j).ToArgb();
                    colors.Add(c&0xf0f0f0);
                }
                Console.WriteLine(name+" distinct 12-bit colours " + colors.Count + " uncovered " + clear);
                Require(colors.Count>65 && clear==0,name+" unfilled scene or missing detail");
            }
        }

        private static int Changed(Bitmap a, Bitmap b, int left=0, int top=0, int right=1280, int bottom=720)
        {
            int count = 0;
            for (int j=top; j<bottom; j+=2)
            for (int i=left; i<right; i+=2)
            {
                var c = a.GetPixel(i,j);
                var d = b.GetPixel(i,j);
                if (Math.Abs(c.R-d.R)+Math.Abs(c.G-d.G)+Math.Abs(c.B-d.B)>45) ++count;
            }
            return count;
        }

        private static void VerifyVehicle(OfficeAssets assets)
        {
            var r = new W2Route(assets.Roster.Create("W1","K",1),6);
            var pad = new W2Route(assets.Roster.Create("W1","P",1),7);
            var v = At(12.35,15.46,41,-32,1.42);
            using (var brake = Capture(r.Sim,v,"brake"))
            using (var mat = Capture(pad.Sim,v,"mat"))
            {
                int diff = Changed(brake,mat);
                Console.WriteLine("Gear changed " + diff);
                Require(diff>2300,"No visible orange pad vs blue brake");
            }
            var pose = scene.Draw(1280,720,r.Sim,v,0);
            Check.Near(13.565,pose.Seat(0).X,"Near seat left");
            Check.Near(13.62,pose.Seat(0).Z,"Near seat stagger");
            Check.Near(1.038,pose.Handle.Y,"Unheld bar");
            Check.Near(14.445,pose.Handle.Z,"Handle sits behind cart");
            r.Drive();
            v = new View(r.Sim.Player(0),85);
            pose = scene.Draw(1280,720,r.Sim,v,0);
            Check.Near(14.02,pose.Grip(.22).X,"Driver right grip");
            PointF point;
            Check.That(pose.Driving && v.Project(pose.Handle,1280,720,out point),"Driver grip offscreen");
            using (var driver = FrameCapture.Read(window,"W2-driver.png"))
            using (var bystander = Capture(r.Sim,v,null))
            {
                int changed = Changed(driver,bystander,492,635,788,661);
                Console.WriteLine("Visible driver grip " + changed);
                Require(changed>1100,"Missing raised handle at measured grip line");
            }
            var onlooker = scene.Draw(1280,720,r.Sim,v,-1);
            Check.Near(1.038,onlooker.Handle.Y,"Driver pose leaked to spectators");
            foreach (int width in new[] {1680,1280})
            foreach (int field in new[] {75,105})
            {
                window.ClientSize=new Size(width,720);
                var driver=new View(r.Sim.Player(0),field);
                var handle=scene.Draw(width,720,r.Sim,driver,0);
                Check.That(driver.Project(handle.Grip(-.21),width,720,out point),"Left hand projection offscreen");
                Check.Near(648,point.Y,"Grip moved vertically at "+field+" degrees",.5);
                using (var first=FrameCapture.Read(window,"W2-driver-"+width+"-"+field+".png"))
                using (var world=Capture(r.Sim,driver,null))
                {
                    int count=Changed(first,world,(int)point.X-14,635,(int)point.X+14,661);
                    Console.WriteLine("Projected left grip width={0}, FOV={1}, y={2}, samples={3}",width,field,point.Y,count);
                    Require(count>96,"Grip geometry moved away from the raised hand");
                }
            }
            r.Step(10,right:-1);
            r.Step(23,forward:1);
            Check.That(r.Sim.Cart.Speed>3,"Moving cart test requires real motion");
            Photo(r.Sim,At(11.25,14.4,50,-31,1.22),"moving");
        }

        private static void VerifyPhone(OfficeAssets assets)
        {
            var r = new W2Route(assets.Roster.Create("M1","K",1),9);
            var v = At(12.85,5.9,-8,2);
            using (var quiet = Capture(r.Sim,v,"lift"))
            {
                r.Trigger();
                r.Step(17);
                using (var alert = Capture(r.Sim,v,"phone"))
                {
                    int diff = Changed(quiet,alert);
                    Console.WriteLine("Speaker changed "+diff);
                    Require(diff>200,"No speaker light");
                }
                scene.Draw(1280,720,r.Sim,v,0,true);
                using (var still=FrameCapture.Read(window))
                {
                    r.Step(17);
                    scene.Draw(1280,720,r.Sim,v,0,true);
                    using (var later=FrameCapture.Read(window))
                        Check.That(Changed(still,later)==0,"Reduced motion speaker still pulses");
                }
                r.Step(use:true);
                Check.That(r.Sim.Current.Incident.Phase==IncidentPhase.Cancelled,"Missed mute");
                using (var quietAgain=Capture(r.Sim,v,null))
                    Require(Changed(quiet,quietAgain)<15,"Speaker remained on after E");
            }
        }

        private static void VerifyWaxAndDelivery(OfficeAssets assets)
        {
            var r = new W2Route(assets.Roster.Create("W1","K",1),10);
            var v = At(11.23,8.35,84,-19);
            using (var quiet = Capture(r.Sim,v,null))
            {
                r.Trigger();
                r.At(120);
                using (var warn = Capture(r.Sim,v,"wax-warning"))
                {
                    using (var south=Capture(r.Sim,At(12,11,0,-29),"wax-detour")) {}
                    r.At(255);
                    using (var active = Capture(r.Sim,v,"wax-active"))
                    {
                        int before = Changed(quiet,warn), change = Changed(warn,active), after = Changed(quiet,active);
                        Console.WriteLine("Wax " + before+" warning, "+change+" transition, "+after+" active");
                        Require(before>1800 && change>1800 && after>1800,"Wax risk and forecast must both be visible and distinct");
                    }
                }
                r.At(600);
                using (var again = Capture(r.Sim,v,null))
                    Require(Changed(quiet,again)<15,"Wax persisted past its deadline");
            }
            var door = At(12,6,0,-13);
            using (var empty = Capture(r.Sim,door,null))
            {
                r.Walk(12,3.57);
                r.Step(20);
                Check.That(r.Sim.Current.Progress["A"]>0,"A needs to enter the lift");
                using (var partial = Capture(r.Sim,door,"stamping"))
                {
                    r.Step(32);
                    Check.That(r.Sim.Current.Delivered.Contains("A"),"A not delivered");
                    using (var stamped = Capture(r.Sim,door,"stamped"))
                    {
                        int held = Changed(empty,partial), confirmed = Changed(partial,stamped);
                        Console.WriteLine("Lift response " + held + " progress, " + confirmed + " confirmed");
                        Require(held>200 && confirmed>200,"Green zone ignored an actual stamp");
                    }
                }
            }
        }

        private static void VerifyChairs(OfficeAssets assets)
        {
            var r = new W2Route(assets.Roster.Create("T1","P",1),11);
            var v = At(4.7,10.45,-26,-17);
            var crossing = At(12,10.6,-21,-17);
            using (var before = Capture(r.Sim,v,null))
            using (var clear = Capture(r.Sim,crossing,null))
            {
                r.Trigger();
                r.At(55);
                using (var queue = Capture(r.Sim,v,"chairs-queue"))
                    Require(Changed(before,queue)>3100,"No queued chairs");
                r.Walk(12,8);
                r.At(290);
                Check.That(r.Sim.Effects.Leader==0,"No leading chair to stop");
                using (var passing = Capture(r.Sim,crossing,"chairs-moving"))
                    Require(Changed(clear,passing)>1300,"Chair movement invisible");
                r.Step(use:true);
                Check.That(r.Sim.Current.Incident.Phase==IncidentPhase.Cancelled,"Real E did not stop the train");
                using (var after = Capture(r.Sim,crossing,"chairs-stopped"))
                    Require(Changed(clear,after)<15,"Train marks remained after E");
            }
        }

        private static void VerifyCrossing(OfficeAssets assets)
        {
            var r = new W2Route(assets.Roster.Create("T2","P",2),12);
            r.ParkAtCrossing();
            var v = At(9.6,8,90,-12);
            r.Trigger(1);
            // Same line of dashes. At 210 the lead is still far behind this camera.
            r.At(210);
            using (var cart = Capture(r.Sim,v,"parked"))
            {
                r.At(300);
                Check.Near(12,r.Sim.Effects.Chair(0).Position.X,"The chair must keep crossing");
                Check.Near(12,r.Sim.Cart.Position.X,"Cart was moved for a visual adjustment");
                using (var crossing = Capture(r.Sim,v,"underpass"))
                {
                    int intrude = Changed(cart,crossing,568,428,712,500);
                    Console.WriteLine("Chair pixels above the centre of the board " + intrude);
                    Require(intrude<20,"Seat cuts through the cargo deck");
                }
                using (var first = Capture(r.Sim,new View(r.Sim.Player(0),85),"underpass-driver",0)) {}
                r.At(400);
                Check.That(r.Sim.Effects.Leader==1,"The second chair should have taken over");
                using (var leader = Capture(r.Sim,At(13.8,8,90,-12),"chairs-next"))
                {
                    int amber = 0;
                    for (int j=292; j<375; ++j)
                    for (int i=563; i<716; ++i)
                    {
                        var c=leader.GetPixel(i,j);
                        if (c.R>203 && c.G<172 && c.B<98) ++amber;
                    }
                    Require(amber>550,"The next chair did not receive its orange badge");
                }
            }
        }

        // At the actual -28 degree bearing the lift must be visible to the right of the first coworker.
        private static void VerifyEntry(Bitmap picture)
        {
            int mint = 0, warm = 0, teal = 0, dark = 0;
            for (int j = 0; j < 720; j += 3)
            for (int i = 0; i < 1280; i += 3)
            {
                var c = picture.GetPixel(i * picture.Width / 1280, j * picture.Height / 720);
                if (i > 930 && i < 1100 && j > 185 && j < 360 && c.G > 147 && c.G > c.R + 32 && c.G > c.B)
                    ++mint;
                if (c.R > 175 && c.R > c.G + 24 && c.R > c.B + 46) ++warm;
                if (c.G > c.R + 18 && c.B > c.R + 10) ++teal;
                if (c.G < 85 && c.R < 85 && c.B < 96) ++dark;
            }
            Console.WriteLine("Entry " + picture.Size + " mint=" + mint + " warm=" + warm + " teal=" + teal + " dark=" + dark);
            Check.That(mint > 250, "No illuminated green lift in view at the opening bearing");
            Check.That(warm > 3000 && teal > 2000 && dark > 2000, "Opening missing sunset highlights, teal office or shadows");
        }
    }
}
