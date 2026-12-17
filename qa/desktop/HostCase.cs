using System;
using System.Drawing;
using System.Windows.Forms;

namespace OffDuty.Desktop.Tests
{
    internal static class HostCase
    {
        public static void Run()
        {
            VerifyClock();
            using (var window = new OfficeWindow())
            {
                Rectangle work = Screen.PrimaryScreen.WorkingArea;
                Check.That(window.Width <= work.Width && window.Height <= work.Height, "Initial window exceeds working area");
                window.Attach(OfficeAssets.Load());
                FrameCapture.CheckContext();
                var close = Message.Create(window.Handle, 0x100, (IntPtr)Keys.Escape, IntPtr.Zero);
                Check.That(!window.Visible && !window.ContainsFocus && !window.Capture, "Hidden host captured input");
                Check.That(window.PreProcessMessage(ref close) && !window.IsHandleCreated,
                    "ESC did not close the game window");
            }
            FrameCapture.CheckReleased();
            Console.WriteLine("PASS hidden window lifetime, work area, no focus/capture, ESC shutdown");
        }

        private static void VerifyClock()
        {
            var clock = new FrameClock();
            foreach (int frequency in new[] { 24, 60, 144 })
            {
                TimeSpan previous = TimeSpan.Zero;
                int steps = 0;
                for (int i = 1; i <= frequency; ++i)
                {
                    var now = TimeSpan.FromTicks(i * TimeSpan.TicksPerSecond / frequency);
                    steps += clock.Advance(now - previous);
                    previous = now;
                }
                Check.That(steps == 50, "Lost logic ticks at " + frequency + " frames per second");
            }
            Check.That(clock.Advance(TimeSpan.FromSeconds(20)) == 5, "Long frame must cap catch-up");
            Check.That(clock.Advance(TimeSpan.FromMilliseconds(10)) == 0, "Backlog escaped into next frame");
            Check.Near(.5, clock.Fraction, "Half tick interpolation");
            clock.Reset();
            Check.That(clock.Advance(TimeSpan.FromMilliseconds(19)) == 0, "Stale remainder after reactivation");
            Console.WriteLine("PASS 24/60/144 presentations produce 50 simulation ticks per second, long-frame cap, reset");
        }
    }
}
