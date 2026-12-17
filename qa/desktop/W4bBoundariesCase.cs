using System;
using System.Linq;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class W4bBoundariesCase
    {
        private static void Quiet(GameFlow game, string why)
        {
            var data = new short[9600];
            game.Mixer.Mix(data);
            Check.That(W4bPcm.Peak(data) == 0,why);
        }

        private static void DriveWithoutWalking(OfficeAssets assets)
        {
            using (var game = W4InputCase.Make(assets))
            {
                short[] data = new short[480], large = new short[48000];
                game.Mixer.Mix(data);
                C1Case.Press(game,Keys.Enter);
                var sim = game.Session.Simulation;
                var ride = new W4bTrip(game,sim,() => game.Advance(C2Room.Tick));
                var rail = sim.Cart.Handle - sim.Player(0).Position;
                ride.Face(Math.Atan2(rail.X,-rail.Y));
                ride.Hold("cart");
                ride.Wait(80);
                game.Mixer.Mix(large);
                game.Mixer.Mix(large);
                game.Key(Keys.W,true);
                ride.Wait(15);
                Check.That(sim.Cart.Speed >= 2.3,"No rolling on first move");
                var probe = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread",Type.EmptyTypes);
                if (probe != null)
                {
                    var read = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>),probe);
                    long before = read();
                    game.Mixer.Mix(data);
                    game.Mixer.Mix(large);
                    long bytes = read() - before;
                    Console.WriteLine("First wheel callback + large block allocated {0} managed bytes",bytes);
                    Check.That(bytes == 0,"Allocation inside mixer");
                }
                else
                {
                    Console.WriteLine("Allocation counter unavailable on this CLR");
                    game.Mixer.Mix(data);
                    game.Mixer.Mix(large);
                }
                Check.That(W4bPcm.Peak(data)>90 && W4bPcm.Rms(large,12000)==0, "Stale drive or silent first move");
                ride.Wait(2);
                game.Mixer.Mix(data);
                Check.That(W4bPcm.Peak(data)>90,"Wheel did not restart");
                int flush = game.Mixer.Flush;
                game.Settings.Muted=true;
                game.Mixer.Apply(game.Settings);
                Quiet(game,"Wheel after mute");
                Check.That(game.Mixer.Flush > flush,"Mute did not flush pending blocks");
                ride.Wait(4);
                game.Settings.Muted=false;
                game.Mixer.Apply(game.Settings);
                Quiet(game,"Wheel replayed on unmute");
                ride.Wait(3);
                game.Mixer.Mix(data);
                Check.That(W4bPcm.Peak(data)>90,"Wheel did not resume with travel");
                C1Case.Press(game,Keys.Escape);
                Quiet(game,"Paused wheel");
                C1Case.Press(game,Keys.End,Keys.Enter);
                Check.That(game.Page == GamePage.Door,"Cannot leave");
                Quiet(game,"Office leaked on exit");
                C1Case.Press(game,Keys.Enter);
                using (var fresh = W4InputCase.Make(assets))
                {
                    C1Case.Press(fresh,Keys.Enter);
                    var restarted = W4bPcm.Take(game,125);
                    Check.That(restarted.SequenceEqual(W4bPcm.Take(fresh,125,1,480)),"Stale sound after opening");
                    Console.WriteLine("PASS stalled output, mute, unmute, pause, door and new round");
                }
            }
        }

        private static void WalkingTimeout(OfficeAssets assets)
        {
            using (var game = W4InputCase.Make(assets))
            {
                C1Case.Press(game,Keys.Enter);
                var sim = game.Session.Simulation;
                W4InputCase.Wait(game,8991);
                game.Mixer.Mix(new short[96000]);
                game.Key(Keys.W,true);
                var walk = W4bPcm.Take(game,8);
                Check.That(sim.Current.Tick == 8999 && W4bPcm.Rms(walk,walk.Length-960)>50,"Missing step at 8999");
                var last = W4bPcm.Take(game,1);
                Check.That(game.Page == GamePage.Results && W4bPcm.Peak(last)==0,"Step crossed the timeout");
                Quiet(game,"Footstep on receipt");
                C1Case.Press(game,Keys.Enter);
                Check.That(game.Page==GamePage.Reopen && W4bPcm.Peak(W4bPcm.Take(game,14))==0,"Replay during close");
                game.Advance(C2Room.Tick);
                Check.That(game.Playing && game.Session.Simulation.Current.Tick==0,"Not a clean rematch");
                Console.WriteLine("Step at 8999 RMS {0:F2}, timeout and rematch curtain silent",
                    W4bPcm.Rms(walk,walk.Length-960));
            }
        }

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            DriveWithoutWalking(assets);
            WalkingTimeout(assets);
        }
    }
}
