using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W2SamplesCase
    {
        [DllImport("opengl32")] private static extern void glFinish();

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            foreach (int samples in new[] {0,2,4})
                Probe(assets,samples);
        }

        private static void Probe(OfficeAssets assets, int samples)
        {
            using (var window = new OfficeWindow { FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false, ClientSize=new Size(1920,1080) })
            using (var surface = samples==4 ? new WglSurface(window) : new WglSurface(window,samples))
            using (var g = new Canvas3D(assets))
            {
                FrameCapture.CheckContext();
                g.World(1920,1080,new View(new V3(),0,0,85),0);
                g.Ui();
                g.Triangle(new V3(32,32,0),new V3(218,32,0),new V3(32,203,0),0xffffff);
                using (var shot = FrameCapture.Read(window))
                {
                    int blend = 0;
                    for (int j=38; j<188; ++j)
                    for (int i=39; i<213; ++i)
                    {
                        byte r = shot.GetPixel(i,j).R;
                        if (r>0 && r<255) ++blend;
                    }
                    Console.WriteLine("Requested {0}, actual {1}, intermediate boundary pixels {2}",samples,surface.Samples,blend);
                    if (surface.Samples>=2)
                        Check.That(blend>35,"No smoothing of high contrast edges");
                }
                var sim = OfficeSimulation.Open(new Deck(assets.Roster,93).Draw(1),15);
                var timer = Stopwatch.StartNew();
                using (var scene = new OfficeScene(g))
                {
                    Console.WriteLine("Build scene {0:F2} ms",timer.Elapsed.TotalMilliseconds);
                    double[] timings = new double[120];
                    for (int i=-12; i<timings.Length; ++i)
                    {
                        var v = new View(V3.At(OfficeLayout.PlayerStart,1.55),i*Math.PI/120-.47,-.1,85);
                        timer.Restart();
                        scene.Draw(1920,1080,sim,v,0);
                        glFinish();
                        if (i>=0) timings[i] = timer.Elapsed.TotalMilliseconds;
                    }
                    Array.Sort(timings);
                    Console.WriteLine("1080p glFinish ms median={0:F2} p95={1:F2} max={2:F2}",timings[59],timings[113],timings[119]);
                }
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
        }
    }
}
