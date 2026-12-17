using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class W4LayoutCase
    {
        private static readonly List<string> failures=new List<string>();
        private static void Require(bool good,string reason)
        {
            if(!good) {failures.Add(reason);Console.WriteLine("FAIL "+reason);}
        }

        public static void Run()
        {
            failures.Clear();
            var assets=OfficeAssets.Load();
            using(var window=new OfficeWindow{FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,MinimumSize=Size.Empty})
            using(var surface=new WglSurface(window))
            using(var canvas=new Canvas3D(assets))
            using(var screen=new GameScreen(canvas))
            {
                foreach(var size in new[]{new Size(464,261),new Size(640,360),new Size(720,405),new Size(800,600),
                    new Size(1280,720),new Size(1920,1080),new Size(1920,810)})
                {
                    window.ClientSize=size;
                    var flow=W4InputCase.Make(assets,"layout-"+size.Width+"-"+size.Height);
                    Frame(screen,window,flow,"door");
                    W4InputCase.Press(flow,Keys.Down);
                    W4InputCase.Press(flow,Keys.Down);
                    W4InputCase.Press(flow,Keys.Enter);
                    Frame(screen,window,flow,"settings");
                    W4InputCase.Press(flow,Keys.Escape);
                    W4InputCase.Press(flow,Keys.Up);
                    W4InputCase.Press(flow,Keys.Up);
                    W4InputCase.Press(flow,Keys.Enter);
                    Frame(screen,window,flow,"play");
                    flow.Key(Keys.W,true);flow.Key(Keys.LButton,true);
                    W4InputCase.Wait(flow,13);
                    if(size.Width==1280) Frame(screen,window,flow,"early");
                    flow.Key(Keys.W,false);flow.Key(Keys.LButton,false);
                    W4InputCase.Wait(flow,1);
                    flow.Key(Keys.LButton,true);W4InputCase.Wait(flow,12);
                    flow.Key(Keys.S,true);
                    W4InputCase.Wait(flow,46);
                    flow.Key(Keys.S,false);
                    W4InputCase.Wait(flow,28);
                    Check.That(flow.Session.Simulation.Effects.GestureFor("A")==Gesture.Phone,
                        "Failed to make a real call");
                    Frame(screen,window,flow,"phone");
                    if(size.Width<1000)
                    {
                        W4InputCase.Wait(flow,9000);
                        Frame(screen,window,flow,"late");
                    }
                    Console.WriteLine("Layout {0}x{1} complete",size.Width,size.Height);
                }
                surface.Present();
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            Check.That(failures.Count==0,string.Join(", ",failures));
        }

        private static void Frame(GameScreen screen,OfficeWindow window,GameFlow game,string label)
        {
            var size=window.ClientSize;
            screen.Draw(size.Width,size.Height,game);
            string file="W4-"+label+"-"+size.Width+"x"+size.Height+".png";
            using(var shot=FrameCapture.Read(window,file))
            {
                if(size.Width!=1280) return;
                if(label=="door")
                {
                    int sun=0;
                    for(int x=38;x<185;x++)
                    for(int y=307;y<386;y++)
                    {
                        var c=shot.GetPixel(x,y);
                        if(c.R>=250 && c.G>=236 && c.B>=124 && c.B<=218) ++sun;
                    }
                    Console.WriteLine("Visible setting sun samples "+sun);
                    Require(sun>800,"No visible sunset between blind and potted plant");
                }
                if(label=="play")
                {
                    int keyline=0;
                    for(int x=83;x<106;x++)
                    for(int y=58;y<79;y++)
                    {
                        var c=shot.GetPixel(x,y);
                        if(c.R>174 && c.G>150) ++keyline;
                    }
                    Console.WriteLine("Badge check samples "+keyline);
                    Require(keyline>30,"Checkmark unreadable on badge");
                }
            }
        }
    }
}
