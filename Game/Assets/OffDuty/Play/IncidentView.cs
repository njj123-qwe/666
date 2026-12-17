using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;

namespace OffDuty.Game
{
    // This layer owns only visuals. A chair is never a Unity obstacle and
    // neither the camera nor any mesh can decide a collision or change time.
    public sealed class IncidentView
    {
        private const string Orange = "#FF742B", Milk = "#FFF1CF", Ink = "#15494F", Mint = "#72F8C0";
        private readonly Floor16 floor;
        private readonly Transform[] chairs = new Transform[TrainCourse.Count];
        private readonly Transform tag, pause, help;
        private readonly Renderer waxSurface;
        private readonly Material dry, wet;
        private OfficeView match;
        public bool ReducedMotion { get; set; }
        public Transform Phone { get; }
        public Transform Wax { get; }
        public Transform Lane { get; }
        public CartSigns Signs { get; }
        public bool Subtitles { get; set; } = true;
        public Transform Chair(int index) => chairs[index];

        internal IncidentView(Floor16 room)
        {
            floor = room;
            Signs = new CartSigns(floor);
            Phone = Icon("Ringing phone", "#F8544F", .185f, .29f);
            floor.Detail(Phone, "Call", new Vector3(0, .018f, .02f), new Vector3(.134f, .182f, .007f), Milk);
            floor.Detail(Phone, "Button", new Vector3(0, -.107f, .02f), new Vector3(.046f, .018f, .007f), Milk);
            floor.Detail(Phone, "Alert", new Vector3(0, .04f, .026f), new Vector3(.022f, .085f, .006f), Ink);
            floor.Detail(Phone, "Dot", new Vector3(0, -.03f, .026f), new Vector3(.025f, .025f, .006f), Ink);
            for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 2; ++i)
                floor.Detail(Phone, "Ring", new Vector3(s * (.135f + .043f * i), .06f, 0),
                    new Vector3(.02f, .113f - .026f * i, .018f), "#F8544F");

            help = Icon("Leaf saves a passenger", Ink, .27f, .26f);
            floor.Detail(help, "Palm", new Vector3(0, -.034f, .02f), new Vector3(.125f, .106f, .012f), Mint);
            for (int i = 0; i < 4; ++i)
                floor.Detail(help, "Finger", new Vector3(i * .034f - .051f, .048f, .02f),
                    new Vector3(.024f, i == 0 || i == 3 ? .076f : .103f, .012f), Mint);
            var thumb = floor.Detail(help, "Thumb", new Vector3(-.081f, -.024f, .02f),
                new Vector3(.033f, .086f, .012f), Mint);
            thumb.localRotation = Quaternion.Euler(0, 0, 38);

            Wax = Floor16.Group(floor.transform, "Wax lane");
            Wax.gameObject.SetActive(false);
            Wax.position = Floor16.ToWorld(WaxLane.Center);
            dry = floor.Paint("#E39D35");
            wet = floor.Paint("#35B8CA");
            waxSurface = BuildWax();

            Lane = Floor16.Group(floor.transform, "Chair crossing");
            Lane.gameObject.SetActive(false);
            BuildLane();
            tag = Icon("Lead chair", Orange, .315f, .232f);
            floor.Detail(tag, "Clip", new Vector3(0, .111f, .018f), new Vector3(.079f, .033f, .013f), Ink);
            pause = Floor16.Group(tag, "Pause");
            for (int s = -1; s <= 1; s += 2)
                floor.Detail(pause, "Bar", new Vector3(s * .046f, 0, .024f),
                    new Vector3(.049f, .134f, .012f), Milk);
        }

        private Transform Icon(string label, string colour, float width, float height)
        {
            var parent = Floor16.Group(floor.transform, label);
            parent.gameObject.SetActive(false);
            floor.Detail(parent, "Outline", new Vector3(0, 0, -.01f),
                new Vector3(width + .025f, height + .025f, .028f), Milk);
            floor.Detail(parent, "Front", Vector3.zero, new Vector3(width, height, .031f), colour);
            return parent;
        }

