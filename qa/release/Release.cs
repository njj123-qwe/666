using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static partial class Release
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(20);
        [DllImport("opengl32")] private static extern void glGetIntegerv(uint name, out int value);
        [DllImport("opengl32")] private static extern void glFinish();

        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
                string test = args[0].ToUpperInvariant();
                var file = typeof(OfficeWindow).Assembly.Location;
                Check.That(Path.GetFileName(file) == "OffDuty.exe" &&
                    Path.GetDirectoryName(file) == Path.GetFullPath("../十六楼 Windows"), "Unexpected installed player");
                Check.That(!Directory.Exists("Data") && !File.Exists("OffDuty.exe"), "Working directory needs to be empty");
                using (var sha = SHA256.Create())
                    Console.WriteLine("Installed {0} SHA256={1}", file,
                        BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file))).Replace("-",""));
                Console.WriteLine("CWD {0}",Environment.CurrentDirectory);
                Check.That(typeof(OfficeWindow).Assembly.EntryPoint.DeclaringType.FullName == "OffDuty.Desktop.Program" &&
                    typeof(OfficeWindow).Assembly.GetTypes().All(t => t.Namespace == null ||
                        !t.Namespace.EndsWith(".Tests",StringComparison.Ordinal)), "Developer entry in build");
                int executed = 0;
                if (test == "ALL" || test == "JOURNEY") { Journey(); ++executed; }
                if (test == "ALL" || test == "STRESS") { Stress(); ++executed; }
                if (test == "ALL" || test == "TIMING") { Timing(); ++executed; }
                if (test == "MOVIE" || (test=="ALL" && args.Length>1 && args[1].Length>0))
                {
                    Record(args[1]);
                    ++executed;
                }
                Check.That(executed>0, "No release test executed");
                Console.WriteLine("PASS {0} installed-player checks",executed);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.GetBaseException()); return 1; }
        }

        private static int Context()
        {
            FrameCapture.CheckContext();
            int samples, buffers;
            glGetIntegerv(0x80a8,out buffers);
            glGetIntegerv(0x80a9,out samples);
            Console.WriteLine("GL_SAMPLE_BUFFERS={0}, GL_SAMPLES={1}",buffers,samples);
            Check.That((buffers==1 && samples>=2) || (buffers==0 && samples==0),"Inconsistent MSAA");
            return samples;
        }

        private static OfficeWindow Window(int width)
        {
            return new OfficeWindow { FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false,
                ClientSize=new Size(width, width*9/16) };
        }

        private static void Tap(OfficeWindow window, Keys key)
        {
            foreach (int kind in new[] {0x100,0x101})
            {
                var message = Message.Create(window.Handle, kind, (IntPtr)key, IntPtr.Zero);
                Check.That(window.PreProcessMessage(ref message), "Menu key missed " + key);
                if (window.IsDisposed) break;
            }
        }

        private static void Feed(GameFlow game, PlayerIntent cmd)
        {
            Check.That(cmd.Target == null && !cmd.TapMode, "Synthetic target");
            game.Key(Keys.W, cmd.Forward>0);
            game.Key(Keys.S, cmd.Forward<0);
            game.Key(Keys.D, cmd.Strafe>0);
            game.Key(Keys.A, cmd.Strafe<0);
            game.Key(Keys.Space, cmd.Brake);
            game.Key(Keys.E, cmd.UseHeld);
            if (cmd.GrabPressed || cmd.GrabReleased) game.Click(cmd.GrabHeld,640,360,1280,720);
            game.Look((int)Math.Round(cmd.YawDelta/.0025),(int)Math.Round(-cmd.PitchDelta/.0025));
            game.Advance(Step);
        }

        private static PlayerIntent[] Route(GameFlow game)
        {
            var shift=game.Session.Shift;
            Check.That(!shift.Practice && shift.Revision=="0.2" &&
                game.Settings.Sensitivity==100 && !game.Settings.TapMode, "Non-default start");
            var pilot=new FirstRide(shift,game.Session.Simulation.Current.RoundId);
            var result=pilot.Route();
            Console.WriteLine("QA plan {0}{1} {2}",shift.Key,shift.Gear,pilot.Markers);
            return result;
        }

        private static void Journey()
        {
            // Window.Attach loads the normal random deck with no profile storage.
            // Never show/activate the form or call its audio-device initialization.
            var watch=Stopwatch.StartNew();
            var assets=OfficeAssets.Load();
            using (var window=Window(1920))
            {
                window.Attach(assets);
                var game=(GameFlow)typeof(OfficeWindow).GetProperty("Game",Hidden).GetValue(window,null);
                var surface=(WglSurface)typeof(OfficeWindow).GetField("surface",Hidden).GetValue(window);
                var render=typeof(OfficeWindow).GetMethod("Render",Hidden);
                var pcm=new short[960];
                Action<string> shot=delegate(string label) {
                    Check.That(!window.Visible && !window.ContainsFocus && !window.Capture, "Hidden host captured input");
                    Check.That((bool)render.Invoke(window,null), "No game frame");
                    using (FrameCapture.Read(window,"journey-"+label+".png")) { }
                    surface.Present();
                };
                int samples=Context();
                Check.That(game.Page==GamePage.Door && game.Room==null && game.Session.Shift==null &&
                    game.Hints.Gear=="" && game.Hints.Caption=="", "Door disclosed content");
                shot("door");
                Console.WriteLine("Cold hidden form incl first PNG {0:F2}ms {1} actual MSAA={2}",
                    watch.Elapsed.TotalMilliseconds,window.ClientSize,samples);
                // Query a second surface to account for driver fallback or
                // overrides. A supported lighter mode must reach the player.
                using (var probe=Window(1920))
                using (var light=Surface(probe,2))
                {
                    int supported=Context();
                    Check.That(samples==supported,"Interactive window missed supported 2x fallback: actual "+
                        samples+", supported "+supported);
                }
                surface.Activate();
                Tap(window,Keys.Enter);
                var sim=game.Session.Simulation;
                shot("start");
                Tap(window,Keys.Escape);
                game.Advance(TimeSpan.FromMilliseconds(400));
                Check.That(game.Session.Paused && sim.Current.Tick==0,"Pause advanced time");
                shot("pause");
                Tap(window,Keys.Escape);
                var route=Route(game);
                int peak=0,stamps=0;
                foreach (var cmd in route)
                {
                    Feed(game,cmd);
                    game.Mixer.Mix(pcm);
                    peak=Math.Max(peak,W4bPcm.Peak(pcm));
                    var state=sim.Current;
                    Check.That(state.Tick==cmd.Sequence && state.RoundId==cmd.RoundId,"Lost a real input tick");
                    if (state.Tick==92) shot("pickup");
                    if (state.Tick==227) shot("board");
                    if (state.Tick==376) shot("drive");
                    if (state.Stamped.Count>0)
                    {
                        ++stamps;
                        Console.WriteLine("STAMP {0} t={1} {2:F2}s score={3}",string.Concat(state.Stamped),
                            state.Tick,state.Tick*.02,state.Points);
                        shot("stamp-"+stamps);
                    }
                }
                Check.That(game.Page==GamePage.Results && sim.Current.Reason==RoundEnd.ClockOut &&
                    sim.Current.Points==300 && stamps==3 && peak>1000, "Win or mix missing");
                shot("win");
                for (int attempt=0;attempt<2;++attempt)
                {
                    var previous=game.Session.Simulation.Current;
                    Tap(window,Keys.Enter);
                    Check.That(game.Page==GamePage.Reopen && game.Session.Shift==null, "Retry leaked next draw");
                    shot("retry-"+attempt);
                    for (int n=0;n<15;++n) game.Advance(Step);
                    sim=game.Session.Simulation;
                    Check.That(game.Playing && sim.Current.RoundId>previous.RoundId && sim.Current.Points==0 &&
                        sim.Current.Delivered.Count==0 && sim.Current.Tick==0 && sim.Current.Remaining==9000 &&
                        game.Session.Summary==null && game.Room==null, "Stale next round");
                    if (attempt==1) break;
                    for (int n=0;n<9000;++n) game.Advance(Step);
                    Check.That(game.Page==GamePage.Results && !sim.Current.Passed &&
                        sim.Current.Reason==RoundEnd.Timeout && sim.Current.Tick==9000,"No actual timeout");
                    shot("loss");
                }
                shot("fresh");
                Tap(window,Keys.Escape);
                Tap(window,Keys.End);
                Tap(window,Keys.Enter);
                Check.That(game.Page==GamePage.Door,"Pause did not return to door");
                FrameCapture.CheckGl();
                Tap(window,Keys.Escape);
                Check.That(game.Exiting && window.IsDisposed,"Hidden host did not close");
                Console.WriteLine("PASS 3 stamps, 300, PCM peak {0}, retry, timeout at 9000, retry, pause, door, exit",peak);
            }
            FrameCapture.CheckReleased();
        }

        private static GameFlow Solo(OfficeAssets assets, int seed, string profile=null)
        {
            return new GameFlow(new Deck(assets.Roster,seed),new PlayerProfile(profile),
                new GameMixer(assets),assets.Csv);
        }

        // Two identical control passes. The second compares every mixed
        // sample while streaming the matching real game back buffer.
        private static void Record(string encoder)
        {
            var assets=OfficeAssets.Load();
            using (var window=Window(1920))
            using (var surface=Surface(window,2))
            using (var canvas=new Canvas3D(assets))
            using (var screen=new GameScreen(canvas))
            {
                Context();
                var sound=new List<short>();
                var pcm=new short[960];
                for (int pass=0;pass<2;++pass)
                using (var game=Solo(assets,7,Path.GetFullPath("profile-"+pass)))
                using (var clip=pass==0 ? null : new GlMovie(window,encoder,"十六楼-完整一班.mp4",50,"W4b-premix.wav"))
                {
                    int frames=0;
                    Action present=delegate {
                        game.Mixer.Mix(pcm);
                        if (pass==0) sound.AddRange(pcm);
                        else
                        {
                            for (int i=0;i<pcm.Length;++i)
                                Check.That(sound[frames*960+i]==pcm[i],"Control passes produced different audio");
                            screen.Draw(1920,1080,game);
                            if (frames==35 || frames==163 || frames==280 || frames==450 ||
                                frames==512 || frames==537 || frames==695 || frames==1075 || frames==1330)
                                using (FrameCapture.Read(window,"film-"+frames+".png")) { }
                            clip.Capture();
                            surface.Present();
                        }
                        ++frames;
                    };
                    for (int i=0;i<75;i++) { game.Advance(Step); present(); }
                    C1Case.Press(game,Keys.Enter);
                    Check.That(game.Session.Shift.Hazard=="T", "QA train draw changed");
                    foreach (var cmd in Route(game)) { Feed(game,cmd); present(); }
                    var end=game.Session.Simulation.Current;
                    Check.That(game.Page==GamePage.Results && game.Best!=null && game.Best.HighScore==300 &&
                        end.Reason==RoundEnd.ClockOut && end.Points==300,"Missing actual results");
                    for (int i=0;i<120;i++) { game.Advance(Step); present(); }
                    Check.That(sound.Count==frames*960 && frames==195+end.Tick,"Recording duration differs from controls");
                    if (pass==0) W4bPcm.Save("premix",sound.ToArray());
                    else
                    {
                        Check.That(frames==clip.Frames,"Truncated movie");
                        Console.WriteLine("PASS uncut {0} frames, {1:F2}s, {2} PCM matched, score {3}",
                            frames,frames*.02,sound.Count,end.Points);
                    }
                }
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
        }

        private static WglSurface Surface(OfficeWindow window,int samples)
        {
            // Compare requested sample counts on the same installed code.
            return (WglSurface)Activator.CreateInstance(typeof(WglSurface),Hidden,null,
                new object[]{window,samples},CultureInfo.InvariantCulture);
        }
    }
}
