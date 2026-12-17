using System;
using System.Drawing;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W4SignalsCase
    {
        private static OfficeWindow window;
        private static GameScreen screen;
        private static PlaySettings settings;
        private static int failures;

        private static void Require(bool good,string message)
        {
            if(!good) {++failures;Console.WriteLine("FAIL "+message);}
        }

        public static void Run()
        {
            failures=0;
            var assets=OfficeAssets.Load();
            settings=new PlaySettings();
            using(window=new OfficeWindow{FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,ClientSize=new Size(1280,720)})
            using(var surface=new WglSurface(window))
            using(var g=new Canvas3D(assets))
            using(screen=new GameScreen(g))
            {
                FrameCapture.CheckContext();
                LookAround(assets.Roster);
                Cargo(assets.Roster);
                Phone(assets.Roster);
                Practice(assets);
                Reset(assets);
                surface.Present();
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            Check.That(failures==0,"Presentation issues "+failures);
        }

        private static Bitmap Render(OfficeSimulation sim,string label,int slot=0)
        {
            var people=new PlayerBody[4];
            var riders=new PassengerBody[sim.Current.Total];
            foreach(int i in sim.Current.Connected) people[i]=sim.Player(i);
            for(int i=0;i<riders.Length;i++) riders[i]=sim.Passenger(i);
            var hints=new PlayHints();
            hints.Present(sim.Current,people[slot],sim.Cart,sim.Effects,settings,slot);
            screen.DrawRound(1280,720,sim.Current,sim.Effects,sim.Cart,people,riders,slot,settings,hints);
            return FrameCapture.Read(window,"W4-"+label+".png");
        }

        private static int Tint(Bitmap frame,int x,int y,int width,int height,Predicate<Color> match)
        {
            int n=0;
            for(int i=x;i<x+width;i+=2)
            for(int j=y;j<y+height;j+=2)
                if(match(frame.GetPixel(i,j))) ++n;
            return n;
        }

        private static void LookAround(Roster roster)
        {
            var ride=new W3Ride(roster.Create("W1","K",1),403);
            ride.Load(0);ride.Drive();
            foreach(int side in new[]{-1,1})
            {
                ride.Step(15,yaw:side*1.19,pitch:-.36);
                using(var frame=Render(ride.Sim,side>0?"look-right":"look-left"))
                {
                    Predicate<Color> cloth=c=>c.G>73 && c.G>c.R*2 && c.B>c.R*2 && c.B<c.G*1.2;
                    int arm=Tint(frame,side>0?404:616,374,260,197,cloth);
                    int hem=Tint(frame,120,696,1040,24,cloth);
                    Console.WriteLine("Turning {0}: middle sleeve {1}, lower edge {2}",side,arm,hem);
                    Require(arm<2500 && hem>120,"An arm ends in the middle when looking aside");
                }
                ride.Step(yaw:side*1.27,pitch:-.87);
                using(Render(ride.Sim,side>0?"down-right":"down-left")){}
            }
            ride.Step(yaw:0,pitch:-.10);
            using(var frame=Render(ride.Sim,"grips"))
            foreach(int x in new[]{286,862})
            {
                int glove=Tint(frame,x,543,132,142,c=>c.R>140 && c.R>c.G*1.35 && c.G>c.B*1.8);
                Require(glove>650,"Steering grip no longer attached");
            }
        }

        private static void Cargo(Roster roster)
        {
            var ride=new W3Ride(roster.Create("T2","P",1),404);
            ride.Load(0);ride.Load(1);ride.Drive();
            using(Render(ride.Sim,"two")){}
            ride.Bend();
            ride.Step(25,1,1);
            Require(ride.Sim.Effects.SlipSide!=0,"No turn warning");
            using(var frame=Render(ride.Sim,"skid"))
                Require(Tint(frame,55,392,49,126,c=>c.R>239 && c.G>170 && c.B<109)>61,"Missing tilt stripes");
            ride.Step(17,1,1);
            Require(ride.Sim.Effects.GestureFor("E")==Gesture.Catch,"No rescue");
            using(var rescue=Render(ride.Sim,"rescue"))
                Require(Tint(rescue,518,43,242,34,c=>c.R<157 && c.G>228 && c.B>155)>62,
                    "Skid hid the rescue cue");
            ride.Step(99,1,1);ride.Step(7,brake:true);
            Require(ride.Sim.Effects.Latest(Cue.Drop).DroppedId=="A","No dropped rider");
            using(Render(ride.Sim,"drop")){}
            var pair=new W3Ride(roster.Create("W1","K",1),405);
            pair.Load(0);pair.Load(2);pair.Drive();pair.BrakeAtLift();pair.Step(29);
            Require(pair.State.Progress["A"]>15 && pair.State.Progress["C"]>15,"Missing simultaneous progress");
            using(Render(pair.Sim,"pair-progress")){}
            pair.Step(27);
            Require(pair.State.Points==230,"Did not earn pair bonus");
            using(Render(pair.Sim,"pair-stamped")){}
            using(Render(W3Case.Meeting(roster),"team-lift",2)){}
        }

        private static void Phone(Roster roster)
        {
            var ride=new W3Ride(roster.Create("M2","K",1),406);
            ride.Approach(1); ride.Grab(1);
            ride.Walk(8,4,-Math.PI/2); ride.Step(24);
            ride.Walk(10.49,4.02,-Math.PI/2);
            for(int n=7;n>0;n--) ride.Step(yaw:ride.Player.Yaw+(.75-ride.Player.Yaw)/n);
            for(int i=0;i<120 && ride.State.Progress["D"]<35;++i) ride.Step();
            Check.That(ride.State.Progress["D"]==35 && ride.Sim.Effects.GestureFor("D")==Gesture.Phone,
                "No simultaneous phone and stamp");
            settings.Muted=true;
            settings.Subtitles=false;
            using(var frame=Render(ride.Sim,"phone-stamp"))
            {
                Require(Tint(frame,428,42,118,69,c=>c.R>130 && c.R>c.G*2)>150,"Muted phone warning missing");
                Require(Tint(frame,70,133,176,16,c=>c.G>=220 && c.B>=142)>84,"Warning hid progress");
            }
            settings.Reset();
        }

        private static void Practice(OfficeAssets assets)
        {
            var flow=W4InputCase.Make(assets,"practice",Roster.LoadOrPractice(""));
            screen.Draw(1280,720,flow);
            using(var initial=FrameCapture.Read(window))
            {
                screen.Draw(1280,720,W4InputCase.Make(assets));
                using(var regular=FrameCapture.Read(window))
                    for(int i=5;i<1280;i+=14)
                    for(int j=5;j<720;j+=14)
                        Check.That(regular.GetPixel(i,j)==initial.GetPixel(i,j),"Practice leaked at closed door");
            }
            W4InputCase.Press(flow,Keys.Enter);
            Check.That(flow.Session.Shift.Practice,"Practice unavailable");
            screen.Draw(1280,720,flow);
            using(FrameCapture.Read(window,"W4-practice.png")){}
        }

        private static void Reset(OfficeAssets assets)
        {
            var flow=W4InputCase.Make(assets);
            W4InputCase.Press(flow,Keys.Enter);
            flow.Key(Keys.R,true);
            W4InputCase.Wait(flow,35);
            Check.That(flow.Session.Simulation.Player(0).RecoveryTicks==35,"R not held");
            screen.Draw(1280,720,flow);
            using(FrameCapture.Read(window,"W4-recovery.png")){}
            W4InputCase.Wait(flow,25);
            Check.That(flow.Session.Simulation.Cart.RecoveryCooldown==150,"Failed to right cart");
            screen.Draw(1280,720,flow);
            using(FrameCapture.Read(window,"W4-recovered.png")){}
            W4InputCase.Wait(flow,10);
            Check.That(flow.Session.Simulation.Player(0).RecoveryTicks==0,"Recovery repeated in cooldown");
            W4InputCase.Wait(flow,39);
            screen.Draw(1280,720,flow);
            using(var frame=FrameCapture.Read(window,"W4-cooldown.png"))
                Require(Tint(frame,533,43,211,42,c=>c.R>225 && c.G>173 && c.B<107)>17,
                    "No remaining wait shown while pressing R in cooldown");
        }
    }
}
