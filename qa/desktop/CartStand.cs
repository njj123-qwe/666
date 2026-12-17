using System;

namespace OffDuty.Desktop
{
    // W1 regression subject. Kept only in this test assembly.
    public sealed class CartStand
    {
        private readonly Canvas3D g;
        private readonly Canvas3D.DrawList display;

        public CartStand(Canvas3D canvas)
        {
            g = canvas;
            display = g.Compile(Build);
        }

        private void Build()
        {
            g.Quad(new V3(-18, -.01, -18), new V3(18, -.01, -18), new V3(18, -.01, 18), new V3(-18, -.01, 18), 0xf6d7ab);
            for (int i = -8; i < 7; ++i)
            {
                double d = i * .78;
                g.Quad(new V3(-8, -.008, d - 2), new V3(8, -.008, d + 2), new V3(8, -.008, d + 2.35),
                    new V3(-8, -.008, d - 1.65), 0xfff2d4, .44);
            }
            g.Shadow(.14, -.006, .08, 1.52, 1.36, 0x6a3440, .35);
            g.Rod(new V3(0, -.006, 0), new V3(0, .025, 0), 1.06, 0x126968);
            g.Rod(new V3(0, .025, 0), new V3(0, .047, 0), 1.03, 0xffefcf);
            g.Move(0, .047, 0);
            g.Shadow(.12, .002, 0, .89, .93, 0x583841, .35);
            for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                g.Shadow(i * .317, .003, j * .46, .22, .18, 0x39263d, .64);
            g.Kit("PR_Cart");
        }

        public void Draw(int width, int height, double seconds)
        {
            double angle = .82 * Math.Cos(seconds * .39);
            double distance = Math.Max(2.55, 1.41 * width / height);
            double x = Math.Sin(angle), z = Math.Cos(angle);
            var view = new View(new V3(distance * x - .25 * z, 1.48, distance * z + .25 * x),
                -angle, -Math.Atan(.99 / distance), 64);
            g.World(width, height, view);
            g.Push();
            display.Draw();
            g.Pop();
            g.Ui();
            double unit = Math.Min(width / 1280.0, height / 720.0);
            g.Rect(68 * unit, 52 * unit, 70 * unit, 8 * unit, 0xff722c);
            g.Text("下班了，捞人！", 64 * unit, 64 * unit, Math.Max(20, (int)(48 * unit)), 0x15494f, true);
            g.Text("按 Esc 退出", 66 * unit, height - 79 * unit, Math.Max(14, (int)(22 * unit)), 0x15494f);
        }
    }
}
