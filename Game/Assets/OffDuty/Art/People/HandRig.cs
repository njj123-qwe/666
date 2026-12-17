using OffDuty.Play;
using UnityEngine;

namespace OffDuty.Game
{
    internal sealed class HandRig
    {
        private readonly Floor16 floor;
        private readonly Transform[] straps = new Transform[2], sleeves = new Transform[2];
        private readonly Transform[,] fingers = new Transform[2, 4];
        private float curl;

        internal HandRig(Floor16 room, ToyParts parts)
        {
            floor = room;
            for (int i = 0; i < 2; ++i)
            {
                int side = i * 2 - 1;
                var glove = floor.Gloves[i];
                var eye = floor.PlayerCamera.transform;
                sleeves[i] = parts.Part(eye, "Sleeve", Vector3.zero, Vector3.one, "#108684", true);
                straps[i] = parts.Part(eye, "Carry loop", Vector3.zero, Vector3.one, "#16545C", true);
                parts.Part(glove, "Cuff", new Vector3(0, -.018f, -.125f),
                    new Vector3(.176f, .156f, .075f), "#FFF0CB", true);
                parts.Part(glove, "Wrist", new Vector3(0, -.008f, -.084f),
                    new Vector3(.164f, .141f, .078f), "#D85621", true);
                parts.Part(glove, "Palm", new Vector3(0, .023f, -.028f),
                    new Vector3(.151f, .097f, .132f), "#FF8224", true);
                parts.Part(glove, "Thumb", new Vector3(-side * .069f, .005f, -.001f),
                    new Vector3(.063f, .075f, .111f), "#FF9331", false, -side * 21);
                for (int j = 0; j < 4; ++j)
                {
                    var finger = fingers[i, j] = Floor16.Group(glove, "Finger");
                    finger.localPosition = new Vector3(side * (j - 1.5f) * .035f, .051f, .018f);
                    parts.Part(finger, "Knuckle", new Vector3(0, -.006f, .016f),
                        new Vector3(.039f, .055f, .062f), j == 3 ? "#F97820" : "#FF9B36", true);
                    parts.Part(finger, "Fingertip", new Vector3(0, -.044f, .035f),
                        new Vector3(.037f, .060f, .045f), "#EE671C", true);
                }
            }
        }

        internal void Hide()
        {
            curl = 0;
            for (int i = 0; i < 2; ++i)
            {
                floor.Gloves[i].gameObject.SetActive(false);
                sleeves[i].gameObject.SetActive(false);
                straps[i].gameObject.SetActive(false);
            }
        }

        internal void Pose(Dolly cart, bool driving, PassengerView passenger, PlaySettings settings)
        {
            var camera = floor.PlayerCamera;
            var eye = camera.transform;
            float close = driving || passenger ? 1 : 0;
            curl = settings.ReducedMotion ? close : Mathf.MoveTowards(curl, close, .25f);
            for (int i = 0; i < 2; ++i)
            {
                int side = i * 2 - 1;
                var glove = floor.Gloves[i];
                glove.gameObject.SetActive(true);
                for (int j = 0; j < 4; ++j)
                    fingers[i, j].localRotation = Quaternion.Euler(-33 * (1 - curl), 0, 0);
                var sleeve = sleeves[i];
                var strap = straps[i];
                var origin = eye.TransformPoint(new Vector3(side * .32f, -.32f, .08f));
                strap.gameObject.SetActive(false);
                if (driving)
                {
                    glove.SetPositionAndRotation(cart.Grip(i), floor.Cart.rotation);
                }
                else if (passenger)
                {
                    var shoulder = passenger.Shoulder(i);
                    var toward = shoulder - origin;
                    // The drag spring can trail a full metre. A short visible
                    // carrying loop bridges the gap without stretching arms.
                    var point = origin + Vector3.ClampMagnitude(toward, .64f);
                    glove.SetPositionAndRotation(point, Quaternion.LookRotation(
                        toward.sqrMagnitude > .0001f ? toward : eye.forward));
                    Segment(strap, point, shoulder, .033f, .023f);
                }
                else
                {
                    float span = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * .46f;
                    glove.localPosition = new Vector3(side * span * camera.aspect * .59f, -.83f * span, .46f);
                    glove.localRotation = Quaternion.Euler(-14, -side * 12, 0);
                }
                Segment(sleeve, origin, glove.TransformPoint(new Vector3(0, -.015f, -.104f)), .159f, .15f);
            }
        }

        private static void Segment(Transform part, Vector3 start, Vector3 end, float width, float height)
        {
            var delta = end - start;
            bool visible = delta.sqrMagnitude > .0001f;
            part.gameObject.SetActive(visible);
            if (!visible) return;
            part.SetPositionAndRotation((start + end) / 2, Quaternion.LookRotation(delta));
            part.localScale = new Vector3(width, height, delta.magnitude + .03f);
        }
    }
}
