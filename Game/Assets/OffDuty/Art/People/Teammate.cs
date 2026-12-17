using OffDuty.Play;
using UnityEngine;

namespace OffDuty.Game
{
    // Open eyes, a service cap, an apron with reflective bars and orange
    // work gloves distinguish the moving team from the drowsy passengers.
    internal sealed class Teammate
    {
        internal const double Clearance = 1.12;
        private static readonly string[] Bands = { "#FFBF55", "#76F3C3", "#9ED9FF", "#FFA4C4" };
        private const string Ink = "#173E49", Shirt = "#108684", Skin = "#F3B185";
        private readonly Transform root, torso, head;
        private readonly Transform[] hips = new Transform[2], knees = new Transform[2],
            sleeves = new Transform[2], cuffs = new Transform[2], gloves = new Transform[2];
        private PlanPoint last;
        private float phase;

        internal Teammate(Floor16 floor, ToyParts parts, int slot)
        {
            root = Floor16.Group(floor.transform, "Crew " + (slot + 1));
            torso = Floor16.Group(root, "Overall");
            head = Floor16.Group(torso, "Cap");
            head.localPosition = new Vector3(0, .47f, 0);
            parts.Part(torso, "Jacket", Vector3.zero, new Vector3(.49f, .55f, .32f), Shirt, true);
            parts.Part(torso, "Waist", new Vector3(0, -.21f, 0), new Vector3(.5f, .11f, .34f), Ink, true);
            parts.Part(torso, "Collar", new Vector3(0, .245f, 0), new Vector3(.38f, .11f, .27f), Bands[slot]);
            for (int i = 0; i < 2; ++i)
            {
                int side = 2 * i - 1;
                parts.Part(torso, "Stripe", new Vector3(.13f * side, .044f, 0), new Vector3(.057f, .39f, .332f),
                    Bands[slot], true);
                parts.Part(head, "Eye", new Vector3(.072f * side, .003f, .167f), new Vector3(.036f, .063f, .03f), Ink);
                parts.Part(head, "Ear", new Vector3(.193f * side, -.016f, 0), new Vector3(.066f, .088f, .077f), Skin);
                hips[i] = Floor16.Group(root, "Hip");
                hips[i].localPosition = new Vector3(.118f * side, .79f, 0);
                parts.Part(hips[i], "Leg", new Vector3(0, -.19f, 0), new Vector3(.208f, .434f, .23f), Ink, true);
                knees[i] = Floor16.Group(hips[i], "Knee");
                knees[i].localPosition = new Vector3(0, -.38f, 0);
                parts.Part(knees[i], "Shin", new Vector3(0, -.14f, 0), new Vector3(.17f, .335f, .19f), Ink, true);
                parts.Part(knees[i], "Shoe", new Vector3(0, -.327f, .04f), new Vector3(.2f, .154f, .311f), "#FFF0CB", true);
                sleeves[i] = parts.Part(root, "Sleeve", Vector3.zero, Vector3.one, Shirt, true);
                cuffs[i] = parts.Part(root, "Cuff", Vector3.zero, Vector3.one, "#FFF0CB", true);
                gloves[i] = parts.Part(root, "Glove", Vector3.zero, new Vector3(.146f, .163f, .184f), "#FF8224", true);
            }
            parts.Part(head, "Face", Vector3.zero, new Vector3(.397f, .377f, .365f), Skin);
            parts.Part(head, "Hair", new Vector3(0, .035f, -.06f), new Vector3(.415f, .327f, .303f), Ink);
            parts.Part(head, "Mouth", new Vector3(0, -.081f, .163f), new Vector3(.073f, .023f, .024f), Ink);
            parts.Part(head, "Crown", new Vector3(0, .145f, 0), new Vector3(.456f, .174f, .394f), Shirt, true);
            parts.Part(head, "Visor", new Vector3(0, .094f, .113f), new Vector3(.472f, .048f, .39f), Bands[slot], true);
            Hide();
        }

        internal void Hide() => root.gameObject.SetActive(false);

        private static void Segment(Transform t, Vector3 a, Vector3 b, float width)
        {
            t.position = (a + b) * .5f;
            t.rotation = Quaternion.FromToRotation(Vector3.forward, b - a);
            t.localScale = new Vector3(width, width, Vector3.Distance(a, b) + .084f);
        }

        internal void Pose(OfficeView view, int slot, PassengerView[] bodies, bool reduced)
        {
            var player = view.Player(slot);
            if (player.Position.DistanceTo(view.Player(view.Slot).Position) < Clearance)
            {
                Hide();
                return;
            }
            float distance = (float)player.Position.DistanceTo(last);
            if (root.gameObject.activeSelf && distance < .9f) phase += distance * 3.8f;
            last = player.Position;
            root.gameObject.SetActive(true);
            root.SetPositionAndRotation(Floor16.ToWorld(player.Position),
                Quaternion.Euler(0, Mathf.Rad2Deg * (float)player.Yaw, 0));
            view.Current.Holders.TryGetValue(slot, out var held);
            float walk = Mathf.Min(1, (float)player.Velocity.Length * .32f) * (reduced ? .3f : 1);
            torso.localPosition = Vector3.up * (1.025f + .035f * Mathf.Abs(Mathf.Sin(phase)) * walk);
            torso.localRotation = Quaternion.Euler(held == null ? 3 : 10, 0, 0);
            head.localRotation = Quaternion.Euler(-Mathf.Clamp((float)player.Pitch * Mathf.Rad2Deg, -35, 38), 0, 0);
            for (int i = 0; i < 2; ++i)
            {
                int side = i * 2 - 1;
                float swing = side * Mathf.Sin(phase) * walk;
                hips[i].localRotation = Quaternion.Euler(25 * swing - 6, 0, 0);
                knees[i].localRotation = Quaternion.Euler(7 + Mathf.Max(0, 27 * swing), 0, 0);
                Vector3 shoulder = torso.TransformPoint(.244f * side, .165f, 0);
                Vector3 target = root.TransformPoint(.34f * side, .681f, .12f + swing * .27f);
                if (held == Reach.Handle)
                {
                    var grip = view.Cart.Handle + PlanPoint.Right(view.Cart.Yaw) * (.265 * side);
                    target = Floor16.ToWorld(grip) + Vector3.up * 1.035f;
                }
                else if (held != null)
                {
                    foreach (var body in bodies)
                        if (body.Id == held) { target = body.Shoulder(i); break; }
                }
                Vector3 joint = (shoulder + target) * .5f +
                    root.TransformDirection(.079f * side, -.121f, -.112f);
                Segment(sleeves[i], shoulder, joint, .152f);
                Segment(cuffs[i], joint, target, .127f);
                gloves[i].position = target;
            }
        }
    }
}
