using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OffDuty.Desktop.Tests
{
    // Shared by both generations of the installed-player timing probe.
    internal static class FrameStatistics
    {
        internal static double Median(IList<double> sorted)
        {
            int n=sorted.Count;
            if (n==0) throw new ArgumentException("Expected at least one frame","sorted");
            return (sorted[(n-1)/2]+sorted[n/2])*.5;
        }
    }

    // WGL GL_BACK before SwapBuffers. Never reads the desktop or a visible window.
    internal static class FrameCapture
    {
        [DllImport("opengl32")] private static extern void glReadBuffer(uint buffer);
        [DllImport("opengl32")] private static extern void glReadPixels(int x, int y, int width, int height, uint format, uint type, IntPtr data);
        [DllImport("opengl32")] private static extern uint glGetError();
        [DllImport("opengl32")] private static extern IntPtr glGetString(uint name);
        [DllImport("opengl32")] private static extern IntPtr wglGetCurrentContext();

        public static void CheckContext()
        {
            Check.That(wglGetCurrentContext() != IntPtr.Zero, "A hidden window needs a current WGL context");
            Console.WriteLine("GPU " + Marshal.PtrToStringAnsi(glGetString(0x1f01)) + " / GL " + Marshal.PtrToStringAnsi(glGetString(0x1f02)));
        }

        public static void CheckReleased()
        {
            Check.That(wglGetCurrentContext() == IntPtr.Zero, "Window closed with a WGL context still current");
        }

        public static void CheckGl()
        {
            uint err = glGetError();
            Check.That(err == 0, "GL error 0x" + err.ToString("x"));
        }

        // A projected sky pixel can have exactly the clear colour. Check depth
        // rather than mistaking such a pixel for a hole in the scene.
        public static int Uncovered(Form window)
        {
            Check.That(!window.Visible && !window.ContainsFocus,"Only inspect private GL surfaces");
            Size size = window.ClientSize;
            int n = 0;
            var depth = new float[size.Width*size.Height];
            var pin = GCHandle.Alloc(depth,GCHandleType.Pinned);
            try
            {
                glReadPixels(0,0,size.Width,size.Height,0x1902,0x1406,pin.AddrOfPinnedObject());
                CheckGl();
                for (int i=0; i<depth.Length; ++i) if (depth[i]>=1) ++n;
            }
            finally { pin.Free(); }
            return n;
        }

        public static Bitmap Read(Form window, string name = null)
        {
            Check.That(!window.Visible && !window.ContainsFocus, "Must capture inside a private hidden window");
            CheckGl();
            Size size = window.ClientSize;
            var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb);
            try
            {
                var pixels = bitmap.LockBits(new Rectangle(Point.Empty, size), ImageLockMode.WriteOnly, bitmap.PixelFormat);
                try
                {
                    glReadBuffer(0x0405); // GL_BACK
                    glReadPixels(0, 0, size.Width, size.Height, 0x80e0, 0x1401, pixels.Scan0); // BGR, unsigned byte
                }
                finally { bitmap.UnlockBits(pixels); }
                CheckGl();
                bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);
                if (name != null) bitmap.Save(name, ImageFormat.Png);
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }
    }
}
