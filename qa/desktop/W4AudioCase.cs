using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W4AudioCase
    {
        private static int Peak(short[] samples) { return samples.Max(s => Math.Abs((int)s)); }

        private static W3Ride ToLift(OfficeAssets assets,int idle)
        {
            var ride=new W3Ride(assets.Roster.Create("W1","K",1),35);
            ride.Step(idle);
            ride.Load(0);ride.Drive();ride.BrakeAtLift();
            return ride;
        }

        private static void DeadlineStamp(OfficeAssets assets)
        {
            var probe=ToLift(assets,0);
            int arrival=probe.State.Tick+Round.DeliveryTicks-probe.State.Progress["A"];
            int resets=0;
            foreach(int stampAt in new[]{9000,8999})
            {
                var ride=ToLift(assets,stampAt-arrival);
                ride.Step(stampAt-1-ride.State.Tick);
                Check.That(ride.State.Progress["A"]==49,"Incorrect pre-stamp timing");
                var mixer=new GameMixer(assets);
                mixer.Open(ride.State.RoundId);
                mixer.Present(ride.State,ride.Sim.Effects,0,false);
                int epoch=mixer.Flush;
                var samples=new short[480];
                for(int tick=stampAt;tick<=9000;++tick)
                {
                    ride.Step();
                    if(tick==stampAt) Check.That(ride.State.Stamped.Contains("A"),"No expected stamp");
                    mixer.Present(ride.State,ride.Sim.Effects,0,false);
                    if(tick==8999) mixer.Mix(samples);
                }
                Check.That(ride.State.Finished && ride.State.Tick==9000,"Did not time out after stamp");
                int next=mixer.Fill(samples);
                using(var wave=new BinaryReader(File.OpenRead(assets.Sound("Delivered"))))
                {
                    // A stamp triggered one step earlier must continue at the next sample.
                    wave.BaseStream.Position=44+(9000-stampAt)*samples.Length*2;
                    double a=0,b=0,c=0;
                    foreach(var sample in samples)
                    {
                        double original=wave.ReadInt16();
                        a+=sample*original;b+=original*original;c+=(double)sample*sample;
                    }
                    double score=a/Math.Sqrt(b*c);
                    Console.WriteLine("Stamp tick {0} result peak {1}, match {2:F5}, flush {3} -> {4}",
                        stampAt,Peak(samples),score,epoch,next);
                    Check.That(score>.99,"Deadline stamp missing, restarted or mixed with warnings");
                }
                mixer.Present(ride.State,ride.Sim.Effects,0,false);
                Check.That(mixer.Flush==next,"Redrawing results re-flushed the stamp");
                if(next!=epoch) ++resets;
            }
            Check.That(resets==2,"A stamp at or just before timeout must still flush old device audio");
        }

        public static void Run()
        {
            var assets=OfficeAssets.Load();
            var game=W4InputCase.Make(assets);
            var samples=new short[9600];
            game.Mixer.Mix(samples);
            Check.That(Peak(samples)==0, "Shift sound at closed door");
            W4InputCase.Press(game, Keys.Enter);
            game.Mixer.Mix(samples);
            Check.That(Peak(samples)>200,"No opening bell");
            var sim=game.Session.Simulation;
            var repeated=new GameMixer(assets);
            repeated.Open(sim.Current.RoundId);
            repeated.Present(sim.Current,sim.Effects,0,false);
            var normal=(short[])samples.Clone();
            repeated.Mix(normal);
            Check.That(samples.SequenceEqual(normal),"Wrong sound on opening");
            repeated.Present(sim.Current,sim.Effects,0,false);
            game.Mixer.Mix(samples);
            repeated.Mix(normal);
            Check.That(samples.SequenceEqual(normal), "Repeated frame retriggered a bell");
            W4InputCase.Press(game, Keys.Escape);
            game.Mixer.Mix(samples);
            Check.That(Peak(samples)==0,"Paused alert still playing");
            var quiet=new GameMixer(assets);
            var settings=new PlaySettings {Muted=true};
            quiet.Apply(settings);
            quiet.Open(sim.Current.RoundId);
            quiet.Present(sim.Current,sim.Effects,0,false);
            settings.Muted=false;
            quiet.Apply(settings);
            quiet.Present(sim.Current,sim.Effects,0,false);
            quiet.Mix(samples);
            Check.That(Peak(samples)==0,"Unmute replayed a missed cue");
            settings.Volume=40;
            quiet.Apply(settings);
            quiet.Open(sim.Current.RoundId);
            quiet.Present(sim.Current,sim.Effects,0,false);
            quiet.Mix(samples);
            repeated.Open(sim.Current.RoundId);
            repeated.Present(sim.Current,sim.Effects,0,false);
            repeated.Mix(normal);
            Check.Near(Peak(normal)*.5,Peak(samples),"Volume gain",1.01);
            foreach(string key in new[]{"M1","T1","W2"})
            {
                var ride=new W3Ride(assets.Roster.Create(key,"K",1),19);
                ride.Approach(0); ride.Grab(0);
                while(ride.State.Incident.Target==null && ride.State.Tick<250) ride.Step(1,-1);
                var fx=ride.Sim.Effects;
                Check.That(fx.RemainingTicks>0,"Could not trigger "+key);
                repeated.Open(19);
                repeated.Present(ride.State,fx,0,false);
                repeated.Mix(samples);
                string name=key=="M1"?"Recall":key=="T1"?"Train":"Wax";
                // Correlation verifies the actual waveform selected by the real event edge.
                using(var wave=new BinaryReader(File.OpenRead(assets.Sound(name))))
                {
                    wave.BaseStream.Position=44;
                    double a=0,b=0,c=0;
                    foreach(short hit in samples)
                    {
                        double source=wave.ReadInt16();
                        a+=source*hit;b+=source*source;c+=(double)hit*hit;
                    }
                    double score=a/Math.Sqrt(b*c);
                    Console.WriteLine("Audio {0} correlation {1:F5} peak {2}",name,score,Peak(samples));
                    Check.That(score>.98,"Wrong clip for "+key);
                }
            }
            DeadlineStamp(assets);
        }
    }
}
