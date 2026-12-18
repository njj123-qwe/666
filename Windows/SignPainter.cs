using System;
using System.Drawing;

namespace OffDuty.Desktop
{
    // Geometry and cached type, in design units. Labels are rasterized by the
    // system at the final physical pixel size, including after a monitor move.
    internal class SignPainter
    {
        internal readonly Canvas3D G;
        internal double Scale {get;private set;}
        internal double W {get{return G.Width/Scale;}}
        internal double H {get{return G.Height/Scale;}}
        internal const int Ink=0x10363d, Deep=0x0b2530, Paper=0xfff2d2, White=0xfffdf0;
        internal const int Gold=0xffc749, Orange=0xff7a25, Green=0x73ffc2, Teal=0x10877c;
        internal const int Red=0xf45547, Blue=0x7be6ff;
        internal static readonly int[] CrewColors={Gold,0x74edc1,0x92deff,0xffaa8b};

        internal SignPainter(Canvas3D g) { G=g; }

        internal static string Department(int number) { return Loc.FloorTitle(number); }

        internal void Glass(double x,double y,double w,double h,int fill=Deep,double radius=12,double alpha=.84,int rim=0)
        {
            Box(x,y+2,w,h,0x05141c,radius,.28*alpha);
            Box(x,y,w,h,fill,radius,alpha);
            if(rim!=0) Box(x+radius*.55,y+1,Math.Max(0,w-radius*1.1),2,rim,1,.72*alpha);
        }

        internal void Begin(double scale)
        {
            Scale=scale;
            G.Ui();
            G.Scale(scale,scale,1);
        }

        internal void At(double x,double y,double rotation=0,double zoom=1)
        {
            G.Push(); G.Move(x,y,0);
            if(rotation!=0) G.RotateZ(rotation);
            if(zoom!=1) G.Scale(zoom,zoom,1);
        }
        internal void Back() { G.Pop(); }

        internal double Width(string text,double size,bool bold=true)
        {
            if(string.IsNullOrEmpty(text)) return 0;
            int px=Pixels(size);
            if(!ContainsDigit(text)) return G.Label(text,px,bold).Width/Scale;
            double advance;
            int height;
            MeasureSegmented(text,px,bold,out advance,out height);
            return (advance+4)/Scale;
        }

        private int Pixels(double size) { return (int)Math.Max(9,Math.Round(size*Scale)); }

        private static bool ContainsDigit(string text)
        {
            for(int i=0;i<text.Length;++i)
                if(text[i]>='0' && text[i]<='9') return true;
            return false;
        }

        private static bool IsNumericGlyph(string text,int i)
        {
            char c=text[i];
            if(c>='0' && c<='9') return true;
            if(c=='.' || c==':' || c=='%')
            {
                bool prev=i>0 && text[i-1]>='0' && text[i-1]<='9';
                bool next=i+1<text.Length && text[i+1]>='0' && text[i+1]<='9';
                if(c=='%') return prev;
                return prev && next;
            }
            return false;
        }

        private void MeasureSegmented(string text,int px,bool bold,out double advance,out int height)
        {
            advance=0;
            height=px+4;
            int i=0, n=text.Length;
            while(i<n)
            {
                if(IsNumericGlyph(text,i))
                {
                    var g=G.Glyph(text[i],px,bold);
                    advance+=g.Advance;
                    if(g.Height>height) height=g.Height;
                    ++i;
                    continue;
                }
                int start=i;
                while(i<n && !IsNumericGlyph(text,i)) ++i;
                var seg=G.Label(text.Substring(start,i-start),px,bold);
                advance+=seg.Advance;
                if(seg.Height>height) height=seg.Height;
            }
        }

