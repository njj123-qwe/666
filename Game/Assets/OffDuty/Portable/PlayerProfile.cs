using System;
using System.IO;
using System.Security;
using System.Text;

namespace OffDuty.Play
{
    public sealed class PlayerProfile
    {
        private const string SettingsFile = "settings-v1.txt";
        private readonly PlayerFiles files;
        public readonly RecordBook History;
        public readonly StampBook Album;

        public PlayerProfile(string absoluteDirectory)
        {
            files = new PlayerFiles(absoluteDirectory);
            History = new RecordBook(files);
            Album = new StampBook(files);
        }

        public static PlayerProfile ForCurrentUser()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return new PlayerProfile(string.IsNullOrWhiteSpace(home) ? null : Path.Combine(home, "OffDuty"));
        }

        public PlaySettings Load() { return PlaySettings.Decode(files.Read(SettingsFile)); }
        public bool Save(PlaySettings settings)
        {
            return settings != null && files.Write(SettingsFile, settings.Encode());
        }
    }

    internal enum FileRead { Missing, Valid, Damaged, Unavailable }

    // Only application-owned leaf names enter this boundary. Invalid locations
    // disable persistence, never fall back to the installation directory.
    internal sealed class PlayerFiles
    {
        private const int Limit = 4096;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly string directory;

        internal PlayerFiles(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path)) return;
                string root = Path.GetPathRoot(path);
                if (root == null || root.Length != 3 || root[1] != ':') return;
                foreach (string part in path.Split('\\', '/'))
                    if (part == "." || part == "..") return;
                var canonical = Path.GetFullPath(path).TrimEnd('\\', '/');
                if (canonical.Length > root.Length) directory = canonical;
            }
            catch (Exception e) { if (!Unavailable(e)) throw; }
        }

        private static bool Unavailable(Exception e)
        {
            return e is IOException || e is UnauthorizedAccessException || e is SecurityException ||
                e is ArgumentException || e is NotSupportedException;
        }

        private string Resolve(string leaf)
        {
            if (directory == null || string.IsNullOrEmpty(leaf) || Path.GetFileName(leaf) != leaf) return null;
            for (var entry = new DirectoryInfo(directory); entry != null; entry = entry.Parent)
                if (entry.Exists && (entry.Attributes & FileAttributes.ReparsePoint) != 0) return null;
            var file = new FileInfo(Path.Combine(directory, leaf));
            if (file.Exists && (file.Attributes & FileAttributes.ReparsePoint) != 0) return null;
            return file.FullName;
        }

        internal string Read(string leaf)
        {
            FileRead ignored;
            return Read(leaf, out ignored);
        }

        internal string Read(string leaf, out FileRead result)
        {
            result = FileRead.Unavailable;
            try
            {
                string path = Resolve(leaf);
                if (path == null) return null;
                using (var stream = File.OpenRead(path))
                {
                    if (stream.Length > Limit) { result = FileRead.Damaged; return null; }
                    using (var input = new StreamReader(stream, Utf8, false))
                    {
                        string text = input.ReadToEnd();
                        result = FileRead.Valid;
                        return text;
                    }
                }
            }
            catch (FileNotFoundException) { result = FileRead.Missing; }
            catch (DirectoryNotFoundException) { result = FileRead.Missing; }
            catch (DecoderFallbackException) { result = FileRead.Damaged; }
            catch (Exception e) { if (!Unavailable(e)) throw; result = FileRead.Unavailable; }
            return null;
        }

        internal bool Write(string leaf, string text)
        {
            string pending = null;
            try
            {
                string path = Resolve(leaf);
                if (path == null || Utf8.GetByteCount(text) > Limit) return false;
                Directory.CreateDirectory(directory);
                string temp = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    pending = temp;
                    using (var output = new StreamWriter(stream, Utf8)) output.Write(text);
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
