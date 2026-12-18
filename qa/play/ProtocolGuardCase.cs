using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using OffDuty.Net;
using OffDuty.Rules;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    // Records a fixed layout signature (versions, message tags, packet lengths,
    // enum ranges, and canonical wire frames) tied to Wire.ClassicProtocol and
    // Wire.TowerProtocol. Changing any wire format without bumping Protocol()
    // fails this guard.
    internal static class ProtocolGuardCase
    {
        private const byte ExpectedClassicProtocol = 3;
        private const byte ExpectedTowerProtocol = 8;
        private const string ExpectedSignature = "DADF8ED8FC7BC0E120A6BA2258FA854396CD3BE79D61DE9E965E83F523D38AFB";

        private const string FixedCsv =
            "key,near,west,east,north,hazard\n" +
            "M1,A,B,C,D,M\n" +
            "M2,A,D,E,C,M\n" +
            "W1,A,B,C,E,W\n" +
            "W2,A,D,B,C,W\n" +
            "T1,A,B,C,D,T\n" +
            "T2,A,E,C,B,T\n";

        public static void Run()
        {
            var classic = new Session(FixedCsv);
            var tower = Session.ForTower(FixedCsv);
            Check.Eq(ExpectedClassicProtocol, Wire.ClassicProtocol,
                "Wire.ClassicProtocol changed; update ProtocolGuardCase after reviewing wire compatibility");
            Check.Eq(ExpectedTowerProtocol, Wire.TowerProtocol,
                "Wire.TowerProtocol changed; update ProtocolGuardCase after reviewing wire compatibility");
            Check.Eq(ExpectedClassicProtocol, Wire.Protocol(classic), "classic Protocol() mismatch");
            Check.Eq(ExpectedTowerProtocol, Wire.Protocol(tower), "tower Protocol() mismatch");

            // Verify named wire constants match expected v3/v7 framing sizes.
            Check.Eq(1, Wire.FrameHeaderBytes);
            Check.Eq(3, Wire.ExtendedHeaderBytes);
            Check.Eq(1, Wire.PulseBodyBytes);
            Check.Eq(1, Wire.GoodbyeBodyBytes);
            Check.Eq(2, Wire.RefusedBodyBytes);
            Check.Eq(2, Wire.ReadyBodyBytes);
            Check.Eq(4, Wire.RoomBodyBytes);
            Check.Eq(2, Wire.HelloHeaderBytes);
            Check.Eq(64, Wire.ContentHashBytes);
            Check.Eq(8, Wire.PasscodeTokenBytes);
            Check.Eq(32, Wire.MaxRevisionBytes);
            Check.Eq(66, Wire.HelloFixedBytes);
            Check.Eq(74, Wire.TowerHelloFixedBytes);
            Check.Eq(67, Wire.MinHelloBodyBytes);
            Check.Eq(75, Wire.MinTowerHelloBodyBytes);
            Check.Eq(98, Wire.MaxClassicHelloBodyBytes);
            Check.Eq(106, Wire.MaxTowerHelloBodyBytes);
            Check.Eq(106, Wire.MaxBody);
            Check.Eq(46, Wire.ClassicInputBodyBytes);
            Check.Eq(50, Wire.TowerInputBodyBytes);
            Check.Eq(18, Wire.HandsBodyBytes);
            Check.Eq(4096, Wire.MaxView);

            // Build canonical serialized packets for both protocols.
            byte[] classicHello = Wire.Greeting(classic);
            byte[] towerHello = Wire.Greeting(tower);
            byte[] towerCodeHello = Wire.Greeting(tower, "ABCD");
            Check.Eq(Wire.FrameHeaderBytes + Wire.HelloFixedBytes + classic.Revision.Length, classicHello.Length);
            Check.Eq(Wire.FrameHeaderBytes + Wire.TowerHelloFixedBytes + tower.Revision.Length, towerHello.Length);
            Check.Eq(towerHello.Length, towerCodeHello.Length);

            var sampleInput = new PlayerIntent(12345, 1, 7) {
                Forward = 0.5, Strafe = -0.25, YawDelta = 0.125, PitchDelta = -0.0625,
                GrabPressed = true, GrabHeld = true, TapMode = true, UseHeld = true,
                Brake = true, RecoverHeld = true, Cancel = true,
                LiftPressed = true, SlidePressed = true,
                Kit = KitKeys.Tool | KitKeys.Weapon | KitKeys.Shop1 | KitKeys.Shop2 | KitKeys.Shop3
            };
            byte[] classicControls = Wire.Controls(sampleInput, false, 0);
            byte[] towerControls = Wire.Controls(sampleInput, true, 42);
            Check.Eq(Wire.FrameHeaderBytes + Wire.ClassicInputBodyBytes, classicControls.Length);
            Check.Eq(Wire.FrameHeaderBytes + Wire.TowerInputBodyBytes, towerControls.Length);

            var roster = Roster.Parse(FixedCsv);
            var classicSim = new OfficeSimulation(roster.Create("M1", "K", 4), 1);
            var towerSim = OfficeSimulation.Open(Deck.ForTower(roster, 14).Draw(4), 1);

            byte[] classicHands = Wire.Ownership(classicSim.Current, false);
            byte[] towerHands = Wire.Ownership(towerSim.Current, true);
            Check.Eq(Wire.FrameHeaderBytes + Wire.HandsBodyBytes, classicHands.Length);
            Check.Eq(Wire.FrameHeaderBytes + Wire.HandsBodyBytes, towerHands.Length);

            byte[] classicView = ViewWire.Write(new RoomFrame(classicSim), new[] { 0, 1, 2, 3 });
            byte[] fullTowerView = ViewWire.Write(NetResilienceCase.BuildWorstCaseTowerFrame(4), new[] { 10, 20, 30, 40 });
            // Verify live tower opening still matches expected extended-header framing.
            byte[] towerOpenView = ViewWire.Write(new RoomFrame(towerSim), new[] { 0, -1, -1, -1 });
            Check.Eq(Wire.Extended, towerOpenView[0]);
            Check.Eq(true, towerOpenView.Length > Wire.MaxBody && towerOpenView.Length <= Wire.MaxView + Wire.ExtendedHeaderBytes);

            string metadata = string.Join("|", new object[] {
                "proto", Wire.ClassicProtocol, Wire.TowerProtocol,
                "tags", Wire.Hello, Wire.Room, Wire.Ready, Wire.Refused, Wire.Pulse, Wire.Input, Wire.Hands,
                Wire.View, Wire.Goodbye, Wire.Extended,
                Wire.TowerView, Wire.TowerInput, Wire.TowerRoom, Wire.TowerReady, Wire.TowerHands,
                "sizes", Wire.FrameHeaderBytes, Wire.ExtendedHeaderBytes, Wire.PulseBodyBytes, Wire.GoodbyeBodyBytes,
                Wire.RefusedBodyBytes, Wire.ReadyBodyBytes, Wire.RoomBodyBytes, Wire.HelloHeaderBytes,
                Wire.ContentHashBytes, Wire.PasscodeTokenBytes, Wire.MaxRevisionBytes,
                Wire.HelloFixedBytes, Wire.TowerHelloFixedBytes, Wire.MinHelloBodyBytes, Wire.MinTowerHelloBodyBytes,
                Wire.MaxClassicHelloBodyBytes, Wire.MaxTowerHelloBodyBytes,
                Wire.ClassicInputBodyBytes, Wire.TowerInputBodyBytes,
                Wire.HandsBodyBytes, Wire.MaxBody, Wire.MaxView,
                TowerWire.MaxFeedback, TowerWire.ChairEntryBytes, TowerWire.FeedbackEntryBytes,
                ShowdownWire.ShotEntryBytes, ShowdownWire.PropEntryBytes, ShowdownFrame.Limit, ShowdownFrame.MaxProps,
                "targets", string.Join(",", Wire.Targets),
                "enums", (int)Refusal.Passcode, (int)RoundEnd.HostLeft, (int)IncidentPhase.Done, (int)Effect.Done,
                (int)ToyKind.Sofa, (int)ToyCue.BounceStamp, (int)KitKeys.Shop3, (int)Weapon.Pan, (int)Workwear.Gloves,
                (int)Supply.Grapple, (int)ComboMod.MagnetCart, (int)BigEventKind.DeliveryStorm, (int)HighlightKind.ForkliftKo,
                (int)Strike.Audit, (int)Bulletin.ClingerPop, (int)Trait.Clinger,
                (int)Detour.Meeting, (int)Mishap.AlleyOop, (int)Role.Director, (int)RoundEvents.Story.Catch,
                (int)EmoteKind.Nice, (int)ShopOffer.CoffeeRush, (int)ChaosPropKind.DeliveryCrate, (int)BossKind.CeoMech,
                "lens", classicHello.Length, towerHello.Length, towerCodeHello.Length,
                classicControls.Length, towerControls.Length,
                classicHands.Length, towerHands.Length, classicView.Length, fullTowerView.Length
            });

            string actualSignature;
            using (var ms = new MemoryStream())
            using (var sha = SHA256.Create())
            {
                WriteChunk(ms, Encoding.UTF8.GetBytes(metadata));
                WriteChunk(ms, classicHello);
                WriteChunk(ms, towerHello);
                WriteChunk(ms, towerCodeHello);
                WriteChunk(ms, classicControls);
                WriteChunk(ms, towerControls);
                WriteChunk(ms, classicHands);
                WriteChunk(ms, towerHands);
                WriteChunk(ms, classicView);
                WriteChunk(ms, fullTowerView);
                actualSignature = BitConverter.ToString(sha.ComputeHash(ms.ToArray())).Replace("-", "");
            }

            Check.Eq(ExpectedSignature, actualSignature,
                "Wire layout changed while ClassicProtocol=" + Wire.ClassicProtocol +
                " / TowerProtocol=" + Wire.TowerProtocol +
                ". Bump Wire.Protocol() before changing wire fields/sizes, then update ProtocolGuardCase.");
            Console.WriteLine("OK protocol guard v{0}/v{1}: classicView={2}B fullTowerView={3}B sig={4}",
                Wire.ClassicProtocol, Wire.TowerProtocol, classicView.Length,
                fullTowerView.Length, actualSignature.Substring(0, 16));
        }

        private static void WriteChunk(MemoryStream ms, byte[] data)
        {
            byte[] len = BitConverter.GetBytes(data.Length);
            ms.Write(len, 0, len.Length);
            ms.Write(data, 0, data.Length);
        }
    }
}
