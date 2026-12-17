using System.Collections;
using System.Linq;
using NUnit.Framework;
using OffDuty.Game;
using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OffDuty.Tests
{
    public sealed class FloorCase
    {
        private Floor16 floor;

        [UnitySetUp]
        public IEnumerator OpenFloor()
        {
            yield return SceneManager.LoadSceneAsync("Floor16", LoadSceneMode.Single);
            yield return null;
            Physics.SyncTransforms();
            floor = Object.FindFirstObjectByType<Floor16>();
            Assert.IsNotNull(floor);
        }

        [Test]
        public void SceneBindsTheOfflineRosterCameraAndSounds()
        {
            Assert.AreEqual(new Vector3(0, 0, -6), Floor16.ToWorld(12, 14));
            Assert.AreEqual(new Vector3(12, 0, 8), Floor16.ToWorld(24, 0));
            Assert.AreEqual(6, floor.Roster.Count);
            CollectionAssert.AreEqual(new[] { "A", "E", "C", "B", "N1", "N2", "N3" },
                floor.Roster.Create("T2", "K", 4).Ids);
            Assert.AreEqual(5, floor.Sounds.Count);
            Assert.IsTrue(floor.Sounds.All(clip => clip != null && clip.samples > 0));
            Assert.AreEqual(1, Camera.allCamerasCount);
            Assert.AreEqual(floor.PlayerCamera, Camera.main);
            Assert.AreEqual(-6f, floor.PlayerCamera.transform.position.z, .001f);
            Assert.IsInstanceOf<UniversalRenderPipelineAsset>(GraphicsSettings.currentRenderPipeline);
        }

        [Test]
        public void ImportedKitUsesMetresAndAnOpenSouthFacingLift()
        {
            var cart = floor.Cart.GetComponent<MeshRenderer>();
            Assert.AreEqual(.897f, cart.bounds.size.x, .001f);
            Assert.AreEqual(1.357f, cart.bounds.size.z, .001f);
            Assert.AreEqual(1.072f, cart.bounds.size.y, .001f);
            Assert.IsTrue(cart.sharedMaterials.All(m => m.shader.name == "Universal Render Pipeline/Lit"));
            var rail = cart.sharedMaterials.Single(m => m.name == "Orange").GetColor("_BaseColor");
            Assert.AreEqual(1, rail.r, .002f);
            Assert.AreEqual(116f / 255, rail.g, .002f);
            Assert.AreEqual(43f / 255, rail.b, .002f);

            var lift = floor.Lift.GetComponent<MeshRenderer>();
            Assert.AreEqual(2.5f, lift.bounds.size.x, .001f);
            Assert.AreEqual(8 - 1.52f, lift.bounds.center.z, .001f, "lift pivot is at door, not center");
            Assert.AreEqual(-1f, floor.Lift.forward.z, .001f);
            Assert.IsTrue(floor.Delivery.isTrigger);
            Assert.AreEqual(2.1, floor.Delivery.bounds.size.x, .001);
            Assert.AreEqual(8 - 3.3, floor.Delivery.bounds.min.z, .001);
            Assert.AreEqual(8 - .25, floor.Delivery.bounds.max.z, .001);
        }

        [Test]
        public void AllSevenPeopleCanBeCollectedAndBroughtToTheLift()
        {
            // Fixed independent route witnesses. Check real scene colliders,
            // including any accidental ones attached by the model import.
            var legs = new[] {
                new[] { P(12, 12) },
                new[] { P(12, 4) },
                new[] { P(12, 8), P(19.7f, 8) },
                new[] { P(12, 4), P(20.7f, 4) },
                new[] { P(12, 8), P(4, 8) },
                new[] { P(8, 14) },
                new[] { P(12, 8), P(20, 8) }
            };
            foreach (float radius in new[] { .32f, .814f })
            {
                Clear(P(13.8f, 13.8f), P(12, 14), radius);
                Clear(P(12, 14), P(12, 1.52f), radius);
                for (int i = 0; i < legs.Length; ++i)
                {
                    var slot = SpawnPoint.At(i);
                    var current = P(12, 14);
                    foreach (var corner in legs[i])
                    {
                        Clear(current, corner, radius);
                        current = corner;
                    }
                    // Straight segments are reversible, so each path can be
                    // retraced to the aisle and followed into the elevator.
                    Clear(current, P((float)slot.X, (float)slot.Y), radius);
                }
            }
        }

        [Test]
        public void DeskEdgesAndDoorPostsExistWithoutAnInvisibleBarrier()
        {
            foreach (float x in new[] { 8, 16 })
            foreach (float y in new[] { 6, 10 })
                Assert.IsTrue(Physics.CheckSphere(P(x, y), .02f, Physics.AllLayers, QueryTriggerInteraction.Ignore));
            Clear(P(3, 8), P(21, 8), .999f);
            Clear(P(12, 4), P(12, 1.52f), 1.049f);
            Assert.IsTrue(Physics.CheckSphere(P(10.85f, 2.8f), .04f, Physics.AllLayers, QueryTriggerInteraction.Ignore));
            Assert.IsTrue(Physics.CheckSphere(P(13.15f, 2.8f), .04f, Physics.AllLayers, QueryTriggerInteraction.Ignore));
        }

        private static Vector3 P(float x, float y)
        {
            return Floor16.ToWorld(x, y) + Vector3.up * 1.08f;
        }

        private static void Clear(Vector3 a, Vector3 b, float radius)
        {
            // Cover ankle-height obstructions too. The lower cap floats 2 cm
            // above the floor, excluding the floor itself from every query.
            a.y = b.y = radius + .02f;
            var up = Vector3.up * Mathf.Max(.001f, 1.75f - radius - a.y);
            Assert.IsFalse(Physics.CheckCapsule(a, a + up, radius, Physics.AllLayers, QueryTriggerInteraction.Ignore),
                "Blocked start " + a);
            Assert.IsFalse(Physics.CheckCapsule(b, b + up, radius, Physics.AllLayers, QueryTriggerInteraction.Ignore),
                "Blocked end " + b);
            Assert.IsFalse(Physics.CapsuleCast(a, a + up, radius, (b - a).normalized, out RaycastHit hit,
                (b - a).magnitude, Physics.AllLayers, QueryTriggerInteraction.Ignore),
                "Obstacle between " + a + " and " + b + ": " + hit.collider);
        }
    }
}
