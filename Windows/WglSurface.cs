using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace OffDuty.Desktop
{
    // One CS_OWNDC window, HDC and HGLRC on one UI thread.
    public sealed class WglSurface : IDisposable
    {
        private readonly IntPtr window;
        private IntPtr dc, context;
        private readonly int thread = Thread.CurrentThread.ManagedThreadId;
        private SwapIntervalProc swapInterval;
        private int currentSwapInterval = -1;
        public readonly int DepthBits, ColorBits, Samples;
        internal bool HasSwapControl { get { return swapInterval != null; } }

        [StructLayout(LayoutKind.Explicit, Size = 40)]
        private struct PixelFormat
        {
            [FieldOffset(0)] public ushort Size;
            [FieldOffset(2)] public ushort Version;
            [FieldOffset(4)] public uint Flags;
            [FieldOffset(8)] public byte Type;
            [FieldOffset(9)] public byte ColorBits;
            [FieldOffset(16)] public byte AlphaBits;
            [FieldOffset(23)] public byte DepthBits;
            [FieldOffset(24)] public byte StencilBits;
        }

        [DllImport("user32", SetLastError = true)] private static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("gdi32", SetLastError = true)] private static extern int ChoosePixelFormat(IntPtr dc, ref PixelFormat format);
        [DllImport("gdi32", SetLastError = true)] private static extern int DescribePixelFormat(IntPtr dc, int index, uint size, out PixelFormat format);
        [DllImport("gdi32", SetLastError = true)] private static extern bool SetPixelFormat(IntPtr dc, int index, ref PixelFormat format);
        [DllImport("gdi32", SetLastError = true)] private static extern bool SwapBuffers(IntPtr dc);
        [DllImport("opengl32", SetLastError = true)] private static extern IntPtr wglCreateContext(IntPtr dc);
        [DllImport("opengl32")] private static extern bool wglDeleteContext(IntPtr context);
        [DllImport("opengl32", SetLastError = true)] private static extern bool wglMakeCurrent(IntPtr dc, IntPtr context);
        [DllImport("opengl32")] private static extern IntPtr wglGetCurrentContext();
        [DllImport("opengl32")] private static extern IntPtr wglGetCurrentDC();
        [DllImport("opengl32", CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern IntPtr wglGetProcAddress(string name);
        [DllImport("opengl32")] private static extern void glGetIntegerv(uint name, out int value);
        [DllImport("opengl32")] private static extern IntPtr glGetString(uint name);

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate bool ChooseFormat(IntPtr dc, int[] attributes, IntPtr floatAttributes,
            uint capacity, out int format, out uint count);

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate bool SwapIntervalProc(int interval);

        // WGL can only discover a multisampled format with an active driver.
        // Never set the actual window's pixel format twice. A private hidden DC
        // probes optional formats and is destroyed before creating the real one.
        private sealed class Probe : Form
        {
            protected override CreateParams CreateParams
            {
                get { var value = base.CreateParams; value.ClassStyle |= 0x20; return value; }
            }
        }

        private static int Multisampled(IntPtr target, int samples)
        {
            var oldContext = wglGetCurrentContext();
            var oldDc = wglGetCurrentDC();
            try
            {
                using (var probe = new Probe { ShowInTaskbar=false })
                using (var bootstrap = new WglSurface(probe,0))
                {
                    var pointer = wglGetProcAddress("wglChoosePixelFormatARB");
                    if (pointer.ToInt64()>=-1 && pointer.ToInt64()<=3) return 0;
                    var choose = (ChooseFormat)Marshal.GetDelegateForFunctionPointer(pointer,typeof(ChooseFormat));
                    for (int n=samples; n>=2; n/=2)
                    {
                        int[] attrs = { 0x2001,1, 0x2010,1, 0x2011,1, 0x2013,0x202b, // window, GL, double, RGBA
                            0x2014,32, 0x201b,8, 0x2022,24, 0x2023,8, // colour, alpha, depth, stencil
                            0x2041,1, 0x2042,n, 0 };
                        int index;
                        uint count;
                        if (choose(target,attrs,IntPtr.Zero,1,out index,out count) && count!=0) return index;
                    }
                    return 0;
                }
            }
            finally
            {
                if (oldContext!=IntPtr.Zero && !wglMakeCurrent(oldDc,oldContext)) throw new Win32Exception();
            }
        }

        public WglSurface(Form form) : this(form,4) { }

        internal WglSurface(Form form, int preferredSamples)
        {
            if (form.InvokeRequired) throw new InvalidOperationException("请在窗口线程上创建设备");
            window = form.Handle;
            try
            {
                dc = GetDC(window);
                if (dc == IntPtr.Zero) throw new Win32Exception();
                const uint required = 0x04 | 0x20 | 0x01; // DRAW_TO_WINDOW | SUPPORT_OPENGL | DOUBLEBUFFER
                var requested = new PixelFormat {
                    Size = 40, Version = 1, Flags = required, ColorBits = 32, AlphaBits = 8, DepthBits = 24, StencilBits = 8
                };
                int candidate = preferredSamples>=2 ? Multisampled(dc,preferredSamples) : 0;
                int index = candidate==0 ? ChoosePixelFormat(dc,ref requested) : candidate;
                PixelFormat actual;
                // Some drivers omit PFD_SUPPORT_OPENGL from the legacy descriptor
                // of every multisampled format. The ARB query already required it.
                const uint windowFlags = 0x04 | 0x01;
                if (candidate!=0 && (DescribePixelFormat(dc,index,40,out actual)==0 || actual.Type!=0 ||
                    actual.ColorBits<32 || actual.DepthBits<24 || (actual.Flags & windowFlags)!=windowFlags))
                {
                    candidate = 0;
                    index = ChoosePixelFormat(dc,ref requested);
                }
                if (index == 0 || DescribePixelFormat(dc, index, 40, out actual) == 0) throw new Win32Exception();
                ColorBits = actual.ColorBits;
                DepthBits = actual.DepthBits;
                uint flags = candidate==0 ? required : windowFlags;
                if (actual.Type != 0 || ColorBits < 32 || DepthBits < 24 || (actual.Flags & flags) != flags)
                    throw new NotSupportedException("显卡不支持 32 位颜色与 24 位深度的 OpenGL 双缓冲。");
                if (!SetPixelFormat(dc, index, ref actual)) throw new Win32Exception();
                context = wglCreateContext(dc);
                if (context == IntPtr.Zero) throw new Win32Exception();
                Activate();
                IntPtr renderer = glGetString(0x1f01), version = glGetString(0x1f02);
                if (renderer != IntPtr.Zero || version != IntPtr.Zero)
                    ClientLog.LastGpuInfo = (renderer == IntPtr.Zero ? "?" : Marshal.PtrToStringAnsi(renderer))
                        + " / GL " + (version == IntPtr.Zero ? "?" : Marshal.PtrToStringAnsi(version));
                IntPtr swapPtr = wglGetProcAddress("wglSwapIntervalEXT");
                if (swapPtr.ToInt64() < -1 || swapPtr.ToInt64() > 3)
                    swapInterval = (SwapIntervalProc)Marshal.GetDelegateForFunctionPointer(swapPtr, typeof(SwapIntervalProc));
                if (candidate!=0)
                {
                    glGetIntegerv(0x80a9,out Samples); // GL_SAMPLES
                    GL.glEnable(0x809d); // GL_MULTISAMPLE
                }
            }
            catch { Dispose(); throw; }
        }

        private void CheckThread()
        {
            if (thread != Thread.CurrentThread.ManagedThreadId)
                throw new InvalidOperationException("请在创建窗口的线程上绘图");
        }

        public void Activate()
        {
            CheckThread();
            if (context == IntPtr.Zero) throw new ObjectDisposedException("WglSurface");
            if (wglGetCurrentContext() != context && !wglMakeCurrent(dc, context)) throw new Win32Exception();
        }

        internal bool SetVSync(bool enabled)
        {
            if (swapInterval == null || context == IntPtr.Zero) return false;
            int want = enabled ? 1 : 0;
            if (currentSwapInterval == want) return true;
            Activate();
            if (swapInterval(want))
            {
                currentSwapInterval = want;
                return true;
            }
            return false;
        }

        public void Present()
        {
            Activate();
            if (!SwapBuffers(dc))
            {
                int err = Marshal.GetLastWin32Error();
                ClientLog.WarnOnce("SwapBuffers", "SwapBuffers failed (Win32 error " + err + "); skipping frame.");
            }
        }

        public void Dispose()
        {
            CheckThread();
            if (context != IntPtr.Zero)
            {
                if (wglGetCurrentContext() == context) wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
                wglDeleteContext(context);
                context = IntPtr.Zero;
            }
            if (dc != IntPtr.Zero)
            {
                ReleaseDC(window, dc);
                dc = IntPtr.Zero;
            }
        }
    }
}
