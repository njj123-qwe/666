using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;

namespace OffDuty.Game
{
    // One authoritative torso centre per person. Only its presentation turns
    // towards the doorway, sits across the cart, gestures and breathes.
    public sealed class PassengerView : MonoBehaviour
    {
        private OfficeView match;
        private PlaySettings settings;
        private PassengerRig rig;
        private int index;
        private Snapshot lastPose;
        private float sway, swaySpeed, phase, facing;
        private bool seatedLast;
        private int boardTick;

        public string Id => match == null ? null : rig.Id;

        internal void Unbind()
        {
            match = null;
            lastPose = null;
            gameObject.SetActive(false);
        }

        internal void Bind(Floor16 room, OfficeView simulation, int number, ToyParts parts, PlaySettings prefs)
        {
            match = simulation;
            index = number;
            settings = prefs;
            var rider = match.Passenger(index);
            var towardDoor = OfficeLayout.PlayerStart - rider.Position;
            facing = Mathf.Atan2((float)towardDoor.X, -(float)towardDoor.Y) * Mathf.Rad2Deg;
            lastPose = null;
            seatedLast = false;
            sway = swaySpeed = phase = 0;
            if (rig != null && rig.Id == rider.Id) return;
            rig?.Remove();
            GetComponent<Renderer>().enabled = false;
            transform.localScale = Vector3.one;
            rig = new PassengerRig(room, parts, transform, rider.Id);
        }

        internal Vector3 Shoulder(int hand)
        {
            return rig.Spine.TransformPoint(new Vector3(hand == 0 ? .19f : -.19f, .175f, .149f));
        }

        public void Apply(Snapshot state)
        {
            if (match == null || match.Current != state || (state == lastPose && !match.Online)) return;
            int steps = lastPose == null ? 1 : Mathf.Clamp(state.Tick - lastPose.Tick, 0, 5);
            lastPose = state;
            var rider = match.Passenger(index);
            if (gameObject.activeSelf != rider.Active) gameObject.SetActive(rider.Active);
            if (!rider.Active) return;

            int seat = state.Seats.IndexOf(rider.Id);
            bool seated = seat >= 0;
            bool walking = state.Returns.TryGetValue(rider.Id, out var home) && home.Walking;
            bool held = Reach.Owner(state, rider.Id) >= 0;
            var gesture = match.Effects.GestureFor(rider.Id);
            bool awake = walking || gesture == Gesture.Phone || gesture == Gesture.Catch;
            float speed = Mathf.Min(6, (float)rider.Velocity.Length);
            float motion = settings.ReducedMotion ? .15f : 1;
            float target = held ? -9 - speed * 1.7f : seated ? (float)match.Cart.YawRate * 3 : 3;
            for (int step = 0; step < steps; ++step)
            {
                swaySpeed += ((target - sway) * 70 - swaySpeed * 11) / Round.TicksPerSecond;
                sway = Mathf.Clamp(sway + swaySpeed / Round.TicksPerSecond, -22, 14);
                phase += speed * 3 / Round.TicksPerSecond;
            }

            if (seated && !seatedLast) boardTick = state.Tick;
            seatedLast = seated;
            float settle = seated ? Mathf.Clamp01((state.Tick - boardTick) / 12f) : 1;
            float bob = seated ? .038f * Mathf.Sin(Mathf.PI * settle) :
                walking ? Mathf.Abs(Mathf.Sin(phase)) * .037f : 0;
            float height = seated ? .69f : rig.Height - (held ? .024f : 0);
            if (seated) facing = (float)match.Cart.Yaw * Mathf.Rad2Deg + (seat == 0 ? -155 : 155);
            else if (held || walking || speed > .1f)
                facing = Mathf.MoveTowardsAngle(facing, (float)rider.Yaw * Mathf.Rad2Deg, 19 * steps);
            transform.SetPositionAndRotation(Floor16.ToWorld(rider.Position) + Vector3.up * (height + bob * motion),
                Quaternion.Euler(0, facing, 0));

            float breath = Mathf.Sin(state.Tick * .057f + index * 1.7f);
            float lean = seated ? -9 : sway * motion;
            if (gesture == Gesture.Phone) lean -= 10 * Mathf.Clamp01(state.Incident.Elapsed / 10f);
            rig.Spine.localRotation = Quaternion.Euler(lean, 0, seated ? sway * motion : 0);
            rig.Spine.localPosition = Vector3.up * (breath * .005f * motion);
            // Stagger the two seated poses and tuck elbows inside the lift.
            rig.Spine.localScale = seated ? new Vector3(Id == "C" ? .75f : .82f, .88f, .86f) : Vector3.one;
            rig.Pelvis.localScale = seated ? new Vector3(.84f, 1, .9f) : Vector3.one;
            rig.Mouth.localScale = new Vector3(awake ? .058f : .096f, awake ? .064f : .045f + breath * .006f, .032f);
            for (int i = 0; i < 2; ++i)
            {
                int side = i * 2 - 1;
                rig.Eyes[i].localScale = awake ? new Vector3(.034f, .05f, .021f) : new Vector3(.058f, .012f, .022f);
                float swing = Mathf.Sin(phase) * side * (walking ? 26 : speed * 2.4f);
                float pitch = Mathf.Clamp(swing + sway, -48, 34);
                float roll = side * (seated ? -5 : 6), bend = seated ? -68 : -18;
                if (Id == "A" && i == 0) { pitch = -28; roll = 7; bend = -75; }
                if (Id == "D" && i == 1) { pitch = -19; bend = -54; }

                if (gesture == Gesture.Phone && i == 1)
                {
                    float t = Mathf.Clamp01(state.Incident.Elapsed / 14f);
                    pitch = Mathf.Lerp(pitch, -59, t);
                    bend = Mathf.Lerp(bend, -95, t);
                }
                else if (gesture == Gesture.Wave && i == 0)
                {
                    int age = state.Incident.Elapsed;
                    float t = Mathf.Clamp01(Mathf.Min(age, state.Incident.WarningRemaining) / 12f);
                    pitch = Mathf.Lerp(pitch, -132, t);
                    roll = Mathf.Lerp(roll, -28 + 12 * Mathf.Sin(age * .19f) * motion, t);
                }
                else if (gesture == Gesture.Catch && i == seat)
                {
                    // A seated person faces the driver. Model left is cart right.
                    int age = state.Tick - match.Effects.Latest(Cue.Rescue).Tick;
                    float t = Mathf.Clamp01(Mathf.Min((age + 1) / 5f, (40 - age) / 9f));
                    roll = Mathf.Lerp(roll, side * 69, t);
                    pitch = Mathf.Lerp(pitch, side * 22, t);
                    bend = Mathf.Lerp(bend, side * 27, t);
                }
                else if (i == 1 && state.Progress.TryGetValue(Id, out int stamp) && stamp > 0)
                {
                    float t = Mathf.Clamp01(stamp / 15f);
                    pitch = Mathf.Lerp(pitch, -135, t);
                    roll = Mathf.Lerp(roll, 28 + 15 * Mathf.Sin(stamp * .25f) * motion, t);
                }
                rig.Shoulders[i].localRotation = Quaternion.Euler(pitch, 0, roll);
                rig.Elbows[i].localRotation = Quaternion.Euler(bend, 0, 0);
                rig.Hips[i].localRotation = Quaternion.Euler(seated ? -96 : -swing - (held ? 24 : 0), 0, 0);
                rig.Knees[i].localRotation = Quaternion.Euler(seated ? 24 : Mathf.Max(0, swing) + (held ? 31 : 0), 0, 0);
            }
        }
    }
}
