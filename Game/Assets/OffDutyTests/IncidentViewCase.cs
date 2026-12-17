using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using OffDuty.Game;
using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OffDuty.Tests
{
    public sealed class IncidentViewCase
    {
        private Floor16 floor;
        private RoundDriver driver;
        private OfficeSimulation Game => driver.Simulation;
        private IncidentView View => driver.Incidents;

        [UnitySetUp]
        public IEnumerator OpenFloor()
        {
            yield return SceneManager.LoadSceneAsync("Floor16", LoadSceneMode.Single);
            yield return null;
            floor = UnityEngine.Object.FindFirstObjectByType<Floor16>();
            driver = floor.GetComponent<RoundDriver>();
        }

        private Snapshot Step(int count = 1, double forward = 0, double right = 0,
            bool use = false, double? aim = null, bool? grab = null, bool brake = false)
        {
            for (int i = 0; i < count; ++i)
            {
                var change = (aim ?? Game.Player(0).Yaw) - Game.Player(0).Yaw;
                var input = new PlayerIntent(42, 0, Game.Current.Tick + 1) {
                    Forward = forward, Strafe = right, Brake = brake, UseHeld = use,
                    YawDelta = Math.Atan2(Math.Sin(change), Math.Cos(change)),
                    GrabPressed = grab == true, GrabReleased = grab == false,
                    GrabHeld = grab ?? Game.Current.Holders.ContainsKey(0)
                };
                driver.Tick(new[] { input });
            }
            return Game.Current;
        }

        private void Walk(double x, double y)
        {
            for (int i = 0; i < 300; ++i)
            {
                var player = Game.Player(0);
                var delta = new PlanPoint(x, y) - player.Position;
                if (delta.Length < 1e-6) return;
                var step = Math.Max(delta.Length, Game.Current.Holders.ContainsKey(0) ? .052 : .09);
                Step(1, (delta.X * Math.Sin(player.Yaw) - delta.Y * Math.Cos(player.Yaw)) / step,
                        (delta.X * Math.Cos(player.Yaw) + delta.Y * Math.Sin(player.Yaw)) / step);
            }
            Assert.Fail("Unreachable " + x + ", " + y);
        }

        private void SeatFirst(string shift, string gear, bool extra = false)
        {
            driver.Open(floor.Roster.Create(shift, gear, 3), 42);
            Assert.IsFalse(View.Phone.gameObject.activeSelf || View.Wax.gameObject.activeSelf ||
                View.Lane.gameObject.activeSelf, "no event warning before a carry");
            Walk(extra ? 9.5 : 12, extra ? 13.8 : 12);
            Step(aim: -Math.PI / 2, grab: true);
            Step(aim: Math.PI / 2);
            Walk(12.4, 13.8);
            Step(35);
            CollectionAssert.Contains(Step(grab: false).Seats, extra ? "N2" : "A");
        }

        [Test]
        public void DoorIsQuietAndOpeningBindsAllSevenRealClips()
        {
            Assert.IsNull(Game);
            Assert.IsFalse(driver.Sounds.Source.isPlaying);
            foreach (var cue in new[] { Cue.OffDuty, Cue.Load, Cue.Skid, Cue.Recall, Cue.Delivered, Cue.Wax, Cue.Train })
            {
                var clip = driver.Sounds.Clip(cue);
                Assert.AreEqual("SFX_" + cue, clip.name);
                Assert.Greater(clip.samples, 0);
            }
            driver.Sounds.Configure(1, true);
            SeatFirst("M1", "K", true);
            Assert.IsFalse(driver.Sounds.Source.isPlaying);
            Assert.IsTrue(View.Phone.gameObject.activeSelf);
        }

        [Test]
        public void PhoneTracksTheCallingExtraAndLastTickMuteKeepsTheSeat()
        {
            SeatFirst("M1", "K", true);
            Step(199 - Game.Current.Incident.Elapsed);
            var phone = View.Phone.position;
            var owner = Floor16.ToWorld(Game.Passenger(5).Position);
            Assert.AreEqual(owner.x, phone.x, .001f);
            Assert.AreEqual(owner.z, phone.z, .001f);
            Assert.AreEqual("N2", Game.Player(0).Focus.UseTarget);
            var eye = floor.PassengerMarkers[5].Find("Spine/Closed eye");
            Assert.Greater(eye.localScale.y, .03f, "actual caller woke up");
            Assert.AreEqual(1, Game.Current.Incident.WarningRemaining);
            Assert.AreEqual(Effect.Cancelled, Step(use: true).Incident.Effect);
            Assert.IsFalse(View.Phone.gameObject.activeSelf);
            Assert.Less(eye.localScale.y, .02f, "call ended");
            CollectionAssert.Contains(Game.Current.Seats, "N2");
        }

        [Test]
        public void WaxWarnsBeforeItChangesBrakingAndDisappearsAfterEightSeconds()
        {
            SeatFirst("W1", "K");
            Assert.IsTrue(View.Signs.Brake.gameObject.activeSelf);
            Assert.IsFalse(View.Signs.Pad.gameObject.activeSelf);
            Assert.IsTrue(View.Wax.gameObject.activeSelf);
            Assert.IsFalse(Game.Effects.Waxed(new PlanPoint(16, 8)));
            Step(200 - Game.Current.Incident.Elapsed);
            Assert.IsTrue(Game.Effects.Waxed(new PlanPoint(12.8, 7)));
            Assert.IsTrue(Game.Effects.Waxed(new PlanPoint(19.6, 9)));
            Assert.IsFalse(Game.Effects.Waxed(new PlanPoint(19.601, 8)));
            Assert.IsFalse(Game.Effects.Waxed(new PlanPoint(13, 6.999)));
            Step(400);
            Assert.IsFalse(View.Wax.gameObject.activeSelf);
            Assert.IsFalse(Game.Effects.Waxed(new PlanPoint(16, 8)));
        }

        [Test]
        public void ChairLeaderMovesWithoutBlockingTheAisleAndEStopsTheLine()
        {
            SeatFirst("T2", "P");
            Assert.IsTrue(View.Signs.Pad.gameObject.activeSelf);
            Assert.IsFalse(View.Signs.Brake.gameObject.activeSelf);
            Assert.IsTrue(View.Lane.gameObject.activeSelf);
            var arms = floor.PassengerMarkers[3].GetComponentsInChildren<Transform>()
                .Where(t => t.name == "Shoulder").ToArray();
            Assert.IsTrue(arms.Any(a => a.up.y < 0), "blue tie waves at the chair queue");
            Walk(12, 13.8);
            Walk(12, 8);
            Step(300 - Game.Current.Incident.Elapsed);
            Assert.AreEqual(0f, TrainPath.Sample(100, 0).x, .001f);
            Assert.IsTrue(arms.All(a => a.up.y > 0));
            for (int i = 0; i < 3; ++i)
            {
                var chair = View.Chair(i);
                Assert.AreEqual(-4 * i, chair.position.x, .001f);
                Assert.IsFalse(chair.GetComponentsInChildren<Collider>().Any(c => c.enabled && !c.isTrigger));
                Assert.IsNull(chair.GetComponent<Rigidbody>());
            }
            Assert.AreEqual(RoundInput.Train, Game.Player(0).Focus.UseTarget);
            Assert.AreEqual(Effect.Cancelled, Step(use: true).Incident.Effect);
            Assert.IsFalse(View.Lane.gameObject.activeSelf);
            for (int i = 0; i < 3; ++i) Assert.IsFalse(View.Chair(i).gameObject.activeSelf);
        }

        [Test]
        public void RepeatedContactAndRepeatedPresentationDoNotStackTurns()
        {
            SeatFirst("T2", "P");
            Walk(13.8, 14.96);
            Step(aim: 0, grab: true);
            Assert.AreEqual("cart", Game.Current.Holders[0]);
            Step(2);
            Step(10, right: -1);
            for (int i = 0; i < 100 && Game.Cart.Position.X > 12.28; ++i) Step(1, 1);
            Step(10, 1, 1);
            for (int i = 0; i < 100 && Game.Cart.Position.Y > 9.54; ++i) Step(1, 1);
            Step(32, brake: true);
            int turns = 0;
            while (Game.Current.Incident.Elapsed < 501)
            {
                double yaw = Game.Cart.Yaw;
                var state = Step(brake: true);
                View.Apply(state);
                if (Math.Abs(Game.Cart.Yaw - yaw) > .0001) ++turns;
            }
            Assert.AreEqual(1, turns);
            Assert.AreEqual(12, Game.Cart.Yaw * Mathf.Rad2Deg, .001);
            Assert.AreEqual("cart", Game.Current.Holders[0]);
        }
    }
}
