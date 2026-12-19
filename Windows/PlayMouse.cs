using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OffDuty.Desktop
{
    // Foreground-only raw mouse input. Never request an input sink or use a hook.
    internal sealed class PlayMouse
    {
        private readonly Form form;
        private Rectangle previousClip,ownedClip;
        private Point previousPosition,last;
        private bool relative,locked,absolute;

        [StructLayout(LayoutKind.Sequential)]
        private struct Device
        {
            public ushort Page,Usage;
            public uint Flags;
            public IntPtr Window;
        }

        // Our only build is x64. RAWINPUTHEADER is 24 bytes, then RAWMOUSE.
        [StructLayout(LayoutKind.Explicit,Size=48)]
        private struct Raw
        {
            [FieldOffset(0)] public uint Type;
            [FieldOffset(24)] public ushort Flags;
            [FieldOffset(36)] public int Dx;
            [FieldOffset(40)] public int Dy;
        }

        [DllImport("user32")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] private static extern bool RegisterRawInputDevices(ref Device device,uint count,uint size);
        [DllImport("user32")] private static extern uint GetRawInputData(IntPtr handle,uint command,out Raw data,ref uint size,uint headerSize);

        internal PlayMouse(Form owner) {form=owner;}
        private bool Foreground
        {
            get
            {
                return form.Visible && form.IsHandleCreated && form.ContainsFocus &&
                    form.WindowState!=FormWindowState.Minimized && GetForegroundWindow()==form.Handle;
            }
        }

        private bool Register(bool enable)
        {
            var device=new Device {Page=1,Usage=2,Flags=enable?0u:1u,Window=enable?form.Handle:IntPtr.Zero};
            return RegisterRawInputDevices(ref device,1,(uint)Marshal.SizeOf(typeof(Device)));
        }

        internal void Sync(bool play)
        {
            if(!play || !Foreground) {Release();return;}
            var rect=form.RectangleToScreen(form.ClientRectangle);
            if(rect.Width<16 || rect.Height<16) {Release();return;}
            rect.Inflate(-4,-4);
            if(!locked)
            {
                previousClip=Cursor.Clip;
                previousPosition=Cursor.Position;
                relative=Register(true);
                absolute=false;
                Cursor.Hide();
                locked=true;
            }
            if(ownedClip!=rect)
            {
                ownedClip=rect;
                Cursor.Clip=rect;
                Centre();
            }
        }

        private void Centre()
        {
            last=new Point(ownedClip.X+ownedClip.Width/2,ownedClip.Y+ownedClip.Height/2);
            Cursor.Position=last;
        }

        internal void Input(IntPtr message,GameFlow game)
        {
            if(!locked || !relative || !game.MouseLocked || !Foreground) return;
            uint size=48;
            Raw raw;
            if(GetRawInputData(message,0x10000003,out raw,ref size,24)!=48 || raw.Type!=0) return;
            absolute=(raw.Flags&1)!=0;
            if(!absolute) game.LookRaw(raw.Dx,raw.Dy);
        }

        internal void Sample(GameFlow game)
        {
            // Terminal services and absolute pointing devices may have no relative counts.
            if(!locked || relative && !absolute || !game.MouseLocked || !Foreground) return;
            Point next=Cursor.Position;
            if(next==last) return;
            game.LookRaw(next.X-last.X,next.Y-last.Y);
            Centre();
        }

        internal void Release()
        {
            if(!locked) return;
            locked=false;
            try
            {
                if(relative) Register(false);
                if(Cursor.Clip==ownedClip)
                {
                    Cursor.Clip=previousClip==SystemInformation.VirtualScreen?Rectangle.Empty:previousClip;
                    // Do not move the cursor in a different foreground application.
                    if(Foreground) Cursor.Position=previousPosition;
                }
            }
            finally
            {
                ownedClip=Rectangle.Empty;
                Cursor.Show();
            }
        }
    }
}
