using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    // One static light map per authored floor. Project the actual furniture
    // triangles toward the south-east. Narrow contact shadows on tabletops
    // are separate so a tinted floor never darkens a nearby cup or flowerpot.
    internal sealed class TowerLighting
    {
        private const int Scale=20;
        private const double Run=4.42, Drift=2.19;
        private FloorMap map;
        private readonly int w,h;
        private readonly byte[] shade,ao,sunlight;
        private readonly int[] baseColor,tiles,pixels;
        private struct Spot
        {
            public V3 At,U,V;
            public double Opacity;
        }
        private readonly List<Spot> contacts=new List<Spot>();

        internal TowerLighting(FloorMap map)
        {
            this.map=map;
            w=(int)(map.Width*Scale);
            h=(int)(map.Depth*Scale);
            shade=new byte[w*h];
            ao=new byte[w*h];
            sunlight=new byte[w*h];
            baseColor=new int[w*h];
            tiles=new int[w*h];
            pixels=new int[w*h];
            WindowLight();
        }

        internal void Begin(FloorMap current)
        {
            map=current;
            Array.Clear(shade,0,shade.Length);
            Array.Clear(ao,0,ao.Length);
            contacts.Clear();
        }

        internal void Stamp(V3 at,V3 u,V3 v,double opacity)
        {
            contacts.Add(new Spot {At=at,U=u,V=v,Opacity=opacity});
        }

        internal void DrawContacts()
        {
            GL.glDepthMask(0);
            foreach (var s in contacts)
            {
                GL.glBegin(GL.Fan);
                GL.glColor4d(.11,.048,.12,s.Opacity);
                GL.glVertex3d(s.At.X,s.At.Y,s.At.Z);
                GL.glColor4d(.20,.083,.15,0);
                for (int i=0;i<=14;i++)
                {
                    double a=i*Math.PI/7;
                    var p=s.At+s.U*Math.Cos(a)+s.V*Math.Sin(a);
                    GL.glVertex3d(p.X,p.Y,p.Z);
                }
                GL.glEnd();
            }
            GL.glDepthMask(1);
        }

        private static void Sort(ref double x,ref double y,ref double u,ref double v)
        {
            if (y<=v) return;
            double temp=x; x=u; u=temp;
            temp=y; y=v; v=temp;
        }

        internal OfficeSection Section;
        internal void Cast(V3 a,V3 b,V3 c)
        {
            if(Section!=null)
            {
                Section.Include(a);
                Section.Include(b);
                Section.Include(c);
            }
            if (a.X>map.MinX+15 && b.X>map.MinX+15 && c.X>map.MinX+15 &&
                a.Z>map.MinY+8 && b.Z>map.MinY+8 && c.Z>map.MinY+8) return;
            double ax=(a.X-map.MinX+Run*a.Y)*Scale, az=(a.Z-map.MinY+Drift*a.Y)*Scale;
            double bx=(b.X-map.MinX+Run*b.Y)*Scale, bz=(b.Z-map.MinY+Drift*b.Y)*Scale;
            double cx=(c.X-map.MinX+Run*c.Y)*Scale, cz=(c.Z-map.MinY+Drift*c.Y)*Scale;
            Sort(ref ax,ref az,ref bx,ref bz);
            Sort(ref bx,ref bz,ref cx,ref cz);
            Sort(ref ax,ref az,ref bx,ref bz);
            int start=Math.Max(0,(int)Math.Ceiling(az)),end=Math.Min(h,(int)Math.Ceiling(cz));
            if (start>=end) return;
            double slope=(cx-ax)/(cz-az);
            for (int j=start;j<end;++j)
            {
                double x=ax+slope*(j-az), y=j<bz ? ax+(bx-ax)*(j-az)/(bz-az) : bx+(cx-bx)*(j-bz)/(cz-bz);
                int left=Math.Max(0,(int)Math.Ceiling(Math.Min(x,y)));
                int right=Math.Min(w,(int)Math.Ceiling(Math.Max(x,y)));
                for (int i=left;i<right;i++) shade[j*w+i]=255;
            }
        }

        private void Occlude(FloorBlock b)
        {
            int l=(int)((b.MinX-map.MinX)*Scale),r=(int)((b.MaxX-map.MinX)*Scale);
            int t=(int)((b.MinY-map.MinY)*Scale),d=(int)((b.MaxY-map.MinY)*Scale);
            for (int j=Math.Max(0,t-Scale);j<Math.Min(h,d+Scale);j++)
            for (int i=Math.Max(0,l-Scale);i<Math.Min(w,r+Scale);i++)
            {
                int dx=Math.Max(0,Math.Max(l-i,i-r)),dz=Math.Max(0,Math.Max(t-j,j-d));
                double dist=Math.Sqrt(dx*dx+dz*dz)/Scale;
                if (dist>=1) continue;
                int index=j*w+i;
                int shadow=(int)(81*(1-dist)*(1-dist)+58*Math.Max(0,1-5*dist));
                if (shadow>ao[index]) ao[index]=(byte)shadow;
            }
        }

        private static double Spill(double u,double v) { return 1/(1+u*u+v*v); }

        private double Stripe(double x,double z)
        {
            double y=Math.Min(x/Run,z/Drift);
            if (y<.39 || y>3.01) return 0;
            bool west=x/Run<z/Drift;
            double u=west ? z-x*(Drift/Run) : x-z*(Run/Drift);
            // Keep the strip of window between the cabins open to the light.
            double at=map.MinX+u;
            if (!west && ((at>map.Delivery.MinX-.2 && at<map.Delivery.MaxX+.2) ||
                (at>map.BlueLift.MinX-.2 && at<map.BlueLift.MaxX+.2))) return 0;
            double v=Math.Abs(u-2*Math.Round(u*.5));
            double blind=(2.958-y)/.091;
            double mask=Math.Min(1,Math.Max(0,(v-.027)*12));
            if (blind>-.4 && blind<5.7)
                mask*=.12+.88*Math.Min(1,Math.Max(0,(Math.Abs(blind-Math.Round(blind))-.13)*5));
            return mask*(west ? 1 : .69);
        }

        private void WindowLight()
        {
            int random=4271;
            double gx=map.Delivery.Center.X,bx=map.BlueLift.Center.X;
            for (int j=0;j<h;++j)
            for (int i=0;i<w;++i)
            {
                int index=j*w+i;
                double x=i/(double)Scale,z=j/(double)Scale;
                double west=Math.Max(0,1-x*.06);
                double sun=Stripe(x,z)*(1-x*.012);
                double green=Spill((x+map.MinX-gx)/.89,(z-3)/1.9);
                double blue=Spill((x+map.MinX-bx)/1.47,(z-3)/1.9);
                double brass=Spill((Math.Abs(x+map.MinX-gx)-1.17)/.15,(z-3)/1.43);
                random=unchecked(random*1664525+1013904223);
                double tone=((random>>26)&3)-1.5+((i/Scale*53+j/Scale*79)%7-3);
                if (i%Scale==0 || j%Scale==0) tone-=8;
                if (i%Scale==1 || j%Scale==1) tone+=4;
                double r=125+47*west+92*brass-35*green-53*blue+tone;
                double g=110+19*west+51*brass+94*green+33*blue+tone;
                double b=128+46*green+104*blue+tone;
                baseColor[index]=OfficeMesh.Rgb(r+.5,g+.5,b+.5);
                sunlight[index]=(byte)(sun*255+.5);
                tiles[index]=unchecked((int)0xff000000)|OfficeMesh.Rgb(r+103*sun,g+57*sun,b+10*sun);
            }
        }

        internal Canvas3D.Texture Bake(Canvas3D canvas)
        {
            foreach (var block in map.Blocks) Occlude(block);
            for (int i=0;i<pixels.Length;i++)
            {
                int blur=0;
                if (sunlight[i]>0 && i>=w && i<pixels.Length-w && i%w!=w-1)
                    blur=4*shade[i]+shade[i-1]+shade[i+1]+shade[i-w]+shade[i+w];
                if (blur==0 && ao[i]==0)
                {
                    pixels[i]=tiles[i];
                    continue;
                }
                double sun=sunlight[i]*(1-blur/2040.0)/255.0;
                double ambient=1-ao[i]/255.0;
                int rgb=baseColor[i];
                pixels[i]=unchecked((int)0xff000000)|OfficeMesh.Rgb(
                    ((rgb>>16)+103*sun)*ambient,((rgb>>8&255)+57*sun)*ambient,((rgb&255)+10*sun)*ambient);
            }
            TintTileFinish(DepartmentArt.For(map.Number).TileTone);
            ApplyExpansionMood(map.Number);
            using (var bitmap=new Bitmap(w,h,PixelFormat.Format32bppArgb))
            {
                var data=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,bitmap.PixelFormat);
                try { Marshal.Copy(pixels,0,data.Scan0,pixels.Length); }
                finally { bitmap.UnlockBits(data); }
                return canvas.Upload(bitmap);
            }
        }

        // Blend the common lobby stone into the department's ceramic finish.
        // Keep the lift thresholds neutral, preserve the window light and
        // shadow detail, and taper each shift to zero at white and black.
        private void TintTileFinish(int tone)
        {
            int dr=(tone>>16)-125,dg=(tone>>8&255)-110,db=(tone&255)-128;
            for(int j=4*Scale;j<h;j++)
            {
                double weight=Math.Min(1,(j-4*Scale)/(4.0*Scale));
                int r=(int)(weight*dr),g=(int)(weight*dg),b=(int)(weight*db);
                for(int i=w*j;i<w*(j+1);i++)
                {
                    int c=pixels[i],x=c>>16&255,y=c>>8&255,z=c&255;
                    x+=r*Math.Min(x,255-x)/128;
                    y+=g*Math.Min(y,255-y)/128;
                    z+=b*Math.Min(z,255-z)/128;
                    pixels[i]=unchecked((int)0xff000000)|(x<<16)|(y<<8)|z;
                }
            }
        }

        private void ApplyExpansionMood(int number)
        {
            if (number!=1 && number!=28 && number!=50) return;
            for (int j=4*Scale;j<h;j++)
            {
                double fade=Math.Min(1,(j-4*Scale)/(4.0*Scale));
                double z=j/(double)Scale;
                for (int i=0;i<w;i++)
                {
                    int idx=j*w+i;
                    int c=pixels[idx],r=c>>16&255,g=c>>8&255,b=c&255;
                    double x=i/(double)Scale+map.MinX;
                    if (number==1)
                    {
                        // Cool subterranean concrete with warm sodium-amber pools and cyan charge glow.
                        var pad=map.Annex.Feature(0);
                        double charge=Spill((x-pad.X)/2.6,(z-pad.Y)/2.6);
                        double lamp=Spill(((x+24)%8-4)/2.2,((z)%8-4)/2.2);
                        r=(int)(r*(1-.14*fade)+26*lamp*fade-14*charge*fade);
                        g=(int)(g*(1-.09*fade)+14*lamp*fade+22*charge*fade);
                        b=(int)(b*(1+.06*fade)+34*charge*fade);
                    }
                    else if (number==28)
                    {
                        // Bright sunlit skylight wash down the central atrium and chute plaza.
                        double sky=Spill((x-12)/9.5,(z-18)/10.5)*fade;
                        r+=(int)(24*sky);
                        g+=(int)(34*sky);
                        b+=(int)(36*sky);
                    }
                    else if (number==50)
                    {
                        // Vivid golden-orange sunset skyline gleam on the rooftop tarmac.
                        double sunset=Math.Max(0,1-(x-map.MinX)*.018)*fade;
                        r+=(int)(28*sunset);
                        g+=(int)(11*sunset);
                        b-=(int)(10*sunset);
                    }
                    pixels[idx]=unchecked((int)0xff000000)|OfficeMesh.Rgb(r,g,b);
                }
            }
        }
    }
}
