using System;
using System.Runtime.InteropServices;

namespace OffDuty.Desktop
{
    // OpenGL compatibility entry points exported by the system opengl32.dll.
    internal static class GL
    {
        internal const uint Projection = 0x1701, ModelView = 0x1700;
        internal const uint ColorBuffer = 0x4000, DepthBuffer = 0x100, DepthTest = 0xb71;
        internal const uint Lighting = 0xb50, Sun = 0x4000, Rim = 0x4001, Diffuse = 0x1201, Specular = 0x1202, Position = 0x1203;
        internal const uint FrontAndBack = 0x0408, Shininess = 0x1601;
        internal const uint Fog = 0x0b60, FogMode = 0x0b65, FogStart = 0x0b63, FogEnd = 0x0b64, FogColor = 0x0b66, Linear = 0x2601;
        internal const uint Triangles = 4, Fan = 6, Quads = 7, QuadStrip = 8, Texture = 0xde1;

        [DllImport("opengl32")] internal static extern void glBegin(uint mode);
        [DllImport("opengl32")] internal static extern void glEnd();
        [DllImport("opengl32")] internal static extern void glEnable(uint state);
        [DllImport("opengl32")] internal static extern void glDisable(uint state);
        [DllImport("opengl32")] internal static extern void glBlendFunc(uint src, uint dst);
        [DllImport("opengl32")] internal static extern void glDepthMask(byte enabled);
        [DllImport("opengl32")] internal static extern void glClearColor(float r, float g, float b, float a);
        [DllImport("opengl32")] internal static extern void glClear(uint mask);
        [DllImport("opengl32")] internal static extern void glViewport(int x, int y, int width, int height);
        [DllImport("opengl32")] internal static extern void glMatrixMode(uint mode);
        [DllImport("opengl32")] internal static extern void glLoadIdentity();
        [DllImport("opengl32")] internal static extern void glPushMatrix();
        [DllImport("opengl32")] internal static extern void glPopMatrix();
        [DllImport("opengl32")] internal static extern void glTranslated(double x, double y, double z);
        [DllImport("opengl32")] internal static extern void glScaled(double x, double y, double z);
        [DllImport("opengl32")] internal static extern void glRotated(double degrees, double x, double y, double z);
        [DllImport("opengl32")] internal static extern void glFrustum(double left, double right, double bottom, double top, double near, double far);
        [DllImport("opengl32")] internal static extern void glOrtho(double left, double right, double bottom, double top, double near, double far);
        [DllImport("opengl32")] internal static extern void glColor4d(double r, double g, double b, double a);
        [DllImport("opengl32")] internal static extern void glNormal3d(double x, double y, double z);
        [DllImport("opengl32")] internal static extern void glVertex3d(double x, double y, double z);
        [DllImport("opengl32")] internal static extern void glLightModelfv(uint parameter, float[] value);
        [DllImport("opengl32")] internal static extern void glLightfv(uint light, uint parameter, float[] value);
        [DllImport("opengl32")] internal static extern void glMaterialfv(uint face, uint parameter, float[] value);
        [DllImport("opengl32")] internal static extern void glMaterialf(uint face, uint parameter, float value);
        [DllImport("opengl32")] internal static extern void glFogi(uint pname, int param);
        [DllImport("opengl32")] internal static extern void glFogf(uint pname, float param);
        [DllImport("opengl32")] internal static extern void glFogfv(uint pname, float[] values);
        [DllImport("opengl32")] internal static extern void glColorMaterial(uint face, uint mode);
        [DllImport("opengl32")] internal static extern uint glGenLists(int count);
        [DllImport("opengl32")] internal static extern void glDeleteLists(uint id, int count);
        [DllImport("opengl32")] internal static extern void glNewList(uint id, uint mode);
        [DllImport("opengl32")] internal static extern void glEndList();
        [DllImport("opengl32")] internal static extern void glCallList(uint id);
        [DllImport("opengl32")] internal static extern void glGenTextures(int count, out uint id);
        [DllImport("opengl32")] internal static extern void glDeleteTextures(int count, ref uint id);
        [DllImport("opengl32")] internal static extern void glBindTexture(uint target, uint id);
        [DllImport("opengl32")] internal static extern void glTexParameteri(uint target, uint option, int value);
        [DllImport("opengl32")] internal static extern void glTexImage2D(uint target, int level, int format, int width, int height, int border, uint source, uint type, IntPtr pixels);
        [DllImport("opengl32")] internal static extern void glTexSubImage2D(uint target, int level, int x, int y, int width, int height, uint source, uint type, IntPtr pixels);
        [DllImport("opengl32")] internal static extern void glTexCoord2d(double u, double v);
    }
}
