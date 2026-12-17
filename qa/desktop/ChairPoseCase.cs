using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class ChairPoseCase
    {
        private const int W=960,H=540;
        private static OfficeWindow window;
        private static OfficeScene scene;
        private static OfficeCast cast;
        private static int samples;

        [DllImport("opengl32")]
        private static extern void glReadPixels(int x,int y,int w,int h,uint format,uint type,[Out] float[] depth);

        public static void Run()
        {
            using(window=new OfficeWindow {FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,ClientSize=new Size(W,H)})
            using(var surface=new WglSurface(window,4))
            using(var canvas=new Canvas3D(OfficeAssets.Load()))
            using(scene=new OfficeScene(canvas))
            using(cast=new OfficeCast(canvas))
            {
                samples=surface.Samples;
                FrameCapture.CheckContext();
                ArrivalHasNoOldGrip(canvas);
                bool support=ReturnsSignHangsFromItsFrame();
                bool moving=TrayMovesAndFanWarns();
                bool spring=SpringReboundsOnlyAtContact();
                bool lifted=KeepShoesAboveTheCaster();
                ImmediateRelaunch();
                bool clear=ApproachAndCatch();
                bool tail=ReleaseAndTurn();
                StoppedAndStamped();
                Check.That(support,"08F Returns sign is floating");
                Check.That(moving,"Belt is frozen or fan has no warning paper");
                Check.That(spring,"No spring compression or recovery");
                Check.That(lifted,"Sliding shoes still on the ground");
                Check.That(clear,"Chair vanished early or filled the whole view");
                Check.That(tail,"Tie hidden instead of streaming behind the shoulder");
                surface.Present();
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            // Verify zero-tolerance byte equality at 0x MSAA to rule out any stale cast state.
            using(window=new OfficeWindow {FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,ClientSize=new Size(W,H)})
            using(var surface=new WglSurface(window,0))
            using(var canvas=new Canvas3D(OfficeAssets.Load()))
            using(scene=new OfficeScene(canvas))
            using(cast=new OfficeCast(canvas))
            {
                samples=surface.Samples;
                ArrivalHasNoOldGrip(canvas);
                surface.Present();
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
        }

        // Hardware 4x MSAA resolve can introduce sparse +-1 LSB rounding jitter even
        // between identical consecutive draws. At 0x MSAA every byte must match exactly.
        private static bool SameFrame(byte[] a,byte[] b,string label)
        {
            if(a.Length!=b.Length) return false;
            int changed=0, peak=0, aboveOne=0;
            int stride=a.Length/H;
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int k=y*stride+x*3;
                if(a[k]==b[k] && a[k+1]==b[k+1] && a[k+2]==b[k+2]) continue;
                ++changed;
                int delta=Math.Max(Math.Abs(a[k]-b[k]),Math.Max(Math.Abs(a[k+1]-b[k+1]),Math.Abs(a[k+2]-b[k+2])));
                if(delta>peak) peak=delta;
                if(delta>1) ++aboveOne;
            }
            if(changed>0)
                Console.WriteLine("  {0} MSAA {1}: changed={2}/{3}, maxDelta={4}, aboveOne={5}",
                    label,samples,changed,W*H,peak,aboveOne);
            return changed==0 || (samples>0 && changed<=W*H/1000 && peak<=2 && aboveOne<=2);
        }

        private static byte[] Pixels(string name=null)
        {
            using(var bitmap=FrameCapture.Read(window,name==null?null:"D9-"+name+".png"))
            {
                var bits=bitmap.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,bitmap.PixelFormat);
                try
                {
                    var bytes=new byte[bits.Stride*H];
                    Marshal.Copy(bits.Scan0,bytes,0,bytes.Length);
                    return bytes;
                }
                finally { bitmap.UnlockBits(bits); }
            }
        }

        private static byte[] Guest(TowerTrip trip,OfficeCast actors,string name=null)
        {
            var frame=trip.Decode();
            var view=new View(frame.People[1],85);
            var cart=scene.Draw(W,H,frame.State,frame.Effects,frame.Cart,view,1);
            actors.Draw(frame.State,frame.Effects,frame.Cart,frame.People,frame.Riders,cart,1);
            return Pixels(name);
        }

        private static void ArrivalHasNoOldGrip(Canvas3D canvas)
        {
            // Skip every frame in the cab: no explicit Reset can help us.
            var trip=new TowerTrip(2);
            trip.Ready(5,1);
            trip.Face(Math.PI,1);
            trip.Walk(16.8,5,1);
            trip.Walk(16.8,2.7,1);
            trip.Face(0,1);
            trip.Wait(45);
            Check.That(trip.State.Holders[1]==trip.Rider.Id,"Missing guest hold");
            Guest(trip,cast,"before-ride");
            var letGo=trip.Input(1);
            letGo.GrabHeld=false;
            letGo.GrabReleased=true;
            trip.Sim.Tick(new[]{letGo});
            trip.PressLift(1);
            trip.Wait(34);
            Check.That(trip.Sim.Player(1).Floor==1 && trip.Sim.Player(1).RideTicks==0,"Guest stayed downstairs");
            var live=Guest(trip,cast,"arrival");
            using(var fresh=new OfficeCast(canvas))
                Check.That(SameFrame(live,Guest(trip,fresh),"arrival-vs-fresh"),"Previous floor left its pose or glove behind");
            Console.WriteLine("Continuous guest POV: hand full -> 35 missing ride ticks -> fresh arrival, equal=true");
        }

        private static float[] Depth()
        {
            var depth=new float[W*H];
            glReadPixels(0,0,W,H,0x1902,0x1406,depth);
            FrameCapture.CheckGl();
            return depth;
        }

        private static double Metres(float raw)
        {
            return View.Near*View.Far/(View.Far-raw*(View.Far-View.Near));
        }

        private static bool ReturnsSignHangsFromItsFrame()
        {
            var trip=new TowerTrip(1,8);
            var block=DepartmentArt.FacingLift(trip.Sim.Layout.For(0));
            var eye=new V3(block.Center.X,2.065,block.MinY-2);
            var view=new View(eye,Math.PI,0,75);
            scene.Draw(W,H,trip.Sim,view);
            Pixels("returns");
            var depth=Depth();
            int ties=0;
            bool solid=false;
            for(int x=W/2-165;x<=W/2+165;x++)
            {
                bool near=true;
                for(int y=H/2-3;y<=H/2+3;y++)
                {
                    double distance=Metres(depth[y*W+x]);
                    near&=distance>2.116 && distance<2.32;
                }
                if(near && !solid) ++ties;
                solid=near;
            }
            Console.WriteLine("08F real supports crossing gap={0}",ties);
            return ties==2;
        }

        private static int MovingPixels(TowerTrip trip,View camera,int steps,string label)
        {
            scene.Draw(W,H,trip.Sim,camera);
            var a=Pixels(label+"-a");
            trip.Wait(steps);
            scene.Draw(W,H,trip.Sim,camera);
            var b=Pixels(label+"-b");
            int moved=0;
            for(int y=H/2-95;y<H/2+95;y++)
            for(int x=W/2-200;x<W/2+200;x++)
            {
                int i=(y*W+x)*3;
                if(Math.Abs(a[i]-b[i])+Math.Abs(a[i+1]-b[i+1])+Math.Abs(a[i+2]-b[i+2])>55) ++moved;
            }
            return moved;
        }

        private static View AtPad(ToyPad pad)
        {
            var p=pad.Center-pad.Direction*2;
            return new View(V3.At(p,1.55),Math.Atan2(pad.Direction.X,-pad.Direction.Y),-.62,85);
        }

        private static bool TrayMovesAndFanWarns()
        {
            var trip=new TowerTrip(1,3,ToyKind.Fan);
            var pads=trip.Sim.Layout.For(0).Toys;
            int roll=MovingPixels(trip,AtPad(pads[0]),14,"tray");
            // Compare two samples inside the SAME warning, not a trim colour change.
            trip.Wait(84-trip.State.Tick);
            int paper=MovingPixels(trip,AtPad(pads[1]),24,"paper");
            Console.WriteLine("Belt pixel motion={0}, within fan warning={1}",roll,paper);
            return roll>450 && paper>300;
        }

        private static bool SpringReboundsOnlyAtContact()
        {
            var trip=new TowerTrip();
            trip.LineUp();
            var pad=trip.Sim.Layout.For(0).Toys[1];
            var view=AtPad(pad);
            scene.Draw(W,H,trip.Sim,view);
            Pixels("sofa-rest");
            var rest=Depth();
            trip.Slide();
            for(int i=0;i<48 && !trip.Sim.Effects.Tower.Feedback.Any(t=>t.Kind==ToyCue.Sofa);i++)
                trip.Wait(1);
            Check.That(trip.Sim.Effects.Tower.Feedback.Any(t=>t.Kind==ToyCue.Relay),"No real spring contact");
            trip.Wait(3);
            scene.Draw(W,H,trip.Sim,view);
            Pixels("sofa-squash");
            var compressed=Depth();
            trip.Wait(28);
            scene.Draw(W,H,trip.Sim,view);
            var recovered=Depth();
            int pressed=0,stuck=0;
            for(int y=H/2-55;y<H/2+55;y++)
            for(int x=W/2-222;x<W/2-136;x++)
            {
                int k=y*W+x;
                if(Metres(compressed[k])-Metres(rest[k])>.07) ++pressed;
                if(Math.Abs(Metres(recovered[k])-Metres(rest[k]))>.01) ++stuck;
            }
            Console.WriteLine("Sofa depressed pixels={0}, unrecovered={1}",pressed,stuck);
            return pressed>640 && stuck==0;
        }

        private static double Shoes(TowerTrip trip,string name,bool turning=false)
        {
            var centre=trip.Rider.Position;
            var view=new View(new V3(centre.X+2.6,.865,centre.Y),-Math.PI/2,0,75);
            var pose=scene.Draw(W,H,trip.Sim,view);
            cast.Draw(trip.Sim,pose);
            var frame=Pixels(name);
            var depth=Depth();
            // The dark brown leather is visible from the side both at rest
            // and in the air. Use the true world height of its lowest row.
            int leather=0;
            double low=1;
            for(int y=H/2+10;y<H-5;y++)
            {
            int row=0;
            for(int x=W/2-245;x<W/2+245;x++)
            {
                int k=(y*W+x)*3;
                int red=frame[k+2],green=frame[k+1],blue=frame[k];
                if(red<26 || red>124 || red<green*1.22 || red<blue*1.28) continue;
                double z=Metres(depth[(H-1-y)*W+x]);
                // In a half-turn the outstretched foot sweeps towards
                // the camera before returning to the side-on plane.
                if(turning ? z<1.68 || z>3.54 : z<2.23 || z>2.95) continue;
                double h=view.Eye.Y+(H*.5-y-.5)*z*2*Math.Tan(view.Fov*Math.PI/360)/W;
                if(h<.015) continue;
                // Anti-aliased brass wheel markers can contribute a few
                // brown edge pixels. A leather sole spans a full strip.
                if(++row>=12) low=Math.Min(low,h);
                ++leather;
            }
            }
            Console.WriteLine("  {0}: leather={1}, lowest={2:F3}m",name,leather,low);
            Check.That(leather>160,"No visible footwear");
            return low;
        }

        private static bool KeepShoesAboveTheCaster()
        {
            var trip=new TowerTrip();
            double standingFeetY=Shoes(trip,"standing");
            trip.Ready();
            trip.Slide();
            var chair=new SlideChair();
            chair.Advance(trip.Rider,trip.Sim.Effects,1,true);
            Check.That(chair.WheelRotation==0 && chair.Present,"Wheels turned before first movement");
            trip.Wait(26);
            Check.That(trip.Rider.Rolling && trip.Rider.SlideMetres>3,"Chair failed to move");
            chair.Advance(trip.Rider,trip.Sim.Effects,26,false);
            double wheelRotation=chair.WheelRotation;
            Console.WriteLine("Wheel radians after a 26-step gap={0:F3}, travelled={1:F3}m",
                wheelRotation,trip.Rider.SlideMetres);
            Check.That(Math.Abs(wheelRotation*.061-trip.Rider.SlideMetres)<.001,"Tyre drift across missing frames");
            double slidingFeetY=Shoes(trip,"side");
            return slidingFeetY>standingFeetY+.18 && wheelRotation!=0;
        }

        private static void ImmediateRelaunch()
        {
            var trip=new TowerTrip(2);
            trip.Ready();
            trip.Walk(12,7,1);
            trip.Face(Math.PI,1);
            var pose=new SlideChair();
            trip.Slide();
            pose.Advance(trip.Rider,trip.Sim.Effects,1,true);
            Check.That(pose.Present && pose.Weight>0 && pose.Weight<.06,"First release missed the sit-down");
            double initial=pose.Weight;
            var skipped=new SlideChair();
            for(int t=1;t<=31;t++)
            {
                trip.Wait(1);
                pose.Advance(trip.Rider,trip.Sim.Effects,1,false);
                if(t==17)
                {
                    var frame=trip.Decode();
                    skipped.Advance(frame.Riders[0],frame.Effects,1,true);
                }
            }
            Check.That(pose.Weight==1,"Chair not seated before the catch");
            var missed=pose;
            Shoes(trip,"relay-before");
            trip.Grab(1);
            pose.Advance(trip.Rider,trip.Sim.Effects,1,false);
            Check.That(!pose.Present && pose.Weight>.8 && pose.Caught>0,"Not a live handoff");
            double held=pose.Weight;
            double foot=Shoes(trip,"relay-grab",true);
            trip.Slide(1);
            missed.Advance(trip.Rider,trip.Sim.Effects,2,false);
            var guest=trip.Decode();
            skipped.Advance(guest.Riders[0],guest.Effects,16,false);
            var reset=missed;
            reset.Advance(trip.Rider,trip.Sim.Effects,1,true);
            Check.That(reset.Weight==initial,"Inherited a seat after a fresh arrival");
            bool continuous=true;
            for(int t=0;t<9;t++)
            {
                if(t>0) trip.Wait(1);
                pose.Advance(trip.Rider,trip.Sim.Effects,1,false);
                var now=Shoes(trip,"relay-return-"+t,true);
                Console.WriteLine("Re-launch +{0}: weight={1:F3}, foot change={2:F3}m",t,pose.Weight,now-foot);
                continuous&=pose.Present && pose.Weight>=held && Math.Abs(now-foot)<.15;
                if(t==0) continuous&=missed.Weight==pose.Weight && skipped.Weight==pose.Weight;
                foot=now;
                held=pose.Weight;
            }
            Console.WriteLine("Skipped catch, weights={0:F3}/{1:F3}",missed.Weight,skipped.Weight);
            Check.That(continuous && pose.Weight==1 && missed.Weight>.8,"Stood up between catch and next-tick release");

            // A first throw upstairs must start from standing even when a
            // presentation slot still contains a fully seated lower-floor pose.
            trip.ToBlue(1);
            trip.PressLift(1);
            trip.Wait(34);
            trip.Walk(16.8,5,1);
            trip.Walk(12,5,1);
            trip.Walk(12,14.5,1);
            trip.Walk(-6,14.5,1);
            trip.Walk(-6,7.8,1);
            trip.Grab(1,1);
            trip.Slide(1,1);
            var upstairs=trip.Decode();
            Check.That(upstairs.Riders[1].Floor==1 && upstairs.People[1].Floor==1,"Not upstairs");
            pose.Advance(upstairs.Riders[1],upstairs.Effects,1,false);
            Console.WriteLine("First throw weight={0:F3}, first upstairs={1:F3}",initial,pose.Weight);
            Check.That(pose.Weight==initial,"Inherited the lower-floor sit-down");
        }

        private static byte[] Shot(TowerTrip trip,View camera,string name,bool low=false,int viewer=-1)
        {
            var pose=scene.Draw(W,H,trip.Sim,camera,viewer,low);
            cast.Draw(trip.Sim,pose,viewer,low);
            return name==null?null:Pixels(name);
        }

        private static View Facing(TowerTrip trip,double across,double ahead,int fov=75)
        {
            var p=trip.Rider.Position;
            return new View(new V3(p.X+across,.865,p.Y-ahead),Math.Atan2(-across,-ahead),0,fov);
        }

        private static bool ReleaseAndTurn()
        {
            var trip=new TowerTrip();
            trip.Ready();
            var view=new View(trip.Sim.Player(0),85);
            Shot(trip,view,"grip",false,0);
            trip.Slide();
            for(int i=0;i<19;i++)
            {
                if(i>0) trip.Wait(1);
                Shot(trip,view,i==0 || i==4 || i==9 || i==18?"send-"+i:null,false,0);
                if(i==2 || i==6 || i==11 || i==18) Shot(trip,Facing(trip,-1.7,2.1),"turn-"+i);
            }
            var side=Facing(trip,-2.6,0);
            var bytes=Shot(trip,side,"tie");
            var depth=Depth();
            int orange=0;
            for(int y=H/2-72;y<H/2+12;y++)
            // It must reach behind the backrest, not paint the sleeve orange.
            for(int x=W/2+66;x<W/2+173;x++)
            {
                int k=(y*W+x)*3;
                if(bytes[k+2]>171 && bytes[k+1]>52 && bytes[k+1]<168 && bytes[k]<54 &&
                    Metres(depth[(H-1-y)*W+x])<2.8) ++orange;
            }
            Console.WriteLine("Tie trailing past back of torso, orange pixels={0}",orange);
            Shot(trip,Facing(trip,-1.27,-2.5),"rear");
            foreach(var names in new[]{"BCDE","CDEA","DEAB","EABC"})
            {
                var test=new TowerTrip(names:names,round:902+names[0]);
                test.Ready();
                test.Slide();
                test.Wait(18);
                Shot(test,Facing(test,-1.7,2.1),"cast-"+names[0]);
            }
            return orange>110;
        }

        private static void StoppedAndStamped()
        {
            var wind=new TowerTrip(1,8,ToyKind.Fan);
            wind.LineUp();
            wind.Slide();
            for(int i=0;i<40 && !wind.Sim.Effects.Tower.Feedback.Any(t=>t.Kind==ToyCue.Fan);i++) wind.Wait(1);
            var chair=new SlideChair();
            chair.Advance(wind.Rider,wind.Sim.Effects,1,true);
            Check.That(Math.Abs(chair.Lateral)>.65 && wind.Rider.Velocity.Y<0 && wind.Rider.Velocity.X<0,
                "Fan reaction did not follow the live crosswind");
            var across=Facing(wind,-2.6,1.3);
            var normal=Shot(wind,across,"gust");
            var quiet=Shot(wind,across,"gust-low",true);
            Check.That(!normal.SequenceEqual(quiet),"Motion setting ignored");
            Check.That(SameFrame(normal,Shot(wind,across,"gust-again"),"gust-again"),"Draw advanced the wind or passenger");
            wind.Wait(150);
            Check.That(wind.Rider.Detour==Detour.Credit && wind.Rider.Velocity.Y<0 &&
                wind.State.Delivered.Count==0,"08F's credit thief missed a slowing fan pass");
            Shot(wind,Facing(wind,-2.3,1.8),"stolen");

            // The other belt department has no thief. Keep checking that a
            // free chair actually parks and still draws after its fan ride.
            var park=new TowerTrip(1,3,ToyKind.Fan);
            park.LineUp();
            park.Slide();
            for(int i=0;i<40 && !park.Sim.Effects.Tower.Feedback.Any(t=>t.Kind==ToyCue.Fan);i++) park.Wait(1);
            Check.That(park.Sim.Effects.Tower.Feedback.Any(t=>t.Kind==ToyCue.Fan),"Missed fan before parking");
            park.Wait(150);
            Check.That(park.Rider.OnChair && !park.Rider.Rolling,"Expected parked chair");
            Shot(park,Facing(park,-2.3,1.8),"park");
            var trip=new TowerTrip();
            trip.LineUp();
            trip.Slide();
            for(int i=0;i<45 && !trip.Sim.Effects.Tower.Feedback.Any(t=>t.Kind==ToyCue.Sofa);i++) trip.Wait(1);
            trip.Wait(4);
            chair.Advance(trip.Rider,trip.Sim.Effects,1,true);
            Check.That(chair.Brake>.85 && trip.Rider.Velocity.Y<-10,"No physical spring response");
            Shot(trip,Facing(trip,-2.4,1.6),"bounce");
            for(int i=0;i<170 && trip.State.Progress[trip.Rider.Id]<34;i++) trip.Wait(1);
            Check.That(trip.Rider.OnChair && !trip.Rider.Rolling && trip.State.Progress[trip.Rider.Id]==34,
                "Chair missing before the stamp");
            var door=new View(new V3(12,1.55,5),0,-.208,85);
            Shot(trip,door,"stamping");
            trip.Wait(16);
            Check.That(trip.State.Delivered.Count==1 && !trip.Rider.OnChair,"Chair still present after the stamp");
            Shot(trip,door,"stamped");
            Console.WriteLine("Real relay -> sofa -> 50-step stamp, points="+trip.State.Points);
        }

        private static bool ApproachAndCatch()
        {
            double nearest=0,last=0,largestChange=0,grid=0;
            foreach(bool catchIt in new[]{false,true})
            {
                var trip=new TowerTrip(2);
                trip.Ready();
                trip.Walk(12,7,1);
                trip.Face(Math.PI,1);
                Guest(trip,cast);
                trip.Slide();
                int seen=0;
                for(int i=1;i<=53;i++)
                {
                    if(catchIt && i==32) trip.Grab(1);
                    else trip.Wait(1);
                    var frame=trip.Decode();
                    var view=new View(frame.People[1],85);
                    var pose=scene.Draw(W,H,frame.State,frame.Effects,frame.Cart,view,1);
                    double gap=trip.Rider.Position.DistanceTo(trip.Sim.Player(1).Position);
                    bool measure=!catchIt && gap<1.6 && gap>.23;
                    var before=measure?Pixels():null;
                    cast.Draw(frame.State,frame.Effects,frame.Cart,frame.People,frame.Riders,pose,1);
                    if(measure)
                    {
                        var after=Pixels();
                        int count=0;
                        for(int k=0;k<before.Length;k+=3)
                            if(Math.Abs(after[k]-before[k])+Math.Abs(after[k+1]-before[k+1])>25) ++count;
                        double area=count/(double)(W*H);
                        nearest=Math.Max(nearest,area);
                        if(last>0) largestChange=Math.Max(largestChange,Math.Abs(area-last));
                        last=area;
                        if(gap<1.19 && gap>.58)
                        {
                            int noise=0;
                            for(int y=H/2;y<H/2+120;y++)
                            for(int x=W/2-110;x<W/2+110;x++)
                            {
                                int k=(y*W+x)*3+2;
                                if(Math.Abs(after[k-3]-after[k+3])<10 &&
                                    Math.Abs(after[k]-after[k+3])>38) ++noise;
                            }
                            grid=Math.Max(grid,noise/26400.0);
                        }
                        if(gap>1.17 && count>18000) ++seen;
                    }
                    if(catchIt && (i==32 || i==39 || i==50) || !catchIt && (i==21 || i==37 || i==41))
                        Pixels((catchIt?"caught-":"approach-")+i);
                }
                if(catchIt) Check.That(trip.State.Holders[1]==trip.Rider.Id && !trip.Rider.OnChair,
                    "Catcher and chair simultaneously own a passenger");
                else Check.That(seen>0,"Approaching passenger invisible before reaching guest");
            }
            Console.WriteLine("Largest close pass including gloves={0:P2}, biggest step={1:P2}",nearest,largestChange);
            Console.WriteLine("Peak 1-pixel grid contrast={0:P2}",grid);
            return nearest<.34 && largestChange<.12 && grid<.044;
        }
    }
}
