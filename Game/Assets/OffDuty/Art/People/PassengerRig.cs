using OffDuty.Play;
using UnityEngine;

namespace OffDuty.Game
{
    // Replaceable toy costume on common spine, hip, knee and arm pivots.
    // None of these shapes is a collider or a gameplay target.
    internal sealed class PassengerRig
    {
        private const string Skin = "#F5AD72", Chin = "#E78859", Hair = "#3C2B31";
        private const string Frame = "#202D3D", Milk = "#FFF0CE", Navy = "#36394E";
        private const string Red = "#D9443E", Leaf = "#338853", Ink = "#15494F";
        private readonly ToyParts mesh;
        private readonly Floor16 floor;
        private readonly string jacket, hair;
        private readonly float leg, width;
        internal readonly string Id;
        internal readonly Transform Spine, Pelvis, Mouth;
        internal readonly Transform[] Eyes = new Transform[2], Shoulders = new Transform[2],
            Elbows = new Transform[2], Hips = new Transform[2], Knees = new Transform[2];
        internal float Height => .27f + 2 * leg;

        internal PassengerRig(Floor16 floor, ToyParts parts, Transform parent, string id)
        {
            this.floor = floor;
            mesh = parts;
            Id = id;
            width = Id == "C" ? .51f : Id == "D" ? .363f : .398f;
            leg = Id == "C" ? .271f : Id == "E" ? .297f : .321f;
            hair = Id == "E" ? "#673D28" : Id == "C" ? "#51464A" : Hair;
            switch (id)
            {
                case "C": jacket = "#754384"; break;
                case "D": jacket = "#E75745"; break;
                case "E": jacket = "#D5E4AC"; break;
                case "N1": jacket = "#EFAD47"; break;
                case "N2": jacket = "#5E99CA"; break;
                case "N3": jacket = "#C491A2"; break;
                default: jacket = Milk; break;
            }
            Spine = Floor16.Group(parent, "Spine");
            Pelvis = Floor16.Group(parent, "Pelvis");
            Chest();
            Face();
            Mouth = Part(Spine, "Smile", 0, .398f, .181f, .096f, .047f, .032f, "#8F3933");
            Part(Spine, "Lip", .011f, .385f, .193f, .057f, .018f, .016f, "#F58674");
            for (int i = 0; i < 2; ++i) Limbs(i);
            Props();
        }

        private Transform Part(Transform parent, string label, float x, float y, float z,
            float w, float h, float d, string color, bool square = false, float tilt = 0)
        {
            return mesh.Part(parent, label, new Vector3(x, y, z), new Vector3(w, h, d), color, square, tilt);
        }

        private static Transform Pivot(Transform parent, string name, float x, float y, float z = 0)
        {
            var joint = Floor16.Group(parent, name);
            joint.localPosition = new Vector3(x, y, z);
            return joint;
        }

