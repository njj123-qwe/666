using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W4bFoleyCase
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
            Clock(assets);
            var walk = Corridor(assets, 1, 960, 80);
            var split = Corridor(assets, 1, 480, 80);
            var grouped = Corridor(assets, 5, 960, 80);
            var soft = Corridor(assets, 1, 960, 40);
            Require(walk.SequenceEqual(split), "Splitting 20 ms blocks changed walk sounds");
            Require(W4bPcm.Hits(walk) == W4bPcm.Hits(grouped) &&
                Math.Abs(W4bPcm.Rms(walk) - W4bPcm.Rms(grouped)) < W4bPcm.Rms(walk) * .10,
                "Display pacing changed the stride count or intensity");
            Require(Math.Abs(W4bPcm.Rms(soft) * 2 - W4bPcm.Rms(walk)) < 2, "Walking ignores volume");
            Caster(assets);
            Return(assets);
            Check.That(failures == 0, "Foley failures " + failures);
        }

        private static void Clock(OfficeAssets assets)
        {
            using (var a = W4InputCase.Make(assets))
            using (var b = new GameFlow(new Deck(assets.Roster,8731),new PlayerProfile(null),new GameMixer(assets)))
            using (var practice = W4InputCase.Make(assets,null,Roster.LoadOrPractice("")))
            {
                var hall = W4bPcm.Take(a,200);
                var other = W4bPcm.Take(b,200,1,480);
                var fallback = W4bPcm.Take(practice,200);
                int hits = W4bPcm.Hits(hall, 12);
                W4bPcm.Save("door",hall,W4bPcm.Take(a,10));
                Console.WriteLine("Door 4s: ticks {0}, RMS {1:F2}, peak {2}",hits,W4bPcm.Rms(hall),W4bPcm.Peak(hall));
                Check.That(a.Session.Shift == null && hall.SequenceEqual(other) && hall.SequenceEqual(fallback)
                    && W4bPcm.Rms(hall,0,24000) == 0, "Startup or draw leaked through the closed door");
                Require(hits >= 2 && hits <= 4 && W4bPcm.Peak(hall) < 1800, "Need a sparse, quiet clock after startup");
                a.Focus(false);
                Require(W4bPcm.Peak(W4bPcm.Take(a,100)) == 0, "Clock in background");
                a.Focus(true);
                a.Settings.Muted = true;
                a.Mixer.Apply(a.Settings);
                Require(W4bPcm.Peak(W4bPcm.Take(a,100)) == 0, "Clock ignores mute");
            }
        }

        private static short[] Corridor(OfficeAssets assets, int group, int block, int volume)
        {
            using (var g = W4InputCase.Make(assets))
            {
                g.Settings.Volume = volume;
                g.Mixer.Apply(g.Settings);
                C1Case.Press(g,Keys.Enter);
                var sim = g.Session.Simulation;
                g.Look((int)Math.Round(-sim.Player(0).Yaw / .0025),0);
                var bell = W4bPcm.Take(g,110,group,block);
                var still = W4bPcm.Take(g,30,group,block);
                var start = sim.Player(0).Position;
                g.Key(Keys.W,true);
                var walk = W4bPcm.Take(g,125,group,block);
                double travelled = start.DistanceTo(sim.Player(0).Position);
                var end = W4bPcm.Take(g,55,group,block);
                var wall = W4bPcm.Take(g,60,group,block);
                g.Key(Keys.W,false);
                var idle = W4bPcm.Take(g,40,group,block);
                Console.WriteLine("Walk {0} ms / {1}, gain {2}%: {3:F2}m {4} hits, RMS {5:F2}, peak {6}, " +
                    "still/wall/idle {7}/{8}/{9}",20*group,block,volume,travelled,W4bPcm.Hits(walk),
                    W4bPcm.Rms(walk),W4bPcm.Peak(walk),W4bPcm.Peak(still),W4bPcm.Peak(wall),W4bPcm.Peak(idle));
                Check.Near(11.25,travelled,"Interrupted corridor");
                int hits = W4bPcm.Hits(walk);
                Require(hits >= 6 && hits <= 11 && W4bPcm.Rms(walk) > 85 &&
                    W4bPcm.Rms(walk) < W4bPcm.Rms(bell) * .5, "Steps missing or masking the bell");
                Require(W4bPcm.Peak(still) + W4bPcm.Peak(wall) + W4bPcm.Peak(idle) == 0, "Steps without travel");
                if (volume == 80 && group == 1 && block == 960)
                    W4bPcm.Save("walk",bell,still,walk,end,wall,idle);
                return walk;
            }
        }

        private static void Caster(OfficeAssets assets)
        {
            using (var game = W4InputCase.Make(assets))
            {
                C1Case.Press(game, Keys.Enter);
                var sim = game.Session.Simulation;
                var recording = new List<short>();
                var ride = new W4bTrip(game,sim,() => recording.AddRange(W4bPcm.Take(game,1)));
                ride.Wait(100);
                ride.Rail();
                ride.Wait(23);
                game.Key(Keys.A,true);
                ride.Wait(10);
                game.Key(Keys.A,false);
                int first = recording.Count;
                game.Key(Keys.W,true);
                ride.Wait(16);
                Check.That(sim.Cart.Speed > 2.4 && sim.Cart.Speed < 2.7,"Incorrect slow sample");
                ride.Wait(26);
                Check.That(sim.Cart.Speed >= 5.19,"Cannot attain top speed");
                int last = recording.Count;
                ride.Wait(2);
                game.Key(Keys.W,false);
                game.Key(Keys.Space,true);
                int brake = recording.Count;
                ride.Wait(60);
                Check.That(sim.Cart.Speed == 0,"Not parked");
                int parked = recording.Count;
                ride.Wait(40);
                var data = recording.ToArray();
                W4bPcm.Save("caster",data);
                double start = W4bPcm.Rms(data,first+3840,11520);
                double fast = W4bPcm.Rms(data,last-9600,9600);
                double stop = W4bPcm.Rms(data,brake,4800);
                double still = W4bPcm.Rms(data,parked);
                Console.WriteLine("Caster slow, fast, braking, parked RMS {0:F2}/{1:F2}/{2:F2}/{3:F2}", start,fast,stop,still);
                Require(start > 55 && fast > start * 1.25 && stop > fast * 1.5 && still == 0,
                    "Wheels should build with speed, yield to brake and stop");
            }
        }

        private static void Return(OfficeAssets assets)
        {
            using (var game = W4InputCase.Make(assets))
            {
                C1Case.Press(game,Keys.Enter);
                var sim = game.Session.Simulation;
                var audio = new List<short>();
                var ride = new W4bTrip(game,sim,() => audio.AddRange(W4bPcm.Take(game,1)));
                ride.Collect(0);
                ride.Walk(12,6,0);
                for (int i = 0; i < 250 && sim.Current.Returns.Count == 0; ++i) ride.Wait(1);
                Check.That(sim.Current.Returns["A"].Walking && ride.Me.Velocity.Length == 0, "No return while still");
                ride.Wait(12);
                int first = audio.Count;
                ride.Wait(56);
                Check.That(sim.Current.Returns["A"].Walking,"Return route too short");
                int last = audio.Count;
                ride.Wait(100);
                var data = audio.ToArray();
                var run = data.Skip(first).Take(last-first).ToArray();
                int hits = W4bPcm.Hits(run,30);
                W4bPcm.Save("return",data);
                Console.WriteLine("Nearby return 1.12s after recall: {0} hits, RMS {1:F2}, peak {2}",
                    hits,W4bPcm.Rms(run),W4bPcm.Peak(run));
                Require(hits >= 3 && hits <= 7 && W4bPcm.Rms(data,data.Length-19200) == 0, "Missing or stuck return steps");
            }
        }
    }
}
