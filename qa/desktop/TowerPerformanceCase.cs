using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    // One ordinary 20 ms input step per frame. Include simulation, host PCM,
    // rendering, GPU completion and swap. No file I/O or screen reads in a sample.
    internal static class TowerPerformanceCase
    {
        [DllImport("opengl32")] private static extern void glFinish();
        private const BindingFlags Internal=BindingFlags.NonPublic|BindingFlags.Instance;

        public static void Run()
        {
            // The broad desktop suite gets a short check. A named run and
            // Test-Tower's installed-player checks do the complete matrix.
            if (Environment.GetCommandLineArgs().Contains("TowerPerformance")) Benchmark();
            else Probe(OfficeAssets.Load(),1280,2,true);
        }

        internal static void Benchmark()
        {
            Check.That(FrameStatistics.Median(new double[]{2,3,7,9})==5 &&
                FrameStatistics.Median(new double[]{2,7,9})==7,"Even and odd frame percentiles");
            var assets=Cold();
            Probe(assets,1920,2,false);
            Probe(assets,1920,4,false);
            if (!Probe(assets,1280,2,false)) Probe(assets,960,2,false);
        }

        private static void Key(OfficeWindow window,Keys key,bool down)
        {
            var message=Message.Create(window.Handle,down?0x100:0x101,(IntPtr)key,IntPtr.Zero);
            Check.That(window.PreProcessMessage(ref message),"Unprocessed hidden key");
        }

        // Same attach path as Program, using a disposable profile. No OnShown
        // (audio device), activation, desktop messages or real mouse capture.
        private static OfficeAssets Cold()
        {
            var type=typeof(OfficeWindow);
            var attach=type.GetMethod("Attach",Internal,null,new[]{typeof(OfficeAssets),typeof(PlayerProfile)},null);
            var draw=type.GetMethod("Render",Internal);
            var started=Stopwatch.StartNew();
            var assets=OfficeAssets.Load();
            double loaded=started.Elapsed.TotalMilliseconds;
            using (var window=new OfficeWindow { FormBorderStyle=FormBorderStyle.None,
                ShowInTaskbar=false,ClientSize=new Size(1920,1080) })
            {
                attach.Invoke(window,new object[]{assets,new PlayerProfile(Path.GetFullPath("D11-first-open"))});
                var surface=(WglSurface)type.GetField("surface",Internal).GetValue(window);
                var game=(GameFlow)type.GetProperty("Game",Internal).GetValue(window,null);
                Action render=delegate
                {
                    Check.That(!window.Visible && !window.ContainsFocus && (bool)draw.Invoke(window,null),"Private window");
                    glFinish();
                    surface.Present();
                };
                double attached=started.Elapsed.TotalMilliseconds;
                render();
                double door=started.Elapsed.TotalMilliseconds;
                started.Restart();
                Key(window,Keys.Enter,true);
                Key(window,Keys.Enter,false);
                render();
                double entered=started.Elapsed.TotalMilliseconds;
                started.Restart();
                Key(window,Keys.Tab,true);
                render();
                double map=started.Elapsed.TotalMilliseconds;
                Check.That(game.MapOpen && game.Playing && window.ClientSize==new Size(1920,1080),"Cold Tab");
                Key(window,Keys.Tab,false);
                FrameCapture.CheckGl();
                FrameCapture.CheckContext();
                Console.WriteLine("COLD 1920x1080 requested=2 actual={0} assets={1:F3} attach={2:F3} draw={3:F3} "+
                    "totalDoor={4:F3} Enter={5:F3} first={6}F Tab={7:F3} ms",
                    surface.Samples,loaded,attached-loaded,door-attached,door,entered,
                    game.Session.Simulation.Layout.For(0).Number,map);
                File.WriteAllText("D11-cold-ticket.txt",game.Session.Shift.Ticket);
            }
            FrameCapture.CheckReleased();
            return assets;
        }

        private static bool Probe(OfficeAssets assets,int width,int samples,bool shortRun)
        {
            string tag="D11-"+width+"-"+samples;
            using (var screen=new TowerScreen(assets,width,width*9/16,1,samples))
            using (var csv=new StreamWriter(tag+".csv"))
            {
                FrameCapture.CheckContext();
                Console.WriteLine("{0}x{1} requested={2} actual={3} started={4:HH:mm:ss.fff}",
                    width,screen.Height,samples,screen.Surface.Samples,DateTime.Now);
                csv.WriteLine("case,phase,step,floor,remainingRide,inputPcmMs,throughFinishMs,throughSwapMs");
                var run=new Times(tag,screen,csv);
                run.Visit(assets,4811,shortRun?1:4);
                if (!shortRun && width==1920 && samples==2)
                {
                    run.Visit(assets,2,2);
                    Check.That(run.Themes.Count==6,"Missing timed theme");
                    run.Settings(assets,true);
                    run.Settings(assets,false);
                }
                Check.That(run.Frames>=500,"Need 500 measured frames");
                Console.WriteLine("{0} measuredFrames={1} inBudget={2} themes={3} ended={4:HH:mm:ss.fff}",
                    tag,run.Frames,run.InBudget,run.Themes.Count,DateTime.Now);
                FrameCapture.CheckGl();
                return run.InBudget>=run.Frames*.95;
            }
        }

        private sealed class Times
        {
            internal readonly HashSet<int> Themes=new HashSet<int>();
            internal int Frames,InBudget;
            private readonly TowerScreen screen;
            private readonly StreamWriter csv;
            private readonly string tag;
            private readonly Stopwatch timer=new Stopwatch();
            private readonly short[] pcm=new short[1920];
            private TowerParty room;
            private int Number { get { return room.Sim.Layout.For(room.Sim.Player(0).Floor).Number; } }

            internal Times(string name,TowerScreen target,StreamWriter writer)
            { tag=name; screen=target; csv=writer; }

            private double Render(string title,string phase)
            {
                room.Host.Mixer.MixStereo(pcm);
                double input=timer.Elapsed.TotalMilliseconds;
                screen.Draw(room.Host);
                glFinish();
                double finish=timer.Elapsed.TotalMilliseconds;
                screen.Surface.Present();
                double swap=timer.Elapsed.TotalMilliseconds;
                csv.WriteLine("{0},{1},{2},{3},{4},{5:F5},{6:F5},{7:F5}",title,phase,room.State.Tick,Number,
                    room.Sim.Player(0).RideTicks,input,finish,swap);
                return swap;
            }

            private double Step(string title,string phase)
            {
                room.Step();
                return Render(title,phase);
            }

            private void Save(string title)
            {
                screen.Draw(room.Host);
                using (FrameCapture.Read(screen.Window,tag+"-"+title+".png")) { }
                screen.Surface.Present();
            }

            private void Sample(string title,bool rides=false)
            {
                int warm=rides?72:50, count=rides?540:500, initial=room.Sim.Player(0).Floor;
                var times=new List<double>(count);
                for (int i=-warm;i<count;++i)
                {
                    timer.Restart();
                    if (rides) room.Host.Key(Keys.F,(i+warm)%36!=35);
                    else if (!room.Host.MapOpen)
                    {
                        int amount=room.Players.Length==4?1:4;
                        bool clockwise=i<0?i<-25:(i+62)/125%2==0;
                        room.Host.Look(clockwise?amount:-amount,0);
                    }
                    double ms=Step(title,i<0?"warm":"measured");
                    if (room.Players.Length==4)
                    {
                        double limit=room.Host.Settings.HorizontalFov*Math.PI/360-.12;
                        for (int j=1;j<4;++j)
                        {
                            var p=room.Sim.Player(j);
                            Check.That(p.Floor==0 && Math.Abs(PlayHints.Direction(room.Sim.Player(0),p.Position))<limit,
                                "Teammate is offscreen at tick "+room.State.Tick);
                        }
                    }
                    if (i>=0) times.Add(ms);
                }
                if (rides) Check.That(room.Sim.Player(0).Floor==(initial+(warm+count)/36)%4 &&
                    room.Sim.Player(0).RideTicks==0,"Repeated lift did not finish");
                times.Sort();
                int n=times.Count;
                Check.That(n>=500 && !room.State.Finished,"Short scene "+title);
                Frames+=n;
                int ok=times.Count(t=>t<=1000.0/60);
                InBudget+=ok;
                Console.WriteLine("{0} {1} warm={2} n={3} median={4:F3} p95={5:F3} max={6:F3} inBudget={7}",
                    tag,title,warm,n,FrameStatistics.Median(times),times[(int)Math.Ceiling(n*.95)-1],
                    times[n-1],ok);
                Save(title);
            }

            private void Enter(string name)
            {
                timer.Restart();
                room.Open();
                double first=Render(name,"first");
                Console.WriteLine("{0} {1} first={2}F enter={3:F3} ms",tag,name,Number,first);
                File.WriteAllText(tag+"-"+name+"-ticket.txt",room.Host.Session.Shift.Ticket);
            }

            internal void Settings(OfficeAssets assets,bool reduced)
            {
                string name=reduced?"reduced":"four";
                using (room=new TowerParty(assets,reduced?1:4,4811,tag+"-"+name))
                {
                    if (reduced) C1Case.Press(room.Host,Keys.Down,Keys.Down,Keys.Enter,Keys.Down,Keys.Down,
                        Keys.Down,Keys.Right,Keys.Escape,Keys.Home);
                    Check.That(room.Host.Settings.ReducedMotion==reduced,"Wrong motion preset");
                    Enter(name);
                    if (!reduced)
                    {
                        var trip=new W4bTrip(room.Host,room.Sim,room.Step);
                        trip.Walk(12,18,0);
                    }
                    Sample(name);
                }
            }

            internal void Visit(OfficeAssets assets,int seed,int floors)
            {
                string name="seed"+seed;
                using (room=new TowerParty(assets,1,seed,tag+"-"+name))
                {
                    Enter(name);
                    var trip=new W4bTrip(room.Host,room.Sim,delegate
                    {
                        timer.Restart();
                        Step(name,"walk");
                    });
                    for (int i=0;i<floors;++i)
                    {
                        if (i>0)
                        {
                            if (i==1) { trip.Walk(12,5,0); trip.Walk(16.8,5,W4bTrip.East); }
                            trip.Walk(16.8,2.4,0);
                            var durations=Arrival(i);
                            if (i==1) CheckClock(assets,seed,durations);
                            trip.Walk(16.8,8,Math.PI);
                        }
                        Themes.Add(Number);
                        Sample(Number+"F");
                    }
                    if (floors<4) return;
                    timer.Restart();
                    room.Host.Key(Keys.Tab,true);
                    double map=Step("map","first");
                    Check.That(room.Host.MapOpen,"Tab did not open on foot");
                    Console.WriteLine("{0} first Tab={1:F3} ms",tag,map);
                    Sample("map");
                    room.Host.Key(Keys.Tab,false);
                    trip.Walk(16.8,2.4,0);
                    Sample("lift",true);
                }
            }

            private double[] Arrival(int to)
            {
                double cold=0, after=0, opened=0;
                int dur=LiftRide.Duration;
                var elapsed=new double[LiftRide.Duration+1];
                for (int t=1;t<=LiftRide.Duration+1;++t)
                {
                    timer.Restart();
                    room.Host.Key(Keys.F,t<=dur);
                    double ms=Step("arrive"+to,"firstRide");
                    elapsed[t-1]=ms;
                    var p=room.Sim.Player(0);
                    if (t==1 && p.RideTicks>0) dur=p.RideTicks+1;
                    int swap=dur-LiftRide.Opening;
                    Check.That(p.Floor==(t<swap?to-1:to) && p.RideTicks==Math.Max(0,dur-t),
                        "Missed F or wrong arrival tick "+t);
                    if (t==swap) cold=ms;
                    if (t==swap+1) after=ms;
                    if (t==dur) opened=ms;
                }
                Console.WriteLine("{0} arrive {1}F dur={2} closed={3:F3} next={4:F3} open={5:F3} ms",
                    tag,Number,dur,cold,after,opened);
                return elapsed;
            }

            private static void ToLift(TowerParty party)
            {
                party.Open();
                var trip=new W4bTrip(party.Host,party.Sim,party.Step);
                trip.Walk(12,5,0);
                trip.Walk(16.8,5,W4bTrip.East);
                trip.Walk(16.8,2.4,0);
                trip.Game.Key(Keys.Tab,true);
                trip.Game.Key(Keys.F,true);
            }

            // Replay observed frame intervals into one ordinary game clock.
            // A second controller receives the same held F at exactly 50 Hz.
            // Then exercise a separately labelled stall above the clock cap.
            private void CheckClock(OfficeAssets assets,int seed,double[] durations)
            {
                using (var wall=new TowerParty(assets,1,seed,tag+"-wall"+seed))
                using (var fixedStep=new TowerParty(assets,1,seed,tag+"-fixed"+seed))
                {
                    ToLift(wall);
                    ToLift(fixedStep);
                    const long tick=TimeSpan.TicksPerSecond/50;
                    long carry=0;
                    int high=0, start=wall.State.Tick, misses=0;
                    Action<double> compare=delegate(double ms)
                    {
                        long elapsed=(long)Math.Round(ms*TimeSpan.TicksPerMillisecond);
                        int before=wall.State.Tick;
                        wall.Host.Advance(TimeSpan.FromTicks(elapsed));
                        carry+=Math.Min(5*tick,elapsed);
                        int due=(int)(carry/tick);
                        carry%=tick;
                        for (int j=0;j<due;++j) fixedStep.Step();
                        if (wall.State.Tick-before!=due) ++misses;
                        var a=wall.Sim.Player(0);
                        var b=fixedStep.Sim.Player(0);
                        Check.That(wall.State.Tick==fixedStep.State.Tick && a.RideTicks==b.RideTicks &&
                            a.Floor==b.Floor && a.Position.Equals(b.Position) && a.Yaw==b.Yaw &&
                            wall.Host.MapOpen==fixedStep.Host.MapOpen,"Diverged after "+ms+" ms at "+before);
                    };
                    foreach (double ms in durations)
                    {
                        int before=wall.State.Tick;
                        compare(ms);
                        high=Math.Max(high,wall.State.Tick-before);
                    }
                    int observed=wall.State.Tick-start;
                    compare(250);
                    Check.That(wall.State.Tick-start==observed+5,"250 ms stall cap");
                    for (int i=0;i<80;++i) compare(20);
                    var player=wall.Sim.Player(0);
                    Check.That(misses==0 && player.RideTicks==0 && player.Floor==1 &&
                        !wall.Host.MapOpen && wall.State.Holders.Count==0,"Stale map or repeated F");
                    Console.WriteLine("{0} seed={1} observedIntervals={2} elapsed={3:F3} max={4:F3} ms "+
                        "steps={5} largestBurst={6} simulated250ms=5 missed={7} finalFloor={8}",
                        tag,seed,durations.Length,durations.Sum(),durations.Max(),observed,high,misses,player.Floor);
                }
            }
        }
    }
}
