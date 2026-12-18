using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace OffDuty.Desktop
{
    public sealed partial class Canvas3D
    {
        public sealed class Texture : IDisposable
        {
            private readonly Canvas3D owner;
            internal uint Id;
            public readonly int Width, Height;
            internal readonly float Advance;

            internal Texture(Canvas3D owner, uint id, int width, int height, float advance = 0)
            {
                this.owner = owner;
                Id = id;
                Width = width;
                Height = height;
                Advance = advance > 0 ? advance : width;
            }

            public void Dispose()
            {
                if (Id == 0) return;
                GL.glDeleteTextures(1, ref Id);
                owner.resources.Remove(this);
                Id = 0;
            }
        }

        // The first row in a bitmap is our texture's v=0. Upload outside Compile().
        public Texture Upload(Bitmap bitmap)
        {
            return Upload(bitmap, 0);
        }

        private Texture Upload(Bitmap bitmap, float advance)
        {
            if (disposed) throw new ObjectDisposedException("Canvas3D");
            if (compiling) throw new InvalidOperationException("请先在网格编译前上传贴图");
            uint id;
            GL.glGenTextures(1, out id);
            if (id == 0) throw new InvalidOperationException("无法创建贴图");
            GL.glBindTexture(GL.Texture, id);
            GL.glTexParameteri(GL.Texture, 0x2801, 0x2601); // LINEAR min/mag
            GL.glTexParameteri(GL.Texture, 0x2800, 0x2601);
            GL.glTexParameteri(GL.Texture, 0x2802, 0x812f); // CLAMP_TO_EDGE
            GL.glTexParameteri(GL.Texture, 0x2803, 0x812f);
            try
            {
                var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                    ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    bool packed = data.Stride == data.Width * 4;
                    GL.glTexImage2D(GL.Texture, 0, 0x1908, data.Width, data.Height, 0,
                        0x80e1, 0x1401, packed ? data.Scan0 : IntPtr.Zero); // BGRA / UNSIGNED_BYTE
                    // A locked region from a larger bitmap may use padding or bottom-up storage.
                    if (!packed)
                        for (int y = 0; y < data.Height; ++y)
                            GL.glTexSubImage2D(GL.Texture, 0, 0, y, data.Width, 1, 0x80e1, 0x1401,
                                IntPtr.Add(data.Scan0, data.Stride * y));
                }
                finally { bitmap.UnlockBits(data); }
            }
            catch { GL.glDeleteTextures(1, ref id); throw; }
            var texture = new Texture(this, id, bitmap.Width, bitmap.Height, advance);
            resources.Add(texture);
            return texture;
        }

        public void Image(Texture texture, V3 topLeft, V3 topRight, V3 bottomRight, V3 bottomLeft,
            int tint = 0xffffff, double opacity = 1)
        {
            if (texture.Id == 0) throw new ObjectDisposedException("Texture");
            GL.glDepthMask(0);
            GL.glEnable(GL.Texture);
            GL.glBindTexture(GL.Texture, texture.Id);
            Tint(tint, opacity);
            GL.glBegin(GL.Quads);
            GL.glTexCoord2d(0, 0); Vertex(topLeft);
            GL.glTexCoord2d(1, 0); Vertex(topRight);
            GL.glTexCoord2d(1, 1); Vertex(bottomRight);
            GL.glTexCoord2d(0, 1); Vertex(bottomLeft);
            GL.glEnd();
            GL.glDisable(GL.Texture);
            GL.glDepthMask(1);
        }

        public void Image(Texture texture, double x, double y, double w, double h, int tint = 0xffffff, double opacity = 1)
        {
            Image(texture, new V3(x, y, 0), new V3(x + w, y, 0), new V3(x + w, y + h, 0),
                new V3(x, y + h, 0), tint, opacity);
        }

        private static readonly FontFamily LatinDisplay = PickFont(new[] {
            "Arial Rounded MT Bold", "Trebuchet MS", "Segoe UI Semibold", "Segoe UI"
        });
        private static readonly FontFamily LatinBody = PickFont(new[] {
            "Segoe UI Semibold", "Trebuchet MS", "Segoe UI"
        });
        private static readonly FontFamily CjkFace = PickFont(new[] {
            "Microsoft YaHei UI", "Noto Sans SC", "Microsoft YaHei", "SimHei"
        });

        private static FontFamily PickFont(string[] candidates)
        {
            for (int i = 0; i < candidates.Length; ++i)
            {
                try { return new FontFamily(candidates[i]); }
                catch (ArgumentException) { }
            }
            return FontFamily.GenericSansSerif;
        }

        private static bool HasCjk(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; ++i)
                if (text[i] >= 0x2E80) return true;
            return false;
        }

        private static Font CreateLabelFont(string text, int pixels, bool bold)
        {
            bool cjk = HasCjk(text);
            var family = cjk ? CjkFace : (bold ? LatinDisplay : LatinBody);
            FontStyle style = FontStyle.Regular;
            if (bold && family.IsStyleAvailable(FontStyle.Bold)) style = FontStyle.Bold;
            else if (!family.IsStyleAvailable(FontStyle.Regular) && family.IsStyleAvailable(FontStyle.Bold))
                style = FontStyle.Bold;
            float px = cjk ? pixels : (float)(pixels * (bold ? 0.96 : 0.98));
            return new Font(family, Math.Max(8f, px), style, GraphicsUnit.Pixel);
        }

        // Permanent signage can be recorded into a display list. Caller may dispose early.
        public Texture MakeLabel(string text, int pixels, bool bold = false)
        {
            using (var font = CreateLabelFont(text, pixels, bold))
            using (var style = (StringFormat)StringFormat.GenericTypographic.Clone())
            using (var probe = new Bitmap(1, 1))
            using (var brush = Graphics.FromImage(probe))
            {
                style.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
                brush.TextRenderingHint = TextRenderingHint.AntiAlias;
                var size = brush.MeasureString(text, font, PointF.Empty, style);
                float advance = size.Width;
                int w = Math.Max(4, (int)Math.Ceiling(size.Width) + 6);
                int h = Math.Max(4, (int)Math.Ceiling(size.Height) + 4);
                using (var image = new Bitmap(w, h))
                using (var draw = Graphics.FromImage(image))
                {
                    draw.TextRenderingHint = TextRenderingHint.AntiAlias;
                    draw.DrawString(text, font, Brushes.White, 3, 2, style);
                    draw.Flush();
                    return Upload(image, advance);
                }
            }
        }

        internal const int LabelCapacity = 384;

        private struct LabelKey : IEquatable<LabelKey>
        {
            public string Text;
            public int Size;
            public bool Bold;
            public bool Equals(LabelKey key) { return Size == key.Size && Text == key.Text && Bold == key.Bold; }
            public override int GetHashCode() { return Text.GetHashCode() ^ (Size * 31) ^ (Bold ? 1 : 0); }
        }

        private struct GlyphKey : IEquatable<GlyphKey>
        {
            public char Char;
            public int Size;
            public bool Bold;
            public bool Equals(GlyphKey key) { return Char == key.Char && Size == key.Size && Bold == key.Bold; }
            public override int GetHashCode() { return (Char * 397) ^ (Size * 31) ^ (Bold ? 1 : 0); }
        }

        private struct LabelEntry
        {
            public Texture Texture;
            public LinkedListNode<LabelKey> Node;
        }

        private readonly Dictionary<LabelKey, LabelEntry> labels = new Dictionary<LabelKey, LabelEntry>();
        private readonly LinkedList<LabelKey> lru = new LinkedList<LabelKey>();
        private readonly Dictionary<GlyphKey, Texture> glyphs = new Dictionary<GlyphKey, Texture>();

        internal int LabelCacheCount { get { return labels.Count; } }
        internal int LabelEvictions { get; private set; }
        internal bool HasCachedLabel(string text, int pixels, bool bold = false)
        {
            return labels.ContainsKey(new LabelKey { Text = text, Size = pixels, Bold = bold });
        }

        // Cached single-character glyphs for fast-changing numeric counters/timers
        // so dynamic strings never evict static labels from the LRU cache.
        internal Texture Glyph(char ch, int pixels, bool bold = false)
        {
            var key = new GlyphKey { Char = ch, Size = pixels, Bold = bold };
            Texture value;
            if (glyphs.TryGetValue(key, out value)) return value;
            value = MakeLabel(ch.ToString(), pixels, bold);
            glyphs.Add(key, value);
            return value;
        }

        // Borrow a HUD label for the current frame. O(1) LRU keeps hot static labels resident.
        public Texture Label(string text, int pixels, bool bold = false)
        {
            var key = new LabelKey { Text = text, Size = pixels, Bold = bold };
            LabelEntry entry;
            if (labels.TryGetValue(key, out entry))
            {
                if (entry.Node != lru.First)
                {
                    lru.Remove(entry.Node);
                    lru.AddFirst(entry.Node);
                }
                return entry.Texture;
            }
            if (lru.Count >= LabelCapacity)
            {
                var oldest = lru.Last;
                lru.RemoveLast();
                labels[oldest.Value].Texture.Dispose();
                labels.Remove(oldest.Value);
                ++LabelEvictions;
            }
            var value = MakeLabel(text, pixels, bold);
            var node = new LinkedListNode<LabelKey>(key);
            lru.AddFirst(node);
            labels.Add(key, new LabelEntry { Texture = value, Node = node });
            return value;
        }

        public void Text(string text, double x, double y, int pixels, int rgb, bool bold = false, double opacity = 1)
        {
            var label = Label(text, pixels, bold);
            Image(label, Math.Round(x), Math.Round(y), label.Width, label.Height, rgb, opacity);
        }
    }
}
