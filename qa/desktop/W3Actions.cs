using System;
using System.Drawing;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class W3Case
    {
        private static void Shot(OfficeSimulation sim,string name)
        {
            using (Frame(sim,name)) {}
        }

        private static void Outside(OfficeSimulation sim,PlanPoint centre,double yaw,string name)
        {
            var eye=centre+PlanPoint.Forward(yaw)*2.12;
            for (int i=1;i<=36 && !OfficeLayout.CanStand(eye,.31);i++)
                eye=centre+PlanPoint.Forward(yaw+(i%2==1?-1:1)*.09*i)*2.12;
            Check.That(OfficeLayout.CanStand(eye,.31),"Camera outside free space");
            var view=new View(V3.At(eye,1.35),Math.Atan2(centre.X-eye.X,eye.Y-centre.Y),-.19,78);
            var pose=scene.Draw(1280,720,sim,view);
            cast.Draw(sim,pose);
            using (var picture=FrameCapture.Read(window,"W3-"+name+".png"))
            {
                if (name!="pair-front") return;
                int gap=0;
                // Inspect the back of C's argyle, just above the waistband.
                for (int y=485;y<513;y++)
                for (int x=520;x<575;x++)
                {
                    var c=picture.GetPixel(x,y);
                    if (c.R<90 && c.B<c.R && c.G<60) gap++;
                }
                Console.WriteLine("Belt through vest: "+gap);
                Require(gap<85,"Seat lift pushed the belt through the vest");
            }
        }

        private static void Actions(Roster roster)
        {
            var tow=new W3Ride(roster.Create("M1","K",1),305);
            var sim=tow.Sim;
            Shot(sim,null);
            tow.Approach(0);
            using (var offer=Frame(sim,"reach"))
            {
                tow.Grab(0);
                using (var held=Frame(sim,"tow"))
                {
                    int moved=Count(held,offer,745,392,1240,716,Orange);
                    Console.WriteLine("New glove samples at grip "+moved);
                    Require(moved>850,"No hand closes on passenger");
                }
            }
            tow.Step(46,-1);
            Check.That(sim.Effects.GestureFor("A")==Gesture.Phone,"No phone in test route");
            tow.Step(30);
            using (var call=Frame(sim,"phone"))
            {
                int phone;
                using (var bare=Frame(sim,null,false))
                    phone=Count(call,bare,195,150,1085,590,c=>c.R>168 && c.R>c.G*2.7 && c.B>c.G*.63);
                Console.WriteLine("Red phone "+phone);
                Require(phone>350,"Ringing passenger lacks a visible red phone");
            }
            tow.Step(200-sim.Current.Incident.Elapsed);
            tow.Step(9);
            Check.That(sim.Current.Returns.ContainsKey("A"),"No return");
            Outside(sim,sim.Passenger(0).Position,sim.Passenger(0).Yaw,"run");
            Shot(sim,"released");
            RingAtLift(roster);
            ReleaseTests(roster);
            RideTogether(roster);
            Rescue(roster);
        }

        private static double GloveY(Bitmap image)
        {
            double ySum=0;
            int samples=0;
            for (int y=360;y<720;y+=2)
            for (int x=737;x<1200;x+=2)
            {
                var c=image.GetPixel(x,y);
                if (!Orange(c) || c.B>53 || c.R<163) continue;
                ySum+=y; samples++;
            }
            Require(samples>480,"No right glove to measure");
            return ySum/Math.Max(1,samples);
        }

        private static void ReleaseTests(Roster roster)
        {
            for (int i=0;i<2;i++)
            {
                var route=new W3Ride(roster.Create("T1","P",1),315+i);
                if (i==0) { route.Approach(0); route.Grab(0); }
                else route.Drive();
                double hold,release,rest;
                using (var a=Frame(route.Sim,null)) hold=GloveY(a);
                route.Step(grab:false);
                Check.That(route.State.Holders.Count==0,"Still held after release");
                using (var b=Frame(route.Sim,"let-go-"+i)) release=GloveY(b);
                route.Step(14);
                using (var c=Frame(route.Sim,"free-"+i)) rest=GloveY(c);
                Console.WriteLine("Glove at release {0}, y={1:F1}/{2:F1}/{3:F1}",i,hold,release,rest);
                Require(Math.Abs(release-hold)<Math.Abs(rest-hold)*.7,"Instant hand release "+i);
            }
            var wave=new W3Ride(roster.Create("T1","K",1),317);
            wave.Approach(1);
            wave.Grab(1);
            wave.Step(52,-1);
            Check.That(wave.Sim.Effects.GestureFor("B")==Gesture.Wave,"Chair wave not triggered");
            using (var bare=Frame(wave.Sim,null,false))
            using (var hello=Frame(wave.Sim,"wave"))
            {
                int hand=Count(hello,bare,276,224,486,484,c=>c.R>193 && c.G>97 && c.G>c.B+21 && c.R>c.G+34);
                Console.WriteLine("Chair greeting, hand "+hand);
                Require(hand>280,"B never raises his hand");
            }
        }

        private static void RideTogether(Roster roster)
        {
            var route=new W3Ride(roster.Create("W1","K",1),306);
            var sim=route.Sim;
            route.Load(0);
            Shot(sim,"loading");
            route.Step(22);
            Shot(sim,"boarded");
            route.Drive();
            using (var bare=Frame(sim,null,false))
            using (var one=Frame(sim,"driver-one"))
            {
                int top=Count(one,bare,335,0,895,315);
                int face=Count(one,bare,338,326,672,611);
                Console.WriteLine("One aboard, covered route {0}, visible face {1}",top,face);
                Require(top<1300 && face>2600,"Single rider too high or hidden");
            }
            route.Step(grab:false);
            route.Load(2);
            route.Step(18);
            route.Drive();
            Check.That(sim.Current.Seats[0]=="A" && sim.Current.Seats[1]=="C","Expected A with C");
            foreach (int fov in new[]{75,85,105})
            using (var bare=Frame(sim,null,false,0,fov))
            using (var duo=Frame(sim,"driver-pair-"+fov,true,0,fov))
            {
                int left=Count(duo,bare,340,355,630,610,c=>c.R>190 && c.R>c.G+20 && c.G>c.B+18);
                int right=Count(duo,bare,642,355,924,610,c=>c.R>190 && c.R>c.G+20 && c.G>c.B+18);
                int path=Count(duo,bare,342,0,900,302);
                Console.WriteLine("A+C {0} skin {1}/{2}, over route {3}",fov,left,right,path);
                Require(left>500 && right>500 && path<1200,"Loaded pair hides route or faces at FOV "+fov);
            }
            Outside(sim,sim.Cart.Position,.38,"pair-front");
            Outside(sim,sim.Cart.Position,-1.38,"pair-side");
            route.BrakeAtLift();
            route.Step(29);
            Check.That(sim.Current.Progress["A"]>15 && sim.Current.Progress["C"]>15,"No stamp progress");
            Shot(sim,"stamping");
            route.Step(27);
            Check.That(sim.Current.Delivered.Count==2,"No stamps");
            using (var bare=Frame(sim,null,false))
            using (var gone=Frame(sim,"delivered"))
            {
                int ghosts=Count(gone,bare,405,126,850,496);
                Console.WriteLine("After stamp: riders remaining "+ghosts);
                Require(ghosts<300,"Delivered riders still visible");
            }
        }

        private static void Rescue(Roster roster)
        {
            var route=new W3Ride(roster.Create("T2","P",1),307);
            var sim=route.Sim;
            route.Load(0);
            route.Load(1);
            route.Drive();
            route.Bend();
            Shot(sim,"before-turn");
            route.Step(25,1,1);
            Check.That(sim.Effects.SlipSide!=0,"Straight road in turn test");
            Shot(sim,"skid");
            route.Step(8,1,1);
            Check.That(sim.Current.Slip.SavedId=="A","No rescue by E");
            route.Step(9,1,1);
            Check.That(sim.Effects.GestureFor("E")==Gesture.Catch,"Catch ended early");
            using (var bare=Frame(sim,null,false))
            using (var rescue=Frame(sim,"rescue"))
            {
                int arms=Count(rescue,bare,525,410,725,598,c=>c.R>211 && c.G>119 && c.B<157);
                int eyes=Count(rescue,bare,715,355,976,595,c=>c.R>220 && c.G>195 && c.B>175);
                int clasp=Count(rescue,bare,540,556,635,597,c=>c.R>171 && c.G>107 && c.G<c.R*.75 && c.B>c.G*.58);
                Console.WriteLine("Catch between riders: "+arms+" eyes "+eyes+" clasp "+clasp);
                Require(arms>470 && eyes>80,"No visible response to rescue");
                Require(clasp>305,"A sleeve shows but no hand meets its partner above the bar");
            }
            Outside(sim,sim.Cart.Position,sim.Cart.Yaw+Math.PI-.62,"rescue-side");
            route.Step(99,1,1);
            Check.That(sim.Current.Slip.DroppedId=="A","Expected a second skid");
            route.Step(7,brake:true);
            Shot(sim,"drop");
            Outside(sim,sim.Cart.Position,sim.Cart.Yaw-1.6,"drop-side");
        }
    }
}
