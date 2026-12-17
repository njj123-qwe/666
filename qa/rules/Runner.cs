using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace OffDuty.Rules.Tests
{
    internal static class Check
    {
        public static void Eq<T>(T expected, T actual, string context = "",
            [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception(string.Format("{0}({1}) {2} expected {3}, got {4}",
                    file, line, context, expected, actual));
        }
    }

    internal static class Runner
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            string requested = args.Length == 0 ? "All" : args[0];
            var cases = typeof(Runner).Assembly.GetTypes()
                .Where(t => t.Name.EndsWith("Case", StringComparison.Ordinal))
                .Where(t => requested == "All" || t.Name == requested + "Case")
                .OrderBy(t => t.Name, StringComparer.Ordinal).ToArray();
            if (cases.Length == 0)
            {
                Console.Error.WriteLine("No test case found for " + requested);
                return 2;
            }

            int failed = 0;
            foreach (var test in cases)
            {
                string name = test.Name.Substring(0, test.Name.Length - "Case".Length);
                try
                {
                    var run = test.GetMethod("Run",
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                        null, Type.EmptyTypes, null);
                    if (run == null || run.ReturnType != typeof(void))
                        throw new InvalidOperationException("Expected static void Run()");
                    run.Invoke(null, null);
                    Console.WriteLine("PASS " + name);
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("FAIL {0} {1}", name, ex.GetBaseException());
                    failed++;
                }
            }
            return failed == 0 ? 0 : 1;
        }
    }
}
