using System;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEngine;
using static PokoOptimizedTool.FunctionalTests.Studio;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>Textures that move onto a shared sheet, with real pixels. Every run fails by itself when a surface gets another color, see <see cref="Studio.Run"/>.</summary>
    [TestGroup("Atlas")]
    public sealed class AtlasTests
    {
        static readonly string[] Pack = { "MergeMeshes", "MergeSlots", "MergeMaterials", "PackTextures", "RemoveUnusedTextures", "CompactFormats", "FitTextures" };
        static Texture2D Red(int size = 128, TextureFormat f = TextureFormat.DXT1) => Picture("red", size, Soft(size, 180, 60, 60), f);
        static Texture2D Blue(int size = 128, TextureFormat f = TextureFormat.DXT1) => Picture("blue", size, Checker(size / 8, C(40, 60, 200), C(70, 100, 230)), f);

        static Studio Two(Material a, Material b, Rect? of = null)
        {
            var s = new Studio();
            s.Cloth("Coat", 0, .1f, (a, of ?? All)); s.Cloth("Shirt", .2f, .1f, (b, of ?? All));
            return s;
        }
        static void One(Studio s, string what) { Assert.AreEqual(1, s.Materials().Length, what + ": materials, " + string.Join("\n", s.Report.Lines.Where(l => l.Args.Any(x => x.StartsWith("@why"))).Select(l => l.Key + " " + string.Join(" ", l.Args)).Concat(s.Report.DebugLines))); Assert.AreEqual(1, s.A.Root.GetComponentsInChildren<Renderer>(true).Sum(r => r.sharedMaterials.Length), what + ": slots"); }
        static void Apart(Studio s, string what) => Assert.AreEqual(2, s.Materials().Length, what + ": materials");

        [Test("PackTextures: two materials become one, for every format of the PC and for both shaders that are packed most")]
        public void PacksEveryFormat()
        {
            foreach (var f in new[] { TextureFormat.DXT1, TextureFormat.DXT5, TextureFormat.BC7, TextureFormat.RGBA32 })
            {
                One(Two(Lil("A", Red(128, f)), Lil("B", Blue(128, f))).Outfit(Pack), "lilToon " + f);
                One(Two(Standard("A", Red(128, f)), Standard("B", Blue(128, f))).Outfit(Pack), "Standard " + f);
            }
        }

        [Test("PackTextures: colors are painted into the sheet, so materials with different colors become one")]
        public void PaintsColors()
        {
            Material a = Lil("A", Red()), b = Lil("B", Red());
            a.SetColor("_Color", new Color(1, .5f, .5f)); b.SetColor("_Color", new Color(.4f, 1, .6f));
            One(Two(a, b).Outfit(Pack), "two colors of one texture");
            a = Lil("A", Blue()); b = Lil("B", Blue()); b.SetVector("_MainTexHSVG", new Vector4(.3f, 1.2f, .9f, 1));
            One(Two(a, b).Outfit(Pack), "a color correction");
        }

        [Test("PackTextures: equal materials without any texture become one with plain colors on a small sheet")]
        public void PacksPlainColors()
        {
            Material a = Lil("A"), b = Lil("B"); a.SetColor("_Color", new Color(.9f, .2f, .2f)); b.SetColor("_Color", new Color(.2f, .3f, .9f));
            var s = Two(a, b).Outfit(Pack);
            One(s, "plain colors"); Assert.IsTrue(s.Bytes() <= 1 << 16, "64 KB are allowed, this is " + s.Sizes());
            // this one stopped with an error up to 1.1.3
            One(Two(Lil("A"), Lil("B")).Outfit(Pack), "no texture and no difference");
        }

        [Test("PackTextures: a glow with a tiling or a UV of its own stays when it is joined with a material without one")]
        public void KeepsTheGlow()
        {
            var glow = Picture("glow", 128, Checker(16, C(255, 200, 40), C(0, 0, 0)));
            foreach (var tiling in new[] { Vector2.one, new Vector2(2, 2) })
            {
                Material a = Lil("A", Red()), b = Lil("B", Blue());
                a.SetFloat("_UseEmission", 1); a.SetTexture("_EmissionMap", glow); a.SetTextureScale("_EmissionMap", tiling);
                var s = Two(a, b).Outfit(Pack);
                Assert.IsTrue(s.Materials().Any(m => m.GetFloat("_UseEmission") == 1 && m.GetTexture("_EmissionMap")), "the glow is there with tiling " + tiling.x);
            }
        }

        [Test("PackTextures: a texture that shows its pixels as squares stays sharp beside a soft one")]
        public void KeepsPointTextures()
        {
            // without the comparison of pictures nothing else would notice it
            foreach (var (mask, look) in new[] { (false, true), (true, true), (false, false), (true, false) })
            {
                var pixels = Picture("pixels", 64, Checker(1, C(230, 40, 40), C(40, 200, 60)), TextureFormat.RGBA32); pixels.filterMode = FilterMode.Point;
                Material a = Lil("A", pixels), b = Lil("B", Red());
                if (mask) foreach (var m in new[] { a, b }) { m.SetFloat("_UseShadow", 1); m.SetTexture("_ShadowStrengthMask", mask ? Shared : null); }
                var s = Two(a, b); s.A.Settings.CheckLook = look; s.Outfit(Pack); Assert.AreEqual(2, s.Materials().Length, "both stay, mask " + mask); Assert.IsTrue(s.Textures().Any(t => t.filterMode == FilterMode.Point && t.width == 64), "the squares");
            }
        }
        static readonly Texture2D Shared = MakeShared();
        static Texture2D MakeShared() { GraphicsCard.On = true; return Picture("mask", 128, Checker(32, C(255, 255, 255), C(0, 0, 0))); }

        [Test("PackTextures: faces that lie on a point or a thin line of a palette keep their color")]
        public void KeepsPalettes()
        {
            var palette = Picture("palette", 64, Checker(8, C(240, 220, 60), C(20, 30, 160)), TextureFormat.DXT1);
            foreach (var at in new[] { new Rect(.3125f, .1875f, 0, 0), new Rect(.3125f, .05f, 0, .05f), new Rect(.5f, .5f, .0001f, .0001f) })
                foreach (var pack in new[] { true, false })
                {
                    var s = new Studio(); Material a = Lil("A", palette), b = Lil("B", Red());
                    s.Cloth("Button", 0, .02f, (a, at)); s.Cloth("Shirt", .2f, .1f, b);
                    s.Outfit(pack ? Pack : new[] { "FitTextures", "ShrinkTextures", "CompactFormats" });
                }
        }

        [Test("PackTextures: what has to stay apart does, and says why")]
        public void KeepsApart()
        {
            Material Moved(Action<Material> change) { var m = Lil("B", Blue()); change(m); return m; }
            foreach (var (what, b, why) in new (string, Material, string)[]
            {
                ("another shader", Standard("B", Blue()), null), ("a shader that is not known", Plain("B", Blue(), "Somebody/Else"), "why.shaderUnknown"),
                ("parallax", Moved(m => m.SetFloat("_UseParallax", 1)), "why.uvEffect"), ("a running texture", Moved(m => m.SetVector("_MainTex_ScrollRotate", new Vector4(.1f, 0, 0, 0))), null),
                ("another queue", Moved(m => m.renderQueue = 2460), null)
            })
            {
                var s = Two(Lil("A", Red()), b).Outfit(Pack);
                Apart(s, what);
                if (why != null) Assert.IsTrue(s.Report.Lines.Any(l => l.Args.Contains("@" + why) || l.Args.Contains(why)), what + " is in the report as " + why + ": " + string.Join("; ", s.Report.Lines.Select(l => l.Key + " " + string.Join(" ", l.Args))));
            }
        }

        [Test("PackTextures: a texture that repeats many times over a surface is not cut out")]
        public void KeepsRepeating()
        {
            var s = Two(Lil("A", Red()), Lil("B", Blue()), new Rect(0, 0, 6, 6)).Outfit(Pack);
            foreach (var m in s.Materials()) Assert.AreEqual(TextureWrapMode.Repeat, m.GetTexture("_MainTex").wrapMode, "wrap mode of " + m.name);
        }

        [Test("PackTextures: normal maps keep their directions on a shared sheet")]
        public void PacksNormalMaps()
        {
            Texture2D Bumps(string name, int cell) => Picture(name, 128, (x, y) => { double nx = Math.Sin(x * 6.28 / cell) * .5, ny = Math.Cos(y * 6.28 / cell) * .5; return C((int)(nx * 127 + 128), (int)(ny * 127 + 128), (int)(Math.Sqrt(1 - nx * nx - ny * ny) * 127 + 128)); }, TextureFormat.BC5, true);
            Material a = Lil("A", Red()), b = Lil("B", Blue());
            foreach (var (m, t) in new[] { (a, Bumps("bumps A", 32)), (b, Bumps("bumps B", 16)) }) { m.SetFloat("_UseBumpMap", 1); m.SetFloat("_UseShadow", 1); m.SetTexture("_BumpMap", t); }
            var was = Directions(a, .3f, .6f); var s = Two(a, b).Outfit(Pack);
            One(s, "normal maps");
            var made = (Texture2D)s.Materials()[0].GetTexture("_BumpMap");
            Assert.IsFalse(PokoPixels.IsSrgb(made), "a normal map is no color"); Assert.AreEqual(TextureFormat.BC5, made.format, "format");
            var mesh = ((SkinnedMeshRenderer)s.A.Only).sharedMesh; var uv = mesh.uv; var first = Enumerable.Range(0, 4).Select(i => mesh.vertices.ToList().FindIndex(v => (v - Corner(i)).sqrMagnitude < 1e-6f)).ToArray();
            Vector2 at = uv[first[0]] + (uv[first[1]] - uv[first[0]]) * ((.3f - .02f) / .96f) + (uv[first[3]] - uv[first[0]]) * ((.6f - .02f) / .96f); var now = GraphicsCard.Sample(made, at.x, at.y, 0);
            Assert.AreClose(was.x, now.X, .06, "X"); Assert.AreClose(was.y, now.Y, .06, "Y");
        }
        static Vector3 Corner(int i) => new Vector3(i == 1 || i == 2 ? .1f : 0, i > 1 ? .1f : 0, 0);
        static Vector2 Directions(Material m, float u, float v) { var p = GraphicsCard.Sample((Texture2D)m.GetTexture("_BumpMap"), u, v, 0); return new Vector2(p.X, p.Y); }

        [Test("PackTextures: the blocks of a texture that is only moved stay as they are, bit by bit")]
        public void MovesBlocks()
        {
            var s = Two(Lil("A", Picture("noise A", 128, Noise(1))), Lil("B", Picture("noise B", 128, Noise(2))), new Rect(0, 0, 1, 1)).Run(false, new[] { "MergeMeshes", "MergeSlots", "MergeMaterials", "PackTextures" }, 1.5f);
            One(s, "two textures"); Assert.AreEqual(TextureFormat.DXT1, s.Now().format, "format");
        }

        [Test("PackTextures: without the comparison of pictures the colors are right as well")]
        public void NeedsNoLook()
        {
            var glow = Picture("glow", 128, Checker(16, C(255, 200, 40), C(0, 0, 0)));
            foreach (var on in new[] { false, true })
            {
                var s = new Studio(false); Material a = Lil("A", Red()), b = Lil("B", Blue()); b.SetColor("_Color", new Color(.7f, .9f, 1));
                if (on) { b.SetFloat("_UseEmission", 1); b.SetTexture("_EmissionMap", glow); b.SetTextureScale("_EmissionMap", new Vector2(2, 1)); }
                s.Cloth("Coat", 0, .1f, a); s.Cloth("Shirt", .2f, .1f, b); s.Outfit(Pack);
                Assert.AreEqual(0, s.Report.LooksChecked, "looks");
            }
        }

        [Test("PackTextures: a sheet that looks different is taken back, and then every mesh is what it was")]
        public void TakesBack()
        {
            var s = Two(Lil("A", Red()), Lil("B", Blue()));
            // every picture after the first one is dark, as if something had gone wrong
            Camera.Broken = n => n >= 8;
            try { s.Outfit("MergeMeshes", "MergeSlots", "MergeMaterials", "PackTextures"); } finally { Camera.Broken = null; }
            Apart(s, "taken back"); Assert.IsGreater(0, s.Report.LooksUndone, "taken back"); Assert.AreEqual("red, blue", string.Join(", ", s.Textures().Select(t => t.name)), "textures");
        }
    }
}
