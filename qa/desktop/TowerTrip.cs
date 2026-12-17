using System;
using System.Linq;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Deterministic live routes. Positions, contacts and their timing come
    // from ordinary player inputs, including the guest camera after a ride.
    internal sealed class TowerTrip
    {
        internal readonly OfficeSimulation Sim;
        internal Snapshot State { get { return Sim.Current; } }
        internal PassengerBody Rider { get { return Sim.Passenger(0); } }

        internal TowerTrip(int players=1,int number=3,ToyKind second=ToyKind.Sofa,string hazard="W",
            string names="ABCD",long round=901)
        {
            var floors=new[] { new TowerFloor(number,0,0,second,0),
                new TowerFloor(number==8?3:8,0,0,ToyKind.Sofa,0),
                new TowerFloor(number==12?16:12,1,0,ToyKind.Belt,1),
                new TowerFloor(number==38?23:38,0,0,ToyKind.Sofa,0) };
            var places=new[] {new TowerPlace(0,0),new TowerPlace(1,3),new TowerPlace(2,1),
                new TowerPlace(3,5),new TowerPlace(0,2),new TowerPlace(1,4),new TowerPlace(2,6)};
            Array.Resize(ref places,players+3);
            var plan=new TowerPlan(floors,places);
            Sim=OfficeSimulation.Open(TowerTicket.Create(Roster.TowerRevision,players,"K",hazard,names,plan),round);
        }

        private RoomFrame guest;

        internal RoomFrame Decode()
        {
            if(guest!=null && guest.State.Tick==State.Tick) return guest;
            var bytes=ViewWire.Write(new RoomFrame(Sim),new int[4]);
            guest=ViewWire.Read(bytes.Skip(3).ToArray(),guest);
            Check.That(guest!=null,"Invalid guest frame at "+State.Tick);
            return guest;
        }

        internal PlayerIntent Input(int slot=0)
        {
            return new PlayerIntent(State.RoundId,slot,State.Tick+1) { GrabHeld=State.Holders.ContainsKey(slot) };
        }

        // A faster rider may reach the lift while the camera is elsewhere.
        // Match LanHost.Publish: an observed guest must always receive each
        // delivery pulse, even between deliberately sparse pose samples.
        private void Advance(PlayerIntent[] inputs)
        {
            Sim.Tick(inputs);
            if(guest!=null && State.Stamped.Count!=0)
            {
                var old=guest.State.Delivered.Count;
                var frame=Decode();
                Check.That(frame.State.Delivered.Count==old+State.Stamped.Count &&
                    frame.State.Stamped.SequenceEqual(State.Stamped),"Guest missed an off-camera delivery");
            }
        }

        internal void Wait(int count)
        {
            for(int i=0;i<count;i++) Advance(null);
        }

        internal void Walk(double x,double y,int slot=0)
        {
            for(int i=0;i<650;i++)
            {
                var p=Sim.Player(slot);
                var d=new PlanPoint(x,y)-p.Position;
                if(d.Length<.001) return;
                var intent=Input(slot);
                double n=Math.Max(intent.GrabHeld?.052:.09,d.Length);
                intent.Forward=(d.X*Math.Sin(p.Yaw)-d.Y*Math.Cos(p.Yaw))/n;
                intent.Strafe=(d.X*Math.Cos(p.Yaw)+d.Y*Math.Sin(p.Yaw))/n;
                Advance(new[]{intent});
            }
            throw new Exception("Stuck at "+Sim.Player(slot).Position);
        }

        internal void Face(double yaw,int slot=0)
        {
            var intent=Input(slot);
            intent.YawDelta=yaw-Sim.Player(slot).Yaw;
            Advance(new[]{intent});
        }

        internal void Grab(int slot=0,int index=0)
        {
            var rider=Sim.Passenger(index);
            var d=rider.Position-Sim.Player(slot).Position;
            var intent=Input(slot);
            intent.YawDelta=Math.Atan2(d.X,-d.Y)-Sim.Player(slot).Yaw;
            intent.GrabPressed=intent.GrabHeld=true;
            Advance(new[]{intent});
            Check.That(State.Holders.ContainsKey(slot) && State.Holders[slot]==rider.Id,"Failed live grab at "+d);
        }

        internal void Ready(double y=14.96,int slot=0)
        {
            Walk(12,12,slot);
            Grab(slot);
            Face(0,slot);
            Walk(12,y,slot);
            Wait(45);
        }

        internal void LineUp(bool across=true,int phase=125)
        {
            Ready(across?17.5:19.1);
            if(across)
            {
                var pad=Sim.Layout.For(0).Toys[0];
                Face(pad.Direction.X*Math.PI/2);
                Walk(pad.Center.X-pad.Direction.X*1.72,17.5);
                Wait(50);
            }
            Wait((phase+180-State.Tick%180)%180);
            Check.That(Sim.Layout.For(0).Toys[across?0:1].Contains(Rider.Position),"Launch missed the pad");
        }

        internal void Slide(int slot=0,int index=0)
        {
            var input=Input(slot);
            input.SlidePressed=input.GrabReleased=true;
            input.GrabHeld=false;
            Advance(new[]{input});
            var rider=Sim.Passenger(index);
            Check.That(rider.Rolling && rider.SlideTick==State.Tick,"Unconfirmed launch");
        }

        internal void ToBlue(int slot)
        {
            Walk(12,5,slot);
            Walk(16.8,5,slot);
            Walk(16.8,2.4,slot);
        }

        internal void PressLift(int slot)
        {
            var intent=Input(slot);
            intent.LiftPressed=true;
            Advance(new[]{intent});
            Check.That(Sim.Player(slot).RideTicks==34,"Did not enter blue lift");
        }
    }
}
