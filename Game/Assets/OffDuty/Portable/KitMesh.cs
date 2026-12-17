using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace OffDuty.Play
{
    public struct KitVector
    {
        public readonly float X, Y, Z;
        internal KitVector(string[] fields)
        {
            if (fields.Length != 4) throw new FormatException("Expected 3 components");
            X = Component(fields[1]);
            Y = Component(fields[2]);
            Z = Component(fields[3]);
        }

        private static float Component(string field)
        {
            float value = float.Parse(field, NumberStyles.Float, CultureInfo.InvariantCulture);
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new FormatException("Non-finite component");
            return value;
        }
    }

    public sealed class KitPart
    {
        public readonly string Name, Material;
        public readonly KitVector Color; // sRGB Kd from the kit palette
        public readonly int[] Indices, NormalIndices; // zero based, three entries per triangle

        internal KitPart(string name, string material, KitVector color, List<int> indices, List<int> normals)
        {
            Name = name;
            Material = material;
            Color = color;
            Indices = indices.ToArray();
            NormalIndices = normals.ToArray();
        }
    }

    // Only the metric, Y-up, flat-shaded OBJ subset emitted by tools/build_kit.py.
    // The caller supplies both files. Never follow mtllib paths from model data.
    public sealed class KitMesh
    {
        public readonly KitVector[] Vertices, Normals;
        public readonly KitPart[] Parts;

        private KitMesh(List<KitVector> vertices, List<KitVector> normals, List<KitPart> parts)
        {
            Vertices = vertices.ToArray();
            Normals = normals.ToArray();
            Parts = parts.ToArray();
        }

        public static KitMesh Parse(string obj, string mtl)
        {
            var palette = new Dictionary<string, KitVector>(StringComparer.Ordinal);
            string material = null;
            foreach (var fields in Lines(mtl))
            {
                if (fields[0] == "newmtl" && fields.Length == 2) material = fields[1];
                if (fields[0] == "Kd" && material != null) palette[material] = new KitVector(fields);
            }
            var vertices = new List<KitVector>();
            var normals = new List<KitVector>();
            var parts = new List<KitPart>();
            var positions = new List<int>();
            var directions = new List<int>();
            string name = null;
            material = null;
            foreach (var fields in Lines(obj))
            {
                switch (fields[0])
                {
                    case "v": vertices.Add(new KitVector(fields)); break;
                    case "vn": normals.Add(new KitVector(fields)); break;
                    case "o":
                        if (fields.Length != 2) throw new FormatException("Missing kit part name");
                        if (name != null) Finish(parts, name, material, palette, positions, directions);
                        name = fields[1];
                        material = null;
                        break;
                    case "usemtl":
                        if (fields.Length != 2 || material != null) throw new FormatException("Expected one material per part");
                        material = fields[1];
                        break;
                    case "f":
                        if (fields.Length != 4 || name == null) throw new FormatException("Expected a triangle in a part");
                        for (int i = 1; i < 4; ++i)
                        {
                            var pair = fields[i].Split('/');
                            if (pair.Length != 3 || pair[1] != "") throw new FormatException("Expected v//vn");
                            positions.Add(Index(pair[0], vertices.Count));
                            directions.Add(Index(pair[2], normals.Count));
                        }
                        break;
                }
            }
            if (name == null) throw new FormatException("No kit parts found");
            Finish(parts, name, material, palette, positions, directions);
            return new KitMesh(vertices, normals, parts);
        }

        private static int Index(string field, int count)
        {
            int value;
            if (!int.TryParse(field, NumberStyles.None, CultureInfo.InvariantCulture, out value)
                || value < 1 || value > count) throw new FormatException("Invalid kit index " + field);
            return value - 1;
        }

        private static IEnumerable<string[]> Lines(string text)
        {
            using (var input = new StringReader(text))
            {
                string line;
                while ((line = input.ReadLine()) != null)
                {
                    var fields = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                    if (fields.Length > 0) yield return fields;
                }
            }
        }

        private static void Finish(List<KitPart> parts, string name, string material,
            Dictionary<string, KitVector> palette, List<int> positions, List<int> directions)
        {
            KitVector color;
            if (material == null || !palette.TryGetValue(material, out color) || positions.Count == 0)
                throw new FormatException("Missing geometry or color for " + name);
            parts.Add(new KitPart(name, material, color, positions, directions));
            positions.Clear();
            directions.Clear();
        }
    }
}
