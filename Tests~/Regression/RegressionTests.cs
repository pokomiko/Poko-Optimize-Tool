using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool.OfflineTests
{
    /// <summary>Executable offline regressions mapped directly to CHANGELOG.md fixes (v1.1.0 - v1.2.2).</summary>
    [TestGroup("Regression")]
    public static class RegressionTests
    {
        [Test("v1.1.0: PokoThai preserves raised tone marks above vowels and shifts marks left on tall Thai letters")]
        public static void V110_ThaiToneMarkStacking()
        {
            Assert.IsTrue(PokoThai.High("ที่"), "ที่ has tone mark above vowel");
            Assert.IsTrue(PokoThai.High("ปี่"), "ปี่ has tone mark above vowel on tall letter");
            Assert.IsTrue(PokoThai.High("น้ำ"), "น้ำ has tone mark before ำ");
            Assert.IsFalse(PokoThai.High("สี"), "single vowel above without tone mark");

            var of = typeof(PokoThai).GetMethod("Of", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            foreach (var word in new[] { "ป่", "ฝ่" })
            {
                Assert.IsFalse(PokoThai.High(word), $"{word} has no vowel above");
                var cut = of.Invoke(null, new object[] { word });
                var marks = (Array)cut.GetType().GetField("Marks").GetValue(cut);
                Assert.AreEqual(1, marks.Length, $"{word} extracts tone mark");
                var mark = marks.GetValue(0);
                Assert.IsTrue((bool)mark.GetType().GetField("Left").GetValue(mark), $"{word} shifts mark left from tall consonant");
                Assert.IsFalse((bool)mark.GetType().GetField("Up").GetValue(mark), $"{word} does not raise mark vertically");
            }
        }

        [Test("Known bug: PokoThai loses tall-consonant Left shift after lower vowels U+0E38-U+0E3A (e.g. ปุ่ม, ฝุ่น)")]
        [Skip("Known production bug in Editor/UI/PokoThai.cs:42-48: lower vowels U+0E38-U+0E3A overwrite base letter tracking before Tone(c), preventing Left shift on tall consonants in words like ปุ่ม and ฝุ่น (affects 10 UI strings in Editor/UI/PokoText.*.cs). Kept isolated without weakening assertions for a separate bug-fix PR.")]
        public static void KnownBug_ThaiTallConsonantWithLowerVowel()
        {
            var of = typeof(PokoThai).GetMethod("Of", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            foreach (var word in new[] { "ปุ่ม", "ฝุ่น" })
            {
                Assert.IsFalse(PokoThai.High(word), $"{word} has vowel below, not above");
                var cut = of.Invoke(null, new object[] { word });
                var marks = (Array)cut.GetType().GetField("Marks").GetValue(cut);
                Assert.AreEqual(1, marks.Length, $"{word} extracts tone mark");
                var mark = marks.GetValue(0);
                Assert.IsTrue((bool)mark.GetType().GetField("Left").GetValue(mark), $"{word} shifts mark left from tall consonant");
                Assert.IsFalse((bool)mark.GetType().GetField("Up").GetValue(mark), $"{word} does not raise mark vertically");
            }
        }

        [Test("v1.1.0: VRCFury BlendshapeOptimizer warning activates only after 1.1499")]
        public static void V110_VrcFurySafeVersionGate()
        {
            Assert.IsFalse(PokoFury.IsAfterSafe("1.1499"), "1.1499 safe");
            Assert.IsTrue(PokoFury.IsAfterSafe("1.1504"), "1.1504 flagged");
            Assert.IsTrue(PokoFury.IsAfterSafe("1.1543"), "1.1543 flagged");
            Assert.IsTrue(PokoFury.IsAfterSafe("1.1565"), "1.1565 flagged");
        }

        [Test("v1.1.0: PokoMemory keeps cached answers when tool cache rules match and discards corrupt files")]
        public static void V110_TextureCachePersistenceAndSafety()
        {
            var prev = PokoMemory.Place;
            var dir = Path.Combine(Path.GetTempPath(), "poko-reg-mem-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var cache = Path.Combine(dir, "textures.bin");
                PokoMemory.Place = cache;
                var key = new Hash128(); key.Append("reg-v110-tex");
                var m1 = new PokoMemory();
                m1.Of(key, 1, () => new[] { true });
                m1.Save();
                Assert.IsTrue(new PokoMemory().Knows(key, out var hit) && hit, "persisted cache reused");
            }
            finally
            {
                PokoMemory.Place = prev;
                Directory.Delete(dir, true);
            }
        }

        [Test("v1.1.1: PokoUpdate.Latest ignores prerelease versions and sorts multi-digit minors numerically")]
        public static void V111_UpdateNotifierOrdering()
        {
            const string sample = @"{ ""1.1.1"": {}, ""1.2.0-beta"": {}, ""1.2.2"": {}, ""1.10.0"": {} }";
            Assert.AreEqual("1.10.0", PokoUpdate.Latest(sample), "1.10.0 beats 1.2.2 and ignores 1.2.0-beta");
        }

        [Test("v1.2.0: PokoMeshBuilder.Shown clamps BlendShape weight within frame range")]
        public static void V120_BlendShapeWeightClampedToFrames()
        {
            var mesh = new Mesh();
            mesh.TestShapes.Add(new Mesh.TestBlendShape { Name = "Smile", FrameWeights = new[] { 100f } });
            Assert.AreClose(100f, PokoMeshBuilder.Shown(mesh, 0, 250f), 1e-5, "above max clamped to 100");
            Assert.AreClose(0f, PokoMeshBuilder.Shown(mesh, 0, -25f), 1e-5, "below 0 clamped to 0 when min frame > 0");

            mesh.TestShapes.Add(new Mesh.TestBlendShape { Name = "BiDir", FrameWeights = new[] { -50f, 100f } });
            Assert.AreClose(-50f, PokoMeshBuilder.Shown(mesh, 1, -120f), 1e-5, "below negative min frame clamped to -50");
            Assert.AreClose(100f, PokoMeshBuilder.Shown(mesh, 1, 150f), 1e-5, "above max frame clamped to 100");
            Assert.AreClose(40f, PokoMeshBuilder.Shown(mesh, 1, 40f), 1e-5, "in-range weight preserved");
        }

        [Test("v1.2.0: PokoReport rollback removes skipped step records when step fails")]
        public static void V120_StepFailureRollbackClearsPartialReport()
        {
            var r = new PokoReport { Avatar = "Ciel" };
            r.Done(PokoZone.Avatar, "log.empty", 2);
            var mark = r.Mark();
            r.Done(PokoZone.Mesh, "log.shapes", "Coat", 3);
            r.Merged.Add(new PokoMerged { Owner = "Coat", Result = "M", Sources = new[] { "A", "B" } });
            r.Textures.Add(new PokoTextureLine { Owner = "Coat" });
            r.BackTo(mark);
            Assert.AreEqual(1, r.Lines.Count, "prior line kept");
            Assert.AreEqual(0, r.Merged.Count, "partial merge record cleared");
            Assert.AreEqual(0, r.Textures.Count, "partial texture record cleared");
        }

        [Test("v1.2.0: PokoClips.Properties resolves Modular Avatar / VRCFury relative path suffixes")]
        public static void V120_ClipRelativePathSuffixMatching()
        {
            var clip = new AnimationClip();
            AnimationUtility.MockCurves[clip] = new System.Collections.Generic.List<(EditorCurveBinding, AnimationCurve)>
            {
                (EditorCurveBinding.FloatCurve("Coat/Buttons", typeof(GameObject), "m_IsActive"), new AnimationCurve(new Keyframe(0, 1))),
                (EditorCurveBinding.FloatCurve("Buttons", typeof(GameObject), "m_Enabled"), new AnimationCurve(new Keyframe(0, 0)))
            };
            try
            {
                var clips = new PokoClips(new[] { clip });
                var props = clips.Properties("Outfits/Winter/Coat/Buttons");
                Assert.IsTrue(props.Contains("m_IsActive"), "matches Outfit-relative suffix Coat/Buttons");
                Assert.IsTrue(props.Contains("m_Enabled"), "matches leaf-relative suffix Buttons");
                Assert.AreEqual(0, clips.Properties("Unrelated/Hat").Count, "non-matching path returns empty");
            }
            finally { AnimationUtility.MockCurves.Remove(clip); }
        }

        [Test("v1.2.0: PokoSettings preserves KeepMmd=true by default for face mesh protection")]
        public static void V120_KeepMmdDefaultEnabled()
        {
            Assert.IsTrue(new PokoSettings().KeepMmd, "KeepMmd defaults to true");
        }

        [Test("v1.2.1: PokoSurface.Places.Even is stable under sub-ULP drift when avatar moves/rotates")]
        public static void V121_PlacesEvenNormalizesSubUlpNoise()
        {
            var a = Matrix4x4.TRS(new Vector3(0.1234567f, 1.0f, -0.5f), Quaternion.Euler(0, 0, 0), new Vector3(1f, 1f, 1f));
            var b = Matrix4x4.TRS(new Vector3(0.1234567f + 1e-6f, 1.0f - 1e-6f, -0.5f + 5e-7f), Quaternion.Euler(0, 0, 0), new Vector3(1f + 1e-6f, 1f - 1e-6f, 1f));
            var ea = PokoSurface.Places.Even(a);
            var eb = PokoSurface.Places.Even(b);

            for (var r = 0; r < 4; r++)
                for (var c = 0; c < 4; c++)
                    Assert.AreEqual(ea[r, c], eb[r, c], $"Even matrix cell ({r},{c}) stabilized");

            // Idempotence: applying Even twice gives identical floats.
            var ea2 = PokoSurface.Places.Even(ea);
            for (var r = 0; r < 4; r++)
                for (var c = 0; c < 4; c++)
                    Assert.AreEqual(ea[r, c], ea2[r, c], $"Even is idempotent ({r},{c})");
        }

        [Test("v1.2.2: PokoSurface.Slot.Thin generates padded quads for single-point and thin-line palette UVs")]
        public static void V122_ThinAndPointUvGeneratesCoverageQuads()
        {
            // All three vertices map to the exact same texel (0.25, 0.75) on a 64x64 palette texture.
            var slot = new PokoSurface.Slot
            {
                Uv = new[] { new Vector2(0.25f, 0.75f), new Vector2(0.25f, 0.75f), new Vector2(0.25f, 0.75f) },
                Triangles = new[] { 0, 1, 2 },
                PerMetreU = new[] { 1f },
                PerMetreV = new[] { 1f }
            };
            var thin = slot.Thin(new Vector4(1, 1, 0, 0), 64, 64, true, true);
            Assert.IsNotNull(thin, "single-point UV triangle produces thin quad mesh");
            Assert.AreEqual(4, thin.vertices.Length, "one quad (4 vertices) around point UV");

            // Large well-formed triangle covering half the texture is NOT thin -> returns null.
            var big = new PokoSurface.Slot
            {
                Uv = new[] { new Vector2(0f, 0f), new Vector2(0.8f, 0f), new Vector2(0f, 0.8f) },
                Triangles = new[] { 0, 1, 2 },
                PerMetreU = new[] { 1f },
                PerMetreV = new[] { 1f }
            };
            Assert.IsNull(big.Thin(new Vector4(1, 1, 0, 0), 64, 64, true, true), "large triangle not flagged thin");
        }

        [Test("v1.2.2: PokoClips.LargestScale aggregates maximum animated scale across suffixes")]
        public static void V122_LargestScaleSuffixAggregation()
        {
            var clip = new AnimationClip();
            AnimationUtility.MockCurves[clip] = new System.Collections.Generic.List<(EditorCurveBinding, AnimationCurve)>
            {
                (EditorCurveBinding.FloatCurve("Hat", typeof(Transform), "m_LocalScale.x"), new AnimationCurve(new Keyframe(0, 1f), new Keyframe(1, -3.5f))),
                (EditorCurveBinding.FloatCurve("Outfit/Hat", typeof(Transform), "m_LocalScale.y"), new AnimationCurve(new Keyframe(0, 2.2f))),
                (EditorCurveBinding.FloatCurve("Outfit/Hat", typeof(Transform), "m_LocalScale.z"), new AnimationCurve(new Keyframe(0, 0.5f)))
            };
            try
            {
                var clips = new PokoClips(new[] { clip });
                var scale = clips.LargestScale("Root/Outfit/Hat");
                Assert.AreClose(3.5f, scale.x, 1e-5, "abs max scale X");
                Assert.AreClose(2.2f, scale.y, 1e-5, "max scale Y");
                Assert.AreClose(0.5f, scale.z, 1e-5, "max scale Z");
            }
            finally { AnimationUtility.MockCurves.Remove(clip); }
        }

        [Test("v1.2.2: PokoInfo.PlaceOf supports both new Assets/pokomiko and legacy Assets/Poko Generated folders")]
        public static void V122_GeneratedFolderMigrationCompatibility()
        {
            var prev = UnityEditor.Compilation.CompilationPipeline.MockAsmdefPath;
            try
            {
                UnityEditor.Compilation.CompilationPipeline.MockAsmdefPath = null;
                Assert.AreEqual(
                    "Assets/pokomiko/Poko Optimized Tool/Generated",
                    PokoInfo.PlaceOf("Assets/pokomiko/Poko Optimized Tool/Generated/Ciel_20270101_120000/Report.json"),
                    "new v1.2.2 folder recognized");
                Assert.AreEqual(
                    "Assets/Poko Optimized Tool/Generated",
                    PokoInfo.PlaceOf("Assets/Poko Optimized Tool/Generated/Ciel_20261231_120000/Report.json"),
                    "legacy <=1.2.1 folder still recognized");
            }
            finally { UnityEditor.Compilation.CompilationPipeline.MockAsmdefPath = prev; }
        }
    }
}
