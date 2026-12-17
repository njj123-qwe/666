using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W3PlaybackCase
    {
        [DllImport("opengl32")] private static extern void glFinish();
        [DllImport("opengl32")] private static extern void glGetIntegerv(uint name,out int value);

        public static void Run()
        {
            CheckComparison();
            var assets=OfficeAssets.Load();
            foreach (int samples in new[]{0,4})
            for (int pass=0;pass<2;pass++)
            {
                using (var window=new OfficeWindow { FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false, ClientSize=new Size(1920,1080) })
                using (var surface=new WglSurface(window,samples))
                using (var g=new Canvas3D(assets))
                using (var scene=new OfficeScene(g))
                {
                    FrameCapture.CheckContext();
                    int actual;
                    glGetIntegerv(0x80a9,out actual); // GL_SAMPLES, including the legacy pixel format
                    FrameCapture.CheckGl();
                    Console.WriteLine("MSAA requested={0} surface={1} driver={2}",samples,surface.Samples,actual);
                    Check.That(surface.Samples==samples && actual==samples,"Playback needs both unfiltered and 4x MSAA frames");
                    var timer=Stopwatch.StartNew();
                    using (var cast=new OfficeCast(g))
                    {
                        Console.WriteLine("Cast cold build {0:F2}ms, MSAA {1}",timer.Elapsed.TotalMilliseconds,surface.Samples);
                        CheckPlayback(window,assets.Roster,scene,cast,surface.Samples);
                        if (samples==4 && pass==1) Measure(assets.Roster,scene,cast);
                        cast.Dispose();
                        bool rejected=false;
                        var sim=OfficeSimulation.Open(assets.Roster.Create("W2","P",1),340);
                        try { cast.Draw(sim,new CartPose()); }
                        catch (ObjectDisposedException) { rejected=true; }
                        Check.That(rejected,"Disposed cast kept drawing");
                    }
                    FrameCapture.CheckGl();
                    surface.Present();
                }
                FrameCapture.CheckReleased();
                Console.WriteLine("Released world and cast, pass "+(pass+1));
            }
        }

        private sealed class Shot : IDisposable
        {
            public Bitmap Background, Image;

            public void Dispose()
            {
                if (Image!=null) Image.Dispose();
                if (Background!=null) Background.Dispose();
            }
        }

        private static Shot Render(Form window,OfficeScene scene,OfficeCast cast,OfficeSimulation sim,View camera,
            int slot, bool reduced=false,bool frozen=false)
        {
            var shot=new Shot();
            try
            {
                var pose=scene.Draw(1920,1080,sim,camera,slot,reduced);
                // Keep this draw's own background, before any person or shadow.
                shot.Background=FrameCapture.Read(window);
                if (!frozen) cast.Draw(sim,pose,slot,reduced);
                else
                {
                    var people=new PlayerBody[4];
                    var riders=new PassengerBody[sim.Current.Total];
                    foreach (int i in sim.Current.Connected) people[i]=sim.Player(i);
                    for (int i=0;i<riders.Length;i++) riders[i]=sim.Passenger(i);
                    cast.Draw(sim.Current,sim.Effects,sim.Cart,people,riders,pose,slot,reduced);
                }
                shot.Image=FrameCapture.Read(window);
                return shot;
            }
            catch { shot.Dispose(); throw; }
        }

        private static int Changes(Bitmap a,Bitmap b)
        {
            int pixels=0;
            for (int y=0;y<a.Height;y+=7)
            for (int x=0;x<a.Width;x+=7)
                if (a.GetPixel(x,y).ToArgb()!=b.GetPixel(x,y).ToArgb()) pixels++;
            return pixels;
        }

        private static bool Bare(Bitmap background,int i,int y,byte[] row)
        {
            Color pixel=background.GetPixel(i/3,y);
            return pixel.B==row[i] && pixel.G==row[i+1] && pixel.R==row[i+2];
        }

        // Scan every pixel, including those between the reduced-motion sampling points.
        private static bool SameFrame(Shot first,Shot second,int samples,string label)
        {
            Check.That(first.Image.Size==second.Image.Size,"Playback image sizes differ");
            var bounds=new Rectangle(Point.Empty,first.Image.Size);
            int changed=0, peak=0, aboveOne=0;
            bool onlyBackground=true;
            var left=new byte[bounds.Width*3];
            var right=new byte[left.Length];
            var a=first.Image.LockBits(bounds,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
            try
            {
                var b=second.Image.LockBits(bounds,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
                try
                {
                    for (int y=0;y<bounds.Height;y++)
                    {
                        Marshal.Copy(IntPtr.Add(a.Scan0,y*a.Stride),left,0,left.Length);
                        Marshal.Copy(IntPtr.Add(b.Scan0,y*b.Stride),right,0,right.Length);
                        for (int i=0;i<left.Length;i+=3)
                        {
                            if (left[i]==right[i] && left[i+1]==right[i+1] && left[i+2]==right[i+2]) continue;
                            changed++;
                            int delta=Math.Max(Math.Abs(left[i]-right[i]),Math.Max(
                                Math.Abs(left[i+1]-right[i+1]),Math.Abs(left[i+2]-right[i+2])));
                            peak=Math.Max(peak,delta);
                            if (delta<=1) continue;
                            aboveOne++;
                            if (aboveOne<=2 && (!Bare(first.Background,i,y,left) || !Bare(second.Background,i,y,right)))
                                onlyBackground=false;
                        }
                    }
                }
                finally { second.Image.UnlockBits(b); }
            }
            finally { first.Image.UnlockBits(a); }
            int total=bounds.Width*bounds.Height;
            Console.WriteLine("{0} MSAA {1}: {2}/{3} changed pixels, max channel delta {4}, above one {5}",
                label,samples,changed,total,peak,aboveOne);
            // 4x blending of static scenery alone can differ by two levels.
            // Permit at most two such pixels, both proven bare in both frames.
            // The total budget includes them. At 0x every byte must match.
            return changed==0 || (samples==4 && changed<=total/10000 && peak<=2 && aboveOne<=2 && onlyBackground);
        }

        private static Shot Blank()
        {
            return new Shot {
                Image=new Bitmap(400,100,PixelFormat.Format24bppRgb),
                Background=new Bitmap(400,100,PixelFormat.Format24bppRgb)
            };
        }

        private static void CheckComparison()
        {
            using (var a=Blank())
            using (var b=Blank())
            {
                // Last pixel is outside the old seven-pixel grid.
                b.Image.SetPixel(399,99,Color.FromArgb(1,1,1));
                Check.That(!SameFrame(a,b,0,"Exact control"),"Non-MSAA colour change ignored");
                Check.That(SameFrame(a,b,4,"Rounding control"),"Sparse resolve rounding rejected");
                var two=Color.FromArgb(0,0,2);
                b.Image.SetPixel(399,99,two);
                Check.That(!SameFrame(a,b,4,"Single channel control"),"Two-level actor change ignored");
                b.Background.SetPixel(399,99,two);
                Check.That(SameFrame(a,b,4,"Background control"),"Verified background rounding rejected");
                a.Background.SetPixel(399,99,two);
                Check.That(!SameFrame(a,b,4,"First frame control"),"First frame background not verified");
                a.Background.SetPixel(399,99,Color.Black);
                var three=Color.FromArgb(3,0,0);
                b.Image.SetPixel(399,99,three);
                b.Background.SetPixel(399,99,three);
                Check.That(!SameFrame(a,b,4,"Background limit control"),"Three-level background change ignored");
                for (int x=397;x<400;x++)
                {
                    b.Image.SetPixel(x,99,two);
                    b.Background.SetPixel(x,99,two);
                }
                Check.That(!SameFrame(a,b,4,"Background count control"),"Too many two-level changes accepted");
                for (int x=0;x<400;x++) b.Image.SetPixel(x,99,Color.FromArgb(0,1,0));
                Check.That(!SameFrame(a,b,4,"Whole row control"),"Widespread colour change ignored");
            }
        }

        private static void CheckPlayback(Form window,Roster roster,OfficeScene scene,OfficeCast cast,int samples)
        {
            var sim=W3Case.Meeting(roster);
            var view=new View(sim.Player(2),85);
            using (var live=Render(window,scene,cast,sim,view,2))
            using (var frozen=Render(window,scene,cast,sim,view,2,false,true))
            using (var easy=Render(window,scene,cast,sim,view,2,true))
            using (var again=Render(window,scene,cast,sim,view,2))
            {
                Check.That(SameFrame(live,frozen,samples,"Live vs frozen"),"Redraw changed motion");
                Check.That(SameFrame(live,again,samples,"Normal after reduced"),"Normal motion did not return");
                Check.That(Changes(live.Image,easy.Image)>100,"Reduced motion ignored");
                Check.That(!SameFrame(live,easy,samples,"Reduced motion control"),"Motion change went undetected");
            }
            var prev=sim.Effects;
            sim.Tick(null,new[]{2});
            bool rejected=false;
            try { cast.Draw(sim.Current,prev,sim.Cart,null,null,new CartPose()); }
            catch (ArgumentException) { rejected=true; }
            Check.That(rejected,"Outdated effects accepted");
            using (var dropped=Render(window,scene,cast,sim,view,2))
            using (var watching=Render(window,scene,cast,sim,view,-1,false,true))
            {
                Check.That(SameFrame(dropped,watching,samples,"Departed vs observer"),"Departed carrier still affecting camera");
                // Same observer and camera, but the remaining players take one real step.
                var before=sim.Player(0).Position;
                var controls=new PlayerIntent[4];
                foreach (int i in sim.Current.Connected)
                    controls[i]=new PlayerIntent(sim.Current.RoundId,i,sim.Current.Tick+1) { GrabHeld=true,Forward=1 };
                sim.Tick(controls);
                Check.That(sim.Player(0).Position.DistanceTo(before)>.01,"Control player did not move");
                using (var moved=Render(window,scene,cast,sim,view,-1,false,true))
                    Check.That(!SameFrame(watching,moved,samples,"Walking control"),"Player step went undetected");
            }
            var next=OfficeSimulation.Open(roster.Create("M1","K",1),339);
            view=new View(next.Player(0),75);
            using (var fresh=Render(window,scene,cast,next,view,0))
            {
                cast.Reset();
                using (var reset=Render(window,scene,cast,next,view,0,false,true))
                    Check.That(SameFrame(fresh,reset,samples,"New round vs reset"),"Carry state leaked across games");
            }
        }

        private static void Measure(Roster roster,OfficeScene scene,OfficeCast cast)
        {
            var route=new W3Ride(roster.Create("W1","K",1),341);
            route.Load(0); route.Load(2); route.Drive();
            Probe("Two aboard",scene,cast,route.Sim,i=>{
                route.Step(drive:i<94?1:0,turn:i<8?-1:i>=30 && i<38?1:0,brake:i>=94);
                return new View(route.Player,85);
            },0);
            var group=W3Case.Meeting(roster);
            Probe("Four carriers",scene,cast,group,i=>{
                var controls=new PlayerIntent[4];
                for (int k=0;k<4;k++) controls[k]=new PlayerIntent(group.Current.RoundId,k,group.Current.Tick+1) { GrabHeld=true };
                group.Tick(controls);
                return new View(new V3(12,1.53,2.4),Math.PI+.24*Math.Sin(.04*i),-.22,85);
            },-1);
        }

        // Include scene and actor draw calls through GPU completion. Keep input,
        // screenshots, SwapBuffers and the frame cap outside each timed interval.
        private static void Probe(string name,OfficeScene scene,OfficeCast cast,OfficeSimulation sim,
            Func<int,View> next,int viewer)
        {
            var timer=new Stopwatch();
            double[] sample=new double[120];
            double[] baseline=new double[sample.Length], submit=new double[sample.Length];
            int gc=GC.CollectionCount(0);
            for (int i=-12;i<sample.Length;i++)
            {
                View camera=next(i);
                // Same state, same camera. Alternate order to distribute jitter.
                if ((i&1)==0)
                {
                    timer.Restart();
                    scene.Draw(1920,1080,sim,camera,viewer);
                    glFinish();
                    if (i>=0) baseline[i]=timer.Elapsed.TotalMilliseconds;
                }
                timer.Restart();
                var pose=scene.Draw(1920,1080,sim,camera,viewer);
                cast.Draw(sim,pose,viewer);
                if (i>=0) submit[i]=timer.Elapsed.TotalMilliseconds;
                glFinish();
                if (i>=0) sample[i]=timer.Elapsed.TotalMilliseconds;
                if ((i&1)==1)
                {
                    timer.Restart();
                    scene.Draw(1920,1080,sim,camera,viewer);
                    glFinish();
                    if (i>=0) baseline[i]=timer.Elapsed.TotalMilliseconds;
                }
            }
            Array.Sort(baseline); Array.Sort(submit);
            Array.Sort(sample);
            Console.WriteLine("{0} scene only {1:F2}/{2:F2}, with actors submit {3:F2}/{4:F2}ms median/p95, GC0 including simulation {5}",
                name,baseline[59],baseline[113],submit[59],submit[113],GC.CollectionCount(0)-gc);
            Console.WriteLine("{0} 1080p glFinish 120 samples median={1:F2} p95={2:F2} max={3:F2} ms",
                name,sample[59],sample[113],sample[119]);
        }
    }
}
