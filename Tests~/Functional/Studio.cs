// An avatar whose textures have pixels, and a way to see whether its surfaces still have the same colors.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>
    /// A <see cref="TestAvatar"/> with a graphics card (<see cref="GraphicsCard"/>). Every run compares the color of all surfaces before and after, at the distance from which
    /// the tool itself looks, and fails when a texture, a mesh or a material of the project was changed.
    /// </summary>
    internal sealed class Studio
    {
        /// <summary>A difference that the tool may leave, of 255. It is the limit of its own pictures.</summary>
        public const float Same = 6;
        public readonly TestAvatar A = new TestAvatar();
        public PokoReport Report => A.Report;
        /// <summary>Where the colors differ the most after the last run, and by how much.</summary>
        public float Worst { get; private set; }
        public string Where { get; private set; } = "";
        /// <summary>How far the edge of something cut out has moved after the last run, in pixels seen from near.</summary>
        public float Edge { get; private set; }

        public Studio(bool look = true)
        {
            GraphicsCard.On = true;
            A.Settings.CheckLook = look;
            // the pictures of TestAvatar compare names, and these change on an Atlas
            A.Looks.Clear();
        }

        /// <summary>No graphics card, and nothing kept from another test.</summary>
        /// <summary>The folder of the project for tests that do not make one of their own, so that nothing is ever written into the repository.</summary>
        static readonly string Work = Empty();
        static string Empty()
        {
            var at = Path.Combine(Path.GetTempPath(), "poko-work-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(at);
            AppDomain.CurrentDomain.ProcessExit += (_, __) => { Directory.SetCurrentDirectory(Path.GetTempPath()); try { Directory.Delete(at, true); } catch (IOException) { } };
            return at;
        }

        internal static void Reset() => Clean();
        [BeforeEach]
        static void Clean() { Directory.SetCurrentDirectory(Work); GraphicsCard.On = false; Camera.Broken = null; Camera.Asleep = false; Application.Batch = true; EditorWindow.Hovered = null; VRC.SDKBase.Editor.VRCSdkControlPanel.Open = null; VRC.SDKBase.Editor.VRCSdkControlPanel.Builder = null; UnityEngine.Networking.UnityWebRequest.Sent.Clear(); PokoMemory.Place = null; PokoPixels.Pretend = null; EditorPrefs.Kept.Clear(); SessionState.Clear(); Debug.Expected = null; }

        // ---------------------------------------------------------------- shaders

        static readonly Dictionary<string, Shader> Shaders = new Dictionary<string, Shader>();

        /// <summary>"name" is a texture, "name:1" a number, "name#1,1,1,1" a color and "name=0,1,1,1" a vector.</summary>
        static Shader Shader(string name, string settings) => Shaders.TryGetValue(name, out var s) ? s : Shaders[name] = settings.Split(' ').Aggregate(new Shader { name = name, Queue = name.Contains("Transparent") ? 3000 : name.Contains("Cutout") ? 2450 : 2000 }, (x, n) =>
        {
            var at = n.IndexOfAny(new[] { ':', '#', '=' });
            if (at < 0) return x.With(n, ShaderPropertyType.Texture);
            var v = n.Substring(at + 1).Split(',').Select(p => float.Parse(p, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return n[at] == ':' ? x.With(n.Substring(0, at), ShaderPropertyType.Float, v[0]) : x.With(n.Substring(0, at), n[at] == '#' ? ShaderPropertyType.Color : ShaderPropertyType.Vector, 0, new Vector4(v[0], v[1], v[2], v[3]));
        });

        const string LilSettings = "_MainTex _Color#1,1,1,1 _MainTexHSVG=0,1,1,1 _MainTex_ScrollRotate=0,0,0,0 _Cutoff:.5 _UseDither:0 _StencilComp:8 _DstBlend:0 _UseParallax:0 _ShiftBackfaceUV:0 "
            + "_UseMain2ndTex:0 _Main2ndTex _Color2nd#1,1,1,1 _Main2ndTex_UVMode:0 _Main2ndBlendMask _Main2ndTexAlphaMode:0 _UseMain3rdTex:0 _Main3rdTex _Color3rd#1,1,1,1 _Main3rdTex_UVMode:0 "
            + "_AlphaMaskMode:0 _AlphaMask _AlphaMaskScale:1 _AlphaMaskValue:0 _UseBumpMap:0 _BumpMap _BumpScale:1 "
            + "_UseShadow:0 _ShadowStrength:1 _ShadowStrengthMask _ShadowStrengthMaskLOD:0 _ShadowBorderMask _ShadowColor#.82,.76,.85,1 _ShadowColorTex _ShadowBorder:.5 _ShadowBlur:.1 _ShadowColorType:0 "
            + "_UseEmission:0 _EmissionColor#1,1,1,1 _EmissionMap _EmissionMap_UVMode:0 _EmissionMap_ScrollRotate=0,0,0,0 _EmissionBlend:1 _EmissionBlendMask "
            + "_UseMatCap:0 _MatCapTex _MatCapColor#1,1,1,1 _MatCapBlend:1 _MatCapBlendMask _MatCapLod:0 _MatCapBlendMode:1 _UseReflection:0 _Smoothness:1 _SmoothnessTex _Metallic:0 _MetallicGlossMap _ApplySpecular:1 _ApplyReflection:0 _ReflectionColor#1,1,1,1 "
            + "_OutlineTex _OutlineColor#.6,.5,.6,1 _OutlineWidth:.08 _OutlineWidthMask _DissolveParams=0,0,.5,.1 _DissolveMask";
        public static Material Lil(string name, Texture main = null, string kind = "") => New(Shader(kind == "" ? "lilToon" : "Hidden/lilToon" + kind, LilSettings), name, main);
        public static Material Poi(string name, Texture main = null) => New(Shader(".poiyomi/Poiyomi Toon", "_MainTex _Color#1,1,1,1 _Mode:0 _Cutoff:.5 _AlphaMod:0 _AlphaDithering:0 _AlphaToCoverage:0 _StencilComp:8 _DstBlend:0 _BumpMap _BumpScale:1 _EnableEmission:0 _EmissionMap _EmissionColor#1,1,1,1 _EmissionStrength:1 _EmissionMask"), name, main);
        public static Material Standard(string name, Texture main = null) => New(Shader("Standard", "_MainTex _Color#1,1,1,1 _Cutoff:.5 _Glossiness:.5 _Metallic:0 _MetallicGlossMap _BumpMap _BumpScale:1 _OcclusionMap _EmissionMap _EmissionColor#0,0,0,1 _DstBlend:0"), name, main);
        public static Material Plain(string name, Texture main = null, string shader = "Unlit/Texture") => New(Shader(shader, "_MainTex _Color#1,1,1,1 _Cutoff:.5"), name, main);
        static Material New(Shader s, string name, Texture main) { var m = new Material(s) { name = name }; if (main) m.SetTexture("_MainTex", main); return m; }

        // ---------------------------------------------------------------- pictures

        public static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)Math.Clamp(r, 0, 255), (byte)Math.Clamp(g, 0, 255), (byte)Math.Clamp(b, 0, 255), (byte)Math.Clamp(a, 0, 255));
        public static Func<int, int, Color32> Checker(int cell, Color32 a, Color32 b) => (x, y) => (x / cell + y / cell) % 2 == 0 ? a : b;
        /// <summary>Soft colors that change slowly, like painted cloth.</summary>
        public static Func<int, int, Color32> Soft(int size, int r, int g, int b) => (x, y) => C(r + (int)(40 * Math.Sin(x * 6.28 / size)), g + (int)(40 * Math.Cos(y * 6.28 / size)), b + (int)(30 * Math.Sin((x + y) * 6.28 / size)));
        /// <summary>A different color for every pixel, which no smaller version can keep.</summary>
        public static Func<int, int, Color32> Noise(int seed) => (x, y) => { var h = (uint)(x * 374761393 + y * 668265263 + seed * 974634777); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16; return C((int)(h & 255), (int)(h >> 8 & 255), (int)(h >> 16 & 255)); };
        public static Texture2D Picture(string name, int size, Func<int, int, Color32> pixel, TextureFormat format = TextureFormat.DXT1, bool linear = false) { GraphicsCard.On = true; return Texture2D.Of(name, size, size, format, linear, pixel); }

        // ---------------------------------------------------------------- clothes

        /// <summary>A flat piece of cloth on the hips, with one square for every material slot.</summary>
        /// <param name="size">Its side in metres.</param>
        /// <param name="parts">Every material with the part of the UV that it shows.</param>
        public SkinnedMeshRenderer Cloth(string name, float x, float size, params (Material m, Rect uv)[] parts)
        {
            var mesh = new Mesh { name = name }; var at = new List<Vector3>(); var uvs = new List<Vector2>();
            foreach (var (_, uv) in parts)
            {
                var y = at.Count / 4 * size * 1.1f;
                at.AddRange(new[] { new Vector3(x, y, 0), new Vector3(x + size, y, 0), new Vector3(x + size, y + size, 0), new Vector3(x, y + size, 0) });
                uvs.AddRange(new[] { new Vector2(uv.x, uv.y), new Vector2(uv.xMax, uv.y), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.x, uv.yMax) });
            }
            mesh.SetVertices(at); mesh.normals = at.Select(_ => Vector3.forward).ToArray(); mesh.tangents = at.Select(_ => new Vector4(1, 0, 0, 1)).ToArray(); mesh.SetUVs(0, uvs); mesh.subMeshCount = parts.Length;
            for (var i = 0; i < parts.Length; i++) mesh.SetTriangles(new[] { 0, 1, 2, 2, 3, 0 }.Select(v => v + i * 4).ToArray(), i);
            var g = new GameObject(name); g.transform.SetParent(A.Root.transform, false);
            mesh.bindposes = new[] { A.Hips.worldToLocalMatrix * g.transform.localToWorldMatrix };
            using (var counts = new Unity.Collections.NativeArray<byte>(at.Select(_ => (byte)1).ToArray(), Unity.Collections.Allocator.Temp))
            using (var weights = new Unity.Collections.NativeArray<BoneWeight1>(at.Select(_ => new BoneWeight1 { boneIndex = 0, weight = 1 }).ToArray(), Unity.Collections.Allocator.Temp)) mesh.SetBoneWeights(counts, weights);
            var r = g.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh; r.bones = new[] { A.Hips }; r.rootBone = A.Hips; r.localBounds = new Bounds(mesh.bindposes[0].MultiplyPoint3x4(mesh.bounds.center), mesh.bounds.size); r.sharedMaterials = parts.Select(p => p.m).ToArray();
            return r;
        }
        public SkinnedMeshRenderer Cloth(string name, float x, float size, params Material[] materials) => Cloth(name, x, size, materials.Select(m => (m, All)).ToArray());
        public static readonly Rect All = new Rect(.02f, .02f, .96f, .96f);

        // ---------------------------------------------------------------- running

        public Studio Outfit(params string[] options) => Run(false, options);
        public Studio Baked(params string[] options) => Run(true, options);

        /// <summary>Runs a stage, and fails when a surface has another color afterwards.</summary>
        public Studio Run(bool baked, string[] options, float same = Same)
        {
            var pixels = Textures().ToDictionary(t => t, t => Hash(t));
            var before = Surfaces(A.Root);
            if (baked) A.Baked(options); else A.Outfit(options);
            foreach (var t in pixels) Assert.AreEqual(t.Value, Hash(t.Key), "the pixels of a texture of the project: " + t.Key.name);
            Compare(before, Surfaces(A.Root));
            Assert.IsTrue(Worst <= same, $"the colors stay: {Where} differs by {Worst:0.0} of 255 with {string.Join("+", options)}\n{string.Join("\n", Report.DebugLines.Where(l => l.Contains("[sheet]") || l.Contains("[look]")))}");
            Assert.AreEqual(0, Report.Lines.Count(l => l.Key == "log.skipped" || l.Key == "log.noGraphics"), "steps that failed: " + string.Join("\n", Report.Lines.Where(l => l.Key == "log.skipped" || l.Key == "log.noGraphics").Select(l => l.Key + " " + string.Join(" ", l.Args)).Concat(Report.DebugLines)));
            return this;
        }

        static int Hash(Texture2D t) { var h = new HashCode(); h.AddBytes(t.Raw); return h.ToHashCode(); }

        public Material[] Materials() => A.Root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToArray();
        /// <summary>All textures with pixels that the avatar uses now.</summary>
        public Texture2D[] Textures() => Materials().SelectMany(m => m.GetTexturePropertyNames().Select(m.GetTexture)).OfType<Texture2D>().Where(t => t.HasPixels).Distinct().ToArray();
        public long Bytes() => Textures().Sum(t => PokoPixels.Bytes(t));
        public Texture2D Now(string property = "_MainTex", int material = 0) => (Texture2D)Materials()[material].GetTexture(property);
        public string Sizes() => string.Join(", ", Textures().Select(t => $"{t.name} {t.width}x{t.height} {t.format}"));

        // ---------------------------------------------------------------- what a surface looks like

        sealed class Surface { public string Name; public PokoShade Shade; public Vector3[] At; public Vector2[][] Uv; }

        /// <summary>Every triangle by the place of its corners, so that it is found again in a mesh that was built anew.</summary>
        static Dictionary<string, List<Surface>> Surfaces(GameObject root)
        {
            var all = new Dictionary<string, List<Surface>>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var s = r as SkinnedMeshRenderer; var mesh = s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh; var channels = PokoShade.Channels(mesh); var vertices = mesh.vertices;
                var bones = s ? Enumerable.Range(0, s.bones.Length).Select(i => s.bones[i] ? s.bones[i].localToWorldMatrix * mesh.bindposes[i] : Matrix4x4.identity).ToArray() : null;
                if (s) { var w = mesh.GetAllBoneWeights(); var at = 0; var counts = mesh.GetBonesPerVertex(); for (var v = 0; v < vertices.Length; v++) { vertices[v] = bones[w[at].boneIndex].MultiplyPoint3x4(vertices[v]); at += counts[v]; } }
                else for (var v = 0; v < vertices.Length; v++) vertices[v] = r.transform.TransformPoint(vertices[v]);
                for (var slot = 0; slot < mesh.subMeshCount; slot++)
                {
                    var m = r.sharedMaterials[slot]; var shade = new PokoShade(m); var n = mesh.GetIndices(slot);
                    for (var i = 0; i < n.Length; i += 3)
                    {
                        string Key(int v) => $"{vertices[v].x:0.000},{vertices[v].y:0.000},{vertices[v].z:0.000}";
                        var corners = new[] { n[i], n[i + 1], n[i + 2] }.OrderBy(Key, StringComparer.Ordinal).ToArray(); var key = string.Join(" ", corners.Select(Key));
                        if (!all.TryGetValue(key, out var l)) all[key] = l = new List<Surface>();
                        l.Add(new Surface { Name = m.name, Shade = shade, At = corners.Select(v => vertices[v]).ToArray(), Uv = channels.Select(c => corners.Select(v => c[v]).ToArray()).ToArray() });
                    }
                }
            }
            return all;
        }

        const int Block = 8, Places = 14;
        /// <summary>Pixels for one metre, a little less than what the tool takes as the best that an eye can see.</summary>
        const float Near = 3000;

        /// <summary>Like PokoLook: the average of small blocks of pixels, once with and once without the sign of the difference.</summary>
        void Compare(Dictionary<string, List<Surface>> before, Dictionary<string, List<Surface>> after)
        {
            Worst = Edge = 0; Where = "";
            foreach (var kv in before)
            {
                Assert.IsTrue(after.TryGetValue(kv.Key, out var now) && now.Count == kv.Value.Count, "a surface of " + kv.Value[0].Name + " is gone");
                for (var i = 0; i < now.Count; i++)
                {
                    Surface x = kv.Value[i], y = now[i]; Vector3 a = x.At[1] - x.At[0], b = x.At[2] - x.At[0];
                    foreach (var far in new[] { 1f, 4f })
                    {
                        float size = Near / far, area = Vector3.Cross(a, b).magnitude * size * size, stepA = 1 / (a.magnitude * size), stepB = 1 / (b.magnitude * size); float[] fx = PokoShade.Spread(x.Uv, area), fy = PokoShade.Spread(y.Uv, area);
                        for (var place = 0; place < Places * Places; place++)
                        {
                            float u = (place % Places + .5f) / Places, v = (place / Places + .5f) / Places; if (u + v + Block * (stepA + stepB) > 1) continue; // the whole block has to lie on the surface
                            int r = 0, g = 0, l = 0, all = 0, other = 0;
                            for (var k = 0; k < Block * Block; k++)
                            {
                                float p = u + k % Block * stepA, q = v + k / Block * stepB;
                                bool seen = x.Shade.At(x.Uv, 1 - p - q, p, q, fx, out var c), still = y.Shade.At(y.Uv, 1 - p - q, p, q, fy, out var d);
                                // where the edge is gets measured on its own
                                if (seen != still) other++;
                                if (!seen || !still) continue;
                                int dr = c.r - d.r, dg = c.g - d.g, db = c.b - d.b; r += dr; g += dg; l += db; all += Math.Max(Math.Abs(dr), Math.Max(Math.Abs(dg), Math.Abs(db)));
                            }
                            var off = Math.Max(Math.Max(Math.Abs(r), Math.Max(Math.Abs(g), Math.Abs(l))), all * .75f) / (Block * Block);
                            Edge = Math.Max(Edge, (float)other / Block);
                            if (off > Worst) { Worst = off; Where = $"{x.Name} at {u:0.00},{v:0.00} from {(far == 1 ? "near" : "further away")}"; }
                        }
                    }
                }
            }
        }
    }
}
