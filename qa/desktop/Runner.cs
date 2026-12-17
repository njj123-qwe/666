using System;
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
                foreach (var type in typeof(Runner).Assembly.GetTypes()
                    .Where(t => t.Namespace == typeof(Runner).Namespace && t.Name.EndsWith("Case", StringComparison.Ordinal)
                        && t != typeof(PackCase)).OrderBy(t => t.Name, StringComparer.Ordinal))
                {
                    if (wanted != "All" && wanted + "Case" != type.Name) continue;
                    Console.WriteLine("RUN " + type.Name);
                    type.GetMethod("Run", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
                    ++passed;
                }
                Check.That(passed > 0, "Unknown desktop case " + wanted);
                Console.WriteLine("PASS desktop " + passed + " case(s). Output " + Environment.CurrentDirectory);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.GetBaseException()); return 1; }
        }
    }
}
