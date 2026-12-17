using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class TowerSoundCase
    {
        private static OfficeAssets assets;

        public static void Run()
        {
            assets=OfficeAssets.Load();
            bool isolated=PhoneStaysWithTheCaller();
            bool doors=HearOnlyYourOwnLift();
            MissedLandingHearsTheNextThrow();
            WeaponIsLocal();
            bool relay=MissedContactsStillHaveAnAttack();
            LaunchIsLocalAndNeverReplays();
            StereoPassage();
            ReturnBeyondTheOldOffice();
            StopsAtEveryBoundary();
            MeasureFollowThrough();
            Check.That(isolated,"Cross-floor call or late phone after resume");
            Check.That(doors,"Silent or repeated lift");
            Check.That(relay,"Skipped relay was silent");
        }

        private static void StopsAtEveryBoundary()
        {
            foreach(string end in new[]{"timeout","leave","restart","stop","mute","background","lost"})
            {
                var trip=new TowerTrip();
                trip.Ready(16.85);
                if(end=="timeout") trip.Wait(8998-trip.State.Tick);
                var mix=Start(trip);
                Listen(mix,trip,0);
                Take(mix,100);
                trip.Slide();
                Listen(mix,trip,0);
                Check.That(W4bPcm.Peak(Take(mix))>500,"Need an active voice before "+end);
                switch(end)
                {
                    case "timeout": trip.Wait(1); Listen(mix,trip,0); break;
                    case "leave":
                        // A host-left state exists only at the authority.
                        // The guest receives a closed connection, not a view.
                        trip.Sim.Tick(null,new[]{0});
                        mix.Listen(trip.State,trip.Sim.Effects,0,false,true,trip.Sim.Player(0),
                            trip.Sim.Cart,default(PassengerBody));
                        break;
                    case "restart": mix.Open(trip.State.RoundId+1); trip.Wait(1); Listen(mix,trip,0); break;
                    case "stop": mix.Stop(); Listen(mix,trip,0); break;
                    case "mute":
                        mix.Apply(new PlaySettings {Muted=true});
                        trip.Wait(3);
                        Listen(mix,trip,0);
                        mix.Apply(new PlaySettings {Muted=false});
                        Listen(mix,trip,0);
                        break;
                    case "background":
                        trip.Wait(1);
                        Listen(mix,trip,0,false);
                        Listen(mix,trip,0);
                        break;
                    case "lost": Take(mix,20); break;
                }
                var tail=new short[19200];
                mix.MixStereo(tail);
                Check.That(tail.All(v=>v==0),"Stale sound after "+end+", peak "+W4bPcm.Peak(tail));
                Console.WriteLine("After {0}: {1} zero samples",end,tail.Length);
            }
        }

        // Project the unmodified output onto each original instrument at
        // its true start sample. A simultaneous bell is not evidence that
        // the intended contact or handoff sound was actually mixed.
        private static double Contribution(short[] stereo,int tick,short[] instrument,string label)
        {
            double cross=0,power=0;
            for(int i=0;i<instrument.Length;i++)
            {
                int j=1920*tick+2*i;
                cross+=instrument[i]*(stereo[j]+stereo[j+1])*.5;
                power+=(double)instrument[i]*instrument[i];
            }
            double rms=cross/Math.Sqrt(power*instrument.Length);
            Console.WriteLine("  {0} t+{1}: projected RMS={2:F1}",label,tick,rms);
            return rms;
        }

        private static void MeasureFollowThrough()
        {
            var tones=new Dictionary<ToyCue,short[]> {
                {ToyCue.Launch,TowerSounds.Launch},{ToyCue.Belt,TowerSounds.Belt},
                {ToyCue.Fan,TowerSounds.Fan},{ToyCue.Sofa,TowerSounds.Sofa},
                {ToyCue.Catch,TowerSounds.Catch},{ToyCue.Relay,TowerSounds.Relay},
                {ToyCue.WindStamp,TowerSounds.WindStamp},{ToyCue.BounceStamp,TowerSounds.BounceStamp}
            };
            var heard=new HashSet<ToyCue>();
            foreach(string route in new[]{"relay","breeze","catch"})
            {
                Console.WriteLine("Live route "+route);
                bool hand=route=="catch";
                var trip=new TowerTrip(hand?2:1,3,route=="breeze"?ToyKind.Fan:ToyKind.Sofa);
                if(hand)
                {
                    trip.Ready();
                    trip.Walk(12,7,1);
                }
                else trip.LineUp(route=="relay");
                var mix=Start(trip);
                Listen(mix,trip,0);
                Take(mix,100);
                trip.Slide();
                int first=trip.State.Tick;
                var edges=new List<ToyFeedback>();
                int ticks=hand?57:216;
                var data=new short[ticks*1920];
                var block=new short[1920];
                for(int t=0;t<ticks;t++)
                {
                    if(hand && t==32) trip.Grab(1);
                    else if(t>0) trip.Wait(1);
                    Listen(mix,trip,0);
                    mix.MixStereo(block);
                    Array.Copy(block,0,data,t*1920,1920);
                    edges.AddRange(trip.Decode().Effects.Tower.Feedback.Where(e=>e.Tick==trip.State.Tick));
                }
                Save(route,data);
                foreach(var e in edges)
                    if(Contribution(data,e.Tick-first,tones[e.Kind],e.Kind.ToString())>100) heard.Add(e.Kind);
                Check.That(W4bPcm.Peak(data)<32200,"Hard clipping");
                Check.That(trip.State.Highlights.Any(h=>h.Contains("接力"))==(route=="relay"),
                    "Relay story disagrees with actual contacts");
            }
            foreach(var kind in tones.Keys) Check.That(heard.Contains(kind),"Inaudible cue "+kind);
        }

        private static void Save(string name,short[] data)
        {
            using(var file=new BinaryWriter(File.Create("D9-"+name+".wav")))
            {
                file.Write(0x46464952); file.Write(36+data.Length*2); file.Write(0x45564157);
                file.Write(0x20746d66); file.Write(16); file.Write((short)1); file.Write((short)2);
                file.Write(48000); file.Write(192000); file.Write((short)4); file.Write((short)16);
                file.Write(0x61746164); file.Write(data.Length*2);
                foreach(short s in data) file.Write(s);
            }
        }

        private static double Channel(short[] data,int index,int tick,int count)
        {
            double energy=0;
            for(int i=tick*1920+index;i<(tick+count)*1920;i+=2)
                energy+=(double)data[i]*data[i];
            return Math.Sqrt(energy/(960*count));
        }

        private static void StereoPassage()
        {
            // The moving canteen pickup only speeds up the listener who
            // touches it. Use the same belt and sofa without that speed buff.
            var trip=new TowerTrip(4,8);
            ClearReporter(trip);
            trip.Walk(12,7,1);
            trip.Walk(12,7,2);
            trip.Face(Math.PI*.5,1);
            trip.Face(-Math.PI*.5,2);
            trip.Ready(16.85);
            var first=Start(trip);
            var other=Start(trip);
            var mono=Start(trip);
            var split=Start(trip);
            var mute=Start(trip,true);
            foreach(var mix in new[]{first,other,mono,split,mute})
            {
                Listen(mix,trip,mix==other?2:1);
                Take(mix,100);
            }
            trip.Slide();
            var a=new short[1920];
            var b=new short[1920];
            var quiet=new short[1920];
            var partial=new short[480];
            var samples=new short[1920*120];
            Check.That(trip.Sim.Player(1).Position.DistanceTo(trip.Sim.Player(2).Position)<1e-8,
                "Stereo comparison needs matched listener positions");
            int errors=0;
            for(int tick=0;tick<120;tick++)
            {
                if(tick>0) trip.Wait(1);
                foreach(var mix in new[]{first,other,mono,split,mute}) Listen(mix,trip,mix==other?2:1);
                if(tick==0)
                {
                    try { first.MixStereo(new short[119]); throw new Exception("Unpaired channel accepted"); }
                    catch(ArgumentException) {}
                }
                first.MixStereo(a);
                other.MixStereo(b);
                mute.MixStereo(quiet);
                var middle=Take(mono);
                for(int i=0;i<960;i++)
                {
                    if(a[2*i]!=b[2*i+1] || a[2*i+1]!=b[2*i]) ++errors;
                    if((a[2*i]+a[2*i+1])/2!=middle[i]) ++errors;
                    if(quiet[2*i]!=0 || quiet[2*i+1]!=0) ++errors;
                }
                for(int k=0;k<4;k++)
                {
                    Listen(split,trip,1);
                    split.MixStereo(partial);
                    for(int i=0;i<480;i++) if(partial[i]!=a[k*480+i]) ++errors;
                }
                Array.Copy(a,0,samples,tick*a.Length,a.Length);
            }
            Save("pass",samples);
            double beforeL=Channel(samples,0,20,25),beforeR=Channel(samples,1,20,25);
            double afterL=Channel(samples,0,78,13),afterR=Channel(samples,1,78,13);
            Console.WriteLine("4 players. Pass RMS L/R={0:F1}/{1:F1} then {2:F1}/{3:F1}, stereo errors={4}, muted shorts={5}",
                beforeL,beforeR,afterL,afterR,errors,samples.Length);
            Check.That(errors==0,"Split, stereo, mono or silent PCM mismatch");
            Check.That(beforeR>beforeL*2 && afterL>afterR*2,"Chair did not pass from right to left");
            Check.That(Channel(samples,0,109,10)==0 && Channel(samples,1,109,10)==0,"Parked tyre still rolling");
        }

        private static void ReturnBeyondTheOldOffice()
        {
            var trip=new TowerTrip(3,12,ToyKind.Fan,"M");
            trip.Walk(12,18,1);
            trip.Walk(7,18,1);
            trip.Walk(7,23.4,1);
            trip.Walk(12,23.4,1);
            trip.ToBlue(2);
            trip.PressLift(2);
            trip.Wait(34);
            trip.Walk(16.8,5,2);
            trip.Walk(12,5,2);
            trip.Walk(12,18.5,2);
            trip.Ready(18.5);
            trip.Face(Math.PI);
            trip.Wait(trip.State.Incident.WarningRemaining);
            Check.That(trip.Rider.Position.Y>19.6 && trip.State.Returns.ContainsKey(trip.Rider.Id),"Missing runner");
            var map=trip.Sim.Layout.For(0);
            Check.That(!map.Visible(trip.Sim.Player(1).Position,trip.Rider.Position) &&
                trip.Sim.Player(1).Position.DistanceTo(trip.Rider.Position)<4,"No intervening platform");
            var ears=new[]{Start(trip),Start(trip),Start(trip)};
            // Compare against a simultaneous listener on each seat with
            // only the returning passenger omitted. Another floor may
            // be in combat, so its independent sound is not necessarily zero.
            var control=new[]{Start(trip),Start(trip),Start(trip)};
            int[] peaks=new int[3];
            for(int t=0;t<14;t++)
            {
                if(t>0) trip.Wait(1);
                for(int slot=0;slot<3;slot++)
                {
                    var mix=ears[slot];
                    mix.Listen(trip.State,trip.Sim.Effects,slot,false,true,trip.Sim.Player(slot),trip.Sim.Cart,trip.Rider);
                    var baseline=control[slot];
                    baseline.Listen(trip.State,trip.Sim.Effects,slot,false,true,trip.Sim.Player(slot),trip.Sim.Cart,default(PassengerBody));
                    if(t==0) {Take(mix,100);Take(baseline,100);}
                    var signal=Take(mix);
                    var other=Take(baseline);
                    for(int i=0;i<signal.Length;++i)
                        peaks[slot]=Math.Max(peaks[slot],Math.Abs(signal[i]-other[i]));
                }
            }
            Console.WriteLine("12F return beyond old bounds: visible={0}, blocked={1}, away={2}",peaks[0],peaks[1],peaks[2]);
            Check.That(peaks[0]>500 && peaks[1]==0 && peaks[2]==0,"Return outside original room has no local footsteps");
        }

        private static GameMixer Start(TowerTrip trip,bool muted=false)
        {
            var mix=new GameMixer(assets);
            mix.Open(trip.State.RoundId);
            mix.Apply(new PlaySettings {Muted=muted,Volume=100});
            return mix;
        }

        private static short[] Take(GameMixer mix,int ticks=1)
        {
            var data=new short[ticks*960];
            mix.Mix(data);
            return data;
        }

        private static void Listen(GameMixer mix,TowerTrip trip,int slot,bool focused=true)
        {
            var frame=trip.Decode();
            mix.Listen(frame.State,frame.Effects,slot,false,focused,frame.People[slot],frame.Cart,
                default(PassengerBody),frame.Riders);
        }

        private static bool PhoneStaysWithTheCaller()
        {
            var trip=new TowerTrip(3,hazard:"M");
            trip.ToBlue(1);
            trip.PressLift(1);
            trip.Wait(34);
            trip.Walk(12,12);
            trip.Grab();
            var here=Start(trip);
            var away=Start(trip);
            var off=Start(trip);
            Listen(here,trip,2);
            Listen(away,trip,1);
            Listen(off,trip,0);
            Take(here,100);
            Take(away,100);
            Take(off,100);
            trip.Slide();
            Check.That(trip.Sim.Effects.Pulse.Flags==Cue.Recall,"Need launch and phone on the same step");
            Listen(here,trip,2);
            Listen(away,trip,1);
            Listen(off,trip,0,false);
            var nearby=Take(here,15);
            var remote=Take(away,15);
            Listen(off,trip,0);
            var resumed=Take(off,15);
            Console.WriteLine("Phone+launch peak local={0} away={1} resumed={2}",
                W4bPcm.Peak(nearby),W4bPcm.Peak(remote),W4bPcm.Peak(resumed));
            return W4bPcm.Peak(nearby)>4000 && remote.All(v=>v==0) && resumed.All(v=>v==0);
        }

        // A rolling chair can now interrupt a boss's seal exactly on
        // landing. First clear the reporter by ordinary paper shots so
        // these pairs differ ONLY in their chair or elevator activity.
        private static void ClearReporter(TowerTrip trip)
        {
            var rival=trip.Sim.Effects.Showdown.Floor(0).Snitch;
            var delta=rival.Position-trip.Sim.Player(0).Position;
            trip.Face(Math.Atan2(delta.X,-delta.Y));
            for(int i=0;i<rival.Maximum;i++)
            {
                var shot=trip.Input();
                shot.SlidePressed=true;
                trip.Sim.Tick(new[]{shot});
                trip.Sim.Tick(new[]{trip.Input()}); // a confirmed release re-arms right click
                trip.Wait(17);
            }
            trip.Wait(20);
            trip.Face(0);
            Check.That(!trip.Sim.Effects.Showdown.Floor(0).Snitch.Alive &&
                !trip.Sim.Effects.Showdown.Floor(0).Boss.Alive,"Reporter not cleared");
        }

        private static void WeaponIsLocal()
        {
            var trip=new TowerTrip(3,8);
            ClearReporter(trip);
            trip.ToBlue(2);
            trip.PressLift(2);
            trip.Wait(34);
            var rack=trip.Sim.Layout.For(0).Annex.Armory;
            trip.Walk(rack.X,rack.Y);
            trip.Face(0);
            var weapon=trip.Sim.Effects.Showdown.Kit(0).Weapon;
            Check.That(weapon!=Weapon.Paper && trip.Sim.Player(2).Floor==1,"Weapon sound fixture");
            var listeners=new[]{Start(trip),Start(trip),Start(trip),Start(trip,true)};
            for(int i=0;i<listeners.Length;i++)
            {
                Listen(listeners[i],trip,i%3);
                Take(listeners[i],100);
            }
            var shot=trip.Input();
            shot.SlidePressed=true;
            trip.Sim.Tick(new[]{shot});
            Check.That(trip.Sim.Effects.Showdown.Kit(0).FiredAt==trip.State.Tick,"Weapon didn't fire");
            var values=new double[4];
            for(int i=0;i<listeners.Length;i++)
            {
                var m=listeners[i];
                Listen(m,trip,i%3);
                var samples=new short[1920*40];
                m.MixStereo(samples);
                values[i]=Contribution(samples,0,TowerSounds.Tools[(int)weapon],"Weapon "+weapon+" listener "+i);
                if(i==2 || i==3) Check.That(samples.All(t=>t==0),"Gun leaked upstairs or into mute");
                Listen(m,trip,i%3);
                Check.That(Take(m,20).All(t=>t==0),"Repeated weapon shot");
            }
            Check.That(values[0]>300 && values[1]>100,"Missing gunshot at source or same-floor teammate");
        }

        private static bool HearOnlyYourOwnLift()
        {
            var trip=new TowerTrip(2);
            ClearReporter(trip);
            var rider=Start(trip);
            var waiting=Start(trip);
            trip.ToBlue(1);
            Listen(rider,trip,1);
            Listen(waiting,trip,0);
            Take(rider,100);
            Take(waiting,100);
            trip.PressLift(1);
            int close=0,open=0,outside=0;
            var data=new short[44*1920];
            var block=new short[1920];
            for(int i=1;i<=44;i++)
            {
                if(i>1) trip.Wait(1);
                Listen(rider,trip,1);
                Listen(rider,trip,1);
                Listen(waiting,trip,0);
                outside=Math.Max(outside,W4bPcm.Peak(Take(waiting)));
                rider.MixStereo(block);
                Array.Copy(block,0,data,(i-1)*1920,1920);
                int peak=W4bPcm.Peak(block);
                if(i<25) close=Math.Max(close,peak);
                else open=Math.Max(open,peak);
            }
            Save("lift",data);
            Check.That(Contribution(data,0,TowerSounds.LiftClose,"LiftClose")>200 &&
                Contribution(data,24,TowerSounds.LiftOpen,"LiftOpen")>200,"Wrong lift phase");
            Console.WriteLine("Lift close={0} open={1} bystander={2}",close,open,outside);
            return close>500 && open>500 && outside==0;
        }

        // The listener rides back to the first floor. A throws during the
        // ride, B catches one tick before landing and can immediately send
        // the same chair back. No snapshots between departure and arrival.
        private static short[] AcrossLanding(int rides,int release,bool known=true,bool opening=false,int delay=2)
        {
            var trip=new TowerTrip(3);
            ClearReporter(trip);
            trip.Ready();
            trip.Walk(12,7,1);
            trip.Face(Math.PI,1);
            trip.ToBlue(2);
            for(int i=0;i<(4-rides%4)%4;i++)
            {
                trip.PressLift(2);
                trip.Sim.Tick(new[]{trip.Input(2)});
                trip.Wait(33);
            }
            var mix=Start(trip);
            Listen(mix,trip,2);
            Take(mix,100);
            int departure=trip.State.Tick+1;
            for(int i=0;i<rides;i++)
            {
                trip.PressLift(2);
                if(i==0 && known)
                {
                    Listen(mix,trip,2);
                    Take(mix,40);
                }
                if(i==rides-1) break;
                trip.Sim.Tick(new[]{trip.Input(2)});
                trip.Wait(33);
            }
            int landing=departure+rides*LiftRide.Duration-1;
            if(release>=-1)
            {
                trip.Slide();
                trip.Wait(31);
                trip.Grab(1);
                Check.That(trip.Sim.Effects.Tower.Feedback.Any(e=>e.Kind==ToyCue.Catch && e.Tick==landing-1),
                    "Need a real catch while the listener is still in the cab");
            }
            else trip.Wait(33);
            Check.That(trip.Sim.Player(2).RideTicks==1 && trip.Sim.Player(2).Floor==0,"Wrong destination");
            if(opening)
            {
                Listen(mix,trip,2);
                Take(mix,40);
            }
            if(release>=0)
            {
                trip.Wait(release);
                trip.Slide(1);
                Check.That(trip.Rider.SlideTick==landing+release,"Missing post-landing throw");
            }
            trip.Wait(landing+delay-trip.State.Tick);
            Check.That(trip.Sim.Player(2).RideTicks==0,"Still in lift");
            Listen(mix,trip,2);
            var audio=new short[1920*30];
            mix.MixStereo(audio);
            Listen(mix,trip,2);
            Check.That(Take(mix,15).All(v=>v==0),"Landing or throw was repeated");
            return audio;
        }

        private static void MissedLandingHearsTheNextThrow()
        {
            var doors=AcrossLanding(1,-2);
            Check.That(doors.SequenceEqual(AcrossLanding(1,-1)),"Catch leaked out of the cabin");
            Check.That(doors.SequenceEqual(AcrossLanding(1,-1,false)),"No known departure, cabin leaked");
            foreach(int rides in new[]{2,5})
                Check.That(doors.SequenceEqual(AcrossLanding(rides,-1)),"Stale catch from a later ride");
            Check.That(AcrossLanding(4,-2).SequenceEqual(AcrossLanding(4,-1)),
                "Stale catch after riding around to the starting floor");
            double on=Contribution(AcrossLanding(1,0),0,TowerSounds.Launch,"Landing throw");
            double after=Contribution(AcrossLanding(1,1),0,TowerSounds.Launch,"Next throw");
            double seen=Contribution(AcrossLanding(1,1,true,true),0,TowerSounds.Launch,"Observed opening");
            Check.That(on>500 && after>500 && seen>500,"A known ride dropped the throw after landing");
            double longGap=Contribution(AcrossLanding(1,34,delay:35),0,TowerSounds.Launch,"Gap +35");
            double last=Contribution(AcrossLanding(1,138,delay:139),0,TowerSounds.Launch,"Gap +139");
            bool loop=doors.SequenceEqual(AcrossLanding(5,-1,delay:0));
            bool unseen=AcrossLanding(4,-2,false,delay:0).SequenceEqual(AcrossLanding(4,-1,false,delay:0));
            Console.WriteLine("Exactly 140 steps: known loop quiet={0}, unseen loop quiet={1}",loop,unseen);
            Check.That(longGap>500 && last>500,"A long unambiguous gap dropped a recent throw");
            Check.That(loop && unseen,"A whole circuit could hide another ride");
            Check.That(Contribution(AcrossLanding(5,0,delay:0),0,TowerSounds.Launch,"Current +140")>500,
                "The first live tick must remain audible even on an ambiguous ride");
        }

        private static bool MissedContactsStillHaveAnAttack()
        {
            var trip=new TowerTrip();
            trip.LineUp();
            var mix=Start(trip);
            Listen(mix,trip,0);
            Take(mix,100);
            trip.Slide();
            trip.Wait(33);
            Check.That(trip.Sim.Effects.Tower.Feedback.Any(t=>t.Kind==ToyCue.Relay),"Missing relay event");
            Listen(mix,trip,0);
            var hit=Take(mix,80);
            Listen(mix,trip,0);
            int repeat=W4bPcm.Peak(Take(mix,15));
            Console.WriteLine("Missed 33 frames, peak={0} duplicate={1}",W4bPcm.Peak(hit),repeat);
            return W4bPcm.Peak(hit)>1500 && repeat==0;
        }

        private static void LaunchIsLocalAndNeverReplays()
        {
            var trip=new TowerTrip(3);
            trip.ToBlue(1);
            trip.PressLift(1);
            trip.Wait(34);
            trip.Walk(16.8,5,1);
            trip.Walk(12,5,1);
            trip.Walk(12,7,1);
            trip.Walk(12,7,2);
            trip.Ready(16.85);
            Check.That(trip.State.Incident.Target!=null,"Need an isolated launch after the first warning");
            var host=Start(trip);
            var upstairs=Start(trip);
            var witness=Start(trip);
            var silent=Start(trip,true);
            var devices=new[]{host,upstairs,witness,silent};
            for(int i=0;i<devices.Length;i++)
            {
                Listen(devices[i],trip,i%3);
                Take(devices[i],100);
            }
            trip.Slide();
            Check.That(trip.Sim.Effects.Tower.Feedback.Any(t=>t.Kind==ToyCue.Launch),"Missing launch");
            for(int i=0;i<devices.Length;i++) Listen(devices[i],trip,i%3);
            var launch=Take(host,100);
            var near=Take(witness,50);
            var away=Take(upstairs,50);
            var silentPcm=Take(silent,50);
            Listen(host,trip,0);
            int duplicatePulses=W4bPcm.Hits(Take(host,30));
            Console.WriteLine("Launch peak host={0} witness={1} upstairs={2} silent={3} duplicatePulses={4}",
                W4bPcm.Peak(launch),W4bPcm.Peak(near),W4bPcm.Peak(away),W4bPcm.Peak(silentPcm),duplicatePulses);
            Check.That(silentPcm.All(v=>v==0) && duplicatePulses==0,"Mute or duplicate failure");
            Check.That(away.All(v=>v==0),"Chair heard through the ceiling");
            Check.That(W4bPcm.Peak(launch)>800 && W4bPcm.Peak(near)>250,"Confirmed chair launch is silent");
        }
    }
}
