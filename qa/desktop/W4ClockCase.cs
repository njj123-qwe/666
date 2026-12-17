using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OffDuty.Desktop.Tests
{
    internal static class W4ClockCase
    {
        [DllImport("opengl32")] private static extern void glFinish();

        public static void Run()
        {
            var assets=OfficeAssets.Load();
            Probe(assets,1920,1080,4);
            Probe(assets,1920,1080,2);
            Probe(assets,1280,720,4);
        }

        private static void Probe(OfficeAssets assets,int w,int h,int samples)
        {
            var timer=Stopwatch.StartNew();
            using(var window=new OfficeWindow{FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,ClientSize=new Size(w,h)})
            using(var surface=samples==4?new WglSurface(window):new WglSurface(window,samples))
            using(var gl=new Canvas3D(assets))
            using(var screen=new GameScreen(gl))
            {
                FrameCapture.CheckContext();
                var flow=W4InputCase.Make(assets,"clock-"+w+"-"+samples);
                screen.Draw(w,h,flow);
                glFinish();
                surface.Present();
                Console.WriteLine("{0}x{1} MSAA {2} (actual {3}) first door {4:F2} ms including context",
                    w,h,samples,surface.Samples,timer.Elapsed.TotalMilliseconds);
                W4InputCase.Press(flow,Keys.Enter);
                var ride=new W4Ride(flow,delegate{});
                var cpu=new List<double>();
                var gpu=new List<double>();
                var all=new List<double>();
                int tick=0;
                ride.BeginFrame=timer.Restart;
                ride.EndFrame=delegate {
                    ++tick;
                    if(tick>524) return;
                    double sim=timer.Elapsed.TotalMilliseconds;
                    screen.Draw(w,h,flow);
                    glFinish();
                    double draw=timer.Elapsed.TotalMilliseconds;
                    surface.Present();
                    double total=timer.Elapsed.TotalMilliseconds;
                    if(tick==1) Console.WriteLine("First office rendered in {0:F2} ms",total);
                    if(tick<=24) return;
                    cpu.Add(sim); gpu.Add(draw); all.Add(total);
                };
                ride.Play();
                Check.That(all.Count==500,"Benchmark input ended too soon");
                Result("Input + step + 960 PCM",cpu);
                Result("Including Draw + glFinish",gpu);
                Result("Including SwapBuffers",all);
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
        }

        private static void Result(string what,List<double> values)
        {
            values.Sort();
            double sum=0;
            int onTime=0;
            foreach(double n in values)
            {
                sum+=n;
                if(n<=1000.0/60) ++onTime;
            }
            Console.WriteLine("{0} mean={1:F3} median={2:F3} p95={3:F3} p99={4:F3} max={5:F3} ms within 16.67ms {6}/{7}",
                what,sum/values.Count,values[249],values[474],values[494],values[499],onTime,values.Count);
        }
    }
}
