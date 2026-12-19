using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security;
using System.Text;
using OffDuty.Play;

namespace OffDuty.Desktop
{
    // Windows-client-only preferences persisted alongside PlayerProfile as client-v1.txt.
    // Stored separately from settings-v1.txt so Portable PlaySettings stays strictly canonical.
    public sealed class ClientSettings
    {
        private const string FileName = "client-v1.txt";
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private int msaa;

        public bool InvertY;
        public bool ToggleOverlays;
        public bool BorderlessFullscreen;
        public bool VSync;
        public bool ChaosFriendlyFire;
        public bool ProximityVoice;
        public bool VoiceOpenMic;
        public UiLang Language;
        public int MsaaSamples
        {
            get { return msaa; }
            set { msaa = value >= 4 ? 4 : value >= 2 ? 2 : 0; }
        }

        public ClientSettings() { Reset(); }

        public void Reset()
        {
            InvertY = false;
            ToggleOverlays = false;
            BorderlessFullscreen = false;
            VSync = true;
            ChaosFriendlyFire = true;
            ProximityVoice = true;
            VoiceOpenMic = false;
            Language = UiLang.En;
            MsaaSamples = 2;
        }

        internal string Encode()
        {
            return string.Format(CultureInfo.InvariantCulture, "client4|{0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}",
                InvertY ? 1 : 0, ToggleOverlays ? 1 : 0, BorderlessFullscreen ? 1 : 0,
                VSync ? 1 : 0, MsaaSamples, Language == UiLang.Zh ? "zh" : "en",
                ChaosFriendlyFire ? 1 : 0, ProximityVoice ? 1 : 0, VoiceOpenMic ? 1 : 0);
        }

        internal static ClientSettings Decode(string text)
        {
            var c = new ClientSettings();
            if (string.IsNullOrEmpty(text)) return c;
            var fields = text.Split('|');
            int samples;
            if (fields.Length == 6 && fields[0] == "client1" &&
                int.TryParse(fields[5], NumberStyles.None, CultureInfo.InvariantCulture, out samples))
            {
                c.InvertY = fields[1] == "1";
                c.ToggleOverlays = fields[2] == "1";
                c.BorderlessFullscreen = fields[3] == "1";
                c.VSync = fields[4] == "1";
                c.MsaaSamples = samples;
                c.Language = UiLang.En;
                c.ChaosFriendlyFire = true;
                string canonical = string.Format(CultureInfo.InvariantCulture, "client1|{0}|{1}|{2}|{3}|{4}",
                    c.InvertY ? 1 : 0, c.ToggleOverlays ? 1 : 0, c.BorderlessFullscreen ? 1 : 0,
                    c.VSync ? 1 : 0, c.MsaaSamples);
                return canonical == text ? c : new ClientSettings();
            }
            if (fields.Length == 7 && fields[0] == "client2" &&
                int.TryParse(fields[5], NumberStyles.None, CultureInfo.InvariantCulture, out samples) &&
                (fields[6] == "en" || fields[6] == "zh"))
            {
                c.InvertY = fields[1] == "1";
                c.ToggleOverlays = fields[2] == "1";
                c.BorderlessFullscreen = fields[3] == "1";
                c.VSync = fields[4] == "1";
                c.MsaaSamples = samples;
                c.Language = fields[6] == "zh" ? UiLang.Zh : UiLang.En;
                c.ChaosFriendlyFire = true;
                string canonical2 = string.Format(CultureInfo.InvariantCulture, "client2|{0}|{1}|{2}|{3}|{4}|{5}",
                    c.InvertY ? 1 : 0, c.ToggleOverlays ? 1 : 0, c.BorderlessFullscreen ? 1 : 0,
                    c.VSync ? 1 : 0, c.MsaaSamples, c.Language == UiLang.Zh ? "zh" : "en");
                return canonical2 == text ? c : new ClientSettings();
            }
            if (fields.Length == 8 && fields[0] == "client3" &&
                int.TryParse(fields[5], NumberStyles.None, CultureInfo.InvariantCulture, out samples) &&
                (fields[6] == "en" || fields[6] == "zh"))
            {
                c.InvertY = fields[1] == "1";
                c.ToggleOverlays = fields[2] == "1";
                c.BorderlessFullscreen = fields[3] == "1";
                c.VSync = fields[4] == "1";
                c.MsaaSamples = samples;
                c.Language = fields[6] == "zh" ? UiLang.Zh : UiLang.En;
                c.ChaosFriendlyFire = fields[7] == "1";
                string canonical3 = string.Format(CultureInfo.InvariantCulture, "client3|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                    c.InvertY ? 1 : 0, c.ToggleOverlays ? 1 : 0, c.BorderlessFullscreen ? 1 : 0,
                    c.VSync ? 1 : 0, c.MsaaSamples, c.Language == UiLang.Zh ? "zh" : "en",
                    c.ChaosFriendlyFire ? 1 : 0);
                return canonical3 == text ? c : new ClientSettings();
            }
            if (fields.Length != 10 || fields[0] != "client4" ||
                !int.TryParse(fields[5], NumberStyles.None, CultureInfo.InvariantCulture, out samples) ||
                (fields[6] != "en" && fields[6] != "zh"))
                return c;
            c.InvertY = fields[1] == "1";
            c.ToggleOverlays = fields[2] == "1";
            c.BorderlessFullscreen = fields[3] == "1";
            c.VSync = fields[4] == "1";
            c.MsaaSamples = samples;
            c.Language = fields[6] == "zh" ? UiLang.Zh : UiLang.En;
            c.ChaosFriendlyFire = fields[7] == "1";
            c.ProximityVoice = fields[8] == "1";
            c.VoiceOpenMic = fields[9] == "1";
            return c.Encode() == text ? c : new ClientSettings();
        }