        private void Chest()
        {
            Part(Pelvis, "Trousers", 0, -.192f, 0, width, .18f, .295f, Navy, true);
            Part(Pelvis, "Belt", 0, -.158f, 0, width + .013f, .053f, .31f, Frame, true);
            Part(Pelvis, "Buckle", 0, -.159f, .158f, .079f, .043f, .018f, "#E4AC65", true);
            Part(Spine, "Coat", 0, .048f, 0, width, .434f, Id == "C" ? .371f : .292f, jacket, true);
            Part(Spine, "Neck", 0, .274f, 0, .163f, .15f, .142f, Skin);
            for (int s = -1; s <= 1; s += 2)
            {
                Part(Spine, "Collar", s * .086f, .218f, .116f, .147f, .077f, .058f, Milk, true, s * 31);
                Part(Spine, "Lanyard", s * .077f, .13f, .149f, .017f, .262f, .012f, Ink, true, -s * 24);
            }
            if (Id == "C")
            {
                for (int row = 0; row < 2; ++row)
                for (int col = -1; col <= 1; ++col)
                    Part(Spine, "Argyle", col * .134f, .101f - row * .138f, .184f,
                        .093f, .093f, .016f, (col + row) % 2 == 0 ? "#BE75B8" : "#51365F", true, 45);
            }
            if (Id == "A" || Id == "B")
            {
                string tie = Id == "A" ? "#FF7723" : "#226BD0";
                Part(Spine, Id == "A" ? "Orange tie" : "Blue tie", -.01f, .005f, .162f,
                    .071f, .305f, .026f, tie, true, -4);
                Part(Spine, "Knot", 0, .171f, .158f, .078f, .072f, .058f, tie, true, 45);
            }
            if (Id == "D")
            {
                Part(Spine, "Blouse", 0, .037f, .145f, .109f, .354f, .02f, Milk, true);
                for (int s = -1; s <= 1; s += 2)
                    Part(Spine, "Lapel", s * .087f, .127f, .155f, .057f, .224f, .035f, Red, true, -s * 19);
            }
            var badge = Pivot(Spine, "Badge", .105f, .01f, Id == "C" ? .207f : .17f);
            badge.localRotation = Quaternion.Euler(0, 0, -7);
            Part(badge, "Edge", 0, 0, 0, .095f, .123f, .021f, Ink, true);
            Part(badge, "Pass", 0, 0, .014f, .077f, .099f, .012f, Milk, true);
            if (Id == "E")
            {
                Part(badge, "Leaf", .009f, .006f, .023f, .036f, .071f, .011f, Leaf, false, -32);
                Part(badge, "Leaf", -.016f, -.013f, .023f, .024f, .045f, .011f, "#79B939", false, 39);
            }
            else
            {
                int bars = Id == "N3" ? 3 : Id == "N2" ? 2 : 1;
                for (int i = 0; i < bars; ++i)
                    Part(badge, "Mark", (i - (bars - 1) * .5f) * .021f, 0, .024f,
                        .015f, .054f, .009f, Ink, true);
            }
        }

        private void Face()
        {
            Part(Spine, "Head", 0, .482f, 0, Id == "C" ? .456f : .412f, .402f, .39f, Skin);
            Part(Spine, "Nose", 0, .46f, .199f, .066f, .068f, .062f, Chin, true, 7);
            if (Id != "C")
                Part(Spine, "Crown", 0, .605f, -.037f, .444f, .237f, .407f, hair);
            if (Id == "D")
                Part(Spine, "Bun", 0, .708f, -.12f, .209f, .195f, .202f, hair);
            if (Id == "E")
                Part(Spine, "Bob", 0, .481f, -.12f, .466f, .369f, .296f, hair, true);
            if (Id == "A")
                for (int i = -1; i <= 1; ++i)
                    Part(Spine, "Tousled hair", i * .105f, .667f - Mathf.Abs(i) * .032f, .084f,
                        .17f, .191f, .193f, hair, false, 30 + 18 * i);
            if (Id == "B" || Id == "N2")
                Part(Spine, "Side part", -.087f, .639f, .096f, .309f, .139f, .193f, hair, false, 21);
            if (Id == "N1" || Id == "N3")
                Part(Spine, "Fringe", .06f, .632f, .1f, .27f, .122f, .172f, hair, false, -24);
            for (int i = 0; i < 2; ++i)
            {
                int s = 2 * i - 1;
                Part(Spine, "Ear", s * .208f, .46f, .012f, .087f, .097f, .072f, Skin);
                Part(Spine, "Temple", s * .189f, .556f, -.015f, .097f, .16f, .203f, hair);
                Part(Spine, "Cheek", s * .119f, .442f, .154f, .092f, .041f, .042f, "#EE905F");
                Part(Spine, "Brow", s * .081f, .563f, .175f, .081f, .025f, .021f, hair, true, s * 9);
                Eyes[i] = Part(Spine, "Closed eye", s * .081f, .501f, .188f, .058f, .012f, .022f, Frame);
                if (Id == "D") Part(Spine, "Pearl", s * .213f, .422f, .035f, .047f, .047f, .047f, Milk);
            }
            if (Id != "A" && Id != "D") return;
            var glasses = Pivot(Spine, "Glasses", 0, .5f, .212f);
            if (Id == "D") glasses.localRotation = Quaternion.Euler(0, 0, 6);
            string rim = Id == "A" ? Frame : "#AE292D";
            Part(glasses, "Bridge", 0, .018f, 0, .039f, .021f, .021f, rim, true);
            for (int s = -1; s <= 1; s += 2)
            for (int edge = -1; edge <= 1; edge += 2)
            {
                Part(glasses, "Rim", s * .088f, edge * .054f, 0, .158f, .018f, .019f, rim, true);
                Part(glasses, "Frame", s * .088f + edge * .072f, 0, 0, .018f, .116f, .019f, rim, true);
            }
        }

