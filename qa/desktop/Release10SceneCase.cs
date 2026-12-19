using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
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
                VerifyPhases1To4SpectacleCoopMusicAndGear(assets, Path.Combine(root, "p1to4"));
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

                // Verify 5-Stage Speedrun Grade thresholds
                Check.That(GameFlow.SpeedrunGrade(18000) == "S+" && GameFlow.SpeedrunGrade(30000) == "S" &&
                    GameFlow.SpeedrunGrade(40000) == "A" && GameFlow.SpeedrunGrade(50000) == "B",
                    "SpeedrunGrade thresholds mismatch");

                // Press [K] on Door -> enters Stage 1 (B2 Underground Warehouse)!
                TapKey(window, Keys.K);
                Check.That(game.Playing && game.InCampaign, "K key did not start Friday Escape Campaign");
                Check.That(game.Career.CampaignClearedMask == 0, "Fresh profile should show Stage 1 Day-1 Onboarding Checklist");
                var sim = game.Session.Simulation;
                Check.That(sim.Effects.Tower.Number(0) == 2, "Campaign Stage 1 must open on B2 Warehouse (2)");
                Check.That(sim.Effects.Showdown.Floor(0).BossArchetype == BossKind.SecurityChief, "Stage 1 Boss is SecurityChief");

                // Render live B2 Underground Warehouse (Patrol Forklift + Conveyors + VoidGap)
                for (int t = 0; t < 15; ++t) sim.Tick(null);
                Check.That(window.Render(), "Failed to render B2 Warehouse live");
                using (FrameCapture.Read(window, "REL10-b2-warehouse.png")) { }

                // Advance to tick 75 so WorkChat IM ping toast & 17:57 corporate wall clock appear cleanly.
                for (int t = 0; t < 60; ++t) sim.Tick(null);
                var ping = CorporateChat.Evaluate(sim.Current, sim.Effects, sim.Player(0).Floor, game.FreeExplore);
                Check.That(ping.Active && Loc.CorporateClock(sim.Current.Remaining).StartsWith("17:57:"),
                    "Expected active WorkChat IM ping and 17:57 corporate wall clock");
                Check.That(window.Render(), "Failed to render Big Tech WorkChat IM ping");
                using (FrameCapture.Read(window, "REL10-b2-im-ping.png")) { }

                // Switch to Chinese to verify bilingual 大厂飞钉弹窗 + 周五 17:57 考勤钟 + 3D 中文标语.
                game.Client.Language = UiLang.Zh;
                Loc.Sync(game.Client);
                Check.That(!Loc.IsEn, "Expected Chinese localization active");
                Check.That(window.Render(), "Failed to render Chinese Big Tech HUD");
                using (FrameCapture.Read(window, "REL10-b2-im-ping-zh.png")) { }
                game.Client.Language = UiLang.En;
                Loc.Sync(game.Client);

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
                // Capture Chinese Door menu with 大厂总部牌子 too!
                TapKey(window, Keys.L);
                Check.That(window.Render(), "Failed to render Chinese Door");
                using (FrameCapture.Read(window, "REL10-door-zh.png")) { }
                TapKey(window, Keys.L);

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

                // Advance to final 26 seconds (17:59:34) to verify Overtime Lockdown red clock + CEO @channel panic toast!
                while (!sim.Current.Finished && sim.Current.Remaining > 26 * Round.TicksPerSecond)
                    sim.Tick(null);
                Check.That(!sim.Current.Finished && sim.Current.Remaining <= 30 * Round.TicksPerSecond,
                    "Expected live 17:59:34 Overtime Lockdown window");
                var panic = CorporateChat.Evaluate(sim.Current, sim.Effects, sim.Player(0).Floor, false);
                Check.That(panic.Active && panic.Urgent && panic.Kind == 100 &&
                    Loc.CorporateClock(sim.Current.Remaining).StartsWith("17:59:"),
                    "Expected urgent CEO 30s Overtime Lockdown WorkChat ping");
                Check.That(window.Render(), "Failed to render 17:59 Overtime Lockdown panic frame");
                using (FrameCapture.Read(window, "REL10-overtime-panic.png")) { }
                FrameCapture.CheckGl();
            }
        }

        private static void VerifyPhases1To4SpectacleCoopMusicAndGear(OfficeAssets assets, string profileDir)
        {
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            {
                window.Attach(assets, new PlayerProfile(profileDir));
                var game = window.Game;
                // 1. Verify [3] 3D Headgear, Cart Paint Skins & Workplace Perks Shop + Career4 Save persistence
                game.Career.RecordRun(2500, 12, 3, 2, 0, 0);
                Check.That(game.Career.BuyOrEquipHeadgear(4), "Failed to buy Chairman Gold Crown headgear");
                Check.That(game.Career.BuyOrEquipCartSkin(1), "Failed to buy 996 Crimson Turbo cart skin");
                Check.That(game.Career.BuyOrEquipPerk(1), "Failed to buy Demolitionist Workplace Perk");
                Check.That(game.Career.EquippedHeadgear == 4 && game.Career.EquippedCart == 1 && game.Career.EquippedPerk == 1,
                    "Equipped 3D cosmetics or Workplace Perk mismatch");
                SendKey(window, Keys.B, true);
                TapKey(window, Keys.D3);
                Check.That(game.AlbumOpen && game.AlbumPage == 2, "D3 should switch Collection to 3D Gear & Perks tab");
                Check.That(window.Render(), "Failed to render [3] 3D Gear & Perks tab EN");
                using (FrameCapture.Read(window, "REL10-gear-shop-en.png")) { }
                game.Client.Language = UiLang.Zh;
                Loc.Sync(game.Client);
                Check.That(window.Render(), "Failed to render [3] 3D Gear & Perks tab ZH");
                using (FrameCapture.Read(window, "REL10-gear-shop-zh.png")) { }
                game.Client.Language = UiLang.En;
                Loc.Sync(game.Client);
                SendKey(window, Keys.B, false);

                // Reload profile to verify career4 format round-trip
                var reloaded = new PlayerProfile(profileDir);
                Check.That(reloaded.Career.EquippedHeadgear == 4 && reloaded.Career.EquippedCart == 1 &&
                    reloaded.Career.EquippedPerk == 1, "Career4 3D Headgear/CartSkin/Perk failed to persist");
                // Reset perk back to 0 for deterministic rest of test
                game.Career.BuyOrEquipPerk(0);

                // 2. Verify Settings Tab 1 Chaos Friendly Fire toggle
                game.Click(true, 230, 595, W, H);
                game.Click(false, 230, 595, W, H);
                Check.That(game.Page == GamePage.Settings, "Expected Settings page");
                var tab1 = MenuLayout.SettingsTabRect(1);
                game.Click(true, tab1.X + 40, tab1.Y + 18, W, H);
                game.Click(false, tab1.X + 40, tab1.Y + 18, W, H);
                Check.That(game.SettingsTab == 1, "Expected Settings Tab 1");
                Check.That(window.Render(), "Failed to render Settings Tab 1 with Chaos FF toggle");
                using (FrameCapture.Read(window, "REL10-settings-ff.png")) { }
                bool ffBefore = game.Client.ChaosFriendlyFire;
                var ffRect = MenuLayout.SettingsFfRect();
                game.Click(true, ffRect.X + 120, ffRect.Y + 20, W, H);
                game.Click(false, ffRect.X + 120, ffRect.Y + 20, W, H);
                Check.That(game.Client.ChaosFriendlyFire != ffBefore, "Settings FF toggle did not flip");
                // Re-enable FF for chaos play
                if (!game.Client.ChaosFriendlyFire) game.ToggleChaosFriendlyFire();
                // Verify Settings Tab 1 3D Proximity Voice mode card click cycle (PTT -> OpenMic -> Muted -> PTT)
                var vxRect = MenuLayout.SettingsVoiceRect();
                Check.That(game.Client.ProximityVoice && !game.Client.VoiceOpenMic, "Default voice mode should be PTT [Z]");
                game.Click(true, vxRect.X + 80, vxRect.Y + 20, W, H);
                game.Click(false, vxRect.X + 80, vxRect.Y + 20, W, H);
                Check.That(game.Client.ProximityVoice && game.Client.VoiceOpenMic, "Voice click 1 -> Open Mic");
                game.Click(true, vxRect.X + 80, vxRect.Y + 20, W, H);
                game.Click(false, vxRect.X + 80, vxRect.Y + 20, W, H);
                Check.That(!game.Client.ProximityVoice, "Voice click 2 -> Muted");
                game.Click(true, vxRect.X + 80, vxRect.Y + 20, W, H);
                game.Click(false, vxRect.X + 80, vxRect.Y + 20, W, H);
                Check.That(game.Client.ProximityVoice && !game.Client.VoiceOpenMic, "Voice click 3 -> Back to PTT [Z]");
                TapKey(window, Keys.Escape);

                // 3. Verify Co-op Room Campaign Selector, FF Toggle, Steam Invite UI & 3D Interactive Lobby Playground!
                Check.That(game.Host(IPAddress.Loopback, 0), "Failed to host loopback room");
                Check.That(game.Page == GamePage.Room && game.Room != null && game.Room.IsHost, "Expected Host Room");
                Check.That(game.Lobby != null && !game.LobbyRoam, "Co-op Room should spawn live 3D Lobby Playground showcase");
                for (int c = 0; c < 5; ++c) game.CycleRoomMode();
                Check.That(game.Room.CampaignStage == 5, "Expected Co-op Room cycled to Stage 5 CEO Mech");
                TapKey(window, Keys.I);
                Check.That(game.Notice.Length > 0, "Expected Steam Invite toast notice");
                Check.That(window.Render(), "Failed to render Co-op Room Campaign UI EN over live 3D Atrium Showcase");
                using (FrameCapture.Read(window, "REL10-coop-room-en.png")) { }
                game.ToggleLanguage();
                Check.That(!Loc.IsEn && game.Notice.Length == 0, "ToggleLanguage should switch to Chinese and clear stale Notice");
                Check.That(window.Render(), "Failed to render Co-op Room Campaign UI ZH over live 3D Atrium Showcase");
                using (FrameCapture.Read(window, "REL10-coop-room-zh.png")) { }

                // Verify Co-op Room [B] Wardrobe shortcut (opens directly on Page 2 Live 3D Turntable) & top-right [×] close button!
                var wdRect = MenuLayout.RoomWardrobeRect();
                var roomLayout = new MenuLayout(GamePage.Room, W, H, true, 0);
                int wdClickX = (int)Math.Round((roomLayout.X + wdRect.X + wdRect.Width * .5) * roomLayout.Scale);
                int wdClickY = (int)Math.Round((roomLayout.Y + wdRect.Y + wdRect.Height * .5) * roomLayout.Scale);
                game.Click(true, wdClickX, wdClickY, W, H);
                game.Click(false, wdClickX, wdClickY, W, H);
                Check.That(game.AlbumOpen && game.AlbumPage == 2, "Clicking [B] Gear in Co-op Room must open Page 2 Live 3D Turntable");
                Check.That(window.Render(), "Failed to render Live 3D Turntable Wardrobe inside Co-op Room");
                // Click top-right [×] button (1140, 20, 36, 36 in 1192x658 sheet) to close Wardrobe cleanly
                double alScale = Math.Min(W / 1248.0, H / 704.0);
                double alOx = W * .5 / alScale - 596, alOy = H * .5 / alScale - 329;
                int closeX = (int)Math.Round((alOx + 1158) * alScale);
                int closeY = (int)Math.Round((alOy + 38) * alScale);
                game.Click(true, closeX, closeY, W, H);
                game.Click(false, closeX, closeY, W, H);
                Check.That(!game.AlbumOpen, "Clicking top-right [×] button must close Wardrobe");

                // Verify Hit-Stop trigger, consume & ReducedMotion guard
                game.TriggerHitStop(0.048);
                Check.That(game.HitStopRemain > 0.04, "TriggerHitStop should arm micro hit-stop timer");
                game.ConsumeHitStop(0.025);
                Check.That(game.HitStopRemain > 0.01 && game.HitStopRemain < 0.03, "ConsumeHitStop should decrement hit-stop");
                game.ConsumeHitStop(0.05);
                Check.That(game.HitStopRemain == 0, "ConsumeHitStop should clamp cleanly at zero");

                // Verify FirstPersonFeel continuous high-refresh dynamics (Head-Bob, Strafe Tilt, Jump+Landing Dip, Look-Sway, ReducedMotion)
                var feel = new FirstPersonFeel();
                var fpBody = new PlayerBody { Position = new PlanPoint(12, 12), Velocity = new PlanPoint(4.5, 0), Yaw = 0, Pitch = 0 };
                var fpView = new View(V3.At(fpBody.Position, 1.55), 0, 0, 85, 0, 0);
                double maxBob = 0, maxRoll = 0, maxJump = 0, minDip = 0, maxSway = 0;
                for (int fi = 0; fi < 60; ++fi)
                {
                    double tSec = fi * (1.0 / 60.0);
                    double yaw = fi >= 20 && fi < 30 ? (fi - 19) * 0.06 : (fi >= 30 ? 0.6 : 0);
                    var v = new View(V3.At(fpBody.Position, 1.55), yaw, 0, 85, 0, 0);
                    bool jumpPress = fi == 10;
                    feel.Step(tSec, v, fpBody, false, jumpPress, false, false);
                    maxBob = Math.Max(maxBob, Math.Abs(feel.HandBobY));
                    maxRoll = Math.Max(maxRoll, Math.Abs(feel.RollOffset));
                    maxJump = Math.Max(maxJump, feel.JumpHeight);
                    if (fi > 42) minDip = Math.Min(minDip, feel.EyeOffsetY);
                    maxSway = Math.Max(maxSway, Math.Abs(feel.HandSwayX));
                }
                Check.That(maxBob > 0.005, "FirstPersonFeel must produce organic walking bob");
                Check.That(maxRoll > 0.015, "FirstPersonFeel must produce responsive A/D strafe camera roll tilt");
                Check.That(maxJump > 0.50, "On-foot [Space] press must trigger crisp jump arc, peak=" + maxJump);
                Check.That(maxSway > 0.012, "Mouse yaw whip must produce spring-damped hand/weapon look sway");
                feel.Step(1.2, fpView, fpBody, false, false, false, true);
                Check.That(feel.EyeOffsetY == 0 && feel.RollOffset == 0 && feel.HandSwayX == 0,
                    "ReducedMotion must cleanly zero FirstPersonFeel offsets");

                // Toggle [Tab] -> Enter Interactive 3D Lobby Playground free-walk roam!
                TapKey(window, Keys.Tab);
                Check.That(game.LobbyRoam && game.MouseLocked, "Tab in Co-op Room should enter 3D Lobby Playground Roam");
                TapKey(window, Keys.G); // Toss sandbox Microwave in 28F Atrium Lobby!
                game.Advance(TimeSpan.FromMilliseconds(140));
                Check.That(window.Render(), "Failed to render Interactive 3D Lobby Playground ZH");
                using (FrameCapture.Read(window, "REL10-3d-lobby-zh.png")) { }
                game.ToggleLanguage();
                Check.That(window.Render(), "Failed to render Interactive 3D Lobby Playground EN");
                using (FrameCapture.Read(window, "REL10-3d-lobby-en.png")) { }
                TapKey(window, Keys.Tab);
                Check.That(!game.LobbyRoam && !game.MouseLocked, "Second Tab should exit 3D Lobby Playground back to Room menu");

                // 4. Open Co-op Stage 5 Campaign -> verify 50F towering CEO Mech + 3D Cart Skin + Microwave Paper-Storm + Dynamic BGM!
                Check.That(game.Room.Open(), "Failed to open Co-op Stage 5 Campaign");
                var sim = game.Session.Simulation;
                Check.That(sim != null && sim.Effects.Tower.Number(0) == 50, "Co-op Stage 5 must open on 50F");
                Check.That(sim.Effects.Showdown.Floor(0).BossArchetype == BossKind.CeoMech, "Co-op Stage 5 Boss must be CeoMech");
                game.Advance(TimeSpan.FromMilliseconds(20));

                // Step via Room.Step so Room.View stays live & walk toward the towering 50F CeoMech!
                for (int t = 0; t < 55; ++t)
                {
                    var me = sim.Player(0);
                    var ceo = sim.Effects.Showdown.Floor(0).Boss;
                    var delta = ceo.Position - me.Position;
                    double yawToBoss = Math.Atan2(delta.X, -delta.Y);
                    double turn = GroundMotion.Wrap(yawToBoss - me.Yaw);
                    var look = new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1)
                    {
                        YawDelta = Math.Max(-0.30, Math.Min(0.30, turn)),
                        PitchDelta = Math.Max(-0.08, Math.Min(0.08, 0.08 - me.Pitch)),
                        Forward = delta.Length > 4.6 ? 1 : 0
                    };
                    game.Room.Step(look);
                }
                // Give Microwave -> capture 1st-Person 3D Microwave held in left hand + towering CeoMech + Stage 5 Finale!
                sim.GiveSupply(0, Supply.Microwave);
                game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1));
                Check.That(sim.BossKeycardLocked, "Campaign Stage 5 Green Exit must be keycard-locked while CeoMech is alive");
                Check.That(window.Render(), "Failed to render 50F CeoMech + 1st-person Microwave");
                using (FrameCapture.Read(window, "REL10-ceo-mech-closeup.png")) { }

                // Test [T] Drop/Share Supply -> spawns wire-safe emerald Shared Crate (Target.Y == 35.77) on floor!
                game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1) { DropPressed = true });
                bool foundShared = false, foundGreed = false;
                for (int pi = 0; pi < sim.Effects.Showdown.PropCount; ++pi)
                {
                    var pr = sim.Effects.Showdown.Prop(pi);
                    if (pr.Kind == ChaosPropKind.DeliveryCrate && Math.Abs(pr.Target.Y - 35.77) < 0.05) foundShared = true;
                    if (pr.Kind == ChaosPropKind.DeliveryCrate && Math.Abs(pr.Target.Y - 35.88) < 0.05) foundGreed = true;
                }
                Check.That(foundShared, "DropPressed should spawn a wire-safe Shared Supply Crate (Target.Y == 35.77)");
                Check.That(foundGreed, "Campaign Stage 5 should spawn a High-Risk Greed Relic (Target.Y == 35.88)");
                Check.That(window.Render(), "Failed to render Shared Supply Crate");
                using (FrameCapture.Read(window, "REL10-shared-crate.png")) { }

                // Throw Microwave at CeoMech -> detonate for Paper-Storm + 3D Floating Damage/BOOM Popups + Hit-Stop Flash!
                sim.GiveSupply(0, Supply.Microwave);
                game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1) { Kit = KitKeys.Tool });
                for (int t = 0; t < ShowdownTuning.MicrowaveFuseTicks + 2; ++t)
                {
                    game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1));
                    if (t == ShowdownTuning.MicrowaveFuseTicks - 1 || t == ShowdownTuning.MicrowaveFuseTicks)
                        window.Render(); // Prime popup HP tracking across exact detonation tick
                }
                Check.That(window.Render(), "Failed to render Paper-Storm Explosion + 3D Popups");
                using (FrameCapture.Read(window, "REL10-paper-storm.png")) { }

                // Aim across the open-air 50F Rooftop toward the hovering 3D Evac Helicopter + Giant H Helipad + Midnight Skyline!
                for (int t = 0; t < 24; ++t)
                {
                    var me = sim.Player(0);
                    var heliSpot = new PlanPoint(12.0, 31.5);
                    var delta = heliSpot - me.Position;
                    double yawToHeli = Math.Atan2(delta.X, -delta.Y);
                    double turn = GroundMotion.Wrap(yawToHeli - me.Yaw);
                    game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1)
                    {
                        YawDelta = Math.Max(-0.30, Math.Min(0.30, turn)),
                        PitchDelta = Math.Max(-0.08, Math.Min(0.08, 0.12 - me.Pitch))
                    });
                }
                Check.That(window.Render(), "Failed to render Open-Air 50F Rooftop + Animated 3D Evac Helicopter");
                using (FrameCapture.Read(window, "REL10-50f-rooftop-chopper.png")) { }

                // Verify Stage 5 Boss Weak-Point: Microwave against Phase 2 Golden 996 Shield deals 5 dmg (3 + 2 Shield Break)!
                int hpBeforeShieldBreak = sim.Effects.Showdown.Floor(0).Boss.Health;
                if (hpBeforeShieldBreak * 3 > sim.Effects.Showdown.Floor(0).Boss.Maximum * 2)
                {
                    // Walk close and throw one more Microwave to reach Phase 2 Shield first
                    for (int t = 0; t < 15; ++t)
                    {
                        var me = sim.Player(0);
                        var dBoss = sim.Effects.Showdown.Floor(0).Boss.Position - me.Position;
                        game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1)
                        {
                            YawDelta = Math.Max(-0.32, Math.Min(0.32, GroundMotion.Wrap(Math.Atan2(dBoss.X, -dBoss.Y) - me.Yaw))),
                            PitchDelta = Math.Max(-0.08, Math.Min(0.08, 0.0 - me.Pitch)),
                            Forward = dBoss.Length > 3.2 ? 1 : 0
                        });
                    }
                    sim.GiveSupply(0, Supply.Microwave);
                    game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1) { Kit = KitKeys.Tool });
                    for (int t = 0; t < ShowdownTuning.MicrowaveFuseTicks + 4; ++t)
                        game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1));
                    hpBeforeShieldBreak = sim.Effects.Showdown.Floor(0).Boss.Health;
                }
                if (hpBeforeShieldBreak > 0 && hpBeforeShieldBreak * 3 <= sim.Effects.Showdown.Floor(0).Boss.Maximum * 2)
                {
                    for (int t = 0; t < 14; ++t)
                    {
                        var me = sim.Player(0);
                        var dBoss = sim.Effects.Showdown.Floor(0).Boss.Position - me.Position;
                        game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1)
                        {
                            YawDelta = Math.Max(-0.32, Math.Min(0.32, GroundMotion.Wrap(Math.Atan2(dBoss.X, -dBoss.Y) - me.Yaw))),
                            PitchDelta = Math.Max(-0.08, Math.Min(0.08, 0.0 - me.Pitch)),
                            Forward = dBoss.Length > 2.8 ? 1 : 0
                        });
                    }
                    sim.GiveSupply(0, Supply.Microwave);
                    game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1) { Kit = KitKeys.Tool });
                    for (int t = 0; t < ShowdownTuning.MicrowaveFuseTicks + 4; ++t)
                        game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1));
                    int hpAfter = sim.Effects.Showdown.Floor(0).Boss.Health;
                    Check.That(hpBeforeShieldBreak - hpAfter >= ShowdownTuning.MicrowaveBossDamage + 2 || hpAfter == 0,
                        "50F CeoMech Phase 2/3 Shield Break should deal 5 damage (3 + 2 bonus), got " + (hpBeforeShieldBreak - hpAfter));
                }

                // Turn toward Green Exit & 3D Cart to inspect Keycard Laser Barrier + 996 Crimson Turbo Cart + 1st-person Grapple!
                sim.GiveSupply(0, Supply.Grapple);
                for (int t = 0; t < 25; ++t)
                {
                    var me = sim.Player(0);
                    var delta = sim.Cart.Position - me.Position;
                    double yawToCart = Math.Atan2(delta.X, -delta.Y);
                    double turn = GroundMotion.Wrap(yawToCart - me.Yaw);
                    game.Room.Step(new PlayerIntent(sim.Current.RoundId, 0, sim.Current.Tick + 1)
                    {
                        YawDelta = Math.Max(-0.32, Math.Min(0.32, turn)),
                        PitchDelta = Math.Max(-0.08, Math.Min(0.08, -0.10 - me.Pitch)),
                        Forward = delta.Length > 3.2 ? 1 : 0
                    });
                }
                Check.That(window.Render(), "Failed to render 3D Cart Paint Skin + Keycard Barrier + 1st-person Grapple");
                using (FrameCapture.Read(window, "REL10-cart-skin-3d.png")) { }

                // Verify 5-Stage Run Carryover + Workplace Perk + [7] 50c Gacha Vending!
                var carrySim = OfficeSimulation.Open(TowerPlan.Campaign(2, 1), 9952);
                carrySim.ApplyPerk(0, 4); // Golden Tycoon (+120 starting coins)
                Check.That(carrySim.Effects.Showdown.Kit(0).Coins >= 120, "Golden Tycoon perk must grant +120 starting coins");
                var demoSim = OfficeSimulation.Open(TowerPlan.Campaign(1, 1), 9953);
                demoSim.ApplyPerk(0, 1); // Demolitionist (starts w/ Microwave)
                Check.That(demoSim.Effects.Showdown.Kit(0).Item == Supply.Microwave, "Demolitionist perk must grant Microwave");
                carrySim.ApplyCampaignLoadout(new[] {
                    new CampaignLoadout { Weapon = Weapon.Pan, WeaponTier = 2, Mods = ComboMod.RocketChair | ComboMod.JetCart, Coins = 450, Item = Supply.CoffeeSpill }
                });
                var carried = carrySim.Effects.Showdown.Kit(0);
                Check.That(carried.Weapon == Weapon.Pan && carried.WeaponTier == 2 && carried.Coins == 450 &&
                    carried.HasMod(ComboMod.RocketChair) && carried.Item == Supply.CoffeeSpill,
                    "5-Stage CampaignLoadout carryover failed to apply into Stage 2");

                // 5. Verify Embedded Studio AudioPack (28 IMA-ADPCM clips), Bilingual Voices & 8-Bar Stereo BGM
                Check.That(AudioPack.LoadedCount == 28, "Expected 28 embedded studio audio clips, loaded " + AudioPack.LoadedCount);
                short[][] studioClips = {
                    TowerSounds.Tools[0], TowerSounds.Tools[1], TowerSounds.Tools[2], TowerSounds.Tools[3], TowerSounds.Tools[4],
                    TowerSounds.Explosion, TowerSounds.Vending, TowerSounds.BadgeBeep, TowerSounds.ImPing,
                    TowerSounds.MicrowaveBeep, TowerSounds.CoffeeSplash, TowerSounds.ComboUnlock,
                    TowerSounds.VoiceHelpZh, TowerSounds.VoiceHelpEn, TowerSounds.VoiceBossZh, TowerSounds.VoiceBossEn,
                    TowerSounds.VoiceSlipZh, TowerSounds.VoiceSlipEn, TowerSounds.VoiceCelebrateZh, TowerSounds.VoiceCelebrateEn,
                    TowerSounds.VoicePaZh, TowerSounds.VoicePaEn, TowerSounds.VoiceMicroZh, TowerSounds.VoiceMicroEn,
                    TowerSounds.VoiceGachaZh, TowerSounds.VoiceGachaEn, TowerSounds.VoiceAbyssZh, TowerSounds.VoiceAbyssEn
                };
                for (int ci = 0; ci < studioClips.Length; ++ci)
                {
                    int pk = W4bPcm.Peak(studioClips[ci]);
                    Check.That(pk > 2000 && pk < 31500, "Studio clip #" + ci + " peak out of safe studio range: " + pk);
                }
                game.Client.Language = UiLang.Zh; Loc.Sync(game.Client);
                Check.That(ReferenceEquals(TowerSounds.Voice(TowerSounds.VoiceBossZh, TowerSounds.VoiceBossEn), TowerSounds.VoiceBossZh),
                    "ZH language must select Chinese voice sample");
                game.Client.Language = UiLang.En; Loc.Sync(game.Client);
                Check.That(ReferenceEquals(TowerSounds.Voice(TowerSounds.VoiceBossZh, TowerSounds.VoiceBossEn), TowerSounds.VoiceBossEn),
                    "EN language must select English voice sample");
                Check.That(!ReferenceEquals(TowerSounds.VoiceBossZh, TowerSounds.VoiceBossEn),
                    "ZH and EN voice samples must be distinct clips");

                Check.That(game.Mixer.MusicEnabled, "Desktop window must enable studio Tower BGM");
                var bgmPcm = new short[1920 * 16];
                game.Mixer.Listen(sim.Current, sim.Effects, 0, false, true, sim.Player(0), sim.Cart, default(PassengerBody));
                game.Mixer.MixStereo(bgmPcm);
                int bgmPeak = W4bPcm.Peak(bgmPcm);
                int stereoDiff = 0;
                for (int si = 0; si < bgmPcm.Length; si += 2)
                    stereoDiff = Math.Max(stereoDiff, Math.Abs(bgmPcm[si] - bgmPcm[si + 1]));
                Check.That(bgmPeak > 400 && bgmPeak < 32000, "Studio BGM peak out of expected range: " + bgmPeak);
                Check.That(stereoDiff > 50, "Studio BGM should have stereo Rhodes/brass/room width, got diff=" + stereoDiff);
                game.Mixer.Stop();
                var silentPcm = new short[1920];
                game.Mixer.MixStereo(silentPcm);
                Check.That(silentPcm.All(v => v == 0), "Studio BGM did not silence on Stop()");

                // 6. Verify Real-Time 3D Proximity Voice Chat DSP (Stereo Pan + Floor/Lift Cutoff + 996 Downed Muffle)
                var vSim = OfficeSimulation.Open(TowerPlan.Campaign(1, 2), 9961);
                var vMix = new GameMixer(assets);
                vMix.Open(vSim.Current.RoundId);
                vMix.Apply(new PlaySettings { Volume = 100, Muted = false });
                vMix.ProximityVoiceEnabled = true;
                var voiceTone = new short[VoiceCodec.FrameSamples];
                for (int vi = 0; vi < voiceTone.Length; ++vi)
                    voiceTone[vi] = (short)(18000 * Math.Sin(2.0 * Math.PI * 1800.0 * vi / VoiceCodec.SampleRate));

                // Speaker P2 positioned directly to the RIGHT of Listener P1 (facing North, yaw=0) on Floor 0!
                var vPeople = new[] {
                    new PlayerBody { Floor = 0, Position = new PlanPoint(12.0, 12.0), Yaw = 0, RideTicks = 0 },
                    new PlayerBody { Floor = 0, Position = new PlanPoint(14.0, 12.0), Yaw = 0, RideTicks = 0 }
                };
                vMix.Listen(vSim.Current, vSim.Effects, 0, false, true, vPeople[0], vSim.Cart, default(PassengerBody), null, vPeople);
                // Drain the opening shift bell before isolating 3D Proximity Voice DSP output.
                vMix.MixStereo(new short[1920 * 100]);
                for (int f = 0; f < 3; ++f) vMix.PushVoiceFrame(1, voiceTone);
                var proxStereo = new short[1920 * 3];
                vMix.MixStereo(proxStereo);
                double sumL = 0, sumR = 0;
                for (int si = 0; si < proxStereo.Length; si += 2) { sumL += Math.Abs(proxStereo[si]); sumR += Math.Abs(proxStereo[si + 1]); }
                Check.That(sumR > sumL * 1.8 && sumR > 200000, "3D Proximity Voice should pan strongly to RIGHT ear when speaker is right of listener");
                Check.That((vMix.SpeakingMask & (1 << 1)) != 0, "SpeakingMask must flag active speaker P2 for 3D head wave HUD");

                // Speaker P2 changes floor (sealed elevator cutoff!) -> instant attenuation to silence!
                vSim.Tick(null);
                vPeople[1].Floor = 1;
                vMix.Listen(vSim.Current, vSim.Effects, 0, false, true, vPeople[0], vSim.Cart, default(PassengerBody), null, vPeople);
                for (int f = 0; f < 4; ++f) vMix.PushVoiceFrame(1, voiceTone);
                var settle = new short[1920 * 3];
                vMix.MixStereo(settle);
                var cutoffPcm = new short[1920];
                vMix.MixStereo(cutoffPcm);
                Check.That(W4bPcm.Peak(cutoffPcm) < 80, "Different-floor / sealed-lift voice must cut off cleanly, peak=" + W4bPcm.Peak(cutoffPcm));

                // Speaker P2 returns to Floor 0 while 996 Downed -> 520 Hz muffle attenuates 1.8 kHz tone dramatically!
                vSim.ForceDownPlayer(1);
                vSim.Tick(null);
                vPeople[1].Floor = 0;
                vMix.Listen(vSim.Current, vSim.Effects, 0, false, true, vPeople[0], vSim.Cart, default(PassengerBody), null, vPeople);
                for (int f = 0; f < 4; ++f) vMix.PushVoiceFrame(1, voiceTone);
                var mufWarm = new short[1920 * 2];
                vMix.MixStereo(mufWarm);
                var mufPcm = new short[1920 * 2];
                vMix.MixStereo(mufPcm);
                double mufR = 0;
                for (int si = 0; si < mufPcm.Length; si += 2) mufR += Math.Abs(mufPcm[si + 1]);
                Check.That(mufR > 5000 && mufR < sumR * 0.55, "996 Downed muffle filter should attenuate high frequencies cleanly");

                vMix.Stop();
                var vZero = new short[1920];
                vMix.MixStereo(vZero);
                Check.That(vZero.All(v => v == 0), "ProximityVoiceMixer did not silence cleanly on Stop()");

                // Verify XInput Gamepad deadzone, cubic aim curve, and live state mapping
                Check.That(GamepadInput.NormalizeStick(5000, 0.22) == 0, "Gamepad deadzone must suppress small stick drift");
                Check.That(GamepadInput.NormalizeStick(32767, 0.22) > 0.99 && GamepadInput.NormalizeStick(-32768, 0.22) < -0.99,
                    "Gamepad full stick deflection must normalize to +/-1.0");
                double gyaw, gpitch, gpitchInv;
                GamepadInput.ComputeLookDelta(0.8, 0.5, 0.016, 100, false, out gyaw, out gpitch);
                GamepadInput.ComputeLookDelta(0.8, 0.5, 0.016, 100, true, out gyaw, out gpitchInv);
                Check.That(gyaw > 0 && gpitch > 0 && Math.Abs(gpitch + gpitchInv) < 1e-9, "Gamepad look curve & InvertY mismatch");

                // Verify client4 settings persistence (ProximityVoice & VoiceOpenMic)
                var cs = new ClientSettings { ProximityVoice = true, VoiceOpenMic = true, Language = UiLang.Zh };
                var csDecoded = ClientSettings.Decode(cs.Encode());
                Check.That(csDecoded.ProximityVoice && csDecoded.VoiceOpenMic && csDecoded.Language == UiLang.Zh,
                    "ClientSettings client4 voice prefs failed round-trip");
                Console.WriteLine("OK Studio AudioPack(28) + Bilingual Voices + 8-bar Stereo BGM + 3D Proximity Voice DSP verified, peak=" + bgmPeak + " stereoDiff=" + stereoDiff);
                FrameCapture.CheckGl();
            }
        }
    }
}
