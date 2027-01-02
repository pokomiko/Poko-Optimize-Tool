// Adapted from AvatarTuner (Copyright (c) 2026 Awake Ngine XE, MIT License)
// for Poko Optimized Tool.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace PokoOptimizedTool.OfflineTests
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            // the names of tests and texts of the window have letters that not every console shows by itself
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            var filter = "";
            var group = "";
            var jsonPath = "";
            var junitPath = "";
            var reachPath = "";
            var outcomesPath = "";
            int part = 0, parts = 1, shard = 1, shards = 1, parallel = 1;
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
                        jsonPath = Path.GetFullPath(args[++i]);
                        break;
                    case "--junit":
                        if (i + 1 >= args.Length) return BadArg("--junit requires a file path");
                        junitPath = Path.GetFullPath(args[++i]);
                        break;
                    case "--reach":
                        if (i + 1 >= args.Length) return BadArg("--reach requires a file path");
                        reachPath = Path.GetFullPath(args[++i]);
                        break;
                    case "--outcomes":
                        if (i + 1 >= args.Length) return BadArg("--outcomes requires a file path");
                        outcomesPath = Path.GetFullPath(args[++i]);
                        break;
                    case "--part":
                        var of = i + 1 < args.Length ? args[++i].Split('/') : new string[0];
                        if (of.Length != 2 || !int.TryParse(of[0], out part) || !int.TryParse(of[1], out parts) || part < 0 || part >= parts) return BadArg("--part requires a value like 0/4");
                        break;
                    case "--shard":
                        var share = i + 1 < args.Length ? args[++i].Split('/') : new string[0];
                        if (share.Length != 2 || !int.TryParse(share[0], out shard) || !int.TryParse(share[1], out shards) || shard < 1 || shard > shards) return BadArg("--shard requires a value like 1/4");
                        break;
                    case "--parallel":
                        if (i + 1 >= args.Length || !int.TryParse(args[++i], out parallel) || parallel < 0 || parallel > 64) return BadArg("--parallel requires a number, and 0 stands for the computer");
                        if (parallel == 0) parallel = Math.Min(8, Environment.ProcessorCount);
                        break;
                    case "--trace":
                        // also shows errors that the tool catches, like a part of Unity that the tests do not have yet
                        AppDomain.CurrentDomain.FirstChanceException += (_, e) => { if (!(e.Exception is TargetInvocationException)) Console.WriteLine("    ! " + e.Exception.GetType().Name + ": " + e.Exception.Message + "\n" + new System.Diagnostics.StackTrace(1, true)); };
                        break;
                    case "--list":
                        listOnly = true;
                        break;
                    case "--help":
                    case "-h":
                        Console.WriteLine("Poko Optimized Tool offline test runner");
                        Console.WriteLine();
                        Console.WriteLine("  --filter <text>   run only tests matching <text>; a | stands between several texts");
                        Console.WriteLine("  --group <name>    run only tests in group <name>");
                        Console.WriteLine("  --json <path>     write machine-readable JSON results");
                        Console.WriteLine("  --junit <path>    write JUnit XML results");
                        Console.WriteLine("  --reach <path>    write which functions of the tool were called");
                        Console.WriteLine("  --parallel <n>    share the tests between n processes, 0 lets the computer decide");
                        Console.WriteLine("  --shard <k/n>     run only the tests of computer k of n, beginning with 1; --parallel shares those between processes");
                        Console.WriteLine("  --part <k/n>      run only every n-th test, beginning with number k");
                        Console.WriteLine("  --trace           show every error with its place, also those that are caught");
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
            // every process of --parallel gets this option as well, so all of them count the same tests
            if (shards > 1) { tests = tests.Where((_, n) => n % shards == shard - 1).ToList(); Console.WriteLine($"Shard {shard} of {shards}: {tests.Count} test(s)."); }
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

            var summary = parallel > 1 ? Processes.Run(tests, args, parallel, reachPath) : TestRunner.Run(tests, filter, group, part, parts);
            var matched = summary.Passed + summary.Failed + summary.Skipped;

            if (!string.IsNullOrEmpty(jsonPath)) TestRunner.WriteJson(jsonPath, summary, PokoInfo.Version);
            if (!string.IsNullOrEmpty(junitPath)) TestRunner.WriteJUnit(junitPath, summary);
            if (!string.IsNullOrEmpty(reachPath) && parallel == 1) Reach.Write(reachPath);
            if (!string.IsNullOrEmpty(outcomesPath)) Processes.Write(outcomesPath, summary);

            Console.WriteLine();
            Console.WriteLine(
                $"Result: {summary.Passed} passed, {summary.Failed} failed, {summary.Skipped} skipped, " +
                $"{summary.Filtered} filtered ({summary.TotalMs:0.0} ms).");

            if (matched == 0 && outcomesPath.Length == 0)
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
