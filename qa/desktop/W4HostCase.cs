using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OffDuty.Desktop.Tests
{
    internal static class W4HostCase
    {
        [DllImport("user32",CharSet=CharSet.Unicode)]
        private static extern bool PostMessage(IntPtr window,int code,IntPtr key,IntPtr flags);

        private static void AltRelease(OfficeWindow window)
        {
            var game=window.Game;
            var sim=game.Session.Simulation;
            var start=sim.Player(0);
            Down(window,Keys.W);
            Down(window,Keys.Space);
            W4InputCase.Wait(game,4);
            var moved=sim.Player(0);
            Check.That(game.Brake && moved.Position.DistanceTo(start.Position)>.3,"W or brake was not pressed");
            Check.That(!window.Visible && !window.ContainsFocus,"Cannot queue input outside the hidden test host");
            foreach(var key in new[]{Keys.W,Keys.Space})
            {
                var flags=new IntPtr(unchecked((int)0xe0000001));
                Check.That(PostMessage(window.Handle,0x105,(IntPtr)key,flags),"Could not queue WM_SYSKEYUP");
            }
            Application.DoEvents();
            W4InputCase.Wait(game,4);
            double distance=sim.Player(0).Position.DistanceTo(moved.Position);
            Console.WriteLine("Alt release: drift {0:F3}m, brake {1}",distance,game.Brake);
            Check.That(distance<.00001 && !game.Brake,"Alt release left a direction or brake held");
            var sys=Message.Create(window.Handle,0x105,(IntPtr)Keys.Space,IntPtr.Zero);
            Check.That(!window.PreProcessMessage(ref sys),"Game swallowed a system key message");
            Down(window,Keys.W);
            Down(window,Keys.Space);
            W4InputCase.Wait(game,1);
            Check.That(game.Brake && sim.Player(0).Position.DistanceTo(moved.Position)>.08,
                "W or brake could not be pressed again");
        }

        private static bool Down(OfficeWindow window, Keys key)
        {
            var message = Message.Create(window.Handle, 0x100, (IntPtr)key, IntPtr.Zero);
            return window.PreProcessMessage(ref message);
        }

        public static void Run()
        {
            using (var window = new OfficeWindow())
            {
                window.Attach(OfficeAssets.Load());
                // Feed only this hidden window. Never activate, inject global input or acquire the desktop.
                Down(window, Keys.Enter);
                Down(window, Keys.Escape);
                Check.That(window.IsHandleCreated, "Escape closed the game instead of pausing after Enter");
                Check.That(!window.Visible && !window.ContainsFocus && !window.Capture, "Hidden game captured input");
                Check.That(window.Game.Session.Paused, "Escape did not reach actual session");
                var up=Message.Create(window.Handle,0x101,(IntPtr)Keys.Escape,IntPtr.Zero);
                window.PreProcessMessage(ref up);
                Down(window, Keys.Escape);
                Check.That(window.Game.Playing && !window.Capture,"Could not resume without capture in hidden host");
                // A user dragging the frame resizes the outer window.
                window.Size=new Size(320,180);
                Console.WriteLine("Minimum {0}, actual outer {1} client {2}",window.MinimumSize,window.Size,window.ClientSize);
                Check.That(window.ClientSize.Width>=720 && window.ClientSize.Height>=405,
                    "Interactive window could shrink below a readable menu");
                window.ClientSize=new Size(1024,640);
                window.Render();
                using(var frame=FrameCapture.Read(window,"W4-hidden-host.png"))
                {
                    int gold=0;
                    for(int y=34;y<93;y++)
                    for(int x=51;x<112;x++)
                    {
                        var c=frame.GetPixel(x,y);
                        if(c.R>210 && c.G>150 && c.B<120) ++gold;
                    }
                    Console.WriteLine("Resized delivery badge pixels "+gold);
                    Check.That(gold>1100,"Host did not present game HUD after Enter and resize");
                }
                AltRelease(window);
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
            Console.WriteLine("PASS hidden window opens and pauses without stealing focus, releases its context");
        }
    }
}
