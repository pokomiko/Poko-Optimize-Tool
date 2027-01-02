using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace PokoOptimizedTool.OfflineTests
{
    /// <summary>Keeps docs~/BUGS.md complete: every fix has a test, and every test that is named there exists.</summary>
    [TestGroup("Bug list")]
    public static class BugListTests
    {
        static string Read(params string[] way) => File.ReadAllText(Path.Combine(new[] { RepoLayout.Root }.Concat(way).ToArray()));

        /// <summary>Rows with the heading they stand below.</summary>
        static List<(string version, string what, string tests)> Rows()
        {
            var rows = new List<(string, string, string)>(); var version = "";
            foreach (var l in Read("docs~", "BUGS.md").Split('\n').Select(l => l.Trim()))
            {
                if (l.StartsWith("## ")) { version = l.Substring(3); continue; }
                var cells = l.Split('|').Select(c => c.Trim()).ToArray();
                if (cells.Length == 4 && cells[1].Length > 0 && !cells[1].StartsWith("---") && cells[2] != "Tests") rows.Add((version, cells[1], cells[2]));
            }
            return rows;
        }

        [Test("Every \"Fixed\" line of the changelog has a row in docs~/BUGS.md, and every row of a version is in the changelog")]
        public static void EveryFixIsListed()
        {
            var rows = Rows(); var version = ""; var missing = new List<string>(); var found = new HashSet<(string, string, string)>(); var fixes = 0;
            foreach (var l in Read("CHANGELOG.md").Split('\n').Select(l => l.Trim()))
            {
                if (l.StartsWith("## ")) version = l.Substring(3).Split(' ')[0];
                if (!l.StartsWith("- Fixed: ")) continue;
                fixes++; var text = l.Substring(9).Replace('|', '/');
                var row = rows.FirstOrDefault(r => r.version == version && text.StartsWith(r.what.EndsWith(" ...") ? r.what.Substring(0, r.what.Length - 4) : r.what, StringComparison.Ordinal));
                if (row.what == null) missing.Add(version + ": " + text); else found.Add(row);
            }
            Assert.IsTrue(fixes > 80, "the changelog was read: " + fixes);
            Assert.AreEqual("", string.Join("\n", missing), "fixes without a row in docs~/BUGS.md");
            Assert.AreEqual("", string.Join("\n", rows.Where(r => char.IsDigit(r.version[0]) && !found.Contains(r)).Select(r => r.version + ": " + r.what)), "rows that are not in the changelog");
        }

        [Test("Every test that docs~/BUGS.md names exists and is not skipped, and a row without one says why")]
        public static void EveryNamedTestExists()
        {
            var tests = new HashSet<string>();
            foreach (var file in Directory.GetFiles(Path.Combine(RepoLayout.Root, "Tests~"), "*.cs", SearchOption.AllDirectories).Where(f => !f.Replace('\\', '/').Contains("/bin/") && !f.Replace('\\', '/').Contains("/obj/")))
            {
                var code = File.ReadAllText(file); var name = "";
                foreach (Match m in Regex.Matches(code, @"\bclass\s+(?<class>\w+Tests)\b|\[Test\((?<rest>[^\n]*)\n?\s*(?<skip>\[Skip)?[^\n]*?\bvoid\s+(?<test>\w+)\s*\(|\[Test\([^\n]*\bvoid\s+(?<test>\w+)\s*\("))
                    if (m.Groups["class"].Success) name = m.Groups["class"].Value; else if (!m.Groups["skip"].Success) tests.Add(name + "." + m.Groups["test"].Value);
            }
            var wrong = new List<string>();
            foreach (var r in Rows())
            {
                var named = Regex.Matches(r.tests, "`([^`]+)`").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
                if (named.Length == 0 && !Regex.IsMatch(r.tests, "^Not tested: .{10,}")) wrong.Add(r.what + ": no test and no reason");
                wrong.AddRange(named.Where(n => !tests.Contains(n)).Select(n => r.what + ": there is no test " + n));
            }
            Assert.IsTrue(tests.Count > 300, "tests were found: " + tests.Count);
            Assert.AreEqual("", string.Join("\n", wrong), "docs~/BUGS.md");
        }
    }
}
