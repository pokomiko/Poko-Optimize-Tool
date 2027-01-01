using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using UnityEngine.Profiling;
using VRC;

namespace PokoOptimizedTool.OfflineTests
{
    [TestGroup("Core")]
    public static class CoreAndSafetyTests
    {
        [Test("PokoLimit.None never throws; timeout limit checks every 8th call and throws PokoTooMuch")]
        public static void LimitChecksTimeoutAndNoneBypass()
        {
            var prevSec = PokoLimit.Seconds;
            var prevMb = PokoLimit.Megabytes;
            var prevMem = Profiler.MockAllocatedBytes;
            try
            {
                PokoLimit.Seconds = 0.01;
                PokoLimit.Megabytes = 3072;
                var none = PokoLimit.None;
                Thread.Sleep(25);
                for (var i = 0; i < 32; i++) none.Check();

                var limit = new PokoLimit();
                Thread.Sleep(30);
                // Calls 1..7 do not check yet (bitwise & 7 != 0); call 8 triggers.
                for (var i = 0; i < 7; i++) limit.Check();
                Assert.Throws<PokoTooMuch>(() => limit.Check(), "8th check throws PokoTooMuch after timeout");
            }
            finally
            {
                PokoLimit.Seconds = prevSec;
                PokoLimit.Megabytes = prevMb;
                Profiler.MockAllocatedBytes = prevMem;
            }
        }

        [Test("PokoMemory persists bit-packed arrays across byte boundaries and recovers from corrupt files")]
        public static void MemoryRoundtripAndCorruptionRecovery()
        {
            var prevPlace = PokoMemory.Place;
            var dir = Path.Combine(Path.GetTempPath(), "poko-mem-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var file = Path.Combine(dir, "textures.bin");
                PokoMemory.Place = file;

                var k1 = new Hash128(); k1.Append("single");
                var k2 = new Hash128(); k2.Append("multi-65");
                var kInvalid = default(Hash128);
                var expected65 = Enumerable.Range(0, 65).Select(i => i % 3 == 0 || i == 64).ToArray();

                var mem1 = new PokoMemory();
                Assert.IsFalse(mem1.Knows(k1, out _), "empty cache misses");
                Assert.SequenceEqual(new[] { true }, mem1.Of(k1, 1, () => new[] { true }), "compute 1-bit");
                Assert.SequenceEqual(expected65, mem1.Of(k2, 65, () => expected65), "compute 65-bit");
                Assert.SequenceEqual(new[] { true }, mem1.Of(kInvalid, 1, () => new[] { true }), "invalid hash runs work");
                mem1.Save();
                Assert.IsTrue(File.Exists(file), "cache file created");

                var mem2 = new PokoMemory();
                var workRan = false;
                Assert.IsTrue(mem2.Knows(k1, out var singleAns) && singleAns, "Knows reloads 1-bit true");
                var reloaded65 = mem2.Of(k2, 65, () => { workRan = true; return new bool[65]; });
                Assert.IsFalse(workRan, "cached entry skipped callback");
                Assert.SequenceEqual(expected65, reloaded65, "65-bit roundtrip matches");
                Assert.AreEqual(1, mem2.Used, "Used incremented");

                // Wrong Rules header -> silently discarded
                using (var bw = new BinaryWriter(File.Open(file, FileMode.Create)))
                {
                    bw.Write("0.0.1-old");
                    bw.Write(1);
                    bw.Write(k1.ToString());
                    bw.Write(0);
                    bw.Write(1);
                    bw.Write((byte)1);
                }
                Assert.IsFalse(new PokoMemory().Knows(k1, out _), "mismatched Rules version invalidates cache");

                // Truncated/corrupt file -> safe recovery
                File.WriteAllBytes(file, new byte[] { 0xFF, 0x00, 0x7F });
                Assert.DoesNotThrow(() => new PokoMemory(), "corrupt cache does not throw");
                Assert.IsFalse(new PokoMemory().Knows(k1, out _), "corrupt cache starts clean");

                // Place == null bypasses cache
                PokoMemory.Place = null;
                var ran = false;
                new PokoMemory().Of(k1, 1, () => { ran = true; return new[] { false }; });
                Assert.IsTrue(ran, "null Place always executes callback");
            }
            finally
            {
                PokoMemory.Place = prevPlace;
                Directory.Delete(dir, true);
            }
        }

        [Test("PokoUpdate.Latest selects highest numeric stable version and ignores prereleases")]
        public static void UpdateVersionParsing()
        {
            const string json = @"{ ""versions"": { ""1.2.2"": {}, ""1.10.0"": {}, ""1.9.5"": {}, ""2.0.0-beta"": {}, ""bad"": {} } }";
            Assert.AreEqual("1.10.0", PokoUpdate.Latest(json), "numeric ordering 1.10.0 > 1.9.5 > 1.2.2, ignores 2.0.0-beta");
            Assert.IsNull(PokoUpdate.Latest(null), "null input");
            Assert.IsNull(PokoUpdate.Latest("{}"), "empty object");
            Assert.IsTrue(PokoUpdate.IsNewer("1.2.3", "1.2.2"), "newer patch");
            Assert.IsTrue(PokoUpdate.IsNewer("1.10.0", "1.2.9"), "newer minor multi-digit");
            Assert.IsFalse(PokoUpdate.IsNewer("1.2.2", "1.2.2"), "equal not newer");
            Assert.IsFalse(PokoUpdate.IsNewer("1.2.1", "1.2.2"), "older not newer");
            Assert.IsFalse(PokoUpdate.IsNewer("invalid", "1.2.2"), "invalid string not newer");
        }

