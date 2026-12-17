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

        [DllImport("user32")] private static extern bool PeekMessage(out NativeMessage msg, IntPtr hWnd, uint min, uint max, uint remove);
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
        private bool active, loopHooked, timerPeriod;
        private Point pointer;
        private bool havePointer;
        private bool ignoreDoubleClick;
        internal GameFlow Game {get;private set;}

        public OfficeWindow()
        {
            Text = "下班了，捞人！";
#if OFFDUTY_APPLICATION
            appIcon = Icon.ExtractAssociatedIcon(typeof(OfficeWindow).Assembly.Location);
            if (appIcon != null) Icon = appIcon;
#else
            appIcon = null;
#endif
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            double scale = Math.Min(1, Math.Min((work.Width - 48) / 1280.0, (work.Height - 96) / 720.0));
            ClientSize = new Size((int)(1280 * scale), (int)(720 * scale));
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
            Game = new GameFlow(deck,profile,new GameMixer(assets),assets.Csv,assets.Roster.Practice);
            // Default 2x MSAA lowers fill cost for integrated GPUs; user-configurable (0/2/4x).
            surface = new WglSurface(this,Game.Client.MsaaSamples);
            canvas = new Canvas3D(assets);
            display = new GameScreen(canvas);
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
                if(sound==null) sound=new WaveOutput(Game.Mixer);
                if(active || Game.Room!=null) StartLoop();
            }
        }

        private void OnIdle(object sender, EventArgs e)
        {
            NativeMessage msg;
            while (loopHooked && IsHandleCreated && !IsDisposed && Game != null &&
                (active || Game.Room != null) && !PeekMessage(out msg, IntPtr.Zero, 0, 0, 0))
            {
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
                    while (pace.Elapsed.TotalMilliseconds < UncappedFrameMs &&
                        !PeekMessage(out msg, IntPtr.Zero, 0, 0, 0))
                        Thread.SpinWait(20);
                }
            }
        }

        private void StepFrame()
        {
            if(Game==null || (!active && Game.Room==null)) return;
            if(surface!=null) surface.SetVSync(Game.Client.VSync);
            mouse.Sync(active && Game.Playing);
            if(active) mouse.Sample(Game);
            var elapsed=frame.Elapsed;
            frame.Restart();
            var page=Game.Page;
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
            mouse.Sync(active && Game.Playing);
            if(active) Invalidate();
        }

        public override bool PreProcessMessage(ref Message msg)
        {
            return ProcessKeyMessage(ref msg, ModifierKeys);
        }

        internal bool ProcessKeyMessage(ref Message msg, Keys modifiers)
        {
            // Alt can turn an ordinary key's release into WM_SYSKEYUP.
            // Clear our held state and leave system shortcuts to WinForms.
            if(Game!=null && msg.Msg==0x105)
                Game.Key((Keys)msg.WParam.ToInt32(),false);
            if(Game==null || (msg.Msg!=0x100 && msg.Msg!=0x101))
                return base.PreProcessMessage(ref msg);
            Keys key=(Keys)msg.WParam.ToInt32();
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
                case Keys.G:case Keys.D1:case Keys.D2:case Keys.B:case Keys.V:
                case Keys.Home:case Keys.End:case Keys.Tab:case Keys.Enter:case Keys.Escape:
                case Keys.Up:case Keys.Down:case Keys.Left:case Keys.Right:break;
                default:
                    // Finish a number key that was pressed on the address
                    // page even when Enter or Escape changed the menu first.
                    if((Game.Page!=GamePage.Join && msg.Msg==0x100) || !((key>=Keys.D0 && key<=Keys.D9) ||
                        (key>=Keys.NumPad0 && key<=Keys.NumPad9) || key==Keys.Back || key==Keys.Delete ||
                        key==Keys.OemPeriod || key==Keys.OemSemicolon || key==Keys.Decimal || key==Keys.Divide))
                        return base.PreProcessMessage(ref msg);
                    break;
            }
            if(msg.Msg==0x100 && (msg.LParam.ToInt64() & 0x40000000)!=0) return true;
            var page=Game.Page;
            Game.Key(key,msg.Msg==0x100);
            if(Game.Page!=page || Game.Exiting) Transition();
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
            if(!active || Game==null || Game.Playing) return;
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
            Game.Click(false,e.X,e.Y,ClientSize.Width,ClientSize.Height);
            if(Game.Page!=page || Game.Exiting)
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