        internal void Type(string text,double x,double y,double size,int color=Ink,double align=.5,
            bool bold=true,double alpha=1,double limit=0,bool shadow=false)
        {
            if(string.IsNullOrEmpty(text)) return;
            int px=Pixels(size);
            if(!ContainsDigit(text))
            {
                var t=G.Label(text,px,bold);
                double shrink=limit>0 ? Math.Min(1,limit*Scale/t.Width) : 1;
                double width=t.Width*shrink;
                double height=t.Height*shrink;
                double dx=Math.Round(x*Scale-align*width)/Scale;
                double dy=Math.Round(y*Scale-.5*height)/Scale;
                if(shadow) G.Image(t,dx,dy+1.4,width/Scale,height/Scale,0x04131c,.52*alpha);
                G.Image(t,dx,dy,width/Scale,height/Scale,color,alpha);
                return;
            }
            double totalAdvance;
            int maxHeight;
            MeasureSegmented(text,px,bold,out totalAdvance,out maxHeight);
            double rawWidth=totalAdvance+4;
            double scaleDown=limit>0 ? Math.Min(1,limit*Scale/rawWidth) : 1;
            double drawW=rawWidth*scaleDown;
            double drawH=maxHeight*scaleDown;
            double originX=Math.Round(x*Scale-align*drawW);
            double originY=Math.Round(y*Scale-.5*drawH);
            double cursor=0;
            int idx=0, len=text.Length;
            while(idx<len)
            {
                Canvas3D.Texture piece;
                if(IsNumericGlyph(text,idx))
                {
                    piece=G.Glyph(text[idx],px,bold);
                    ++idx;
                }
                else
                {
                    int start=idx;
                    while(idx<len && !IsNumericGlyph(text,idx)) ++idx;
                    piece=G.Label(text.Substring(start,idx-start),px,bold);
                }
                double pw=piece.Width*scaleDown;
                double ph=piece.Height*scaleDown;
                double py=originY+(drawH-ph)*.5;
                if(shadow) G.Image(piece,(originX+cursor)/Scale,py/Scale+1.4,pw/Scale,ph/Scale,0x04131c,.52*alpha);
                G.Image(piece,(originX+cursor)/Scale,py/Scale,pw/Scale,ph/Scale,color,alpha);
                cursor+=piece.Advance*scaleDown;
            }
        }

        private static void Color(int rgb,double opacity)
        {
            GL.glColor4d((rgb>>16&255)/255.0,(rgb>>8&255)/255.0,(rgb&255)/255.0,opacity);
        }
        private static void V(double x,double y) { GL.glVertex3d(x,y,0); }

        internal void Box(double x,double y,double width,double height,int fill,double radius=0,double alpha=1)
        {
            if(width<=0 || height<=0) return;
            if(radius<=0) {G.Rect(x,y,width,height,fill,alpha);return;}
            radius=Math.Min(radius,.5*Math.Min(width,height));
            Color(fill,alpha);
            GL.glBegin(GL.Fan);
            V(x+width*.5,y+height*.5);
            for(int i=0;i<4;i++)
            {
                double cx=x+((i==0 || i==3)?width-radius:radius);
                double cy=y+(i<2?height-radius:radius);
                for(int j=0;j<=6;j++)
                {
                    double a=Math.PI*(i*6+j)/12;
                    V(cx+radius*Math.Cos(a),cy+radius*Math.Sin(a));
                }
            }
            V(x+width,y+height-radius);
            GL.glEnd();
        }

        internal void Disk(double x,double y,double r,int color,double alpha=1)
        {
            Box(x-r,y-r,r*2,r*2,color,r,alpha);
        }

        internal void Band(double x,double y,double w,double h,int top,int bottom,double alpha=1)
        {
            G.Gradient(new V3(x,y,0),new V3(x+w,y,0),new V3(x+w,y+h,0),new V3(x,y+h,0),
                top,top,bottom,bottom,alpha);
        }

        internal void Stroke(double x,double y,double u,double v,double width,int color,double alpha=1)
        {
            double length=Math.Sqrt((u-x)*(u-x)+(v-y)*(v-y));
            if(length<.0001) return;
            double dx=width*.5*(v-y)/length,dy=width*.5*(x-u)/length;
            Color(color,alpha);
            GL.glBegin(GL.Quads);
            V(x+dx,y+dy);V(u+dx,v+dy);V(u-dx,v-dy);V(x-dx,y-dy);
            GL.glEnd();
        }

        internal void Tri(double a,double b,double c,double d,double e,double f,int color,double alpha=1)
        {
            Color(color,alpha);
            GL.glBegin(GL.Triangles);
            V(a,b);V(c,d);V(e,f);
            GL.glEnd();
        }

        internal void Arc(double x,double y,double r,double width,double start,double radians,int color,double alpha=1)
        {
            Color(color,alpha);
            GL.glBegin(GL.QuadStrip);
            int steps=(int)Math.Max(5,Math.Ceiling(r*Math.Abs(radians)*.5));
            for(int i=0;i<=steps;i++)
            {
                double a=start+radians*i/steps;
                double u=Math.Cos(a),v=Math.Sin(a);
                V(x+u*(r-width/2),y+v*(r-width/2));
                V(x+u*(r+width/2),y+v*(r+width/2));
            }
            GL.glEnd();
        }

