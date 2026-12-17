using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Public game draws only. Read the depth buffer before hands, signs or HUD
    // can replace it. A distant sky pixel is not evidence of a walkable floor.
    internal static class TowerSceneCase
    {
        private static OfficeWindow window;
        private static OfficeScene scene;
        private static OfficeCast cast;
        private static int visibleStrangers, staleCarts, missingRoutes, holes, floorMisses, routes, obstructions;

        [DllImport("opengl32")]
        private static extern void glReadPixels(int x,int y,int w,int h,uint format,uint type,[Out] float[] depth);

        public static void Run()
        {
            visibleStrangers=staleCarts=missingRoutes=holes=floorMisses=routes=obstructions=0;
            var assets=OfficeAssets.Load();
            using (window=new OfficeWindow {FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,
                ClientSize=new Size(720,405)})
            using (var surface=new WglSurface(window,0))
            using (var canvas=new Canvas3D(assets))
            using (scene=new OfficeScene(canvas))
            using (cast=new OfficeCast(canvas))
            {
                FrameCapture.CheckContext();
                var seen=new HashSet<int>();
                for (int seed=0;seed<256 && seen.Count<12;seed++)
                {
                    var shift=Deck.ForTower(assets.Roster,seed).Draw(1);
                    var sim=OfficeSimulation.Open(shift,seed+100);
                    var map=sim.Effects.Tower.Map(0);
                    if (!seen.Add(map.Number*10+map.Layout)) continue;
                    Opening(sim,map);
                    WalkableEdges(sim,map);
                    if (seen.Count==1) ClearSignsAndPanels(sim);
                    if (map.Number==23 && map.Layout==0) VisibleWorkstation(sim);
                    if ((map.Number==8 || map.Number==12 || map.Number==16) && map.Layout==0) FurnitureDepth(sim,map,canvas);
                }
                Check.That(seen.Count==12,"Missing department layouts");
                SeparatePassengersAndCart(assets,canvas);
                IncidentStaysWhereItStarted();
                SkyDoesNotRememberPreviousFloor(assets,canvas);
                surface.Present();
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            Console.WriteLine("TowerScene routes={0}, missingRoutes={1}, uncovered={2}, floorMisses={3}, visibleStrangers={4}, staleCarts={5}",
                routes,missingRoutes,holes,floorMisses,visibleStrangers,staleCarts);
            Check.That(visibleStrangers==0 && staleCarts==0,"Another floor changed visible bodies");
            Check.That(holes==0 && floorMisses==0,"The world ends before the office");
            Check.That(missingRoutes==0,"Opening or lift directions unreadable");
            Check.That(obstructions==0,"Inspect window, room and fixture measurements above");
        }

        private static void SkyDoesNotRememberPreviousFloor(OfficeAssets assets,Canvas3D canvas)
        {
            OfficeSimulation sim=null;
            for (int seed=0;seed<256;seed++)
            {
                sim=OfficeSimulation.Open(Deck.ForTower(assets.Roster,seed).Draw(1),234);
                if (sim.Effects.Tower.Number(0)==3) break;
            }
            Check.That(sim.Effects.Tower.Number(0)==3,"Missing low-floor sunset");
            var view=new View(new V3(-6.3,1.55,14.75),-1.11,.07,85);
            World(sim,view);
            using (var after=FrameCapture.Read(window,"D7-west.png"))
            using (var fresh=new OfficeScene(canvas))
            {
                fresh.Draw(720,405,sim,view,0);
                using (var before=FrameCapture.Read(window))
                {
                    int stale=0;
                    for (int j=0;j<405;j+=2)
                    for (int i=0;i<720;i+=2)
                        if (before.GetPixel(i,j)!=after.GetPixel(i,j)) ++stale;
                    Console.WriteLine("  Changed sunset pixels after reopening: "+stale);
                    if (stale>0) ++obstructions;
                }
            }
        }

        private static void FurnitureDepth(OfficeSimulation sim,FloorMap map,Canvas3D canvas)
        {
            // From the walk, a shelf has bays and an audience row has seats.
            // A featureless wall the size of the whole footprint fails both.
            bool shelf=map.Number==8,pod=map.Number==12;
            var eye=shelf ? new V3(6,1.55,22) : pod?new V3(13.3,1.55,11.1):new V3(18,1.55,7);
            Check.That(map.CanStand(new PlanPoint(eye.X,eye.Z),.31),"Unreachable furniture view");
            var view=new View(eye,shelf||pod?Math.PI*.5:Math.PI,-.245,85);
            World(sim,view);
            using (FrameCapture.Read(window,Title(map,"detail"))) {}
            if (!HasFrontAndBays(view,map.Number+"F",shelf,pod)) ++obstructions;
            if (!shelf) return;
            // Same rays, but replace the rack with one flat sheet 20 cm in.
            canvas.World(720,405,view);
            canvas.Quad(new V3(8.7,0,20),new V3(8.7,2,20),new V3(8.7,2,24),new V3(8.7,0,24),0xeeeeee);
            Check.That(!HasFrontAndBays(view,"flat slab",true,false),"A flat sheet was counted as a detailed shelf");
        }

        private static bool HasFrontAndBays(View view,string label,bool shelf,bool pod)
        {
            var depth=new float[720*405];
            glReadPixels(0,0,720,405,0x1902,0x1406,depth);
            FrameCapture.CheckGl();
            int recessed=0,front=0;
            var samples=new HashSet<int>();
            double pixel=2*Math.Tan(view.Fov*Math.PI/360)/720;
            for (int i=0;i<80;i++)
            for (int j=0;j<20;j++)
            {
                var p=shelf?new V3(8.5,.27+.061*j,20.5+i*.0375):pod?new V3(15.8,.29+.041*j,9.7+i*.035)
                    :new V3(16.36+i*.04,.29+.033*j,9.55);
                PointF uv;
                Check.That(view.Project(p,720,405,out uv),"Missing detail ray");
                int index=(404-(int)uv.Y)*720+(int)uv.X;
                if (!samples.Add(index)) continue;
                float raw=depth[index];
                double metres=View.Near*View.Far/(View.Far-raw*(View.Far-View.Near));
                // Undo the camera pitch at the actual pixel centre. Measure
                // perpendicular distance in from the near footprint edge.
                double up=(202-(int)uv.Y)*pixel;
                double inset=metres*(Math.Cos(view.Pitch)-up*Math.Sin(view.Pitch))-(shelf||pod?2.5:2.55);
                if (inset>=.34 && inset<=(shelf?1.4:pod?2:1.7)) ++recessed;
                else if (inset>=-.02 && inset<=.15) ++front;
            }
            Console.WriteLine("  {0} recessed={1}, front={2}",label,recessed,front);
            return recessed>=100 && front>=120;
        }

        private static void ClearSignsAndPanels(OfficeSimulation sim)
        {
            // Both cabins are legal viewpoints. The exterior mullions must
            // stay behind the rear wall, even near the middle of a window.
            var view=new View(new V3(16.8,1.55,2.4),0,0,85);
            World(sim,view);
            using (var picture=FrameCapture.Read(window,"D7-cabin.png"))
            {
                int intrusions=0;
                // Skip the destination display and the handrail themselves.
                foreach (double y in new[]{1.11,1.25,1.36,2.10,2.19,2.28,2.34})
                {
                    PointF uv;
                    Check.That(view.Project(new V3(16,y,.11),720,405,out uv),"Missing blue panel");
                    Color c=picture.GetPixel((int)uv.X,(int)uv.Y);
                    if (c.B<c.R+56) ++intrusions;
                }
                Console.WriteLine("  Window intrusions on blue panel: "+intrusions);
                if (intrusions>0) ++obstructions;
            }
            // An overhead beam should not replace the brightly lit face of
            // either lift, as seen from the normal hall.
            view=new View(new V3(14.3,1.55,9),0,-.045,85);
            World(sim,view);
            using (var picture=FrameCapture.Read(window))
            {
                int blocked=0;
                foreach (double x in new[]{12.0,16.0})
                {
                    PointF uv;
                    Check.That(view.Project(new V3(x,3.035,x==12?3.13:3.22),720,405,out uv),"Missing lintel");
                    Color c=picture.GetPixel((int)uv.X,(int)uv.Y);
                    if ((x==12?c.G:c.B)<c.R+49 && c.R<185) ++blocked;
                }
                Console.WriteLine("  Covered lift signs: "+blocked);
                if (blocked>0) ++obstructions;
            }
        }

        private static void VisibleWorkstation(OfficeSimulation sim)
        {
            // The broad console blocks the entire path across this end.
            // A single row of screens in the middle leaves an invisible wall.
            var view=new View(new V3(13,1.55,12),Math.PI*.5,-.237,75);
            World(sim,view);
            using (FrameCapture.Read(window,"D7-console.png")) {}
            var ray=new float[1];
            glReadPixels(360,202,1,1,0x1902,0x1406,ray);
            double distance=View.Near*View.Far/(View.Far-ray[0]*(View.Far-View.Near));
            Console.WriteLine("  First solid console surface at {0:0.000} m",distance);
            if (distance<3.45 || distance>3.89) ++obstructions;
        }

        private static string Title(FloorMap map,string angle)
        {
            return "D7-"+map.Number.ToString("00")+"-"+map.Layout+"-"+angle+".png";
        }

        private static CartPose World(OfficeSimulation sim,View view,int viewer=0)
        {
            var size=window.ClientSize;
            var pose=scene.Draw(size.Width,size.Height,sim,view,viewer);
            holes+=FrameCapture.Uncovered(window);
            ++routes;
            return pose;
        }

        private static void Opening(OfficeSimulation sim,FloorMap map)
        {
            var view=new View(sim.Player(0),75);
            var pose=World(sim,view);
            using (var room=FrameCapture.Read(window))
            {
                cast.Draw(sim,pose,0);
                using (var frame=FrameCapture.Read(window,Title(map,"entry")))
                {
                    // In the narrow opening the blue door itself is outside
                    // the frustum, so a visible blue direction cue matters.
                    int face=0, green=0, blue=0;
                    for (int y=18;y<275;y+=2)
                    for (int x=90;x<715;x+=2)
                    {
                        Color c=frame.GetPixel(x,y);
                        if (x<315 && y>85 && y<222 && c.R>c.B+55 && c.R>171 &&
                            c!=room.GetPixel(x,y)) ++face;
                        if (x>529 && y>75 && c.G>c.R+45 && c.G>c.B+13 && c.G>110) ++green;
                        if (x>405 && y<138 && c.B>c.R+85 && c.B>c.G+26 && c.B>148) ++blue;
                    }
                    if (face<250 || green<400 || blue<45) ++missingRoutes;
                    Console.WriteLine("  {0}F-{1}: face={2} green={3} blueCue={4}",map.Number,map.Layout,face,green,blue);
                }
            }
            var doors=new View(new V3(14.3,1.55,9),0,-.045,85);
            World(sim,doors);
            using (var pair=FrameCapture.Read(window,map.Layout==0?Title(map,"lifts"):null))
            {
                int left=0,right=0;
                for (int y=61;y<307;y+=3)
                for (int x=50;x<665;x+=3)
                {
                    Color c=pair.GetPixel(x,y);
                    if (x<320 && c.G>c.R+45 && c.G>c.B+13) ++left;
                    if (x>419 && c.B>c.R+65 && c.B>c.G+20) ++right;
                }
                if (left<550 || right<700) ++missingRoutes;
            }
        }

        private static void WalkableEdges(OfficeSimulation sim,FloorMap map)
        {
            double[,] stops={{-7.55,.45,135},{31.55,.45,225},{31.55,27.55,315},{-7.55,27.55,45},
                {16.8,2.45,180},{12,1.52,180},{12,7,90},{12,26,-90}};
            for (int i=0;i<stops.GetLength(0);i++)
            {
                var point=new PlanPoint(stops[i,0],stops[i,1]);
                Check.That(map.CanStand(point,.31),"Unreachable eye");
                var eye=V3.At(point,1.55);
                double yaw=stops[i,2]*Math.PI/180;
                World(sim,new View(eye,yaw,i<4?.27:-.12,i%2==0?75:105));
                if (map.Layout==0 && i==4)
                    using (FrameCapture.Read(window,Title(map,"out"))) {}
                if (i<4)
                {
                    World(sim,new View(eye,yaw+Math.PI,.89,105));
                    World(sim,new View(eye,yaw,-1.09,85));
                    // A point on bare tile at this pitch lies about 1.75 m
                    // along the forward axis, even at the four far corners.
                    var depth=new float[64];
                    glReadPixels(356,198,8,8,0x1902,0x1406,depth);
                    FrameCapture.CheckGl();
                    foreach (float raw in depth)
                    {
                        double metres=View.Near*View.Far/(View.Far-raw*(View.Far-View.Near));
                        if (metres<1.68 || metres>1.82) ++floorMisses;
                    }
                }
            }
        }

        private static void Walk(OfficeSimulation sim,int slot,double x,double y)
        {
            for (int i=0;i<350;i++)
            {
                var p=sim.Player(slot);
                var d=new PlanPoint(x,y)-p.Position;
                if (d.Length<.001) return;
                bool holding=sim.Current.Holders.ContainsKey(slot);
                double n=Math.Max(holding?.052:.09,d.Length);
                sim.Tick(new[]{new PlayerIntent(sim.Current.RoundId,slot,sim.Current.Tick+1) {
                    GrabHeld=holding,
                    Forward=(d.X*Math.Sin(p.Yaw)-d.Y*Math.Cos(p.Yaw))/n,
                    Strafe=(d.X*Math.Cos(p.Yaw)+d.Y*Math.Sin(p.Yaw))/n }});
            }
            throw new Exception("Could not reach "+x+" "+y+" from "+sim.Player(slot).Position+
                " tick="+sim.Current.Tick+" holding="+sim.Current.Holders.ContainsKey(slot)+
                " slow="+sim.Effects.Showdown.Kit(slot).Hurt(sim.Current.Tick));
        }

        private static RoomFrame Guest(OfficeSimulation sim)
        {
            var wire=ViewWire.Write(new RoomFrame(sim),new int[4]);
            var guest=ViewWire.Read(wire.Skip(3).ToArray(),null);
            Check.That(guest!=null,"Invalid live sample at "+sim.Current.Tick);
            return guest;
        }

        private static byte[] Photo(OfficeSimulation sim,int slot,View view,bool guest,string file=null)
        {
            var size=window.ClientSize;
            cast.Reset();
            if (!guest) cast.Draw(sim,World(sim,view,slot),slot);
            else
            {
                var frame=Guest(sim);
                var pose=scene.Draw(size.Width,size.Height,frame.State,frame.Effects,frame.Cart,view,slot);
                cast.Draw(frame.State,frame.Effects,frame.Cart,frame.People,frame.Riders,pose,slot);
            }
            return Pixels(file);
        }

        private static byte[] Pixels(string file=null)
        {
            var size=window.ClientSize;
            using (var image=FrameCapture.Read(window,file))
            {
                var data=image.LockBits(new Rectangle(Point.Empty,size),System.Drawing.Imaging.ImageLockMode.ReadOnly,
                    image.PixelFormat);
                try
                {
                    var bytes=new byte[data.Stride*size.Height];
                    Marshal.Copy(data.Scan0,bytes,0,bytes.Length);
                    return bytes;
                }
                finally { image.UnlockBits(data); }
            }
        }

        private static void IncidentStaysWhereItStarted()
        {
            var trip=new TowerPlan(new[]{new TowerFloor(3,0,0,ToyKind.Fan,1),
                new TowerFloor(8,0,0,ToyKind.Sofa,0),new TowerFloor(12,1,0,ToyKind.Belt,1),
                new TowerFloor(38,0,0,ToyKind.Sofa,0)},new[]{new TowerPlace(0,0),
                    new TowerPlace(1,3),new TowerPlace(2,1),new TowerPlace(3,5),new TowerPlace(0,2)});
            foreach (var hazard in new[]{"T","W","M"})
            {
                var shift=TowerTicket.Create(Roster.TowerRevision,2,"K",hazard,"ABCD",trip);
                var a=OfficeSimulation.Open(shift,761);
                var b=OfficeSimulation.Open(shift,761);
                foreach (var sim in new[]{a,b})
                {
                    Walk(sim,1,12,5); Walk(sim,1,16.8,5); Walk(sim,1,16.8,1.6);
                    sim.Tick(new[]{new PlayerIntent(761,1,sim.Current.Tick+1) {LiftPressed=true}});
                    for (int j=1;j<35;j++) sim.Tick(null);
                }
                Walk(a,1,16.8,5); Walk(a,1,9,5); Walk(a,1,9,2);
                Walk(a,1,-6,2); Walk(a,1,-6,4.6);
                a.Tick(new[]{new PlayerIntent(761,1,a.Current.Tick+1){GrabPressed=true,GrabHeld=true}});
                Check.That(a.Current.Holders[1]=="B","Failed incident pickup");
                Walk(a,1,-6,2); Walk(a,1,-2,2);
                Check.That(a.Effects.IncidentFloor==1 && a.Current.Incident.Phase==IncidentPhase.Warning,
                    "Expected a new incident on the second floor");
                var view=hazard=="M" ? new View(new V3(12,1.55,5),0,0,85) :
                    new View(new V3(12,1.55,11.8),hazard=="W"?.638:0,-.335,100);
                CheckIncident(a,b,view,hazard+"-warning");
                if (hazard=="M") continue;
                for (int i=0;i<Incident.WarningTicks && a.Current.Incident.Phase==IncidentPhase.Warning;i++) a.Tick(null);
                for (int i=0;i<65;i++) a.Tick(null);
                Check.That(a.Current.Incident.Phase==IncidentPhase.Active,"Missing active incident");
                CheckIncident(a,b,view,hazard+"-active");
                if (hazard!="T") continue;
                Walk(a,1,9,2); Walk(a,1,9,5); Walk(a,1,12,5);
                a.Tick(new[]{new PlayerIntent(761,1,a.Current.Tick+1) {GrabHeld=true,YawDelta=-a.Player(1).Yaw}});
                for (int i=0;i<45;i++) a.Tick(null);
                Walk(a,1,12,3.15);
                for (int i=0;i<65 && a.Current.Progress["B"]<21;i++) a.Tick(null);
                Check.That(a.Current.Progress["B"]>=21 && a.Current.Progress["B"]<Round.DeliveryTicks,
                    "Need a real pending stamp");
                var inside=new View(new V3(12,1.55,3.75),0,0,85);
                CheckIncident(a,b,inside,"stamping");
                for (int i=0;i<50 && a.Passenger(1).Active;i++) a.Tick(null);
                Check.That(!a.Passenger(1).Active,"Need a real delivery");
                CheckIncident(a,b,inside,"stamped");
            }
        }

        private static void CheckIncident(OfficeSimulation a,OfficeSimulation b,View view,string description)
        {
            while (b.Current.Tick<a.Current.Tick) b.Tick(null);
            for (int slot=0;slot<=1;slot++)
            {
                World(b,view,slot);
                var before=Pixels();
                World(a,view,slot);
                var after=Pixels(slot==1?"D7-"+description+".png":null);
                bool changed=!before.SequenceEqual(after);
                Console.WriteLine("  {0} floor {1} changed={2}",description,slot,changed);
                Check.That(changed==(slot==1),"Wrong incident layer: "+description);
                if (description=="M-warning" && slot==1)
                {
                    // The recall belongs to the loudspeaker, not the clock-out
                    // reader on the right. Do not light up a false remedy.
                    int speaker=0,reader=0;
                    for (int j=0;j<405;j++)
                    for (int i=0;i<720;i++)
                    {
                        int k=(j*720+i)*3+2;
                        if (after[k]-before[k]<23) continue;
                        if (i<256 && j<146) ++speaker;
                        if (i>545 && j>159 && j<291) ++reader;
                    }
                    Console.WriteLine("  Phone warning: speaker={0}, clock-out panel={1}",speaker,reader);
                    Check.That(speaker>20 && reader==0,"Phone warning points to the wrong E key");
                }
            }
        }

        private static byte[] GuestScreen(GameScreen screen,OfficeSimulation sim)
        {
            var sample=Guest(sim);
            var settings=new PlaySettings();
            var hints=new PlayHints();
            hints.Present(sample.State,sample.People[1],sample.Cart,sample.Effects,settings,1);
            screen.DrawRound(720,405,sample.State,sample.Effects,sample.Cart,sample.People,sample.Riders,1,settings,hints);
            return Pixels();
        }

        private static void SeparatePassengersAndCart(OfficeAssets assets,Canvas3D canvas)
        {
            var shift=Deck.ForTower(assets.Roster,711).Draw(2);
            var a=OfficeSimulation.Open(shift,121);
            var b=OfficeSimulation.Open(shift,121);
            foreach (var sim in new[]{a,b})
            {
                Walk(sim,1,12,5);
                Walk(sim,1,16.8,5);
                Walk(sim,1,16.8,2.3);
                var opening=new View(new V3(12,1.55,14),Math.PI,-.10,105);
                if (!Photo(sim,0,opening,false).SequenceEqual(Photo(sim,0,opening,true))) ++visibleStrangers;
                for (int t=1;t<=35;t++)
                {
                    sim.Tick(new[]{new PlayerIntent(121,1,sim.Current.Tick+1) {LiftPressed=t==1}});
                    if (sim==a && (t==1 || t==20 || t==25 || t==35))
                    {
                        var view=new View(sim.Player(1),85);
                        var local=Photo(sim,1,view,false,"D7-ride-"+t+".png");
                        if (!local.SequenceEqual(Photo(sim,1,view,true))) ++visibleStrangers;
                    }
                }
                Check.That(sim.Player(1).Floor==1 && sim.Player(1).RideTicks==0,"Did not arrive");
            }
            // One teammate walks away, then grabs and moves the empty trolley.
            // Neither should affect the same coordinates on the next floor.
            Walk(a,0,13.8,14.96);
            while (b.Current.Tick<a.Current.Tick) b.Tick(null);
            var atGrip=new View(new V3(12,1.55,18),.35,-.18,85);
            if (!Photo(a,1,atGrip,false).SequenceEqual(Photo(b,1,atGrip,false))) ++visibleStrangers;
            for (int i=0;i<29;i++)
            {
                a.Tick(new[]{new PlayerIntent(121,0,a.Current.Tick+1) {
                    GrabHeld=true, GrabPressed=i==0, Forward=i==0?0:1, YawDelta=i==0?-a.Player(0).Yaw:0}});
                b.Tick(null);
            }
            Check.That(a.Cart.Position.DistanceTo(b.Cart.Position)>.65,"Trolley must move on original floor");
            Check.That(!Photo(a,0,atGrip,false).SequenceEqual(Photo(b,0,atGrip,false)),"Local trolley vanished");
            if (!Photo(a,1,atGrip,false).SequenceEqual(Photo(b,1,atGrip,false))) ++staleCarts;
            var arrival=new View(a.Player(1),85);
            if (!Photo(a,1,arrival,true).SequenceEqual(Photo(b,1,arrival,true))) ++staleCarts;
            using (var screen=new GameScreen(canvas))
            {
                foreach (var sim in new[]{a,b})
                    sim.Tick(new[]{new PlayerIntent(121,1,sim.Current.Tick+1){YawDelta=-Math.PI}});
                if (!GuestScreen(screen,a).SequenceEqual(GuestScreen(screen,b))) ++staleCarts;
            }
        }
    }
}
