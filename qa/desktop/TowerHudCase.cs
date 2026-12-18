using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class TowerHudCase
    {
        private static int msaaSamples;

        public static void Run()
        {
            var assets=OfficeAssets.Load();
            using(var window=new OfficeWindow{ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,
                  ClientSize=new Size(1280,720)})
            using(var surface=new WglSurface(window))
            using(var canvas=new Canvas3D(assets))
            using(var screen=new GameScreen(canvas))
            {
                msaaSamples=surface.Samples;
                FrameCapture.CheckContext();
                TurnOnMap(window,screen,assets);
                HandleBeyondOldOffice(window,screen);
                CheckRide(window,screen,assets,false);
                CheckRide(window,screen,assets,true);
                SlowRide(window,screen,assets,false);
                SlowRide(window,screen,assets,true);
                DoorAndMap(window,screen,assets);
                Sizes(window,screen,assets);
                Prompts(assets);
                SplitTeam(window,screen,assets);
                ToyFeedback(window,screen);
                StoryResult(window,screen,assets);
                RecordRepair(window,screen,assets);
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            // Confirm zero-tolerance exactness on arrival & door secrecy at 0x MSAA.
            using(var window=new OfficeWindow{ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,
                  ClientSize=new Size(1280,720)})
            using(var surface=new WglSurface(window,0))
            using(var canvas=new Canvas3D(assets))
            using(var screen=new GameScreen(canvas))
            {
                msaaSamples=surface.Samples;
                CheckRide(window,screen,assets,false);
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
        }

        private static int GoldPixels(Bitmap shot,int x,int y,int width,int height)
        {
            int count=0;
            for(int i=x;i<x+width;++i)
            for(int j=y;j<y+height;++j)
            {
                var c=shot.GetPixel(i,j);
                if(c.R>245 && Math.Abs(c.G-199)<10 && Math.Abs(c.B-73)<10) ++count;
            }
            return count;
        }

        private static bool TurnFrame(OfficeWindow window,GameScreen screen,GameFlow game,string label,int side)
        {
            Check.That(game.MapOpen && game.Playing,"Expected a live map");
            using(var shot=Draw(window,screen,game,"turn-"+label))
            {
                int w=shot.Width,h=shot.Height;
                // Look outside the two panels. The map legend and rider pins also use gold.
                int left=GoldPixels(shot,0,h/2,w/20,h/5);
                int right=GoldPixels(shot,w-w/20,h/2,w/20,h/5);
                int brake=GoldPixels(shot,w/4,h*7/8,w/2,h/10);
                Console.WriteLine("Map {0} gold left={1} right={2} brake={3}",label,left,right,brake);
                if(side==0) return Math.Max(left,Math.Max(right,brake))<25;
                return (side<0?left:right)>(h<720?150:300) && (side<0?right:left)<25 && brake>90;
            }
        }

        private static void TurnOnMap(OfficeWindow window,GameScreen screen,OfficeAssets assets)
        {
            using(var room=new TowerParty(assets,2,19,"D10-map-drive"))
            {
                room.Open();
                var driver=room.Host;
                var guest=room.Guest;
                var friend=new W4bTrip(guest,room.Sim,room.Step);
                TowerKeysCase.Blue(friend);
                C1Case.Press(guest,Keys.F);
                friend.Wait(40);
                guest.Key(Keys.Tab,true);
                driver.Settings.Muted=true;
                driver.Settings.Subtitles=false;
                driver.Mixer.Apply(driver.Settings);
                var trip=new W4bTrip(driver,room.Sim,room.Step);
                trip.Board(0);
                trip.Rail();
                driver.Key(Keys.Tab,true);
                driver.Key(Keys.W,true);
                trip.Wait(17);
                driver.Key(Keys.D,true);
                trip.Wait(6);
                Check.That(room.State.Holders[0]=="cart" && room.State.Seats.Contains(room.Sim.Passenger(0).Id) &&
                    room.Sim.Effects.SlipSide==-1 && room.Sim.Effects.RemainingTicks>0,
                    "The loaded cart must be turning during an incident with Tab held");
                room.Wait(()=>guest.Room.View.Effects.SlipSide==-1);
                Check.That(guest.Room.View.People[1].Floor!=guest.Room.View.Cart.Floor,"Guest is still beside the cart");
                bool visible=true;
                foreach(var size in new[]{new Size(1280,720),new Size(1720,720),new Size(1920,1080),
                    new Size(1152,864),new Size(960,540),new Size(720,405)})
                {
                    window.ClientSize=size;
                    visible&=TurnFrame(window,screen,driver,"map-"+size.Width,-1);
                }
                bool remote=TurnFrame(window,screen,guest,"other-floor",0);
                driver.Key(Keys.Tab,false);
                using(var closed=Draw(window,screen,driver,"closed"))
                    Check.That(!driver.MapOpen && GoldPixels(closed,32,203,21,80)>150,
                        "Releasing Tab hid the normal side warning");
                driver.Key(Keys.Tab,true);
                driver.Key(Keys.D,false);
                driver.Key(Keys.A,true);
                trip.Wait(2);
                Check.That(room.Sim.Effects.SlipSide==1,"Expected the opposite turn");
                visible&=TurnFrame(window,screen,driver,"reopened",1);
                driver.Key(Keys.A,false);
                trip.Wait(2);
                Check.That(room.Sim.Effects.SlipSide==0,"Expected a straight path");
                bool cleared=TurnFrame(window,screen,driver,"straight",0);
                double speed=room.Sim.Cart.Speed;
                driver.Key(Keys.Space,true);
                trip.Wait(6);
                Check.That(driver.MapOpen && room.Sim.Cart.Speed<speed,"The brake did not slow the cart on the map");
                Check.That(visible,"No visible brake caption or side stripes on the muted driver's map");
                Check.That(remote && cleared,"A warning leaked across floors or remained while straight");
            }
            window.ClientSize=new Size(1280,720);
        }

        private static void Stamp(W4bTrip trip,int total)
        {
            trip.Walk(12,3.35,0);
            trip.Wait(75);
            trip.Game.Key(Keys.LButton,false);
            Check.That(trip.State.Delivered.Count==total,"Missed a green stamp on floor "+total);
        }

        private static void NextStop(W4bTrip trip)
        {
            TowerKeysCase.Blue(trip);
            C1Case.Press(trip.Game,Keys.F);
            trip.Wait(35);
            trip.Walk(16.8,5,Math.PI);
            trip.Walk(12,5,0);
        }

        private static void SecondAndThird(W4bTrip trip)
        {
            NextStop(trip);
            trip.Walk(12,15,0);
            trip.Walk(-1.6,15,-W4bTrip.East);
            trip.Hold(trip.Sim.Passenger(1).Id);
            trip.Walk(12,15,-W4bTrip.East);
            Stamp(trip,2);
            NextStop(trip);
            trip.Walk(12,8.25,0);
            trip.Walk(25.5,8.25,W4bTrip.East);
            trip.Hold(trip.Sim.Passenger(2).Id);
            trip.Walk(12,8.25,W4bTrip.East);
            Stamp(trip,3);
        }

        private static Bitmap FinishSolo(OfficeWindow window,GameScreen screen,GameFlow game,string label)
        {
            var trip=TowerKeysCase.Start(game);
            trip.Collect(0);
            Stamp(trip,1);
            SecondAndThird(trip);
            game.Key(Keys.E,true);
            trip.Wait(50);
            game.Key(Keys.E,false);
            Check.That(game.Page==GamePage.Results && game.Summary.Passed,"Expected a solo clock-out");
            return Draw(window,screen,game,label);
        }

        private static void RecordRepair(OfficeWindow window,GameScreen screen,OfficeAssets assets)
        {
            string path=Path.GetFullPath("D10-repair");
            using(var fresh=TowerKeysCase.Make(assets,10815,path))
            using(var saved=FinishSolo(window,screen,fresh,"first-result"))
            {
                Check.That(!fresh.SaveFailed && fresh.Best.HighScore==300,"New profile failed");
                string score=Directory.GetFiles(path,"best-*.txt").Single();
                string ticket=Directory.GetFiles(path,"last-*.txt").Single();
                string a=File.ReadAllText(score),b=File.ReadAllText(ticket);
                File.WriteAllBytes(score,new byte[]{255,254,175});
                File.WriteAllText(ticket,b+"!");
                using(var fixedGame=TowerKeysCase.Make(assets,10815,path))
                using(var repaired=FinishSolo(window,screen,fixedGame,"repaired"))
                {
                    int changed=0;
                    for(int i=322;i<951;i++)
                    for(int j=506;j<530;j++) if(saved.GetPixel(i,j)!=repaired.GetPixel(i,j)) ++changed;
                    Check.That(!fixedGame.SaveFailed && File.ReadAllText(score)==a && File.ReadAllText(ticket)==b,
                        "Damaged scores or tickets were not rebuilt");
                    Console.WriteLine("Rebuilt-file notice changed pixels "+changed);
                    Check.That(changed>200,"Damaged files silently replaced with a first-run message");
                }
                var beforeLock=Directory.GetFiles(path).OrderBy(n=>n,StringComparer.Ordinal).ToArray();
                using(File.Open(ticket,FileMode.Open,FileAccess.Read,FileShare.None))
                using(File.Open(score,FileMode.Open,FileAccess.Read,FileShare.None))
                using(var blocked=TowerKeysCase.Make(assets,10815,path))
                using(var locked=FinishSolo(window,screen,blocked,"locked"))
                    Check.That(blocked.SaveFailed && blocked.TicketFailed && blocked.ScoreFailed,
                        "A locked folder was described as a new record");
                var afterLock=Directory.GetFiles(path).OrderBy(n=>n,StringComparer.Ordinal).ToArray();
                Check.That(File.ReadAllText(ticket)==b && File.ReadAllText(score)==a &&
                    Directory.GetFiles(path,"*.tmp").Length==0 &&
                    afterLock.SequenceEqual(beforeLock) &&
                    new PlayerProfile(path).Album.Mask==fresh.AlbumMask,"A locked result left damage or pending writes");
            }
        }

        // A 16/38/12/03 room. Keep one teammate on 16 while the host
        // visits every department, then cancel from the moving blue cabin.
        private static void SplitTeam(OfficeWindow window,GameScreen screen,OfficeAssets assets)
        {
            const string path="D10-team";
            using(var host=TowerKeysCase.Make(assets,15631,path))
            using(var guest=TowerKeysCase.Make(assets,771,"D10-observer"))
            {
                Check.That(host.Host(IPAddress.Loopback,0) && guest.Join(IPAddress.Loopback,host.Room.Port),
                    "Could not open split team");
                C1Case.Wait(host,guest,()=>guest.Page==GamePage.Room && host.Room.Count==2);
                C1Case.Press(guest,Keys.Enter);
                C1Case.Wait(host,guest,()=>host.Room.ReadyToOpen);
                C1Case.Press(host,Keys.Enter);
                C1Case.Wait(host,guest,()=>guest.Playing);
                var sim=host.Session.Simulation;
                var trip=new W4bTrip(host,sim,()=>C1Case.RunSteps(host,guest,1));
                var friend=new W4bTrip(guest,sim,()=>C1Case.RunSteps(host,guest,1));
                trip.Collect(0);
                Stamp(trip,1);
                using(Draw(window,screen,host,"cleared")){}
                SecondAndThird(trip);
                NextStop(trip);
                trip.Walk(9,5,-W4bTrip.East);
                trip.Walk(9,2,0);
                trip.Walk(6.6,2,-W4bTrip.East);
                trip.Hold(sim.Passenger(3).Id);
                trip.Walk(9,2,-W4bTrip.East);
                trip.Walk(9,5,0);
                trip.Walk(12,5,0);
                Stamp(trip,4);
                TowerKeysCase.Blue(friend);
                Check.That(sim.Effects.Tower.VisitedMask==15 && friend.Me.Floor==0 && trip.Me.Floor==3 &&
                    trip.State.Passed && trip.Me.Focus.AtPanel,"Did not reach the fourth clock-out panel");
                using(Draw(window,screen,host,"ready")){}
                guest.Key(Keys.Tab,true);
                using(Draw(window,screen,guest,"all-stops")){}
                guest.Key(Keys.Tab,false);
                host.Key(Keys.E,true);
                trip.Wait(50);
                host.Key(Keys.E,false);
                C1Case.Wait(host,guest,()=>guest.Room.CanCancel);
                guest.Key(Keys.Tab,true);
                using(Draw(window,screen,guest,"vote-on-map")){}
                guest.Key(Keys.Tab,false);
                C1Case.Press(guest,Keys.F);
                trip.Wait(16);
                Check.That(friend.Me.RideTicks>0 && guest.Room.CanCancel,"Guest not riding during vote");
                using(Draw(window,screen,guest,"vote-in-cabin")){}
                C1Case.Press(guest,Keys.Q);
                trip.Wait(4);
                Check.That(trip.State.CooldownRemaining>0,"A passenger could not veto from another floor");
                trip.Wait(trip.State.CooldownRemaining+2);
                host.Key(Keys.E,true);
                trip.Wait(205);
                C1Case.Wait(host,guest,()=>guest.Page==GamePage.Results);
                using(Draw(window,screen,host,"result")){}
                using(Draw(window,screen,guest,"guest-result")){}
                var profile=new PlayerProfile(Path.GetFullPath(path));
                Check.That(trip.State.Reason==RoundEnd.ClockOut && host.Best!=null && host.Best.HighScore==400 &&
                    profile.History.ReadTrip()==host.Session.Shift.Ticket,
                    "Wrong host, score or team receipt");
                var personal=new PlayerProfile(Path.GetFullPath("D10-observer"));
                Check.That(guest.AlbumMask==sim.Effects.Showdown.Kit(1).Album &&
                    personal.Album.Mask==guest.AlbumMask && personal.History.ReadTrip()==null &&
                    personal.History.Read(host.Session.Shift)==null &&
                    (!Directory.Exists("D10-observer") ||
                     Directory.GetFiles("D10-observer").All(file=>Path.GetFileName(file)=="staff-album-v1.txt")),
                    "Guest must keep only their own collection, never the host score or trip");
                Console.WriteLine("Four stops, in-cabin Q, host clock-out {0} pts after {1} steps",
                    trip.State.Points,trip.State.Tick);
                C1Case.Press(host,Keys.Enter);
                C1Case.Press(guest,Keys.Enter);
                Check.That(host.Session.Shift==null && host.Room.Frame==null && guest.Room.Frame==null &&
                    guest.Hints.Prompt=="" && host.Hints.Prompt=="","Old draw in lobby");
            }
        }

        private static void StoryResult(OfficeWindow window,GameScreen screen,OfficeAssets assets)
        {
            using(var game=TowerKeysCase.Make(assets,131,"D10-story"))
            {
                var trip=TowerKeysCase.Start(game);
                trip.Collect(0);
                trip.Walk(12,19.1,0);
                trip.Wait(45);
                trip.Wait((305-trip.State.Tick%180)%180);
                var fan=trip.Sim.Layout.For(0).Toys[1];
                Check.That(fan.Kind==ToyKind.Fan && fan.Contains(trip.Sim.Passenger(0).Position),
                    "Missed the 03F fan");
                C1Case.Press(game,Keys.RButton);
                trip.Wait(5);
                using(Draw(window,screen,game,"fan")){}
                game.Key(Keys.LButton,false);
                trip.Wait(220);
                Check.That(trip.State.Delivered.Count==1 && trip.State.Story.Contains("顺风"),
                    "Wind-assisted delivery not confirmed");
                string earned=trip.State.Story;
                trip.Wait(9000-trip.State.Tick);
                Check.That(game.Summary.Story==earned && game.Best==null && !game.SaveFailed,
                    "Result lost an earned highlight or promoted a timeout");
                using(Draw(window,screen,game,"fan-result")){}
                Console.WriteLine("Earned wind story, timeout points="+game.Summary.Points);
            }
        }

        private static void ToyFeedback(OfficeWindow window,GameScreen screen)
        {
            var trip=new TowerTrip();
            trip.LineUp();
            trip.Slide();
            for(int step=0;step<99 && !trip.Sim.Effects.Tower.Feedback.Any(e=>e.Kind==ToyCue.Relay);step++)
                trip.Wait(1);
            var frame=new RoomFrame(trip.Sim);
            var hints=new PlayHints();
            var settings=new PlaySettings{Muted=true};
            hints.Present(frame.State,frame.People[0],frame.Cart,frame.Effects,settings);
            Check.That(hints.Caption.Contains("接力"),"No relay in the simulated scene");
            screen.DrawRound(1280,720,frame.State,frame.Effects,frame.Cart,frame.People,frame.Riders,0,settings,hints);
            int bright=0;
            using(var shot=FrameCapture.Read(window,"D10-relay.png"))
            {
                int yCenter=frame.Effects.RemainingTicks>0?144:61;
                for(int y=yCenter-11;y<yCenter+11;y++)
                for(int x=555;x<725;x++)
                {
                    var c=shot.GetPixel(x,y);
                    if(c.G>232 && c.B>175) ++bright;
                }
            }
            Console.WriteLine("Silent relay caption bright pixels "+bright);
            Check.That(bright>200,"A relay happened but no on-screen feedback was drawn");
        }

        private static void Prompts(OfficeAssets assets)
        {
            using(var game=TowerKeysCase.Make(assets,131))
            {
                var trip=TowerKeysCase.Start(game);
                game.Settings.Subtitles=false;
                game.Settings.Muted=true;
                C1Case.Press(game,Keys.RButton);
                trip.Wait(1);
                Check.That(game.Hints.Prompt.Contains("左键") && game.Hints.Prompt.Contains("先"),
                    "Empty right click did not explain how to pick someone up");
                Check.That(game.Hints.Prompt.Contains("攻击") && trip.Sim.Effects.Showdown.Kit(0).FiredAt>0,
                    "Free right click did not shoot");
                C1Case.Press(game,Keys.F);
                trip.Wait(2);
                Check.That(game.Hints.Prompt.Contains("蓝"),"F outside the gate did not explain why");
                trip.Wait(50);
                trip.Collect(0);
                trip.Walk(12,5,0);
                trip.Walk(16.8,5,W4bTrip.East);
                trip.Walk(16.8,2,0);
                C1Case.Press(game,Keys.F);
                trip.Wait(1);
                Check.That(trip.Me.RideTicks==0 && trip.State.Holders.ContainsKey(0) &&
                    game.Hints.Prompt.Contains("松"),"Carrying must explain why F is blocked");
            }
        }

        private static void Sizes(OfficeWindow window,GameScreen screen,OfficeAssets assets)
        {
            int covered=0,missing=0;
            using(var game=TowerKeysCase.Make(assets,131))
            {
                TowerKeysCase.Start(game);
                foreach(var size in new[]{new Size(720,405),new Size(960,540),new Size(1152,864),
                    new Size(1280,720),new Size(1920,1080),new Size(1720,720)})
                {
                    window.ClientSize=size;
                    string key=size.Width+"-"+size.Height;
                    using(var play=Draw(window,screen,game,"play-"+key))
                    {
                        game.Key(Keys.Tab,true);
                        using(var map=Draw(window,screen,game,"tab-"+key))
                        {
                            int gold=0,blue=0,green=0,center=0;
                            for(int i=-12;i<=12;++i)
                            for(int j=-12;j<=12;++j)
                            {
                                int x=size.Width/2+i,y=size.Height/2+j;
                                if(!SamePixel(play.GetPixel(x,y),map.GetPixel(x,y))) ++center;
                            }
                            for(int y=size.Height*36/100;y<size.Height*66/100;y+=2)
                            for(int x=0;x<size.Width/5;x+=2)
                            {
                                var a=play.GetPixel(x,y);
                                var b=play.GetPixel(size.Width-1-x,y);
                                if(a.R>238 && a.G>=183 && a.G<213 && a.B<90) ++gold;
                                if(b.R>110 && b.R<135 && b.G>214 && b.B>243) ++blue;
                                if(b.R>101 && b.R<131 && b.G>240 && b.B<211 && b.B>179) ++green;
                            }
                            Console.WriteLine("{0}: reticle changes {1}, marker colors {2}/{3}/{4}",key,center,gold,green,blue);
                            if(center>0) ++covered;
                            if(Math.Min(gold,Math.Min(blue,green))<5) ++missing;
                        }
                        game.Key(Keys.Tab,false);
                    }
                }
            }
            Console.WriteLine("coveredReticles={0}, missingGuides={1}",covered,missing);
            Check.That(covered==0 && missing==0,"A direction hint is missing or the map covered the reticle");
            window.ClientSize=new Size(1280,720);
        }

        private static void CheckRide(OfficeWindow window,GameScreen screen,OfficeAssets assets,bool quiet)
        {
            string prefix=quiet?"still-":"ride-";
            using(var game=TowerKeysCase.Make(assets,1025))
            {
                game.Settings.ReducedMotion=quiet;
                var trip=TowerKeysCase.Start(game);
                TowerKeysCase.Blue(trip);
                game.Key(Keys.Tab,true);
                C1Case.Press(game,Keys.F);
                trip.Wait(24);
                Check.That(trip.Me.Floor==0 && trip.Sim.Effects.Tower.Number(1)==0,"Revealed floor too early");
                using(var closed=Draw(window,screen,game,prefix+"24"))
                {
                    trip.Wait(1);
                    Check.That(trip.Me.Floor==1,"Missed arrival");
                    using(var swap=Draw(window,screen,game,prefix+"25"))
                    {
                        int edgeChanges=0;
                        for(int y=0;y<720;y+=3)
                        for(int x=0;x<1280;x+=5)
                            if(Math.Abs(x-640)>316 && !SamePixel(closed.GetPixel(x,y),swap.GetPixel(x,y))) ++edgeChanges;
                        Console.WriteLine(prefix+"swap changed side pixels="+edgeChanges);
                        Check.That(edgeChanges==0 && Changes(closed,swap)>20,"Lift not covered or no destination sign");
                        trip.Wait(10);
                        using(var arrival=Draw(window,screen,game,prefix+"35"))
                        {
                            game.Key(Keys.Tab,false);
                            using(var released=Draw(window,screen,game,null))
                                Check.That(Matches(arrival,released) && Changes(arrival,swap)>10000,
                                    "Old Tab state or closed shutters on arrival");
                        }
                    }
                }
            }
        }

        // The window can draw five ticks at once. A frame immediately before
        // discovery can therefore be followed directly by ride number 29.
        private static void SlowRide(OfficeWindow window,GameScreen screen,OfficeAssets assets,bool quiet)
        {
            string prefix=quiet?"still-slow-":"ride-slow-";
            using(var game=TowerKeysCase.Make(assets,1025))
            using(var reference=TowerKeysCase.Make(assets,1025))
            {
                game.Settings.ReducedMotion=reference.Settings.ReducedMotion=quiet;
                var trip=TowerKeysCase.Start(game);
                var other=TowerKeysCase.Start(reference);
                TowerKeysCase.Blue(trip);
                TowerKeysCase.Blue(other);
                C1Case.Press(game,Keys.F);
                C1Case.Press(reference,Keys.F);
                other.Wait(25);
                game.Advance(TimeSpan.FromMilliseconds(80));
                for(int i=0;i<4;i++) game.Advance(TimeSpan.FromMilliseconds(100));
                Check.That(trip.Me.RideTicks==11 && trip.Me.Floor==0 && trip.Sim.Effects.Tower.Number(1)==0,
                    "Slow entrance revealed a destination before the swap");
                using(var closed=Draw(window,screen,game,prefix+"24"))
                using(var sign=Draw(window,screen,reference,null))
                {
                    game.Advance(TimeSpan.FromMilliseconds(100));
                    Check.That(trip.Me.RideTicks==6 && trip.Me.Floor==1,"Missed step 29");
                    using(var first=Draw(window,screen,game,prefix+"29"))
                    {
                        int sides=0,label=0;
                        for(int y=110;y<720;y+=3)
                        for(int x=0;x<1280;x+=3)
                        {
                            var pixel=first.GetPixel(x,y);
                            if(Math.Abs(x-640)>316 && !SamePixel(closed.GetPixel(x,y),pixel)) ++sides;
                            if(Math.Abs(x-640)<262 && y>=268 && y<=425 && !SamePixel(sign.GetPixel(x,y),pixel)) ++label;
                        }
                        Console.WriteLine(prefix+"24 to 29 changed sides={0}, arrival sign mismatch={1}",sides,label);
                        Check.That(sides==0 && label==0 && Changes(first,closed)>20,
                            "A five-tick frame showed the destination before a closed-door arrival sign");
                        game.Advance(TimeSpan.FromMilliseconds(100));
                        game.Advance(TimeSpan.FromMilliseconds(20));
                        using(var arrival=Draw(window,screen,game,prefix+"35"))
                            Check.That(trip.Me.RideTicks==0 && trip.Me.Floor==1 && Changes(first,arrival)>10000,
                                "Delayed presentation extended the lift ride");
                    }
                }
            }
        }

        // Two coworkers back the cart into the southern aisle of the actual 03F.
        // Classic visibility would reject this legal position because y > 16.
        private static void HandleBeyondOldOffice(OfficeWindow window,GameScreen screen)
        {
            var trip=new TowerTrip(2);
            trip.Walk(13.8,14.96,1);
            trip.Face(0,1);
            var grab=trip.Input(1);
            grab.GrabPressed=grab.GrabHeld=true;
            trip.Sim.Tick(new[]{grab});
            for(int i=0;i<140;i++)
            {
                var step=trip.Input(1);
                if(i<96) step.Forward=-1;
                else step.Brake=true;
                trip.Sim.Tick(new[]{step});
            }
            trip.Walk(13.8,19.5);
            trip.Face(0);
            var frame=new RoomFrame(trip.Sim);
            var p=frame.People[0];
            var cart=frame.Cart;
            var map=frame.Effects.Tower.Map(0);
            Console.WriteLine("03F occupied rail viewer={0}, driver={1}, handle={2}",
                p.Position,frame.People[1].Position,cart.Handle);
            Check.That(trip.State.Holders[1]=="cart" && cart.Handle.Y>16 &&
                p.Position.DistanceTo(cart.Handle)<2.4 && map.Visible(p.Position,cart.Handle),
                "Fixture did not reach an occupied, accessible rail");
            var hints=new PlayHints(false);
            var settings=new PlaySettings();
            hints.Present(frame.State,p,cart,frame.Effects,settings);
            screen.DrawRound(1280,720,frame.State,frame.Effects,cart,frame.People,frame.Riders,0,settings,hints);
            int ink=0;
            using(var shot=FrameCapture.Read(window,"D10-cart.png"))
            {
                for(int y=617;y<652;y++)
                for(int x=540;x<740;x++)
                {
                    var c=shot.GetPixel(x,y);
                    if(c.R<60 && c.G<100 && c.B<120) ++ink;
                }
            }
            Console.WriteLine("Occupied rail prompt ink "+ink);
            Check.That(ink>3500,"Missing the teammate rail prompt in the southern aisle");
            int visible=RailText(window,screen,frame,cart,"cart-open");
            cart.Floor=1;
            int remote=RailText(window,screen,frame,cart,"cart-remote");
            cart.Floor=0;
            cart.Riding=true;
            int riding=RailText(window,screen,frame,cart,"cart-riding");
            // Move the two value copies either side of the solid blue lift wall.
            // Keep the eye aimed at a handle still within hand range.
            cart.Riding=false;
            cart.Position=new PlanPoint(16.2,1.6);
            p.Position=new PlanPoint(14.45,cart.Handle.Y);
            p.Yaw=Math.PI/2;
            frame.People[0]=p;
            Check.That(p.Position.DistanceTo(cart.Handle)<2.4 && !map.Visible(p.Position,cart.Handle),
                "The blue wall must occlude the viewer's hand");
            int walled=RailText(window,screen,frame,cart,"cart-occluded");
            Console.WriteLine("Grip label pixels visible/other floor/riding/occluded={0}/{1}/{2}/{3}",
                visible,remote,riding,walled);
            Check.That(visible>140 && Math.Max(walled,Math.Max(riding,remote))<40,
                "Nearby driver prompt ignored a wall, ride or floor");
        }

        private static int RailText(OfficeWindow window,GameScreen screen,RoomFrame frame,CartBody cart,string name)
        {
            var hints=new PlayHints(false);
            var settings=new PlaySettings();
            hints.Present(frame.State,frame.People[0],cart,frame.Effects,settings);
            screen.DrawRound(1280,720,frame.State,frame.Effects,cart,frame.People,frame.Riders,0,settings,hints);
            int letters=0;
            using(var shot=FrameCapture.Read(window,"D10-"+name+".png"))
                for(int y=621;y<649;y++)
                for(int x=520;x<760;x++)
                {
                    var c=shot.GetPixel(x,y);
                    if(c.R>=247 && c.G>=234 && c.G<=244 && c.B>=202 && c.B<=212) ++letters;
                }
            return letters;
        }

        private static Bitmap Draw(OfficeWindow window,GameScreen screen,GameFlow game,string name)
        {
            screen.Draw(window.ClientSize.Width,window.ClientSize.Height,game);
            return FrameCapture.Read(window,name==null?null:"D10-"+name+".png");
        }

        private static bool SamePixel(Color a,Color b)
        {
            if(a==b) return true;
            return msaaSamples>0 && Math.Abs(a.R-b.R)<=1 && Math.Abs(a.G-b.G)<=1 && Math.Abs(a.B-b.B)<=1;
        }

        // Hardware MSAA resolve can differ by +-1 LSB on sparse blended pixels across
        // identical draws. At 0x MSAA every sampled pixel must match exactly.
        private static bool Matches(Bitmap a,Bitmap b)
        {
            int exact=0, beyondOne=0, total=0;
            for(int y=0;y<a.Height;y+=6)
            for(int x=0;x<a.Width;x+=6)
            {
                ++total;
                var p=a.GetPixel(x,y);
                var q=b.GetPixel(x,y);
                if(p==q) continue;
                ++exact;
                if(Math.Abs(p.R-q.R)>1 || Math.Abs(p.G-q.G)>1 || Math.Abs(p.B-q.B)>1) ++beyondOne;
            }
            return exact==0 || (msaaSamples>0 && beyondOne==0 && exact<=total/200);
        }

        private static int Changes(Bitmap a,Bitmap b)
        {
            int n=0;
            for(int y=0;y<a.Height;y+=6)
            for(int x=0;x<a.Width;x+=6) if(a.GetPixel(x,y)!=b.GetPixel(x,y)) ++n;
            return n;
        }

        private static byte[] FrameBytes(Bitmap image)
        {
            var bounds=new Rectangle(0,0,image.Width,image.Height);
            var data=image.LockBits(bounds,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try
            {
                var bytes=new byte[image.Width*4*image.Height];
                for(int y=0;y<image.Height;y++)
                    Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),bytes,y*image.Width*4,image.Width*4);
                return bytes;
            }
            finally { image.UnlockBits(data); }
        }

        private static bool SameImage(Bitmap one,Bitmap two,string label)
        {
            var a=FrameBytes(one);
            var b=FrameBytes(two);
            if(a.Length!=b.Length) return false;
            int changed=0, peak=0, aboveOne=0;
            for(int i=0;i<a.Length;i+=4)
            {
                if(a[i]==b[i] && a[i+1]==b[i+1] && a[i+2]==b[i+2]) continue;
                ++changed;
                int delta=Math.Max(Math.Abs(a[i]-b[i]),Math.Max(Math.Abs(a[i+1]-b[i+1]),Math.Abs(a[i+2]-b[i+2])));
                if(delta>peak) peak=delta;
                if(delta>1) ++aboveOne;
            }
            if(changed>0)
                Console.WriteLine("  {0} MSAA {1}: changed={2}/{3}, maxDelta={4}, aboveOne={5}",
                    label,msaaSamples,changed,one.Width*one.Height,peak,aboveOne);
            return changed==0 || (msaaSamples>0 && changed<=one.Width*one.Height/1000 && peak<=2 && aboveOne<=2);
        }

        private static void DoorAndMap(OfficeWindow window,GameScreen screen,OfficeAssets assets)
        {
            using(var a=TowerKeysCase.Make(assets,131))
            using(var b=TowerKeysCase.Make(assets,4425))
            {
                foreach(var game in new[]{a,b}) game.Advance(TimeSpan.FromMilliseconds(1080));
                var x=new short[4800];
                var y=new short[4800];
                a.Mixer.Mix(x);
                b.Mixer.Mix(y);
                using(var one=Draw(window,screen,a,"door"))
                using(var two=Draw(window,screen,b,null))
                    Check.That(SameImage(one,two,"door-secrecy") && x.Any(s=>s!=0) && x.SequenceEqual(y),
                        "Draw was audible or visible through the door");
                using(var old=W4InputCase.Make(assets))
                {
                    old.Advance(TimeSpan.FromMilliseconds(1080));
                    using(var classic=Draw(window,screen,old,null))
                    using(var tower=Draw(window,screen,a,null))
                    {
                        int difference=0;
                        for(int j=237;j<300;j++)
                        for(int i=1120;i<1208;i++)
                            if(classic.GetPixel(i,j)!=tower.GetPixel(i,j)) ++difference;
                        Check.That(difference>650,"Door still advertises 16F before drawing");
                    }
                }
                Check.That(a.Session.Shift==null && b.Session.Shift==null,"Premature draw");
                var trip=TowerKeysCase.Start(a);
                TowerKeysCase.Start(b);
                Check.That(a.Session.Shift.Ticket!=b.Session.Shift.Ticket,"Expected different trips");
                using(var play=Draw(window,screen,a,"start"))
                {
                    a.Key(Keys.Tab,true);
                    using(var map=Draw(window,screen,a,"map"))
                        Check.That(Changes(play,map)>4000,"Holding Tab did not draw the tour");
                    a.Key(Keys.Tab,false);
                    using(var clear=Draw(window,screen,a,null))
                        Check.That(Matches(play,clear),"Map did not close on key up");
                }
                var book=trip.Sim.Effects.Tower;
                int before=0,known=0;
                for(int i=0;i<4;i++)
                {
                    if(ShiftHud.StopName(null,i)!="?") ++before;
                    if(ShiftHud.StopName(book,i)!="?") ++known;
                }
                Console.WriteLine("shownBeforeOpening={0}, routeNamesAfterFirstOpen={1}",before,known);
                Check.That(before==0 && known==1 && ShiftHud.StopName(book,0).Contains(Loc.FloorName(3)),"Wrong itinerary");
                trip.Collect(0);
                using(Draw(window,screen,a,"carry")){}
                Check.That(a.Hints.Prompt.Contains("右键"),"Holding a colleague must teach the slide");
                window.ClientSize=new Size(720,405);
                C1Case.Press(a,Keys.Escape);
                using(Draw(window,screen,a,"pause-small")){}
                C1Case.Press(a,Keys.Down,Keys.Enter);
                using(Draw(window,screen,a,"settings-small")){}
                window.ClientSize=new Size(1280,720);
            }
        }
    }
}
