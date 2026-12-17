using System;
using System.IO;
using System.Linq;
using System.Text;

namespace OffDuty.Desktop.Tests
{
    internal static class Check
    {
        public static void That(bool value, string failure)
        {
            if (!value) throw new InvalidOperationException(failure);
        }

        public static void Near(double expected, double observed, string failure, double tolerance = .001)
        {
            That(Math.Abs(observed - expected) < tolerance, failure + ": wanted " + expected + ", got " + observed);
        }
    }

    internal static class PackCase
    {
        public static void Run()
        {
            var assets = OfficeAssets.Load();
            var raw = File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "shifts.csv"));
            Check.That(raw.SequenceEqual(new UTF8Encoding(false, true).GetBytes(assets.Csv)),
                "Roster must use UTF-8 without a BOM");
            Check.That(!assets.Roster.Practice && assets.Roster.Count == 6, "Release must not fall back to practice");
            string digest = assets.Roster.Revision == "0.2"
                ? "D765A12DBDD7E4A298AF192AD3D6E4D8461E6A52B18D84C054466B66F4826236"
                : "DC4EDC356D117646EF02B207DD203731B9BEB11CC610D3094A1ACBCE8A70AD1F";
            using (var sha = System.Security.Cryptography.SHA256.Create())
                Check.That(BitConverter.ToString(sha.ComputeHash(raw)).Replace("-", "") == digest,
                    "Unapproved roster bytes for " + assets.Roster.Revision);
            var names = new[] { "PR_Cart", "PR_Chair", "PR_Laptop", "PR_Speaker", "EN_Desk", "EN_Lift" };
            int[] counts = { 1676, 1532, 412, 808, 1096, 784 };
            for (int i = 0; i < names.Length; ++i)
            {
                var mesh = assets.Mesh(names[i]);
                Check.That(object.ReferenceEquals(mesh, assets.Mesh(names[i])), "Model parsed again on lookup");
                Check.That(mesh.Parts.Sum(p => p.Indices.Length) == counts[i] * 3, "Missing geometry for " + names[i]);
            }
            var bumper = assets.Mesh("PR_Cart").Parts.Single(p => p.Name == "bumper_00");
            Check.Near(1, bumper.Color.X, "Bumper red");
            Check.Near(116 / 255.0, bumper.Color.Y, "Bumper green");
            Check.Near(43 / 255.0, bumper.Color.Z, "Bumper blue");
            foreach (var name in new[] { "OffDuty", "Skid", "Recall", "Delivered", "Load", "Wax", "Train" })
            {
                var path = assets.Sound(name);
                Check.That(Path.IsPathRooted(path) && File.Exists(path), "Missing packaged sound " + name);
                using (var file = new BinaryReader(File.OpenRead(path)))
                {
                    Check.That(file.ReadUInt32() == 0x46464952, "Invalid RIFF " + name);
                    Check.That(file.ReadUInt32() + 8 == file.BaseStream.Length, "Truncated audio " + name);
                    file.BaseStream.Position = 20;
                    Check.That(file.ReadInt16() == 1 && file.ReadInt16() == 1 && file.ReadInt32() == 48000,
                        "Expected PCM mono 48 kHz " + name);
                    file.BaseStream.Position = 34;
                    Check.That(file.ReadInt16() == 16, "Expected 16-bit samples " + name);
                }
            }
            Console.WriteLine("PASS 6 parsed models, sRGB, 7 WAVs, strict roster");
        }

        // Separate build-time validation executable. Never linked into the game.
        public static int Main()
        {
            try { Run(); return 0; }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