        [Test("PokoFury.IsAfterSafe enforces exact 1.1499 boundary")]
        public static void FuryVersionBoundary()
        {
            Assert.IsFalse(PokoFury.IsAfterSafe("1.1499"), "1.1499 is safe");
            Assert.IsFalse(PokoFury.IsAfterSafe("1.1499.9"), "1.1499.9 is safe");
            Assert.IsTrue(PokoFury.IsAfterSafe("1.1500"), "1.1500 is after safe");
            Assert.IsTrue(PokoFury.IsAfterSafe("1.1543-beta.1"), "1.1543-beta.1 is after safe");
            Assert.IsTrue(PokoFury.IsAfterSafe("2.0.0"), "2.0.0 is after safe");
            Assert.IsFalse(PokoFury.IsAfterSafe("0.9999"), "0.x is safe");
            Assert.IsFalse(PokoFury.IsAfterSafe(""), "empty safe");
            Assert.IsFalse(PokoFury.IsAfterSafe(null), "null safe");
        }

        [Test("PokoGauge limits and FillOf match PC and Quest thresholds")]
        public static void GaugeLimitsAndThresholds()
        {
            Assert.AreEqual(PokoFill.Fine, PokoGauge.FillOf(90, 100), "exactly 90% is Fine (strict >)");
            Assert.AreEqual(PokoFill.Near, PokoGauge.FillOf(90.1, 100), "above 90% is Near");
            Assert.AreEqual(PokoFill.Near, PokoGauge.FillOf(100, 100), "exactly 100% is Near");
            Assert.AreEqual(PokoFill.Over, PokoGauge.FillOf(100.1, 100), "above 100% is Over");

            var stats = new PokoStats { TextureBytes = 50L << 20, PhysBones = 10, Triangles = 30000, Parameters = 128 };
            var pc = PokoGauge.Of(stats, false);
            Assert.AreEqual(4, pc.Length, "PC includes parameters gauge");
            Assert.AreEqual(150, pc.First(g => g.Name == "textures").Most, "PC texture limit");
            Assert.AreEqual(256, pc.First(g => g.Name == "physbones").Most, "PC physbone limit");
            Assert.AreEqual(70000, pc.First(g => g.Name == "triangles").Most, "PC triangle limit");
            Assert.AreEqual(256, pc.First(g => g.Name == "parameters").Most, "PC parameter limit");

            var quest = PokoGauge.Of(stats, true);
            Assert.AreEqual(40, quest.First(g => g.Name == "textures").Most, "Quest texture limit");
            Assert.AreEqual(8, quest.First(g => g.Name == "physbones").Most, "Quest physbone limit");
            Assert.AreEqual(20000, quest.First(g => g.Name == "triangles").Most, "Quest triangle limit");
            Assert.AreEqual(PokoFill.Over, quest.First(g => g.Name == "physbones").Fill, "10 > 8 Over on Quest");

            stats.Parameters = -1;
            Assert.AreEqual(3, PokoGauge.Of(stats, false).Length, "negative Parameters omits gauge");
        }

        [Test("PokoSize.Most returns SDK limits and falls back when SDK method is absent")]
        public static void SizeLimitsAndFallback()
        {
            var prev = ValidationHelpers.SimulateMissing;
            try
            {
                ValidationHelpers.SimulateMissing = false;
                Assert.AreEqual(200L << 20, PokoSize.Most(false, false), "PC download 200 MB");
                Assert.AreEqual(500L << 20, PokoSize.Most(false, true), "PC unpacked 500 MB");
                Assert.AreEqual(10L << 20, PokoSize.Most(true, false), "Quest download 10 MB");
                Assert.AreEqual(40L << 20, PokoSize.Most(true, true), "Quest unpacked 40 MB");

                ValidationHelpers.SimulateMissing = true;
                Assert.AreEqual(200L << 20, PokoSize.Most(false, false), "fallback PC download 200 MB");
                Assert.AreEqual(500L << 20, PokoSize.Most(false, true), "fallback PC unpacked 500 MB");
                Assert.AreEqual(10L << 20, PokoSize.Most(true, false), "fallback Quest download 10 MB");
                Assert.AreEqual(40L << 20, PokoSize.Most(true, true), "fallback Quest unpacked 40 MB");
            }
            finally { ValidationHelpers.SimulateMissing = prev; }
        }