        internal static string ProfileDirectory(PlayerProfile profile)
        {
            if (profile == null) return null;
            try
            {
                var filesField = typeof(PlayerProfile).GetField("files", BindingFlags.NonPublic | BindingFlags.Instance);
                if (filesField == null) return null;
                var files = filesField.GetValue(profile);
                if (files == null) return null;
                var dirField = files.GetType().GetField("directory", BindingFlags.NonPublic | BindingFlags.Instance);
                return dirField == null ? null : dirField.GetValue(files) as string;
            }
            catch { return null; }
        }

        private static bool Unavailable(Exception e)
        {
            return e is IOException || e is UnauthorizedAccessException || e is SecurityException ||
                e is ArgumentException || e is NotSupportedException;
        }

        private static string Resolve(string directory)
        {
            if (string.IsNullOrEmpty(directory)) return null;
            for (var entry = new DirectoryInfo(directory); entry != null; entry = entry.Parent)
                if (entry.Exists && (entry.Attributes & FileAttributes.ReparsePoint) != 0) return null;
            var file = new FileInfo(Path.Combine(directory, FileName));
            if (file.Exists && (file.Attributes & FileAttributes.ReparsePoint) != 0) return null;
            return file.FullName;
        }

        internal static ClientSettings Load(string directory)
        {
            try
            {
                string path = Resolve(directory);
                if (path == null || !File.Exists(path)) return new ClientSettings();
                using (var stream = File.OpenRead(path))
                {
                    if (stream.Length > 4096) return new ClientSettings();
                    using (var reader = new StreamReader(stream, Utf8, false))
                        return Decode(reader.ReadToEnd());
                }
            }
            catch (Exception e) { if (!Unavailable(e) && !(e is DecoderFallbackException)) throw; return new ClientSettings(); }
        }

        internal static bool Save(string directory, ClientSettings settings)
        {
            if (settings == null) return false;
            string pending = null;
            try
            {
                string path = Resolve(directory);
                if (path == null) return false;
                string text = settings.Encode();
                Directory.CreateDirectory(directory);
                string temp = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    pending = temp;
                    using (var writer = new StreamWriter(stream, Utf8)) writer.Write(text);
                }
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                pending = null;
                return true;
            }
            catch (Exception e) { if (!Unavailable(e)) throw; return false; }
            finally
            {
                if (pending != null)
                {
                    try { File.Delete(pending); }
                    catch (Exception e) { if (!Unavailable(e)) throw; }
                }
            }
        }
    }
}
