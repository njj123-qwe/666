using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    internal static class ClientPolishCase
    {
        private sealed class ProbePainter : SignPainter
        {
            internal ProbePainter(Canvas3D g) : base(g) {}
            internal void RenderNumeric(string text)
            {
                Begin(1);
                double w = Width(text, 22);
                OffDuty.Desktop.Tests.Check.That(w > 0, "Zero width for " + text);
                Type(text, 200, 100, 22, White);
            }
        }

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            WindowKeyDispatch(assets);
            CameraAndInterpolation(assets);
            ReleaseGraceAndToggleOverlays(assets);
            LruCacheAndDigitGlyphs(assets);
            CrashLoggingAndSoftFail(assets);
            SettingsPersistenceAndTabs(assets);
            BeginnerHintAndSubtitles(assets);
        }

        private static Message KeyMsg(IntPtr handle, int msg, Keys key, long lparam = 0)
        {
            return Message.Create(handle, msg, (IntPtr)(int)key, (IntPtr)lparam);
        }

        // Item 2 (Keys.V + Join Ctrl+V through PreProcessMessage) & Item 9 (F11 / Alt+Enter).
        private static void WindowKeyDispatch(OfficeAssets assets)
        {
            string dir = Path.GetFullPath("Polish-keys-" + Guid.NewGuid().ToString("N"));
            string previousClip = null;
            bool hadText = false;
            try
            {
                if (Clipboard.ContainsText())
                {
                    hadText = true;
                    previousClip = Clipboard.GetText();
                }
            }
            catch (Exception) { hadText = false; }

            try
            {
                using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None,
                    ClientSize = new Size(960, 540) })
                {
                    window.Attach(assets, new PlayerProfile(dir));
                    var game = window.Game;
                    Check.That(game != null && game.Page == GamePage.Door && game.Tower, "Window did not attach to Door");

                    // 1. Real WM_KEYDOWN / WM_KEYUP for Keys.V through PreProcessMessage starts 23F rehearsal.
                    var downV = KeyMsg(window.Handle, 0x100, Keys.V);
                    var upV = KeyMsg(window.Handle, 0x101, Keys.V);
                    bool handledDown = window.PreProcessMessage(ref downV);
                    bool handledUp = window.PreProcessMessage(ref upV);
                    Check.That(handledDown && handledUp && game.Playing && game.Rehearsal &&
                        game.Session.Simulation.Effects.Showdown.Floor(0).Number == 23,
                        "WM_KEYDOWN Keys.V through PreProcessMessage did not start 23F rehearsal");

                    // 2. Return to Door -> Lan -> Join and verify Ctrl+V paste still works.
                    game.Key(Keys.Escape, true); game.Key(Keys.Escape, false);
                    Check.That(game.Page == GamePage.Pause, "Did not pause rehearsal");
                    game.Key(Keys.Down, true); game.Key(Keys.Down, false);
                    game.Key(Keys.Down, true); game.Key(Keys.Down, false);
                    game.Key(Keys.Enter, true); game.Key(Keys.Enter, false);
                    Check.That(game.Page == GamePage.Door, "Did not return to Door");
                    game.Key(Keys.Down, true); game.Key(Keys.Down, false);
                    game.Key(Keys.Enter, true); game.Key(Keys.Enter, false); // Lan
                    game.Key(Keys.Down, true); game.Key(Keys.Down, false);
                    game.Key(Keys.Enter, true); game.Key(Keys.Enter, false); // Join
                    Check.That(game.Page == GamePage.Join, "Did not open Join page");

                    Clipboard.SetText("192.168.1.42:47777");
                    var pasteDown = KeyMsg(window.Handle, 0x100, Keys.V);
                    var pasteUp = KeyMsg(window.Handle, 0x101, Keys.V);
                    Check.That(window.ProcessKeyMessage(ref pasteDown, Keys.Control) &&
                        window.ProcessKeyMessage(ref pasteUp, Keys.Control),
                        "Ctrl+V not handled on Join page");
                    Check.That(game.Address == "192.168.1.42:47777",
                        "Ctrl+V did not paste address on Join page: " + game.Address);

                    // 3. F11 and Alt+Enter toggle BorderlessFullscreen without leaving Join page.
                    Check.That(!game.Client.BorderlessFullscreen, "Expected windowed default");
                    var f11 = KeyMsg(window.Handle, 0x100, Keys.F11);
                    Check.That(window.PreProcessMessage(ref f11) && game.Client.BorderlessFullscreen,
                        "F11 did not enable borderless fullscreen");
                    var altEnter = KeyMsg(window.Handle, 0x104, Keys.Enter, 0x20000000L);
                    Check.That(window.PreProcessMessage(ref altEnter) && !game.Client.BorderlessFullscreen &&
                        game.Page == GamePage.Join,
                        "Alt+Enter did not disable fullscreen cleanly");
                }
            }
            finally
            {
                try
                {
                    if (hadText && previousClip != null) Clipboard.SetText(previousClip);
                }
                catch (Exception) {}
            }
            FrameCapture.CheckReleased();
        }

        // Item 1: unconsumed mouse delta peek (zero double-counting, pitch clamp, InvertY) & Fraction interpolation.
        private static void CameraAndInterpolation(OfficeAssets assets)
        {
            string dir = Path.GetFullPath("Polish-cam-" + Guid.NewGuid().ToString("N"));
            using (var game = new GameFlow(Deck.ForTower(assets.Roster, 19), new PlayerProfile(dir),
                new GameMixer(assets), assets.Csv))
            {
                game.SmoothRender = true;
                var trip = TowerKeysCase.Start(game);
                var sim = trip.Sim;
                double baseYaw = sim.Player(0).Yaw;
                double basePitch = sim.Player(0).Pitch;

                // Mouse delta is immediately reflected in rendered view before next 20 ms tick.
                game.LookRaw(100, -40);
                var peeked = game.RenderViewFor(sim.Player(0), 0, sim.Current.RoundId, true);
                double expectedYaw = Math.Atan2(Math.Sin(baseYaw + 100 * GameInput.MouseGain),
                    Math.Cos(baseYaw + 100 * GameInput.MouseGain));
                double expectedPitch = basePitch + 40 * GameInput.MouseGain;
                Check.That(Math.Abs(sim.Player(0).Yaw - baseYaw) < 1e-9, "LookRaw mutated sim before tick");
                Check.That(Math.Abs(peeked.Yaw - expectedYaw) < 1e-6 &&
                    Math.Abs(peeked.Pitch - expectedPitch) < 1e-6,
                    "RenderViewFor did not peek unconsumed mouse look");

                // Stepping 1 tick consumes the delta into simulation with zero double-counting.
                game.Advance(TimeSpan.FromMilliseconds(20));
                var afterTick = game.RenderViewFor(sim.Player(0), 0, sim.Current.RoundId, true);
                Check.That(Math.Abs(sim.Player(0).Yaw - expectedYaw) < 1e-6 &&
                    Math.Abs(afterTick.Yaw - expectedYaw) < 1e-6,
                    "Look delta double-counted or dropped after tick");

                // Pitch clamps cleanly to PitchLimit.
                game.LookRaw(0, -100000);
                var clamped = game.RenderViewFor(sim.Player(0), 0, sim.Current.RoundId, true);
                Check.That(Math.Abs(clamped.Pitch - GameInput.PitchLimit) < 1e-6, "Pitch peek did not clamp");
                game.Advance(TimeSpan.FromMilliseconds(20));

                // Bring pitch back toward center, then verify InvertY flips vertical mouse delta sign.
                game.LookRaw(0, 600);
                game.Advance(TimeSpan.FromMilliseconds(20));
                double pCenter = sim.Player(0).Pitch;
                game.LookRaw(0, 50);
                var normalDown = game.RenderViewFor(sim.Player(0), 0, sim.Current.RoundId, true);
                Check.That(normalDown.Pitch < pCenter, "Normal positive dy should look down");
                game.Advance(TimeSpan.FromMilliseconds(20));

                game.Client.InvertY = true;
                double pBefore = sim.Player(0).Pitch;
                game.LookRaw(0, 50);
                var inverted = game.RenderViewFor(sim.Player(0), 0, sim.Current.RoundId, true);
                Check.That(inverted.Pitch > pBefore, "InvertY did not flip vertical mouse direction");
                game.Client.InvertY = false;
                game.Advance(TimeSpan.FromMilliseconds(20));

                // Sub-tick interpolation via FrameClock.Fraction (10 ms = 0.5 tick).
                game.Key(Keys.W, true);
                for (int i = 0; i < 6; ++i) game.Advance(TimeSpan.FromMilliseconds(20));
                var prevPos = sim.Player(0).Position;
                game.Advance(TimeSpan.FromMilliseconds(20));
                var currPos = sim.Player(0).Position;
                Check.That(prevPos.DistanceTo(currPos) > .02, "Player did not move during interpolation check");
                game.Advance(TimeSpan.FromMilliseconds(10));
                Check.That(Math.Abs(game.RenderFraction - 0.5) < 1e-6, "Expected 0.5 frame fraction");
                var midView = game.RenderViewFor(sim.Player(0), 0, sim.Current.RoundId, true);
                var midPos = new PlanPoint(midView.Eye.X, midView.Eye.Z);
                var expectedMid = new PlanPoint((prevPos.X + currPos.X) * 0.5, (prevPos.Y + currPos.Y) * 0.5);
                Check.That(midPos.DistanceTo(expectedMid) < 1e-5, "Sub-tick position interpolation mismatch");
                game.Key(Keys.W, false);
                game.Advance(TimeSpan.FromMilliseconds(10));
            }
        }

        // Item 3 (100 ms post-release RMB fire grace) & Item 4 (Tab/B toggle mode).
        private static void ReleaseGraceAndToggleOverlays(OfficeAssets assets)
        {
            string dir = Path.GetFullPath("Polish-grace-" + Guid.NewGuid().ToString("N"));
            using (var game = TowerKeysCase.Make(assets, 131, dir))
            {
                var trip = TowerKeysCase.Start(game);
                // Toggle overlay mode: Tab/B toggle on key-down, ignore key-up, mutually exclusive, Esc closes.
                game.Client.ToggleOverlays = true;
                game.Key(Keys.Tab, true);
                game.Key(Keys.Tab, false);
                Check.That(game.MapOpen && !game.AlbumOpen, "Tab toggle did not stay open after key-up");
                game.Key(Keys.B, true);
                game.Key(Keys.B, false);
                Check.That(game.AlbumOpen && !game.MapOpen, "Opening Album did not close Map in toggle mode");
                game.Key(Keys.Tab, true);
                game.Key(Keys.Tab, false);
                Check.That(game.MapOpen && !game.AlbumOpen, "Opening Map did not close Album in toggle mode");
                game.Key(Keys.Escape, true);
                game.Key(Keys.Escape, false);
                Check.That(!game.MapOpen && game.Playing, "Esc closed game instead of open toggle Map");
                game.Client.ToggleOverlays = false;

                // Post-release RMB fire grace: collect coworker 0, release via LButton up (not slide), press RMB immediately.
                trip.Collect(0);
                Check.That(trip.State.Holders.ContainsKey(0), "Did not hold coworker");
                game.Key(Keys.LButton, false);
                trip.Wait(1);
                Check.That(!trip.State.Holders.ContainsKey(0), "Did not release coworker");
                int beforeFire = trip.Sim.Effects.Showdown.Kit(0).FiredAt;
                C1Case.Press(game, Keys.RButton);
                trip.Wait(1);
                Check.That(trip.Sim.Effects.Showdown.Kit(0).FiredAt == beforeFire,
                    "Accidental RMB fire was not suppressed during 100 ms post-release grace");
                // After grace window expires (5 ticks), bare RMB fire works normally.
                trip.Wait(5);
                C1Case.Press(game, Keys.RButton);
                trip.Wait(1);
                Check.That(trip.Sim.Effects.Showdown.Kit(0).FiredAt > beforeFire,
                    "RMB fire stayed blocked after post-release grace expired");
            }
        }

        // Item 5: 384-entry O(1) LRU keeps hot static labels resident; dynamic digits cause 0 evictions.
        private static void LruCacheAndDigitGlyphs(OfficeAssets assets)
        {
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None,
                ClientSize = new Size(640, 360) })
            using (var surface = new WglSurface(window, 0))
            using (var canvas = new Canvas3D(assets))
            {
                FrameCapture.CheckContext();
                canvas.Label("热点静态标题", 20);
                for (int i = 0; i < 450; ++i)
                {
                    if (i % 100 == 0) canvas.Label("热点静态标题", 20);
                    canvas.Label("冷文本_" + i, 20);
                }
                Check.That(canvas.HasCachedLabel("热点静态标题", 20), "LRU evicted frequently used static label");
                Check.That(canvas.LabelCacheCount == Canvas3D.LabelCapacity && canvas.LabelEvictions > 0,
                    "LRU did not enforce capacity bound");

                int evictionsBefore = canvas.LabelEvictions;
                var painter = new ProbePainter(canvas);
                canvas.World(640, 360, new View(new V3(0, 1.5, 0), 0, 0, 85));
                for (int i = 0; i < 500; ++i)
                    painter.RenderNumeric((i / 60).ToString("00") + ":" + (i % 60).ToString("00"));
                Check.That(canvas.LabelEvictions == evictionsBefore,
                    "Dynamic digit timers evicted static labels from LRU cache");
                FrameCapture.CheckGl();
            }
            FrameCapture.CheckReleased();
        }

        // Item 6: crash log details & soft-fail draw guards when StrictAssertions is false.
        private static void CrashLoggingAndSoftFail(OfficeAssets assets)
        {
            string logDir = Path.GetFullPath("Polish-logs-" + Guid.NewGuid().ToString("N"));
            ClientLog.LogDirectoryOverride = logDir;
            ClientLog.ResetWarnings();
            try
            {
                string crashPath = null;
                try { throw new InvalidOperationException("synthetic-client-crash"); }
                catch (Exception ex) { crashPath = ClientLog.WriteCrash(ex, "runtime"); }
                Check.That(crashPath != null && File.Exists(crashPath), "Crash log file not created");
                string text = File.ReadAllText(crashPath);
                Check.That(text.Contains("synthetic-client-crash") && text.Contains("Version:") &&
                    text.Contains("OS:") && text.Contains("GPU/GL:") && text.Contains("CrashLoggingAndSoftFail"),
                    "Crash log missing required diagnostic fields");

                // Soft-fail guard in release mode (StrictAssertions == false) skips bad draw and logs once.
                ClientLog.StrictAssertions = false;
                using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None,
                    ClientSize = new Size(640, 360) })
                using (var surface = new WglSurface(window, 0))
                using (var canvas = new Canvas3D(assets))
                using (var scene = new OfficeScene(canvas))
                {
                    var trip = new TowerTrip();
                    var badView = new View(new V3(12, 1.55, 5), 0, 0, 85, 2, 0); // unvisited floor 2
                    scene.Draw(640, 360, trip.Sim, badView);
                    FrameCapture.CheckGl();
                }
                string[] runtimeLogs = Directory.GetFiles(logDir, "runtime-*.log");
                Check.That(runtimeLogs.Length == 1 && File.ReadAllText(runtimeLogs[0]).Contains("TowerScene.UnvisitedFloor"),
                    "Soft-fail draw guard did not record runtime warning");
            }
            finally
            {
                ClientLog.StrictAssertions = true;
                ClientLog.LogDirectoryOverride = null;
            }
            FrameCapture.CheckReleased();
        }

        // Items 9 & 10: ClientSettings persistence + two-tab Settings navigation and Reset.
        private static void SettingsPersistenceAndTabs(OfficeAssets assets)
        {
            string dir = Path.GetFullPath("Polish-settings-" + Guid.NewGuid().ToString("N"));
            var saved = new ClientSettings
            {
                InvertY = true,
                ToggleOverlays = true,
                BorderlessFullscreen = true,
                VSync = false,
                Language = UiLang.Zh,
                MsaaSamples = 4
            };
            Check.That(ClientSettings.Save(dir, saved), "ClientSettings.Save failed");
            var loaded = ClientSettings.Load(dir);
            Check.That(loaded.InvertY && loaded.ToggleOverlays && loaded.BorderlessFullscreen &&
                !loaded.VSync && loaded.Language == UiLang.Zh && loaded.MsaaSamples == 4, "ClientSettings round-trip mismatch");

            // Corrupt file falls back cleanly to safe defaults (English default).
            File.WriteAllText(Path.Combine(dir, "client-v1.txt"), "corrupt-garbage");
            var fallback = ClientSettings.Load(dir);
            Check.That(!fallback.InvertY && !fallback.ToggleOverlays && !fallback.BorderlessFullscreen &&
                fallback.VSync && fallback.Language == UiLang.En && fallback.MsaaSamples == 2, "Corrupt ClientSettings did not fall back to defaults");

            using (var game = TowerKeysCase.Make(assets, 19, dir))
            {
                // Open Settings from Door (row 2).
                C1Case.Press(game, Keys.Down, Keys.Down, Keys.Enter);
                Check.That(game.Page == GamePage.Settings && game.SettingsTab == 0, "Expected Settings tab 0");
                for (int i = 0; i < 7; ++i) C1Case.Press(game, Keys.Down);
                Check.That(game.Selection == 7 && game.SettingsTab == 1, "Keyboard Down did not switch to tab 1");
                C1Case.Press(game, Keys.Right); // InvertY = true
                C1Case.Press(game, Keys.Down, Keys.Right); // ToggleOverlays = true
                C1Case.Press(game, Keys.Down, Keys.Right); // BorderlessFullscreen = true
                C1Case.Press(game, Keys.Down, Keys.Right); // VSync = false
                C1Case.Press(game, Keys.Down, Keys.Right); // MsaaSamples 2 -> 4
                Check.That(game.Client.InvertY && game.Client.ToggleOverlays && game.Client.BorderlessFullscreen &&
                    !game.Client.VSync && game.Client.MsaaSamples == 4, "Tab 1 controls did not update ClientSettings");
                // Row 12 is Reset.
                C1Case.Press(game, Keys.Down, Keys.Enter);
                Check.That(!game.Client.InvertY && !game.Client.ToggleOverlays && !game.Client.BorderlessFullscreen &&
                    game.Client.VSync && game.Client.MsaaSamples == 2, "Reset did not restore ClientSettings defaults");
            }
        }

        // Item 11 (auto-hide beginner hint after first grab) & Item 12 (2-line audio SubtitleQueue).
        private static void BeginnerHintAndSubtitles(OfficeAssets assets)
        {
            // Direct queue semantics: 2-line cap, dedup, expiration, fade alpha.
            var queue = new SubtitleQueue();
            var buf = new SubtitleEntry[SubtitleQueue.MaxLines];
            queue.Push(10, "[A]");
            queue.Push(12, "[B]");
            queue.Push(14, "[C]");
            int n = queue.CopyActive(15, buf);
            Check.That(n == 2 && buf[0].Text == "[B]" && buf[1].Text == "[C]", "SubtitleQueue did not cap at 2 lines");
            double fullAlpha = SubtitleQueue.AlphaOf(buf[1], 14 + SubtitleQueue.DurationTicks - SubtitleQueue.FadeTicks, false);
            double midAlpha = SubtitleQueue.AlphaOf(buf[1], 14 + SubtitleQueue.DurationTicks - 10, false);
            Check.That(fullAlpha > 0.99 && midAlpha > 0.3 && midAlpha < 0.5, "Subtitle fade curve unexpected");
            Check.That(queue.CopyActive(14 + SubtitleQueue.DurationTicks + 1, buf) == 0, "Subtitles did not expire");

            // Live gameplay wiring: grab sets GrabbedCoworkerInSession across shifts; audio cues populate Subtitles.
            string dir = Path.GetFullPath("Polish-hud-" + Guid.NewGuid().ToString("N"));
            using (var game = TowerKeysCase.Make(assets, 131, dir))
            {
                var trip = TowerKeysCase.Start(game);
                Check.That(!game.GrabbedCoworkerInSession, "GrabbedCoworkerInSession true before first grab");
                Check.That(game.Subtitles.CopyActive(trip.State.Tick, buf) == 0, "Subtitles non-empty on frame 0");

                // Fire weapon -> weapon sound subtitle appears (English default).
                C1Case.Press(game, Keys.RButton);
                trip.Wait(2);
                n = game.Subtitles.CopyActive(trip.State.Tick, buf);
                Check.That(n >= 1 && (buf[n - 1].Text.Contains("Paper") || buf[n - 1].Text.Contains("纸团")),
                    "Weapon fire did not push subtitle: " + (n > 0 ? buf[n - 1].Text : ""));

                // Grab coworker -> GrabbedCoworkerInSession flips true.
                trip.Collect(0);
                Check.That(game.GrabbedCoworkerInSession, "Grabbing coworker did not mark GrabbedCoworkerInSession");
                game.Key(Keys.LButton, false);
                trip.Wait(1);

                // Ride blue lift -> elevator door subtitle appears.
                TowerKeysCase.Blue(trip);
                C1Case.Press(game, Keys.F);
                trip.Wait(2);
                n = game.Subtitles.CopyActive(trip.State.Tick, buf);
                Check.That(n >= 1 && (buf[n - 1].Text.Contains("Lift") || buf[n - 1].Text.Contains("电梯")),
                    "Lift departure did not push subtitle: " + (n > 0 ? buf[n - 1].Text : ""));

                // Disabling Subtitles clears queue immediately.
                game.Settings.Subtitles = false;
                trip.Wait(1);
                Check.That(game.Subtitles.CopyActive(trip.State.Tick, buf) == 0, "Disabling Subtitles left stale lines");

                // Starting a second shift preserves GrabbedCoworkerInSession so beginner hint stays hidden.
                C1Case.Press(game, Keys.Escape);
                C1Case.Press(game, Keys.Down, Keys.Down, Keys.Enter); // Door
                C1Case.Press(game, Keys.Enter); // New shift
                Check.That(game.Playing && game.GrabbedCoworkerInSession,
                    "GrabbedCoworkerInSession reset across shifts");
            }
        }
    }
}