        private Renderer BuildWax()
        {
            var tile = floor.Detail(Wax, "Reflective film", Vector3.up * .004f,
                new Vector3((float)(WaxLane.East - WaxLane.West), .007f,
                    (float)(WaxLane.South - WaxLane.North)), "#E39D35");
            for (int i = -5; i <= 5; ++i)
            {
                var stripe = floor.Detail(Wax, "Caution", new Vector3(i * .54f, .01f, 0),
                    new Vector3(.14f, .006f, 2.13f), Milk);
                stripe.localRotation = Quaternion.Euler(0, 30, 0);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // World -Z is south in the floor plan.
                var arrow = Floor16.Group(Wax, "South detour");
                arrow.localPosition = new Vector3(s * 4.12f, .01f, 0);
                floor.Detail(arrow, "Stem", Vector3.zero, new Vector3(.13f, .01f, 1.15f), Ink);
                for (int wing = -1; wing <= 1; wing += 2)
                {
                    var end = floor.Detail(arrow, "Point", new Vector3(wing * .15f, 0, -.447f),
                        new Vector3(.13f, .012f, .52f), Ink);
                    end.localRotation = Quaternion.Euler(0, wing * 43, 0);
                }
            }
            return tile.GetComponent<Renderer>();
        }

        private void BuildLane()
        {
            Lane.position = Floor16.ToWorld(new PlanPoint((TrainCourse.StartX + TrainCourse.EndX) / 2,
                TrainCourse.LaneY));
            for (int s = -1; s <= 1; s += 2)
            for (int i = -12; i <= 12; ++i)
                floor.Detail(Lane, "Wheel tracks", new Vector3(i * .64f, .006f, s * .3f),
                    new Vector3(.42f, .01f, .074f), i % 3 == 0 ? Ink : Orange);
            for (int i = 0; i < chairs.Length; ++i)
            {
                chairs[i] = floor.Prop("PR_Chair", TrainCourse.Sample(0, i), 90);
                chairs[i].SetParent(Lane, true);
                chairs[i].gameObject.SetActive(false);
            }
        }

        internal void Bind(OfficeView simulation)
        {
            match = simulation;
            Signs.Show(simulation.Effects.Gear);
        }

        private void ShowIcon(Transform icon, bool visible, PlanPoint point, float height)
        {
            icon.gameObject.SetActive(visible);
            if (!visible) return;
            var position = Floor16.ToWorld(point) + Vector3.up * height;
            var direction = floor.PlayerCamera.transform.position - position;
            icon.SetPositionAndRotation(position, direction.sqrMagnitude < 1e-6f
                ? Quaternion.identity : Quaternion.LookRotation(direction));
        }

        public void Apply(Snapshot state)
        {
            if (match == null || state != match.Current) return;
            var frame = match.Effects;
            bool visible = !state.Finished && frame.RemainingTicks > 0;
            bool phone = visible && frame.Incident.Hazard == "M";
            bool train = visible && frame.Incident.Hazard == "T";
            bool wax = visible && frame.Incident.Hazard == "W";
            float lift = ReducedMotion ? 0 : .018f * Mathf.Sin(state.Tick * .12f);
            ShowIcon(Phone, phone, frame.FocusPoint,
                (state.Seats.Contains(frame.Incident.Target) ? 1.51f : 1.85f) + lift);
            Wax.gameObject.SetActive(wax);
            if (wax) waxSurface.sharedMaterial = frame.Incident.Phase == IncidentPhase.Active ? wet : dry;
            Lane.gameObject.SetActive(train);
            for (int i = 0; i < chairs.Length; ++i)
            {
                var pose = frame.Chair(i);
                chairs[i].gameObject.SetActive(train && pose.Visible);
                if (pose.Visible) chairs[i].position = pose.Moving
                    ? TrainPath.Sample(frame.TrainTick, i) : Floor16.ToWorld(pose.Position);
            }
            ShowIcon(tag, train, frame.FocusPoint, 1.27f + lift);
            pause.gameObject.SetActive(frame.Leader >= 0);
            var rescue = frame.Latest(Cue.Rescue);
            ShowIcon(help, !state.Finished && rescue.SavedId != null, match.Cart.Position, 1.57f + lift);
            if (state.Finished) Signs.Show(null);
        }

        internal void Clear()
        {
            match = null;
            Phone.gameObject.SetActive(false);
            Lane.gameObject.SetActive(false);
            Wax.gameObject.SetActive(false);
            tag.gameObject.SetActive(false);
            help.gameObject.SetActive(false);
            pause.gameObject.SetActive(false);
            foreach (var chair in chairs) chair.gameObject.SetActive(false);
            Signs.Show(null);
        }
    }
}