        private void Limbs(int i)
        {
            int s = 2 * i - 1;
            var arm = Shoulders[i] = Pivot(Spine, "Shoulder", s * (width * .5f + .012f), .19f);
            Part(arm, "Sleeve", 0, -.11f, 0, .14f, .27f, .151f, Id == "C" ? Milk : jacket, true);
            Part(arm, "Cuff", 0, -.208f, 0, .145f, .062f, .156f, Milk, true);
            var elbow = Elbows[i] = Pivot(arm, "Elbow", 0, -.237f);
            Part(elbow, "Forearm", 0, -.108f, 0, .113f, .245f, .123f, Id == "D" ? jacket : Skin);
            Part(elbow, "Hand", 0, -.237f, 0, .127f, .135f, .14f, Skin);
            Part(elbow, "Thumb", -.054f * s, -.216f, .033f, .062f, .071f, .061f, Skin);
            var hip = Hips[i] = Pivot(Pelvis, "Hip", s * .101f, -.181f);
            Part(hip, "Thigh", 0, -leg / 2, 0, .18f, leg + .05f, .203f, Navy, true);
            var knee = Knees[i] = Pivot(hip, "Knee", 0, -leg);
            Part(knee, "Shin", 0, -leg / 2, 0, .158f, leg + .035f, .168f, Navy, true);
            Part(knee, "Shoe", 0, -leg - .024f, .048f, .176f, .118f, .257f, Hair, true);
            Part(knee, "Sole", 0, -leg - .073f, .048f, .18f, .031f, .259f, Frame, true);
        }

        private void Props()
        {
            if (Id == "A")
            {
                var laptop = floor.Prop("PR_Laptop", new PlanPoint());
                laptop.SetParent(Elbows[0], false);
                laptop.localPosition = new Vector3(.127f, -.072f, .067f);
                laptop.localRotation = Quaternion.Euler(183, 0, -9);
            }
            if (Id == "D")
            {
                var phone = Pivot(Elbows[1], "Phone", -.017f, -.274f, .057f);
                Part(phone, "Case", 0, 0, 0, .097f, .186f, .024f, Red, true);
                Part(phone, "Display", 0, 0, .013f, .079f, .151f, .007f, Frame, true);
            }
            if (Id != "E") return;
            Part(Spine, "Backpack", 0, .085f, -.196f, .387f, .435f, .203f, Leaf, true);
            Part(Spine, "Pocket", 0, .018f, -.294f, .279f, .188f, .06f, "#89C849", true);
            Part(Spine, "Pull", 0, .12f, -.308f, .258f, .024f, .021f, Milk, true);
            for (int s = -1; s <= 1; s += 2)
                Part(Spine, "Strap", s * .155f, .095f, .132f, .052f, .375f, .047f, Leaf, true, s * 10);
        }

        internal void Remove()
        {
            foreach (var pivot in new[] { Spine, Pelvis })
            {
                pivot.gameObject.SetActive(false);
                pivot.SetParent(floor.transform, false);
                Object.Destroy(pivot.gameObject);
            }
        }
    }
}
