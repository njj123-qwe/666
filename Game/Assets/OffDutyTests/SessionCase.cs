using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using NUnit.Framework;
using OffDuty.Game;
using OffDuty.Net;
using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OffDuty.Tests
{
    public sealed class SessionCase
    {
        private static string RosterCsv(string path = "Rules/Content/shifts.csv")
        {
            var bytes = File.ReadAllBytes(Path.Combine(Application.dataPath, "../../" + path));
            return new UTF8Encoding(false, true).GetString(bytes);
        }

        [Test]
        public void VersionAndDataMustMatchEvenWhileThereAreEmptySlots()
        {
            string source = RosterCsv();
            var host = new Session(source, "0.2-test1");
            var old = new Session(source);
            var changed = new Session(RosterCsv("qa/fixtures/shifts-alt.csv"), "0.2-test1");
            Assert.IsFalse(host.Join(old.Revision, old.ContentHash));
            Assert.IsFalse(host.Join(changed.Revision, changed.ContentHash));
            Assert.AreEqual(1, host.Count);
            Assert.IsTrue(host.Join(host.Revision, host.ContentHash));
            host.Open(1);
            Assert.IsFalse(host.Join(host.Revision, host.ContentHash));
        }

        [Test]
        public void RollbackRestoresTheOriginalRoomAndRejectsADifferentDeck()
        {
            string release = RosterCsv(), trial = RosterCsv("qa/fixtures/shifts-alt.csv");
            var original = new Session(release);
            var candidate = new Session(trial, "0.2-test1");
            var restored = new Session(RosterCsv());
            Assert.IsFalse(restored.Join(candidate.Revision, candidate.ContentHash));
            Assert.IsTrue(restored.Join(original.Revision, original.ContentHash));
            Assert.AreEqual(2, restored.Count);
            var local = new LocalSession(new Deck(Roster.Parse(trial, "0.2-test1"), 8));
            Assert.Throws<FormatException>(() => {
                using (LanRoom.Host(new Session(release, "0.2-test1"), local, IPAddress.Loopback, 0)) { }
            });
            Assert.IsNull(local.Shift);
            using (var room = LanRoom.Host(candidate, local, IPAddress.Loopback, 0))
            {
                Assert.IsTrue(room.Open());
                Assert.AreEqual("W3", local.Shift.Key);
                Assert.AreEqual("E", room.Frame.Riders[1].Id);
            }
        }

        [Test]
        public void AByteOrderMarkCannotBeRemovedBeforeRosterValidation()
        {
            string release = RosterCsv();
            var damaged = new TextAsset("\ufeff" + release);
            var clean = new TextAsset(release);
            try
            {
                Assert.IsTrue(ShiftSource.Load(damaged).Practice);
                Assert.Throws<FormatException>(() => new Session("\ufeff" + release));
                Assert.IsFalse(ShiftSource.Load(clean).Practice);
            }
            finally
            {
                UnityEngine.Object.Destroy(damaged);
                UnityEngine.Object.Destroy(clean);
            }
        }

        private static IEnumerator Wait(Action pump, Func<bool> done)
        {
            var timer = Stopwatch.StartNew();
            while (!done())
            {
                Assert.Less(timer.ElapsedMilliseconds, 2500, "Loopback packet did not arrive.");
                pump();
                if (!done()) yield return null;
            }
        }

        private static PlayerIntent Press(OfficeSimulation sim, int slot, PlanPoint point)
        {
            var p = sim.Player(slot);
            return new PlayerIntent(101, slot, sim.Current.Tick + 1) {
                GrabPressed = true, GrabHeld = true,
                YawDelta = Math.Atan2(point.X - p.Position.X, p.Position.Y - point.Y) - p.Yaw
            };
        }

        [UnityTest]
        public IEnumerator DriverHostsAndClosesTheActualOffice()
        {
            yield return SceneManager.LoadSceneAsync("Floor16", LoadSceneMode.Single);
            var driver = UnityEngine.Object.FindFirstObjectByType<RoundDriver>();
            var camera = driver.GetComponent<Floor16>().PlayerCamera;
            bool background = Application.runInBackground;
            Assert.IsTrue(driver.Host(IPAddress.Loopback, 0));
            using (var guest = LanRoom.Join(new Session(RosterCsv()), IPAddress.Loopback, driver.Room.Port))
            {
                yield return Wait(() => guest.Pump(), () => guest.Joined);
                Assert.AreEqual(0, camera.cullingMask);
                Assert.IsNull(driver.Simulation);
                Assert.IsFalse(driver.StartRoom());
                guest.ToggleReady();
                yield return Wait(() => guest.Pump(), () => driver.Room.ReadyToOpen);
                Assert.IsTrue(driver.StartRoom());
                yield return Wait(() => guest.Pump(), () => guest.Frame != null);
                Assert.AreEqual(5, guest.Frame.State.Total);
                Assert.AreEqual(driver.Simulation.Current.RoundId, guest.Frame.State.RoundId);
                Assert.AreNotEqual(0, camera.cullingMask);
                if (!driver.Paused) Assert.IsTrue(driver.Pause());
                int before = guest.Frame.State.Tick;
                yield return Wait(() => guest.Pump(), () => guest.Frame.State.Tick > before + 2);
                Assert.IsTrue(driver.ReturnToLobby());
                Assert.AreEqual(0, camera.cullingMask);
                Assert.AreEqual(background, Application.runInBackground);
                yield return Wait(() => guest.Pump(), () => guest.Closed);
            }
        }

        [UnityTest]
        public IEnumerator DriverShowsTheSecondCameraWithoutRunningAnotherSimulation()
        {
            yield return SceneManager.LoadSceneAsync("Floor16", LoadSceneMode.Single);
            var driver = UnityEngine.Object.FindFirstObjectByType<RoundDriver>();
            var camera = driver.GetComponent<Floor16>().PlayerCamera;
            var local = new LocalSession(new Deck(driver.GetComponent<Floor16>().Roster, 17));
            using (var host = LanRoom.Host(new Session(RosterCsv()), local, IPAddress.Loopback, 0))
            {
                Assert.IsTrue(driver.Join(IPAddress.Loopback, host.Port));
                yield return Wait(() => host.Pump(), () => driver.Room.Joined);
                Assert.AreEqual(0, camera.cullingMask);
                driver.Room.ToggleReady();
                yield return Wait(() => host.Pump(), () => host.ReadyToOpen);
                Assert.IsTrue(host.Open());
                yield return Wait(() => host.Pump(), () => driver.Stage == SessionStage.Playing);
                Assert.AreEqual(1, driver.Room.Slot);
                Assert.IsNull(driver.Simulation);
                var p = Floor16.ToWorld(host.Frame.People[1].Position) + Vector3.up * 1.55f;
                Assert.Less(Vector3.Distance(camera.transform.position, p), .001);
                Assert.AreNotEqual(0, camera.cullingMask);
            }
            yield return Wait(() => { }, () => driver.Room == null);
            Assert.AreEqual(SessionStage.Door, driver.Stage);
            Assert.AreEqual(0, camera.cullingMask);
        }

        [UnityTest]
        public IEnumerator PassengerHasExactlyOneOwnerAtBothEnds()
        {
            yield return Contend(false);
        }

        [UnityTest]
        public IEnumerator HandleHasExactlyOneOwnerAtBothEnds()
        {
            yield return Contend(true);
        }

        private static IEnumerator Contend(bool cart)
        {
            string source = RosterCsv();
            using (var host = LanHost.Listen(new Session(source), IPAddress.Loopback, 0))
            using (var guest = LanClient.Connect(new Session(source), IPAddress.Loopback, host.Port))
            {
                Action pump = () => { guest.Pump(); host.Pump(); guest.Pump(); };
                yield return Wait(pump, () => guest.Joined);
                Assert.IsNull(guest.Latest);
                Assert.IsNull(guest.Frame, "No actors before open");
                Assert.IsNull(host.Bridge);
                Assert.IsFalse(host.Open(101));
                Assert.IsTrue(guest.SetReady(true));
                yield return Wait(pump, () => host.ReadyToOpen);
                Assert.IsTrue(host.Open(101));
                yield return Wait(pump, () => guest.Latest != null);
                var sim = host.Bridge.Simulation;
                Assert.AreEqual(7250, guest.Frame.State.Remaining);
                Assert.AreEqual(5, guest.Frame.Riders.Length);
                Assert.AreEqual(sim.Player(1).Position, guest.Frame.People[1].Position);
                Assert.AreEqual("", guest.Frame.State.Incident.Hazard);
                for (int i = 1; i <= (cart ? 12 : 20); ++i)
                {
                    var a = new PlayerIntent(101, 0, i);
                    var b = new PlayerIntent(101, guest.Slot, i);
                    if (cart) a.Strafe = b.Strafe = 1;
                    else a.Forward = b.Forward = 1;
                    Assert.IsTrue(guest.Send(b));
                    yield return Wait(pump, () => host.Bridge.Pending(1) > 0);
                    host.Tick(a);
                }
                var target = cart ? sim.Cart.Handle : sim.Passenger(0).Position;
                Assert.Less(sim.Player(0).Position.DistanceTo(target), 2.1);
                Assert.Less(sim.Player(1).Position.DistanceTo(target), 2.1);
                var press = Press(sim, guest.Slot, target);
                Assert.IsTrue(guest.Send(press));
                yield return Wait(pump, () => host.Bridge.Pending(1) > 0);
                Assert.IsFalse(host.Bridge.Submit(1, press.Sequence, press));
                Assert.IsFalse(host.Bridge.Submit(1, 200, new PlayerIntent(100, 1, 200)));
                var state = host.Tick(Press(sim, 0, target));
                yield return Wait(pump, () => guest.Latest.Tick == state.Tick);
                Assert.AreEqual(1, state.Holders.Count);
                Assert.AreEqual(1, guest.Latest.Holders.Count);
                Assert.AreEqual(cart ? "cart" : "A", state.Holders[0]);
                Assert.AreEqual(state.Holders[0], guest.Latest.Holders[0]);
                Assert.AreEqual(state.Tick, guest.Frame.State.Tick, "No waiting for the next motion update on a grab");
                Assert.AreEqual(state.Holders[0], guest.Frame.State.Holders[0]);
                Assert.AreEqual(sim.Player(1).Position, guest.Frame.People[1].Position);
            }
        }
    }
}
