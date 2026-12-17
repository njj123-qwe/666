using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net;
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
    public sealed class DisconnectCase
    {
        private static string Csv
        {
            get { return File.ReadAllText(Path.Combine(Application.dataPath, "../../Rules/Content/shifts.csv")); }
        }

        private static PlayerIntent Grip(OfficeSimulation sim, int slot)
        {
            var p = sim.Player(slot);
            var d = sim.Passenger(0).Position - p.Position;
            return new PlayerIntent(61, slot, sim.Current.Tick + 1) {
                GrabPressed = true, GrabHeld = true, YawDelta = Math.Atan2(d.X, -d.Y) - p.Yaw
            };
        }

        [Test]
        public void LostHandIsAvailableOnceAndTheOriginalSixStillCount()
        {
            var sim = new OfficeSimulation(Roster.Parse(Csv).Create("W1", "K", 4), 61);
            for (int i = 1; i <= 20; ++i)
                sim.Tick(new[] {
                    new PlayerIntent(61, 0, i) { Forward = 1 },
                    new PlayerIntent(61, 1, i) { Forward = 1 }
                });
            var before = sim.Tick(new[] { Grip(sim, 1) });
            Assert.AreEqual("A", before.Holders[1]);
            var state = sim.Tick(new[] { Grip(sim, 0) }, new[] { 1, 1 });
            Assert.AreEqual(750, state.ExtraTicks);
            Assert.AreEqual(6, state.Need);
            Assert.AreEqual(7, state.Total);
            Assert.AreEqual("A", state.Holders[0]);
            Assert.AreEqual(1, state.Holders.Count);
            var next = sim.Tick(null, new[] { 1 });
            Assert.AreEqual(0, next.ExtraTicks - state.ExtraTicks);
            Assert.AreEqual(before.Remaining + 748, next.Remaining);
            Assert.AreEqual(6, next.Need);
        }

        [Test]
        public void EveryoneStampsOnTheLastStepBeforeTimeout()
        {
            var shift = Roster.Parse(Csv).Create("W1", "K", 4);
            var round = new Round(shift, 95);
            for (int i = 1; i <= 5250; ++i)
            {
                var frame = new Frame(95, i);
                if (i > 5200)
                    foreach (var id in shift.Ids)
                        frame.Passengers.Add(new PassengerSample(id, 12, 2, 0));
                round.Step(frame);
                if (i == 5249) Assert.AreEqual(0, round.Current.Delivered.Count);
            }
            Assert.AreEqual(0, round.Current.Remaining);
            Assert.AreEqual(7, round.Current.Delivered.Count);
            Assert.AreEqual(800, round.Current.Points);
            Assert.AreEqual(RoundEnd.AllHome, round.Current.Reason);
        }

        private static IEnumerator Until(Action pump, Func<bool> test)
        {
            var timer = Stopwatch.StartNew();
            while (!test())
            {
                Assert.Less(timer.ElapsedMilliseconds, 2500);
                pump();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator DriverAndSurvivingGuestAgreeAboutTimeAddedInTheMenu()
        {
            yield return SceneManager.LoadSceneAsync("Floor16", LoadSceneMode.Single);
            var driver = UnityEngine.Object.FindFirstObjectByType<RoundDriver>();
            Assert.IsTrue(driver.Host(IPAddress.Loopback, 0));
            using (var left = LanRoom.Join(new Session(Csv), IPAddress.Loopback, driver.Room.Port))
            using (var other = LanRoom.Join(new Session(Csv), IPAddress.Loopback, driver.Room.Port))
            {
                Action pump = () => { left.Pump(); other.Pump(); };
                yield return Until(pump, () => left.Joined && other.Joined);
                left.ToggleReady();
                other.ToggleReady();
                yield return Until(pump, () => driver.Room.ReadyToOpen);
                Assert.IsTrue(driver.StartRoom());
                yield return Until(pump, () => left.Frame != null && other.Frame != null);
                if (!driver.Paused) Assert.IsTrue(driver.Pause());
                left.Dispose();
                yield return Until(pump, () => other.Frame.State.ExtraTicks > 0);
                Assert.AreEqual(1250, other.Frame.State.ExtraTicks);
                Assert.AreEqual(5, driver.Simulation.Current.Need);
                Assert.AreEqual(other.DepartureNotice, driver.Hud.DepartureNotice);
                StringAssert.Contains("25", driver.Hud.DepartureNotice);
                Assert.IsTrue(driver.Resume());
                Assert.IsTrue(driver.ReturnToLobby());
                Assert.AreEqual("", driver.Hud.DepartureNotice);
            }
        }

        [UnityTest]
        public IEnumerator LosingTheHostStopsTheGuestEvenInTheMenu()
        {
            yield return SceneManager.LoadSceneAsync("Floor16", LoadSceneMode.Single);
            var driver = UnityEngine.Object.FindFirstObjectByType<RoundDriver>();
            var local = new LocalSession(new Deck(Roster.Parse(Csv), 24));
            using (var host = LanRoom.Host(new Session(Csv), local, IPAddress.Loopback, 0))
            {
                Assert.IsTrue(driver.Join(IPAddress.Loopback, host.Port));
                yield return Until(() => host.Pump(), () => driver.Room.Joined);
                driver.Room.ToggleReady();
                yield return Until(() => host.Pump(), () => host.ReadyToOpen);
                Assert.IsTrue(host.Open());
                yield return Until(() => host.Pump(), () => driver.Stage == SessionStage.Playing);
                if (!driver.Paused) Assert.IsTrue(driver.Pause());
                var stopped = local.Simulation;
                var remote = driver.Room;
                host.Dispose();
                yield return Until(() => { }, () => driver.Room == null);
                Assert.AreEqual(RoundEnd.HostLeft, stopped.Current.Reason);
                Assert.IsFalse(stopped.Current.Recordable);
                Assert.AreEqual(SessionStage.Door, driver.Stage);
                Assert.IsNull(driver.Result.Summary);
                Assert.IsFalse(driver.GetComponent<CarryController>().Active);
                Assert.AreEqual(0, driver.GetComponent<Floor16>().PlayerCamera.cullingMask);
                StringAssert.Contains("关闭", remote.Error, "A deliberate close differs from lost network access");
            }
        }
    }
}
