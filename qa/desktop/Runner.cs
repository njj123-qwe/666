using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace OffDuty.Desktop.Tests
{
    internal static class Runner
    {
        [STAThread]
        public static int Main(string[] args)
        {
            try
            {
                if (args.Length > 0 && args[0] == "--lan-guest")
                    return C1ProcessCase.Guest(args);
                var wanted = args.Length == 0 ? "All" : args[0];
                int passed = 0;
                var failed = new List<string>();
                foreach (var type in typeof(Runner).Assembly.GetTypes()
                    .Where(t => t.Namespace == typeof(Runner).Namespace && t.Name.EndsWith("Case", StringComparison.Ordinal)
                        && t != typeof(PackCase)).OrderBy(t => t.Name, StringComparer.Ordinal))
                {
                    if (wanted != "All" && wanted + "Case" != type.Name) continue;
                    Console.WriteLine("RUN " + type.Name);
                    var started = DateTime.UtcNow;
                    try
                    {
                        type.GetMethod("Run", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
                        ++passed;
                        Console.WriteLine("PASS " + type.Name + " (" + (DateTime.UtcNow - started).TotalSeconds.ToString("0.0") + " s)");
                    }
                    catch (Exception ex)
                    {
                        failed.Add(type.Name);
                        var inner = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                        Console.WriteLine("FAIL " + type.Name + ": " + inner.Message);
                        Console.Error.WriteLine("FAIL " + type.Name + Environment.NewLine + inner);
                    }
                    finally
                    {
                        // A failing case may leave windows or GL contexts behind; keep later cases isolated.
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                    }
                }
                Check.That(passed + failed.Count > 0, "Unknown desktop case " + wanted);
                if (failed.Count > 0)
                {
                    Console.WriteLine("FAIL desktop " + failed.Count + " of " + (passed + failed.Count) + " case(s): "
                        + string.Join(", ", failed.ToArray()) + ". Output " + Environment.CurrentDirectory);
                    return 1;
                }
                Console.WriteLine("PASS desktop " + passed + " case(s). Output " + Environment.CurrentDirectory);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.GetBaseException()); return 1; }
        }
    }
}
