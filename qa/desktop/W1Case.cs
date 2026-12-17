using System;
using System.Drawing;
using System.Windows.Forms;
using OffDuty.Play;

namespace OffDuty.Desktop.Tests
{
    internal static class W1Case
    {
        public static void Run()
        {
            VerifyProjection();
            var assets = OfficeAssets.Load();
            for (int i = 0; i < 2; ++i)
            {
                using (var window = new OfficeWindow { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, ClientSize = new Size(1280, 720) })
                using (var surface = new WglSurface(window))
                using (var canvas = new Canvas3D(assets))
                {
                    FrameCapture.CheckContext();
                    Check.That(surface.DepthBits >= 24 && surface.ColorBits >= 32, "Insufficient pixel precision");
                    Console.WriteLine("WGL depth " + surface.DepthBits + " color " + surface.ColorBits);
                    VerifyLayers(window, canvas);
                    VerifyStand(window, surface, canvas, i);
                    surface.Present();
                    FrameCapture.CheckGl();
                }
                FrameCapture.CheckReleased();
            }
        }

        private static void VerifyStand(OfficeWindow window, WglSurface surface, Canvas3D g, int run)
        {
            var stand = new CartStand(g);
            int prior = 0;
            foreach (var size in new[] { new Size(1280, 720), new Size(1920, 1080) })
            {
                window.ClientSize = size;
                Check.That(window.ClientSize == size, "Window did not resize to " + size);
                stand.Draw(size.Width, size.Height, size.Width == 1280 ? 0 : 8);
                string path = "W1-cart-" + run + "-" + size.Width + ".png";
                using (var frame = FrameCapture.Read(window, path))
                {
                    int teal = 0, orange = 0, ink = 0;
                    double centre = 0;
                    for (int j = 0; j < 360; ++j)
                    for (int i = 0; i < 640; ++i)
                    {
                        var c = frame.GetPixel(i * (size.Width / 640), j * (size.Height / 360));
                        if (j < 70 && i < 250 && c.R < 60 && c.G < 100 && c.B < 120) ++ink;
                        if (i < 145 || i > 500 || j < 55 || j > 318) continue;
                        if (c.R < 45 && c.G > 75 && c.B > 70) { ++teal; centre += i; }
                        if (c.R > 175 && c.G < 162 && c.B < 72) ++orange;
                    }
                    Console.WriteLine(path + " teal=" + teal + " orange=" + orange + " title=" + ink + " X=" + centre / teal);
                    Check.That(teal > 500 && orange > 90, "Real coloured kit geometry is missing");
                    Check.That(ink > 140, "Expected dark Chinese title over the warm background");
                    for (int j = 33; j < 65; ++j)
                    for (int i = 187; i < 204; ++i)
                        Check.That(frame.GetPixel(i * (size.Width / 640), j * (size.Height / 360)).R > 210,
                            "Handle intrudes on the title");
                    if (prior != 0) Check.That(Math.Abs(centre / teal - prior) > 3, "Second camera did not move");
                    prior = (int)(centre / teal);
                }
                surface.Present();
            }
        }

        private static void VerifyProjection()
        {
            PointF point;
            var view = new View(V3.At(new PlanPoint(12, 14), 1.55), -28 * Math.PI / 180, -.1, 85);
            Check.That(view.Project(new V3(10, 1.34, 12), 1280, 720, out point), "A hidden at spawn");
            Check.Near(428, point.X, "Coworker screen X", 2);
            Check.Near(344, point.Y, "Coworker screen Y", 2);
            Check.That(view.Project(new V3(12, 1.9, 3.15), 1280, 720, out point), "Lift hidden at spawn");
            Check.Near(1015, point.X, "Lift screen X", 2);
            Check.Near(264, point.Y, "Lift screen Y", 2);
            Check.That(!view.Project(new V3(12, 1.55, 16), 1280, 720, out point), "Behind-camera point visible");
            view = new View(new V3(0, 1.55, 0), Math.PI / 2, -.1, 85);
            double grip = HandProjection.GripHeight(85, 16.0 / 9);
            Check.That(view.Project(new V3(.515, grip, 0), 1920, 1080, out point), "East-facing grip disappeared");
            Check.Near(960, point.X, "East-bearing horizontal centre");
            Check.Near(972, point.Y, "Grip height inconsistent");
            Console.WriteLine("PASS projection of coworker, lift, east-facing grip, occluded behind camera");
        }

