using System;
using System.IO;
using System.Linq;
using OffDuty.Rules.Tests;

namespace OffDuty.Play.Tests
{
    internal static class KitCase
    {
        private const string Source = "../../kit/";
        private const string Imported = "../../Game/Assets/OffDuty/Art/";

        public static void Run()
        {
            foreach (var original in Directory.GetFiles(Source + "sfx", "*.wav"))
                SameAsset(original, Imported + "Sounds/" + Path.GetFileName(original));
            Check.Eq(5, Directory.GetFiles(Imported + "Sounds", "*.wav").Length);
            var names = File.ReadAllLines(Imported + "Resources/OfficeKit.officekit");
            Check.Eq("EN_Desk,EN_Lift,PR_Cart,PR_Chair,PR_Laptop,PR_Speaker", string.Join(",", names.OrderBy(n => n)));
            foreach (string model in names)
            foreach (string ext in new[] { ".obj", ".mtl" })
                SameAsset(Source + "models/" + model + ext, Imported + "Models/" + model + ext);

            Verify("EN_Desk", 600, 1096, 26, 1.600, 1.330, .770);
            var lift = Verify("EN_Lift", 432, 784, 20, 2.500, 2.800, 3.031);
            var cart = Verify("PR_Cart", 928, 1676, 45, .897, 1.072, 1.357);
            Verify("PR_Chair", 824, 1532, 29, .669, 1.051, .625);
            Verify("PR_Laptop", 224, 412, 9, .398, .039, .273);
            Verify("PR_Speaker", 432, 808, 14, .612, .420, .226);

            var bumper = cart.Parts.Single(p => p.Name == "bumper_00");
            Check.Eq("Orange", bumper.Material);
            Near(1, bumper.Color.X);
            Near(116.0 / 255, bumper.Color.Y);
            Near(43.0 / 255, bumper.Color.Z);
            var handle = cart.Parts.Single(p => p.Name == "grip_39");
            Near(-.645, (handle.Indices.Min(i => cart.Vertices[i].Z) +
                handle.Indices.Max(i => cart.Vertices[i].Z)) / 2);
            var back = lift.Parts.Single(p => p.Name == "back_14");
            Near(-2.828, back.Indices.Min(i => lift.Vertices[i].Z));
            Check.Eq("0,1,2", string.Join(",", lift.Parts[0].Indices.Take(3)));
            Near(-1, lift.Normals[lift.Parts[0].NormalIndices[0]].Y);
            RejectBrokenFace("f 1//1 2//1 42//1");
            RejectBrokenFace("f 1//1 2//1 3//9");
            RejectBrokenFace("f 1//1 2//1");
        }

        private static void RejectBrokenFace(string face)
        {
            try
            {
                KitMesh.Parse("v 0 0 0\nv 1 0 0\nv 0 1 0\nvn 0 0 1\no part\nusemtl Blue\n" + face,
                    "newmtl Blue\nKd 0 0 1\n");
            }
            catch (FormatException) { return; }
            throw new Exception("Invalid face loaded " + face);
        }

        private static KitMesh Verify(string name, int vertices, int triangles, int parts,
            double width, double height, double depth)
        {
            string path = Imported + "Models/" + name;
            var mesh = KitMesh.Parse(File.ReadAllText(path + ".obj"), File.ReadAllText(path + ".mtl"));
            Check.Eq(vertices, mesh.Vertices.Length, name);
            Check.Eq(triangles * 3, mesh.Parts.Sum(p => p.Indices.Length), name);
            Check.Eq(parts, mesh.Parts.Length, name);
            Near(width, mesh.Vertices.Max(v => v.X) - mesh.Vertices.Min(v => v.X));
            Near(height, mesh.Vertices.Max(v => v.Y) - mesh.Vertices.Min(v => v.Y));
            Near(depth, mesh.Vertices.Max(v => v.Z) - mesh.Vertices.Min(v => v.Z));
            foreach (var part in mesh.Parts)
            {
                Check.Eq(part.Indices.Length, part.NormalIndices.Length);
                for (int i = 0; i < part.Indices.Length; i += 3)
                {
                    var a = mesh.Vertices[part.Indices[i]];
                    var b = mesh.Vertices[part.Indices[i + 1]];
                    var c = mesh.Vertices[part.Indices[i + 2]];
                    var n = mesh.Normals[part.NormalIndices[i]];
                    var x = (b.Y - a.Y) * (c.Z - a.Z) - (b.Z - a.Z) * (c.Y - a.Y);
                    var y = (b.Z - a.Z) * (c.X - a.X) - (b.X - a.X) * (c.Z - a.Z);
                    var z = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                    Near(1, (x * n.X + y * n.Y + z * n.Z) / Math.Sqrt(x * x + y * y + z * z));
                }
            }
            return mesh;
        }

        private static void Near(double expected, double actual)
        {
            Check.Eq(true, Math.Abs(expected - actual) < .001, expected + " vs " + actual);
        }

        private static void SameAsset(string source, string destination)
        {
            Check.Eq(true, File.Exists(destination), "asset unavailable offline: " + destination);
            Check.Eq(true, File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(destination)), destination);
        }
    }
}
