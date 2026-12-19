using System;
using System.Linq;
using System.Net;
using System.Threading;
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
            SteamMatchmakingLobbyAndVoiceRelay();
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

        private static void SteamMatchmakingLobbyAndVoiceRelay()
        {
            // 1. Steam Matchmaking Lobby creation, metadata & joinable lifecycle
            ulong lid = SteamPlatform.CreateMatchmakingLobby(4, "tower", 5, "127.0.0.1:51234#996X");
            Check.Eq(true, lid != 0 && SteamPlatform.CurrentLobbyId == lid, "Created Steam matchmaking lobby");
            Check.Eq("tower", SteamPlatform.GetLobbyMetadata(lid, "mode"));
            Check.Eq("5", SteamPlatform.GetLobbyMetadata(lid, "stage"));
            Check.Eq("127.0.0.1:51234#996X", SteamPlatform.GetLobbyMetadata(lid, "invite"));
            Check.Eq(true, SteamPlatform.SetLobbyJoinable(false));
            Check.Eq("0", SteamPlatform.GetLobbyMetadata(lid, "joinable"));
            SteamPlatform.LeaveMatchmakingLobby();
            Check.Eq(0UL, SteamPlatform.CurrentLobbyId, "Left Steam matchmaking lobby cleanly");

            // 2. VoiceCodec 16 kHz IMA-ADPCM round-trip fidelity (320 samples -> 163 bytes)
            var tone = new short[VoiceCodec.FrameSamples];
            for (int i = 0; i < tone.Length; ++i)
                tone[i] = (short)(14000 * Math.Sin(2.0 * Math.PI * 440.0 * i / VoiceCodec.SampleRate));
            var encoded = new byte[VoiceCodec.PayloadBytes];
            int nBytes = VoiceCodec.EncodeFrame(tone, 0, encoded, 0);
            Check.Eq(VoiceCodec.PayloadBytes, nBytes, "Expected 163-byte ADPCM voice frame");
            var decoded = new short[VoiceCodec.FrameSamples];
            int nOut = VoiceCodec.DecodeFrame(encoded, 0, nBytes, decoded, 0);
            Check.Eq(VoiceCodec.FrameSamples, nOut);
            double rmsIn = VoiceCodec.ComputeRms(tone, 0, tone.Length);
            double rmsOut = VoiceCodec.ComputeRms(decoded, 0, decoded.Length);
            Check.Eq(true, rmsOut > rmsIn * 0.75 && rmsOut < rmsIn * 1.25, "ADPCM voice RMS preserved");

            // 3. VoiceRelay UDP loopback Host <-> Guest1 <-> Guest2 + passcode rejection
            using (var host = VoiceRelay.Host(IPAddress.Loopback, 0, "VOX9"))
            using (var g1 = VoiceRelay.Join(IPAddress.Loopback, host.Port, 1, "VOX9"))
            using (var g2 = VoiceRelay.Join(IPAddress.Loopback, host.Port, 2, "VOX9"))
            using (var intruder = VoiceRelay.Join(IPAddress.Loopback, host.Port, 3, "BAD!"))
            {
                Check.Eq(true, host.Available && g1.Available && g2.Available, "UDP VoiceRelay sockets bound cleanly");
                for (int w = 0; w < 5; ++w) { host.Pump(); g1.Pump(); g2.Pump(); Thread.Sleep(4); }

                // Intruder with wrong passcode must be silently dropped
                intruder.SendSpeech(tone);
                for (int w = 0; w < 5; ++w) { host.Pump(); g1.Pump(); g2.Pump(); Thread.Sleep(4); }
                VoiceFrame bad;
                Check.Eq(false, host.TryDequeue(out bad), "Unauthorized voice packet with wrong passcode must be rejected");

                // Guest 1 speaks -> received by Host AND relayed to Guest 2!
                Check.Eq(true, g1.SendSpeech(tone));
                VoiceFrame atHost = default(VoiceFrame), atG2 = default(VoiceFrame);
                bool gotHost = false, gotG2 = false;
                for (int w = 0; w < 30 && !(gotHost && gotG2); ++w)
                {
                    host.Pump(); g1.Pump(); g2.Pump();
                    if (!gotHost) gotHost = host.TryDequeue(out atHost);
                    if (!gotG2) gotG2 = g2.TryDequeue(out atG2);
                    if (!(gotHost && gotG2)) Thread.Sleep(4);
                }
                Check.Eq(true, gotHost && atHost.Slot == 1, "Host received Guest 1 voice frame");
                Check.Eq(true, gotG2 && atG2.Slot == 1, "Guest 2 received relayed Guest 1 voice frame");
                Check.Eq(true, VoiceCodec.ComputeRms(atG2.Samples, 0, atG2.Samples.Length) > 0.15, "Relayed voice PCM audible");

                // 4. Per-slot CrewProfile sync (Headgear, Perk, CartSkin, Nickname) over UDP sidecar!
                Check.Eq(true, host.BroadcastProfile(0, 4, 4, 1, "CEO_Buster"));
                Check.Eq(true, g1.BroadcastProfile(1, 3, 1, 2, "DemoIntern"));
                for (int w = 0; w < 25; ++w)
                {
                    host.Pump(); g1.Pump(); g2.Pump();
                    if (host.Profile(1).Valid && g2.Profile(1).Valid && g2.Profile(0).Valid) break;
                    Thread.Sleep(4);
                }
                Check.Eq(true, host.Profile(1).Valid && host.Profile(1).Headgear == 3 && host.Profile(1).Perk == 1 && host.Profile(1).Name == "DemoIntern",
                    "Host received Guest 1 CrewProfile (Headgear/Perk/Name)");
                Check.Eq(true, g2.Profile(1).Valid && g2.Profile(1).Headgear == 3 && g2.Profile(1).Name == "DemoIntern",
                    "Guest 2 received relayed Guest 1 CrewProfile");
                Check.Eq(true, g2.Profile(0).Valid && g2.Profile(0).Headgear == 4 && g2.Profile(0).CartSkin == 1 && g2.Profile(0).Name == "CEO_Buster",
                    "Guest 2 received Host CrewProfile");
            }
            // 5. Steam P2P sockets & ConsumePendingConnectLobby safe fallback checks
            Check.Eq(false, SteamPlatform.SocketsReady);
            Check.Eq(0u, SteamPlatform.OpenP2PListenSocket(0));
            Check.Eq(false, SteamPlatform.SendP2PMessage(0, new byte[] { 1, 2 }, 2));
            Console.WriteLine("OK Steam Matchmaking Lobby + VoiceCodec + UDP VoiceRelay + P1-P4 CrewProfile sync verified");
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
