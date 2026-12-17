using System;
using System.Collections.Generic;
using UnityEngine;

namespace OffDuty.Game
{
    // Shared, collider-free, gently squared low-poly volumes. The same small
    // mesh can be reused for a nose, a sleeve or the finger of a glove.
    internal sealed class ToyParts : IDisposable
    {
        private readonly Floor16 floor;
        private readonly Mesh soft, block;

        internal ToyParts(Floor16 floor)
        {
            this.floor = floor;
            soft = Volume(.86f);
            block = Volume(.42f);
        }

        private static float Arc(float n, float power) =>
            Mathf.Sign(n) * Mathf.Pow(Mathf.Abs(n) < .00001f ? 0 : Mathf.Abs(n), power);

        private static Mesh Volume(float power)
        {
            const int rings = 8, slices = 12;
            var vertices = new List<Vector3> { Vector3.down * .5f };
            var indices = new List<int>();
            for (int ring = 1; ring < rings; ++ring)
            {
                float pitch = Mathf.PI * ((float)ring / rings - .5f);
                float r = .5f * Arc(Mathf.Cos(pitch), power);
                for (int side = 0; side < slices; ++side)
                {
                    float angle = 2 * Mathf.PI * side / slices;
                    vertices.Add(new Vector3(Arc(Mathf.Sin(angle), power) * r,
                        .5f * Arc(Mathf.Sin(pitch), power), Arc(Mathf.Cos(angle), power) * r));
                }
            }
            int pole = vertices.Count;
            vertices.Add(Vector3.up * .5f);
            for (int side = 0; side < slices; ++side)
            {
                int next = (side + 1) % slices;
                indices.AddRange(new[] { 0, 1 + next, 1 + side });
                for (int row = 0; row < rings - 2; ++row)
                {
                    int a = 1 + row * slices + side, b = 1 + row * slices + next;
                    indices.AddRange(new[] { a, b, a + slices, b, b + slices, a + slices });
                }
                indices.AddRange(new[] { pole - slices + side, pole - slices + next, pole });
            }
            var mesh = new Mesh { name = power > .5f ? "Soft toy" : "Rounded block" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        internal Transform Part(Transform parent, string name, Vector3 at, Vector3 size, string color,
            bool square = false, float turn = 0)
        {
            var child = Floor16.Group(parent, name);
            child.localPosition = at;
            child.localScale = size;
            child.localRotation = Quaternion.Euler(0, 0, turn);
            child.gameObject.AddComponent<MeshFilter>().sharedMesh = square ? block : soft;
            child.gameObject.AddComponent<MeshRenderer>().sharedMaterial = floor.Paint(color);
            return child;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(soft);
            UnityEngine.Object.Destroy(block);
        }
    }
}