        private static void Pixel(Bitmap frame, int x, int y, int rgb, string purpose)
        {
            var c = frame.GetPixel(x, y);
            Check.That(Math.Abs(c.R - (rgb >> 16)) <= 3 && Math.Abs(c.G - ((rgb >> 8) & 255)) <= 3
                && Math.Abs(c.B - (rgb & 255)) <= 3, purpose + ": " + c + " expected #" + rgb.ToString("x6"));
        }

        private static void VerifyLayers(OfficeWindow window, Canvas3D g)
        {
            var v = new View(new V3(0, 0, 0), 0, 0, 90);
            g.World(1280, 720, v, 0x24324c);
            g.Quad(new V3(-.5, .5, -2), new V3(.5, .5, -2), new V3(.5, -.5, -2), new V3(-.5, -.5, -2), 0xff0000);
            g.Quad(new V3(-2, 2, -4), new V3(2, 2, -4), new V3(2, -2, -4), new V3(-2, -2, -4), 0x00ff00);
            g.Triangle(new V3(.05, .2, -1), new V3(.22, .2, -1), new V3(.12, -.2, -1), 0x0000ff, .5);
            const int overlapX = 691, overlapY = 323;
            using (var before = FrameCapture.Read(window))
                Pixel(before, overlapX, overlapY, 0x800080, "Depth probe must hit the half-opacity triangle");
            g.Triangle(new V3(.06, .12, -1.5), new V3(.14, .12, -1.5), new V3(.10, 0, -1.5), 0xffffff);
            g.Gradient(new V3(-1.9, 1, -2), new V3(-1.2, 1, -2), new V3(-1.2, -1, -2), new V3(-1.9, -1, -2),
                0xff0000, 0xff0000, 0x0000ff, 0x0000ff);
            using (var image = FrameCapture.Read(window))
            {
                Pixel(image, 640, 360, 0xff0000, "Near red must occlude far green");
                Pixel(image, 890, 360, 0x00ff00, "Far green missing");
                Pixel(image, 720, 360, 0x800080, "Half-opacity triangle");
                Pixel(image, overlapX, overlapY, 0xffffff, "Transparent triangle wrote depth");
                Pixel(image, 120, 200, 0xbf0040, "RGB gradient top");
                Pixel(image, 120, 520, 0x4000bf, "RGB gradient bottom");
            }
            g.Hands(90);
            g.Push();
            g.Move(-.8, 0, -3);
            g.Face(Math.PI / 2);
            g.Scale(1, .6, 2);
            g.Move(0, 0, .4);
            g.RotateY(-Math.PI / 2);
            g.Triangle(new V3(-.1, .2, 0), new V3(.1, .2, 0), new V3(0, -.2, 0), 0xfedcba);
            g.Pop();
            g.Ui();
            g.Rect(0, 0, 52, 52, 0x126e4b);
            using (var source = new Bitmap(2, 2))
            {
                source.SetPixel(0, 0, Color.Red);
                source.SetPixel(1, 0, Color.Blue);
                source.SetPixel(0, 1, Color.Lime);
                using (var icon = g.Upload(source)) g.Image(icon, 0, 0, 52, 52);
            }
            using (var image = FrameCapture.Read(window))
            {
                Pixel(image, 640, 360, 0xfedcba, "First-person depth or transform stack");
                Pixel(image, 4, 4, 0xff0000, "Texture top-left");
                Pixel(image, 47, 4, 0x0000ff, "Texture top-right");
                Pixel(image, 4, 47, 0x00ff00, "Texture lower-left");
                Pixel(image, 47, 47, 0x126e4b, "Transparent icon lower-right must show UI beneath");
            }
            // Same east-facing grip as the analytic projection, now verified on the GPU.
            var east = new View(new V3(0, 1.55, 0), Math.PI / 2, -.1, 85);
            double grip = HandProjection.GripHeight(85, 16.0 / 9);
            g.World(1280, 720, east, 0x26374d);
            g.Box(.515, grip, 0, .03, .03, .03, 0xff2000);
            using (var image = FrameCapture.Read(window))
            {
                Pixel(image, 4, 4, 0x26374d, "World reset after UI");
                Check.That(image.GetPixel(640, 648).R > 110, "3D grip does not match projection");
            }
            Console.WriteLine("PASS 14 pixel checks: depth, colour, blend, gradient, transform, UI, alpha, east-bearing grip");
        }
    }
}