        [Test("PokoReport deduplicates Keep entries and rolls back cleanly with Mark/BackTo")]
        public static void ReportKeepDeduplicationAndRollback()
        {
            var report = new PokoReport { Avatar = "Test", Date = "2027-01-01" };
            report.Keep(PokoZone.Mesh, "Body", "why.excluded");
            report.Keep(PokoZone.Mesh, "Body", "why.excluded");
            Assert.AreEqual(1, report.Lines.Count, "duplicate Keep deduplicated");

            var mark = report.Mark();
            report.Done(PokoZone.Mesh, "log.shapes", "Body", 5);
            report.Note(PokoZone.Texture, "log.skipped", "@step.textures", "boom");
            report.Debug("transient");
            report.LooksChecked = 3;
            report.LooksUndone = 1;
            Assert.AreEqual(1, report.Skipped.Count(), "Skipped exposes skipped step");

            report.BackTo(mark);
            Assert.AreEqual(1, report.Lines.Count, "Lines rolled back");
            Assert.AreEqual(0, report.DebugLines.Count, "DebugLines rolled back");
            Assert.AreEqual(0, report.LooksChecked, "LooksChecked rolled back");
            Assert.AreEqual(0, report.LooksUndone, "LooksUndone rolled back");
        }

        [Test("PokoInfo.PlaceOf matches current and legacy Generated roots only")]
        public static void InfoPlaceOfPathBoundaries()
        {
            var prev = CompilationPipeline.MockAsmdefPath;
            try
            {
                CompilationPipeline.MockAsmdefPath = null;
                Assert.AreEqual("Assets/pokomiko/Poko Optimized Tool/Generated", PokoInfo.PlaceOf("Assets/pokomiko/Poko Optimized Tool/Generated/Avatar_20270101_000000"), "new root");
                Assert.AreEqual("Assets/Poko Optimized Tool/Generated", PokoInfo.PlaceOf("Assets/Poko Optimized Tool/Generated/Avatar_20261231_000000"), "legacy root");
                Assert.IsNull(PokoInfo.PlaceOf("Assets/pokomiko/Poko Optimized Tool/Generated2/foo"), "prefix lookalike rejected");
                Assert.IsNull(PokoInfo.PlaceOf("Assets/pokomiko/Poko Optimized Tool/Generated"), "root directory itself returns null");
                Assert.IsNull(PokoInfo.PlaceOf(""), "empty rejected");
                Assert.IsNull(PokoInfo.PlaceOf(null), "null rejected");
            }
            finally { CompilationPipeline.MockAsmdefPath = prev; }
        }

        [Test("PokoText has zero missing translations or placeholder mismatches across all 6 languages")]
        public static void AllSixLanguagesAreCompleteAndConsistent()
        {
            var problems = PokoText.Problems().ToArray();
            Assert.AreEqual(0, problems.Length, "PokoText.Problems() found: " + string.Join(", ", problems));

            var prevLang = PokoText.Language;
            try
            {
                PokoText.Language = PokoLanguage.English;
                Assert.AreEqual("missing.key.xyz", PokoText.Get("missing.key.xyz"), "unknown key echoes itself");
                Assert.AreEqual("First", PokoText.FirstLine("First") , "FirstLine passthrough");
                Assert.DoesNotThrow(() => PokoText.Format("ui.stopped", new[] { "Avatar" }), "Format executes safely");
            }
            finally { PokoText.Language = prevLang; }
        }

        [Test("PokoThai detects raised tone marks and separates tall-letter Thai marks cleanly")]
        public static void ThaiToneMarkHandling()
        {
            Assert.IsTrue(PokoThai.High("ที่"), "ที่ has tone mark above vowel");
            Assert.IsTrue(PokoThai.High("ปี่"), "ปี่ has tone mark above vowel");
            Assert.IsTrue(PokoThai.High("น้ำ"), "น้ำ has tone mark before ำ");
            Assert.IsFalse(PokoThai.High("กา"), "กา has no stacked mark");
            Assert.IsFalse(PokoThai.High("Hello"), "ASCII has no stacked mark");
            Assert.IsFalse(PokoThai.High(null), "null safe");
        }

        [Test("PokoForeign.IsKnown classifies standard ecosystem namespaces vs unknown third-party tools")]
        public static void ForeignNamespaceClassification()
        {
            var method = typeof(PokoForeign).GetMethod("IsKnown", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "PokoForeign.IsKnown exists");
            bool IsKnown(Type t) => (bool)method.Invoke(null, new object[] { t });

            Assert.IsTrue(IsKnown(typeof(PokoSettings)), "PokoOptimizedTool is known");
            Assert.IsTrue(IsKnown(typeof(GameObject)), "UnityEngine is known");
            Assert.IsTrue(IsKnown(typeof(VRC.SDKBase.IEditorOnly)), "VRC is known");
            Assert.IsFalse(IsKnown(typeof(VirtualLens2.VirtualLensSettings)), "third-party VirtualLens2 is unknown");
            Assert.IsFalse(IsKnown(typeof(System.Diagnostics.Stopwatch)), "non-listed System namespace is unknown");
        }
    }
}

namespace VirtualLens2
{
    public sealed class VirtualLensSettings { }
}
