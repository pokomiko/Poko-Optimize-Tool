using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace PokoOptimizedTool.OfflineTests
{
    /// <summary>
    /// Shares the tests between several processes. Unity has one scene, one console and one project for everything, and so have the replacements of these tests.
    /// That is why two tests can not run at the same time in one process.
    /// </summary>
    static class Processes
    {
        public static TestRunSummary Run(IList<TestCase> tests, string[] args, int count, string reachPath)
        {
            var folder = Path.Combine(Path.GetTempPath(), "poko-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var time = Stopwatch.StartNew();
                // the files with results are written here from all parts
                var rest = new List<string>();
                for (var i = 0; i < args.Length; i++) if (args[i] == "--json" || args[i] == "--junit" || args[i] == "--reach" || args[i] == "--parallel" || args[i] == "--outcomes") i++; else rest.Add(args[i]);
                var running = Enumerable.Range(0, count).Select(k => Start(rest.Concat(new[] { "--part", k + "/" + count, "--outcomes", Path.Combine(folder, k + ".txt") }).Concat(reachPath.Length > 0 ? new[] { "--reach", Path.Combine(folder, k + ".reach") } : new string[0]))).ToArray();
                var summary = new TestRunSummary { Discovered = tests.Count };
                for (var k = 0; k < count; k++)
                {
                    var said = running[k].said.Result;
                    running[k].process.WaitForExit();
                    foreach (var l in said.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.StartsWith("  ", StringComparison.Ordinal) && !l.StartsWith("  PASS", StringComparison.Ordinal))) Console.WriteLine(l);
                    var file = Path.Combine(folder, k + ".txt");
                    if (File.Exists(file)) Read(file, tests, summary);
                    else
                    {
                        // it has ended in the middle of a test. That must never look like a success
                        Console.WriteLine(said + running[k].wrong.Result);
                        summary.Failed++;
                        summary.Outcomes.Add(new TestOutcome { Case = tests[0], Status = "failed", Message = "Process " + k + " ended with " + running[k].process.ExitCode + " before its last test." });
                    }
                }
                summary.Outcomes.Sort((a, b) => tests.IndexOf(a.Case).CompareTo(tests.IndexOf(b.Case)));
                summary.Filtered = tests.Count - summary.Outcomes.Count;
                summary.TotalMs = time.Elapsed.TotalMilliseconds;
                foreach (var g in summary.Outcomes.GroupBy(o => o.Case.Group)) Console.WriteLine($"  {g.Count(o => o.Status == "passed"),4} of {g.Count(),-4} {g.Key} ({g.Sum(o => o.DurationMs) / 1000:0.0} s)");
                if (reachPath.Length > 0)
                {
                    // a function is called when any of the processes has called it
                    var all = Directory.GetFiles(folder, "*.reach").SelectMany(File.ReadAllLines).GroupBy(l => l.Substring(2)).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Max(l => l[0]) + " " + g.Key);
                    Directory.CreateDirectory(Path.GetDirectoryName(reachPath));
                    File.WriteAllLines(reachPath, all);
                }
                return summary;
            }
            finally { try { Directory.Delete(folder, true); } catch (IOException) { } }
        }

        static (Process process, System.Threading.Tasks.Task<string> said, System.Threading.Tasks.Task<string> wrong) Start(IEnumerable<string> args)
        {
            var me = Environment.ProcessPath;
            var info = new ProcessStartInfo(me) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = new UTF8Encoding(false), StandardErrorEncoding = new UTF8Encoding(false) };
            if (Path.GetFileNameWithoutExtension(me).Equals("dotnet", StringComparison.OrdinalIgnoreCase)) { info.ArgumentList.Add("exec"); info.ArgumentList.Add(Assembly.GetExecutingAssembly().Location); }
            foreach (var a in args) info.ArgumentList.Add(a);
            var p = Process.Start(info);
            return (p, p.StandardOutput.ReadToEndAsync(), p.StandardError.ReadToEndAsync());
        }

        public static void Write(string path, TestRunSummary summary) => File.WriteAllLines(path, summary.Outcomes.Select(o => o.Case.FullName + "\t" + o.Status + "\t" + o.DurationMs.ToString("R", CultureInfo.InvariantCulture) + "\t" + Convert.ToBase64String(Encoding.UTF8.GetBytes(o.Message ?? ""))));

        static void Read(string path, IList<TestCase> tests, TestRunSummary summary)
        {
            foreach (var l in File.ReadAllLines(path).Select(l => l.Split('\t')))
            {
                summary.Outcomes.Add(new TestOutcome { Case = tests.First(t => t.FullName == l[0]), Status = l[1], DurationMs = double.Parse(l[2], CultureInfo.InvariantCulture), Message = Encoding.UTF8.GetString(Convert.FromBase64String(l[3])) });
                if (l[1] == "passed") summary.Passed++; else if (l[1] == "failed") summary.Failed++; else summary.Skipped++;
            }
        }
    }
}
