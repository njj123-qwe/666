using System;
using System.Collections.Generic;
using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OffDuty.Game
{
    [DefaultExecutionOrder(-200)]
    public sealed class Floor16 : MonoBehaviour
    {
        [SerializeField] private TextAsset shifts = null;
        [SerializeField] private Material surface = null;
        [SerializeField] private AudioClip[] sounds = null;

        private const string Mint = "#72F8C0", Milk = "#FFF1CF", Teal = "#0F8886", Dark = "#15494F";
        private readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();
        private Transform kit;

        public Roster Roster { get; private set; }
        internal string Csv => ShiftSource.Read(shifts);
        public Camera PlayerCamera { get; private set; }
        public Transform Cart { get; private set; }
        public Transform Lift { get; private set; }
        public BoxCollider Delivery { get; private set; }
        public IReadOnlyList<AudioClip> Sounds => sounds;
        public IReadOnlyList<Transform> PassengerMarkers { get; private set; }
        public IReadOnlyList<Transform> Gloves { get; private set; }

        public static Vector3 ToWorld(float x, float y)
        {
            return new Vector3(x - (float)OfficeLayout.Width / 2, 0, (float)OfficeLayout.Depth / 2 - y);
        }

        public static Vector3 ToWorld(PlanPoint point)
        {
            return ToWorld((float)point.X, (float)point.Y);
        }

        private void Awake()
        {
            Roster = ShiftSource.Load(shifts);
            var props = Resources.Load<GameObject>("OfficeKit");
            if (!props || !surface) throw new InvalidOperationException("Missing imported office kit or URP surface");
            kit = props.transform;
            Room();
            Elevator();
            CameraAndLight();
            Cart = Prop("PR_Cart", OfficeLayout.CartStart);
            Markers();
        }

        public Transform Prop(string model, PlanPoint position, float yawDegrees = 0, float height = 0)
        {
            var prefab = kit.Find(model);
            if (!prefab) throw new InvalidOperationException("Missing office prop " + model);
            var copy = Instantiate(prefab, ToWorld(position) + Vector3.up * height,
                Quaternion.Euler(0, yawDegrees, 0), transform);
            copy.name = model;
            return copy;
        }

        private void Room()
        {
            float width = (float)OfficeLayout.Width, depth = (float)OfficeLayout.Depth;
            Box("Floor", new Vector3(0, -.06f, 0), new Vector3(width, .12f, depth), "#D6DBCF", true);
            Box("Ceiling", Vector3.up * ((float)OfficeLayout.Ceiling + .06f),
                new Vector3(width, .12f, depth), Milk, true).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            foreach (var block in OfficeLayout.Blocks)
            {
                var center = ToWorld(block.Center);
                var size = new Vector3((float)block.Width, (float)block.Height, (float)block.Depth);
                var at = center + Vector3.up * (size.y / 2);
                string name = block.Kind.ToString();
                if (block.Kind == BlockKind.Wall)
                {
                    Box(name, at, size, Milk, true).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    continue;
                }

                // Exactly one physical footprint per solid. Decorative meshes
                // have no colliders and stay inside their island's footprint.
                ColliderBox(name, at, size);
                switch (block.Kind)
                {
                    case BlockKind.Island:
                        Box("Plinth", center + Vector3.up * .035f, new Vector3(size.x, .07f, size.z), Dark);
                        foreach (int side in new[] { -1, 1 })
                        foreach (int bay in new[] { -1, 1 })
                        {
                            Prop("EN_Desk", block.Center + new PlanPoint(bay, side * .40), side < 0 ? 0 : 180);
                            Prop("PR_Chair", block.Center + new PlanPoint(bay, side * .68), side < 0 ? 180 : 0);
                        }
                        break;
                    case BlockKind.Workstation:
                        Box("Low cabinet", center + Vector3.up * .3f, new Vector3(size.x, .6f, size.z), Teal);
                        for (int i = -1; i <= 1; ++i) Prop("EN_Desk", block.Center + new PlanPoint(1.9 * i, 0), 180);
                        break;
                    case BlockKind.LiftWall:
                        break; // The kit supplies the visual walls, lintel and back.
                    default:
                        Box(name + " cabinet", at, size, block.Kind == BlockKind.Meeting ? "#DEA06A" : "#8ABAB2");
                        Box(name + " top", center + Vector3.up * (size.y - .04f),
                            new Vector3(size.x, .08f, size.z), Milk);
                        break;
                }
            }

            // Warm window panels on the west wall, flush with the corridor.
            for (int i = 0; i < 7; ++i)
                Box("West window", ToWorld(.01f, 2 + i * 2) + Vector3.up * 1.85f,
                    new Vector3(.018f, 2.1f, 1.88f), "#FFCB80");
        }

        private void Elevator()
        {
            // OBJ pivot sits at the opening. Local Z spans -2.828..+.203.
            // The visual deck top sits 1 mm above the room to avoid z-fighting.
            // The room floor remains the single walkable collider at y = 0.
            var door = OfficeLayout.LiftCenter + new PlanPoint(0, (2.828 - .203) / 2);
            Lift = Prop("EN_Lift", door, 180, -.019f);
            ColliderBox("Lintel", ToWorld(door) + Vector3.up * 2.67f, new Vector3(2.5f, .22f, .34f));
            var area = OfficeLayout.Delivery;
            Delivery = ColliderBox("Delivery", ToWorld(area.Center) + Vector3.up * (float)area.Height / 2,
                new Vector3((float)area.Width, (float)area.Height, (float)area.Depth));
            Delivery.isTrigger = true;
            Box("Boarding line", ToWorld(12, 3.15f), new Vector3((float)area.Width, .006f, .30f), Mint);
            Prop("PR_Speaker", new PlanPoint(14.55, .15), 180, 2.06f);
            foreach (int side in new[] { -1, 1 })
            {
                var arrow = Box("Lift arrow", ToWorld(12 + side * .19f, 3.055f) + Vector3.up * 2.69f,
                    new Vector3(.5f, .085f, .03f), Mint);
                arrow.localRotation = Quaternion.Euler(0, 0, -side * 32);
            }
        }

        private void CameraAndLight()
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener),
                typeof(UniversalAdditionalCameraData));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.position = ToWorld(OfficeLayout.PlayerStart) + Vector3.up * 1.55f;
            PlayerCamera = cameraObject.GetComponent<Camera>();
            PlayerCamera.nearClipPlane = .045f;
            PlayerCamera.farClipPlane = 50;
            PlayerCamera.fieldOfView = 65;
            PlayerCamera.clearFlags = CameraClearFlags.SolidColor;
            PlayerCamera.backgroundColor = new Color(.92f, .81f, .62f);

            var sun = new GameObject("Evening light", typeof(Light)).GetComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(43, 73, 0);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.05f;
            sun.color = new Color(1f, .87f, .73f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.77f, .82f, .8f);
        }

        private void Markers()
        {
            var markers = new Transform[Quota.For(4).Total];
            for (int i = 0; i < markers.Length; ++i)
            {
                var marker = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                marker.name = "Passenger " + i;
                marker.transform.SetParent(transform, false);
                marker.transform.position = ToWorld(OfficeLayout.PassengerStart(i)) + Vector3.up * .77f;
                marker.transform.localScale = new Vector3(.6f, .77f, .6f);
                marker.GetComponent<Renderer>().sharedMaterial = Paint(Teal);
                RemoveDecorationCollider(marker);
                marker.SetActive(false); // The round driver reveals only occupied slots after opening.
                markers[i] = marker.transform;
            }
            PassengerMarkers = markers;
            var gloves = new Transform[2];
            for (int i = 0; i < 2; ++i)
            {
                gloves[i] = Group(PlayerCamera.transform, i == 0 ? "CH_Hands L" : "CH_Hands R");
            }
            Gloves = gloves;
        }

        private BoxCollider ColliderBox(string label, Vector3 center, Vector3 size)
        {
            var obj = new GameObject(label, typeof(BoxCollider));
            obj.transform.SetParent(transform, false);
            obj.transform.position = center;
            var box = obj.GetComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        private Transform Box(string label, Vector3 center, Vector3 size, string color, bool solid = false)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label;
            box.transform.SetParent(transform, false);
            box.transform.position = center;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = Paint(color);
            if (!solid) RemoveDecorationCollider(box);
            return box.transform;
        }

        internal static Transform Group(Transform parent, string label)
        {
            var group = new GameObject(label).transform;
            group.SetParent(parent, false);
            return group;
        }

        internal Transform Detail(Transform parent, string label, Vector3 local, Vector3 size, string colour)
        {
            var part = Box(label, local, size, colour);
            part.SetParent(parent, false);
            return part;
        }

        internal static void RemoveDecorationCollider(GameObject obj)
        {
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
        }

        internal Material Paint(string html)
        {
            if (palette.TryGetValue(html, out Material material)) return material;
            if (!ColorUtility.TryParseHtmlString(html, out Color color)) throw new FormatException(html);
            material = new Material(surface) { name = html };
            material.SetColor("_BaseColor", color);
            palette.Add(html, material);
            return material;
        }

        private void OnDestroy()
        {
            foreach (var material in palette.Values) Destroy(material);
        }
    }
}
