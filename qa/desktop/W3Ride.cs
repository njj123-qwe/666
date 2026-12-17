using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Private QA driver. Every pickup, arrival, skid, rescue and score below
    // uses the ordinary simulation controls. No body positions or seats are set.
    internal sealed class W3Ride
    {
        internal readonly OfficeSimulation Sim;
        public Snapshot State { get {return Sim.Current;} }
        public PlayerBody Player { get {return Sim.Player(slot);} }
        private readonly int slot;
        private bool held;

        internal W3Ride(Shift shift,long round)
        {
            Sim=OfficeSimulation.Open(shift,round);
        }

        internal W3Ride(OfficeSimulation sim,int index) { Sim=sim; slot=index; }

        public void Step(int count=1,double drive=0,double turn=0,double? yaw=null,double? pitch=null,
            bool? grab=null,bool brake=false,bool use=false)
        {
            for (int i=0;i<count;i++)
            {
                bool next=grab??held;
                Sim.Tick(new[]{new PlayerIntent(State.RoundId,slot,State.Tick+1) {
                    Forward=Math.Min(1,Math.Max(-1,drive)),Strafe=Math.Min(1,Math.Max(-1,turn)),Brake=brake,UseHeld=use,
                    YawDelta=yaw.HasValue?yaw.Value-Player.Yaw:0,PitchDelta=pitch.HasValue?pitch.Value-Player.Pitch:0,
                    GrabPressed=next && !held, GrabHeld=next, GrabReleased=!next && held
                }});
                held=next;
            }
        }

        internal void Walk(double x,double y,double yaw)
        {
            var forward=PlanPoint.Forward(yaw);
            var right=PlanPoint.Right(yaw);
            for (int i=0;i<350;i++)
            {
                var d=new PlanPoint(x,y)-Player.Position;
                if (d.Length<.001) { Step(yaw:yaw); return; }
                double step=Math.Max(d.Length,held?.052:.09);
                Step(1,(d.X*forward.X+d.Y*forward.Y)/step,(d.X*right.X+d.Y*right.Y)/step,yaw);
            }
            throw new InvalidOperationException("Blocked at "+Player.Position);
        }

        public void Approach(int who)
        {
            if (who==0) Walk(11.13,13.13,-Math.PI/4);
            else
            {
                Walk(12,4,0);
                if (who==1) Walk(5.5,4,-Math.PI/2);
                else if (who==3) Walk(19.2,3.8,Math.PI/2);
                else { Walk(21.3,4,Math.PI/2); Walk(21.3,10,Math.PI); Step(yaw:-Math.PI/2); }
            }
            Step(11,pitch:-.17);
            Check.That(Player.Focus.Target==Sim.Passenger(who).Id,"Approach missed "+who);
        }

        public void Grab(int who)
        {
            Step(13,grab:true);
            Check.That(State.Holders[slot]==Sim.Passenger(who).Id,"Wrong passenger");
        }

        public void Load(int who)
        {
            Approach(who);
            Grab(who);
            switch (who)
            {
                case 0: Walk(12,13.8,-Math.PI/2); break;
                case 1: Walk(12,4,-Math.PI/2); Walk(12,13.8,0); break;
                case 2:
                    Walk(20,10,-Math.PI/2); Walk(20,8,Math.PI); Walk(12,8,Math.PI/2); Walk(12,13.8,0);
                    break;
            }
            Walk(12.45,13.8,Math.PI/2);
            Step(34);
            Step(grab:false);
            Check.That(State.Seats.Contains(Sim.Passenger(who).Id),"Cannot board "+who);
        }

        public void Drive()
        {
            Walk(13.8,14.96,0);
            Step(12,grab:true,pitch:-.1);
            Check.That(State.Holders[0]=="cart","Did not reach rail");
        }

        private void Align()
        {
            Step(10,turn:-1,brake:true);
            for (int i=0;i<125 && Sim.Cart.Position.X>12.28;i++) Step(drive:1);
            Step(10,drive:1,turn:1);
        }

        private void Stop()
        {
            for (int i=0;i<90 && Sim.Cart.Speed>.0001;i++) Step(brake:true);
            Check.That(Sim.Cart.Speed<.001,"Trolley still moving");
        }

        public void Bend()
        {
            Align();
            for (int i=0;i<190 && Sim.Cart.Position.Y>3.97+1.5;i++) Step(drive:1);
            Stop();
            Step(33,turn:1,brake:true);
            for (int i=0;i<220 && Sim.Cart.Position.X<23.03-1.5;i++) Step(drive:1);
            Stop();
            Step(32,turn:1,brake:true);
            for (int i=0;i<105 && Sim.Cart.Position.Y<7.7;i++) Step(drive:1);
            Check.That(Sim.Cart.Speed>5.19,"Cannot take bend at speed");
        }

        public void BrakeAtLift()
        {
            Align();
            for (int i=0;i<190 && Sim.Cart.Position.Y>1.91+1.35;i++) Step(drive:1);
            Stop();
            Check.That(OfficeLayout.Delivery.Contains(Sim.Cart.Position),"Driver missed lift");
        }
    }
}
