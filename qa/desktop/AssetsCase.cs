using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OffDuty.Desktop.Tests
{
    internal static class AssetsCase
    {
        public static void Run()
        {
            Check.That(!File.Exists("Data/shifts.csv"), "Test must run outside the install directory");
            PackCase.Run();
            // The test runner only ever supplies a disposable private copy of Data.
            string data = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            string unlisted = Path.Combine(data, "models", "PR_Cart.mtl");
            using (var held = File.Open(unlisted, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                bool failed = false;
                try { OfficeAssets.Load(); }
                catch (IOException) { failed = true; }
                Check.That(failed, "An inaccessible model should not silently load");
            }
            string csv = Path.Combine(data, "shifts.csv");
            string missing = Path.Combine(data, "missing.csv");
            var bytes = File.ReadAllBytes(csv);
            try
            {
                using (var held = File.Open(csv, FileMode.Open, FileAccess.Read, FileShare.None))
                    Check.That(OfficeAssets.Load().Roster.Practice, "Inaccessible CSV disables normal rounds");
                VerifyEncoding(csv, bytes);
                File.WriteAllText(csv, "invalid roster");
                Check.That(OfficeAssets.Load().Roster.Practice, "Malformed CSV disables normal rounds");
                File.Move(csv, missing);
                Check.That(OfficeAssets.Load().Roster.Practice, "Missing CSV disables normal rounds");
            }
            finally
            {
                if (File.Exists(missing)) File.Move(missing, csv);
                File.WriteAllBytes(csv, bytes);
            }
            Check.That(!OfficeAssets.Load().Roster.Practice, "Restored roster should work");
            Console.WriteLine("PASS independent cwd, unavailable kit blocked, missing/locked/bad CSV enters practice");
        }

        private static void VerifyEncoding(string csv, byte[] original)
        {
            string valid = new UTF8Encoding(false, true).GetString(original);
            var failures = new List<string>();
            foreach (var encoding in new Encoding[] { new UTF8Encoding(true), Encoding.Unicode, Encoding.BigEndianUnicode, Encoding.UTF32 })
            {
                File.WriteAllText(csv, valid, encoding);
                VerifyRejected(encoding.WebName + " BOM", failures);
            }
            var malformed = (byte[])original.Clone();
            malformed[0] = 0xff;
            File.WriteAllBytes(csv, malformed);
            VerifyRejected("invalid UTF-8 bytes", failures);
            Check.That(failures.Count == 0, "Invalid roster admitted: " + string.Join(", ", failures));
            Console.WriteLine("PASS UTF-8/UTF-16LE/UTF-16BE/UTF-32 BOM and malformed UTF-8: package rejects, runtime practice");
        }

        private static void VerifyRejected(string reason, List<string> failures)
        {
            if (!OfficeAssets.Load().Roster.Practice) failures.Add("runtime " + reason);
            try { PackCase.Run(); }
            catch (InvalidOperationException) { return; }
            failures.Add("package " + reason);
        }
    }
}
