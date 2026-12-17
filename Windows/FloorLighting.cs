using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    // One light map for the whole floor. Cast the actual static mesh towards the
    // south-east. A small separable blur softens the penumbra before upload.
    internal sealed class FloorLighting
    {
        private const int Scale = 64, W = 24 * Scale, H = 16 * Scale;
        private readonly byte[] shade = new byte[W*H];
        private readonly byte[] contact = new byte[W*H];
        private struct Spot
        {
            public V3 At, U, V;
            public double Weight;
        }
        private readonly List<Spot> spots = new List<Spot>();

        internal void Stamp(V3 position, V3 u, V3 v, double opacity)
        {
            spots.Add(new Spot { At=position, U=u, V=v, Weight=opacity });
        }

        internal void DrawContacts()
        {
            GL.glDepthMask(0);
            GL.glBegin(GL.Triangles);
            foreach (var s in spots)
            {
                var previous = s.At+s.U;
                for (int i=1; i<=16; ++i)
                {
                    double angle = i*Math.PI/8;
                    var next = s.At+s.U*Math.Cos(angle)+s.V*Math.Sin(angle);
                    GL.glColor4d(.143,.064,.116,s.Weight);
                    GL.glVertex3d(s.At.X,s.At.Y,s.At.Z);
                    GL.glColor4d(.23,.092,.153,0);
                    GL.glVertex3d(previous.X,previous.Y,previous.Z);
                    GL.glVertex3d(next.X,next.Y,next.Z);
                    previous=next;
                }
            }
            GL.glEnd();
            GL.glDepthMask(1);
        }

        public void Cast(V3 a, V3 b, V3 c)
        {
            double ax = (a.X + a.Y*4.12)*Scale, ay = (a.Z + a.Y*2.09)*Scale;
            double bx = (b.X + b.Y*4.12)*Scale, by = (b.Z + b.Y*2.09)*Scale;
            double cx = (c.X + c.Y*4.12)*Scale, cy = (c.Z + c.Y*2.09)*Scale;
            if (ay > by) { Swap(ref ay,ref by); Swap(ref ax,ref bx); }
            if (by > cy) { Swap(ref by,ref cy); Swap(ref bx,ref cx); }
            if (ay > by) { Swap(ref ay,ref by); Swap(ref ax,ref bx); }
            int top = Math.Max(0, (int)Math.Ceiling(ay)), end = Math.Min(H, (int)Math.Ceiling(cy));
            if (top >= end) return;
            double slope = (cx-ax)/(cy-ay);
            for (int j=top; j<end; ++j)
            {
                double left = ax+(j-ay)*slope;
                double right = j < by ? ax+(j-ay)*(bx-ax)/(by-ay) : bx+(j-by)*(cx-bx)/(cy-by);
                int start = Math.Max(0,(int)Math.Ceiling(Math.Min(left,right)));
                int stop = Math.Min(W,(int)Math.Ceiling(Math.Max(left,right)));
                int row = j*W;
                for (int i=start; i<stop; ++i) shade[row+i] = 255;
            }
        }

        private static void Swap(ref double a, ref double b) { double t = a; a = b; b = t; }

        private void Contact(FloorBlock b)
        {
            int l = (int)(b.MinX*Scale), r = (int)(b.MaxX*Scale);
            int t = (int)(b.MinY*Scale), d = (int)(b.MaxY*Scale);
            for (int j=Math.Max(0,t-Scale); j<Math.Min(d+Scale,H); ++j)
            for (int i=Math.Max(0,l-Scale); i<Math.Min(r+Scale,W); ++i)
            {
                double dx = Math.Max(0,Math.Max(l-i,i-r)), dz = Math.Max(0,Math.Max(t-j,j-d));
                double dist = Math.Sqrt(dx*dx+dz*dz)/Scale;
                double falloff = Math.Max(0,1-dist);
                double ambient = b.Kind == BlockKind.Wall ? .48 : .39;
                double a = ambient * falloff * falloff;
                if (dist < .14) a += .15*(1-dist/.14);
                contact[j*W+i] = Math.Max(contact[j*W+i], (byte)(255*a));
            }
        }

        private static void Blur(byte[] source, byte[] target, int width, int height, int step, int stride, int radius)
        {
            for (int j=0; j<height; ++j)
            {
                int row = j*stride, sum = 0;
                for (int i=-radius; i<=radius; ++i) sum += source[row+Math.Max(0,i)*step];
                for (int i=0; i<width; ++i)
                {
                    target[row+i*step] = (byte)(sum/(2*radius+1));
                    sum -= source[row+Math.Max(0,i-radius)*step];
                    sum += source[row+Math.Min(width-1,i+radius+1)*step];
                }
            }
        }

        private static double Glow(double x, double z, double w, double d)
        {
            return 1/(1+x*x/(w*w)+z*z/(d*d));
        }

        private static double Ramp(double x) { return Math.Min(1, Math.Max(0,x)); }

        private static double Window(double x, double z)
        {
            double height = Math.Min(x/4.12,z/2.09);
            if (height<.41 || height>3.03) return 0;
            bool west = x/4.12<z/2.09;
            double along = west ? 16-z+x*(2.09/4.12) : x-z*(4.12/2.09);
            double beam = 2*Math.Abs(along*.5-Math.Round(along*.5));
            double mask = Ramp((height-.41)*14)*Ramp((3.03-height)*14)*(.2+.8*Ramp((beam-.02)*13));
            int pane = (int)(along*.5);
            int count = west ? 6+(pane%3) : 5+(pane%2);
            double row = (2.958-height)/.091;
            if (row>-.5 && row<count-.5)
                mask *= .16+.84*Ramp((Math.Abs(row-Math.Round(row))-.15)*4);
            return west ? mask : .71*mask;
        }

        public Canvas3D.Texture Bake(Canvas3D g)
        {
            foreach (var b in OfficeLayout.Blocks) Contact(b);
            var temp = new byte[W*H];
            for (int n=0; n<2; ++n)
            {
                Blur(shade,temp,W,H,1,W,2);
                Blur(temp,shade,H,W,W,1,2);
            }
            int[] pixels = new int[W*H];
            int random = 7635;
            for (int j=0; j<H; ++j)
            for (int i=0; i<W; ++i)
            {
                int index = j*W+i;
                double x = i/(double)Scale, z = j/(double)Scale;
                double ambient = 1-contact[index]/255.0;
                double west = Math.Max(0,1-x*.065);
                double sun = (1-shade[index]/255.0)*Window(x,z)*Math.Max(0,1-x*.015);
                random = unchecked(random*1664525 + 1013904223);
                double tone = ((random>>26)&7)-3.5 + (((i/Scale)*53 + (j/Scale)*79)%7 - 3);
                double seam = i%Scale==0 || j%Scale==0 ? -11 : (i%Scale==1 || j%Scale==1 ? 5 : 0);
                double spill = Glow(x-12,z-3,.9,2.1);
                double brass = Glow(Math.Abs(x-12)-1.2,z-3,.19,1.9);
                double r = 118 + 56*west + 111*sun + 95*brass - 25*spill;
                double green = 102 + 20*west + 62*sun + 51*brass + 85*spill;
                double blue = 117 + 5*west + 13*sun + 65*spill;
                int rgb = OfficeMesh.Rgb(ambient*(r+tone+seam),ambient*(green+tone+seam),ambient*(blue+tone+seam));
                pixels[index] = unchecked((int)0xff000000) | rgb;
            }
            using (var bitmap = new Bitmap(W,H,PixelFormat.Format32bppArgb))
            {
                var data = bitmap.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,bitmap.PixelFormat);
                try { Marshal.Copy(pixels,0,data.Scan0,pixels.Length); }
                finally { bitmap.UnlockBits(data); }
                return g.Upload(bitmap);
            }
        }
    }

    public sealed partial class Canvas3D
    {
        // Unlike decals this is a solid floor, including over the mirrored light fixtures.
        internal void Floor(Texture texture, double opacity)
        {
            GL.glEnable(GL.Texture);
            GL.glBindTexture(GL.Texture, texture.Id);
            Tint(0xffffff,opacity);
            GL.glBegin(GL.Quads);
            GL.glTexCoord2d(0,0); GL.glVertex3d(0,0,0);
            GL.glTexCoord2d(1,0); GL.glVertex3d(OfficeLayout.Width,0,0);
            GL.glTexCoord2d(1,1); GL.glVertex3d(OfficeLayout.Width,0,OfficeLayout.Depth);
            GL.glTexCoord2d(0,1); GL.glVertex3d(0,0,OfficeLayout.Depth);
            GL.glEnd();
            GL.glDisable(GL.Texture);
        }
    }
}
