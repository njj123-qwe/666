using System;
using System.Collections.Generic;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class W4bRoomAudioCase
    {
        private static int failures;
        private static void Require(bool good, string description)
        {
            if (good) return;
            ++failures;
            Console.WriteLine("FAIL " + description);
        }

        public static void Run()
        {
            failures = 0;
            var assets = OfficeAssets.Load();
            for (int i = 0; i < 2; ++i)
            {
                OwnFeet(assets,i);
                OwnCart(assets,i);
            }
            HiddenCall(assets);
            Check.That(failures == 0, "Room sound failures " + failures);
        }

        private static void OwnFeet(OfficeAssets assets, int slot)
        {
            using (var room = new C2Room(assets,2))
            {
                var walker = room.Players[slot];
                var observer = room.Players[1-slot];
                var mine = new short[960];
                var other = new short[960];
                var samples = new List<short>();
                int leaked = 0;
                room.Aim(slot,new PlanPoint(room.Sim.Player(slot).Position.X,0));
                for (int t = 0; t < 335; ++t)
                {
                    if (t == 125) walker.Key(Keys.W,true);
                    if (t == 225) walker.Key(Keys.W,false);
                    room.Step();
                    // Five extra display polls do not imply five extra strides.
                    for (int i = 0; i < 5; ++i) room.Guest.Advance(TimeSpan.Zero);
                    walker.Mixer.Mix(mine);
                    observer.Mixer.Mix(other);
                    if (t >= 100) leaked = Math.Max(leaked,W4bPcm.Peak(other));
                    if (t >= 100 && (t < 125 || t >= 245)) leaked = Math.Max(leaked,W4bPcm.Peak(mine));
                    if (t >= 125 && t < 245) samples.AddRange(mine);
                }
                int hits = W4bPcm.Hits(samples.ToArray());
                Console.WriteLine("P{0} walks: {1} hits, observer/idle peak {2}",slot + 1,hits,leaked);
                Require(hits >= 5 && hits <= 8 && leaked == 0,"Missing, remote or repeated footsteps");
                walker.Key(Keys.W,true);
                room.Step(10);
                walker.Focus(false);
                room.Step(5);
                walker.Mixer.Mix(mine);
                Require(W4bPcm.Peak(mine)==0,"Lost focus did not flush walking");
                walker.Focus(true);
                C1Case.Press(walker,Keys.Escape);
                room.Step(8);
                walker.Mixer.Mix(mine);
                Require(W4bPcm.Peak(mine)==0,"Resume replayed walking");
            }
        }

        private static void OwnCart(OfficeAssets assets, int slot)
        {
            using (var room = new C2Room(assets,2))
            {
                var driver = room.Players[slot];
                var observer = room.Players[1-slot];
                var mine = new short[960];
                var other = new short[960];
                var samples = new List<short>();
                int leaked = 0, still = 0, fast = 0, audible = 0;
                bool measuring = false;
                var ride = new W4bTrip(driver,room.Sim,() => {
                    room.Step();
                    driver.Mixer.Mix(mine);
                    observer.Mixer.Mix(other);
                    samples.AddRange(mine);
                    if (!measuring) return;
                    leaked = Math.Max(leaked,W4bPcm.Peak(other));
                    if (room.Sim.Cart.Speed >= 4 && !driver.Brake)
                    {
                        ++fast;
                        if (W4bPcm.Rms(mine) > 90) ++audible;
                    }
                    if (room.Sim.Cart.Speed == 0 && !driver.Brake) still = Math.Max(still,W4bPcm.Peak(mine));
                });
                ride.Wait(100);
                ride.Rail();
                ride.Wait(15);
                measuring = true;
                ride.Drive();
                ride.Park();
                ride.Wait(21);
                driver.Key(Keys.Space,false);
                ride.Wait(10);
                driver.Key(Keys.R,true);
                ride.Wait(77);
                driver.Key(Keys.R,false);
                Check.That(room.Sim.Cart.RecoveryCooldown > 0, "Recovery not exercised");
                W4bPcm.Save("cart-p" + (slot+1),samples.ToArray());
                Console.WriteLine("P{0} cart: fast {1}/{2}, observer {3}, pivot/park/recovery peak {4}",
                    slot+1,audible,fast,leaked,still);
                Require(fast > 40 && audible >= fast - 4 && leaked == 0 && still == 0,
                    "Rolling should require local, confirmed wheel travel");
            }
        }

        private static void HiddenCall(OfficeAssets assets)
        {
            using (var room = new C2Room(assets,2))
            {
                var guest = room.Guest;
                guest.Focus(false);
                var ride = new W4bTrip(room.Host,room.Sim,() => room.Step());
                ride.Collect(0);
                room.Host.Key(Keys.W,true);
                for (int i = 0; i < 120 && room.State.Incident.Target == null; ++i) room.Step();
                room.Host.Key(Keys.W,false);
                room.Step(5);
                Check.That(guest.Room.Frame.Effects.Latest(Cue.Recall).Flags != Cue.None, "No hidden ring");
                guest.Focus(true);
                C1Case.Press(guest,Keys.Escape);
                room.Step(5);
                var data = new short[9600];
                guest.Mixer.Mix(data);
                Console.WriteLine("P2 missed call, resume peak " + W4bPcm.Peak(data));
                Require(W4bPcm.Peak(data) == 0,"Returning to the room replayed a missed phone call");
            }
        }
    }
}
