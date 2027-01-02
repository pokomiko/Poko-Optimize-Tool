// Adapted from AvatarTuner (Copyright (c) 2026 Awake Ngine XE, MIT License)
// for Poko Optimized Tool.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security;
using System.Text;

namespace PokoOptimizedTool.OfflineTests
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class TestAttribute : Attribute
    {
        public string Description { get; }
        public TestAttribute(string description = "") { Description = description ?? ""; }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public sealed class TestGroupAttribute : Attribute
    {
        public string Name { get; }
        public TestGroupAttribute(string name) { Name = name ?? "General"; }
    }

    /// <summary>A static method that puts back what tests of this assembly can change for each other. Runs before every test.</summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class BeforeEachAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class SkipAttribute : Attribute
    {
        public string Reason { get; }
        public SkipAttribute(string reason) { Reason = reason ?? "skipped"; }
    }

    public sealed class AssertionException : Exception
    {
        public AssertionException(string message) : base(message) { }
    }

    public sealed class SkipException : Exception
    {
        public SkipException(string reason) : base(reason) { }
    }

    /// <summary>Dependency-free assertion helpers for offline testing (zero NuGet references).</summary>
    public static class Assert
    {
        public static void IsTrue(bool condition, string message)
        {
            if (!condition) throw new AssertionException("Expected true: " + message);
        }

        public static void IsFalse(bool condition, string message)
        {
            if (condition) throw new AssertionException("Expected false: " + message);
        }

        public static void AreEqual(object expected, object actual, string message)
        {
            if (!Equals(expected, actual) && !NumericallyEqual(expected, actual))
                throw new AssertionException(message + "\n  expected: " + Render(expected) + "\n  actual:   " + Render(actual));
        }

        public static void AreNotEqual(object unexpected, object actual, string message)
        {
            if (Equals(unexpected, actual) || NumericallyEqual(unexpected, actual))
                throw new AssertionException(message + "\n  did not expect: " + Render(actual));
        }

        public static void AreEqualIgnoreCase(string expected, string actual, string message)
        {
            if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
                throw new AssertionException(message + "\n  expected (ignore case): " + Render(expected) + "\n  actual:                 " + Render(actual));
        }

        public static void AreClose(double expected, double actual, double tolerance, string message)
        {
            if (double.IsNaN(actual) || double.IsInfinity(actual) || Math.Abs(expected - actual) > tolerance)
                throw new AssertionException(
                    message + "\n  expected: " + expected.ToString("G9", CultureInfo.InvariantCulture) +
                    " +/- " + tolerance.ToString("G9", CultureInfo.InvariantCulture) +
                    "\n  actual:   " + actual.ToString("G9", CultureInfo.InvariantCulture));
        }

        public static void IsNull(object value, string message)
        {
            if (value != null) throw new AssertionException(message + "\n  expected null but got: " + Render(value));
        }

        public static void IsNotNull(object value, string message)
        {
            if (value == null) throw new AssertionException(message + "\n  expected non-null value");
        }

        public static void IsGreater(double minimum, double actual, string message)
        {
            if (!(actual > minimum))
                throw new AssertionException(message + "\n  expected > " + minimum.ToString(CultureInfo.InvariantCulture) + "\n  actual:     " + actual.ToString(CultureInfo.InvariantCulture));
        }

        public static void IsLess(double maximum, double actual, string message)
        {
            if (!(actual < maximum))
                throw new AssertionException(message + "\n  expected < " + maximum.ToString(CultureInfo.InvariantCulture) + "\n  actual:     " + actual.ToString(CultureInfo.InvariantCulture));
        }

        public static void Contains(string needle, string haystack, string message)
        {
            if (haystack == null || haystack.IndexOf(needle, StringComparison.Ordinal) < 0)
                throw new AssertionException(message + "\n  expected to contain: " + Render(needle) + "\n  in: " + Render(haystack));
        }

        public static void DoesNotContain(string needle, string haystack, string message)
        {
            if (haystack != null && haystack.IndexOf(needle, StringComparison.Ordinal) >= 0)
                throw new AssertionException(message + "\n  did not expect to contain: " + Render(needle) + "\n  in: " + Render(haystack));
        }

        public static void SequenceEqual<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual, string message)
        {
            if (expected == null && actual == null) return;
            if (expected == null || actual == null)
                throw new AssertionException(message + "\n  expected: " + Render(expected) + "\n  actual:   " + Render(actual));
            if (expected.Count != actual.Count)
                throw new AssertionException(message + "\n  expected length: " + expected.Count + "\n  actual length:   " + actual.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                if (!EqualityComparer<T>.Default.Equals(expected[i], actual[i]))
                    throw new AssertionException(message + " (index " + i + ")\n  expected: " + Render(expected[i]) + "\n  actual:   " + Render(actual[i]));
            }
        }

        public static void Throws<TException>(Action action, string message) where TException : Exception
        {
            try { action(); }
            catch (TException) { return; }
            catch (Exception ex)
            {
                throw new AssertionException(message + "\n  expected " + typeof(TException).Name + " but got " + ex.GetType().Name + ": " + ex.Message);
            }
            throw new AssertionException(message + "\n  expected " + typeof(TException).Name + " but nothing was thrown");
        }

        public static void DoesNotThrow(Action action, string message)
        {
            try { action(); }
            catch (Exception ex)
            {
                throw new AssertionException(message + "\n  unexpected " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        public static void Fail(string message) => throw new AssertionException(message);
        public static void Skip(string reason) => throw new SkipException(reason);

        private static bool NumericallyEqual(object expected, object actual)
        {
            if (expected == null || actual == null || !IsNumeric(expected) || !IsNumeric(actual)) return false;
            try
            {
                return Convert.ToDecimal(expected, CultureInfo.InvariantCulture) == Convert.ToDecimal(actual, CultureInfo.InvariantCulture);
            }
            catch { return false; }
        }

        private static bool IsNumeric(object v) =>
            v is sbyte || v is byte || v is short || v is ushort ||
            v is int || v is uint || v is long || v is ulong ||
            v is float || v is double || v is decimal;

        private static string Render(object value)
        {
            if (value == null) return "<null>";
            if (value is string s) return "\"" + s + "\"";
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }

    public sealed class TestCase
    {
        public MethodInfo Method;
        public Type DeclaringType;
        public string Group;
        public string Description;
        public string SkipReason;
        public string FullName => DeclaringType.Name + "." + Method.Name;
    }

    public sealed class TestOutcome
    {
        public TestCase Case;
        public string Status; // passed | failed | skipped | filtered
        public double DurationMs;
        public string Message = "";
    }

    public sealed class TestRunSummary
    {
        public int Discovered;
        public int Passed;
        public int Failed;
        public int Skipped;
        public int Filtered;
        public double TotalMs;
        public readonly List<TestOutcome> Outcomes = new List<TestOutcome>();
    }

    public static class TestRunner
    {
        public static List<TestCase> Discover(Assembly assembly)
        {
            var results = new List<TestCase>();
            foreach (var type in assembly.GetTypes())
            {
                if (type.IsAbstract && !type.IsSealed) continue;
                var typeGroup = (TestGroupAttribute)Attribute.GetCustomAttribute(type, typeof(TestGroupAttribute));
                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    var attr = (TestAttribute)Attribute.GetCustomAttribute(method, typeof(TestAttribute));
                    if (attr == null || method.GetParameters().Length != 0) continue;
                    var methodGroup = (TestGroupAttribute)Attribute.GetCustomAttribute(method, typeof(TestGroupAttribute));
                    var skip = (SkipAttribute)Attribute.GetCustomAttribute(method, typeof(SkipAttribute));
                    results.Add(new TestCase
                    {
                        Method = method,
                        DeclaringType = type,
                        Group = methodGroup?.Name ?? typeGroup?.Name ?? "General",
                        Description = attr.Description,
                        SkipReason = skip?.Reason
                    });
                }
            }
            results.Sort((a, b) =>
            {
                var g = string.CompareOrdinal(a.Group, b.Group);
                if (g != 0) return g;
                var t = string.CompareOrdinal(a.DeclaringType.FullName, b.DeclaringType.FullName);
                return t != 0 ? t : string.CompareOrdinal(a.Method.Name, b.Method.Name);
            });
            return results;
        }

        public static TestRunSummary Run(IList<TestCase> tests, string filter, string group, int part = 0, int parts = 1)
        {
            var number = 0;
            var summary = new TestRunSummary { Discovered = tests.Count };
            var total = Stopwatch.StartNew();
            var failures = new List<TestOutcome>();
            var before = typeof(TestRunner).Assembly.GetTypes().SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)).Where(m => m.IsDefined(typeof(BeforeEachAttribute), false)).ToArray();

            foreach (var test in tests)
            {
                if (!string.IsNullOrEmpty(group) && !string.Equals(test.Group, group, StringComparison.OrdinalIgnoreCase))
                {
                    summary.Filtered++;
                    continue;
                }
                if (!string.IsNullOrEmpty(filter) &&
                    filter.Split('|').All(f => test.FullName.IndexOf(f, StringComparison.OrdinalIgnoreCase) < 0 &&
                    test.Group.IndexOf(f, StringComparison.OrdinalIgnoreCase) < 0 &&
                    test.Description.IndexOf(f, StringComparison.OrdinalIgnoreCase) < 0))
                {
                    summary.Filtered++;
                    continue;
                }

                // another process runs the other ones
                if (number++ % parts != part) continue;

                if (test.SkipReason != null)
                {
                    summary.Skipped++;
                    summary.Outcomes.Add(new TestOutcome { Case = test, Status = "skipped", Message = test.SkipReason });
                    Console.WriteLine($"  SKIP [{test.Group}] {test.FullName} ({test.SkipReason})");
                    continue;
                }

                foreach (var m in before) m.Invoke(null, null);
                var sw = Stopwatch.StartNew();
                object instance = test.Method.IsStatic ? null : Activator.CreateInstance(test.DeclaringType);
                try
                {
                    test.Method.Invoke(instance, null);
                    sw.Stop();
                    summary.Passed++;
                    summary.Outcomes.Add(new TestOutcome { Case = test, Status = "passed", DurationMs = sw.Elapsed.TotalMilliseconds });
                    Console.WriteLine($"  PASS [{test.Group}] {test.FullName} ({sw.Elapsed.TotalMilliseconds:0.0} ms)");
                }
                catch (TargetInvocationException wrapper)
                {
                    sw.Stop();
                    var inner = wrapper.InnerException ?? wrapper;
                    if (inner is SkipException skipEx)
                    {
                        summary.Skipped++;
                        summary.Outcomes.Add(new TestOutcome { Case = test, Status = "skipped", DurationMs = sw.Elapsed.TotalMilliseconds, Message = skipEx.Message });
                        Console.WriteLine($"  SKIP [{test.Group}] {test.FullName} ({skipEx.Message})");
                    }
                    else
                    {
                        var outcome = new TestOutcome { Case = test, Status = "failed", DurationMs = sw.Elapsed.TotalMilliseconds, Message = inner.Message };
                        summary.Failed++;
                        summary.Outcomes.Add(outcome);
                        failures.Add(outcome);
                        Console.WriteLine($"  FAIL [{test.Group}] {test.FullName}");
                        Console.WriteLine("       " + inner.Message.Replace("\n", "\n       "));
                    }
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    var outcome = new TestOutcome { Case = test, Status = "failed", DurationMs = sw.Elapsed.TotalMilliseconds, Message = ex.Message };
                    summary.Failed++;
                    summary.Outcomes.Add(outcome);
                    failures.Add(outcome);
                    Console.WriteLine($"  FAIL [{test.Group}] {test.FullName}");
                    Console.WriteLine("       " + ex.Message.Replace("\n", "\n       "));
                }
            }

            total.Stop();
            summary.TotalMs = total.Elapsed.TotalMilliseconds;

            if (failures.Count > 0)
            {
                Console.WriteLine();
                Console.WriteLine("Failures:");
                for (var i = 0; i < failures.Count; i++)
                    Console.WriteLine($"  {i + 1}. [{failures[i].Case.Group}] {failures[i].Case.FullName}: {failures[i].Message}");
            }

            return summary;
        }

        private static string Suite => typeof(TestRunner).Assembly.GetName().Name;

        public static void WriteJson(string path, TestRunSummary summary, string suiteVersion)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"suite\": " + JsonStr(Suite) + ",\n");
            sb.Append("  \"version\": ").Append(JsonStr(suiteVersion)).Append(",\n");
            sb.Append("  \"runtime\": ").Append(JsonStr(System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription)).Append(",\n");
            sb.Append("  \"discovered\": ").Append(summary.Discovered).Append(",\n");
            sb.Append("  \"passed\": ").Append(summary.Passed).Append(",\n");
            sb.Append("  \"failed\": ").Append(summary.Failed).Append(",\n");
            sb.Append("  \"skipped\": ").Append(summary.Skipped).Append(",\n");
            sb.Append("  \"filtered\": ").Append(summary.Filtered).Append(",\n");
            sb.Append("  \"durationMs\": ").Append(summary.TotalMs.ToString("0.00", CultureInfo.InvariantCulture)).Append(",\n");

            sb.Append("  \"groups\": {\n");
            var groups = summary.Outcomes.GroupBy(o => o.Case.Group).OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
            for (var i = 0; i < groups.Count; i++)
            {
                var g = groups[i];
                sb.Append("    ").Append(JsonStr(g.Key)).Append(": { ")
                  .Append("\"passed\": ").Append(g.Count(x => x.Status == "passed")).Append(", ")
                  .Append("\"failed\": ").Append(g.Count(x => x.Status == "failed")).Append(", ")
                  .Append("\"skipped\": ").Append(g.Count(x => x.Status == "skipped")).Append(" }")
                  .Append(i + 1 < groups.Count ? "," : "").Append('\n');
            }
            sb.Append("  },\n");

            sb.Append("  \"tests\": [\n");
            for (var i = 0; i < summary.Outcomes.Count; i++)
            {
                var o = summary.Outcomes[i];
                sb.Append("    { \"group\": ").Append(JsonStr(o.Case.Group))
                  .Append(", \"name\": ").Append(JsonStr(o.Case.FullName))
                  .Append(", \"description\": ").Append(JsonStr(o.Case.Description))
                  .Append(", \"status\": ").Append(JsonStr(o.Status))
                  .Append(", \"durationMs\": ").Append(o.DurationMs.ToString("0.00", CultureInfo.InvariantCulture))
                  .Append(", \"message\": ").Append(JsonStr(o.Message))
                  .Append(" }").Append(i + 1 < summary.Outcomes.Count ? "," : "").Append('\n');
            }
            sb.Append("  ]\n}\n");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        public static void WriteJUnit(string path, TestRunSummary summary)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
            var executed = summary.Passed + summary.Failed + summary.Skipped;
            sb.Append($"<testsuite name=\"{Suite}\" tests=\"{executed}\" failures=\"{summary.Failed}\" skipped=\"{summary.Skipped}\" time=\"{(summary.TotalMs / 1000.0).ToString("0.000", CultureInfo.InvariantCulture)}\">\n");
            foreach (var o in summary.Outcomes)
            {
                var cls = SecurityElement.Escape(o.Case.Group + "." + o.Case.DeclaringType.Name);
                var name = SecurityElement.Escape(o.Case.Method.Name);
                var time = (o.DurationMs / 1000.0).ToString("0.000", CultureInfo.InvariantCulture);
                if (o.Status == "passed")
                    sb.Append($"  <testcase classname=\"{cls}\" name=\"{name}\" time=\"{time}\" />\n");
                else if (o.Status == "skipped")
                    sb.Append($"  <testcase classname=\"{cls}\" name=\"{name}\" time=\"{time}\"><skipped message=\"{SecurityElement.Escape(o.Message)}\" /></testcase>\n");
                else
                    sb.Append($"  <testcase classname=\"{cls}\" name=\"{name}\" time=\"{time}\"><failure message=\"{SecurityElement.Escape(o.Message)}\">{SecurityElement.Escape(o.Message)}</failure></testcase>\n");
            }
            sb.Append("</testsuite>\n");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static string JsonStr(string value)
        {
            if (value == null) return "null";
            var sb = new StringBuilder(value.Length + 2);
            sb.Append('"');
            foreach (var ch in value)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(ch);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }
    }

    public static class RepoLayout
    {
        public static string Root
        {
            get
            {
                var dir = new DirectoryInfo(AppContext.BaseDirectory);
                while (dir != null)
                {
                    if (File.Exists(Path.Combine(dir.FullName, "package.json")) &&
                        Directory.Exists(Path.Combine(dir.FullName, "Editor")) &&
                        Directory.Exists(Path.Combine(dir.FullName, "Runtime")))
                        return dir.FullName;
                    dir = dir.Parent;
                }
                throw new InvalidOperationException("Could not locate Poko Optimized Tool repository root from " + AppContext.BaseDirectory);
            }
        }
    }
}
