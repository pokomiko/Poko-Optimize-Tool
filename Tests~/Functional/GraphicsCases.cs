// Runs in the tests and, copied into the tool, in Unity as well. What a real graphics card says is kept in Fixtures/graphics-card.txt,
// so the one in memory (GraphicsRuntime.cs) can be held against it. Uses nothing but the tool and Unity.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool
{
    internal static class GraphicsCases
    {
        const int Side = 64;

        static byte B(double v) => (byte)Math.Max(0, Math.Min(255, (int)v));
        static uint Mixed(int x, int y) { unchecked { var h = (uint)(x * 374761393 + y * 668265263); h = (h ^ h >> 13) * 1274126177; return h ^ h >> 16; } }

        /// <summary>Soft colors, hard edges, single pixels and a soft alpha: a little of everything.</summary>
        static Color32 Cloth(int x, int y)
        {
            var c = new Color32(B(128 + x), B(200 - y * 2), B(60 + (x + y)), B(x * 4.1));
            if ((x / 8 + y / 8) % 3 == 0) c = new Color32(30, 40, 220, 255);
            if (Mixed(x, y) % 23 == 0) c = new Color32(250, 240, 20, B(y * 4));
            return c;
        }
        static Color32 Bumps(int x, int y)
        {
            double nx = Math.Sin(x * .5) * .45 + ((x / 16 + y / 16) % 2 == 0 ? .2 : -.1), ny = Math.Cos(y * .35) * .4, nz = Math.Sqrt(1 - nx * nx - ny * ny);
            return new Color32(B(nx * 127.5 + 128), B(ny * 127.5 + 128), B(nz * 127.5 + 128), 255);
        }
        static Color32 Ball(int x, int y) { double d = Math.Sqrt((x - 40) * (x - 40) + (y - 44) * (y - 44)); return new Color32(B(255 - d * 9), B(230 - d * 7), B(200 - d * 5), 255); }

        static Texture2D Make(Func<int, int, Color32> pixel, bool linear, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = new Texture2D(Side, Side, TextureFormat.RGBA32, true, linear) { wrapMode = wrap, filterMode = FilterMode.Bilinear };
            t.SetPixels32(Enumerable.Range(0, Side * Side).Select(i => pixel(i % Side, i / Side)).ToArray());
            // every level is the average of the one before, as the tool makes them, because Unity has a way of its own
            var px = t.GetPixels32(); var cover = Enumerable.Repeat((byte)1, px.Length).ToArray();
            for (int m = 1, s = Side; m < t.mipmapCount; m++, s /= 2) { px = PokoPixels.Half(px, cover, s, s, !linear, false, out cover); t.SetPixels32(px, m); }
            t.Apply(false);
            return t;
        }

        /// <summary>Name of every case with its numbers.</summary>
        public static List<(string name, float[] values)> Run()
        {
            var all = new List<(string, float[])>();
            void Add(string name, IEnumerable<float> v) => all.Add((name, v.ToArray()));
            IEnumerable<float> Some(Color32[] px) => px.Where((_, i) => i % 7 == 0).SelectMany(p => new float[] { p.r, p.g, p.b, p.a });
            IEnumerable<float> Lost(PokoGraphics.Difference[] d) => d.SelectMany(x => new[] { x.Soft, x.Raw, x.Spot, x.Line, x.Contrast });
            var made = new List<UnityEngine.Object>();
            T Keep<T>(T o) where T : UnityEngine.Object { made.Add(o); return o; }
            using (var g = new PokoGraphics())
                try
                {
                    Texture2D color = Keep(Make(Cloth, false)), plain = Keep(Make(Cloth, true)), held = Keep(Make(Cloth, false, TextureWrapMode.Clamp)), normal = Keep(Make(Bumps, true)), ball = Keep(Make(Ball, false));
                    var shape = Keep(new Mesh { vertices = new[] { new Vector3(.1f, .1f), new Vector3(.9f, .2f), new Vector3(.45f, .85f) } });
                    shape.SetTriangles(new[] { 0, 1, 2 }, 0);
                    shape.RecalculateBounds();
                    var mask = g.Mask(Side, Side, false, false, new[] { (new PokoSurface.Slot { Shape = shape, Uv = shape.vertices.Select(v => (Vector2)v).ToArray(), Triangles = shape.GetTriangles(0), PerMetreU = new[] { 1f }, PerMetreV = new[] { 1f } }, new Vector4(1, 1, 0, 0)) });
                    Add("mask", PokoPixels.Read<byte>(mask).Select(b => (float)b).Where((_, i) => i % 5 == 0));
                    var keen = Enumerable.Repeat(.75f, Side / 16 * (Side / 16)).ToArray(); var none = new float[1];
                    foreach (var (name, t, reading) in new[]
                    {
                        ("color", color, new PokoReading()), ("plain", plain, new PokoReading()), ("clear", color, new PokoReading { Blend = true }), ("clamp", held, new PokoReading { Stretched = true }), ("red", plain, new PokoReading { Channels = new Vector4(1, 0, 0, 0) }),
                        ("edge", color, new PokoReading { Limits = new[] { (.5f, false), (.3f, true) }, OnlyAlpha = true })
                    })
                        foreach (var (w, h) in new[] { (32, 32), (48, 24), (64, 64) })
                            foreach (var over in new[] { false, true })
                            {
                                var small = g.Small(t, w, h, reading, over ? mask : null, w == 48 ? none : keen);
                                var key = $"{name} {w}x{h}{(over ? " masked" : "")}";
                                // what nobody sees can be anything
                                if (!over) Add("small " + key, Some(g.Pixels(small, PokoPixels.IsSrgb(t))));
                                Add("lost " + key, Lost(g.Compare(t, small, 0, reading, over ? mask : null, .8f)));
                                if (reading.Limits.Length > 0)
                                {
                                    var spread = Keep(new Texture2D(Side / 16, Side / 16, TextureFormat.RGFloat, false, true)); spread.SetPixelData(Enumerable.Range(0, 16).Select(i => new Vector2(2 + i % 4, 3)).ToArray(), 0); spread.Apply(false);
                                    Add("moved " + key, g.Moved(t, small, reading, over ? mask : null, spread));
                                }
                                g.Free(small);
                            }
                    var half = g.Small(color, 32, 32, new PokoReading(), null, keen); var large = g.Large(half, 96, 80, new PokoReading(), true);
                    Add("large", Some(g.Pixels(large, true))); Add("lost large", Lost(g.Compare(color, large, 0, new PokoReading(), null, 1))); g.Free(large); g.Free(half);
                    var direction = new PokoReading { Normal = true }; var bent = g.Small(normal, 24, 40, direction, null, keen); var mean = g.Small(normal, Side / 16, Side / 16, direction, null, none);
                    Add("normal", Some(g.Pixels(bent, false))); Add("lost normal", Lost(g.Compare(normal, bent, 0, direction, null, 1)));
                    var lights = new[] { PokoRelief.Shade(1, .5f, .1f, 1, .4f), PokoRelief.Rim(.8f, .5f, .6f, 3, .2f, .9f), PokoRelief.Shine(1, .5f, .1f, 40, .8f), PokoRelief.SoftShine(1, .2f, .5f) }.Concat(PokoRelief.Matcap(1, ball, new Vector4(1, 1, 0, 0), 1, .8f, 1, null)).ToArray();
                    var lit = g.Compare(normal, bent, direction, null, 1, mean, lights); for (var i = 0; i < lit.Length; i++) Add("lost light " + i, Lost(lit[i]));
                    g.Free(bent); g.Free(mean);
                    foreach (var over in new[] { false, true }) { var (least, most) = g.Range(color, 4, 4, new Vector2(16, 16), new PokoReading(), over ? mask : null); Add("range" + (over ? " masked" : ""), least.Concat(most).SelectMany(p => new float[] { p.r, p.g, p.b, p.a })); }
                    foreach (var (blur, wide, own) in new[] { (1.5f, false, false), (2f, false, true), (.1f, true, false) }) Add($"blurred {blur.ToString(CultureInfo.InvariantCulture)} {wide} {own}", Some(g.Blurred(ball, 32, 32, blur, wide, own)));
                    g.Free(mask);
                    // what the blocks of Unity mean
                    foreach (var f in new[] { TextureFormat.DXT1, TextureFormat.DXT5, TextureFormat.BC4, TextureFormat.BC5 })
                    {
                        var t = Keep(new Texture2D(16, 16, TextureFormat.RGBA32, false, true)); t.SetPixels32(Enumerable.Range(0, 256).Select(i => Cloth(i % 16, i / 16)).ToArray());
                        EditorUtility.CompressTexture(t, f, TextureCompressionQuality.Normal); t.Apply(false);
                        Add("blocks " + f, t.GetRawTextureData<byte>().ToArray().Select(b => (float)b)); Add("colors " + f, PokoPixels.Decode(t, 0).SelectMany(p => new float[] { p.r, p.g, p.b, p.a }));
                    }
                }
                finally { foreach (var o in made) UnityEngine.Object.DestroyImmediate(o); }
            return all;
        }

        public static string Text() => string.Join("\n", Run().Select(c => c.name + ";" + string.Join(",", c.values.Select(v => v.ToString("0.###", CultureInfo.InvariantCulture))))) + "\n";
    }
}
