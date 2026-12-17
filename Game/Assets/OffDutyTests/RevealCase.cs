using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using OffDuty.Game;
using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OffDuty.Tests
{
    public sealed class RevealCase
    {
        private Floor16 floor;
        private RoundDriver driver;

        [UnitySetUp]
        public IEnumerator OutsideTheDoor()
        {
            yield return SceneManager.LoadSceneAsync("Floor16", LoadSceneMode.Single);
            yield return null;
            floor = UnityEngine.Object.FindFirstObjectByType<Floor16>();
            driver = floor.GetComponent<RoundDriver>();
        }

        private void AssertAnonymousDoor()
        {
            Assert.AreEqual(SessionStage.Door, driver.Stage);
            Assert.IsNull(driver.Simulation);
            Assert.IsNull(driver.Result.Summary);
            var camera = floor.PlayerCamera;
            var view = GeometryUtility.CalculateFrustumPlanes(camera);
            int visibleSecrets = floor.PassengerMarkers.Sum(m => m.GetComponentsInChildren<Renderer>()
                .Count(r => r.enabled && (camera.cullingMask & (1 << r.gameObject.layer)) != 0 &&
                    GeometryUtility.TestPlanesAABB(view, r.bounds)));
            var fx = driver.Incidents;
            visibleSecrets += new[] { fx.Phone, fx.Lane, fx.Wax, fx.Signs.Pad, fx.Signs.Brake }
                .Count(t => t.gameObject.activeInHierarchy);
            visibleSecrets += camera.GetComponents<AudioSource>().Count(s => s != driver.Lobby.Ambience &&
                !s.mute && s.volume > 0 && s.isPlaying);
            Assert.IsTrue(driver.Lobby.Ambience.loop);
            Assert.IsNotNull(driver.Lobby.Ambience.clip);
            visibleSecrets += new[] { driver.Hud.Prompt, driver.Hud.Caption, driver.Hud.Gear, driver.Hud.Warning }
                .Count(text => !string.IsNullOrEmpty(text));
            Assert.AreEqual(0, visibleSecrets);
            Assert.AreEqual(0, camera.cullingMask);
            Assert.IsTrue(floor.PassengerMarkers.All(m => !m.gameObject.activeSelf));
            Assert.IsFalse(floor.GetComponent<CarryController>().Active);
        }

        [Test]
        public void MissingOrMalformedAssetOpensOnlyTheUnscoredPracticeShift()
        {
            var broken = new TextAsset("M1,broken");
            try
            {
                foreach (var asset in new[] { null, broken })
                {
                    var room = new LocalSession(new Deck(ShiftSource.Load(asset), 25));
                    Assert.IsNull(room.Open(2));
                    var fallback = room.Open();
                    Assert.IsTrue(fallback.Practice);
                    Assert.IsFalse(fallback.Recordable);
                    Assert.AreEqual("ABCD", string.Concat(fallback.Ids));
                }
            }
            finally { UnityEngine.Object.Destroy(broken); }
        }

        [Test]
        public void DoubleOpenDrawsOnceAndRematchComesBackToTheSameQuietDoor()
        {
            AssertAnonymousDoor();
            var first = driver.Lobby.Open(1);
            var sim = driver.Simulation;
            Assert.AreSame(first, driver.Lobby.Open(1));
            Assert.AreSame(sim, driver.Simulation);
            Assert.AreEqual(4, floor.PassengerMarkers.Count(t => t.gameObject.activeSelf));
            Assert.IsFalse(driver.Lobby.Ambience.isPlaying);
            Assert.IsNotEmpty(driver.Hud.Prompt);
            Assert.IsEmpty(driver.Hud.Gear);
            for (int i = 0; i < 9000; ++i) driver.Tick(null);
            Assert.AreEqual(SessionStage.Results, driver.Stage);
            Assert.AreEqual("本班 4 人", driver.Result.Summary.Story);
            Assert.IsFalse(driver.Result.Summary.Recordable);
            Assert.IsTrue(driver.Result.Rematch());
            AssertAnonymousDoor();
            var next = driver.Lobby.Open(1);
            Assert.AreNotEqual(first.Hazard, next.Hazard);
            Assert.AreNotEqual(sim.Current.RoundId, driver.Simulation.Current.RoundId);
            Assert.AreEqual(0, driver.Simulation.Current.Tick);
            Assert.AreEqual(0, driver.Simulation.Current.Holders.Count);
            Assert.AreEqual(0, driver.Simulation.Current.Points);
        }

        [TestCase(75, 1280, 720)]
        [TestCase(85, 1920, 1080)]
        [TestCase(105, 2560, 1080)]
        public void CameraShowsTheFirstFaceAndLiftAtTheChosenHorizontalFov(int degrees, int w, int h)
        {
            var camera = floor.PlayerCamera;
            camera.aspect = w / (float)h;
            driver.Settings.HorizontalFov = degrees;
            driver.ApplySettings();
            driver.Lobby.Open(1);
            Assert.AreEqual(degrees, Camera.VerticalToHorizontalFieldOfView(camera.fieldOfView, camera.aspect), .001);
            foreach (var target in new[] { Floor16.ToWorld(10,12) + Vector3.up * 1.4f,
                Floor16.ToWorld(12,3) + Vector3.up * 2.45f })
            {
                var point = camera.WorldToViewportPoint(target);
                Assert.Greater(point.z, 0);
                Assert.That(point.x, Is.InRange(.05f, .95f));
                Assert.That(point.y, Is.InRange(.05f, .95f));
            }
        }

        [Test]
        public void PauseStopsMotionAndReenablesRealControlsWithTheNewSettings()
        {
            driver.Lobby.Open(1);
            var sim = driver.Simulation;
            for (int i = 0; i < 11; ++i)
                driver.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, i + 1) { Forward = 1 } });
            StringAssert.Contains("小方", driver.Hud.Prompt);
            var before = sim.Current;
            Assert.IsTrue(driver.Pause());
            Assert.IsFalse(floor.GetComponent<CarryController>().Active);
            driver.Settings.TapMode = true;
            driver.Settings.Muted = true;
            driver.Settings.Subtitles = false;
            driver.Settings.Volume = 30;
            driver.ApplySettings();
            Assert.IsTrue(driver.Sounds.Source.mute);
            Assert.AreEqual(.3f, driver.Sounds.Source.volume, .001f);
            Assert.IsFalse(driver.Incidents.Subtitles);
            Assert.AreSame(before, driver.Tick(null));
            Assert.IsTrue(driver.Resume());
            var controls = floor.GetComponent<CarryController>();
            Assert.IsTrue(controls.Active);
            var input = controls.Read(0);
            Assert.Greater(input.Sequence, 11);
            Assert.IsTrue(input.TapMode);
            Assert.IsFalse(input.GrabPressed || input.UseHeld || input.RecoverHeld);
            Assert.AreEqual(12, driver.Tick(new[] { input }).Tick);
            driver.ReturnToLobby();
            AssertAnonymousDoor();
        }

        [Test]
        public void InterruptingAHoldClearsItsEdgesAndDropsItOnceAfterResume()
        {
            driver.Lobby.Open(1);
            var sim = driver.Simulation;
            long id = sim.Current.RoundId;
            for (int i = 1; i <= 11; ++i) driver.Tick(new[] { new PlayerIntent(id, 0, i) { Forward = 1 } });
            driver.Tick(new[] { new PlayerIntent(id, 0, 12) { GrabPressed = true, GrabHeld = true } });
            Assert.AreEqual("A", sim.Current.Holders[0]);
            driver.enabled = false;
            Assert.IsTrue(driver.Paused);
            driver.enabled = true;
            driver.Settings.TapMode = true;
            driver.ApplySettings();
            Assert.IsTrue(driver.Resume());
            var controls = floor.GetComponent<CarryController>();
            var release = controls.Read(0);
            Assert.IsTrue(release.GrabReleased);
            Assert.IsFalse(release.GrabPressed);
            Assert.AreEqual(0, driver.Tick(new[] { release }).Holders.Count);
            var next = controls.Read(0);
            Assert.IsTrue(next.TapMode);
            Assert.IsFalse(next.GrabReleased || next.GrabPressed || next.UseHeld || next.RecoverHeld);
        }

        [UnityTest]
        public IEnumerator BrakingOnTimeoutKeepsTheScoreUntilNextFrameConfirm()
        {
            yield return TimeoutWithKey(Key.Space);
        }

        [UnityTest]
        public IEnumerator EscapeOnTimeoutKeepsTheScoreUntilNextFrameConfirm()
        {
            yield return TimeoutWithKey(Key.Escape);
        }

        private IEnumerator TimeoutWithKey(Key key)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            float previousDelta = Time.captureDeltaTime;
            try
            {
                driver.Lobby.Open(1);
                for (int ticks = driver.Simulation.Current.Remaining; ticks > 1; --ticks) driver.Tick(null);
                Assert.AreEqual(1, driver.Simulation.Current.Remaining);
                // Guarantee that FixedUpdate finishes the shift before the next menu Update.
                Time.captureDeltaTime = 2 * Time.fixedDeltaTime;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                Assert.IsTrue(keyboard[key].wasPressedThisFrame);
                Assert.AreEqual(SessionStage.Results, driver.Stage);
                Assert.AreEqual(RoundEnd.Timeout, driver.Simulation.Current.Reason);
                Assert.IsNotEmpty(driver.Result.Summary.Story);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                AssertAnonymousDoor();
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
                driver.ReturnToLobby();
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator NavigateWithKeyboardThenClickTheDoorWithoutGrabbing()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                foreach (var key in new[] { Key.DownArrow, Key.DownArrow, Key.Enter, Key.RightArrow, Key.Escape })
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                }
                Assert.AreEqual(90, driver.Settings.HorizontalFov);
                AssertAnonymousDoor();
                float unit = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
                var button = new Vector2(Screen.width * .5f - 294 * unit, Screen.height * .5f - 31 * unit);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = button }.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = button });
                yield return null;
                Assert.AreEqual(SessionStage.Playing, driver.Stage);
                Assert.IsFalse(floor.GetComponent<CarryController>().Read(0).GrabPressed);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                Assert.IsTrue(driver.Paused);
                var snapshot = driver.Simulation.Current;
                yield return null;
                Assert.AreSame(snapshot, driver.Simulation.Current);
            }
            finally
            {
                driver.ReturnToLobby();
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [Test]
        public void EachRosterReusesTheBodyRigWithoutCarryingOverOldProps()
        {
            driver.Open(floor.Roster.Create("M1", "K", 1), 81);
            Assert.IsTrue(floor.Gloves.All(t => t.Find("Thumb") != null));
            foreach (var part in new[] { "PR_Laptop", "Glasses", "Orange tie" })
                Assert.IsTrue(HasPart(0, part), part);
            Assert.IsTrue(HasPart(1, "Blue tie"));
            Assert.IsTrue(HasPart(2, "Argyle"));
            Assert.IsTrue(HasPart(3, "Bun"));
            Assert.IsTrue(HasPart(3, "Phone"));
            driver.ReturnToLobby();
            driver.Open(floor.Roster.Create("T2", "P", 1), 82);
            Assert.IsTrue(HasPart(1, "Backpack"));
            Assert.IsFalse(HasPart(1, "Blue tie"));
            Assert.IsFalse(HasPart(3, "Bun"));
            for (int i = 0; i < 4; ++i)
            {
                var marker = floor.PassengerMarkers[i];
                Assert.AreEqual(2, marker.GetComponentsInChildren<Transform>().Count(t => t.name == "Shoulder"));
                Assert.IsFalse(marker.GetComponentsInChildren<Collider>().Any(c => c.enabled));
            }
        }

        private bool HasPart(int index, string part)
        {
            return floor.PassengerMarkers[index].GetComponentsInChildren<Transform>().Any(t => t.name == part);
        }

        [Test]
        public void VisibleGlovesMeetTheDrivingRailAndReleaseRestoresTheKitMesh()
        {
            driver.Lobby.Open(1);
            var sim = driver.Simulation;
            var original = floor.Cart.GetComponent<MeshFilter>().sharedMesh;
            var camera = floor.PlayerCamera;
            camera.aspect = 16f / 9;
            driver.Settings.HorizontalFov = 85;
            driver.ApplySettings();
            var input = new PlayerIntent(sim.Current.RoundId, 0, 1)
            {
                GrabPressed = true, GrabHeld = true,
                YawDelta = PlayHints.Direction(sim.Player(0), sim.Cart.Handle)
            };
            driver.Tick(new[] { input });
            Assert.AreEqual("cart", sim.Current.Holders[0]);
            for (int i = 2; i < 36; ++i)
                driver.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, i)
                    { GrabHeld = true, YawDelta = -sim.Player(0).Yaw } });
            foreach (var glove in floor.Gloves)
            {
                var at = floor.Cart.InverseTransformPoint(glove.position);
                Assert.AreEqual(-.645, at.z, .001);
                Assert.AreEqual(HandProjection.GripHeight(85, 16.0 / 9), at.y, .001);
                var point = camera.WorldToViewportPoint(glove.position);
                Assert.That(point.y, Is.InRange(.06f, .20f));
                Assert.That(point.x, Is.InRange(.12f, .88f));
            }
            Assert.AreNotSame(original, floor.Cart.GetComponent<MeshFilter>().sharedMesh);
            driver.Tick(new[] { new PlayerIntent(sim.Current.RoundId, 0, 36) { GrabReleased = true } });
            Assert.AreSame(original, floor.Cart.GetComponent<MeshFilter>().sharedMesh);
        }

        [Test]
        public void LatePhoneStopsBeforeTheScoreSlip()
        {
            driver.Open(floor.Roster.Create("M1", "P", 1), 83);
            var sim = driver.Simulation;
            for (int i = 1; i <= 11; ++i) driver.Tick(new[] { new PlayerIntent(83, 0, i) { Forward = 1 } });
            driver.Tick(new[] { new PlayerIntent(83, 0, 12) { GrabPressed = true, GrabHeld = true } });
            Assert.AreEqual("A", sim.Current.Holders[0]);
            while (sim.Current.Remaining > 25) driver.Tick(null);
            for (int i = 0; i < 24; ++i) driver.Tick(new[] { new PlayerIntent(83, 0, sim.Current.Tick + 1)
                { YawDelta = -sim.Player(0).Yaw, Forward = 1, GrabHeld = true } });
            Assert.IsNotEmpty(driver.Hud.Warning);
            Assert.IsTrue(driver.Incidents.Phone.gameObject.activeSelf);
            driver.Tick(null);
            Assert.AreEqual(SessionStage.Results, driver.Stage);
            Assert.IsFalse(floor.PlayerCamera.GetComponents<AudioSource>()
                .Any(s => s != driver.Sounds.Source && s.isPlaying), "only delivery chords may continue");
            Assert.IsEmpty(driver.Hud.Warning);
            Assert.IsFalse(driver.Incidents.Phone.gameObject.activeSelf);
            driver.Result.Rematch();
            AssertAnonymousDoor();
        }
    }
}
