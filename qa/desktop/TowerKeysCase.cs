using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class TowerKeysCase
    {
        internal static GameFlow Make(OfficeAssets assets, int seed, string folder=null)
        {
            return new GameFlow(Deck.ForTower(assets.Roster,seed),
                new PlayerProfile(folder==null?null:Path.GetFullPath(folder)),new GameMixer(assets),assets.Csv);
        }

        internal static W4bTrip Start(GameFlow game)
        {
            C1Case.Press(game,Keys.Enter);
            Check.That(game.Session.Simulation.Layout!=null,"The default player opened the single-floor office");
            return new W4bTrip(game,game.Session.Simulation,()=>game.Advance(C2Room.Tick));
        }

        internal static void Blue(W4bTrip trip)
        {
            trip.Walk(12,5,0);
            trip.Walk(16.8,5,W4bTrip.East);
            trip.Walk(16.8,2.1,0);
            Check.That(trip.Me.Focus.AtLift,"Did not enter the blue gate");
        }

        public static void Run()
        {
            var assets=OfficeAssets.Load();
            ShortPress(assets);
            WindowKeys(assets);
            BothModes(assets);
            HeldSlide(assets);
            RidingKeys(assets);
            GuestSlide(assets);
            Room(assets);
            Receipt(assets);
        }

        private static void Receipt(OfficeAssets assets)
        {
            string path=Path.GetFullPath("D10-results");
            var profile=new PlayerProfile(path);
            using(var game=Make(assets,77,path))
            {
                var trip=Start(game);
                var shift=game.Session.Shift;
                Check.That(profile.History.ReadTrip()==null,"Ticket saved before result");
                trip.Wait(8999);
                game.Key(Keys.Tab,true);
                game.Key(Keys.RButton,true);
                trip.Wait(1);
                Check.That(game.Page==GamePage.Results && !game.Summary.Passed && game.Best==null,
                    "Timeout counted as a record");
                Check.That(profile.History.ReadTrip()==shift.Ticket &&
                    Directory.GetFiles(path,"best-*.txt").Length==0 &&
                    Directory.GetFiles(path).Length==3 &&
                    File.Exists(Path.Combine(path,"career-v1.txt")) &&
                    new PlayerProfile(path).Album.Mask==game.AlbumMask && (game.AlbumMask&1)!=0 &&
                    profile.History.Read(shift)==null,
                    "A completed trip needs a ticket separate from scores");
                C1Case.Press(game,Keys.Enter);
                Check.That(game.Page==GamePage.Reopen && !game.MapOpen && game.Session.Shift==null &&
                    game.Hints.Prompt=="","Reopening leaked past controls");
                trip.Wait(15);
                Check.That(game.Playing && !game.MapOpen && game.Session.Shift.Ticket!=shift.Ticket &&
                    profile.History.ReadTrip()==shift.Ticket,"Next round affected the saved ticket before finishing");
                game.Key(Keys.Tab,false);
                game.Key(Keys.RButton,false);
                using(var classic=W4InputCase.Make(assets,path))
                {
                    C1Case.Press(classic,Keys.Enter);
                    W4InputCase.Wait(classic,9000);
                    Check.That(classic.Session.Simulation.Layout==null &&
                        profile.History.ReadTrip()==shift.Ticket,"Classic result overwrote a tower ticket");
                }
            }
            using(var broken=new GameFlow(Deck.ForTower(Roster.LoadOrPractice(""),10),profile,new GameMixer(assets),""))
            {
                Check.That(!broken.Host(IPAddress.Loopback,0) && !broken.Join(IPAddress.Loopback,1),
                    "Broken roster created a room");
                C1Case.Press(broken,Keys.Enter);
                Check.That(broken.Session.Shift.Practice && broken.Session.Simulation.Layout==null,
                    "Broken roster did not fall back to solo practice");
            }
            string blocked=Path.GetFullPath("D10-file-instead-of-folder");
            File.WriteAllText(blocked,"keep");
            using(var game=Make(assets,71,blocked))
            {
                Start(game).Wait(9000);
                Check.That(game.Page==GamePage.Results && game.SaveFailed && File.ReadAllText(blocked)=="keep",
                    "Unavailable save location left no recovery warning");
            }
        }

        private static void RidingKeys(OfficeAssets assets)
        {
            using(var game=Make(assets,1025))
            {
                var trip=Start(game);
                game.Key(Keys.Tab,true);
                Blue(trip);
                Check.That(game.MapOpen,"Tab did not follow the walking player");
                game.Key(Keys.W,true);
                C1Case.Press(game,Keys.F);
                trip.Wait(34);
                game.Look(80,0);
                for(int i=0;i<5;i++) C1Case.Press(game,Keys.F,Keys.RButton);
                trip.Wait(1);
                var arrival=trip.Me;
                trip.Wait(15);
                Check.That(!game.MapOpen && trip.Me.RideTicks==0 && trip.Me.Floor==1 &&
                    trip.Me.Position.DistanceTo(arrival.Position)<.001 && trip.Me.Yaw==arrival.Yaw,
                    "Old keys or look crossed the cabin threshold");
                game.Key(Keys.W,false);
                game.Key(Keys.W,true);
                trip.Wait(2);
                Check.That(trip.Me.Position.DistanceTo(arrival.Position)>.17,"Movement did not re-arm");
                game.Key(Keys.Tab,false);
                game.Key(Keys.Tab,true);
                Check.That(game.MapOpen,"Tab did not re-arm");
                C1Case.Press(game,Keys.Escape,Keys.Escape);
                Check.That(!game.MapOpen,"Pause left a stale map");
            }
        }

        private static void ShortPress(OfficeAssets assets)
        {
            using(var game=Make(assets,1025))
            {
                var trip=Start(game);
                Blue(trip);
                int start=trip.State.Tick;
                C1Case.Press(game,Keys.F);
                game.Advance(TimeSpan.FromMilliseconds(7));
                Check.That(trip.Me.RideTicks==0,"F ran before the fixed clock");
                game.Advance(TimeSpan.FromMilliseconds(93));
                for(int i=0;i<14;i++) game.Advance(TimeSpan.FromMilliseconds(100));
                Console.WriteLine("shortPressTrips={0}, elapsed steps={1}",trip.Me.Floor,trip.State.Tick-start);
                Check.That(trip.Me.Floor==1 && trip.Me.RideTicks==0 && trip.State.Tick-start==75,
                    "Lost a short F click or replayed it across fixed steps");
            }
        }

        // Send only to this private, hidden game window. Do not activate it or acquire the cursor.
        [DllImport("user32",CharSet=CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr window,int code,IntPtr key,IntPtr flags);

        private static void Key(OfficeWindow window,int message,Keys key,bool repeated=false)
        {
            var input=Message.Create(window.Handle,message,(IntPtr)key,(IntPtr)(repeated?0x40000001:1));
            bool consumed=window.PreProcessMessage(ref input);
            Check.That(message==0x105?!consumed:consumed,"Window failed to handle "+key+" "+message);
        }

        private static void WindowKeys(OfficeAssets assets)
        {
            using(var window=new OfficeWindow{ShowInTaskbar=false})
            {
                window.Attach(assets,new PlayerProfile(Path.GetFullPath("D10-window")));
                var game=window.Game;
                var trip=Start(game);
                Blue(trip);
                Key(window,0x100,Keys.Tab);
                Key(window,0x100,Keys.F);
                for(int i=0;i<16;i++)
                {
                    Key(window,0x100,Keys.F,true);
                    game.Advance(TimeSpan.FromMilliseconds(100));
                }
                Check.That(trip.Me.Floor==1 && trip.Me.RideTicks==0,"Window F auto-repeat");
                Key(window,0x105,Keys.F);
                Key(window,0x101,Keys.Tab);
                Key(window,0x100,Keys.F);
                Key(window,0x101,Keys.F);
                trip.Wait(35);
                Check.That(trip.Me.Floor==2,"F was stuck after system key up");
                C1Case.Press(game,Keys.Escape,Keys.End,Keys.Enter);
                trip=Start(game);
                trip.Collect(0);
                game.Key(Keys.LButton,false);
                Check.That(!window.Visible && !window.ContainsFocus,"Unexpected activated window");
                SendMessage(window.Handle,0x204,(IntPtr)2,IntPtr.Zero);
                SendMessage(window.Handle,0x205,IntPtr.Zero,IntPtr.Zero);
                game.Advance(TimeSpan.FromMilliseconds(100));
                Check.That(trip.Sim.Passenger(0).Rolling && !window.Capture,"WM_RBUTTON click lost or mouse captured");
            }
            FrameCapture.CheckReleased();
        }

        private static void BothModes(OfficeAssets assets)
        {
            int stale=0;
            foreach(bool tap in new[]{false,true})
            using(var game=Make(assets,482))
            {
                game.Settings.TapMode=tap;
                var trip=Start(game);
                game.Key(Keys.RButton,true);
                trip.Collect(0);
                game.Key(Keys.RButton,true);
                trip.Wait(3);
                if(trip.Sim.Passenger(0).Rolling) ++stale;
                game.Key(Keys.RButton,false);
                trip.Wait(1);
                if(tap) C1Case.Press(game,Keys.LButton);
                else game.Key(Keys.LButton,false);
                int launch=trip.State.Tick+1;
                C1Case.Press(game,Keys.RButton);
                game.Advance(TimeSpan.FromMilliseconds(100));
                Check.That(trip.Sim.Passenger(0).SlideTick==launch && trip.State.Holders.Count==0,
                    "Same-step slide and left release failed in "+(tap?"tap":"hold")+" mode");
                C1Case.Press(game,Keys.Escape,Keys.End,Keys.Enter);
                trip=Start(game);
                trip.Collect(0);
                C1Case.Press(game,Keys.RButton);
                game.Focus(false);
                game.Focus(true);
                C1Case.Press(game,Keys.Down,Keys.Enter,Keys.Down,Keys.Down,Keys.Right,Keys.Escape,Keys.Escape);
                trip.Wait(3);
                if(trip.Sim.Passenger(0).Rolling) ++stale;
                Check.That(game.Playing && game.Settings.TapMode!=tap,"Could not change controls while paused");
            }
            Console.WriteLine("staleSlides="+stale);
            Check.That(stale==0,"Replayed old right click after grip, focus or control change");
        }

        private static void HeldSlide(OfficeAssets assets)
        {
            using(var game=Make(assets,482))
            {
                var trip=Start(game);
                trip.Collect(0);
                C1Case.Press(game,Keys.RButton);
                trip.Wait(2);
                Check.That(trip.Sim.Passenger(0).Rolling && !game.RetryGrip,
                    "A successful slide while holding left click asked the player to try grabbing again");
                game.Key(Keys.LButton,false);
                trip.Wait(45);
                game.Key(Keys.LButton,true);
                trip.Wait(1);
                Check.That(game.RetryGrip && !trip.State.Holders.ContainsKey(0),"Missed-grab hint never re-armed");
            }
        }

        private static void OpenPair(GameFlow host,GameFlow guest)
        {
            Check.That(host.Host(IPAddress.Loopback,0) && guest.Join(IPAddress.Loopback,host.Room.Port),
                "Could not create or join the four-floor room");
            C1Case.Wait(host,guest,()=>guest.Page==GamePage.Room && host.Room.Count==2);
            C1Case.Press(guest,Keys.Enter);
            C1Case.Wait(host,guest,()=>host.Room.ReadyToOpen);
            C1Case.Press(host,Keys.Enter);
            C1Case.Wait(host,guest,()=>guest.Playing);
        }

        private static void GuestSlide(OfficeAssets assets)
        {
            using(var host=Make(assets,441))
            using(var guest=Make(assets,73))
            {
                OpenPair(host,guest);
                var batch=TimeSpan.FromMilliseconds(100);
                C1Case.Press(guest,Keys.RButton);
                C1Case.Press(host,Keys.RButton);
                guest.Advance(batch);
                host.Advance(batch);
                for(int i=0;i<6;i++)
                {
                    guest.Advance(C2Room.Tick);
                    host.Advance(C2Room.Tick);
                }
                C1Case.Wait(host,guest,()=>guest.Room.Frame.State.Tick>=10);
                Console.WriteLine("Empty slide over five ticks at {0} host={1}, guest={2}",
                    guest.Room.Frame.State.Tick,host.Hints.SlideHelp,guest.Hints.SlideHelp);
                Check.That(host.Hints.SlideHelp && guest.Hints.SlideHelp && guest.Hints.Prompt.Contains("左键"),
                    "A guest lost empty-slide help in a five-tick input batch");
                var both=guest.Room.Frame.Effects.Showdown;
                Check.That(both.Kit(0).FiredAt>0 && both.Kit(1).FiredAt>0 && guest.Hints.Prompt.Contains("攻击"),
                    "A free hand must shoot and explain the two uses on the first click");
                C1Case.RunSteps(host,guest,62);
                Check.That(!guest.Hints.SlideHelp,"A guest replayed empty-slide help on later snapshots");

                foreach(bool blur in new[]{false,true})
                {
                    C1Case.Press(guest,Keys.RButton);
                    guest.Advance(batch);
                    if(blur) { guest.Focus(false); guest.Focus(true); }
                    else C1Case.Press(guest,Keys.Escape);
                    C1Case.Press(guest,Keys.Escape);
                    host.Advance(batch);
                    C1Case.RunSteps(host,guest,10);
                    Check.That(guest.Playing && !guest.Hints.SlideHelp,
                        "A pending guest slide hint survived "+(blur?"focus loss":"pause"));
                }
                // Send the grip and the slide before the next host draw. The
                // guest may see only the final, empty hand and rolling chair.
                var trip=new W4bTrip(guest,host.Session.Simulation,()=>C1Case.RunSteps(host,guest,1));
                trip.Walk(11.13,13.13,-W4bTrip.East/2);
                trip.Wait(5);
                guest.Key(Keys.LButton,true);
                guest.Advance(C2Room.Tick);
                C1Case.Press(guest,Keys.RButton);
                guest.Advance(TimeSpan.FromMilliseconds(80));
                host.Advance(batch);
                guest.Advance(TimeSpan.Zero);
                trip.Wait(5);
                Check.That(trip.Sim.Passenger(0).Rolling,"Guest never launched the chair");
                Console.WriteLine("Confirmed guest launch with no intervening draw, slide help={0}, retry={1}, prompt={2}",
                    guest.Hints.SlideHelp,guest.RetryGrip,guest.Hints.Prompt);
                Check.That(!guest.Hints.SlideHelp && !guest.RetryGrip && !guest.Hints.Prompt.Contains("靠近同事后"),
                    "A confirmed guest slide was described as an empty click");
                guest.Key(Keys.LButton,false);
            }
        }

        private static void Room(OfficeAssets assets)
        {
            using(var host=Make(assets,441))
            using(var guest=Make(assets,73))
            {
                OpenPair(host,guest);
                Check.That(host.Room.Frame.Effects.Tower!=null && guest.Room.Frame.Effects.Tower.VisitedMask==1,
                    "Guest missing tower directory");
                var trip=new W4bTrip(guest,host.Session.Simulation,()=>C1Case.RunSteps(host,guest,1));
                Blue(trip);
                C1Case.Press(guest,Keys.F,Keys.RButton);
                trip.Wait(40);
                C1Case.Wait(host,guest,()=>guest.Room.Frame.People[1].Floor==1 && guest.Room.Frame.People[1].RideTicks==0);
                Check.That(trip.Me.Floor==1 && trip.Sim.Player(0).Floor==0 &&
                    guest.Room.Frame.People[1].Floor==1 && !guest.Hints.SlideHelp,
                    "Guest F changed the wrong floor or kept a stale slide hint");
                C1Case.Press(guest,Keys.F);
                trip.Wait(50);
                C1Case.Wait(host,guest,()=>guest.Room.Frame.People[1].Floor==2 && guest.Room.Frame.People[1].RideTicks==0);
                Check.That(trip.Me.Floor==2 && trip.Sim.Player(0).Floor==0,"Guest F changed the wrong floor");
            }
        }
    }
}
