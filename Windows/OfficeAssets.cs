using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // All reads are relative to the installed executable. Never follow filenames in OBJ or CSV data.
    public sealed class OfficeAssets
    {
#if OFFDUTY_SHIFT_TRIAL
        internal const string Revision = "0.2-test1";
#else
        internal const string Revision = Roster.DefaultRevision;
#endif
        private readonly Dictionary<string, KitMesh> meshes = new Dictionary<string, KitMesh>();
        private readonly Dictionary<string, string> sounds = new Dictionary<string, string>();
        public readonly string Csv;
        public readonly Roster Roster;

        public static OfficeAssets Load()
        {
            return new OfficeAssets(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data"));
        }

        private OfficeAssets(string root)
        {
            foreach (string name in new[] { "PR_Cart", "PR_Chair", "PR_Laptop", "PR_Speaker", "EN_Desk", "EN_Lift" })
            {
                string path = Path.Combine(root, "models", name);
                meshes.Add(name, KitMesh.Parse(File.ReadAllText(path + ".obj"), File.ReadAllText(path + ".mtl")));
            }
            foreach (string name in new[] { "OffDuty", "Skid", "Recall", "Delivered", "Load", "Wax", "Train" })
            {
                string file = Path.Combine(root, "sounds", "SFX_" + name + ".wav");
                if (!File.Exists(file)) throw new FileNotFoundException("找不到声音文件", file);
                sounds.Add(name, file);
            }
            Csv = ReadRoster(Path.Combine(root, "shifts.csv"));
            Roster = Roster.LoadOrPractice(Csv, Revision);
        }

        private static string ReadRoster(string path)
        {
            try
            {
                // StreamReader auto-detects UTF-16 and consumes BOMs. Decode only the specified wire format.
                byte[] bytes = File.ReadAllBytes(path);
#if OFFDUTY_SHIFT_TRIAL
                // This unpublished revision is a single approved change. A release
                // CSV must never be treated as the trial, even in a mixed folder.
                const string digest = "DC4EDC356D117646EF02B207DD203731B9BEB11CC610D3094A1ACBCE8A70AD1F";
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    if (BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "") != digest) return "";
#endif
                string text = new UTF8Encoding(false, true).GetString(bytes);
                return text.Length > 0 && text[0] == '\ufeff' ? "" : text;
            }
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
            catch (DecoderFallbackException) { return ""; }
        }

        public KitMesh Mesh(string name) { return meshes[name]; }
        internal IEnumerable<string> ModelNames { get { return meshes.Keys; } }
        public string Sound(string name) { return sounds[name]; }
    }
}
