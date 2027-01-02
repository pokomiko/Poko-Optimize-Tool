using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEngine;
using static PokoOptimizedTool.FunctionalTests.Studio;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>How small a texture may become and in which format, with real pixels. Every run fails by itself when a surface gets another color.</summary>
    [TestGroup("Sizes and formats")]
    public sealed class SizeTests
    {
        static readonly string[] Fit = { "FitTextures", "CompactFormats" };
        static Texture2D Cloth(int size = 512, TextureFormat f = TextureFormat.DXT5) => Picture("cloth", size, Soft(size, 150, 110, 90), f);
        static Texture2D Lace(int size = 256) => Picture("lace", size, (x, y) => { var on = (x / 16 + y / 16) % 2 == 0 || x % 32 < 3; return C(200, 190, 180, on ? 255 : 0); }, TextureFormat.DXT5);

        static Studio Wear(Material m, float size = .1f, Rect? uv = null) { var s = new Studio(); s.Cloth("Coat", 0, size, (m, uv ?? All)); return s; }
        static int Pixels(Studio s, string n = "_MainTex") { var t = s.Now(n); return t.width * t.height; }

        // ---------------------------------------------------------------- size

        [Test("FitTextures: soft colors get smaller, a fine pattern stays, and nothing happens when it is off")]
        public void FitsToDetail()
        {
            Assert.IsLess(512 * 512, Pixels(Wear(Lil("A", Cloth())).Outfit(Fit)), "soft colors");
            Assert.AreEqual(256 * 256, Pixels(Wear(Lil("A", Picture("fine", 256, Noise(3), TextureFormat.DXT5)), .3f).Outfit(Fit)), "a fine pattern on a large surface");
            Assert.AreEqual(512 * 512, Pixels(Wear(Lil("A", Cloth())).Outfit("CompactFormats")), "only the format");
        }

        [Test("FitTextures: the same pattern may be smaller on a small part than on a large one")]
        public void GoesByTheSizeOnTheAvatar()
        {
            var t = Picture("dots", 256, Checker(4, C(200, 60, 60), C(60, 60, 200)), TextureFormat.DXT5);
            Assert.IsLess(Pixels(Wear(Lil("A", t), .3f).Outfit(Fit)), Pixels(Wear(Lil("A", t), .012f).Outfit(Fit)), "on a button");
        }

        [Test("FitTextures: a part that a blendshape or an animated scale makes much larger is judged at its full size")]
        public void KnowsWhatGrows()
        {
            foreach (var way in new[] { "nothing", "shape", "scale" })
            {
                var t = Picture("dots", 256, Checker(4, C(200, 60, 60), C(60, 60, 200)), TextureFormat.DXT5); var s = Wear(Lil("A", t), .012f); var r = (SkinnedMeshRenderer)s.A.Only;
                if (way == "shape")
                {
                    r.sharedMesh.AddBlendShapeFrame("Grow", 100, r.sharedMesh.vertices.Select(v => v * 24f).ToArray(), null, null);
                    s.A.Toggle("Grow", TestAvatar.Clip("off", ("Coat", typeof(SkinnedMeshRenderer), "blendShape.Grow", 0)), TestAvatar.Clip("on", ("Coat", typeof(SkinnedMeshRenderer), "blendShape.Grow", 100)));
                }
                if (way == "scale") s.A.Toggle("Grow", TestAvatar.Clip("off", ("Hips", typeof(Transform), "m_LocalScale.x", 1), ("Hips", typeof(Transform), "m_LocalScale.y", 1), ("Hips", typeof(Transform), "m_LocalScale.z", 1)), TestAvatar.Clip("on", ("Hips", typeof(Transform), "m_LocalScale.x", 25), ("Hips", typeof(Transform), "m_LocalScale.y", 25), ("Hips", typeof(Transform), "m_LocalScale.z", 25)));
                s.A.Looks.Clear(); s.Outfit(Fit);
                if (way == "nothing") Assert.IsLess(256 * 256, Pixels(s), way); else Assert.AreEqual(256 * 256, Pixels(s), way);
            }
        }

        [Test("ShrinkTextures goes further than FitTextures")]
        public void ShrinksFurther()
        {
            var t = Picture("cloth", 256, (x, y) => C(150 + (int)(30 * Math.Sin(x * .35)), 110 + (int)(25 * Math.Cos(y * .3)), 90), TextureFormat.DXT5);
            int fitted = Pixels(Wear(Lil("A", t), .2f).Outfit(Fit)), small = Pixels(Wear(Lil("A", t), .2f).Run(false, new[] { "ShrinkTextures", "CompactFormats" }, 12));
            Assert.IsTrue(small <= fitted, $"{small} pixels instead of {fitted}");
        }

        [Test("FitTextures: a texture the user keeps, one of an excluded object, one with hard pixels and a small one stay as they are")]
        public void LeavesAlone()
        {
            foreach (var how in new[] { "kept", "excluded", "point", "small" })
            {
                var t = Cloth(how == "small" ? 32 : 512); if (how == "point") t.filterMode = FilterMode.Point;
                var s = Wear(Lil("A", t));
                if (how == "kept") s.A.Settings.KeptTextures.Add(t); if (how == "excluded") s.A.Settings.Excluded.Add(s.A.Only.gameObject);
                s.Outfit(Fit);
                Assert.AreEqual(t, s.Now(), how);
            }
        }

        [Test("FitTextures: a mask behind a material that is animated, and a texture that a menu moves, still look the same everywhere")]
        public void KnowsWhatMoves()
        {
            // only a corner of it is seen now, and a menu brings the rest
            var t = Picture("sheet", 256, (x, y) => x < 128 && y < 128 ? C(120, 120, 120) : Noise(5)(x, y), TextureFormat.DXT5);
            foreach (var moves in new[] { false, true })
            {
                var s = Wear(Lil("A", t), .1f, new Rect(.05f, .05f, .4f, .4f));
                if (moves) { s.A.Toggle("Move", TestAvatar.Clip("off", ("Coat", typeof(SkinnedMeshRenderer), "material._MainTex_ST.z", 0)), TestAvatar.Clip("on", ("Coat", typeof(SkinnedMeshRenderer), "material._MainTex_ST.z", .5f))); s.A.Looks.Clear(); }
                s.Outfit(Fit);
                if (moves) Assert.AreEqual(256 * 256, Pixels(s), "every pixel counts"); else Assert.IsLess(256 * 256, Pixels(s), "only the corner counts");
            }
        }

        // ---------------------------------------------------------------- format

        [Test("CompactFormats: DXT5 without a use for its alpha becomes DXT1, a mask that is read in red BC4, and one that needs its alpha stays")]
        public void FindsFormats()
        {
            Assert.AreEqual(TextureFormat.DXT1, Wear(Lil("A", Cloth())).Outfit("CompactFormats").Now().format, "opaque material");
            Assert.AreEqual(TextureFormat.DXT5, Wear(Lil("A", Lace(), "Cutout")).Outfit("CompactFormats").Now().format, "a cutout reads the alpha");
            var m = Lil("A", Picture("main", 128, Noise(1), TextureFormat.DXT1)); m.SetFloat("_UseReflection", 1); m.SetFloat("_ApplySpecular", 1); m.SetTexture("_SmoothnessTex", Picture("smooth", 256, (x, y) => C(x, x, x), TextureFormat.BC7, true));
            Assert.AreEqual(TextureFormat.BC4, Wear(m).Outfit("CompactFormats").Now("_SmoothnessTex").format, "only red is read");
            Assert.AreEqual(TextureFormat.BC7, Wear(Lil("A", Picture("raw", 256, (x, y) => C(60 + x / 2, 200 - x / 2, 90, 255 - x / 4), TextureFormat.RGBA32), "Transparent")).Outfit("CompactFormats").Now().format, "without compression");
        }

        [Test("CompactFormats: a DXT5 texture keeps its color blocks when only the alpha goes")]
        public void TakesOverBlocks()
        {
            var t = Picture("noise", 128, Noise(7), TextureFormat.DXT5); var was = PokoPixels.Decode(t, 0); var s = Wear(Lil("A", t)).Run(false, new[] { "CompactFormats" }, 1);
            var now = PokoPixels.Decode(s.Now(), 0);
            Assert.AreEqual(TextureFormat.DXT1, s.Now().format, "format"); Assert.AreEqual(0, was.Zip(now, (a, b) => Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b)).Max(), "colors");
        }

        [Test("CompactFormats: a crunched texture is read without the copy that Unity 2022 writes an error for")]
        public void ReadsCrunched()
        {
            var t = Picture("crunched", 128, Noise(8), TextureFormat.DXT5Crunched); Assert.IsNotNull(PokoPixels.Blocks(t, 0), "blocks"); Assert.IsTrue(PokoPixels.IsCrunched(t), "crunched");
            Assert.AreEqual(TextureFormat.DXT1, Wear(Lil("A", t)).Run(false, new[] { "CompactFormats" }, 2).Now().format, "format");
        }

        [Test("On Quest and phones a texture that is already in its format is not compressed once more")]
        public void KeepsPhoneFormats()
        {
            foreach (var f in new[] { TextureFormat.ASTC_6x6, TextureFormat.ASTC_4x4, TextureFormat.ETC2_RGBA8 })
            {
                var t = Picture("phone", 240, Noise(9), f); PokoPixels.Pretend = true;
                Assert.AreEqual(t, Wear(Lil("A", t), .3f).Outfit(Fit).Now(), f + " with a fine pattern");
            }
            PokoPixels.Pretend = true; var s = Wear(Lil("A", Picture("soft", 480, Soft(480, 120, 120, 120), TextureFormat.ASTC_6x6))).Outfit(Fit);
            Assert.AreEqual(TextureFormat.ASTC_6x6, s.Now().format, "a smaller one keeps the format"); Assert.IsLess(480 * 480, Pixels(s), "size");
        }

        [Test("PackTextures: on Quest and phones a sheet gets a format of phones")]
        public void PacksForPhones()
        {
            PokoPixels.Pretend = true;
            var s = new Studio(); s.Cloth("Coat", 0, .1f, Lil("A", Picture("a", 240, Soft(240, 180, 60, 60), TextureFormat.ASTC_6x6))); s.Cloth("Shirt", .2f, .1f, Lil("B", Picture("b", 240, Soft(240, 60, 60, 180), TextureFormat.ASTC_6x6)));
            s.Outfit("MergeMeshes", "MergeSlots", "MergeMaterials", "PackTextures", "FitTextures", "CompactFormats");
            Assert.IsTrue(s.Textures().All(t => t.format.ToString().StartsWith("ASTC")), s.Sizes());
        }

        // ---------------------------------------------------------------- what the shader makes of it

        [Test("The edge of a cutout stays where it is, also when a menu fades the color or moves the limit")]
        public void KeepsEdges()
        {
            foreach (var menu in new[] { null, "material._Color.a", "material._Cutoff" })
            {
                var s = Wear(Lil("A", Lace(), "Cutout"));
                if (menu != null) { s.A.Toggle("Fade", TestAvatar.Clip("off", ("Coat", typeof(SkinnedMeshRenderer), menu, menu.EndsWith("a") ? 1 : .5f)), TestAvatar.Clip("on", ("Coat", typeof(SkinnedMeshRenderer), menu, .3f))); s.A.Looks.Clear(); }
                s.Outfit(Fit);
                Assert.IsTrue(s.Edge <= 1.3f, $"{menu}: an edge moved by {s.Edge:0.0} pixels, {s.Sizes()}");
            }
        }

        [Test("The edge of a cutout stays where it is with Poiyomi as well, also with a fixed shift of the alpha")]
        public void KeepsEdgesOfPoiyomi()
        {
            foreach (var shift in new[] { 0f, -.15f })
            {
                var m = Poi("A", Picture("hair", 256, (x, y) => C(90, 60, 40, (int)(128 + 120 * Math.Sin(x * .4))), TextureFormat.DXT5)); m.SetFloat("_Mode", 1); m.SetFloat("_AlphaMod", shift); m.renderQueue = 2450;
                var s = Wear(m).Outfit(Fit);
                Assert.IsTrue(s.Edge <= 1.3f, $"{shift}: an edge moved by {s.Edge:0.0} pixels, {s.Sizes()}");
            }
        }

        [Test("A dissolve, a UDIM discard or an ID mask only hides parts, so the textures can get smaller")]
        public void FitsBesideHidingEffects()
        {
            var m = Lil("A", Cloth()); m.SetVector("_DissolveParams", new Vector4(1, 0, .5f, .1f)); m.SetTexture("_DissolveMask", Picture("mask", 64, Checker(8, C(255, 255, 255), C(0, 0, 0))));
            Assert.IsLess(512 * 512, Pixels(Wear(m).Outfit(Fit)), "with a dissolve");
            m = Lil("A", Cloth()); m.SetFloat("_UseParallax", 1); var s = Wear(m, .3f, new Rect(0, 0, .1f, .1f)).Outfit(Fit);
            Assert.IsNotNull(s.Now(), "parallax moves it, so every pixel counts");
        }

        [Test("The second color texture of lilToon gets smaller when it lies plainly on the mesh")]
        public void FitsSecondColor()
        {
            var m = Lil("A", Picture("main", 128, Noise(1))); m.SetFloat("_UseMain2ndTex", 1); m.SetTexture("_Main2ndTex", Picture("tattoo", 256, (x, y) => C(40, 30, 90, (x - 128) * (x - 128) + (y - 128) * (y - 128) < 8000 ? 255 : 0), TextureFormat.DXT5));
            Assert.IsLess(256 * 256, Pixels(Wear(m, .05f).Outfit(Fit), "_Main2ndTex"), "pixels");
        }

        [Test("A matcap that several materials blur by different amounts stays one texture and looks the same")]
        public void SharesBlurredMatcaps()
        {
            var ball = Picture("ball", 128, (x, y) => { var d = Math.Sqrt((x - 60) * (x - 60) + (y - 70) * (y - 70)); return C(255 - (int)(d * 3), 240 - (int)(d * 3), 220 - (int)(d * 2)); }, TextureFormat.DXT1);
            var s = new Studio(); var i = 0;
            foreach (var blur in new[] { 1f, 2f, 3f }) { var m = Lil("M" + i, Picture("main" + i, 64, Noise(i))); m.SetFloat("_UseMatCap", 1); m.SetTexture("_MatCapTex", ball); m.SetFloat("_MatCapLod", blur); s.Cloth("Part" + i, i++ * .2f, .1f, m); }
            s.Outfit(Fit);
            Assert.AreEqual(1, s.Materials().Select(m => m.GetTexture("_MatCapTex")).Distinct().Count(), "matcaps: " + s.Sizes());
        }

        // ---------------------------------------------------------------- image files and the cache

        static string Folder([System.Runtime.CompilerServices.CallerMemberName] string name = "") { var f = Path.Combine(Path.GetTempPath(), "poko-tests", name + Environment.ProcessId); if (Directory.Exists(f)) Directory.Delete(f, true); Directory.CreateDirectory(f); return f.Replace('\\', '/'); }

        [Test("What is compressed again comes from the image file, unless the file shows something else or does not fit")]
        public void UsesImageFiles()
        {
            var folder = Folder();
            foreach (var what in new[] { "same", "another picture", "broken", "flipped" })
            {
                Func<int, int, Color32> Soft256 = (x, y) => { var n = Noise(4)(x, y).r % 17 - 8; return C(100 + x / 8 + n, 60 + y / 4 + n, 120 + (int)(20 * Math.Sin((x + y) * .03)) + n); };
                var t = Picture("file", 512, Soft256, TextureFormat.DXT1); var path = folder + "/" + what.Replace(" ", "") + ".png"; AssetDatabase.Place(t, path);
                File.WriteAllBytes(path, what == "broken" ? new byte[50] : Picture("source", 512, (x, y) => what == "another picture" ? C(20, y / 2, 20) : what == "flipped" ? Soft256(x, 511 - y) : Soft256(x, y), TextureFormat.RGBA32).EncodeToPNG());
                AssetImporter.Written[path] = new TextureImporter { Width = 512, Height = 512 };
                try
                {
                    var s = Wear(Lil("A", t)).Outfit(Fit); var line = s.Report.DebugLines.FirstOrDefault(l => l.StartsWith("[files]") && l.Contains("read,")) ?? "";
                    Assert.Contains(what == "same" ? "1 image files read, 0 did" : "0 image files read, 1 did", line, what + ": " + string.Join("\n", s.Report.DebugLines.Where(l => l.StartsWith("[files]"))));
                }
                finally { AssetImporter.Written.Remove(path); }
            }
            Directory.Delete(folder, true);
        }

        [Test("The second run takes its answers and finished textures from the cache, wherever the avatar stands, and with the same result")]
        public void RemembersAcrossRuns()
        {
            var folder = Folder(); PokoMemory.Place = folder + "/textures.bin";
            string Run(Vector3 at, float turn, out string debug)
            {
                var s = new Studio(); s.A.Root.transform.position = at; s.A.Root.transform.rotation = Quaternion.Euler(0, turn, 0);
                s.Cloth("Coat", 0, .1f, Lil("A", Cloth())); s.Cloth("Shirt", .2f, .1f, Lil("B", Picture("blue", 128, Checker(16, C(40, 60, 200), C(70, 100, 230))))); s.Outfit("MergeMeshes", "MergeSlots", "MergeMaterials", "PackTextures", "FitTextures", "CompactFormats");
                debug = string.Join("\n", s.Report.DebugLines.Where(l => l.StartsWith("[measure]"))); return s.Sizes() + " " + string.Join(",", s.Textures().Select(t => t.Raw.Aggregate(17, (h, b) => unchecked(h * 31 + b))));
            }
            var first = Run(Vector3.zero, 0, out var cold); var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Length;
            var second = Run(new Vector3(3, 1, -2), 37, out var warm);
            Assert.AreEqual(first, second, "the result"); Assert.Contains("0 answers known", cold, "nothing is known at first"); Assert.Contains("0 sizes", warm, "nothing is measured again: " + warm); Assert.Contains("were finished before", warm, "textures");
            Assert.AreEqual(files, Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Length, "files");
            // a file that was cut off is made again
            foreach (var f in Directory.GetFiles(folder, "*.tex", SearchOption.AllDirectories)) File.WriteAllBytes(f, File.ReadAllBytes(f).Take(100).ToArray());
            Assert.AreEqual(first, Run(Vector3.zero, 0, out _), "after the files were damaged");
            Directory.Delete(folder, true);
        }

        [Test("A graphics card without memory leaves the textures as they are, and everything else is still done")]
        public void StepsBackWithoutMemory()
        {
            var s = new Studio(); s.Cloth("Coat", 0, .1f, Lil("A", Cloth()));
            GraphicsCard.Full = true;
            var bone = TestAvatar.Bone("Leftover", s.A.Chest); s.A.Settings.Options = new PokoOptions { FitTextures = true, CompactFormats = true, RemoveBones = true }; s.A.Settings.CheckLook = false;
            var report = new PokoReport(); var store = PokoStore.InBuild(_ => { }, null);
            try { PokoGuard.Run(s.A.Root, s.A.Settings, report, () => new PokoOptimizer(s.A.Root, s.A.Settings, report, store), o => o.Outfit(), store); } finally { GraphicsCard.Full = false; }
            Assert.AreEqual("cloth 512", s.Now().name + " " + s.Now().width, "the texture is the one of the project"); Assert.IsFalse(s.A.Find("Leftover"), "the spare bone is gone");
            Assert.AreEqual("@step.formats The graphics card has no memory left.", string.Join("; ", report.Lines.Where(l => l.Key == "log.skipped").Select(l => string.Join(" ", l.Args))), "report");
        }
    }
}
