using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class W3Case
    {
        private static W3Ride ToLift(Shift shift,long round,int pause)
        {
            var ride=new W3Ride(shift,round);
            ride.Approach(1);
            ride.Grab(1);
            ride.Walk(8,4,-Math.PI/2);
            Check.That(ride.State.Incident.Phase==IncidentPhase.Warning,"Missing incoming call");
            ride.Step(pause);
            ride.Walk(10.49,4.02,-Math.PI/2);
            for (int n=7;n>0;n--)
                ride.Step(yaw:ride.Player.Yaw+(.75-ride.Player.Yaw)/n);
            return ride;
        }

        private static void RingAtLift(Roster roster)
        {
            foreach (string key in new[]{"M1","M2"})
            {
                var shift=roster.Create(key,"K",1);
                string id=shift.Ids[1];
                var fast=ToLift(shift,370,0);
                for (int n=0;n<150 && fast.State.Progress[id]<49;n++) fast.Step();
                int pause=199-fast.State.Incident.Elapsed;
                Check.That(pause>0 && fast.State.Progress[id]==49,"Missed phone timing on "+key);
                for (int late=0;late<=1;late++)
                {
                    var route=ToLift(shift,371+late+(key=="M1"?0:2),pause+late);
                    var sim=route.Sim;
                    for (int n=0;n<150 && route.State.Incident.Elapsed<199;n++)
                    {
                        route.Step();
                        int progress=route.State.Progress[id];
                        if (progress!=10 && progress!=21 && route.State.Incident.Elapsed!=199) continue;
                        if (late==1 && route.State.Incident.Elapsed!=199) continue;
                        Check.That(sim.Effects.GestureFor(id)==Gesture.Phone,"No warning at "+progress);
                        using (var bare=Frame(sim,null,false))
                        using (var held=Frame(sim,"ring-"+id+"-"+progress))
                        {
                            // Distinguish the pink-red phone case from D's vermilion sleeve.
                            // Its yellow ringing arc is just to the right of the device.
                            int phone=Count(held,bare,390,425,472,549,c=>c.R>155 && c.G<81 && c.B>c.G*.89);
                            int bell=Count(held,bare,464,414,512,496,c=>c.R>192 && c.G>c.R*.82 && c.B<c.G*.80);
                            Console.WriteLine("Ringing {0}, progress {1}, elapsed {2}, red phone {3}, yellow arc {4}",
                                id,progress,route.State.Incident.Elapsed,phone,bell);
                            Require(phone>260 && bell>19,"Ringing hand replaced by wave on "+id+" at "+progress);
                        }
                    }
                    Check.That(route.State.Progress[id]==49-late,"Unexpected stamp step on "+id);
                    route.Step();
                    Check.That(late==0?route.State.Stamped.Contains(id):route.State.Returns.ContainsKey(id),
                        "Stamp/return tie break on "+id);
                    if (late==1) route.Step(9);
                    Shot(sim,"ring-"+id+(late==0?"-stamped":"-late"));
                }
            }
        }
    }
}