        internal void Arrow(double x,double y,double angle,double zoom,int color)
        {
            At(x,y,angle,zoom);
            Tri(-11,3,0,-10,11,3,color);
            Box(-4,2,8,8,color);
            Back();
        }

        internal void Check(double x,double y,double z,int color)
        {
            At(x,y,0,z);
            Stroke(-9,0,-2,7,4,color); Stroke(-3,7,10,-7,4,color);
            Disk(-2,6,2.4,color);
            Back();
        }

        internal void Key(string label,double x,double y,double w,double h,int fill=Paper,int color=Ink)
        {
            Box(x-w/2,y-h/2+3,w,h,0x552f28,6,.47);
            Box(x-w/2,y-h/2+2,w,h,OfficeMesh.Mix(fill,Deep,.4),6);
            Box(x-w/2,y-h/2,w,h,fill,6);
            Type(label,x,y,h*.61,color,limit:w-5);
        }

        internal void Symbol(string id,double x,double y,double size,int color)
        {
            At(x,y,0,size/32);
            switch(id)
            {
                case "team":
                    Disk(-6,-6,6,color);Disk(7,-4,5,color);
                    Box(-15,2,18,11,color,5);Box(5,3,10,9,color,4);
                    break;
                case "check":
                    Check(0,0,1.3,color);break;
                case "clock":
                    Arc(0,0,13,3,0,Math.PI*2,color);
                    Stroke(0,-8,0,1,3,color); Stroke(-1,0,7,4,3,color); break;
                case "play": Tri(-9,-13,13,0,-9,13,color); break;
                case "exit":
                    Arc(0,1,11,3,-.93,Math.PI*2-1.28,color);
                    Box(-1.6,-14,3.2,15,color,1.5); break;
                case "settings":
                    Arc(0,0,8.5,4.7,0,Math.PI*2,color);
                    for(int i=0;i<8;i++)
                    {
                        At(0,0,i*Math.PI/4);Box(-2.8,-14,5.6,6,color,1);Back();
                    }
                    break;
                case "mouse":
                    Box(-9,-14,18,28,color,9);
                    Box(-6.5,-11.5,13,23,Ink,6.5);
                    Box(-6.5,-11,6,10,Orange,2.4);
                    Box(.7,-11,5.7,10,color,2.4);
                    Box(-2,-9,4,6,Ink,2);break;
                case "seat":
                    Box(-12,-13,19,16,color,5);
                    Box(-12,5,21,5,color,2);Box(-10,9,4,5,color);Box(3,9,4,5,color);break;
                case "cart":
                    Box(-13,3,26,4,color,1);Box(8,-10,4,15,color,1);
                    Box(6,-12,10,4,color,2);
                    Disk(-8,11,3,color);Disk(8,11,3,color);
                    Box(-11,-6,9,7,color,1);Box(0,-4,5,5,color,1);break;
                case "phone":
                    At(0,0,-.17);Box(-9,-14,18,28,color,4);
                    Box(-6,-10,12,17,0xab302a,1);Disk(0,10,1.6,0xab302a);
                    Arc(6,-4,7,2.4,-.79,1.58,color);
                    Arc(6,-4,12,2.4,-.79,1.58,color);Back();break;
                case "train":
                    Box(-8,-14,16,13,color,4);Box(-11,0,22,5,color,2);
                    Box(-2,4,4,7,color);Box(-11,9,22,3,color);Disk(-9,13,2,color);Disk(9,13,2,color);break;
                case "wax":
                    for(int i=-1;i<=1;i++) Stroke(-5+i*8,11,5+i*8,-11,4,color);
                    break;
                case "mat":
                    Box(-14,-10,28,21,color,4);
                    for(int i=0;i<3;i++) Stroke(-9,-5+i*5,9,-5+i*5,2,Ink);break;
                case "brake":
                    At(0,0,-.22);Box(-4,-13,8,16,color,2);Box(-11,0,22,11,color,2);
                    for(int i=0;i<4;i++) Box(-7+i*4,2,2,6,Ink);Back();break;
                case "badge":
                    Box(-12,-11,24,25,color,4);
                    Box(-5,-15,10,7,Ink,2);Box(-3,-15,6,5,color,1);
                    Check(0,2,.73,Paper); break;
                case "repeat":
                    Arc(0,0,10,3.5,-.4,5.7,color);Tri(6,-14,9,-3,-2,-6,color);break;
                case "back":
                    Stroke(12,0,-8,0,4,color);Tri(0,-10,-12,0,0,10,color);break;
            }
            Back();
        }
    }
}
