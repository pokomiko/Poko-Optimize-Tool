using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace PokoOptimizedTool.OfflineTests
{
    [TestGroup("Package")]
    public static class PackageAndMetadataTests
    {
        [Test("package.json, PokoInfo.Version, and CHANGELOG.md top entry agree")]
        public static void VersionIsConsistentAcrossSources()
        {
            var root = RepoLayout.Root;
            var pkgText = File.ReadAllText(Path.Combine(root, "package.json"));
            var match = Regex.Match(pkgText, "\"version\"\\s*:\\s*\"([^\"]+)\"");
            Assert.IsTrue(match.Success, "package.json declares version");
            var pkgVersion = match.Groups[1].Value;

            Assert.AreEqual(pkgVersion, PokoInfo.Version, "PokoInfo.Version matches package.json");

            var changelog = File.ReadAllText(Path.Combine(root, "CHANGELOG.md")).Replace("\r\n", "\n");
            Assert.IsTrue(
                Regex.IsMatch(changelog, @"^##\s+v?" + Regex.Escape(pkgVersion) + @"\b", RegexOptions.Multiline),
                "CHANGELOG.md contains heading for " + pkgVersion);
        }

        [Test("all shippable files and directories have unique valid 32-hex .meta GUIDs")]
        public static void AllShippableAssetsHaveUniqueMetaGuids()
        {
            var root = RepoLayout.Root;
            var guidRe = new Regex(@"^guid:\s*([0-9a-f]{32})\s*$", RegexOptions.Multiline);
            var seen = new Dictionary<string, string>(StringComparer.Ordinal);
            var checkedCount = 0;

            void CheckMeta(string fullPath)
            {
                var meta = fullPath + ".meta";
                var rel = Path.GetRelativePath(root, fullPath).Replace('\\', '/');
                Assert.IsTrue(File.Exists(meta), "missing .meta for " + rel);
                var m = guidRe.Match(File.ReadAllText(meta).Replace("\r\n", "\n"));
                Assert.IsTrue(m.Success, "invalid GUID in " + rel + ".meta");
                var guid = m.Groups[1].Value;
                Assert.IsFalse(seen.ContainsKey(guid), $"duplicate GUID {guid}: {seen.GetValueOrDefault(guid)} vs {rel}.meta");
                seen[guid] = rel + ".meta";
                checkedCount++;
            }

            foreach (var f in new[] { "package.json", "LICENSE.txt", "THIRD-PARTY-NOTICES.txt", "README.md", "CHANGELOG.md", "Icon.png" })
                CheckMeta(Path.Combine(root, f));

            foreach (var d in new[] { "Editor", "Runtime" })
            {
                var baseDir = Path.Combine(root, d);
                CheckMeta(baseDir);
                foreach (var entry in Directory.EnumerateFileSystemEntries(baseDir, "*", SearchOption.AllDirectories))
                {
                    if (entry.EndsWith(".meta", StringComparison.Ordinal)) continue;
                    CheckMeta(entry);
                }
            }

            Assert.IsGreater(50, checkedCount, "expected substantial asset count");
        }

        [Test("required license files and all four font OFL notices are present")]
        public static void RequiredLicensesAndFontsExist()
        {
            var root = RepoLayout.Root;
            foreach (var rel in new[]
            {
                "LICENSE.txt",
                "THIRD-PARTY-NOTICES.txt",
                "Editor/UI/Fonts/OFL-Jua.txt",
                "Editor/UI/Fonts/OFL-MPLUSRounded1c.txt",
                "Editor/UI/Fonts/OFL-Mitr.txt",
                "Editor/UI/Fonts/OFL-ZCOOLKuaiLe.txt"
            })
            {
                var full = Path.Combine(root, rel);
                Assert.IsTrue(File.Exists(full), rel + " exists");
                Assert.IsGreater(100, new FileInfo(full).Length, rel + " is non-empty");
            }
        }

        [Test("Tools~/ApiCheck covers all 79 production C# files across exact assembly boundaries")]
        public static void ApiCheckCoversAllProductionSources()
        {
            var root = RepoLayout.Root;
            var rt = Directory.GetFiles(Path.Combine(root, "Runtime"), "*.cs", SearchOption.AllDirectories);
            var edAll = Directory.GetFiles(Path.Combine(root, "Editor"), "*.cs", SearchOption.AllDirectories);
            var ndmf = Directory.GetFiles(Path.Combine(root, "Editor", "Ndmf"), "*.cs", SearchOption.AllDirectories);
            var ed = edAll.Where(p => !p.StartsWith(Path.Combine(root, "Editor", "Ndmf") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)).ToArray();

            Assert.AreEqual(3, rt.Length, "Runtime has 3 .cs files");
            Assert.AreEqual(75, ed.Length, "Editor (excluding Ndmf) has 75 .cs files");
            Assert.AreEqual(1, ndmf.Length, "Ndmf has 1 .cs file");

            var rtProj = File.ReadAllText(Path.Combine(root, "Tools~", "ApiCheck", "PokoApiCheck.Runtime.csproj"));
            var edProj = File.ReadAllText(Path.Combine(root, "Tools~", "ApiCheck", "PokoApiCheck.Editor.csproj"));
            var ndmfProj = File.ReadAllText(Path.Combine(root, "Tools~", "ApiCheck", "PokoApiCheck.Ndmf.csproj"));
            Assert.Contains(@"..\..\Runtime\**\*.cs", rtProj, "Runtime ApiCheck includes all Runtime sources");
            Assert.Contains(@"..\..\Editor\**\*.cs", edProj, "Editor ApiCheck includes all Editor sources");
            Assert.Contains(@"Exclude=""..\..\Editor\Ndmf\**\*.cs""", edProj, "Editor ApiCheck excludes Ndmf");
            Assert.Contains(@"..\..\Editor\Ndmf\**\*.cs", ndmfProj, "Ndmf ApiCheck includes Ndmf sources");
        }
    }
}
