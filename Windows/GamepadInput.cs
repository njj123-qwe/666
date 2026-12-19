using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OffDuty.Desktop
{
    // Plug-and-play XInput gamepad controller & tactile rumble engine (Xbox / DualSense via Steam Input / Steam Deck).
    // Dynamically binds xinput1_4.dll -> xinput1_3.dll -> xinput9_1_0.dll with zero crash if absent.
    internal sealed class GamepadInput : IDisposable
    {
        internal const ushort DpadUp = 0x0001;
        internal const ushort DpadDown = 0x0002;
        internal const ushort DpadLeft = 0x0004;
        internal const ushort DpadRight = 0x0008;
        internal const ushort StartBtn = 0x0010;
        internal const ushort BackBtn = 0x0020;
        internal const ushort LeftThumb = 0x0040;
        internal const ushort RightThumb = 0x0080;
        internal const ushort LeftShoulder = 0x0100;
        internal const ushort RightShoulder = 0x0200;
        internal const ushort BtnA = 0x1000;
        internal const ushort BtnB = 0x2000;
        internal const ushort BtnX = 0x4000;
        internal const ushort BtnY = 0x8000;

        [StructLayout(LayoutKind.Sequential)]
        internal struct RawGamepad
        {
            public ushort Buttons;
            public byte LeftTrigger;
            public byte RightTrigger;
            public short ThumbLX;
            public short ThumbLY;
            public short ThumbRX;
            public short ThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RawState
        {
            public uint PacketNumber;
            public RawGamepad Gamepad;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RawVibration
        {
            public ushort LeftMotorSpeed;
            public ushort RightMotorSpeed;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibrary(string name);
        [DllImport("kernel32.dll")]
        private static extern bool FreeLibrary(IntPtr module);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string proc);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate uint FnGetState(uint userIndex, out RawState state);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate uint FnSetState(uint userIndex, ref RawVibration vibration);

        private IntPtr dll;
        private FnGetState fnGetState;
        private FnSetState fnSetState;
        private uint activeUser;
        private ushort prevButtons;
        private bool prevLt, prevRt, prevMenuUp, prevMenuDown, prevMenuLeft, prevMenuRight;
        private double menuRepeatTimer, rumbleLeft, rumbleLow, rumbleHigh;
        private bool rumbleDirty, disposed;

        internal bool Connected { get; private set; }
        internal bool Active { get; private set; }

        internal GamepadInput()
        {
            string[] candidates = { "xinput1_4.dll", "xinput1_3.dll", "xinput9_1_0.dll" };
            for (int i = 0; i < candidates.Length; ++i)
            {
                IntPtr h = LoadLibrary(candidates[i]);
                if (h == IntPtr.Zero) continue;
                IntPtr pGet = GetProcAddress(h, "XInputGetState");
                if (pGet == IntPtr.Zero) { FreeLibrary(h); continue; }
                dll = h;
                fnGetState = (FnGetState)Marshal.GetDelegateForFunctionPointer(pGet, typeof(FnGetState));
                IntPtr pSet = GetProcAddress(h, "XInputSetState");
                if (pSet != IntPtr.Zero)
                    fnSetState = (FnSetState)Marshal.GetDelegateForFunctionPointer(pSet, typeof(FnSetState));
                break;
            }
        }

        internal static double NormalizeStick(short raw, double deadzone)
        {
            double v = raw < 0 ? raw / 32768.0 : raw / 32767.0;
            double abs = Math.Abs(v);
            if (abs <= deadzone) return 0;
            double scaled = (abs - deadzone) / (1.0 - deadzone);
            return Math.Sign(v) * Math.Min(1.0, scaled);
        }

        internal static void ComputeLookDelta(double rx, double ry, double dtSeconds, int sensitivity, bool invertY,
            out double yawDelta, out double pitchDelta)
        {
            double speed = 2.85 * (sensitivity / 100.0) * Math.Max(0.0, Math.Min(0.05, dtSeconds));
            // Cubic response curve gives fine crosshair control near center and snappy 180-turns at rim.
            double cx = Math.Sign(rx) * (0.35 * Math.Abs(rx) + 0.65 * rx * rx * Math.Abs(rx));
            double cy = Math.Sign(ry) * (0.35 * Math.Abs(ry) + 0.65 * ry * ry * Math.Abs(ry));
            yawDelta = cx * speed;
            pitchDelta = cy * speed * (invertY ? -0.78 : 0.78);
        }

        internal void TriggerRumble(double lowMotor, double highMotor, double durationSeconds)
        {
            if (!Connected || fnSetState == null) return;
            rumbleLow = Math.Max(rumbleLow, Math.Max(0, Math.Min(1, lowMotor)));
            rumbleHigh = Math.Max(rumbleHigh, Math.Max(0, Math.Min(1, highMotor)));
            rumbleLeft = Math.Max(rumbleLeft, Math.Max(0.04, Math.Min(0.6, durationSeconds)));
            rumbleDirty = true;
        }

        internal void StopRumble()
        {
            rumbleLeft = rumbleLow = rumbleHigh = 0;
            if (Connected && fnSetState != null)
            {
                var zero = new RawVibration();
                fnSetState(activeUser, ref zero);
            }
            rumbleDirty = false;
        }

        internal void Poll(GameFlow flow, double dtSeconds)
        {
            if (disposed || fnGetState == null || flow == null) return;
            RawState state = default(RawState);
            bool found = false;
            if (Connected && fnGetState(activeUser, out state) == 0) found = true;
            else
            {
                for (uint u = 0; u < 4; ++u)
                {
                    if (fnGetState(u, out state) == 0) { activeUser = u; found = true; break; }
                }
            }
            if (!found)
            {
                if (Connected)
                {
                    Connected = false;
                    Active = false;
                    flow.SetGamepadMove(0, 0);
                    prevButtons = 0;
                    prevLt = prevRt = false;
                }
                return;
            }
            Connected = true;
            ApplyState(flow, state.Gamepad, dtSeconds);
            UpdateRumble(dtSeconds);
        }

        private void UpdateRumble(double dt)
        {
            if (fnSetState == null) return;
            if (rumbleLeft > 0)
            {
                rumbleLeft = Math.Max(0, rumbleLeft - Math.Max(0, dt));
                double fade = rumbleLeft <= 0 ? 0 : Math.Min(1.0, rumbleLeft * 6.0);
                var vib = new RawVibration
                {
                    LeftMotorSpeed = (ushort)(65535 * rumbleLow * fade),
                    RightMotorSpeed = (ushort)(65535 * rumbleHigh * fade)
                };
                fnSetState(activeUser, ref vib);
                if (rumbleLeft <= 0) { rumbleLow = rumbleHigh = 0; rumbleDirty = false; }
            }
            else if (rumbleDirty)
            {
                StopRumble();
            }
        }

        internal void ApplyState(GameFlow flow, RawGamepad pad, double dtSeconds)
        {
            double lx = NormalizeStick(pad.ThumbLX, 0.22);
            double ly = NormalizeStick(pad.ThumbLY, 0.22);
            double rx = NormalizeStick(pad.ThumbRX, 0.18);
            double ry = NormalizeStick(pad.ThumbRY, 0.18);
            bool lt = pad.LeftTrigger > 60;
            bool rt = pad.RightTrigger > 60;
            ushort b = pad.Buttons;

            if (b != 0 || lt || rt || lx != 0 || ly != 0 || rx != 0 || ry != 0) Active = true;

            bool gameplay = flow.Playing || (flow.Page == GamePage.Room && flow.LobbyRoam);
            if (gameplay && !flow.AlbumOpen)
            {
                flow.SetGamepadMove(ly, lx);
                if (rx != 0 || ry != 0)
                {
                    double dyaw, dpitch;
                    ComputeLookDelta(rx, ry, dtSeconds, flow.Settings.Sensitivity, flow.Client.InvertY, out dyaw, out dpitch);
                    flow.LookRadians(dyaw, dpitch);
                }
                SyncEdge(flow, lt, prevLt, Keys.LButton);
                SyncEdge(flow, rt, prevRt, Keys.RButton);
                SyncButton(flow, b, prevButtons, BtnA, Keys.E);
                SyncButton(flow, b, prevButtons, BtnB, Keys.Space);
                SyncButton(flow, b, prevButtons, BtnX, Keys.G);
                SyncButton(flow, b, prevButtons, BtnY, Keys.C);
                SyncButton(flow, b, prevButtons, LeftShoulder, Keys.D1);
                SyncButton(flow, b, prevButtons, RightShoulder, Keys.D2);
                SyncButton(flow, b, prevButtons, LeftThumb, Keys.ShiftKey);
                SyncButton(flow, b, prevButtons, RightThumb, Keys.Z);
                SyncButton(flow, b, prevButtons, DpadUp, Keys.F);
                SyncButton(flow, b, prevButtons, DpadRight, Keys.V);
                SyncButton(flow, b, prevButtons, DpadLeft, Keys.T);
                SyncButton(flow, b, prevButtons, DpadDown, Keys.D7);
                SyncButton(flow, b, prevButtons, StartBtn, Keys.Escape);
                SyncButton(flow, b, prevButtons, BackBtn, Keys.Tab);
                prevMenuUp = prevMenuDown = prevMenuLeft = prevMenuRight = false;
            }
            else
            {
                flow.SetGamepadMove(0, 0);
                bool up = (b & DpadUp) != 0 || ly > 0.55;
                bool down = (b & DpadDown) != 0 || ly < -0.55;
                bool left = (b & DpadLeft) != 0 || lx < -0.55;
                bool right = (b & DpadRight) != 0 || lx > 0.55;
                bool anyDir = up || down || left || right;
                if (anyDir) menuRepeatTimer -= Math.Max(0, dtSeconds);
                else menuRepeatTimer = 0;

                if (up && (!prevMenuUp || menuRepeatTimer <= 0)) { Tap(flow, Keys.Up); menuRepeatTimer = prevMenuUp ? 0.14 : 0.30; }
                if (down && (!prevMenuDown || menuRepeatTimer <= 0)) { Tap(flow, Keys.Down); menuRepeatTimer = prevMenuDown ? 0.14 : 0.30; }
                if (left && (!prevMenuLeft || menuRepeatTimer <= 0)) { Tap(flow, Keys.Left); menuRepeatTimer = prevMenuLeft ? 0.14 : 0.30; }
                if (right && (!prevMenuRight || menuRepeatTimer <= 0)) { Tap(flow, Keys.Right); menuRepeatTimer = prevMenuRight ? 0.14 : 0.30; }

                prevMenuUp = up; prevMenuDown = down; prevMenuLeft = left; prevMenuRight = right;
                if (Pressed(b, prevButtons, BtnA)) Tap(flow, Keys.Enter);
                if (Pressed(b, prevButtons, BtnB)) Tap(flow, Keys.Escape);
                if (Pressed(b, prevButtons, StartBtn)) Tap(flow, Keys.Escape);
                if (Pressed(b, prevButtons, BackBtn)) Tap(flow, Keys.Tab);
                if (Pressed(b, prevButtons, BtnX) && flow.Page == GamePage.Door) Tap(flow, Keys.K);
                if (Pressed(b, prevButtons, BtnY) && (flow.Page == GamePage.Door || flow.Page == GamePage.Settings)) Tap(flow, Keys.L);
                if (Pressed(b, prevButtons, LeftShoulder) && flow.AlbumOpen) Tap(flow, Keys.Left);
                if (Pressed(b, prevButtons, RightShoulder) && flow.AlbumOpen) Tap(flow, Keys.Right);
            }

            prevButtons = b;
            prevLt = lt;
            prevRt = rt;
        }

        private static bool Pressed(ushort cur, ushort prev, ushort mask)
        {
            return (cur & mask) != 0 && (prev & mask) == 0;
        }

        private static void Tap(GameFlow flow, Keys key)
        {
            flow.Key(key, true);
            flow.Key(key, false);
        }

        private static void SyncEdge(GameFlow flow, bool cur, bool prev, Keys key)
        {
            if (cur != prev) flow.Key(key, cur);
        }

        private static void SyncButton(GameFlow flow, ushort cur, ushort prev, ushort mask, Keys key)
        {
            bool c = (cur & mask) != 0;
            bool p = (prev & mask) != 0;
            if (c != p) flow.Key(key, c);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            StopRumble();
            if (dll != IntPtr.Zero) { FreeLibrary(dll); dll = IntPtr.Zero; }
        }
    }
}
