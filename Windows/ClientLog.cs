using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace OffDuty.Desktop
{
    // Lightweight crash and runtime diagnostics under %LOCALAPPDATA%\OffDuty\logs\.
    // Never throws back into rendering or shutdown paths.
    internal static class ClientLog
    {
        private static readonly object Gate = new object();
        private static readonly HashSet<string> Warned = new HashSet<string>(StringComparer.Ordinal);
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        internal static volatile string LastGpuInfo;
        internal static string LogDirectoryOverride;
        internal static bool StrictAssertions =
#if OFFDUTY_APPLICATION
            false;
#else
            true;
#endif

        internal static string LogDirectory()
        {
            if (!string.IsNullOrEmpty(LogDirectoryOverride)) return LogDirectoryOverride;
            try
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrWhiteSpace(local)) return null;
                return Path.Combine(local, "OffDuty", "logs");
            }
            catch { return null; }
        }

        private static string VersionString()
        {
            try
            {
                var asm = typeof(ClientLog).Assembly;
                var info = Attribute.GetCustomAttribute(asm, typeof(AssemblyInformationalVersionAttribute))
                    as AssemblyInformationalVersionAttribute;
                var name = asm.GetName();
                string ver = name != null && name.Version != null ? name.Version.ToString() : "unknown";
                return info != null && !string.IsNullOrEmpty(info.InformationalVersion)
                    ? info.InformationalVersion + " (" + ver + ")"
                    : ver;
            }
            catch { return "unknown"; }
        }

        internal static string WriteCrash(Exception error, string stage)
        {
            string dir = LogDirectory();
            if (string.IsNullOrEmpty(dir)) return null;
            try
            {
                Directory.CreateDirectory(dir);
                var now = DateTime.Now;
                string stamp = now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
                string path = Path.Combine(dir, "crash-" + stamp + ".txt");
                if (File.Exists(path))
                    path = Path.Combine(dir, "crash-" + stamp + "-" + now.Millisecond.ToString("000", CultureInfo.InvariantCulture) + ".txt");
                var sb = new StringBuilder();
                sb.AppendLine("OffDuty Crash Report");
                sb.AppendLine("LocalTime: " + now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture));
                sb.AppendLine("UtcTime:   " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
                sb.AppendLine("Stage:     " + (stage ?? "unknown"));
                sb.AppendLine("Version:   " + VersionString());
                sb.AppendLine("OS:        " + Environment.OSVersion + (Environment.Is64BitOperatingSystem ? " (x64 OS)" : " (x86 OS)")
                    + (Environment.Is64BitProcess ? " [x64 proc]" : " [x86 proc]"));
                sb.AppendLine("CLR:       " + Environment.Version);
                sb.AppendLine("GPU/GL:    " + (string.IsNullOrEmpty(LastGpuInfo) ? "(unavailable)" : LastGpuInfo));
                sb.AppendLine();
                sb.AppendLine(error == null ? "(null exception)" : error.ToString());
                File.WriteAllText(path, sb.ToString(), Utf8);
                return path;
            }
            catch { return null; }
        }

        internal static void WarnOnce(string key, string message)
        {
            if (string.IsNullOrEmpty(key)) return;
            lock (Gate)
            {
                if (!Warned.Add(key)) return;
            }
            string dir = LogDirectory();
            if (string.IsNullOrEmpty(dir)) return;
            try
            {
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "runtime-" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log");
                string line = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)
                    + " [" + key + "] " + message + Environment.NewLine;
                lock (Gate)
                {
                    File.AppendAllText(file, line, Utf8);
                }
            }
            catch { }
        }

        internal static void ResetWarnings()
        {
            lock (Gate) Warned.Clear();
        }
    }
}
