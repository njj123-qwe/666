using System;
using System.IO;
using System.Linq;
using System.Text;
using OffDuty.Game;
using OffDuty.Net;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace OffDuty.Editor
{
    // Batch entry point. Uses Unity's imported references, independently of
    // the serialized-file checks and the PlayMode scene test.
    public static class BuildWindows
    {
        private const string Floor = "Assets/OffDuty/Scenes/Floor16.unity";
        private const string Art = "Assets/OffDuty/Art/";
        private const string Digest = "D765A12DBDD7E4A298AF192AD3D6E4D8461E6A52B18D84C054466B66F4826236";

        private static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidDataException("Windows build rejected: " + detail);
        }

        private static T Asset<T>(string path) where T : UnityEngine.Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(path);
            Require(value != null, path);
            return value;
        }

        private static T Bound<T>(Component owner, string field, string path) where T : UnityEngine.Object
        {
            var expected = Asset<T>(path);
            using (var serialized = new SerializedObject(owner))
            {
                var property = serialized.FindProperty(field);
                Require(property != null && property.objectReferenceValue == expected, field + " in " + Floor);
            }
            return expected;
        }

        private static void Surface(Material value, string name)
        {
            Require(value && value.shader && value.shader.name == "Universal Render Pipeline/Lit", name);
        }

        private static void ValidateKit()
        {
            var kit = Asset<GameObject>(Art + "Resources/OfficeKit.officekit");
            foreach (var name in new[] { "PR_Cart","PR_Chair","PR_Laptop","PR_Speaker","EN_Lift","EN_Desk" })
            {
                var prop = kit.transform.Find(name);
                Require(prop != null, name);
                var mesh = prop.GetComponent<MeshFilter>();
                var renderer = prop.GetComponent<MeshRenderer>();
                Require(mesh && mesh.sharedMesh && mesh.sharedMesh.vertexCount > 0 && renderer, name);
                var materials = renderer.sharedMaterials;
                Require(materials.Length > 0 && materials.Length == mesh.sharedMesh.subMeshCount, name);
                foreach (var material in materials) Surface(material, name);
            }
        }

        private static void ValidateScene()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).ToArray();
            Require(scenes.Length == 1 && scenes[0].path == Floor, "scene list");
            Require(GraphicsSettings.currentRenderPipeline != null, "render pipeline");
            var scene = EditorSceneManager.OpenPreviewScene(Floor);
            try
            {
                var roots = scene.GetRootGameObjects();
                Require(roots.Length == 1, "unexpected scene root");
                var root = roots[0];
                var floor = root.GetComponent<Floor16>();
                var driver = root.GetComponent<RoundDriver>();
                var controller = root.GetComponent<CarryController>();
                Require(root.activeSelf && floor && floor.enabled && driver && driver.enabled &&
                    controller && controller.enabled, "scene behaviours");
                foreach (var node in root.GetComponentsInChildren<Transform>(true))
                    Require(node.GetComponents<Component>().All(c => c), "missing script on " + node.name);

                var roster = Bound<TextAsset>(floor, "shifts", "Packages/com.offduty.rules/Content/shifts.csv");
                var session = new Session(new UTF8Encoding(false,true).GetString(roster.bytes));
                Require(session.Revision == "0.2" && session.ContentHash == Digest, "roster bytes");
                Surface(Bound<Material>(floor, "surface", Art + "Office.mat"), "office palette");
                var controls = Bound<InputActionAsset>(controller, "controls", "Assets/OffDuty/Player/Actions.inputactions");
                var map = controls.FindActionMap("Office", true);
                foreach (string action in new[] { "Move","Look","Grab","Use","Brake","Recover","Cancel" })
                    Require(map.FindAction(action,true).bindings.Count > 0, "input " + action);
                Require(floor.Sounds != null && floor.Sounds.Count == 5, "five office sounds");
                foreach (string name in new[] { "OffDuty","Skid","Recall","Delivered","Load" })
                {
                    var clip = Asset<AudioClip>(Art + "Sounds/SFX_" + name + ".wav");
                    Require(floor.Sounds.Contains(clip) && clip.samples > 0 && clip.channels == 1, name);
                }
                Require(Bound<AudioClip>(driver, "waxCue", Art + "Foley/SFX_Wax.wav").samples > 0, "wax cue");
                Require(Bound<AudioClip>(driver, "trainCue", Art + "Foley/SFX_Train.wav").samples > 0, "train cue");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        public static void Run()
        {
            Require(Application.isBatchMode && !EditorApplication.isPlayingOrWillChangePlaymode, "run in batch mode");
            Require(Application.version == "0.2.0", "version " + Application.version);
            ValidateKit();
            ValidateScene();
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string folder = Path.Combine(root, "build", "Windows", "Unity-十六楼-" + Application.version + "-" +
                Guid.NewGuid().ToString("N"));
            Require(!Directory.Exists(folder), "destination already exists");
            Directory.CreateDirectory(folder);
            var exe = Path.Combine(folder,"OffDuty.exe");
            Debug.Log("BUILD Windows x64 " + Application.version + " shifts SHA256=" + Digest + " " +
                SystemInfo.operatingSystem + " " + SystemInfo.processorType + " " + SystemInfo.graphicsDeviceName);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Floor }, locationPathName = exe,
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.StrictMode
            });
            Require(report != null && report.summary.result == BuildResult.Succeeded &&
                report.summary.totalErrors == 0 && report.summary.totalSize > 0, "Unity build report");
            foreach (string file in new[] { "OffDuty.exe","UnityPlayer.dll","OffDuty_Data/globalgamemanagers",
                "OffDuty_Data/Managed/OffDuty.Game.dll","OffDuty_Data/Managed/OffDuty.Rules.dll" })
                Require(File.Exists(Path.Combine(folder,file)), file);
            Require(!File.Exists(Path.Combine(folder,"OffDuty_Data/Managed/OffDuty.Tests.dll")), "test assembly leaked");
            Debug.Log("BUILT Windows x64 " + Application.version + " " + report.summary.totalTime + " " + exe);
        }
    }
}
