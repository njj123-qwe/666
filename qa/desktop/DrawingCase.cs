using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class DrawingCase
    {
        public static void Run()
        {
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(1280, 720) })
            using (var surface = new WglSurface(window))
            using (var g = new Canvas3D(OfficeAssets.Load()))
            {
                SolidAndGroupedGeometry(window, g);
                LabelsSurviveHudTurnover(window, g);
                BitmapRows(window, g);
                DriverViewports(window, g);
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
        }

        private static void SolidAndGroupedGeometry(OfficeWindow window, Canvas3D g)
        {
            using (var objects = g.Compile(() =>
            {
                g.Oval(-1, 0, -2, .28, .15, .12, 0x00ff00);
                g.Rod(new V3(.4, .2, -2), new V3(1.2, -.2, -2), .058, 0xff00ff);
                g.Rod(new V3(1.5, .2, -2), new V3(1.5, -.2, -2), .058, 0x8080ff);
                g.Shadow(0, -.4, -2, .5, .35, 0, .75);
                g.KitParts("PR_Cart", p => p.Name == "grip_39",
                    v => new V3(v.X, v.Y - .538, v.Z - 1.355), p => 0x00ffff);
            }))
            {
                g.World(1280, 720, new View(new V3(), 0, 0, 90), 0xffffff);
                objects.Draw();
                using (var frame = FrameCapture.Read(window))
                {
                    Color oval = frame.GetPixel(320, 360);
                    Check.That(oval.G >= 110 && oval.R < 10, "Lit ellipsoid missing");
                    Check.That(frame.GetPixel(320, 299).R > 245, "Ellipsoid stretched vertically");
                    Check.That(frame.GetPixel(390, 360).R < 10, "Ellipsoid horizontal radius lost");
                    Check.That(frame.GetPixel(896, 360).G < 10, "Diagonal rod missing");
                    Check.That(frame.GetPixel(1120, 360).R < 185, "Downward rod missing");
                    Check.Near(64, frame.GetPixel(640, 488).R, "Shadow centre opacity", 6);
                    Color grip = frame.GetPixel(640, 200);
                    Check.That(grip.R < 20 && grip.B > 100 && grip.G > 100, "Kit part remap or colour override failed");
                    Check.That(frame.GetPixel(640, 395).R == 255, "Kept excluded kit parts");
                }
            }
            Console.WriteLine("PASS lit ellipsoid, diagonal and downward rods, shadow, custom kit grip");
        }

        private static void LabelsSurviveHudTurnover(OfficeWindow window, Canvas3D g)
        {
            var label = g.Label("下班", 28, true);
            Check.That(object.ReferenceEquals(label, g.Label("下班", 28, true)), "HUD text rebuilt per frame");
            using (var sign = g.MakeLabel("十六楼", 28))
            using (var signList = g.Compile(() => g.Image(sign, 10, 10, sign.Width, sign.Height)))
            {
                for (int i = 0; i < 220; ++i) g.Label(i.ToString(), 16);
                FrameCapture.CheckGl();
                g.World(1280, 720, new View(new V3(), 0, 0, 90), 0);
                g.Ui();
                signList.Draw();
                using (var frame = FrameCapture.Read(window))
                {
                    int white = 0;
                    for (int y = 10; y < 10 + sign.Height; ++y)
                    for (int x = 10; x < 10 + sign.Width; ++x)
                        if (frame.GetPixel(x, y).R > 190) ++white;
                    Check.That(white > 100 && white < sign.Width * sign.Height / 2, "Static sign lost after HUD label turnover");
                }
            }
            Console.WriteLine("PASS cached Chinese HUD, permanent sign still visible after 220 changing labels");
        }

        private static void BitmapRows(OfficeWindow window, Canvas3D g)
        {
            // A GDI surface can have extra row padding or negative stride.
            IntPtr memory = Marshal.AllocHGlobal(32);
            try
            {
                int red = Color.Red.ToArgb(), green = Color.Lime.ToArgb(), blue = Color.Blue.ToArgb();
                Marshal.Copy(new[] { red, red, blue, blue, green, green, blue, blue }, 0, memory, 8);
                foreach (int stride in new[] { 16, -16 })
                using (var image = new Bitmap(2, 2, stride, PixelFormat.Format32bppArgb, IntPtr.Add(memory, stride < 0 ? 16 : 0)))
                using (var texture = g.Upload(image))
                {
                    g.Image(texture, 0, 0, 80, 80);
                    using (var frame = FrameCapture.Read(window))
                    {
                        Check.That(frame.GetPixel(2, 2).ToArgb() == (stride < 0 ? green : red), "Bitmap top row flipped");
                        Check.That(frame.GetPixel(2, 78).ToArgb() == (stride < 0 ? red : green), "Wrong bitmap stride " + stride);
                    }
                }
            }
            finally { Marshal.FreeHGlobal(memory); }
            Console.WriteLine("PASS padded and negative-stride BGRA uploads");
        }

        private static void DriverViewports(OfficeWindow window, Canvas3D g)
        {
            foreach (var size in new[] { new Size(1023, 768), new Size(1680, 720) })
            foreach (int fov in new[] { 75, 105 })
            {
                window.ClientSize = size;
                var camera = new View(new V3(0, 1.55, 0), 0, -.10, fov);
                double grip = HandProjection.GripHeight(fov, (double)size.Width / size.Height);
                g.World(size.Width, size.Height, camera, 0);
                g.Box(0, grip, -.515, .07, .018, .018, 0xffffff);
                using (var frame = FrameCapture.Read(window))
                {
                    PointF projected;
                    Check.That(camera.Project(new V3(0, grip, -.515), size.Width, size.Height, out projected),
                        "Grip not visible at FOV " + fov);
                    Check.That(frame.GetPixel((int)projected.X, (int)projected.Y).R > 110, "Grip projection off after resize");
                }
            }
            Console.WriteLine("PASS actual 1023x768 and 1680x720 driver grip, FOV 75/105");
        }
    }
}
