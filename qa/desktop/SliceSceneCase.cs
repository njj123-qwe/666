using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // Visual & Interactive Verification for the Single-Floor Vertical Slice ("Extraction Slice"):
    // - Door Menu highlighted [J] Slice card (bilingual)
    // - Live opening view: Coworker A + Patrolling Boss + LOS-clipped yellow vision cone + clean HUD
    // - Side-shoulder carry framing + Paper Decoy acoustic ripples luring Boss (orange cone + 3D '?')
    // - Boss Alert (crimson cone + 3D '!') + Animated 3D Sliding Elevator Doors closing/closed
    internal static class SliceSceneCase
    {
        private const int W = 1280, H = 720;

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            string root = Path.GetFullPath("SLICE-" + Guid.NewGuid().ToString("N"));
            try
            {
                VerifySliceVisualsAndFlow(assets, Path.Combine(root, "profile"));
                FrameCapture.CheckReleased();
            }
            finally
            {
                try { if (Directory.Exists(root)) Directory.Delete(root, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static void SendKey(OfficeWindow window, Keys key, bool down)
        {
            var msg = Message.Create(window.Handle, down ? 0x100 : 0x101, (IntPtr)key, IntPtr.Zero);
            Check.That(window.ProcessKeyMessage(ref msg, Keys.None), "Window dropped key " + key);
        }

        private static void TapKey(OfficeWindow window, Keys key)
        {
            SendKey(window, key, true);
            SendKey(window, key, false);
        }

        private static void VerifySliceVisualsAndFlow(OfficeAssets assets, string profileDir)
        {
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            {
                window.Attach(assets, new PlayerProfile(profileDir));
                var game = window.Game;
                FrameCapture.CheckContext();
                game.Client.Language = UiLang.Zh;
                Loc.Sync(game.Client);
                Check.That(game.Page == GamePage.Door && game.Tower, "Expected Tower door");
                Check.That(window.Render(), "Failed to render Door with Slice card");
                using (FrameCapture.Read(window, "SLICE-01-door-menu.png")) { }

                // Press [J] to launch Vertical Slice!
                TapKey(window, Keys.J);
                Check.That(game.Playing && game.InSlice && !game.Rehearsal, "J key must start Vertical Slice cleanly");
                var sim = game.Session.Simulation;
                Check.That(sim != null && sim.Effects.Showdown.SliceMode, "ShowdownFrame.SliceMode must be true");
                Check.That(sim.Current.Total == 6 && sim.Current.Need == 5, "Slice quota must be 5/6");

                // Capture Frame 2: Clean opening view (Coworker A + Patrolling Boss yellow cone + Open Green Lift + Clean HUD)
                for (int t = 0; t < 18; ++t) sim.Tick(null);
                Check.That(window.Render(), "Failed to render Slice opening frame");
                using (FrameCapture.Read(window, "SLICE-02-opening-cone.png")) { }

                // Capture Frame 3: Walk up, toss a Paper Decoy (Boss -> Investigate '?' + orange cone + sound ripples), then grab Coworker A into clean side-shoulder carry!
                int seq = 0;
                // Aim slightly toward Boss & toss Paper Decoy
                sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { SlidePressed = true, TapMode = true } });
                Check.That(sim.Effects.Showdown.Slice.DecoyAt > 0, "Decoy paper spawned");

                // Walk to Coworker A and grab
                for (int t = 0; t < 110; ++t)
                {
                    var p = sim.Player(0);
                    var aPos = sim.Passenger(0).Position;
                    var d = aPos - p.Position;
                    double dy = GroundMotion.Wrap(Math.Atan2(d.X, -d.Y) - p.Yaw);
                    bool close = d.Length <= 1.45;
                    sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq)
                    {
                        Forward = close ? 0 : 1,
                        YawDelta = dy,
                        GrabPressed = close,
                        GrabHeld = close,
                        TapMode = true
                    }});
                    if (sim.Current.Holders.ContainsKey(0)) break;
                }
                Check.That(sim.Current.Holders.ContainsKey(0), "Failed to grab Coworker A for side-carry capture");
                // Turn back toward Boss + Decoy so camera frames side-carried coworker + orange cone + ripples!
                for (int t = 0; t < 28; ++t)
                {
                    var boss = sim.Effects.Showdown.Floor(0).Boss.Position;
                    var d = boss - sim.Player(0).Position;
                    double dy = GroundMotion.Wrap(Math.Atan2(d.X, -d.Y) - sim.Player(0).Yaw);
                    sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { YawDelta = dy * 0.25, TapMode = true } });
                }
                Check.That(window.Render(), "Failed to render side-carry + decoy frame");
                using (FrameCapture.Read(window, "SLICE-03-side-carry-decoy.png")) { }

                // Capture Frame 4: Fast-forward to Elevator Door Closing Warning (DoorState == 1) & frame the animated sliding doors + Boss!
                int steps = 0;
                while (sim.Effects.Showdown.Slice.DoorState == 0 && steps < 950)
                {
                    sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { TapMode = true } });
                    ++steps;
                }
                // Advance 110 ticks into Closing Warning so doors are halfway shut (~0.55 open)
                for (int t = 0; t < 110; ++t)
                    sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { TapMode = true } });
                Check.That(sim.Effects.Showdown.Slice.DoorState == 1, "Expected Closing Warning door phase");
                sim.SetLobbyPlayerFloor(0, 0, new PlanPoint(12.0, 7.2), 0);
                sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, ++seq) { TapMode = true } });
                Check.That(window.Render(), "Failed to render closing elevator doors frame");
                using (FrameCapture.Read(window, "SLICE-04-doors-closing.png")) { }
            }
        }
    }
}
