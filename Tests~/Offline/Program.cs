// Adapted from AvatarTuner (Copyright (c) 2026 Awake Ngine XE, MIT License)
// for Poko Optimized Tool.
using System;
using System.Globalization;
using System.Reflection;

namespace PokoOptimizedTool.OfflineTests
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            var filter = "";
            var group = "";
            var jsonPath = "";
            var junitPath = "";
            var listOnly = false;

            for (var i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--filter":
                        if (i + 1 >= args.Length) return BadArg("--filter requires a value");
                        filter = args[++i];
                        break;
                    case "--group":
                        if (i + 1 >= args.Length) return BadArg("--group requires a value");
                        group = args[++i];
                        break;
                    case "--json":
                        if (i + 1 >= args.Length) return BadArg("--json requires a file path");
                        jsonPath = args[++i];
                        break;
                    case "--junit":
                        if (i + 1 >= args.Length) return BadArg("--junit requires a file path");
                        junitPath = args[++i];
                        break;
                    case "--list":
                        listOnly = true;
                        break;
                    case "--help":
                    case "-h":
                        Console.WriteLine("Poko Optimized Tool offline test runner");
                        Console.WriteLine();
                        Console.WriteLine("  --filter <text>   run only tests matching <text>");
                        Console.WriteLine("  --group <name>    run only tests in group <name>");
                        Console.WriteLine("  --json <path>     write machine-readable JSON results");
                        Console.WriteLine("  --junit <path>    write JUnit XML results");
                        Console.WriteLine("  --list            list discovered tests and exit");
                        Console.WriteLine("  --help            show this help");
                        return 0;
                    default:
                        return BadArg("unknown option: " + args[i]);
                }
            }

            var tests = TestRunner.Discover(Assembly.GetExecutingAssembly());
            Console.WriteLine("Poko Optimized Tool v" + PokoInfo.Version + " - " + Assembly.GetExecutingAssembly().GetName().Name);
            Console.WriteLine("Runtime: " + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
            Console.WriteLine("Discovered " + tests.Count.ToString(CultureInfo.InvariantCulture) + " test(s).");
            Console.WriteLine();

            if (tests.Count == 0)
            {
                Console.Error.WriteLine("error: zero tests were discovered.");
                return 2;
            }

            if (listOnly)
            {
                foreach (var t in tests)
                    Console.WriteLine($"  [{t.Group}] {t.FullName}");
                return 0;
            }

            var summary = TestRunner.Run(tests, filter, group);
            var matched = summary.Passed + summary.Failed + summary.Skipped;

            if (!string.IsNullOrEmpty(jsonPath)) TestRunner.WriteJson(jsonPath, summary, PokoInfo.Version);
            if (!string.IsNullOrEmpty(junitPath)) TestRunner.WriteJUnit(junitPath, summary);

            Console.WriteLine();
            Console.WriteLine(
                $"Result: {summary.Passed} passed, {summary.Failed} failed, {summary.Skipped} skipped, " +
                $"{summary.Filtered} filtered ({summary.TotalMs:0.0} ms).");

            if (matched == 0)
            {
                Console.Error.WriteLine("error: no tests matched the requested filter/group.");
                return 2;
            }

            return summary.Failed == 0 ? 0 : 1;
        }

        private static int BadArg(string message)
        {
            Console.Error.WriteLine("error: " + message);
            return 2;
        }
    }
}
