using System;
using System.Drawing;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class W4Case
    {
        private static OfficeWindow window;
        private static GameScreen screen;
        private static GameFlow game;

        private static Bitmap Frame(string name=null)
        {
            var size=window.ClientSize;
            screen.Draw(size.Width,size.Height,game);
            return FrameCapture.Read(window,name==null?null:"W4-"+name+".png");
        }

        private static void Shot(string name) {using(Frame(name)){}}

        private static int Diff(Bitmap a,Bitmap b,int x,int y,int w,int h)
        {
            int n=0;
            for(int j=y;j<y+h;j+=3)
            for(int i=x;i<x+w;i+=3)
            {
                var c=a.GetPixel(i,j);var d=b.GetPixel(i,j);
                if(Math.Abs(c.R-d.R)+Math.Abs(c.G-d.G)+Math.Abs(c.B-d.B)>50) ++n;
            }
            return n;
        }

        private static void Press(Keys k) { W4InputCase.Press(game,k); }
        private static void Click(int x,int y)
        {
            var s=window.ClientSize;
            game.Pointer(x,y,s.Width,s.Height);
            game.Click(true,x,y,s.Width,s.Height);
            game.Click(false,x,y,s.Width,s.Height);
        }

        public static void Run()
        {
            var assets=OfficeAssets.Load();
            using(window=new OfficeWindow{FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,ClientSize=new Size(1280,720)})
            using(var surface=new WglSurface(window))
            using(var canvas=new Canvas3D(assets))
            using(screen=new GameScreen(canvas))
            {
                FrameCapture.CheckContext();
                game=W4InputCase.Make(assets,"visual");
                using(var closed=Frame("door"))
                {
                    W4InputCase.Wait(game,64);
                    using(var later=Frame())
                    {
                        int n=Diff(closed,later,640,40,520,610);
                        Console.WriteLine("Door movement {0}",n);
                        Check.That(n>5,"Lifeless doorway");
                    }
                    Press(Keys.Down);
                    using(var focused=Frame("menu-focus"))
                        Check.That(Diff(closed,focused,112,400,452,220)>500,"Keyboard focus invisible");
                    Click(233,601);
                    Check.That(game.Page==GamePage.Settings,"Settings click missed");
                    Shot("settings");
                    game.Click(true,680,159,1280,720);
                    game.Pointer(818,159,1280,720);game.Click(false,818,159,1280,720);
                    Check.That(game.Settings.HorizontalFov==105,"FOV drag missed maximum");
                    Click(434,578);
                    Check.That(game.Settings.HorizontalFov==85,"Reset failed");
                    Click(824,578);
                    Check.That(game.Page==GamePage.Door,"Cannot return");
                    Click(281,462);
                    Check.That(game.Playing,"Start click missed");
                    using(var first=Frame("entry"))
                    {
                        Check.That(Diff(closed,first,80,40,1120,620)>49000,"Door did not hide roster or room");
                        using(var redraw=Frame())
                            Check.That(Diff(first,redraw,0,0,1280,720)==0,"Redraw changed frozen gameplay");
                        var sim=game.Session.Simulation;
                        using(var room=new OfficeScene(canvas))
                        using(var cast=new OfficeCast(canvas))
                        {
                            var pose=room.Draw(1280,720,sim,new View(sim.Player(0),85),0);
                            cast.Draw(sim,pose,0);
                            using(var plain=FrameCapture.Read(window))
                            {
                                int goal=Diff(plain,first,28,12,292,126);
                                int timer=Diff(plain,first,966,12,290,126);
                                int aim=Diff(plain,first,610,330,60,60);
                                int lesson=Diff(plain,first,370,540,540,170);
                                Console.WriteLine("HUD goal {0}, timer {1}, aim {2}, lesson {3}",goal,timer,aim,lesson);
                                Check.That(goal>420 && timer>320 && aim>2 && lesson>240,"HUD or opening lesson missing");
                                Check.That(Diff(plain,first,345,249,156,165)<13,"Covered first face");
                                Check.That(Diff(plain,first,935,206,173,164)<13,"Covered exit");
                            }
                        }
                    }
                    Press(Keys.Escape); Shot("pause"); Press(Keys.Escape);
                    Rides();
                    using(var fresh=Frame("door-after"))
                        Check.That(Diff(closed,fresh,0,0,1280,720)==0,"Previous shift visible at door");
                }
                surface.Present();
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
        }

        private static void Rides()
        {
            foreach(var kind in new[]{"M","T","W"})
            {
                Check.That(game.Session.Shift.Hazard==kind,"Unexpected draw");
                new W4Ride(game,delegate(string id) {
                    if(id=="rail")
                    {
                        using(var frame=Frame(kind+"-rail"))
                        {
                            int bright=0;
                            for(int x=1010;x<1216;x++)
                            for(int y=109;y<163;y++)
                            {
                                var c=frame.GetPixel(x,y);
                                if(c.G>180 && (c.R<175 && c.B>223 || c.R>230 && c.B<105)) ++bright;
                            }
                            Console.WriteLine("Gear mark {0} bright samples {1}",kind,bright);
                            Check.That(bright>55,"No gear information by timer when pointing at rail");
                        }
                        return;
                    }
                    if(kind=="M" || id=="train" || id=="wax" || id=="stopped" || kind=="T" && id=="seat")
                        Shot(kind+"-"+id);
                }).Play();
                W4InputCase.Wait(game,20);
                Shot("results-"+kind);
                if(kind=="W") Press(Keys.Escape);
                else {Press(Keys.Enter);W4InputCase.Wait(game,15);}
            }
        }
    }
}
