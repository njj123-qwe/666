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
    internal static class Expansion09SceneCase
    {
        private const int W = 1280, H = 720;

        public static void Run()
        {
            var assets = OfficeAssets.Load();
            string root = Path.GetFullPath("EX09-" + Guid.NewGuid().ToString("N"));
            try
            {
                VerifyExploreAndThreeFloors(assets, Path.Combine(root, "explore"));
                VerifyDirectorCombosEventsAndVending(assets, Path.Combine(root, "vfx"));
                VerifyWardrobeAndLiveGloves(assets, Path.Combine(root, "wardrobe"));
                VerifyPasscodeAndCrossNetUi(assets, Path.Combine(root, "net"));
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

        private static Bitmap Capture(OfficeWindow window, GameScreen screen, GameFlow game, string name)
        {
            screen.Draw(W, H, game);
            return FrameCapture.Read(window, "EX09-" + name + ".png");
        }

        private static double DiffRatio(Bitmap a, Bitmap b)
        {
            int diff = 0, total = 0;
            for (int y = 0; y < a.Height; y += 4)
            for (int x = 0; x < a.Width; x += 4)
            {
                var p = a.GetPixel(x, y);
                var q = b.GetPixel(x, y);
                if (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) > 24) ++diff;
                ++total;
            }
            return total == 0 ? 0 : diff / (double)total;
        }

        private static void VerifyExploreAndThreeFloors(OfficeAssets assets, string profileDir)
        {
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            {
                window.Attach(assets, new PlayerProfile(profileDir));
                var game = window.Game;
                FrameCapture.CheckContext();
                Check.That(game.Page == GamePage.Door && game.Tower, "Expected Tower door");
                Check.That(window.Render(), "Failed to render Door");

                // Verify X key enters 9-floor Free Explore mode via OfficeWindow.ProcessKeyMessage.
                TapKey(window, Keys.X);
                Check.That(game.Playing && game.FreeExplore && !game.Rehearsal, "X did not open Free Explore");
                var sim = game.Session.Simulation;
                Check.That(sim.Effects.Tower.FloorCount == 9, "Free Explore should expose all 9 floors");
                Check.That(game.Session.Shift.Tower.Floors.Count == 9, "Free Explore shift should contain all 9 floors");

                // Render Free Explore HUD + 9-row TowerMapView cleanly at 720p.
                Check.That(window.Render(), "Failed to render Free Explore HUD");
                using (FrameCapture.Read(window, "EX09-explore-hud.png")) { }
                SendKey(window, Keys.Tab, true);
                Check.That(game.MapOpen && window.Render(), "Failed to render 9-floor map");
                using (FrameCapture.Read(window, "EX09-explore-map9.png")) { }
                SendKey(window, Keys.Tab, false);

                // Verify Shop keys 3/4/5 and Shift are whitelisted through ProcessKeyMessage.
                TapKey(window, Keys.D3);
                TapKey(window, Keys.D4);
                TapKey(window, Keys.D5);
                SendKey(window, Keys.ShiftKey, true);
                SendKey(window, Keys.ShiftKey, false);

                // Render the 3 new departments (B1=1, 28F=28, 50F=50) + 3D vending machine directly.
                var allMaps = new FloorMap[9];
                var allCounts = new int[9];
                for (int f = 0; f < 9; ++f) { allMaps[f] = sim.Layout.For(f); allCounts[f] = 1; }
                var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
                var fullTower = new TowerState(allMaps, (1 << 9) - 1, allCounts, riders, null, null);
                var fullFx = new OfficeEffects(sim.Current, sim.Effects.Gear, sim.Cart, riders, null, fullTower, null, sim.Effects.Showdown);

                using (var canvas = new Canvas3D(assets))
                using (var scene = new OfficeScene(canvas))
                using (var cast = new OfficeCast(canvas))
                {
                    int[] targetFloors = { 1, 28, 50 };
                    Bitmap[] shots = new Bitmap[targetFloors.Length];
                    try
                    {
                        for (int idx = 0; idx < targetFloors.Length; ++idx)
                        {
                            int num = targetFloors[idx];
                            int floorIndex = -1;
                            for (int f = 0; f < 9; ++f)
                                if (allMaps[f].Number == num) { floorIndex = f; break; }
                            Check.That(floorIndex >= 0, "Free Explore missing floor " + num);
                            var map = allMaps[floorIndex];
                            // View towards Landmark + Vending machine on north wall.
                            var eye = new V3(12.2, 1.62, 17.4);
                            var target = map.Landmark.Center;
                            double yaw = Math.Atan2(target.X - eye.X, eye.Z - target.Y);
                            var cam = new View(eye, yaw, -.06, 85, floorIndex);
                            var pose = scene.Draw(W, H, sim.Current, fullFx, sim.Cart, cam, -1, false);
                            cast.Draw(sim.Current, fullFx, sim.Cart, new[] { sim.Player(0) }, riders, pose, -1, false);
                            shots[idx] = FrameCapture.Read(window, "EX09-floor-" + num + ".png");

                            // Also inspect the 3D vending machine on the north wall at (20.35, 0.42).
                            var vendCam = new View(new V3(20.35, 1.52, 4.1), 0, -.12, 75, floorIndex);
                            scene.Draw(W, H, sim.Current, fullFx, sim.Cart, vendCam, -1, false);
                            using (FrameCapture.Read(window, "EX09-vending-" + num + ".png")) { }
                        }
                        Check.That(DiffRatio(shots[0], shots[1]) > .20 && DiffRatio(shots[1], shots[2]) > .20 &&
                            DiffRatio(shots[0], shots[2]) > .20, "New 3D departments lack distinct visuals");
                    }
                    finally
                    {
                        for (int i = 0; i < shots.Length; ++i)
                            if (shots[i] != null) shots[i].Dispose();
                    }
                }
                FrameCapture.CheckGl();
            }

            // Also verify clicking the Door Free Explore card directly.
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            {
                window.Attach(assets, new PlayerProfile(profileDir + "-click"));
                var game = window.Game;
                game.Click(true, 836, 574, W, H);
                game.Click(false, 836, 574, W, H);
                Check.That(game.Playing && game.FreeExplore, "Clicking Door Free Explore card failed");
                FrameCapture.CheckGl();
            }
        }

        private static void VerifyDirectorCombosEventsAndVending(OfficeAssets assets, string profileDir)
        {
            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            using (var surface = new WglSurface(window))
            using (var canvas = new Canvas3D(assets))
            using (var screen = new GameScreen(canvas))
            {
                FrameCapture.CheckContext();
                var shift = TowerPlan.FreeExplore();
                var sim = OfficeSimulation.Open(shift, 909);
                sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, 1) });
                var state = sim.Current;
                var fx = sim.Effects;
                var baseShow = fx.Showdown;
                int floor = 0;

                // Build a rich synthetic ShowdownFrame exercising KPI Director, all 4 ComboMods,
                // Stun/Ricochet/Laser shots, Big Event, Coins, and Highlight.
                var kits = new StaffKit[baseShow.Count];
                for (int i = 0; i < kits.Length; ++i) kits[i] = baseShow.Kit(i);
                kits[0].Coins = 185;
                kits[0].Mods = ComboMod.StunStapler | ComboMod.RicochetPan | ComboMod.RocketChair | ComboMod.JetCart;
                kits[0].JetUntil = state.Tick + 60;
                kits[0].Weapon = Weapon.Stapler;
                kits[0].Wear = Workwear.Shoes;
                kits[0].Item = Supply.Coffee;
                kits[0].Story = Bulletin.ComboStun;
                kits[0].StoryAt = state.Tick;

                var rooms = new DepartmentState[baseShow.FloorCount];
                for (int i = 0; i < rooms.Length; ++i) rooms[i] = baseShow.Floor(i);
                rooms[floor].Snitch.Stunned = state.Tick + 90;

                var strips = new TapeStrip[baseShow.Count];
                for (int i = 0; i < strips.Length; ++i) strips[i] = baseShow.Strip(i);

                var shots = new[]
                {
                    new PaperShot { Floor = floor, Owner = 0, Born = state.Tick, Weapon = Weapon.Stapler, Stun = true, Position = new PlanPoint(12, 8.2), Yaw = Math.PI },
                    new PaperShot { Floor = floor, Owner = 0, Born = state.Tick, Weapon = Weapon.Pan, Ricochet = true, Position = new PlanPoint(13.2, 8.8), Yaw = Math.PI },
                    new PaperShot { Floor = floor, Owner = 0, Born = state.Tick, Weapon = Weapon.Paper, Laser = true, Position = new PlanPoint(11.0, 9.2), Yaw = 0 }
                };

                var director = new Manager
                {
                    Position = new PlanPoint(12.0, 10.6),
                    Aim = new PlanPoint(12.0, 8.2),
                    Yaw = 0,
                    Health = 6,
                    Maximum = 8,
                    Wakes = 0,
                    WindUp = state.Tick,
                    Attack = Strike.Laser,
                    Walking = true
                };

                var synthetic = new ShowdownFrame(kits, rooms, strips, shots, shots.Length, true,
                    BigEventKind.YearEndAudit, state.Tick, state.Tick + 400, floor, director,
                    HighlightKind.DirectorDown, 1);

                var riders = Enumerable.Range(0, state.Total).Select(sim.Passenger).ToArray();
                riders[0].SlideTick = state.Tick;
                riders[0].Velocity = new PlanPoint(0, -8.5);
                var people = new[] { sim.Player(0) };
                people[0].Position = new PlanPoint(12.0, 4.8);
                people[0].Yaw = Math.PI;
                var cart = sim.Cart;
                cart.Position = new PlanPoint(10.4, 7.2);
                cart.Floor = floor;

                var richFx = new OfficeEffects(state, fx.Gear, cart, riders, null, fx.Tower, null, synthetic);
                var settings = new PlaySettings { Subtitles = true };
                var hints = new PlayHints();

                // 1) Render KPI Director Laser + Big Event YearEndAudit + Combo VFX + Coins/Mods HUD.
                screen.DrawRound(W, H, state, richFx, cart, people, riders, 0, settings, hints, false);
                using (var bossShot = FrameCapture.Read(window, "EX09-director-laser.png"))
                {
                    Check.That(bossShot.Width == W && bossShot.Height == H, "Director laser frame invalid");
                }

                // 2) Render KPI Director Audit shockwave + Vending HUD (player standing beside Vending).
                director.Attack = Strike.Audit;
                var auditFrame = new ShowdownFrame(kits, rooms, strips, shots, shots.Length, true,
                    BigEventKind.TeamBuilding, state.Tick, state.Tick + 400, floor, director,
                    HighlightKind.DirectorDown, 1);
                var vendingPlayer = people[0];
                vendingPlayer.Position = fx.Tower.Map(floor).Annex.Vending;
                vendingPlayer.Yaw = 0;
                people[0] = vendingPlayer;
                var auditFx = new OfficeEffects(state, fx.Gear, cart, riders, null, fx.Tower, null, auditFrame);
                screen.DrawRound(W, H, state, auditFx, cart, people, riders, 0, settings, hints, false);
                using (var vendShot = FrameCapture.Read(window, "EX09-vending-hud.png"))
                {
                    Check.That(vendShot.Width == W && vendShot.Height == H, "Vending HUD frame invalid");
                }

                // 3) Verify Audio & Subtitles trigger cleanly on new Big Event / Director / Vending cues.
                var mixer = new GameMixer(assets);
                mixer.Open(state.RoundId);
                mixer.Listen(state, richFx, 0, false, true, people[0], cart, default(PassengerBody), riders);
                var pcm = new short[1920];
                mixer.MixStereo(pcm);
                int peak = 0;
                for (int i = 0; i < pcm.Length; ++i) peak = Math.Max(peak, Math.Abs((int)pcm[i]));
                Check.That(peak > 500 && peak < 32767, "Expected synthesized 0.8 audio peak, got " + peak);

                var subs = new SubtitleQueue();
                subs.Observe(state, richFx, people[0], 0, true, 0);
                sim.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, 2) });
                var nextState = sim.Current;
                var kit2 = (StaffKit[])kits.Clone();
                kit2[0].Story = Bulletin.BuyMod;
                kit2[0].StoryAt = nextState.Tick;
                var nextShow = new ShowdownFrame(kit2, rooms, strips, shots, shots.Length, true,
                    BigEventKind.FireDrill, nextState.Tick, nextState.Tick + 300, floor, director,
                    HighlightKind.DirectorDown, 1);
                var nextFx = new OfficeEffects(nextState, fx.Gear, cart, riders, null, fx.Tower, null, nextShow);
                subs.Observe(nextState, nextFx, people[0], 0, true, 0);
                var activeSubs = new SubtitleEntry[SubtitleQueue.MaxLines];
                int subCount = subs.CopyActive(nextState.Tick, activeSubs);
                Check.That(subCount > 0, "Expected subtitle line for 0.8 event/vending cue");

                // 4) Verify GameInput maps D3/D4/D5 and Shift boost into KitKeys.Shop1/2/3.
                var gi = new GameInput();
                gi.Key(Keys.D3, true);
                var s1 = gi.Read(1, 0, 1, false);
                Check.That((s1.Kit & KitKeys.Shop1) != 0, "D3 must set KitKeys.Shop1");
                gi.Key(Keys.D4, true);
                var s2 = gi.Read(1, 0, 2, false);
                Check.That((s2.Kit & KitKeys.Shop2) != 0, "D4 must set KitKeys.Shop2");
                gi.SetBoost(true);
                var s3 = gi.Read(1, 0, 3, false);
                Check.That((s3.Kit & KitKeys.Shop3) != 0, "Shift boost must set KitKeys.Shop3");

                FrameCapture.CheckGl();
            }
        }

        private static void VerifyWardrobeAndLiveGloves(OfficeAssets assets, string profileDir)
        {
            var profile = new PlayerProfile(profileDir);
            // Seed career coins so the test can buy & equip a glove skin and a bonus title.
            Check.That(profile.Career.RecordRun(1200, 12, 3, 1, (1 << 9) - 1, 15), "Failed to seed career");

            using (var window = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            using (var surface = new WglSurface(window))
            using (var canvas = new Canvas3D(assets))
            using (var screen = new GameScreen(canvas))
            using (var game = new GameFlow(Deck.ForTower(assets.Roster, 21), profile, new GameMixer(assets), assets.Csv))
            {
                FrameCapture.CheckContext();
                // Capture Door with default orange glove (skin 0).
                Bitmap beforeGlove = Capture(window, screen, game, "glove-skin0");
                try
                {
                    // Open Collection Book (B), switch to Page 2 (D2), click Mint Green skin (index 1) & Title 0.
                    game.Key(Keys.B, true);
                    Check.That(game.AlbumOpen && game.AlbumPage == 0, "Album failed to open on Page 1");
                    game.Key(Keys.D2, true);
                    game.Key(Keys.D2, false);
                    Check.That(game.AlbumPage == 1, "D2 did not switch Album to Wardrobe Page 2");
                    using (Capture(window, screen, game, "wardrobe-page2")) { }

                    // Click skin index 1 card center in 1280x720 coordinates.
                    double scale = Math.Min(W / 1248.0, H / 704.0);
                    double ox = W * .5 / scale - 596, oy = H * .5 / scale - 329;
                    int skinX = (int)Math.Round((ox + 18 + 390 + 188) * scale);
                    int skinY = (int)Math.Round((oy + 206 + 37) * scale);
                    game.Click(true, skinX, skinY, W, H);
                    game.Click(false, skinX, skinY, W, H);
                    Check.That(game.Career.EquippedSkin == 1, "Clicking skin card 1 did not buy/equip Mint Green skin");

                    int titleX = (int)Math.Round((ox + 18 + 188) * scale);
                    int titleY = (int)Math.Round((oy + 414 + 35) * scale);
                    game.Click(true, titleX, titleY, W, H);
                    game.Click(false, titleX, titleY, W, H);
                    Check.That(game.Career.ActiveTitleOrNull() == CareerBook.Titles[0].Name,
                        "Clicking title card 0 did not equip bonus title");

                    game.Key(Keys.B, false);
                    Check.That(!game.AlbumOpen, "Releasing B did not close Album");

                    // Re-capture Door: 3D badge glove color MUST change immediately!
                    using (var afterGlove = Capture(window, screen, game, "glove-skin1"))
                    {
                        int gloveChanged = 0;
                        // Badge hand sits in the right foreground quadrant.
                        for (int y = 320; y < 700; y += 2)
                        for (int x = 760; x < 1260; x += 2)
                        {
                            var a = beforeGlove.GetPixel(x, y);
                            var b = afterGlove.GetPixel(x, y);
                            if (Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) > 40) ++gloveChanged;
                        }
                        Console.WriteLine("Wardrobe 3D glove color changed pixels=" + gloveChanged);
                        Check.That(gloveChanged > 400, "Equipping glove skin did not recolor 3D hand");
                    }
                }
                finally { beforeGlove.Dispose(); }
                FrameCapture.CheckGl();
            }
        }

        private static void VerifyPasscodeAndCrossNetUi(OfficeAssets assets, string profileDir)
        {
            using (var hostWin = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            using (var guestWin = new OfficeWindow { ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, ClientSize = new Size(W, H) })
            {
                hostWin.Attach(assets, new PlayerProfile(profileDir + "-host"));
                guestWin.Attach(assets, new PlayerProfile(profileDir + "-guest"));
                var host = hostWin.Game;
                var guest = guestWin.Game;

                // Navigate Host to Host page, generate passcode, toggle AllowPublicHost, then host loopback.
                TapKey(hostWin, Keys.Down);
                TapKey(hostWin, Keys.Enter);
                TapKey(hostWin, Keys.Enter);
                Check.That(host.Page == GamePage.Host, "Host did not reach Create Room page");
                Check.That(hostWin.Render(), "Failed to render Host page");

                host.GenerateHostPasscode();
                Check.That(host.HostPasscode.Length == 4, "GenerateHostPasscode must create 4-char code");
                host.ToggleAllowPublicHost();
                Check.That(host.AllowPublicHost, "AllowPublicHost did not toggle on");

                // Keyboard Down, Down still lands on Loopback (Selection == 2) -> C1 compatibility!
                TapKey(hostWin, Keys.Down);
                TapKey(hostWin, Keys.Down);
                Check.That(host.Selection == 2, "Host Selection == 2 must remain Loopback");
                TapKey(hostWin, Keys.Enter);
                Check.That(host.Page == GamePage.Room && host.Room != null, "Host failed to open Room");
                string invite = host.Room.InviteString;
                Check.That(invite.Contains("#" + host.HostPasscode), "InviteString missing passcode: " + invite);
                host.CopyInviteCode();
                Check.That(host.Notice.Contains("Copied invite") || host.Notice.Contains("已复制邀请码"),
                    "CopyInviteCode missing confirmation notice: " + host.Notice);
                Check.That(hostWin.Render(), "Failed to render Room page with invite code");

                // Navigate Guest to Join page, verify Shift+3 '#' typing & public toggle & invite paste!
                TapKey(guestWin, Keys.Down);
                TapKey(guestWin, Keys.Enter);
                TapKey(guestWin, Keys.Down);
                TapKey(guestWin, Keys.Enter);
                Check.That(guest.Page == GamePage.Join, "Guest did not reach Join page");

                // Verify public IP is rejected while AllowPublicJoin == false.
                guest.Paste("8.8.8.8:7777#ABCD");
                TapKey(guestWin, Keys.Enter);
                Check.That(guest.Room == null && guest.Page == GamePage.Join && guest.Notice.Length > 0,
                    "Public IP must be rejected when AllowPublicJoin is false");

                // Verify Shift+3 '#' and letter typing works on Join page.
                guest.Paste("127.0.0.1:" + host.Room.Port);
                TapKey(guestWin, Keys.D3, Keys.Shift);
                TapKey(guestWin, Keys.A);
                Check.That(guest.Address.EndsWith("#A", StringComparison.Ordinal),
                    "Shift+3 + A did not append #A, got " + guest.Address);

                // Paste the real invite code (with passcode) and join cleanly!
                guest.Paste(invite);
                Check.That(guest.Address == invite, "Invite paste altered string: " + guest.Address);
                Check.That(guestWin.Render(), "Failed to render Join page");
                TapKey(guestWin, Keys.Enter);
                C1Case.Wait(host, guest, () => guest.Page == GamePage.Room && host.Room.Count == 2);
                Check.That(guest.Room != null && guest.Room.Joined && guest.Room.Passcode == host.HostPasscode,
                    "Guest failed to join passcode-protected room via InviteString");

                FrameCapture.CheckGl();
            }
        }
    }
}
