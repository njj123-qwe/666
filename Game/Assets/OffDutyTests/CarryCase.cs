using System;
using System.Collections;
using NUnit.Framework;
using OffDuty.Game;
using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OffDuty.Tests
{
    public sealed class CarryCase
    {
        private RoundDriver driver;
        private Floor16 floor;
        private OfficeSimulation Game => driver.Simulation;

        [UnitySetUp]
        public IEnumerator OpenFloor()
        {
            yield return SceneManager.LoadSceneAsync("Floor16", LoadSceneMode.Single);
            yield return null;
            floor = UnityEngine.Object.FindFirstObjectByType<Floor16>();
            driver = floor.GetComponent<RoundDriver>();
            Assert.IsNotNull(driver);
            Assert.IsNull(driver.Simulation, "nothing drawn before opening");
            Assert.IsFalse(floor.PassengerMarkers[0].gameObject.activeSelf);
            driver.Open(floor.Roster.Create("W1", "K", 3), 59);
        }

        [Test]
        public void SceneRevealsOnlyTheRosterAndKeepsTheLiftDeckAboveTheRoom()
        {
            for (int i = 0; i < floor.PassengerMarkers.Count; ++i)
                Assert.AreEqual(i < 6, floor.PassengerMarkers[i].gameObject.activeSelf);
            Assert.IsNotNull(floor.GetComponent<CarryController>());
            Assert.IsNotNull(floor.Cart.GetComponent<Dolly>());
            Assert.IsNotNull(floor.PassengerMarkers[0].GetComponent<PassengerView>());
            float deckTop = floor.Lift.TransformPoint(new Vector3(0, .020f, -1)).y;
            Assert.Greater(deckTop, 0);
            Assert.Less(deckTop, .003f);
            Assert.AreEqual(0, floor.transform.Find("Floor").GetComponent<Collider>().bounds.max.y, .0001f);
        }

        private PlayerIntent Input()
        {
            return new PlayerIntent(59, 0, Game.Current.Tick + 1)
                { GrabHeld = Game.Current.Holders.ContainsKey(0) };
        }

        private Snapshot Step(int count = 1, double forward = 0, double steer = 0, bool brake = false)
        {
            for (int i = 0; i < count; ++i)
            {
                var input = Input();
                input.Forward = forward;
                input.Strafe = steer;
                input.Brake = brake;
                driver.Tick(new[] { input });
            }
            return Game.Current;
        }

        private Snapshot Aim(double yaw, bool press = false)
        {
            var input = Input();
            double change = yaw - Game.Player(0).Yaw;
            input.YawDelta = Math.Atan2(Math.Sin(change), Math.Cos(change));
            if (press) input.GrabHeld = input.GrabPressed = true;
            return driver.Tick(new[] { input });
        }

        private Snapshot Grab(PlanPoint target)
        {
            var p = Game.Player(0).Position;
            return Aim(Math.Atan2(target.X - p.X, p.Y - target.Y), true);
        }

        private Snapshot Release()
        {
            var input = Input();
            input.GrabReleased = true;
            input.GrabHeld = false;
            return driver.Tick(new[] { input });
        }

        private void Walk(double x, double y)
        {
            for (int i = 0; i < 400; ++i)
            {
                var player = Game.Player(0);
                var delta = new PlanPoint(x, y) - player.Position;
                if (delta.Length < 1e-6) return;
                double length = Math.Max(delta.Length, Game.Current.Holders.ContainsKey(0) ? .052 : .09);
                Step(1, (delta.X * Math.Sin(player.Yaw) - delta.Y * Math.Cos(player.Yaw)) / length,
                    (delta.X * Math.Cos(player.Yaw) + delta.Y * Math.Sin(player.Yaw)) / length);
            }
            Assert.Fail("Unreachable " + x + ", " + y + " from " + Game.Player(0).Position);
        }

        private void SeatFirst()
        {
            Walk(12, 12);
            Assert.AreEqual("A", Grab(Game.Passenger(0).Position).Holders[0]);
            Aim(Math.PI / 2);
            Walk(12.4, 13.8);
            Step(35);
            CollectionAssert.Contains(Release().Seats, "A");
        }

        [Test]
        public void ShoulderReachStopsAtTwoPointOneMetres()
        {
            Walk(12.11, 12);
            Assert.IsFalse(Grab(new PlanPoint(10, 12)).Holders.ContainsKey(0));
            Walk(12.10, 12);
            Assert.AreEqual("A", Grab(new PlanPoint(10, 12)).Holders[0]);
            Assert.AreEqual(0.10f, floor.PlayerCamera.transform.position.x, .001f);
        }

        [Test]
        public void DeskBlocksANearbyShoulder()
        {
            Walk(12, 12);
            Assert.AreEqual("A", Grab(Game.Passenger(0).Position).Holders[0]);
            Walk(11.85, 10);
            Step(45);
            Release();
            Walk(11.85, 11.4);
            Walk(9.1, 11.4);
            var point = Game.Passenger(0).Position;
            Assert.Less(Game.Player(0).Position.DistanceTo(point), 2.1);
            Assert.IsFalse(OfficeLayout.Visible(Game.Player(0).Position, point));
            Assert.IsFalse(Grab(point).Holders.ContainsKey(0));
        }

        [Test]
        public void AFullCartStillAllowsHandDelivery()
        {
            SeatFirst();
            Walk(9.5, 13.8);
            Assert.AreEqual("N2", Grab(Game.Passenger(5).Position).Holders[0]);
            Aim(Math.PI / 2);
            Walk(12.4, 13.8);
            Step(35);
            CollectionAssert.AreEquivalent(new[] { "A", "N2" }, Release().Seats);
            Walk(12, 11.9);
            Walk(4, 11.9);
            Assert.AreEqual("N1", Grab(Game.Passenger(4).Position).Holders[0]);
            Aim(Math.PI / 2);
            Walk(12, 11.9);
            Walk(12.4, 13.8);
            Step(35);
            CollectionAssert.AreEquivalent(new[] { "A", "N2" }, Release().Seats);
        }

        [Test]
        public void TwoSeatedRidersKeepTheLiftArrowClearDuringDrivingAndRelease()
        {
            SeatFirst();
            Walk(9.5, 13.8);
            Assert.AreEqual("N2", Grab(Game.Passenger(5).Position).Holders[0]);
            Aim(Math.PI / 2);
            Walk(12.4, 13.8);
            Step(35);
            Release();
            Walk(13.8, 14.96);
            Assert.AreEqual("cart", Grab(Game.Cart.Handle).Holders[0]);
            Aim(0);
            Step(5);
            var eye = floor.PlayerCamera.transform.position;
            var ray = new Ray(eye, Floor16.ToWorld(12, 3.055f) + Vector3.up * 2.69f - eye);
            foreach (int i in new[] { 0, 5 })
            {
                var marker = floor.PassengerMarkers[i];
                Assert.IsTrue(marker.gameObject.activeSelf);
                foreach (var part in marker.GetComponentsInChildren<Renderer>())
                    if (part.enabled) Assert.IsFalse(part.bounds.IntersectRay(ray), part.name + " obscures the exit");
            }
            Step(10, forward: 1, steer: -1);
            Assert.Less(Game.Cart.Yaw, -.4);
            Assert.IsFalse(Release().Holders.ContainsKey(0));
            CollectionAssert.AreEquivalent(new[] { "A", "N2" }, Game.Current.Seats);
        }

        [Test]
        public void UnloadBlockedAtSpeedAndAwardedOnFifteenthParkedTick()
        {
            SeatFirst();
            Walk(13.8, 14.96);
            Assert.AreEqual("cart", Grab(Game.Cart.Handle).Holders[0]);
            Step(24, 1);
            Release();
            Assert.IsFalse(Grab(Game.Passenger(0).Position).Holders.ContainsKey(0));
            int slow = 0;
            for (int i = 0; i < 80 && slow < 14; ++i)
            {
                Step();
                slow = Math.Abs(Game.Cart.Speed) < .65 ? slow + 1 : 0;
            }
            Assert.AreEqual(14, slow);
            Assert.IsFalse(Game.Current.CanUnload);
            Assert.AreEqual("A", Grab(Game.Passenger(0).Position).Holders[0]);
        }

        [Test]
        public void ReachingTheLiftPreventsTheftAndHidesTheStampedActor()
        {
            SeatFirst();
            Walk(13.8, 14.96);
            Assert.AreEqual("cart", Grab(Game.Cart.Handle).Holders[0]);
            Step(5, 0, -1);
            for (int i = 0; i < 150 && Game.Cart.Position.X > 12.02; ++i) Step(1, 1);
            Step(5, 1, 1);
            for (int i = 0; i < 100 && Game.Cart.Position.Y > 3.6; ++i) Step(1, 1);
            Step(45, brake: true);
            Release();
            Assert.IsTrue(Game.Current.CanUnload);
            Assert.Greater(Game.Current.Progress["A"], 0);
            Assert.IsFalse(Grab(Game.Passenger(0).Position).Holders.ContainsKey(0));
            Step(60);
            Assert.AreEqual(100, Game.Current.Points);
            Assert.IsFalse(floor.PassengerMarkers[0].gameObject.activeSelf);
            Assert.AreEqual(Floor16.ToWorld(Game.Cart.Position), floor.Cart.position);
        }
    }
}
