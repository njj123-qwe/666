using System;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // One ordinary player. Only keyboard levels, clicks and integer mouse counts.
    internal sealed class W4Ride
    {
        private readonly GameFlow game;
        private readonly Action<string> shot;
        private bool held, brake, silenced;
        internal int Peak;
        internal Action BeginFrame,EndFrame;
        private readonly short[] sound=new short[960];
        internal short[] FrameAudio {get{return sound;}}
        private OfficeSimulation Sim {get{return game.Session.Simulation;}}
        private Snapshot State {get{return Sim.Current;}}
        private PlayerBody Me {get{return Sim.Player(0);}}
        private const double Quarter=Math.PI/2;

        internal W4Ride(GameFlow flow,Action<string> capture) {game=flow; shot=capture;}
        private static double Angle(double n) {return Math.Atan2(Math.Sin(n),Math.Cos(n));}
        private void Step(int forward=0,int right=0,double dx=0,double dy=0,bool use=false)
        {
            if(BeginFrame!=null) BeginFrame();
            var incident=State.Incident;
            if(incident.Hazard=="M" && !silenced && incident.Elapsed>=54)
                use=silenced=true;
            game.Key(Keys.W,forward>0);game.Key(Keys.S,forward<0);
            game.Key(Keys.D,right>0); game.Key(Keys.A,right<0);
            game.Key(Keys.E,use); game.Key(Keys.Space,brake);
            game.Look((int)Math.Round(dx/.0025),(int)Math.Round(-dy/.0025));
            game.Advance(TimeSpan.FromMilliseconds(20));
            game.Mixer.Mix(sound);
            if(EndFrame!=null) EndFrame();
            foreach(short s in sound) Peak=Math.Max(Peak,Math.Abs((int)s));
        }

        private void Wait(int n) {for(int i=0;i<n;++i) Step();}
        private void Grab(bool level)
        {
            held=level;
            // A stamp has already ended a tap-mode grip. Another click
            // would take the next reachable item, often the parked cart.
            if(game.Settings.TapMode) {
                if(level || State.Holders.ContainsKey(0))
                {
                    game.Key(Keys.LButton,true);
                    game.Key(Keys.LButton,false);
                }
            }
            else game.Key(Keys.LButton,level);
            Step();
        }

        private void Turn(double yaw,double pitch,int steps)
        {
            var p=Me;
            for(int i=1;i<=steps;i++)
            {
                double t=(double)i/steps;
                Step(dx:Angle(p.Yaw+t*Angle(yaw-p.Yaw)-Me.Yaw),dy:p.Pitch+t*(pitch-p.Pitch)-Me.Pitch);
            }
        }

        private void Walk(double x,double y)
        {
            for(int i=0;i<350;i++)
            {
                var delta=new PlanPoint(x,y)-Me.Position;
                if(delta.Length<(held?.053:.071)) return;
                double dir=Math.Round(4*Angle(Math.Atan2(delta.X,-delta.Y)-Me.Yaw)/Math.PI)*Math.PI/4;
                Step((int)Math.Round(Math.Cos(dir)),(int)Math.Round(Math.Sin(dir)));
            }
            throw new InvalidOperationException("Blocked at "+State.Tick+" walking to "+x+","+y);
        }

        private void Park(double y)
        {
            double lead=game.Session.Shift.Gear=="K"?1.125:1.50;
            while(Sim.Cart.Position.Y>y+lead && State.Tick<920) Step(1);
            brake=true;
            for(int i=0;i<55 && Sim.Cart.Speed>.0001;i++) Step();
            Check.Near(y,Sim.Cart.Position.Y,"Missed braking point",.17);
        }

        public void Play(bool expectPractice=false)
        {
            var shift=game.Session.Shift;
            Check.That(shift.Practice==expectPractice,"Unexpected record eligibility");
            Check.That(game.Playing,"Did not enter game");
            Wait(27);
            Turn(-Quarter/2,-.18,24);
            for(int i=0;i<14;i++) Step(1);
            Wait(12);
            Check.That(game.Hints.HighlightTarget=="A","Cannot target first passenger");
            shot("focus");
            Grab(true); Wait(17);
            Check.That(State.Holders[0]=="A","Missed first grip");
            shot("grip");
            Turn(Quarter,-.27,87);
            Walk(12.436,13.798); Wait(14);
            Check.That(Me.Focus.Hand==HandAction.Seat,"No boarding prompt");
            shot("board");
            Grab(false);
            Check.That(State.Seats.Contains("A"),"Release missed seat");
            Wait(18);shot("seat");
            Turn(0,-.478,46);
            Walk(Sim.Cart.Trail.X,Sim.Cart.Trail.Y);
            Wait(10);shot("rail");
            Grab(true);
            Check.That(State.Holders[0]=="cart","Did not reach cart handle");
            Turn(0,-.13,18);
            for(int i=0;i<10;i++) Step(0,-1);
            for(int i=0;i<115 && Sim.Cart.Position.X>12.28;i++) Step(1);
            for(int i=0;i<10;i++) Step(1,1);
            shot("drive");
            if(shift.Hazard=="T")
            {
                Park(8.08);
                for(int i=0;i<200 && Me.Focus.UseTarget==null;++i) Step();
                Check.That(Me.Focus.UseTarget==RoundInput.Train,"Cannot stop leader");
                shot("train"); Step(use:true);
                Check.That(State.Incident.Phase==IncidentPhase.Cancelled,"E missed train");
                shot("stopped");
            }
            if(shift.Hazard=="W")
            {
                Park(8.08); Turn(1.19,-.36,44);Wait(10);
                Check.That(State.Incident.Phase==IncidentPhase.Active,"Wax not active");
                shot("wax");Turn(0,-.13,44);
            }
            if(shift.Hazard=="M") Check.That(State.Incident.Phase==IncidentPhase.Cancelled,"Call not silenced");
            brake=false;
            Park(1.915);
            Wait(24);
            Check.That(game.Hints.StampTicks>0 && game.Hints.StampName=="小方","Missing individual progress");
            shot("stamping");
            for(int i=0;i<65 && State.Delivered.Count==0;++i) Step();
            Check.That(State.Points==100,"First stamp missing");
            Wait(9);shot("stamp");
            brake=false;Grab(false);
            Walk(12,4.14);
            foreach(int i in new[]{1,3})
            {
                double dir=i==1?-Quarter:Quarter;
                Turn(dir,-.145,56);
                Walk(i==1?5.585:19.1,4.035);
                Turn(dir,-.24,17);Wait(12);
                Grab(true);
                Check.That(State.Holders[0]==Sim.Passenger(i).Id,"Aim "+i);
                Wait(14);Walk(12,4.07);Turn(0,-.157,62);Walk(12,3.575);
                for(int k=0;k<100 && !State.Delivered.Contains(Sim.Passenger(i).Id);k++) Step();
                Check.That(State.Delivered.Contains(Sim.Passenger(i).Id),"Missing stamp "+i);
                Wait(18);Grab(false);
                if(i==1) Walk(12,4.095);
            }
            Wait(18);
            Check.That(Me.Focus.AtPanel && State.Passed && State.Delivered.Count==3,"Quota should allow stopping");
            for(int i=0;i<25;i++) Step(use:true);
            Check.That(State.HoldTicks==25,"Clock out bar not half full");
            shot("hold");
            for(int i=0;i<25;i++) Step(use:true);
            Check.That(State.Finished && State.Reason==RoundEnd.ClockOut && game.Session.Summary.Points==300,
                "Clock out failed");
            if(expectPractice)
                Check.That(game.Best==null && !game.Session.Summary.Recordable,"Practice earned a record");
            else Check.That(game.Best!=null && game.Best.HighScore==300 && game.Best.FastestTicks==State.Tick,
                "Missing category-specific score");
            Check.That(game.Settings.Muted ? Peak==0 : Peak>5000 && Peak<32500, "Bad mixed peak "+Peak);
            Console.WriteLine("PASS raw ride {0}{1} tap={2} muted={3} steps={4} score={5} peak={6}",
                shift.Key,shift.Gear,game.Settings.TapMode,game.Settings.Muted,State.Tick,State.Points,Peak);
        }
    }
}
