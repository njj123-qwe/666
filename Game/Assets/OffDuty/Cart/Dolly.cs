using OffDuty.Play;
using OffDuty.Rules;
using UnityEngine;

namespace OffDuty.Game
{
    // A single mesh follows the host cart. The model's local +Z is its nose.
    public sealed class Dolly : MonoBehaviour
    {
        private OfficeView match;
        private MeshFilter filter;
        private Mesh original, near;
        private Vector3[] source, scaled;
        private float height = (float)HandProjection.OriginalHeight;

        private void Awake()
        {
            filter = GetComponent<MeshFilter>();
            original = filter.sharedMesh;
        }

        internal void Bind(OfficeView simulation) => match = simulation;

        public void Apply(Snapshot state)
        {
            if (match == null || match.Current != state) return;
            var cart = match.Cart;
            transform.SetPositionAndRotation(Floor16.ToWorld(cart.Position),
                Quaternion.Euler(0, (float)cart.Yaw * Mathf.Rad2Deg, 0));
        }

        // Change just the raised handle seen by the local driver. No extra
        // shaft, no world-space collision change, no camera pitch correction.
        internal float ShowGrip(bool driving, int horizontalFov, float aspect)
        {
            float requested = (float)(driving ? HandProjection.GripHeight(horizontalFov, aspect) :
                HandProjection.OriginalHeight);
            if (Mathf.Abs(requested - height) < .0001f) return height;
            height = requested;
            if (!driving || height <= HandProjection.OriginalHeight + .0001)
            {
                filter.sharedMesh = original;
                return height;
            }
            if (!near)
            {
                near = Instantiate(original);
                near.name = "PR_Cart local grip";
                source = original.vertices;
                scaled = new Vector3[source.Length];
            }
            for (int i = 0; i < source.Length; ++i)
            {
                scaled[i] = source[i];
                scaled[i].y = (float)HandProjection.RailY(source[i].y, height);
            }
            near.vertices = scaled;
            near.RecalculateBounds();
            filter.sharedMesh = near;
            return height;
        }

        internal Vector3 Grip(int hand)
        {
            return transform.TransformPoint(new Vector3(hand == 0 ? -.21f : .21f, height,
                -(float)CartBody.HandleOffset));
        }

        private void OnDestroy() { if (near) Destroy(near); }
    }
}
