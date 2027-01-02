// A camera that draws without a graphics card, for the before/after pictures of PokoLook. Materials can be seen from both sides and have no light and shade.
// PokoShade says what color a surface has: that is where the tests know what lilToon, Poiyomi and the simple shaders make of their textures.
using System;
using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public sealed class Camera : Behaviour
    {
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public float fieldOfView { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public bool allowHDR { get; set; }
        public bool allowMSAA { get; set; }
        public CameraType cameraType { get; set; }
        public RenderingPath renderingPath { get; set; }
        public Scene scene { get; set; }
        public RenderTexture targetTexture { get; set; }
        public int cullingMask { get; set; }
        public static Camera main => throw new NotSupportedException();
        /// <summary>Draws nothing, for tests that only count pictures.</summary>
        internal static bool Asleep;
        /// <summary>For a test: says for which pictures, counted from the first one, something has gone wrong.</summary>
        internal static Func<int, bool> Broken { set { _broken = value; _drawn = 0; } }
        static Func<int, bool> _broken;
        static int _drawn;

        /// <summary>Like Unity: solid materials first, and they hide what is behind them. Then the see-through ones by queue and from far to near, measured to the middle of their meshes.</summary>
        public void Render()
        {
            if (Asleep) return;
            int w = targetTexture.width, h = targetTexture.height;
            var pixels = targetTexture.Pixels = Enumerable.Repeat((Color32)backgroundColor, w * h).ToArray();
            var depth = Enumerable.Repeat(farClipPlane, w * h).ToArray();
            var view = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse;
            if (_broken != null && _broken(_drawn++)) { Array.Clear(pixels, 0, pixels.Length); return; }
            var draws = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(false)).Where(r => r.enabled).SelectMany(r =>
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var at = view * r.transform.localToWorldMatrix;
                var far = at.MultiplyPoint3x4(mesh.bounds.center).z;
                // a slot without a material is not drawn
                return r.sharedMaterials.Select((m, slot) => (m, slot)).Where(x => x.m).Select(x => (x.m, mesh, x.slot, at, solid: x.m.renderQueue < 2500, far));
            });
            foreach (var d in draws.OrderBy(d => d.m.renderQueue).ThenBy(d => d.solid ? 0 : -d.far))
            {
                // how much of the world is seen at a distance of one
                var half = orthographic ? orthographicSize : Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2);
                var points = d.mesh.vertices.Select(d.at.MultiplyPoint3x4).Select(p => { var s = orthographic ? half : half * p.z; return new Vector3((p.x / s + 1) * w / 2, (p.y / s + 1) * h / 2, p.z); }).ToArray();
                var shade = new PokoShade(d.m); var uvs = shade.Flat ? null : PokoShade.Channels(d.mesh);
                var n = d.mesh.GetIndices(d.slot);
                for (var i = 0; i + 2 < n.Length; i += 3)
                {
                    Vector3 a = points[n[i]], b = points[n[i + 1]], c = points[n[i + 2]];
                    var all = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (all == 0) continue;
                    int left = Math.Max(0, (int)Math.Min(a.x, Math.Min(b.x, c.x))), right = Math.Min(w - 1, (int)Math.Max(a.x, Math.Max(b.x, c.x)));
                    int low = Math.Max(0, (int)Math.Min(a.y, Math.Min(b.y, c.y))), high = Math.Min(h - 1, (int)Math.Max(a.y, Math.Max(b.y, c.y)));
                    Vector2[][] corners = uvs?.Select(u => new[] { u[n[i]], u[n[i + 1]], u[n[i + 2]] }).ToArray();
                    var fine = corners == null ? null : PokoShade.Spread(corners, Mathf.Abs(all));
                    // one triangle after the other, because each of them can hide the ones before it
                    System.Threading.Tasks.Parallel.For(low, high + 1, y =>
                    {
                        for (var x = left; x <= right; x++)
                        {
                            float px = x + .5f, py = y + .5f;
                            var ofB = ((px - a.x) * (c.y - a.y) - (py - a.y) * (c.x - a.x)) / all;
                            var ofC = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) / all;
                            if (ofB < 0 || ofC < 0 || ofB + ofC > 1) continue;
                            var z = a.z + (b.z - a.z) * ofB + (c.z - a.z) * ofC;
                            if (z < nearClipPlane || z >= depth[y * w + x]) continue;
                            if (!shade.At(corners, 1 - ofB - ofC, ofB, ofC, fine, out var color)) continue;
                            pixels[y * w + x] = d.solid ? color : PokoShade.Over(color, pixels[y * w + x]);
                            if (d.solid) depth[y * w + x] = z;
                        }
                    });
                }
            }
        }
    }

    /// <summary>
    /// The color of a surface. Only what the tests need: the main texture with its color and limit, the second color texture, the glow with its mask, and the alpha mask.
    /// Every texture is read at its own place, so a part that lands somewhere else on an Atlas shows a wrong color.
    /// </summary>
    internal sealed class PokoShade
    {
        readonly Material _m;
        readonly bool _lil, _poi, _base;
        /// <summary>True when it has the same color everywhere.</summary>
        public readonly bool Flat;
        readonly Color _flat;

        public PokoShade(Material m)
        {
            _m = m;
            var name = m.shader.name;
            _lil = name.IndexOf("lilToon", StringComparison.OrdinalIgnoreCase) >= 0; _poi = name.IndexOf("poiyomi", StringComparison.OrdinalIgnoreCase) >= 0; _base = m.HasProperty("_BaseTexture");
            Flat = !m.GetTexturePropertyNames().Any(n => m.GetTexture(n) is Texture2D t && t.HasPixels);
            _flat = m.color;
        }

        /// <summary>The four UV channels, with zeros for those that a mesh does not have.</summary>
        public static Vector2[][] Channels(Mesh mesh) => Enumerable.Range(0, 4).Select(c => { var l = new List<Vector4>(); mesh.GetUVs(c, l); return l.Count == mesh.vertexCount ? l.Select(v => (Vector2)v).ToArray() : new Vector2[mesh.vertexCount]; }).ToArray();

        /// <summary>How much of the UV lies below one pixel, for the choice of the mip level. One number for every channel.</summary>
        /// <param name="area">Twice the pixels that the triangle covers.</param>
        public static float[] Spread(Vector2[][] uvs, float area) => uvs.Select(uv => { Vector2 a = uv[1] - uv[0], b = uv[2] - uv[0]; return Mathf.Sqrt(Mathf.Abs(a.x * b.y - a.y * b.x) / area); }).ToArray();

        float F(string n, float otherwise = 0) => _m.HasProperty(n) ? _m.GetFloat(n) : otherwise;
        static Color Linear(Vector4 c) => new Color(GraphicsCard.ToLinear(c.x), GraphicsCard.ToLinear(c.y), GraphicsCard.ToLinear(c.z), c.w);
        Color Tint(string n) => _m.HasProperty(n) ? Linear(_m.GetVector(n)) : new Color(1, 1, 1, 1);

        Color Read(string n, Vector2 uv, float fine, bool tiled = true)
        {
            if (!_m.HasProperty(n) || !(_m.GetTexture(n) is Texture2D t) || !t || !t.HasPixels) return new Color(1, 1, 1, 1);
            if (tiled) { Vector2 s = _m.GetTextureScale(n), o = _m.GetTextureOffset(n); uv = new Vector2(uv.x * s.x + o.x, uv.y * s.y + o.y); fine *= Mathf.Sqrt(Mathf.Abs(s.x * s.y)); }
            var v = GraphicsCard.Sample(t, uv.x, uv.y, Mathf.Log(Mathf.Max(1, fine * Mathf.Sqrt((float)t.width * t.height)), 2) + t.mipMapBias, true);
            return new Color(v.X, v.Y, v.Z, v.W);
        }

        /// <summary>False when nothing is drawn there.</summary>
        public bool At(Vector2[][] uvs, float a, float b, float c, float[] spread, out Color32 color)
        {
            if (Flat || uvs == null) { color = _flat; return true; }
            Vector2 Uv(int channel) { var u = uvs[channel]; return new Vector2(u[0].x * a + u[1].x * b + u[2].x * c, u[0].y * a + u[1].y * b + u[2].y * c); }
            float fine = spread[0]; int second = (int)F("_Main2ndTex_UVMode"), lit = (int)F(_lil ? "_EmissionMap_UVMode" : "_EmissionMapUV"), masked = (int)F("_EmissionMaskUV");
            var uv = Uv(0); var v = Read(_base ? "_BaseTexture" : "_MainTex", uv, fine, !_base);
            if (_lil && _m.HasProperty("_MainTexHSVG")) PokoPixels.ToneCorrection(ref v.r, ref v.g, ref v.b, _m.GetVector("_MainTexHSVG"));
            v *= Tint(_m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color");
            if (_lil)
            {
                // most textures of lilToon follow the tiling of the main one
                Vector2 s = _m.GetTextureScale("_MainTex"), o = _m.GetTextureOffset("_MainTex"); var main = new Vector2(uv.x * s.x + o.x, uv.y * s.y + o.y);
                if (F("_UseMain2ndTex") != 0) { var d = Read("_Main2ndTex", Uv(second), spread[second]) * Tint("_Color2nd"); var k = d.a * Read("_Main2ndBlendMask", main, fine).r; v = new Color(Mathf.Lerp(v.r, d.r, k), Mathf.Lerp(v.g, d.g, k), Mathf.Lerp(v.b, d.b, k), v.a); }
                if (F("_AlphaMaskMode") == 1) v.a = Read("_AlphaMask", main, fine).r * F("_AlphaMaskScale", 1) + F("_AlphaMaskValue");
                else if (F("_AlphaMaskMode") == 2) v.a *= Read("_AlphaMask", main, fine).r * F("_AlphaMaskScale", 1) + F("_AlphaMaskValue");
                if (F("_UseEmission") != 0) v = Add(v, Read("_EmissionMap", Uv(lit), spread[lit]) * Tint("_EmissionColor"), Read("_EmissionBlendMask", main, fine).r);
                if (F("_UseShadow") != 0) { var k = Read("_ShadowStrengthMask", main, fine).r * .5f; v = new Color(v.r * (1 - k), v.g * (1 - k), v.b * (1 - k), v.a); }
            }
            else if (_poi && F("_EnableEmission") != 0) v = Add(v, Read("_EmissionMap", Uv(lit), spread[lit]) * Tint("_EmissionColor"), Read("_EmissionMask", Uv(masked), spread[masked]).r);
            color = new Color32(GraphicsCard.ToByte(GraphicsCard.ToSrgb(v.r)), GraphicsCard.ToByte(GraphicsCard.ToSrgb(v.g)), GraphicsCard.ToByte(GraphicsCard.ToSrgb(v.b)), GraphicsCard.ToByte(v.a));
            var name = _m.shader.name;
            if (name.IndexOf("Cutout", StringComparison.Ordinal) >= 0 || _poi && F("_Mode") == 1) return v.a + F("_AlphaMod") >= F("_Cutoff", .5f);
            return true;
        }

        static Color Add(Color a, Color glow, float share) => new Color(a.r + glow.r * glow.a * share, a.g + glow.g * glow.a * share, a.b + glow.b * glow.a * share, a.a);

        public static Color32 Over(Color32 a, Color32 under) { byte M(byte x, byte y) => (byte)((x * a.a + y * (255 - a.a)) / 255); return a.a == 255 ? a : new Color32(M(a.r, under.r), M(a.g, under.g), M(a.b, under.b), 255); }
    }
}
