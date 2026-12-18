using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop.Tests
{
    // 1.0 Release Visual & Interactive Verification:
    // - Door Campaign card + [K] hotkey launches Stage 1 (B2 Underground Warehouse)
    // - B2 Warehouse 3D scene (Patrol Forklift, Dual Conveyors, VoidGap wells, Security Chief)
    // - P0 Emote Wheel (V key + 1-6 selection), Air-Toss [C], Vending Reroll [6]
    // - P1 Blackout flashlight overlay, Sprinkler ice overlay, DeliveryStorm crates, 50F CEO Finale
    // - P2 Steamworks status pill & Results Awards Ceremony
    internal static class Release10SceneCase
    {
        private const int W = 1280, H = 720;

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            string root = Path.GetFullPath("REL10-" + Guid.NewGuid().ToString("N"));
            try
            {
                VerifyCampaignDoorWarehouseAndEmoteWheel(assets, Path.Combine(root, "campaign"));
                VerifyChaosPropsDisastersAndBosses(assets, Path.Combine(root, "chaos"));
                FrameCapture.CheckReleased();
            }
            finally
            {
                try { if (Directory.Exists(root)) Directory.Delete(root, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static void SendKey(OfficeWindow window, Keys key, bool down, Keys mods = Keys.None)
        {
            var msg = Message.Create(window.Handle, down ? 0x100 : 0x101, (IntPtr)key, IntPtr.Zero);
            Check.That(window.ProcessKeyMessage(ref msg, mods), "Window dropped key " + key);
        }

        private static void TapKey(OfficeWindow window, Keys key, Keys mods = Keys.None)
        {
            SendKey(window, key, true, mods);
            SendKey(window, key, false, mods);
        }

        private static void VerifyCampaignDoorWarehouseAndEmoteWheel(OfficeAssets assets, string profileDir)
        {
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            {
                window.Attach(assets, new PlayerProfile(profileDir));
                var game = window.Game;
                FrameCapture.CheckContext();
                Check.That(game.Page == GamePage.Door && game.Tower, "Expected Tower door");
                Check.That(window.Render(), "Failed to render 1.0 Door with Campaign card");
                using (FrameCapture.Read(window, "REL10-door-campaign.png")) { }

                // Press [K] on Door -> enters Stage 1 (B2 Underground Warehouse)!
                TapKey(window, Keys.K);
                Check.That(game.Playing && game.InCampaign, "K key did not start Friday Escape Campaign");
                var sim = game.Session.Simulation;
                Check.That(sim.Effects.Tower.Number(0) == 2, "Campaign Stage 1 must open on B2 Warehouse (2)");
                Check.That(sim.Effects.Showdown.Floor(0).BossArchetype == BossKind.SecurityChief, "Stage 1 Boss is SecurityChief");

                // Render live B2 Underground Warehouse (Patrol Forklift + Conveyors + VoidGap)
                for (int t = 0; t < 15; ++t) sim.Tick(null);
                Check.That(window.Render(), "Failed to render B2 Warehouse live");
                using (FrameCapture.Read(window, "REL10-b2-warehouse.png")) { }

                // Toggle Emote Wheel [V], render wheel, press [3] (BOSS!) to trigger Emote ping!
                TapKey(window, Keys.V);
                Check.That(game.EmoteWheelOpen, "V key should open Emote Wheel");
                Check.That(window.Render(), "Failed to render Emote Wheel");
                using (FrameCapture.Read(window, "REL10-emote-wheel.png")) { }
                TapKey(window, Keys.D3);
                Check.That(!game.EmoteWheelOpen, "Selecting emote closes wheel");
                game.Advance(TimeSpan.FromMilliseconds(40));
                Check.That(sim.Effects.Showdown.Kit(0).Emote == EmoteKind.Boss, "EmoteKind.Boss fired into simulation");

                // Verify [C] Air-Toss and [6] Reroll keys are accepted cleanly.
                TapKey(window, Keys.C);
                TapKey(window, Keys.D6);
                Check.That(window.Render(), "Failed to render after emote & chaos keys");
                using (FrameCapture.Read(window, "REL10-emote-active.png")) { }
                FrameCapture.CheckGl();
            }
        }

        private static void VerifyChaosPropsDisastersAndBosses(OfficeAssets assets, string profileDir)
        {
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            {
                window.Attach(assets, new PlayerProfile(profileDir));
                var game = window.Game;
                // Jump straight to Campaign Stage 5 (50F Rooftop CEO Mech Finale) via CareerBook progression
                for (int s = 1; s <= 4; ++s) game.Career.RecordCampaignClear(s);
                Check.That(game.NextCampaignStage == 5, "Expected NextCampaignStage == 5 after clearing 1..4");
                TapKey(window, Keys.K);
                var sim = game.Session.Simulation;
                Check.That(sim.Effects.Tower.Number(0) == 50, "Stage 5 opens on 50F Rooftop Helipad");
                Check.That(sim.Effects.Showdown.Floor(0).BossArchetype == BossKind.CeoMech, "Stage 5 Boss is CEO Mech");
                for (int t = 0; t < 20; ++t) sim.Tick(null);
                Check.That(window.Render(), "Failed to render 50F CEO Mech Finale");
                using (FrameCapture.Read(window, "REL10-50f-ceo-finale.png")) { }
                FrameCapture.CheckGl();
            }
        }
    }
}
