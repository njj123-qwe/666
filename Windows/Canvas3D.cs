using System;
using System.Collections.Generic;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    // One instance per current WGL context. Dispose before releasing that context.
    public sealed partial class Canvas3D : IDisposable
    {
        public readonly OfficeAssets Assets;
        public int Width { get; private set; }
        public int Height { get; private set; }
        public View Camera { get; private set; }
        private readonly HashSet<IDisposable> resources = new HashSet<IDisposable>();
        private bool compiling, disposed;
        private const double Degrees = 180 / Math.PI;
        private static readonly float[] Fill = { .56f, .60f, .68f, 1 };
        private static readonly float[] SunColor = { .57f, .48f, .33f, 1 };
        private static readonly float[] SunSpec = { .46f, .41f, .34f, 1 };
        private static readonly float[] RimColor = { .23f, .23f, .26f, 1 };
        private static readonly float[] RimSpec = { .18f, .26f, .38f, 1 };
        private static readonly float[] MatSpec = { .26f, .26f, .29f, 1 };
        private static readonly float[] SunFrom = { -.56f, .79f, .38f, 0 };
        private static readonly float[] RimFrom = { .46f, .24f, -.8f, 0 };
        private readonly float[] fogRgba = new float[4];

        public Canvas3D(OfficeAssets assets)
        {
            Assets = assets;
            GL.glEnable(0x0be2); // BLEND
            GL.glBlendFunc(0x0302, 0x0303); // straight alpha
            GL.glEnable(0x0ba1); // NORMALIZE after non-uniform transforms
            GL.glEnable(0x0b57); // COLOR_MATERIAL
            GL.glColorMaterial(0x0408, 0x1602); // FRONT_AND_BACK, AMBIENT_AND_DIFFUSE
            GL.glLightModelfv(0x0b53, Fill);
            GL.glEnable(GL.Sun);
            GL.glEnable(GL.Rim);
            GL.glLightfv(GL.Sun, GL.Diffuse, SunColor);
            GL.glLightfv(GL.Sun, GL.Specular, SunSpec);
            GL.glLightfv(GL.Rim, GL.Diffuse, RimColor);
            GL.glLightfv(GL.Rim, GL.Specular, RimSpec);
            GL.glMaterialfv(GL.FrontAndBack, GL.Specular, MatSpec);
            GL.glMaterialf(GL.FrontAndBack, GL.Shininess, 26f);
            try { BuildShapes(); }
            catch { Dispose(); throw; }
        }

        internal void SetFog(int rgb, float start, float end)
        {
            fogRgba[0] = (rgb >> 16 & 255) / 255f;
            fogRgba[1] = (rgb >> 8 & 255) / 255f;
            fogRgba[2] = (rgb & 255) / 255f;
            fogRgba[3] = 1f;
            GL.glEnable(GL.Fog);
            GL.glFogi(GL.FogMode, (int)GL.Linear);
            GL.glFogfv(GL.FogColor, fogRgba);
            GL.glFogf(GL.FogStart, start);
            GL.glFogf(GL.FogEnd, end);
        }

        internal void ClearFog()
        {
            GL.glDisable(GL.Fog);
        }

        public void World(int width, int height, View camera, int sky = 0xffdfb8)
        {
            if (disposed) throw new ObjectDisposedException("Canvas3D");
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException("viewport");
            ClearFog();
            Width = width;
            Height = height;
            Camera = camera;
            GL.glViewport(0, 0, width, height);
            GL.glClearColor((sky >> 16 & 255) / 255f, (sky >> 8 & 255) / 255f, (sky & 255) / 255f, 1);
            Perspective(camera.Fov, GL.ColorBuffer | GL.DepthBuffer);
            if (camera.Roll != 0) RotateZ(camera.Roll);
            RotateX(-camera.Pitch);
            RotateY(camera.Yaw);
            Move(-camera.Eye.X, -camera.Eye.Y, -camera.Eye.Z);
            SetLights();
        }

        internal void TowerFloor(FloorMap map,Texture texture,double opacity)
        {
            GL.glEnable(GL.Texture);
            GL.glBindTexture(GL.Texture,texture.Id);
            Tint(0xffffff,opacity);
            GL.glBegin(GL.Quads);
            GL.glTexCoord2d(0,0); GL.glVertex3d(map.MinX,0,map.MinY);
            GL.glTexCoord2d(1,0); GL.glVertex3d(map.MaxX,0,map.MinY);
            GL.glTexCoord2d(1,1); GL.glVertex3d(map.MaxX,0,map.MaxY);
            GL.glTexCoord2d(0,1); GL.glVertex3d(map.MinX,0,map.MaxY);
            GL.glEnd();
            GL.glDisable(GL.Texture);
        }

        private void Perspective(double fov, uint clear)
        {
            if (!(fov > 0 && fov < 180)) throw new ArgumentOutOfRangeException("fov");
            GL.glDepthMask(1);
            GL.glEnable(GL.DepthTest);
            GL.glClear(clear);
            GL.glMatrixMode(GL.Projection);
            GL.glLoadIdentity();
            double x = View.Near * Math.Tan(fov * Math.PI / 360);
            double y = x * Height / Width;
            GL.glFrustum(-x, x, -y, y, View.Near, View.Far);
            GL.glMatrixMode(GL.ModelView);
            GL.glLoadIdentity();
        }

        private static void SetLights()
        {
            GL.glLightfv(GL.Sun, GL.Position, SunFrom);
            GL.glLightfv(GL.Rim, GL.Position, RimFrom);
        }

        // Render an embedded 3D studio preview inside a sub-viewport (e.g. Wardrobe 3D Turntable) without clearing main color.
        internal void BeginSubViewport(int vx, int vy, int vw, int vh, View camera)
        {
            ClearFog();
            GL.glViewport(vx, vy, Math.Max(1, vw), Math.Max(1, vh));
            GL.glDepthMask(1);
            GL.glEnable(GL.DepthTest);
            GL.glClear(GL.DepthBuffer);
            GL.glMatrixMode(GL.Projection);
            GL.glLoadIdentity();
            double x = View.Near * Math.Tan(camera.Fov * Math.PI / 360);
            double y = x * Math.Max(1, vh) / Math.Max(1, vw);
            GL.glFrustum(-x, x, -y, y, View.Near, View.Far);
            GL.glMatrixMode(GL.ModelView);
            GL.glLoadIdentity();
            RotateX(-camera.Pitch);
            RotateY(camera.Yaw);
            Move(-camera.Eye.X, -camera.Eye.Y, -camera.Eye.Z);
            SetLights();
        }

        internal void EndSubViewport()
        {
            GL.glViewport(0, 0, Math.Max(1, Width), Math.Max(1, Height));
        }

        // Camera-relative metres, looking down -Z. Clears only depth so near hands can overlay the world.
        public void Hands(double fov = 0)
        {
            ClearFog();
            Perspective(fov == 0 ? Camera.Fov : fov, GL.DepthBuffer);
            SetLights();
        }

        // Origin upper left, positive Y down, actual client pixels.
        public void Ui()
        {
            ClearFog();
            GL.glDisable(GL.DepthTest);
            GL.glMatrixMode(GL.Projection);
            GL.glLoadIdentity();
            GL.glOrtho(0, Width, Height, 0, -1, 1);
            GL.glMatrixMode(GL.ModelView);
            GL.glLoadIdentity();
        }

        public void Push() { GL.glPushMatrix(); }
        public void Pop() { GL.glPopMatrix(); }
        public void Move(V3 position) { Move(position.X, position.Y, position.Z); }
        public void Move(double x, double y, double z) { GL.glTranslated(x, y, z); }
        public void Scale(double x, double y, double z) { GL.glScaled(x, y, z); }
        public void RotateX(double radians) { GL.glRotated(radians * Degrees, 1, 0, 0); }
        public void RotateY(double radians) { GL.glRotated(radians * Degrees, 0, 1, 0); }
        public void RotateZ(double radians) { GL.glRotated(radians * Degrees, 0, 0, 1); }
        // Rotate a kit +Z front to a clockwise floor heading. Local +X then faces the model's left.
        public void Face(double heading) { RotateY(Math.PI - heading); }

        public sealed class DrawList : IDisposable
        {
            private uint id;
            private readonly Canvas3D owner;
            internal DrawList(Canvas3D owner, uint id) { this.owner = owner; this.id = id; }
            public void Draw()
            {
                if (id == 0) throw new ObjectDisposedException("DrawList");
                GL.glCallList(id);
            }
            public void Dispose()
            {
                if (id == 0) return;
                GL.glDeleteLists(id, 1);
                owner.resources.Remove(this);
                id = 0;
            }
        }

        // Compile static geometry once. Replay any existing list inside this callback.
        public DrawList Compile(Action draw)
        {
            if (disposed) throw new ObjectDisposedException("Canvas3D");
            if (compiling) throw new InvalidOperationException("不能嵌套编译几何。请先构建子网格。");
            uint id = GL.glGenLists(1);
            if (id == 0) throw new InvalidOperationException("显卡无法创建几何缓存");
            compiling = true;
            GL.glNewList(id, 0x1300); // COMPILE
            try { draw(); }
            catch
            {
                GL.glEndList();
                GL.glDeleteLists(id, 1);
                throw;
            }
            finally { compiling = false; }
            GL.glEndList();
            var list = new DrawList(this, id);
            resources.Add(list);
            return list;
        }

        public void Dispose()
        {
            if (disposed) return;
            foreach (var resource in new List<IDisposable>(resources)) resource.Dispose();
            disposed = true;
        }

        private static void Tint(int rgb, double opacity)
        {
            GL.glColor4d((rgb >> 16 & 255) / 255.0, (rgb >> 8 & 255) / 255.0, (rgb & 255) / 255.0, opacity);
        }

        private static void Vertex(V3 v) { GL.glVertex3d(v.X, v.Y, v.Z); }

        public void Triangle(V3 a, V3 b, V3 c, int rgb, double opacity = 1)
        {
            if (opacity < 1) GL.glDepthMask(0);
            Tint(rgb, opacity);
            GL.glBegin(GL.Triangles);
            Vertex(a); Vertex(b); Vertex(c);
            GL.glEnd();
            if (opacity < 1) GL.glDepthMask(1);
        }

        public void Quad(V3 a, V3 b, V3 c, V3 d, int rgb, double opacity = 1)
        {
            if (opacity < 1) GL.glDepthMask(0);
            Tint(rgb, opacity);
            GL.glBegin(GL.Quads);
            Vertex(a); Vertex(b); Vertex(c); Vertex(d);
            GL.glEnd();
            if (opacity < 1) GL.glDepthMask(1);
        }

        public void Gradient(V3 a, V3 b, V3 c, V3 d, int ca, int cb, int cc, int cd, double opacity = 1)
        {
            if (opacity < 1) GL.glDepthMask(0);
            GL.glBegin(GL.Quads);
            Tint(ca, opacity); Vertex(a);
            Tint(cb, opacity); Vertex(b);
            Tint(cc, opacity); Vertex(c);
            Tint(cd, opacity); Vertex(d);
            GL.glEnd();
            if (opacity < 1) GL.glDepthMask(1);
        }

        public void Rect(double x, double y, double w, double h, int rgb, double opacity = 1)
        {
            Quad(new V3(x, y, 0), new V3(x + w, y, 0), new V3(x + w, y + h, 0), new V3(x, y + h, 0), rgb, opacity);
        }
    }
}
