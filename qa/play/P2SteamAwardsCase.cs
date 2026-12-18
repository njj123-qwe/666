using System;
using System.Linq;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    // 1.0 P2 Verification: Steamworks SDK dynamic loader graceful fallback,
    // +connect_lobby CLI parsing, SteamLobbyTransport IRoomTransport contract,
    // Achievement registry mapping, Cloud save mirror, and Results Awards Ceremony.
    internal static class P2SteamAwardsCase
    {
        public static void Run()
        {
            SteamPlatformLifecycleAndConnectLobbyParsing();
            SteamLobbyTransportAndAchievementCloudSync();
            WorkplaceChaosAwardsEvaluation();
        }

        private static void SteamPlatformLifecycleAndConnectLobbyParsing()
        {
            SteamPlatform.Shutdown();
            bool active = SteamPlatform.Initialize(new[] { "OffDuty.exe", "+connect_lobby", "109775241012345678" });
            Check.Eq(false, active, "No steam_api64.dll in QA runner -> graceful OfflineFallback");
            Check.Eq(SteamStatus.OfflineFallback, SteamPlatform.Status);
            Check.Eq(SteamPlatform.DevAppId, SteamPlatform.AppId);
            Check.Eq(109775241012345678UL, SteamPlatform.PendingConnectLobbyId, "Parsed +connect_lobby Steam Lobby ID");
            Check.Eq(true, SteamPlatform.StatusLabel(true).Contains("Steamworks"), "EN Steam status label");
            Check.Eq(true, SteamPlatform.StatusLabel(false).Contains("Steamworks"), "ZH Steam status label");
            SteamPlatform.RunCallbacks(); // Must be safe no-op in fallback
            Console.WriteLine("OK P2 SteamPlatform dynamic init fallback & +connect_lobby parser");
        }

        private static void SteamLobbyTransportAndAchievementCloudSync()
        {
            using (var transport = new SteamLobbyTransport(109775241012345678UL, "127.0.0.1:51234#OFF1"))
            {
                IRoomTransport iface = transport;
                Check.Eq(false, iface.Closed);
                Check.Eq("127.0.0.1:51234#OFF1", iface.Endpoint, "Fallback endpoint when Steam offline");
                iface.Pump(0.02);
                Check.Eq(false, transport.InviteFriends(), "Overlay invite safely returns false when Steam offline");
            }

            // Achievement sync maps StampBook + Campaign stages + P0/P1 milestones.
            SteamPlatform.SyncFromProgress((1 << 0) | (1 << 24), (1 << 0) | (1 << 4), HighlightKind.CeoDefeated, 5);
            Check.Eq(true, SteamPlatform.HasAchievement("ACH_STAMP_01"));
            Check.Eq(true, SteamPlatform.HasAchievement("ACH_STAMP_25"));
            Check.Eq(true, SteamPlatform.HasAchievement("ACH_CAMPAIGN_STAGE_1"));
            Check.Eq(true, SteamPlatform.HasAchievement("ACH_CEO_MECH_CLEAR"));
            Check.Eq(true, SteamPlatform.HasAchievement("ACH_SSS_STYLE"));
            Check.Eq(true, SteamPlatform.UnlockedAchievementCount >= 5);

            // Cloud save mirror read/write round-trip.
            Check.Eq(true, SteamPlatform.CloudWriteText("career-summary.txt", "coins=888;campaign=31"));
            Check.Eq("coins=888;campaign=31", SteamPlatform.CloudReadText("career-summary.txt"));
            SteamPlatform.Shutdown();
            Console.WriteLine("OK P2 SteamLobbyTransport + Achievements (" + SteamPlatform.UnlockedAchievementCount + ") + Cloud mirror");
        }

        private static void WorkplaceChaosAwardsEvaluation()
        {
            var sim = OfficeSimulation.Open(TowerPlan.Campaign(5, 1), 10001);
            var players = new[] { sim.Player(0) };
            var riders = Enumerable.Range(0, sim.Current.Total).Select(sim.Passenger).ToArray();
            var eng = new ShowdownPlay(sim.Layout, players, riders, new[] { true }, new[] { false }, false, false, 5);

            // Default award is ClockOutPro
            var aw0 = RoundAward.Evaluate(eng.Frame(), 0);
            Check.Eq(AwardKind.ClockOutPro, aw0.Kind);

            // Reach SSS Style -> OffDutyGod!
            eng.AwardCoins(0, 100, 720);
            var awSss = RoundAward.Evaluate(eng.Frame(), 0);
            Check.Eq(AwardKind.OffDutyGod, awSss.Kind, "SSS Style earns OffDutyGod award");
            Check.Eq(5, awSss.StyleGrade);
            Check.Eq(2.00, awSss.StyleMultiplier);

            // Defeating CEO Mech overrides to CeoSlayer!
            var room = eng.Frame().Floor(0);
            room.Boss.Health = 1;
            room.Boss.Position = new PlanPoint(12.0, 12.0);
            eng.PlaceCast(room);
            players[0].Position = new PlanPoint(12.0, 14.5);
            players[0].Yaw = 0;
            var fire = new PlayerIntent[1];
            fire[0].SlidePressed = true;
            eng.Step(sim.Current, fire, 1, sim.Cart);
            for (int t = 0; t < 20; ++t) { eng.Step(sim.Current, new PlayerIntent[1], 1, sim.Cart); sim.Tick(null); }
            var awCeo = RoundAward.Evaluate(eng.Frame(), 0);
            Check.Eq(AwardKind.CeoSlayer, awCeo.Kind, "Defeating 50F CEO earns CeoSlayer award");
            Console.WriteLine("OK P2 Workplace Chaos Awards Ceremony evaluation");
        }
    }
}
