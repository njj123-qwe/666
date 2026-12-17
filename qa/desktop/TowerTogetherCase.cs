using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Each seat has a real controller, its own disposable profile, and a
    // loopback TCP endpoint. Only the host exposes the simulation.
    internal sealed class TowerParty : IDisposable
    {
        internal readonly GameFlow[] Players;
        internal GameFlow Host { get { return Players[0]; } }
        internal GameFlow Guest { get { return Players[1]; } }
        internal OfficeSimulation Sim { get { return Host.Session.Simulation; } }
        internal Snapshot State { get { return Sim.Current; } }

        internal TowerParty(OfficeAssets assets, int count, int seed, string directory, bool tapGuest=false)
        {
            Players = new GameFlow[count];
            try
            {
                for (int i = 0; i < count; ++i)
                {
                    var path = Path.GetFullPath(Path.Combine(directory, "seat" + i));
                    var game = Players[i] = new GameFlow(Deck.ForTower(assets.Roster, i == 0 ? seed : i),
                        new PlayerProfile(path), new GameMixer(assets), assets.Csv);
                    if (count == 1) break;
                    if (i == 0) { Check.That(Host.Host(IPAddress.Loopback, 0), "Cannot host"); continue; }
                    if (tapGuest) C1Case.Press(game, Keys.Down, Keys.Down, Keys.Enter,
                        Keys.Down, Keys.Down, Keys.Right, Keys.Escape, Keys.Home);
                    Check.That(game.Settings.TapMode==tapGuest,"Unexpected guest controls");
                    Check.That(game.Join(IPAddress.Loopback, Host.Room.Port), "Cannot join");
                    Wait(() => game.Page == GamePage.Room && Host.Room.Count == i+1);
                    Check.That(game.Room.Slot == i && game.Session.Simulation == null, "Guest slot or simulation");
                    C1Case.Press(game, Keys.Enter);
                    Wait(() => Host.Room.ReadyToOpen);
                }
                Check.That(Host.Session.Shift == null, "Revealed ticket before opening");
            }
            catch { Dispose(); throw; }
        }

        internal void Open()
        {
            C1Case.Press(Host, Keys.Enter);
            Wait(() => Players.All(p => p.Playing));
            Check.That(Sim.Layout != null && State.Tick == 0, "Opening did not start a four-floor trip");
        }

        internal void Wait(Func<bool> done)
        {
            var clock = Stopwatch.StartNew();
            while (!done())
            {
                foreach (var p in Players) if (p != null) p.Advance(TimeSpan.Zero);
                Check.That(clock.ElapsedMilliseconds < 5000, "Room sync timed out");
            }
        }

        internal void Step()
        {
            for (int i = 1; i < Players.Length; ++i) Players[i].Advance(C2Room.Tick);
            Host.Advance(C2Room.Tick);
            for (int i = 1; i < Players.Length; ++i) Players[i].Advance(TimeSpan.Zero);
        }

        public void Dispose()
        {
            foreach (var p in Players) if (p != null) p.Dispose();
        }
    }

    // The fourth player runs in another process. Its input and view cross
    // real loopback TCP. Its test pipe only clocks the player and reports the
    // last view, never transports game state to the guest.
    internal sealed class TowerWitness : IDisposable
    {
        private sealed class Direction
        {
            private readonly NetworkStream source,destination;
            private readonly Queue<KeyValuePair<int,byte[]>> pending=new Queue<KeyValuePair<int,byte[]>>();
            private int count,tail;
            internal int Retries;

            internal Direction(TcpClient from,TcpClient to)
            {
                source=from.GetStream();
                destination=to.GetStream();
            }

            internal void Move(int now,bool wait=false)
            {
                if (wait)
                {
                    var clock=Stopwatch.StartNew();
                    while (!source.DataAvailable)
                        Check.That(clock.ElapsedMilliseconds<2000,"Missing game update at "+now);
                }
                while (source.DataAvailable)
                {
                    var bytes=new byte[4096];
                    int length=source.Read(bytes,0,bytes.Length);
                    Check.That(length>0,"Unexpected loopback EOF");
                    Array.Resize(ref bytes,length);
                    // Two steps each way. Model the extra wait caused by a
                    // retry every 50 transfers without duplicating TCP data.
                    if (now>=0)
                    {
                        bool retry=++count%50==0;
                        if (retry) ++Retries;
                        tail=Math.Max(tail,now+(retry?7:2));
                    }
                    pending.Enqueue(new KeyValuePair<int,byte[]>(tail,bytes));
                }
                while (pending.Count>0 && (now<0 || pending.Peek().Key<=now))
                {
                    var bytes=pending.Dequeue().Value;
                    destination.Write(bytes,0,bytes.Length);
                }
                if (now<0) tail=0;
            }
        }

        private readonly Process process;
        private readonly TowerParty group;
        private readonly TcpClient host,guest;
        private readonly Direction up,down;
        internal int Retries { get { return up.Retries+down.Retries; } }
        internal int Lag { get; private set; }

        internal TowerWitness(TowerParty party)
        {
            group=party;
            var listener=new TcpListener(IPAddress.Loopback,0);
            listener.Start();
            try
            {
                int port=((IPEndPoint)listener.LocalEndpoint).Port;
                var info=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,
                    "TowerTogether --tower-witness "+port) {
                    CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,UseShellExecute=false,
                    RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                    StandardOutputEncoding=Encoding.UTF8 };
                process=Process.Start(info);
                var timer=Stopwatch.StartNew();
                while (!listener.Pending())
                {
                    Check.That(!process.HasExited && timer.ElapsedMilliseconds<6000,"Guest did not connect");
                    foreach (var p in party.Players) p.Advance(TimeSpan.Zero);
                }
                guest=listener.AcceptTcpClient();
                host=new TcpClient(AddressFamily.InterNetwork);
                host.Connect(IPAddress.Loopback,group.Host.Room.Port);
                foreach (var socket in new[]{guest,host})
                {
                    socket.NoDelay=true;
                    socket.ReceiveTimeout=socket.SendTimeout=2000;
                }
                up=new Direction(guest,host);
                down=new Direction(host,guest);
                Lobby();
            }
            catch { Dispose(); throw; }
            finally { listener.Stop(); }
        }

        private string Ask(string command=null)
        {
            if (command!=null) process.StandardInput.WriteLine(command);
            var read=process.StandardOutput.ReadLineAsync();
            Check.That(read.Wait(6000),"No response from observer "+command);
            if (read.Result==null) throw new Exception("Observer stopped "+process.StandardError.ReadToEnd());
            return read.Result;
        }

        private void Lobby()
        {
            group.Wait(delegate
            {
                if (process.HasExited) throw new Exception("Observer stopped "+process.StandardError.ReadToEnd());
                up.Move(-1);
                down.Move(-1);
                return group.Host.Room.Count==4 && group.Host.Room.ReadyToOpen;
            });
            string reply=Ask();
            // The desktop discovery runner announces the case before Run().
            if (reply=="RUN TowerTogetherCase") reply=Ask();
            Check.That(reply=="ready","Fourth player did not ready: "+reply);
        }

        internal void Ready()
        {
            down.Move(-1,true);
            process.StandardInput.WriteLine("ready");
            Lobby();
        }

        internal void Open()
        {
            down.Move(-1,true);
            Check.That(Ask("open")=="blind","Stale view on restart");
        }

        internal void Step(int tick)
        {
            down.Move(tick);
            int seen=int.Parse(Ask("step"));
            Check.That(seen<=tick,"Future guest view");
            Lag=Math.Max(Lag,tick-seen);
            up.Move(tick,true);
        }

        internal void Publish(int tick)
        {
            down.Move(tick,true);
        }

        internal string EndRound()
        {
            down.Move(-1);
            up.Move(-1);
            return Ask("result");
        }

        internal void Finish()
        {
            process.StandardInput.WriteLine("end");
            Check.That(process.WaitForExit(6000) && process.ExitCode==0,"Guest did not exit cleanly");
        }

        public void Dispose()
        {
            if (guest!=null) guest.Close();
            if (host!=null) host.Close();
            if (process==null) return;
            if (!process.HasExited) { process.Kill(); process.WaitForExit(3000); }
            process.Dispose();
        }

        private static void WaitFor(GameFlow game,GamePage page)
        {
            var clock=Stopwatch.StartNew();
            while (game.Page!=page)
            {
                game.Advance(TimeSpan.Zero);
                Check.That(game.Room!=null && clock.ElapsedMilliseconds<4000,"Guest waiting for "+page);
            }
        }

        internal static bool Child()
        {
            var args=Environment.GetCommandLineArgs();
            if (args.Length!=4 || args[2]!="--tower-witness") return false;
            Console.OutputEncoding=new UTF8Encoding(false);
            var assets=OfficeAssets.Load();
            using (var screen=new TowerScreen(assets,960,540))
            using (var log=new StreamWriter("D11-observer.csv"))
            using (var game=new GameFlow(Deck.ForTower(assets.Roster,30),
                new PlayerProfile(Path.GetFullPath("D11-observer")),new GameMixer(assets),assets.Csv))
            {
                log.WriteLine("round,step,view,buttons,dx,floor");
                Check.That(game.Join(IPAddress.Loopback,int.Parse(args[3])),"Observer could not join");
                WaitFor(game,GamePage.Room);
                C1Case.Press(game,Keys.Enter);
                game.Advance(TimeSpan.Zero);
                Console.WriteLine("ready");
                var samples=new short[1920];
                int tick=0;
                bool pressed=false;
                for (;;)
                {
                    string command=Console.ReadLine();
                    if (command=="end") return true;
                    if (command=="ready")
                    {
                        C1Case.Press(game,Keys.Enter,Keys.Enter);
                        game.Advance(TimeSpan.Zero);
                        game.Advance(TimeSpan.Zero);
                        Check.That(game.Room.Frame==null && !game.MapOpen && game.Hints.Prompt=="","Stale lobby");
                        Console.WriteLine("ready");
                    }
                    else if (command=="open")
                    {
                        WaitFor(game,GamePage.Playing);
                        var view=game.Room.Frame;
                        Check.That(game.Room.Slot==3 && game.Session.Simulation==null && view.State.Tick==0 &&
                            view.Effects.Tower.VisitedMask==1 && view.Effects.Tower.Number(1)==0 &&
                            view.State.Points==0 && view.People[3].Floor==0,"Wrong guest opening");
                        pressed=false;
                        tick=0;
                        Console.WriteLine("blind");
                    }
                    else if (command=="step")
                    {
                        game.Advance(TimeSpan.Zero);
                        var view=game.Room.Frame;
                        var p=view.People[3];
                        if (p.Focus.AtLift) pressed=true;
                        var buttons=pressed?Button.Lift:p.Position.Y>5.5?Button.W:
                            p.Position.X<16.1?Button.D:Button.W;
                        var cmd=new Controls(buttons,tick==0?195:0);
                        cmd.Send(game);
                        game.Advance(C2Room.Tick);
                        game.Mixer.MixStereo(samples);
                        log.WriteLine("{0},{1},{2},{3},{4},{5}",view.State.RoundId,++tick,view.State.Tick,
                            (int)buttons,cmd.X,p.Floor);
                        Console.WriteLine(view.State.Tick);
                    }
                    else if (command=="result")
                    {
                        WaitFor(game,GamePage.Results);
                        game.Key(Keys.F,false);
                        Check.That(game.Room.Frame.People[3].Floor==1 && game.Best==null,"Wrong observer result");
                        TowerTogetherCase.Save(screen,game,"guest");
                        Console.WriteLine(TowerTogetherCase.Result(game));
                    }
                    else throw new Exception("Invalid observer command");
                }
            }
        }
    }

    internal static class TowerTogetherCase
    {
        public static void Run()
        {
            if (TowerWitness.Child()) return;
            var assets = OfficeAssets.Load();
            SameSpot(assets);
            CartGate(assets,true);
            CartGate(assets,false);
            foreach (int seed in new[]{14,17,0}) Coast(assets,seed);
            foreach (bool split in new[]{ true,false })
            foreach (bool tap in new[]{ false,true })
            foreach (bool turn in new[]{ true,false })
                RetryAfterLaunch(assets, tap, split, turn);
            DelayedFirstGrip(assets);
            RapidRelaunch(assets);
            TowerFilm.Play(assets,true,"D11-duo");
            TowerFilm.Play(assets,true,"D11-veto",vote:true);
            Series(assets);
        }

        private static void SameSpot(OfficeAssets assets)
        {
            using (var room=new TowerParty(assets,2,9589,"D11-same"))
            {
                room.Open();
                var me=new W4bTrip(room.Host,room.Sim,room.Step);
                var other=new W4bTrip(room.Guest,room.Sim,room.Step);
                other.Walk(12,5,0);
                other.Walk(16.8,5,W4bTrip.East);
                other.Walk(16.8,2.4,0);
                C1Case.Press(room.Guest,Keys.F);
                other.Wait(40);
                other.Walk(16.8,5,Math.PI);
                other.Walk(12,5,-W4bTrip.East);
                other.Walk(12,9.3,0);
                me.Collect(0);
                me.Walk(12,9.3,0);
                me.Wait(10);
                var hints=room.Guest.Hints;
                Check.That(me.Me.Position.DistanceTo(other.Me.Position)<.14 && other.Me.Floor==1 &&
                    me.Me.Focus.UseTarget=="E" && other.Me.Focus.UseTarget==null && hints.Warning.Contains("08F") &&
                    hints.Caption=="" && !hints.Prompt.Contains("静音"),"Other floor received local phone controls");
                C1Case.Press(room.Guest,Keys.E,Keys.LButton);
                other.Wait(5);
                Check.That(room.State.Incident.Phase==IncidentPhase.Warning && room.State.Holders.Count==1 &&
                    room.State.Holders[0]=="E","Remote same-position E cancelled phone");
                C1Case.Press(room.Host,Keys.E);
                me.Wait(2);
                Check.That(room.State.Incident.Phase==IncidentPhase.Cancelled,"Local E missed");
                room.Host.Key(Keys.LButton,false);
                other.Walk(13.8,14.96,0);
                other.Wait(5);
                C1Case.Press(room.Guest,Keys.LButton);
                other.Wait(4);
                Check.That(!room.State.Holders.ContainsKey(1) && room.Guest.Hints.Gear=="" &&
                    !other.Me.Focus.CanRecover,"Different floor grabbed the cart");
                Console.WriteLine("08F caller muted only locally, 16F same-position guest excluded from cart");
            }
        }

        private static void CartGate(OfficeAssets assets,bool loaded)
        {
            int seed=Enumerable.Range(0,200).First(i=>Deck.ForTower(assets.Roster,i).Draw(2).Hazard=="W");
            using (var room=new TowerParty(assets,2,seed,"D11-cart-"+loaded))
            {
                room.Open();
                var player=room.Host;
                var trip=new W4bTrip(player,room.Sim,room.Step);
                if (loaded) trip.Board(0);
                trip.Rail();
                player.Key(Keys.D,true);
                trip.Wait(5);
                player.Key(Keys.D,false);
                player.Key(Keys.W,true);
                for (int i=0;i<165 && room.Sim.Cart.Position.Y>3.32;++i) room.Step();
                player.Key(Keys.W,false);
                player.Key(Keys.Space,true);
                trip.Wait(45);
                player.Key(Keys.Space,false);
                Check.That(trip.Me.Focus.AtLift && room.Sim.Cart.Velocity.Length==0,
                    "Missed blue gate at "+room.Sim.Cart.Position);
                player.Key(Keys.F,true);
                trip.Wait(80);
                player.Key(Keys.F,false);
                int floor=loaded?0:1;
                Check.That(trip.Me.Floor==floor && room.Sim.Cart.Floor==floor && room.Sim.Player(1).Floor==0 &&
                    !room.Sim.Cart.Riding && room.State.Holders[0]=="cart" &&
                    room.Guest.Room.Frame.Cart.Floor==floor && room.Guest.Room.Frame.Cart.Riding==false &&
                    (room.State.Seats[0]!=null)==loaded && room.State.Points==0,"Cart crossed with rider or lost driver");
                Console.WriteLine("cart seed={0} loaded={1} held F 80 ticks floor={2}",seed,loaded,floor);
            }
        }

        private static void Coast(OfficeAssets assets,int seed)
        {
            using (var room=new TowerParty(assets,2,seed,"D11-coast-"+seed))
            {
                room.Open();
                var driver=room.Host;
                var trip=new W4bTrip(driver,room.Sim,room.Step);
                var pad=room.Sim.Layout.For(0).Toys[0];
                trip.Rail();
                Func<CartBody> cart=()=>room.Sim.Cart;
                driver.Key(Keys.S,true);
                for (int i=0;i<65 && cart().Position.Y<15.13;++i) room.Step();
                driver.Key(Keys.S,false);
                driver.Key(Keys.Space,true);
                var turn=pad.Direction.X>0?Keys.A:Keys.D;
                driver.Key(turn,true);
                trip.Wait(33);
                driver.Key(turn,false);
                driver.Key(Keys.Space,false);
                driver.Key(Keys.W,true);
                double coast=room.Host.Session.Shift.Gear=="K"?1.125:1.5;
                for (int i=0;i<150 && Math.Abs(cart().Position.X-pad.Center.X)>coast;++i) room.Step();
                driver.Key(Keys.W,false);
                driver.Key(Keys.Space,true);
                trip.Wait(40);
                driver.Key(turn,true);
                trip.Wait(33);
                driver.Key(turn,false);
                while (room.State.Tick%180!=110) room.Step();
                driver.Key(Keys.Space,false);
                driver.Key(Keys.W,true);
                for (int i=0;i<55 && !pad.Contains(cart().Position);++i) room.Step();
                driver.Key(Keys.W,false);
                driver.Key(Keys.LButton,false);
                room.Step();
                string where="seed="+seed+" "+pad.Kind+" release="+room.State.Tick+" at "+cart().Position;
                Check.That(pad.Contains(cart().Position) && room.State.Holders.Count==0,where);
                int last=0;
                var hits=new HashSet<int>();
                for (int i=1;i<=540;++i)
                {
                    room.Step();
                    Check.That(room.State.Holders.Count==0 && cart().Velocity.Length<=5.201,where);
                    foreach (var e in room.Sim.Effects.Tower.Feedback)
                        if (e.Tick==room.State.Tick && e.Id=="cart")
                            Check.That(hits.Add(e.Pad),where+" pad reboost");
                    if (cart().Velocity.Length>.0001) last=i;
                }
                Check.That(hits.Contains(0) && last>1 && last<160 && room.State.Points==0 &&
                    !room.Guest.Room.Frame.State.Holders.Any(),where+" did not coast");
                Console.WriteLine("keyboard coast {0} pads={1} lastMove={2}/540",where,hits.Count,last);
            }
        }

        private static void Series(OfficeAssets assets)
        {
            using (var screen=new TowerScreen(assets,960,540))
            using (var room=new TowerParty(assets,3,708,"D11-series"))
            using (var witness=new TowerWitness(room))
            using (var log=new StreamWriter("D11-four.csv"))
            {
                int rematches=0,differentOutcomes=0;
                log.WriteLine("round,step,slot,buttons,dx,dy,floor,grip,stamped,points");
                for (int round=1;round<=10;++round)
                {
                    if (round>1)
                    {
                        C1Case.Press(room.Host,Keys.Enter);
                        foreach (var p in room.Players.Skip(1)) C1Case.Press(p,Keys.Enter,Keys.Enter);
                        witness.Ready();
                        ++rematches;
                    }
                    Check.That(room.Host.Session.Shift==null && room.Players.All(g=>g.Room.Frame==null &&
                        !g.MapOpen && !g.Hints.SlideHelp),"Old round in the lobby");
                    room.Open();
                    witness.Open();
                    var shift=room.Host.Session.Shift;
                    File.WriteAllText("D11-r"+round+"-ticket.txt",shift.Ticket);
                    Check.That(room.State.Total==7 && room.State.RoundId==round && room.State.Need==6 &&
                        room.State.Points==0 && room.State.Stamped.Count==0 && room.State.Holders.Count==0 &&
                        room.Sim.Effects.Tower.VisitedMask==1,"Not a fresh four-player game");
                    int omitted=round%3==0?-1:4+round%3;
                    var jobs=new[]{new List<int>(),new List<int>(),new List<int>()};
                    for (int floor=0;floor<4;++floor)
                    for (int i=0;i<7;++i)
                        if (i!=omitted && shift.Tower.Places[i].Floor==floor)
                            jobs[(floor+(i<4?0:1))%3].Add(i);
                    var pilots=Enumerable.Range(0,3).Select(i=>new TourPilot(room,i)).ToArray();
                    var routes=pilots.Select((pilot,i)=>pilot.Jobs(jobs[i]).GetEnumerator()).ToArray();
                    int split=0,stamps=0,changes=0;
                    bool left=false;
                    try
                    {
                        while (!room.State.Finished)
                        {
                            var commands=new Controls[3];
                            for (int i=0;i<3;++i)
                            {
                                if (i==2 && left) continue;
                                var cmd=routes[i].MoveNext()?routes[i].Current:new Controls();
                                if (pilots[i].Carrying) cmd.Held|=Button.Left;
                                if (room.State.Incident.Hazard=="M" && room.Sim.Player(i).Focus.UseTarget!=null)
                                    cmd.Held|=Button.Use;
                                if (i==0 && omitted>=0 && room.State.Passed) cmd.Held|=Button.Use;
                                cmd.Send(room.Players[i]);
                                commands[i]=cmd;
                            }
                            if (round==10 && !left && room.State.Passed)
                            {
                                C1Case.Press(room.Players[2],Keys.Escape,Keys.End,Keys.Enter);
                                left=true;
                            }
                            int last=room.Sim.Player(3).Floor;
                            witness.Step(room.State.Tick);
                            room.Step();
                            witness.Publish(room.State.Tick);
                            for (int i=0;i<3;++i)
                            {
                                string held;
                                room.State.Holders.TryGetValue(i,out held);
                                log.WriteLine("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9}",round,room.State.Tick,i,
                                    (int)commands[i].Held,commands[i].X,commands[i].Y,room.Sim.Player(i).Floor,
                                    held,string.Join("/",room.State.Stamped),room.State.Points);
                            }
                            if (room.Sim.Player(3).Floor!=last) ++changes;
                            if (room.Sim.Player(3).Floor!=room.Sim.Player(0).Floor) ++split;
                            stamps+=room.State.Stamped.Count;
                            if (room.State.Tick==450)
                                Check.That(changes==1 && room.Sim.Player(3).Floor==1,"Delayed F lost or repeated");
                        }
                        var end=room.State;
                        Check.That(end.Passed && end.Reason==(omitted<0?RoundEnd.AllHome:RoundEnd.ClockOut) &&
                            end.Points==(omitted<0?800:600) && end.ExtraTicks==(left?750:0) && end.Recordable!=left &&
                            stamps==(omitted<0?7:6) && split>100 && changes==1,"Score, stamps, F or departure");
                        room.Wait(()=>room.Guest.Page==GamePage.Results);
                        var remote=witness.EndRound();
                        Save(screen,room.Host,"host");
                        if (Result(room.Host)!=Result(room.Guest) || remote!=Result(room.Host) ||
                            !left && Result(room.Host)!=Result(room.Players[2])) ++differentOutcomes;
                        Console.WriteLine("round={0} split={1} {2}",round,split,Result(room.Host));
                    }
                    catch (Exception e)
                    {
                        throw new Exception("seed=708 round="+round+" step="+room.State.Tick+" "+shift.Ticket+" "+e.Message);
                    }
                }
                witness.Finish();
                Console.WriteLine("rematches={0} differentOutcomes={1} retries={2} maxLag={3}",
                    rematches,differentOutcomes,witness.Retries,witness.Lag);
                Check.That(rematches>=9 && differentOutcomes==0 && witness.Retries>0 &&
                    witness.Lag>=6 && witness.Lag<25,"Room disagreement or missing delay");
            }
        }

        internal static void Save(TowerScreen screen,GameFlow game,string actor)
        {
            string name="D11-r"+game.Room.Frame.State.RoundId+"-"+actor;
            screen.Draw(game);
            using (FrameCapture.Read(screen.Window,name+".png")) { }
            screen.Surface.Present();
            File.WriteAllText(name+".txt","pid="+Process.GetCurrentProcess().Id+" "+Result(game));
        }

        internal static string Result(GameFlow game)
        {
            var frame=game.Room.Frame;
            var s=frame.State;
            return string.Join(" ",s.RoundId,s.Tick,s.Points,s.ExtraTicks,s.Reason,
                string.Join("/",frame.Riders.Select(r=>r.Id+"@"+r.Floor)),string.Join("/",s.Delivered),
                s.Incident.Hazard,s.Incident.Target,s.Incident.StartTick,s.Incident.Phase,
                frame.Effects.Tower.IncidentFloor,game.Room.Summary.Story);
        }

        // An entire new grip and launch may fit between two observations.
        // An older launch in that same batch must never prove a later miss.
        private static void RapidRelaunch(OfficeAssets assets)
        {
            var acknowledgements=typeof(OffDuty.Net.RoomFrame).GetField("Acknowledged",
                BindingFlags.Instance|BindingFlags.NonPublic);
            int errors=0;
            foreach (bool firstSlide in new[]{false,true})
            foreach (bool miss in new[]{false,true})
            for (int phase=-2;phase<=2;++phase)
            using (var room=new TowerParty(assets,2,441,"recast-"+firstSlide+"-"+miss+"-"+phase))
            {
                var guest=room.Guest;
                room.Open();
                var trip=new W4bTrip(guest,room.Sim,room.Step);
                trip.Walk(11.13,13.13,-W4bTrip.East/2);
                trip.Wait(5+(9-trip.State.Tick%5)%5);
                int start=room.State.Tick;
                Func<int> ack=()=>((int[])acknowledgements.GetValue(guest.Room.Frame))[1];
                Action firstView=()=>{
                    room.Host.Advance(C2Room.Tick);
                    room.Wait(()=>guest.Room.Frame.State.Tick==start+1);
                    Check.That(ack()==start+1 && guest.Room.Frame.State.Holders.ContainsKey(1),
                        "Expected the first grip before relaunch");
                };
                guest.Key(Keys.LButton,true);
                guest.Advance(C2Room.Tick);
                if (firstSlide) C1Case.Press(guest,Keys.RButton);
                guest.Advance(C2Room.Tick);
                guest.Key(Keys.LButton,false);
                if (miss) guest.Look(990,0);
                guest.Advance(C2Room.Tick);
                if (phase==-1) firstView();
                guest.Key(Keys.LButton,true);
                if (phase==0) firstView();     // physical press, not yet sampled
                guest.Advance(C2Room.Tick);
                if (phase==1) firstView();
                // Include a click shorter than a sample and a held right button.
                guest.Key(Keys.RButton,true);
                if (phase!=2) guest.Key(Keys.RButton,false);
                guest.Advance(C2Room.Tick);
                if (phase==2) firstView();
                guest.Advance(C2Room.Tick);
                guest.Key(Keys.RButton,false);
                room.Host.Advance(TimeSpan.FromMilliseconds(100));
                if (phase==-2) room.Host.Advance(C2Room.Tick);  // all replies in one pump
                room.Wait(()=>guest.Room.Frame.State.Tick==start+6);
                var launches=room.Sim.Effects.Tower.Feedback
                    .Where(e=>e.Kind==ToyCue.Launch && e.Sender==1).Select(e=>e.Tick).ToArray();
                Check.That(ack()==start+6 && !room.State.Holders.ContainsKey(1) &&
                    launches.Length==(firstSlide?1:0)+(miss?0:1) &&
                    launches.Any(t=>t>=start+4)==!miss,"Wrong authoritative launch sequence");
                int retries=0,help=0;
                for (int n=0;n<64;++n)
                {
                    if (n>0) room.Step();
                    if (guest.RetryGrip) ++retries;
                    if (guest.Hints.SlideHelp) ++help;
                    Check.That(!room.Host.RetryGrip && !room.Host.Hints.SlideHelp,"Wrong prompt recipient");
                }
                Console.WriteLine("recast seed=441 first={0} miss={1} phase={2} start={3} launches={4} retry={5}/64 help={6}",
                    firstSlide,miss,phase,start,string.Join("/",launches),retries,help);
                if (retries!=(miss?64:0) || (miss?(help==0 || guest.Hints.SlideHelp):help!=0)) ++errors;
                guest.Key(Keys.LButton,false);
                if (firstSlide && !miss && phase==2)
                {
                    while (!room.State.Finished) room.Step();
                    room.Wait(()=>guest.Page==GamePage.Results);
                    C1Case.Press(room.Host,Keys.Enter);
                    C1Case.Press(guest,Keys.Enter,Keys.Enter);
                    room.Wait(()=>room.Host.Room.ReadyToOpen);
                    Check.That(guest.Room.Frame==null && !guest.Hints.SlideHelp && !guest.RetryGrip,
                        "A launch left the lobby dirty");
                    room.Open();
                    guest.Key(Keys.LButton,true);
                    room.Step();
                    C1Case.Press(guest,Keys.RButton);
                    trip.Wait(5);
                    Check.That(!room.State.Holders.ContainsKey(1) && guest.RetryGrip && guest.Hints.SlideHelp,
                        "Previous round's launch masked this round's miss");
                    guest.Key(Keys.LButton,false);
                }
            }
            if (!RecoveryLaunch(assets)) ++errors;
            Check.That(errors==0,"Rapid relaunch or miss gave the wrong help in "+errors+" rooms");
        }

        private static bool RecoveryLaunch(OfficeAssets assets)
        {
            using (var room=new TowerParty(assets,2,441,"recovery-launch"))
            {
                var guest=room.Guest;
                room.Open();
                var trip=new W4bTrip(guest,room.Sim,room.Step);
                trip.Walk(11.13,13.13,-W4bTrip.East/2);
                trip.Wait(5+(5-trip.State.Tick%5)%5);
                guest.Look(990,0);
                guest.Key(Keys.LButton,true);
                room.Step();
                C1Case.Press(guest,Keys.RButton);
                trip.Wait(4);
                room.Wait(()=>guest.Room.Frame.State.Tick==room.State.Tick);
                Check.That(guest.RetryGrip && guest.Hints.SlideHelp,"Expected empty first press and slide");
                guest.Key(Keys.LButton,false);
                guest.Look(-990,0);
                guest.Advance(C2Room.Tick);
                guest.Key(Keys.LButton,true);
                guest.Advance(C2Room.Tick);
                C1Case.Press(guest,Keys.RButton);
                guest.Advance(TimeSpan.FromMilliseconds(60));
                room.Host.Advance(TimeSpan.FromMilliseconds(100));
                room.Wait(()=>guest.Room.Frame.State.Tick==room.State.Tick);
                Check.That(room.Sim.Effects.Tower.Feedback.Any(e=>e.Kind==ToyCue.Launch && e.Sender==1),
                    "Fast recovery never launched");
                Console.WriteLine("Recovered launch retry={0} help={1}",guest.RetryGrip,guest.Hints.SlideHelp);
                return !guest.RetryGrip && !guest.Hints.SlideHelp;
            }
        }

        private static void DelayedFirstGrip(OfficeAssets assets)
        {
            var acknowledgements=typeof(OffDuty.Net.RoomFrame).GetField("Acknowledged",
                BindingFlags.Instance|BindingFlags.NonPublic);
            int errors=0;
            // The first grip can reach the guest just before they press again,
            // after the physical down, or after one or both new 20 ms samples.
            foreach (bool launch in new[]{false,true})
            foreach (bool turn in new[]{true,false})
            for (int phase=-1;phase<=2;++phase)
            using (var room=new TowerParty(assets,2,441,"late-"+launch+"-"+turn+"-"+phase))
            {
                var guest=room.Guest;
                room.Open();
                var trip=new W4bTrip(guest,room.Sim,room.Step);
                trip.Walk(11.13,13.13,-W4bTrip.East/2);
                trip.Wait(5+(7-trip.State.Tick%5)%5);  // first grip on a published step
                int start=room.State.Tick;
                Func<int> ack=()=>((int[])acknowledgements.GetValue(guest.Room.Frame))[1];
                guest.Key(Keys.LButton,true);
                guest.Advance(C2Room.Tick);
                if (launch) C1Case.Press(guest,Keys.RButton);
                guest.Advance(C2Room.Tick);
                guest.Key(Keys.LButton,false);
                if (turn) guest.Look(990,0);
                guest.Advance(C2Room.Tick);
                if (phase>=0) guest.Key(Keys.LButton,true);
                if (phase>0) guest.Advance(TimeSpan.FromMilliseconds(20*phase));
                room.Host.Advance(C2Room.Tick);
                room.Wait(()=>guest.Room.Frame.State.Tick==start+1);
                Check.That(ack()==start+1 && guest.Room.Frame.State.Holders.ContainsKey(1),
                    "Expected the earlier successful grip");
                if (phase<0) guest.Key(Keys.LButton,true);
                if (phase<2) guest.Advance(TimeSpan.FromMilliseconds(20*(2-Math.Max(phase,0))));
                room.Host.Advance(TimeSpan.FromMilliseconds(80));
                Check.That(room.State.Tick==start+5 && room.State.Holders.ContainsKey(1)==!turn &&
                    room.Sim.Effects.Tower.Feedback.Any(e=>e.Kind==ToyCue.Launch && e.Sender==1)==launch,
                    "Unexpected launch or second grip");
                int seen=0,retries=0;
                for (int n=0;n<64;++n)
                {
                    if (n>0) room.Step();
                    int now=room.State.Tick;
                    if (now%5==0 || now%5==3) room.Wait(()=>guest.Room.Frame.State.Tick>=now);
                    if (ack()<start+4)
                    {
                        Check.That(!guest.RetryGrip,"Unconfirmed second press already shows retry");
                        continue;
                    }
                    ++seen;
                    if (guest.RetryGrip) ++retries;
                    Check.That(guest.Room.Frame.State.Holders.ContainsKey(1)==!turn &&
                        !guest.Hints.SlideHelp && !room.Host.RetryGrip,"Unexpected owner or slide prompt");
                }
                Console.WriteLine("late seed=441 launch={0} turn={1} phase={2} first={3} second={4} retry={5}/{6}",
                    launch,turn,phase,start+1,start+4,retries,seen);
                bool wrong=seen<60 || retries!=(turn?seen:0);
                if (!turn && launch)
                {
                    // This time we saw the grip. A subsequent launch frees
                    // the hand but must not turn that success into a miss.
                    C1Case.Press(guest,Keys.RButton);
                    trip.Wait(8);
                    Check.That(!room.State.Holders.ContainsKey(1) && !guest.RetryGrip &&
                        room.Sim.Effects.Tower.Feedback.Any(e=>e.Kind==ToyCue.Launch && e.Tick>start+64),
                        "A later launch forgot the confirmed grip");
                }
                if (turn && !launch)
                {
                    guest.Look(-990,0);
                    trip.Wait(5);
                    wrong|=!guest.RetryGrip || room.State.Holders.ContainsKey(1);
                    guest.Key(Keys.LButton,false);
                    trip.Wait(5);
                    guest.Key(Keys.LButton,true);
                    trip.Wait(5);
                    Check.That(room.State.Holders.ContainsKey(1) && !guest.RetryGrip,
                        "Fresh retry did not take ownership");
                }
                if (wrong) ++errors;
                guest.Key(Keys.LButton,false);
            }
            Check.That(errors==0,"A delayed first grip changed the next attempt in "+errors+" rooms");
        }

        // Two separate grip attempts in one 100 ms host update. The first
        // launches correctly. The second misses and needs its own feedback.
        private static void RetryAfterLaunch(OfficeAssets assets, bool tap, bool split, bool turn)
        {
            using (var room = new TowerParty(assets, 2, 441, "retry-"+tap+"-"+split+"-"+turn, tap))
            {
                var guest = room.Guest;
                room.Open();
                var trip = new W4bTrip(guest, room.Sim, room.Step);
                trip.Walk(11.13, 13.13, -W4bTrip.East/2);
                trip.Wait(5+(5-trip.State.Tick%5)%5);  // the next 3rd step publishes a snapshot
                guest.Key(Keys.LButton, true);
                guest.Advance(C2Room.Tick);
                C1Case.Press(guest, Keys.RButton);
                guest.Advance(C2Room.Tick);
                guest.Key(Keys.LButton, false);
                if (turn) guest.Look(990, 0);
                guest.Advance(C2Room.Tick);
                guest.Key(Keys.LButton, true);
                int second = room.State.Tick + 4;
                if (split)
                {
                    // This down edge has happened but has no sequence number yet.
                    room.Host.Advance(TimeSpan.FromMilliseconds(60));
                    room.Wait(() => guest.Room.Frame.State.Tick >= second-1);
                }
                guest.Advance(TimeSpan.FromMilliseconds(40));
                room.Host.Advance(TimeSpan.FromMilliseconds(split ? 40 : 100));
                foreach (int wait in new[]{ 5,60 })
                {
                    trip.Wait(wait);
                    var frame = guest.Room.Frame;
                    bool held = frame.State.Holders.ContainsKey(1);
                    Console.WriteLine("seed=441 tap={0} step={1} split={2} second={3} held={4} retry={5}",
                        tap,frame.State.Tick,split,second,held,guest.RetryGrip);
                    Check.That(frame.State.Tick > second && held == !turn && !guest.Hints.SlideHelp &&
                        room.State.Holders.ContainsKey(1) == held, "Expected a new independent attempt");
                    Check.That(guest.RetryGrip == (turn && !tap), "First launch suppressed retry for the second grip");
                    if (wait==5) Check.That(room.Sim.Effects.Tower.Feedback.Any(e =>
                        e.Kind==ToyCue.Launch && e.Sender==1), "Guest never launched the chair");
                }
                guest.Key(Keys.LButton, false);
            }
        }
    }
}
