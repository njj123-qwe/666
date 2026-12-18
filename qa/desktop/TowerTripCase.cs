using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class TowerTripCase
    {
        public static void Run()
        {
            var assets=OfficeAssets.Load();
            NumberedGuides(assets);
            DifferentWays(assets);
            TowerFilm.Play(assets,false,"D11-solo");
            TowerFilm.Play(assets,false,"D11-quiet",quiet:true);
        }

        // Same entrance, desk and lunch room. When the movable partition is
        // on this side, the west crossing has to be made by the back tables.
        private static void DifferentWays(OfficeAssets assets)
        {
            using (var screen=new TowerScreen(assets,1280,720))
            for (int layout=0;layout<=1;++layout)
            {
                int seed=Enumerable.Range(0,10000).First(i=>
                {
                    var plan=Deck.ForTower(assets.Roster,i).Draw(4).Tower;
                    return plan.Floors[0].Number==3 && plan.Floors[0].Layout==layout &&
                        plan.Places.Any(p=>p.Floor==0 && p.Station==1);
                });
                string name="D11-canteen-"+(layout==0?"A":"B");
                using (var room=new TowerParty(assets,4,seed,name))
                using (var csv=new StreamWriter(name+".csv"))
                {
                    room.Open();
                    var map=room.Sim.Layout.For(0);
                    bool direct=map.CanPass(new PlanPoint(2,8),new PlanPoint(-2,8),OfficeLayout.PlayerRadius);
                    Check.That(direct==(layout==0),"Canteen partition is on the wrong side");
                    var pilot=new TourPilot(room,0);
                    int target=Enumerable.Range(4,3).Single(i=>room.Sim.Passenger(i).Floor==0 &&
                        room.Sim.Passenger(i).Position.DistanceTo(map.Stations[1])<.01);
                    Action<string> shot=delegate(string tag)
                    {
                        screen.Draw(room.Host);
                        using (FrameCapture.Read(screen.Window,name+"-"+tag+".png")) { }
                        screen.Surface.Present();
                    };
                    csv.WriteLine("step,held,dx,dy,x,y");
                    double cross=0;
                    bool gripped=false;
                    try
                    {
                        foreach (var sample in pilot.Canteen(target,direct))
                        {
                            var key=sample;
                            if (pilot.Carrying) key.Held|=Button.Left;
                            if (room.State.Incident.Hazard=="M" && room.Sim.Player(0).Focus.UseTarget!=null)
                                key.Held|=Button.Use;
                            key.Send(room.Host);
                            room.Step();
                            var pos=room.Sim.Player(0).Position;
                            csv.WriteLine("{0},{1},{2},{3},{4:F3},{5:F3}",room.State.Tick,(int)key.Held,key.X,key.Y,pos.X,pos.Y);
                            if (room.Host.MapOpen) shot("map");
                            if (cross==0 && pos.X<=0) { cross=pos.Y; shot("cross"); }
                            if (!gripped && room.State.Holders.ContainsKey(0)) { gripped=true; shot("grip"); }
                            if (pos.X>2.32 && pos.X<2.48 && Math.Abs(pos.Y-8)<.1 && key.Held==Button.None &&
                                key.X==0 && key.Y==0 && cross==0) shot("gate");
                        }
                        Check.That(gripped && room.State.Delivered.Count==1 && !room.Sim.Passenger(target).Active &&
                            Math.Abs(cross-(direct?8:16.5))<.12,"Did not stamp via the required aisle");
                        shot("stamp");
                        Console.WriteLine("{0} seed={1} target={2} west crossing y={3:F2} stamped by {4}",
                            name,seed,target,cross,room.State.Tick);
                    }
                    catch (Exception e) { throw new Exception(name+" seed="+seed+" step="+room.State.Tick+" "+e.Message); }
                }
            }
        }

        private static bool Gold(Color p)
        {
            return p.R>223 && p.G>167 && p.G<222 && p.B<118;
        }

        // Inspect ink in the rendered gold plate. The gap must split the
        // coworker number from a two-digit distance, even at minimum size.
        private static int LabelGap(Bitmap image,int sign)
        {
            int width=image.Width, height=image.Height;
            double scale=height/580.0;
            int start=sign<0?width/20:width-1-width/20;
            int first=-1;
            for (int y=height*28/100;y<height*82/100;++y)
            {
                int count=0;
                for (int i=0;i<120*scale;++i)
                    if (Gold(image.GetPixel(start-sign*i,y))) ++count;
                if (count>28*scale)
                {
                    if (first<0) first=y;
                    continue;
                }
                if (first<0) continue;
                int center=(first+y)/2, rows=y-first;
                first=-1;
                if (rows<29*scale || rows>42*scale) continue;
                int edge=0;
                for (int i=0;i<192*scale;++i)
                {
                    if (Gold(image.GetPixel(start-sign*i,center-(int)(12*scale)))) edge=i;
                    if (i-edge>12*scale) break;
                }
                int x0=sign<0?start+35*rows/36:start-edge+10*rows/36;
                int x1=sign<0?start+edge-8*rows/36:start-33*rows/36;
                int blank=0, gap=0, ink=0;
                for (int x=x0;x<=x1;++x)
                {
                    bool letter=false;
                    for (int v=-rows/4;v<=rows/4;++v)
                    {
                        var c=image.GetPixel(x,center+v);
                        if (c.R<175 && c.G<155) letter=true;
                    }
                    if (!letter) { ++blank; continue; }
                    if (ink>19*scale && x<x1-24*scale) gap=Math.Max(gap,blank);
                    ++ink;
                    blank=0;
                }
                if (ink>47*scale) return gap;
            }
            throw new Exception("Cannot find separated name and distance in the numbered gold label");
        }

        internal static void NumberedGuides(OfficeAssets assets)
        {
            int missed=0;
            foreach (int width in new[]{720,960})
            using (var screen=new TowerScreen(assets,width,width*9/16))
            for (int n=1;n<=3;++n)
            {
                int seed=Enumerable.Range(0,2000).First(s=>
                {
                    var shift=Deck.ForTower(assets.Roster,s).Draw(4);
                    if (shift.Tower.Floors[0].Number!=23 || shift.Tower.Places[3+n].Floor!=0 ||
                        shift.Tower.Places.Count(p=>p.Floor==0)!=2) return false;
                    var at=TowerLayout.Build(shift.Tower).Home(3+n);
                    return at.DistanceTo(new PlanPoint(12,14))>11;
                });
                using (var room=new TowerParty(assets,4,seed,"D11-guide-"+n+"-"+width))
                {
                    room.Open();
                    // This player holds the other rider. Only the free extra
                    // coworker's tag uses the gold highlight on the host.
                    new W4bTrip(room.Guest,room.Sim,room.Step).Collect(0);
                    var person=room.Sim.Passenger(3+n);
                    foreach (int side in new[]{-1,1})
                    {
                        var host=room.Sim.Player(0);
                        double turn=PlayHints.Direction(host,person.Position)-side*1.35;
                        room.Host.Look((int)Math.Round(turn/.0025),0);
                        room.Step();
                        Check.That(Math.Sign(PlayHints.Direction(room.Sim.Player(0),person.Position))==side,
                            "Wrong guide side");
                        screen.Draw(room.Host);
                        string path="D11-number-"+width+"-"+person.Id+(side<0?"-left":"-right")+".png";
                        using (var image=FrameCapture.Read(screen.Window,path))
                        {
                            int gap=LabelGap(image,side);
                            Console.WriteLine("{0} seed={1} gap={2}px",path,seed,gap);
                            if (gap<width/120) ++missed;
                        }
                        screen.Surface.Present();
                    }
                }
            }
            Check.That(missed==0,"Merged coworker number and metres on "+missed+" sides");
        }
    }

    // The production player asks for two samples and the driver can fall
    // back to a lighter format. Use the same constructor on a private window.
    internal sealed class TowerScreen : IDisposable
    {
        internal readonly OfficeWindow Window;
        internal readonly WglSurface Surface;
        private readonly Canvas3D canvas;
        private readonly GameScreen[] views;
        internal readonly int Width, Height;

        internal TowerScreen(OfficeAssets assets, int width, int height, int sides=1, int samples=2)
        {
            Width=width;
            Height=height;
            views=new GameScreen[sides];
            try
            {
                Window=new OfficeWindow { FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,
                    ClientSize=new Size(width,height) };
                Surface=(WglSurface)Activator.CreateInstance(typeof(WglSurface),
                    BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{Window,samples},CultureInfo.InvariantCulture);
                canvas=new Canvas3D(assets);
                for (int i=0;i<sides;++i) views[i]=new GameScreen(canvas);
                Check.That(Window.ClientSize==new Size(width,height) && !Window.Visible,"Offscreen client size");
            }
            catch { Dispose(); throw; }
        }

        internal void Draw(GameFlow game,int side=0)
        {
            Check.That(!Window.Visible && !Window.ContainsFocus && !Window.Capture,"Expected private game window");
            views[side].Draw(Width,Height,game);
        }

        public void Dispose()
        {
            foreach (var view in views) if (view!=null) view.Dispose();
            if (canvas!=null) canvas.Dispose();
            if (Surface!=null) Surface.Dispose();
            if (Window!=null) Window.Dispose();
            FrameCapture.CheckReleased();
        }
    }

    [Flags]
    internal enum Button
    {
        None=0, W=1, A=2, S=4, D=8, Left=16, Right=32, Lift=64, Use=128, Continue=256, Map=512
    }

    // One exact keyboard level per 20 ms, plus integer mouse deltas. There
    // are no target IDs, teleports, camera transforms or network state edits.
    internal struct Controls
    {
        internal Button Held;
        internal int X, Y;
        internal Controls(Button held,int x=0,int y=0) { Held=held; X=x; Y=y; }
        private static readonly Keys[] Codes={Keys.W,Keys.A,Keys.S,Keys.D,Keys.LButton,Keys.RButton,
            Keys.F,Keys.E,Keys.Q,Keys.Tab};

        internal void Send(GameFlow game)
        {
            for (int i=0;i<Codes.Length;++i) game.Key(Codes[i],((int)Held&(1<<i))!=0);
            game.Look(X,Y);
        }
    }

    internal sealed class TowerFilm
    {
        internal readonly TowerParty Party;
        internal readonly Controls[] Input;
        internal readonly short[] Pcm=new short[1920];
        private readonly short[] guestPcm=new short[1920];
        internal readonly string PathName;
        internal int Frame {get; private set;}
        internal string Events {get; private set;}
        internal double StepMs {get; private set;}
        private readonly Stopwatch timer=new Stopwatch();
        private int launches, catches, stamps, separated, peak, guestPeak, stereo, sidePeak, rides, fan;
        private readonly Action<TowerFilm> capture;
        private readonly bool quiet, vote;
        private const int Intro=65;
        internal const int Tail=150;
        private Snapshot State { get { return Party.State; } }
        private bool Duo { get { return Input.Length==2; } }

        private TowerFilm(TowerParty party, string folder, Action<TowerFilm> render, bool silent, bool veto)
        {
            Party=party;
            Input=new Controls[party.Players.Length];
            capture=render;
            PathName=folder;
            quiet=silent;
            vote=veto;
        }

        internal static void Play(OfficeAssets assets, bool duo, string folder,
            Action<TowerFilm> capture=null, bool quiet=false, bool vote=false, Controls[][] replay=null)
        {
            Directory.CreateDirectory(folder);
            int seed=duo?7005986:1603;
            using (var party=new TowerParty(assets,duo?2:1,seed,Path.Combine(folder,"profiles")))
            {
                var film=new TowerFilm(party,folder,capture,quiet,vote);
                try { film.Run(replay); }
                catch (Exception e)
                {
                    var game=party.Host.Session;
                    string where=game.Simulation==null?"door":game.Shift.Ticket+" step="+party.State.Tick;
                    throw new Exception("seed="+seed+" "+where+" frame="+film.Frame+" "+e.Message);
                }
            }
        }

        private void Run(Controls[][] replay)
        {
            if (quiet)
            {
                var game=Party.Host;
                C1Case.Press(game,Keys.Down,Keys.Down,Keys.Enter,Keys.Down,Keys.Down,Keys.Down,
                    Keys.Right,Keys.Down,Keys.Down,Keys.Right,Keys.Escape,Keys.Home);
                Check.That(game.Settings.Muted && game.Settings.ReducedMotion && game.Settings.Subtitles,
                    "Could not set silent / reduced motion from the menu");
            }
            Check.That(Party.Host.Session.Shift==null && Party.Host.Hints.Caption=="" &&
                Party.Host.Hints.Prompt=="" && !Party.Host.MapOpen,"Deal visible before opening");
            for (int n=0;n<Intro;++n)
            {
                timer.Restart();
                Party.Step();
                Present(n==0?"door":"");
            }
            timer.Restart();
            Party.Open();
            Present("enter");
            var sim=Party.Sim;
            var shift=Party.Host.Session.Shift;
            File.WriteAllText(Path.Combine(PathName,"ticket.txt"),shift.Ticket);
            var pilots=Enumerable.Range(0,Input.Length).Select(i=>new TourPilot(Party,i)).ToArray();
            var routes=pilots.Select((pilot,i)=>(Duo?pilot.Pair(vote):pilot.Solo()).GetEnumerator()).ToArray();
            int[] floors=new int[Input.Length];
            int[] prevRide=new int[Input.Length];
            int vetoes=0;
            while (!State.Finished)
            {
                int step=State.Tick;
                timer.Restart();
                for (int i=0;i<Input.Length;++i)
                {
                    if (replay!=null) Input[i]=replay[Frame][i];
                    else
                    {
                        Check.That(routes[i].MoveNext(),"Route ended before the game");
                        Input[i]=routes[i].Current;
                        if (pilots[i].Carrying) Input[i].Held|=Button.Left;
                    }
                    Input[i].Send(Party.Players[i]);
                }
                var before=State;
                for (int i=0;i<Input.Length;++i) prevRide[i]=sim.Player(i).RideTicks;
                Party.Step();
                Check.That(State.Tick==step+1,"Missed step in the film");
                var tags=new List<string>();
                if (State.Incident.StartTick==State.Tick) tags.Add("incident-"+State.Incident.Hazard);
                for (int i=0;i<Input.Length;++i)
                {
                    if (prevRide[i]==0 && sim.Player(i).RideTicks>0) { ++rides; tags.Add("F"+i); }
                    if (sim.Player(i).Floor!=floors[i])
                    {
                        floors[i]=sim.Player(i).Floor;
                        tags.Add("p"+i+"-"+sim.Layout.For(floors[i]).Number+"F");
                    }
                    if (State.Holders.ContainsKey(i) && !before.Holders.ContainsKey(i))
                        tags.Add("grip"+i+"-"+State.Holders[i]);
                }
                if (Duo && floors[0]!=floors[1]) ++separated;
                foreach (var edge in sim.Effects.ChairActions)
                {
                    if (edge.Catcher<0) { ++launches; tags.Add("slide"+edge.Sender+"-"+edge.Id); }
                    else
                    {
                        Check.That(edge.Catcher==1 && edge.Sender==0,"Wrong catcher");
                        ++catches;
                        tags.Add("catch1-"+edge.Id);
                    }
                }
                if (sim.Effects.Tower.Feedback.Any(e=>e.Kind==ToyCue.Fan && e.Tick==State.Tick))
                {
                    ++fan;
                    tags.Add("fan");
                }
                if (State.Stamped.Count>0)
                {
                    stamps+=State.Stamped.Count;
                    tags.Add("stamp-"+string.Join("-",State.Stamped));
                }
                if (State.HoldTicks==1) tags.Add("E");
                if (State.VoteRemaining>0 && before.VoteRemaining==0) tags.Add("vote");
                if (State.CooldownRemaining>0 && before.CooldownRemaining==0)
                {
                    Check.That(Duo && floors[0]!=floors[1],"Veto did not cross floors");
                    ++vetoes;
                    tags.Add("Q");
                }
                if (State.Finished) tags.Add(State.Reason.ToString());
                Present(string.Join("+",tags));
            }
            int expected=Duo?5:3;
            Check.That(Party.Host.Page==GamePage.Results && State.Passed && State.Recordable &&
                State.Reason==(Duo?RoundEnd.AllHome:RoundEnd.ClockOut) && State.Points==(Duo?600:300) &&
                State.Delivered.Count==expected && stamps==expected && State.Delivered.Distinct().Count()==expected &&
                Party.Host.Best!=null && Party.Host.Best.HighScore==State.Points,"Bad final score, stamp or save");
            Check.That(launches==(Duo?2:1) && catches==(Duo?1:0) && (Duo?separated>200:fan==1) &&
                vetoes==(vote?1:0) && rides==(Duo?6:3),"Missing split, catch, fan, Q, slide or F");
            if (Duo)
            {
                Party.Wait(()=>Party.Guest.Page==GamePage.Results);
                var other=Party.Guest.Room.Frame.State;
                Check.That(other.Delivered.SequenceEqual(State.Delivered) && other.Points==State.Points &&
                    other.Tick==State.Tick && other.Story==State.Story && other.Reason==State.Reason &&
                    Party.Guest.Best==null,"Different guest ending");
            }
            Array.Clear(Input,0,Input.Length);
            for (int n=0;n<Tail;++n)
            {
                timer.Restart();
                Party.Step();
                Present(n==Tail-1?"end":"");
            }
            Check.That(quiet?peak==0:peak>1000 && peak<32767 && stereo>10 && sidePeak>50 && (!Duo || guestPeak>1000),
                "Check audio peak="+peak+" guestPeak="+guestPeak+" stereoFrames="+stereo+" side="+sidePeak+" quiet="+quiet);
            Check.That(Frame==Intro+1+State.Tick+Tail,"Incorrect recording duration");
            Check.That(replay==null || Frame==replay.Length,"Wrong replay length");
            Console.WriteLine("{0} frames={1} tick={2} split={3} rides={4} slides={5} catches={6} " +
                "stamps={7} score={8} outcome={9} peak={10} guestPeak={11} stereoFrames={12} story={13}",
                PathName,Frame,State.Tick,separated,rides,launches,catches,stamps,State.Points,State.Reason,
                peak,guestPeak,stereo,State.Story);
        }

        private void Present(string events)
        {
            Party.Host.Mixer.MixStereo(Pcm);
            if (Duo) Party.Guest.Mixer.MixStereo(guestPcm);
            StepMs=timer.Elapsed.TotalMilliseconds;
            bool different=false;
            for (int n=0;n<Pcm.Length;++n)
            {
                peak=Math.Max(peak,Math.Abs((int)Pcm[n]));
                if ((n&1)!=0 && Pcm[n]!=Pcm[n-1])
                {
                    different=true;
                    sidePeak=Math.Max(sidePeak,Math.Abs(Pcm[n]-Pcm[n-1]));
                }
                if (Duo) guestPeak=Math.Max(guestPeak,Math.Abs((int)guestPcm[n]));
            }
            if (different) ++stereo;
            Events=events;
            if (events.Length>0)
                Console.WriteLine("frame={0} step={1} {2}",Frame,Party.Sim==null?-1:State.Tick,events);
            if (capture!=null) capture(this);
            ++Frame;
        }
    }

    internal sealed class TourPilot
    {
        private readonly TowerParty party;
        private readonly int seat;
        private OfficeSimulation Sim { get { return party.Sim; } }
        private PlayerBody Me { get { return Sim.Player(seat); } }
        private Snapshot State { get { return party.State; } }
        private const double East=Math.PI/2, West=-East, South=Math.PI;
        internal bool Carrying {get; private set;}

        internal TourPilot(TowerParty group,int i) { party=group; seat=i; }

        private static IEnumerable<Controls> Steps(params IEnumerable<Controls>[] actions)
        {
            foreach (var action in actions) foreach (var sample in action) yield return sample;
        }

        private static IEnumerable<Controls> Hold(int n,Button button=Button.None)
        {
            for (int i=0;i<n;++i) yield return new Controls(button);
        }

        private static int Turn(double d)
        {
            int target=(int)Math.Round(Math.Atan2(Math.Sin(d),Math.Cos(d))/.0025);
            return Math.Sign(target)*Math.Min(22,(Math.Abs(target)+3)/4);
        }

        private Controls Look(double yaw,double pitch=-.12)
        {
            return new Controls(Button.None,Turn(yaw-Me.Yaw),Turn(Me.Pitch-pitch));
        }

        private IEnumerable<Controls> Face(double yaw,double pitch=-.12)
        {
            for (int i=0;i<90;++i)
            {
                var cmd=Look(yaw,pitch);
                if (cmd.X==0 && cmd.Y==0) yield break;
                yield return cmd;
            }
            throw new Exception("Turn failed at "+Me.Position);
        }

        private IEnumerable<Controls> Go(double x,double y,double yaw)
        {
            var target=new PlanPoint(x,y);
            // A 23 m leg from the annex can take over 600 input frames
            // while carrying under repeated slows. Watch actual progress,
            // keeping the same match clock and exact destination tolerance.
            int last=0;
            double remaining=double.MaxValue;
            for (int tick=0;tick<1800 && tick-last<135;++tick)
            {
                var diff=target-Me.Position;
                if(diff.Length<remaining-.042)
                {
                    if(tick>590 && last<=590) Console.WriteLine("Long route p{0} {1} to {2}, {3:F2} m left",seat,Me.Position,target,diff.Length);
                    remaining=diff.Length;
                    last=tick;
                }
                if (diff.Length<(Carrying?.052:.08)) yield break;
                var cmd=Look(yaw,Carrying?-.18:-.12);
                double angle=Math.Atan2(diff.X,-diff.Y)-Me.Yaw-cmd.X*.0025;
                angle=Math.Round(angle*4/Math.PI)*Math.PI/4;
                if (Math.Cos(angle)>.5) cmd.Held|=Button.W;
                if (Math.Cos(angle)<-.5) cmd.Held|=Button.S;
                if (Math.Sin(angle)>.5) cmd.Held|=Button.D;
                if (Math.Sin(angle)<-.5) cmd.Held|=Button.A;
                yield return cmd;
            }
            throw new Exception("Stuck p"+seat+" at "+Me.Position+" going to "+target);
        }

        private IEnumerable<Controls> Grab(int index, bool catchChair=false)
        {
            var rider=Sim.Passenger(index);
            var d=rider.Position-Me.Position;
            if (!catchChair)
            {
                foreach (var c in Face(Math.Atan2(d.X,-d.Y),-.19)) yield return c;
                foreach (var c in Hold(10)) yield return c;
            }
            Carrying=true;
            yield return new Controls();
            Check.That(State.Holders.ContainsKey(seat) && State.Holders[seat]==rider.Id,
                "Failed grip of "+rider.Id+" by p"+seat+" at "+Me.Position+" toward "+rider.Position);
            for (int i=0;i<18;++i)
            {
                bool phone=Me.Focus.UseTarget==rider.Id && State.Incident.Hazard=="M";
                yield return new Controls(phone?Button.Use:Button.None);
            }
        }

        private IEnumerable<Controls> Slide(int index,int ticks=1)
        {
            yield return new Controls(Button.Right);
            Carrying=false;
            Check.That(Sim.Passenger(index).Rolling && !State.Holders.ContainsKey(seat),"No slide");
            foreach (var c in Hold(ticks-1,Button.Right)) yield return c;
        }

        private IEnumerable<Controls> WaitUntil(Func<bool> done,string reason,int limit=600)
        {
            for (int i=0;!done();++i)
            {
                Check.That(i<limit,reason+" p"+seat+" at "+Me.Position);
                yield return new Controls();
            }
        }

        private IEnumerable<Controls> Stamp(int index)
        {
            foreach (var c in WaitUntil(()=>!Sim.Passenger(index).Active,
                "No stamp "+index+" at "+Sim.Passenger(index).Position,170)) yield return c;
            Carrying=false;
            foreach (var c in Hold(22)) yield return c;
        }

        private IEnumerable<Controls> Ride(bool longPress=false)
        {
            int start=Me.Floor;
            for (int t=0;t<35;++t) yield return new Controls(t==0 || longPress?Button.Lift:Button.None);
            Check.That(Me.Floor==(start+1)%4 && Me.RideTicks==0,"Unfinished lift from "+start+" at "+Me.Position);
            foreach (var c in Hold(12)) yield return c;
        }

        private IEnumerable<Controls> ToBlue()
        {
            return Steps(Go(12,4.7,East),Go(16.8,4.7,East),Go(16.8,2.4,0),Face(0),Hold(14));
        }

        private IEnumerable<Controls> Fan()
        {
            foreach (var c in Steps(Go(11.12,13.12,-.78),Grab(0),Go(12,18.75,0),Face(0,-.22),Hold(27))) yield return c;
            var pad=Sim.Layout.For(0).Toys[1];
            Check.That(pad.Contains(Sim.Passenger(0).Position),"Missed fan");
            while (State.Tick%180<125 || State.Tick%180>164) yield return new Controls();
            foreach (var c in Steps(Slide(0,11),Go(10.85,17.3,.16),Go(11.15,9,.10),Go(12,4.8,0),Stamp(0))) yield return c;
        }

        private IEnumerable<Controls> CarryToGreen(int index)
        {
            return Steps(Go(12,8.1,0),Go(12,3.35,0),Face(0,-.23),Stamp(index));
        }

        internal IEnumerable<Controls> Solo()
        {
            return Steps(Hold(38),Hold(62,Button.Map),Fan(),ToBlue(),Ride(true),
                Go(16.8,7.9,South),Go(23.45,8.8,East),Grab(1),CarryToGreen(1),
                ToBlue(),Ride(),Hold(58,Button.Map),Hold(14),Ride(),
                Go(16.8,8,South),Go(-1.5,8,West),Grab(3),CarryToGreen(3),Hold(24),
                Hold(60,Button.Use));
        }

        internal IEnumerable<Controls> Pair(bool veto)
        {
            if (seat==0)
                return Steps(Hold(42),Go(11.12,13.12,-.78),Grab(0),Go(12,12,0),Face(0,-.2),
                    Hold(14),Slide(0),Go(10.95,9.7,.16),Go(12,4.5,0),Stamp(0),ToBlue(),Ride(),
                    Go(16.8,5.6,East),Hold(48),Hold(70,Button.Map),Go(16.8,2.4,0),Face(0),Ride(),
                    Go(16.8,8,South),Go(-1.5,8,West),Grab(2),Go(-.15,8,East),Face(East,-.17),
                    WaitUntil(()=>Sim.Player(1).Floor==2 && Sim.Player(1).Position.DistanceTo(new PlanPoint(8.9,8))<.15,
                        "Catcher late"),Hold(25),Slide(2,12),Go(7,8,East),Go(12,6,0),
                    ToBlue(),Ride(),Go(16.8,8.2,South),Go(25.5,8.25,East),Grab(3),CarryToGreen(3),
                    Vote(veto),Go(10.2,4.8,South),Face(South),Hold(70,Button.Map),Hold(420));
            return Steps(Hold(42),Go(12,5,0),ToBlue(),Ride(),
                Go(16.8,4.45,South),Go(20.3,4.45,East),Go(20.3,2,0),Go(21.4,2,East),Grab(1),
                Go(20,2,West),Go(20,4.6,South),Go(12,4.6,West),Go(12,3.35,0),Face(0),Stamp(1),
                ToBlue(),Ride(),Go(16.8,8,South),Go(8.9,8,West),Face(West,-.16),
                WaitUntil(()=>Sim.Passenger(2).Rolling && Me.Position.DistanceTo(Sim.Passenger(2).Position)<1.9,
                    "No oncoming chair"),Grab(2,true),CarryToGreen(2),ToBlue(),Veto(veto),Ride(),
                Go(16.8,8,South),Go(12,8,West),Go(12,14.4,South),Go(-1.5,14.4,West),
                Grab(4),Go(12,14.4,East),CarryToGreen(4));
        }

        internal IEnumerable<Controls> Canteen(int target,bool direct)
        {
            double y=direct?8:16.5;
            return Steps(Go(12,8,0),Go(2.4,8,West),Face(West),Hold(1),Hold(1,Button.Map),
                Go(2.4,y,South),Go(-1.9,y,West),Go(-1.9,13.5,direct?South:0),
                Go(-2.48,13.5,West),Grab(target),Go(-1.9,13.5,West),Go(-1.9,y,direct?South:0),
                Go(2.4,y,West),Go(2.4,8,South),Go(12,8,West),Face(0,-.17),Go(12,3.35,0),Stamp(target));
        }

        private IEnumerable<Controls> Vote(bool active)
        {
            if (!active) yield break;
            foreach (var c in Hold(60,Button.Use)) yield return c;
            foreach (var c in Hold(950)) yield return c;
        }

        private IEnumerable<Controls> Veto(bool active)
        {
            if (!active) yield break;
            foreach (var c in WaitUntil(()=>party.Guest.Room.CanCancel,"Remote proposal missing",1000)) yield return c;
            yield return new Controls(Button.Continue);
            foreach (var c in Hold(8)) yield return c;
        }

        private IEnumerable<Controls> Walk(PlanPoint target,bool backwards)
        {
            double yaw=Math.Atan2(target.X-Me.Position.X,Me.Position.Y-target.Y);
            return Go(target.X,target.Y,yaw+(backwards?Math.PI:0));
        }

        // The ten-round room uses the same collision-aware navigator as the
        // route suite. Here it can only send eight keyboard directions.
        internal IEnumerable<Controls> Jobs(IEnumerable<int> indices)
        {
            foreach (int index in indices)
            {
                var rider=Sim.Passenger(index);
                while (Me.Floor!=rider.Floor)
                {
                    if (!Me.Focus.AtLift)
                        foreach (var c in Steps(Go(12,5,0),ToBlue())) yield return c;
                    foreach (var c in Ride()) yield return c;
                }
                if (Me.Focus.AtLift) foreach (var c in Go(16.8,5,South)) yield return c;
                var path=OffDuty.Play.Tests.TowerRouteCase.Route(Sim.Layout.For(Me.Floor),rider.Position);
                if (index!=0)
                    for (int i=0;i<path.Count-1;++i)
                        foreach (var c in Walk(path[i],false)) yield return c;
                var gap=rider.Position-Me.Position;
                if (gap.Length>1.55)
                    foreach (var c in Walk(rider.Position-gap*(1.55/gap.Length),false)) yield return c;
                foreach (var c in Grab(index)) yield return c;
                for (int i=path.Count-2;i>=0;--i)
                    foreach (var c in Walk(path[i],true)) yield return c;
                // Turn in the broad hall before dragging through the narrow
                // green door. A late pivot can leave the rider behind a jamb.
                foreach (var c in Steps(Face(0,-.17),Go(12,3.35,0),Stamp(index))) yield return c;
            }
        }
    }
}
