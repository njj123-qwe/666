using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    public sealed class OfficeWindow : Form
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeMessage
        {
            public IntPtr Handle;
            public uint Msg;
            public IntPtr WParam, LParam;
            public uint Time;
            public Point Point;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WinRect { public int Left, Top, Right, Bottom; }

        [DllImport("user32")] private static extern bool PeekMessage(out NativeMessage msg, IntPtr hWnd, uint min, uint max, uint remove);
        [DllImport("user32")] private static extern bool TranslateMessage(ref NativeMessage msg);
        [DllImport("user32")] private static extern IntPtr DispatchMessage(ref NativeMessage msg);
        [DllImport("user32")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
        [DllImport("winmm")] private static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm")] private static extern uint timeEndPeriod(uint period);

        private const double UncappedFrameMs = 1000.0 / 240.0;
        private const double BackgroundFrameMs = 20.0;

        private readonly Icon appIcon;
        private readonly Stopwatch frame = new Stopwatch();
        private readonly Stopwatch pace = new Stopwatch();
        private WglSurface surface;
        private Canvas3D canvas;
        private GameScreen display;
        private WaveOutput sound;
        private readonly PlayMouse mouse;
        private bool active, loopHooked, timerPeriod, borderlessFullscreen;
        private FormBorderStyle savedBorder = FormBorderStyle.Sizable;
        private FormWindowState savedState = FormWindowState.Normal;
        private Rectangle savedBounds;
        private Point pointer;
        private bool havePointer;
        private bool ignoreDoubleClick;
        internal GameFlow Game {get;private set;}
        internal bool IsFullscreen {get{return borderlessFullscreen;}}

        public OfficeWindow()
        {
            Text = Loc.AppTitle();
#if OFFDUTY_APPLICATION
            appIcon = Icon.ExtractAssociatedIcon(typeof(OfficeWindow).Assembly.Location);
            if (appIcon != null) Icon = appIcon;
#else
            appIcon = null;
#endif
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            Screen screen = Screen.FromPoint(Cursor.Position);
            if (screen == null) screen = Screen.PrimaryScreen;
            Rectangle work = screen.WorkingArea;
            // Size relative to the active monitor's physical working area so high-DPI
            // displays (e.g. 4K@200%) open at a legible window while fitting smaller screens.
            int maxW = Math.Max(480, work.Width - 48);
            int maxH = Math.Max(300, work.Height - 96);
            int targetW = (int)Math.Round(work.Width * 0.78);
            int targetH = (int)Math.Round(work.Height * 0.78);
            if (targetW < 960 && maxW >= 960) targetW = 960;
            if (targetH < 540 && maxH >= 540) targetH = 540;
            targetW = Math.Min(targetW, Math.Min(maxW, 2560));
            targetH = Math.Min(targetH, Math.Min(maxH, 1440));
            double fit = Math.Min(targetW / 16.0, targetH / 9.0);
            ClientSize = new Size(Math.Max(480, (int)Math.Round(fit * 16.0)),
                Math.Max(300, (int)Math.Round(fit * 9.0)));
            if (Width > work.Width || Height > work.Height)
            {
                Size chrome = Size - ClientSize;
                int availW = Math.Max(480, work.Width - chrome.Width);
                int availH = Math.Max(300, work.Height - chrome.Height);
                double shrink = Math.Min(availW / 16.0, availH / 9.0);
                ClientSize = new Size(Math.Max(480, (int)Math.Floor(shrink * 16.0)),
                    Math.Max(300, (int)Math.Floor(shrink * 9.0)));
            }
            MinimumSize = new Size(480, 300);
            SetStyle(ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint, true);
            mouse=new PlayMouse(this);
            ResizeRedraw = true;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var value = base.CreateParams;
                value.ClassStyle |= 0x20; // CS_OWNDC
                return value;
            }
        }

        public void Attach(OfficeAssets assets)
        {
            // Legacy no-profile harnesses exercise the original six fixed shifts.
            Attach(assets,new PlayerProfile(null),new Deck(assets.Roster,Environment.TickCount));
        }

        internal void Attach(OfficeAssets assets,PlayerProfile profile)
        {
#if OFFDUTY_SHIFT_TRIAL
            // The W3 trial replaces one card in the classic six-shift bag.
            Attach(assets,profile,new Deck(assets.Roster,Environment.TickCount));
#else
            Attach(assets,profile,Deck.ForTower(assets.Roster,Environment.TickCount));
#endif
        }

        private void Attach(OfficeAssets assets,PlayerProfile profile,Deck deck)
        {
            if (surface != null) throw new InvalidOperationException("窗口已绑定渲染设备");
            // Keep the 50-unit settings rows at least 28 px tall while still
            // leaving room for the window frame on an 800 x 600 desktop.
            MinimumSize=SizeFromClientSize(new Size(720,405));
            var mixer = new GameMixer(assets);
            mixer.MusicEnabled = deck.IsTower;
            Game = new GameFlow(deck,profile,mixer,assets.Csv,assets.Roster.Practice);
            Text = Loc.AppTitle();
            // Default 2x MSAA lowers fill cost for integrated GPUs; user-configurable (0/2/4x).
            surface = new WglSurface(this,Game.Client.MsaaSamples);
            Game.ActiveMsaa = surface.Samples;
            canvas = new Canvas3D(assets);
            display = new GameScreen(canvas);
        }

        internal void ApplyFullscreen(bool fullscreen)
        {
            if (!IsHandleCreated || !Visible || borderlessFullscreen == fullscreen) return;
            if (fullscreen)
            {
                savedBorder = FormBorderStyle;
                savedState = WindowState;
                savedBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                borderlessFullscreen = true;
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = Screen.FromControl(this).Bounds;
            }
            else
            {
                borderlessFullscreen = false;
                FormBorderStyle = savedBorder;
                if (savedBounds.Width > 0 && savedBounds.Height > 0) Bounds = savedBounds;
                if (savedState == FormWindowState.Maximized) WindowState = FormWindowState.Maximized;
            }
            mouse.Sync(active && Game != null && Game.MouseLocked);
            Invalidate();
        }

        private void SetTimerPeriod(bool enable)
        {
            if (timerPeriod == enable) return;
            if (enable)
            {
                if (timeBeginPeriod(1) == 0) timerPeriod = true;
            }
            else
            {
                timeEndPeriod(1);
                timerPeriod = false;
            }
        }

        private void StartLoop()
        {
            if (loopHooked || !Visible || Game == null || !IsHandleCreated) return;
            loopHooked = true;
            SetTimerPeriod(true);
            pace.Restart();
            Application.Idle += OnIdle;
            Invalidate();
        }

        private void StopLoop()
        {
            if (loopHooked)
            {
                Application.Idle -= OnIdle;
                loopHooked = false;
            }
            SetTimerPeriod(false);
            pace.Stop();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if(Game!=null)
            {
                Game.SmoothRender=true;
                if(surface!=null) surface.SetVSync(Game.Client.VSync);
                if(Game.Client.BorderlessFullscreen) ApplyFullscreen(true);
                if(sound==null) sound=new WaveOutput(Game.Mixer);
                if(active || Game.Room!=null) StartLoop();
            }
        }

        private void DrainRawMouseQueue()
        {
            // High-polling (1000Hz-4000Hz) gaming mice flood WM_INPUT (0x00FF) every 0.25-1ms.
            // Dispatching queued WM_INPUT directly prevents OnIdle from aborting and starving frame rendering!
            NativeMessage raw;
            for (int n = 0; n < 64 && PeekMessage(out raw, Handle, 0x00FF, 0x00FF, 1); ++n)
                DispatchMessage(ref raw);
        }

        private void OnIdle(object sender, EventArgs e)
        {
            NativeMessage msg;
            while (loopHooked && IsHandleCreated && !IsDisposed && Game != null &&
                (active || Game.Room != null))
            {
                DrainRawMouseQueue();
                if (PeekMessage(out msg, IntPtr.Zero, 0, 0, 0))
                {
                    if (msg.Msg == 0x00FF)
                    {
                        DrainRawMouseQueue();
                        continue;
                    }
                    break;
                }
                pace.Restart();
                StepFrame();
                if (!active && Game.Room == null)
                {
                    StopLoop();
                    frame.Stop();
                    break;
                }
                bool minimized = WindowState == FormWindowState.Minimized;
                bool vsyncActive = surface != null && Game.Client.VSync && surface.HasSwapControl;
                if (!active || minimized)
                {
                    double target = minimized ? 16.0 : BackgroundFrameMs;
                    double left = target - pace.Elapsed.TotalMilliseconds;
                    if (left > 1.0) Thread.Sleep((int)left);
                }
                else if (!vsyncActive)
                {
                    double left = UncappedFrameMs - pace.Elapsed.TotalMilliseconds;
                    if (left > 1.5) Thread.Sleep((int)(left - 1.0));
                    while (pace.Elapsed.TotalMilliseconds < UncappedFrameMs)
                    {
                        DrainRawMouseQueue();
                        if (PeekMessage(out msg, IntPtr.Zero, 0, 0, 0) && msg.Msg != 0x00FF) break;
                        Thread.SpinWait(20);
                    }
                }
            }
        }

        private void StepFrame()
        {
            if(Game==null || (!active && Game.Room==null)) return;
            if(surface!=null) surface.SetVSync(Game.Client.VSync);
            if(Visible && borderlessFullscreen!=Game.Client.BorderlessFullscreen)
                ApplyFullscreen(Game.Client.BorderlessFullscreen);
            mouse.Sync(active && Game.MouseLocked);
            if(active) mouse.Sample(Game);
            var elapsed=frame.Elapsed;
            frame.Restart();
            if(active) Game.PollGamepad(elapsed.TotalSeconds);
            var page=Game.Page;
            // Arcade micro hit-stop (32-55ms solo visual freeze on crits, Boss KOs & Microwave blasts).
            // Never stalls multiplayer lockstep simulation.
            if(Game.Room==null && Game.Playing && Game.HitStopRemain>0)
                Game.ConsumeHitStop(elapsed.TotalSeconds);
            else
                Game.Advance(elapsed);
            if(page!=Game.Page) Transition();
            if(Game!=null && !Game.Exiting) Draw();
        }

        private void Draw()
        {
            if(Render()) surface.Present();
        }

        internal bool Render()
        {
            if (display==null || Game==null || ClientSize.Width<=0 || ClientSize.Height<=0 ||
                WindowState==FormWindowState.Minimized) return false;
            Loc.Sync(Game.Client);
            string title = Loc.AppTitle();
            if (Text != title) Text = title;
            surface.Activate();
            display.Draw(ClientSize.Width,ClientSize.Height,Game);
            return true;
        }

        protected override void OnPaint(PaintEventArgs e) { Draw(); }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            active=true;
            if(Game!=null) Game.Focus(true);
            if(Game==null || Game.Room==null || !frame.IsRunning) frame.Restart();
            if(Visible) StartLoop();
        }

        private void StopInput()
        {
            active=false;
            if(Game==null || Game.Room==null) {StopLoop();frame.Stop();}
            mouse.Release();
            if(Game!=null) Game.Focus(false);
            if (IsHandleCreated && Capture) Capture = false;
        }

        protected override void OnDeactivate(EventArgs e)
        {
            StopInput();
            base.OnDeactivate(e);
        }

        private void Transition()
        {
            if(Game.Exiting) {Close();return;}
            if(Game.Room==null) frame.Restart();
            havePointer=false;
            mouse.Sync(active && Game.MouseLocked);
            if(active) Invalidate();
        }

        public override bool PreProcessMessage(ref Message msg)
        {
            return ProcessKeyMessage(ref msg, ModifierKeys);
        }

        internal bool ProcessKeyMessage(ref Message msg, Keys modifiers)
        {
            // Alt+Enter toggles borderless fullscreen without leaking Enter into gameplay/menus.
            if(Game!=null && msg.Msg==0x104 && (Keys)msg.WParam.ToInt32()==Keys.Enter &&
                (msg.LParam.ToInt64() & 0x20000000)!=0)
            {
                if((msg.LParam.ToInt64() & 0x40000000)==0)
                {
                    Game.ToggleFullscreen();
                    ApplyFullscreen(Game.Client.BorderlessFullscreen);
                }
                return true;
            }
            // Alt can turn an ordinary key's release into WM_SYSKEYUP.
            // Clear our held state and leave system shortcuts to WinForms.
            if(Game!=null && msg.Msg==0x105)
                Game.Key((Keys)msg.WParam.ToInt32(),false);
            if(Game==null || (msg.Msg!=0x100 && msg.Msg!=0x101))
                return base.PreProcessMessage(ref msg);
            Keys key=(Keys)msg.WParam.ToInt32();
            if(key==Keys.F11)
            {
                if(msg.Msg==0x100 && (msg.LParam.ToInt64() & 0x40000000)==0)
                {
                    Game.ToggleFullscreen();
                    ApplyFullscreen(Game.Client.BorderlessFullscreen);
                }
                return true;
            }
            if(Game.Page==GamePage.Join && key==Keys.V && (modifiers & Keys.Control)!=0)
            {
                if(msg.Msg==0x100)
                {
                    try { Game.Paste(Clipboard.GetText()); }
                    catch(System.Runtime.InteropServices.ExternalException) {Game.Paste("");}
                }
                return true;
            }
            switch(key)
            {
                case Keys.W:case Keys.A:case Keys.S:case Keys.D:
                case Keys.E:case Keys.R:case Keys.Q:case Keys.Space:case Keys.F9:case Keys.F:
                case Keys.G:case Keys.D1:case Keys.D2:case Keys.D3:case Keys.D4:case Keys.D5:case Keys.D6:case Keys.D7:
                case Keys.B:case Keys.V:case Keys.X:case Keys.L:case Keys.C:case Keys.J:case Keys.K:case Keys.I:case Keys.T:case Keys.Z:case Keys.M:
                case Keys.ShiftKey:case Keys.LShiftKey:case Keys.RShiftKey:
                case Keys.Home:case Keys.End:case Keys.Tab:case Keys.Enter:case Keys.Escape:
                case Keys.Up:case Keys.Down:case Keys.Left:case Keys.Right:break;
                default:
                    // Finish a key pressed on the Join or Host passcode field
                    // even when Enter or Escape changed the menu first.
                    bool editing=Game.Page==GamePage.Join || (Game.Page==GamePage.Host && Game.HostPasscodeFocused);
                    bool textKey=(key>=Keys.D0 && key<=Keys.D9) || (key>=Keys.NumPad0 && key<=Keys.NumPad9) ||
                        (key>=Keys.A && key<=Keys.Z) || key==Keys.Back || key==Keys.Delete ||
                        key==Keys.OemPeriod || key==Keys.OemSemicolon || key==Keys.Decimal || key==Keys.Divide;
                    if((!editing && msg.Msg==0x100) || !textKey)
                        return base.PreProcessMessage(ref msg);
                    break;
            }
            if(msg.Msg==0x100 && (msg.LParam.ToInt64() & 0x40000000)!=0) return true;
            var page=Game.Page;
            bool lockedBefore=Game.MouseLocked;
            Game.SetShiftHeld((modifiers & Keys.Shift)!=0);
            Game.Key(key,msg.Msg==0x100);
            if(Game.Page!=page || Game.MouseLocked!=lockedBefore || Game.Exiting) Transition();
            return true;
        }

        protected override void WndProc(ref Message m)
        {
            // WinForms reports the second down of a quick pair as a double click.
            // A release can arrive on the pause page. Let GameFlow clear its key.
            if(Game!=null && (m.Msg==0x204 || m.Msg==0x205 || m.Msg==0x206))
            {
                Game.Key(Keys.RButton,m.Msg!=0x205);
                return;
            }
            if(m.Msg==0x02E0 && !borderlessFullscreen && m.LParam!=IntPtr.Zero) // WM_DPICHANGED
            {
                var r=(WinRect)Marshal.PtrToStructure(m.LParam,typeof(WinRect));
                SetWindowPos(Handle,IntPtr.Zero,r.Left,r.Top,r.Right-r.Left,r.Bottom-r.Top,0x0014);
                m.Result=IntPtr.Zero;
                return;
            }
            if(m.Msg==0xff && Game!=null && active) mouse.Input(m.LParam,Game);
            if(m.Msg==0x231 && Game!=null && Game.Playing) // WM_ENTERSIZEMOVE
            {
                Game.Key(Keys.Escape,true);
                Game.Key(Keys.Escape,false);
                Transition();
            }
            base.WndProc(ref m);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if(!active || Game==null || Game.MouseLocked) return;
            if(havePointer && e.Location==pointer) return;
            havePointer=true;
            pointer=e.Location;
            Game.Pointer(e.X,e.Y,ClientSize.Width,ClientSize.Height);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if(!active || Game==null || e.Button!=MouseButtons.Left) return;
            if(e.Clicks>1 && ignoreDoubleClick) return;
            ignoreDoubleClick=false;
            Game.Click(true,e.X,e.Y,ClientSize.Width,ClientSize.Height);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if(!active || Game==null || e.Button!=MouseButtons.Left) return;
            var page=Game.Page;
            bool lockedBefore=Game.MouseLocked;
            Game.Click(false,e.X,e.Y,ClientSize.Width,ClientSize.Height);
            if(Game.Page!=page || Game.MouseLocked!=lockedBefore || Game.Exiting)
            {
                ignoreDoubleClick=true;
                Transition();
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            StopInput();
            StopLoop();
            frame.Stop();
            if(Game!=null) Game.Dispose();
            if(sound!=null) {sound.Dispose();sound=null;}
            if (surface != null)
            {
                surface.Activate();
                if(display!=null) display.Dispose();
                if (canvas != null) canvas.Dispose();
                surface.Dispose();
                display=null;
                Game=null;
                canvas = null;
                surface = null;
            }
            base.OnHandleDestroyed(e);
        }

        protected override void Dispose(bool disposing)
        {
            StopLoop();
            base.Dispose(disposing);
            if (disposing && appIcon != null) appIcon.Dispose();
        }
    }
}
