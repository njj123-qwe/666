using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Observe and drive the same target selection and physical motion as a local player.
    internal sealed class W2Route
    {
        internal readonly OfficeSimulation Sim;
        private Snapshot State { get { return Sim.Current; } }

        public W2Route(Shift shift, int room) { Sim = OfficeSimulation.Open(shift,room); }

        public void Step(int count = 1, double forward = 0, double right = 0, bool use = false,
            bool grab = false, double? face = null, int slot = 0)
        {
            for (int i=0; i<count; ++i)
            {
                var cmd = new PlayerIntent(State.RoundId,slot,State.Tick+1) {
                    Forward=forward, Strafe=right, GrabPressed=grab,
                    GrabHeld=grab || State.Holders.ContainsKey(slot), UseHeld=use,
                    YawDelta=face.HasValue ? face.Value-Sim.Player(slot).Yaw : 0
                };
                Sim.Tick(new[] {cmd});
            }
        }

        public void Walk(double x, double z, int slot=0)
        {
            Step(face:0,slot:slot);
            for (int i=0; i<300; ++i)
            {
                var delta = new PlanPoint(x,z)-Sim.Player(slot).Position;
                if (delta.Length < .00001) return;
                double length = Math.Max(delta.Length,State.Holders.ContainsKey(slot) ? .052 : .09);
                Step(1,-delta.Y/length,delta.X/length,slot:slot);
            }
            throw new InvalidOperationException("Stalled at " + Sim.Player(slot).Position);
        }

        public void Drive()
        {
            Walk(13.8,14.96);
            Step(grab:true);
            Step(2);
            Check.That(State.Holders[0]=="cart","Did not actually grab the handle");
        }

        public void ParkAtCrossing()
        {
            Drive();
            double turn = Math.PI*.5 / (33*.048);
            Step(33,right:-turn);
            Creep(90);
            Step(33,right:turn);
            Creep(290);
            Check.Near(12,Sim.Cart.Position.X,"Cart not in crossing");
            Check.Near(8,Sim.Cart.Position.Y,"Cart not in lane");
        }

        private void Creep(int steps)
        {
            for (int i=1; i<=steps+20; ++i)
                Step(forward:Math.Min(20,Math.Min(i,steps+20-i))/(20*5.2));
        }

        public void Trigger(int slot=0)
        {
            Walk(12,12,slot);
            Step(grab:true,face:-Math.PI*.5,slot:slot);
            Check.That(State.Holders[slot]=="A","Missed first person");
            Step(face:0,slot:slot);
            for (int i=0; i<80 && State.Incident.Target==null; ++i) Step(forward:1,slot:slot);
            Check.That(State.Incident.Target=="A" && State.Incident.Elapsed==0,"Event did not start with A");
        }

        public void At(int elapsed)
        {
            Check.That(State.Incident.Elapsed<=elapsed,"Trajectory overran the event");
            Step(elapsed-State.Incident.Elapsed);
            Check.That(State.Incident.Elapsed==elapsed,"No event at requested time");
        }
    }
}
