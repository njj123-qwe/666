using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace OffDuty.Desktop
{
    // A two-line wordmark drawn once at startup. The face is locally installed.
    // Normalize individual ink boxes so fallback metrics cannot move a glyph.
    internal static class TitleMark
    {
        private static Color C(int rgb) { return Color.FromArgb(255,rgb>>16&255,rgb>>8&255,rgb&255); }

        private static FontFamily Face(UiLang lang)
        {
            string[] names = lang == UiLang.En
                ? new[] { "Arial Rounded MT Bold", "Segoe UI Black", "Franklin Gothic Heavy", "Trebuchet MS", "Arial" }
                : new[] { "Noto Sans SC Black", "Noto Sans CJK SC Black", "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "DengXian" };
            foreach (string name in names)
            {
                try { return new FontFamily(name); }
                catch (ArgumentException) { }
            }
            return FontFamily.GenericSansSerif;
        }

        private static void Letter(GraphicsPath row,FontFamily face,string name,float x,float y,
            float width,float height,float rise)
        {
            using(var path=new GraphicsPath())
            using(var format=StringFormat.GenericTypographic)
            {
                bool alreadyHeavy = face.Name.IndexOf("Black", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    face.Name.IndexOf("Heavy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    face.Name.IndexOf("Rounded MT Bold", StringComparison.OrdinalIgnoreCase) >= 0;
                var style = !alreadyHeavy && face.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold :
                    face.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
                path.AddString(name,face,(int)style,172,new Point(0,0),format);
                var b=path.GetBounds();
                if(b.Width<=0 || b.Height<=0) return;
                float sx=width/b.Width, sy=height/b.Height;
                using(var m=new Matrix(sx,-rise/b.Width,-.118f*sy,sy,
                    x-b.Left*sx+.118f*b.Top*sy,y+b.Left*rise/b.Width-b.Top*sy))
                    path.Transform(m);
                row.AddPath(path,false);
            }
        }

        private static void Line(Graphics g,GraphicsPath p,int rgb,float width,float dy=0)
        {
            using(var pen=new Pen(C(rgb),width) { LineJoin=LineJoin.Round })
            {
                g.TranslateTransform(0,dy);
                g.DrawPath(pen,p);
                g.TranslateTransform(0,-dy);
            }
        }

        private static void Paint(Graphics g,GraphicsPath p,int top,int bottom,int edge,int height)
        {
            var b=p.GetBounds();
            Line(g,p,0x0b303c,21,6);
            Line(g,p,0x0b303c,21);
            Line(g,p,edge,5,4);
            using(var brush=new LinearGradientBrush(new Point(0,(int)b.Top-2),
                new Point(0,(int)b.Bottom+height+1),C(top),C(bottom)))
            using(var pen=new Pen(brush,2.1f) { LineJoin=LineJoin.Round })
            {
                g.DrawPath(pen,p);
                g.FillPath(brush,p);
            }
        }

        internal static Canvas3D.Texture Bake(Canvas3D canvas)
        {
            return Bake(canvas, UiLang.En);
        }

        internal static Canvas3D.Texture Bake(Canvas3D canvas, UiLang lang)
        {
            using(var bitmap=new Bitmap(1650,1044,PixelFormat.Format32bppArgb))
            using(var draw=Graphics.FromImage(bitmap))
            using(var face=Face(lang))
            using(var upper=new GraphicsPath(FillMode.Winding))
            using(var lower=new GraphicsPath(FillMode.Winding))
            {
                draw.ScaleTransform(3,3);
                draw.SmoothingMode=SmoothingMode.AntiAlias;
                if(lang==UiLang.En)
                {
                    Letter(upper,face,"O",82,66,112,110,9);
                    Letter(upper,face,"F",208,52,92,112,8);
                    Letter(upper,face,"F",314,40,92,112,8);
                    Letter(lower,face,"D",86,184,96,124,10);
                    Letter(lower,face,"U",194,173,94,124,10);
                    Letter(lower,face,"T",299,162,88,124,10);
                    Letter(lower,face,"Y",396,151,92,124,10);
                    Letter(lower,face,"!",496,142,40,126,5);
                }
                else
                {
                    Letter(upper,face,"下",49,68,119,112,8);
                    Letter(upper,face,"班",179,51,123,122,10);
                    Letter(upper,face,"了",314,42,114,115,8);
                    Letter(upper,face,"，",442,99,37,53,4);
                    Letter(lower,face,"捞",146,181,141,134,11);
                    Letter(lower,face,"人",298,167,131,128,12);
                    Letter(lower,face,"！",456,153,51,127,5);
                }
                foreach(var path in new[]{upper,lower})
                {
                    Line(draw,path,0x113139,32,12);
                    Line(draw,path,0xffe6aa,29,6);
                    Line(draw,path,0xffe6aa,29);
                }
                Paint(draw,upper,0xfffff5,0xffdf96,0xc96b36,4);
                Paint(draw,lower,0xffdf55,0xff6a14,0xc04317,4);
                draw.Flush();
                return canvas.Upload(bitmap);
            }
        }
    }
}
