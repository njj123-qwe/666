using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class Release
    {
        private static void Stress() { Probe(OfficeAssets.Load(),1920,2,true,"shots"); }

        private static void Timing()
        {
            var assets=OfficeAssets.Load();
            // The same scenes twice in each order. Do not select a best run.
            Probe(assets,1920,4,false,"A1");
            Probe(assets,1920,2,false,"B1");
            Probe(assets,1920,2,false,"B2");
            Probe(assets,1920,4,false,"A2");
            Probe(assets,1280,2,false,"C1");
        }

        private static void Probe(OfficeAssets assets,int width,int requested,bool shots,string run)
        {
            Console.WriteLine("START {0} {1:yyyy-MM-dd HH:mm:ss.fff} {2}x{3} requested {4}",
                run,DateTime.Now,width,width*9/16,requested);
            using (var window=Window(width))
            using (var surface=Surface(window,requested))
            using (var canvas=new Canvas3D(assets))
            using (var screen=new GameScreen(canvas))
            using (var csv=new StreamWriter("frames-"+run+".csv"))
            {
                int measured=Context();
                csv.WriteLine("path,width,requested,actual,case,round,tick,stepPcmMs,throughFinishMs,throughSwapMs");
                var recorder=new Measure(window,surface,screen,shots,csv,run+","+width+","+requested+","+measured);
                recorder.OnePlayer(assets);
                recorder.Loaded(assets);
                recorder.Return(assets);
                recorder.Chairs(assets);
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            Console.WriteLine("END {0} {1:yyyy-MM-dd HH:mm:ss.fff}",run,DateTime.Now);
        }

        private sealed class Measure
        {
            private readonly OfficeWindow window;
            private readonly WglSurface surface;
            private readonly GameScreen screen;
            private readonly bool shots;
            private readonly StreamWriter csv;
            private readonly string label;
            private readonly short[] pcm=new short[960];
            private readonly List<double> inputs=new List<double>();
            private readonly List<double> commands=new List<double>();
            private readonly List<double> totals=new List<double>();
            private readonly Stopwatch clock=new Stopwatch();
            private int warm,peak;
            private string section;
            private GameFlow host;
            private C2Room room;
            private OfficeSimulation Sim {get {return host.Session.Simulation;}}
            private Snapshot State {get {return Sim.Current;}}

            internal Measure(OfficeWindow form,WglSurface device,GameScreen display,bool takeShots,
                StreamWriter csv,string label)
            {
                window=form;
                surface=device;
                screen=display;
                shots=takeShots;
                this.csv=csv;
                this.label=label;
            }

            private void Start(string title,GameFlow game,C2Room players=null)
            {
                host=game;
                room=players;
                section=title;
                screen.Reset();
                inputs.Clear(); commands.Clear(); totals.Clear();
                warm=peak=0;
            }

            private void Draw(bool include,string picture=null)
            {
                host.Mixer.Mix(pcm);
                double input=clock.Elapsed.TotalMilliseconds;
                screen.Draw(window.ClientSize.Width,window.ClientSize.Height,host);
                glFinish();
                double finish=clock.Elapsed.TotalMilliseconds;
                if (shots && picture!=null)
                    using (FrameCapture.Read(window,"stress-"+picture+".png")) { }
                surface.Present();
                double total=clock.Elapsed.TotalMilliseconds;
                peak=Math.Max(peak,W4bPcm.Peak(pcm));
                if (!include) {++warm;return;}
                inputs.Add(input); commands.Add(finish); totals.Add(total);
                if (!shots) csv.WriteLine("{0},{1},{2},{3},{4:F5},{5:F5},{6:F5}",label,section,State.RoundId,
                    State.Tick,input,finish,total);
            }

            private void Advance()
            {
                if (room==null) host.Advance(Step);
                else room.Step();
            }

            private void Setup()
            {
                Advance();
                host.Mixer.Mix(pcm);
            }

            private void Warm(int count)
            {
                for (int i=0;i<count;++i)
                {
                    clock.Restart();
                    Advance();
                    Draw(false);
                }
            }

            private void End(int expected)
            {
                Check.That(totals.Count==expected && warm>=40,"Insufficient integrated frames for "+section);
                Console.WriteLine("{0} {1} {2}{3} warm={4} samples={5} peak={6}",label,section,
                    host.Session.Shift.Key,host.Session.Shift.Gear,warm,totals.Count,peak);
                if (!shots)
                {
                    Result("input + host + PCM",inputs);
                    Result("through glFinish",commands);
                    Result("through SwapBuffers",totals);
                }
            }

            private static void Result(string what,List<double> list)
            {
                list.Sort();
                int n=list.Count;
                Func<double,double> percentile=p=>list[(int)Math.Ceiling(p*n)-1];
                Console.WriteLine("{0} median={1:F3} p95={2:F3} p99={3:F3} worst={4:F3} ms 16.67ms={5}/{6} " +
                    "over25ms={7}",what,FrameStatistics.Median(list),percentile(.95),percentile(.99),list[n-1],
                    list.Count(x=>x<=1000.0/60),n,list.Count(x=>x>25));
            }

            internal void OnePlayer(OfficeAssets assets)
            {
                using (var game=Solo(assets,7))
                {
                    C1Case.Press(game,Keys.Enter);
                    Start("solo",game);
                    int hit=0;
                    foreach (var cmd in Route(game).Take(564))
                    {
                        clock.Restart();
                        Feed(game,cmd);
                        Draw(State.Tick>64,State.Tick==390?"solo":null);
                        if (Sim.Cart.Nudge!=0) ++hit;
                    }
                    Check.That(hit==1 && State.Incident.Phase==IncidentPhase.Cancelled,"Solo chair contact and E");
                    End(500);
                }
            }

            internal void Loaded(OfficeAssets assets)
            {
                using (var group=new C2Room(assets,4))
                {
                    Start("full",group.Host,group);
                    var trip=new W4bTrip(host,Sim,delegate {
                        host.Key(Keys.E,Sim.Player(0).Focus.UseTarget!=null);
                        Setup();
                    });
                    trip.Board(0);
                    trip.Board(1);
                    trip.Rail();
                    Check.That(State.Seats.All(id=>id!=null) && State.Total==7 && State.Connected.Count==4,
                        "Expected a full two-seat cart and seven nearby coworkers");
                    for (int p=1;p<4;++p)
                    {
                        group.Aim(p,new PlanPoint(Sim.Player(p).Position.X,0));
                        group.Players[p].Key(Keys.W,true);
                    }
                    Warm(64);
                    int seated=0;
                    double fastest=0;
                    Action advance=delegate {
                        int n=totals.Count;
                        for (int i=1;i<4;i++) group.Players[i].Key(Keys.W,n<8+12*i);
                        Advance();
                        Draw(true,n==45?"full":n==128?"finish":null);
                        if (State.Seats.All(id=>id!=null)) ++seated;
                        fastest=Math.Max(fastest,Sim.Cart.Speed);
                        clock.Restart();
                    };
                    var drive=new W4bTrip(host,Sim,advance);
                    clock.Restart();
                    drive.Drive();
                    drive.Park();
                    while (totals.Count<220) advance();
                    Console.WriteLine("Full cart frames={0}, speed={1:F2}, delivered={2}, points={3}",
                        seated,fastest,string.Concat(State.Delivered),State.Points);
                    Check.That(fastest>5 && seated>100 && State.Delivered.Count==2 && State.Points==230 &&
                        State.Connected.Count==4,"No true loaded route");
                    group.Wait(()=>group.Players.All(g=>g.Room.Frame.State.Points==230));
                    End(220);
                }
            }

            internal void Return(OfficeAssets assets)
            {
                using (var game=Solo(assets,171))
                {
                    C1Case.Press(game,Keys.Enter);
                    Start("return",game);
                    var trip=new W4bTrip(host,Sim,Setup);
                    trip.Collect(0);
                    trip.Walk(12,6.45,0);
                    trip.Face(Math.PI);
                    trip.Wait(20);
                    trip.Hold(null);
                    Console.WriteLine("Phone setup {0}{1}, tick={2} incident={3}@{4} elapsed={5} rider={6} stamps={7}",
                        game.Session.Shift.Key,game.Session.Shift.Gear,State.Tick,State.Incident.Hazard,
                        State.Incident.StartTick,State.Incident.Elapsed,Sim.Passenger(0).Position,State.Delivered.Count);
                    Check.That(State.Incident.Hazard=="M" && State.Incident.Elapsed<=140,"Bad phone timing");
                    Warm(180-State.Incident.Elapsed);
                    int walking=0,returned=0;
                    for (int i=0;i<200;++i)
                    {
                        clock.Restart();
                        host.Look(i<80 ? -1 : i<160 ? 1 : 0,0);
                        Advance();
                        Draw(true,i==9?"phone":i==37?"return":null);
                        if (State.Returns.Values.Any(x=>x.Walking)) ++walking;
                        if ((Sim.Effects.Pulse.Flags&Cue.Return)!=0) ++returned;
                    }
                    Console.WriteLine("Return pulses={0}, walking={1}",returned,walking);
                    Check.That(returned==1 && walking>30 && State.Delivered.Count==0,"Did not observe actual return");
                    End(200);
                }
            }

            internal void Chairs(OfficeAssets assets)
            {
                using (var group=new C2Room(assets,4,null,7))
                {
                    Start("chairs",group.Host,group);
                    var trip=new W4bTrip(host,Sim,Setup);
                    trip.Board(0);
                    trip.Rail();
                    Check.That(State.Incident.Hazard=="T" && State.Incident.Elapsed<175, "Chair setup too late");
                    Warm(215-State.Incident.Elapsed);
                    int contacts=0,moving=0;
                    Action advance=delegate {
                        Advance();
                        bool impact=Sim.Cart.Nudge!=0;
                        Draw(true,impact?"contact":totals.Count==61?"chairs":
                            totals.Count==110?"train":totals.Count==143?"crossing":null);
                        if (impact) ++contacts;
                        if (Sim.Effects.Chair(0).Moving && Sim.Effects.Chair(1).Moving &&
                            Sim.Effects.Chair(2).Moving) ++moving;
                        clock.Restart();
                    };
                    clock.Restart();
                    new W4bTrip(host,Sim,advance).Drive();
                    while (totals.Count<200)
                    {
                        host.Key(Keys.W,contacts==0);
                        host.Key(Keys.Space,contacts!=0);
                        if (contacts>0 && totals.Count<155) host.Look(-6,0);
                        advance();
                    }
                    Console.WriteLine("Triple motion={0}, chair impacts={1}",moving,contacts);
                    Check.That(moving>65 && contacts==1 && State.Connected.Count==4,"Missing train interaction");
                    End(200);
                }
            }
        }
    }
}
