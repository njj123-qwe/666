using System.Collections;
using System.Linq;
using NUnit.Framework;
using OffDuty.Game;
using OffDuty.Play;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OffDuty.Tests
{
    public sealed class BuildCase
    {
        private static int MissingMaterials(GameObject model)
        {
            if (!model) return 1;
            var mesh = model.GetComponent<MeshFilter>();
            var renderer = model.GetComponent<MeshRenderer>();
            if (!mesh || !mesh.sharedMesh || mesh.sharedMesh.vertexCount == 0 || !renderer) return 1;
            var materials = renderer.sharedMaterials;
            if (materials.Length != mesh.sharedMesh.subMeshCount || materials.Length == 0) return 1;
            return materials.Count(m => !m || !m.shader || m.shader.name != "Universal Render Pipeline/Lit");
        }

        [UnityTest]
        public IEnumerator Floor16HasReleaseRosterSevenAudioCuesAndAllKitMaterials()
        {
            Assert.AreEqual(1, SceneManager.sceneCountInBuildSettings);
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            yield return null;
            var scene = SceneManager.GetActiveScene();
            Assert.AreEqual("Assets/OffDuty/Scenes/Floor16.unity", scene.path);
            var floor = Object.FindFirstObjectByType<Floor16>();
            Assert.IsNotNull(floor);
            var driver = floor.GetComponent<RoundDriver>();
            Assert.IsNotNull(driver);
            Assert.IsNotNull(floor.GetComponent<CarryController>());
            Assert.IsNotNull(floor.PlayerCamera);
            Assert.IsFalse(floor.Roster.Practice);
            Assert.AreEqual("0.2", floor.Roster.Revision);
            CollectionAssert.AreEquivalent(new[] { "M1", "M2", "T1", "T2", "W1", "W2" }, floor.Roster.Keys);
            int missingReferences = 0;
            foreach (Cue cue in new[] { Cue.OffDuty,Cue.Load,Cue.Skid,Cue.Recall,Cue.Delivered,Cue.Wax,Cue.Train })
            {
                var clip = driver.Sounds.Clip(cue);
                if (!clip || clip.name != "SFX_" + cue || clip.samples <= 0 || clip.channels != 1)
                    ++missingReferences;
            }
            var kit = Resources.Load<GameObject>("OfficeKit");
            Assert.IsNotNull(kit);
            foreach (var name in new[] { "PR_Cart","PR_Chair","PR_Laptop","PR_Speaker","EN_Lift","EN_Desk" })
            {
                var prop = kit.transform.Find(name);
                missingReferences += prop ? MissingMaterials(prop.gameObject) : 1;
            }
            foreach (var root in scene.GetRootGameObjects())
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
                missingReferences += node.GetComponents<Component>().Count(c => !c);
            Assert.AreEqual(0, missingReferences);
        }

        [Test]
        public void RemovingOneMaterialFromAPrivateCartCopyIsDetected()
        {
            var kit = Resources.Load<GameObject>("OfficeKit");
            var model = kit.transform.Find("PR_Cart").gameObject;
            var copy = Object.Instantiate(model);
            try
            {
                Assert.AreEqual(0, MissingMaterials(copy));
                var renderer = copy.GetComponent<MeshRenderer>();
                var materials = renderer.sharedMaterials;
                materials[0] = null;
                renderer.sharedMaterials = materials;
                Assert.AreEqual(1, MissingMaterials(copy));
                Assert.AreEqual(0, MissingMaterials(model));
            }
            finally { Object.Destroy(copy); }
        }
    }
}
