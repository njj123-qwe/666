// Build-time vector artwork. No fonts, image files, shell icon cache or network.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class MakeIcon
{
    private static Color C(int rgb) { return Color.FromArgb(unchecked((int)0xff000000) | rgb); }

    private static GraphicsPath Box(int x, int y, int w, int h, int r)
    {
        var p = new GraphicsPath();
        int d = r * 2;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x+w-d, y, d, d, 270, 90);
        p.AddArc(x+w-d, y+h-d, d, d, 0, 90);
        p.AddArc(x, y+h-d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static void Plate(Graphics g, int color, int x, int y, int w, int h, int radius)
    {
        using (var p = Box(x,y,w,h,radius))
        using (var brush = new SolidBrush(C(color))) g.FillPath(brush,p);
    }

    private static void Draw(Graphics g, bool small)
    {
        const int navy = 0x07333e, cream = 0xfff4cd;
        Plate(g,navy,4,4,248,248,59);
        using (var p = Box(9,9,238,232,54))
        using (var light = new LinearGradientBrush(new Point(120,9),new Point(120,240),
            C(0x157c7e),C(0x074154))) g.FillPath(light,p);

        // Raised handle and rubber grip.
        Plate(g,navy,42,61,42,113,18);
        Plate(g,cream,52,68,22,93,10);
        Plate(g,navy,15,51,70,44,21);
        Plate(g,0x68f7d5,24,60,52,24,11);
        if (!small) Plate(g,0xc3ffe8,32,63,34,6,3);

        // An amber clock with two hands, just touching the deck.
        using (var dark = new SolidBrush(C(navy)))
        using (var amber = new SolidBrush(C(0xffb42e)))
        using (var yellow = new SolidBrush(C(0xffcf4b)))
        using (var hands = new Pen(C(navy),small?16:13))
        {
            g.FillEllipse(dark,88,11,140,140);
            g.FillEllipse(amber,98,21,120,120);
            if (!small) g.FillEllipse(yellow,101,21,114,106);
            hands.StartCap = hands.EndCap = LineCap.Round;
            g.DrawLine(hands,158,46,158,81);
            g.DrawLine(hands,158,81,184,96);
            foreach (int x in new[] {78,183})
            {
                g.FillEllipse(dark,x-36,162,72,72);
                using (var tire = new SolidBrush(C(cream))) g.FillEllipse(tire,x-26,172,52,52);
                g.FillEllipse(dark,x-12,186,24,24);
            }
        }

        Plate(g,navy,24,132,212,59,23);
        Plate(g,0x0cc1ae,33,141,194,39,14);
        Plate(g,0x76ffda,33,141,194,small?24:18,9);
        if (!small) Plate(g,0xd7ffdd,53,143,154,5,2);
    }

    // All four resources are 32-bit DIBs with straight alpha and an AND
    // mask for older Windows readers. ICO rows are stored bottom up.
    private static byte[] Frame(int size)
    {
        const int scale = 4;
        using (var image = new Bitmap(size*scale,size*scale,PixelFormat.Format32bppArgb))
        using (var bytes = new MemoryStream())
        using (var file = new BinaryWriter(bytes))
        {
            using (var g = Graphics.FromImage(image))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float zoom = size*scale/256f;
                g.ScaleTransform(zoom, zoom);
                Draw(g,size==16);
            }
            int stride = (size+31)/32 * 4;
            var mask = new byte[size*stride];
            file.Write(40); file.Write(size); file.Write(size*2);
            file.Write((short)1); file.Write((short)32);
            file.Write(0); file.Write(size*size*4);
            for (int i=0;i<4;i++) file.Write(0);
            for (int y=size-1;y>=0;--y)
            for (int x=0;x<size;++x)
            {
                int a=0, b=0, r=0, g=0;
                for (int dy=0;dy<scale;++dy)
                for (int dx=0;dx<scale;++dx)
                {
                    Color c = image.GetPixel(x*scale+dx,y*scale+dy);
                    a+=c.A; b+=c.A*c.B; g+=c.A*c.G; r+=c.A*c.R;
                }
                int divisor = Math.Max(1,a);
                file.Write((byte)(b/divisor)); file.Write((byte)(g/divisor)); file.Write((byte)(r/divisor));
                file.Write((byte)(a/(scale*scale)));
                if (a<scale*scale) mask[(size-1-y)*stride+x/8] |= (byte)(128>>(x%8));
            }
            file.Write(mask);
            return bytes.ToArray();
        }
    }

    public static void Main(string[] args)
    {
        int[] sizes = { 16,32,48,256 };
        using (var output = new BinaryWriter(File.Open(args[0], FileMode.CreateNew, FileAccess.Write)))
        {
            output.Write((short)0); output.Write((short)1); output.Write((short)sizes.Length);
            int offset = 6+16*sizes.Length;
            var frames = new byte[sizes.Length][];
            for (int i=0;i<sizes.Length;++i)
            {
                frames[i] = Frame(sizes[i]);
                output.Write((byte)sizes[i]); output.Write((byte)sizes[i]); output.Write((short)0);
                output.Write((short)1); output.Write((short)32);
                output.Write(frames[i].Length); output.Write(offset);
                offset += frames[i].Length;
            }
            foreach (byte[] frame in frames) output.Write(frame);
        }
    }
}
