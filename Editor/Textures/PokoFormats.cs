using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>Textures that stay on their own: unused ones are taken out, the others get the size and the format they need.</summary>
    internal sealed class PokoFormats
    {
        readonly PokoOptimizer _o;
        readonly PokoMaterials _materials;
        readonly Dictionary<Material, Material> _own = new Dictionary<Material, Material>();
        /// <summary>Pixels that one thread changes at a time.</summary>
        const int Row = 1 << 14;
        /// <summary>Set for the finished avatar: only textures of swapped materials are left to do then.</summary>
        readonly PokoSwaps _swaps;
        public PokoFormats(PokoOptimizer o, PokoMaterials materials, PokoSwaps swaps = null) { _o = o; _materials = materials; _swaps = swaps; }

        /// <summary>Takes textures out of settings that are switched off.</summary>
        public static int DropUnused(Material m, ISet<string> animated)
        {
            var s = PokoShader.Of(m);
            var count = 0;
            foreach (var n in m.GetTexturePropertyNames())
            {
                // people who block the shader see a simple one that VRChat makes from _MainTex and _Ramp
                if (!m.HasProperty(n) || !m.GetTexture(n) || n == "_Ramp" || s.Aliases.Contains(n) || !s.HasNoEffect(m, n, animated)) continue;
                m.SetTexture(n, null);
                count++;
            }
            return count;
        }

        Material Own(Material m)
        {
            if (_o.Store.Made(m)) return m;
            if (!_own.TryGetValue(m, out var copy)) _own[m] = copy = _o.Store.Add(PokoMaterials.Copy(m), m.name);
            return copy;
        }

        /// <summary>All materials of the avatar with the settings that are animated on their objects.</summary>
        /// <param name="locked">Those that have to stay as they are.</param>
        /// <param name="swaps">When given, the materials that the animator puts on count as well, with the settings that are animated where it does.</param>
        public static Dictionary<Material, HashSet<string>> Materials(PokoOptimizer o, out HashSet<Material> locked, PokoSwaps swaps = null)
        {
            locked = new HashSet<Material>(o.Usage.LockedMaterials.Where(m => m));
            swaps?.Lock(locked);
            var materials = new Dictionary<Material, HashSet<string>>();
            foreach (var r in o.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (PokoStats.EditorOnly(r.transform, o.Root.transform)) continue;
                var fixedHere = o.IsExcluded(r.transform);
                var animated = PokoMeshes.AnimatedSettings(o, r);
                foreach (var m in swaps == null ? r.sharedMaterials : r.sharedMaterials.Concat(swaps.On(r).Select(p => p.m)))
                {
                    if (!m) continue;
                    if (fixedHere) locked.Add(m);
                    if (!materials.TryGetValue(m, out var set)) materials[m] = set = new HashSet<string>();
                    set.UnionWith(animated);
                }
            }
            return materials;
        }

        public void Run()
        {
            var animated = Materials(_o, out var locked, _swaps);
            var materials = animated.Keys.ToList();
            if (_o.Options.RemoveUnusedTextures)
            {
                var count = 0;
                foreach (var m in materials.Where(m => !locked.Contains(m) && (_swaps == null || _swaps.Free.Contains(m))))
                {
                    var s = PokoShader.Of(m);
                    if (m.GetTexturePropertyNames().Any(n => m.HasProperty(n) && m.GetTexture(n) && !s.Aliases.Contains(n) && s.HasNoEffect(m, n, animated[m]))) count += DropUnused(Own(m), animated[m]);
                }
                if (count > 0) _o.Report.Done(PokoZone.Texture, "log.unusedTextures", count);
                if (_swaps != null) DropLeftovers(materials.Where(m => !locked.Contains(m)));
            }
            if (_o.Detail != null) Shrink(materials, locked);
            // before the renderers, because nothing may be shown that the animator can not put back
            if (_swaps != null && _own.Count > 0) _swaps.Replace(_own);
            _materials.Replace(_own);
        }

        /// <summary>People who block the shader see one that VRChat makes for them, and that one takes over these textures.</summary>
        static readonly HashSet<string> Fallback = new HashSet<string> { "_MainTex", "_MetallicGlossMap", "_SpecGlossMap", "_BumpMap", "_ParallaxMap", "_OcclusionMap", "_EmissionMap", "_DetailMask", "_DetailAlbedoMap", "_DetailNormalMap", "_MatCap", "_Ramp" };
        /// <summary>Parts of the names that worlds and Unity itself give to shaders. A shader can read those without listing them as a setting.</summary>
        static readonly string[] Shared = { "udon", "audio", "vrc", "ltcgi", "camera", "grab", "background", "depth", "screen", "light", "shadowmap", "unity", "video", "global", "dfg" };

        /// <summary>
        /// A material remembers the textures of every shader it ever had, and they are uploaded with it. Takes out those that the present shader does not know.
        /// Only done on the finished avatar, because a tool that changes the shader during the build could still want them.
        /// </summary>
        void DropLeftovers(IEnumerable<Material> materials)
        {
            var count = 0;
            foreach (var m in materials)
            {
                var names = Leftovers(m);
                if (names.Count == 0) continue;
                using (var so = new SerializedObject(Own(m)))
                {
                    foreach (var (name, texture) in Saved(so)) if (names.Contains(name)) { texture.objectReferenceValue = null; count++; }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            if (count > 0) _o.Report.Done(PokoZone.Texture, "log.oldTextures", count);
        }

        static IEnumerable<(string name, SerializedProperty texture)> Saved(SerializedObject material)
        {
            var all = material.FindProperty("m_SavedProperties.m_TexEnvs");
            for (var i = 0; all != null && i < all.arraySize; i++)
            {
                var one = all.GetArrayElementAtIndex(i);
                var texture = one.FindPropertyRelative("second.m_Texture");
                if (texture != null && texture.objectReferenceValue) yield return (one.FindPropertyRelative("first").stringValue, texture);
            }
        }

        /// <summary>The names of textures from an earlier shader that nothing can show any more. Empty when the present shader is not known well enough.</summary>
        internal static HashSet<string> Leftovers(Material m)
        {
            var none = new HashSet<string>();
            // a shader that is missing or broken knows no settings at all
            if (!m.shader || !m.shader.isSupported || m.shader.GetPropertyCount() == 0 || !PokoShader.Of(m).Packs) return none;
            using (var so = new SerializedObject(m))
                return new HashSet<string>(Saved(so).Select(s => s.name).Where(n => !m.HasProperty(n) && !Fallback.Contains(n) && !Shared.Any(s => n.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0)));
        }

        void Shrink(List<Material> materials, HashSet<Material> locked)
        {
            var users = new Dictionary<Texture2D, List<Material>>();
            foreach (var m in materials.Concat(locked).Distinct())
                foreach (var n in m.GetTexturePropertyNames())
                {
                    var now = _own.TryGetValue(m, out var c) ? c : m;
                    if (!now.HasProperty(n) || !(now.GetTexture(n) is Texture2D t) || !t) continue;
                    if (!users.TryGetValue(t, out var l)) users[t] = l = new List<Material>();
                    if (!l.Contains(m)) l.Add(m);
                }
            int smaller = 0, fitted = 0; long saved = 0, less = 0;
            _o.Detail.Expect(users.Keys);
            foreach (var kv in users)
            {
                var t = kv.Key;
                // the others were decided before, and nothing is made smaller twice
                if (_swaps != null && (PokoStore.IsOurs(t) || !kv.Value.Any(_swaps.Free.Contains))) continue;
                if (kv.Value.Any(locked.Contains) || !_o.Detail.Free(t)) continue;
                var at = _o.Detail.Whole(t);
                var format = _o.Detail.FormatFor(t);
                _o.Detail.ForgetDecided(new[] { t });
                if (at == Vector2Int.zero && format == (PokoPixels.Plain(t) ?? PokoPixels.WithoutCrunch(t.format))) continue;
                var copy = Copy(t, at, format);
                long was = PokoPixels.Bytes(t), now = PokoPixels.Bytes(copy);
                if (now >= was) { _o.Store.Drop(copy); continue; }
                Use(kv.Value, t, copy);
                _o.Blur.Follow(t, copy);
                // listed with the others that have a blur
                if (_o.Blur.IsDraft(t)) continue;
                if (at != Vector2Int.zero) { fitted++; less += was - now; } else { smaller++; saved += was - now; }
                _o.Report.Textures.Add(new PokoTextureLine("", new[] { t }, new[] { copy }));
            }
            if (fitted > 0) _o.Report.Done(PokoZone.Texture, "log.fit", fitted, (less / 1048576f).ToString("0.0"));
            if (smaller > 0) _o.Report.Done(PokoZone.Texture, "log.formats", smaller, (saved / 1048576f).ToString("0.0"));
        }

        void Use(List<Material> users, Texture2D old, Texture2D now)
        {
            foreach (var m in users)
            {
                var own = Own(m);
                foreach (var n in own.GetTexturePropertyNames()) if (own.HasProperty(n) && own.GetTexture(n) == old) own.SetTexture(n, now);
            }
        }

        /// <summary>
        /// The same texture in another size and format. Compressed blocks are taken over exactly where the format allows it,
        /// and all smaller levels come from those of the original, so it looks the same from further away.
        /// </summary>
        Texture2D Copy(Texture2D t, Vector2Int at, TextureFormat format)
        {
            int w = PokoStep.Size(t.width, at.x), h = PokoStep.Size(t.height, at.y);
            var block = PokoPixels.BlockOf(t);
            var colors = format == TextureFormat.DXT1 && block == PokoPixels.Block.Bc3;
            // a half or a quarter of both sides is a mip level of the original
            var keep = at.x == at.y && at.x % 2 == 0 && (colors || block != PokoPixels.Block.None && PokoPixels.Plain(t) == format);
            bool red = format == TextureFormat.BC4, normal = format == TextureFormat.BC5, from = PokoPixels.IsSrgb(t), srgb = from && !red && !normal;
            var alpha = _o.Detail.ReadsAlpha(t);
            Color32[] Stored(Color32[] px) => PokoFormats.Stored(px, format, from, alpha);
            var again = !keep || at != Vector2Int.zero;
            var mips = t.mipmapCount > 1;
            Texture2D Make()
            {
                var first = again ? Stored(_o.Detail.Pixels(t, w, h, true)) : null;
                Texture2D made = null;
                if (keep && mips) made = Exact(t, at.x / 2, format, colors, first);
                return made ? made : PokoPixels.Compress(w, h, format, mips, !srgb, m =>
                {
                    if (m == 0) { var top = first ?? Stored(PokoPixels.Decode(t, 0)); first = null; return top; }
                    int mw = Math.Max(1, w >> m), mh = Math.Max(1, h >> m), level = 0;
                    var better = again ? _o.Detail.Level(t, mw, mh) : null;
                    if (better != null) return Stored(better);
                    // the next larger level of the original; the last ones can be missing there
                    while (level + 1 < t.mipmapCount && Math.Max(1, t.width >> level + 1) >= mw && Math.Max(1, t.height >> level + 1) >= mh) level++;
                    return Stored(PokoPixels.Average(PokoPixels.Decode(t, level), Math.Max(1, t.width >> level), Math.Max(1, t.height >> level), mw, mh, from, PokoPixels.IsNormalMap(t)));
                });
            }
            var key = default(Hash128);
            // blocks that are only taken over are there in a moment
            if (again && (key = _o.Detail.Id(t)).isValid) { key.Append("copy"); key.Append(new[] { w, h, (int)format, PokoPixels.IsNormalMap(t) ? 1 : 0 }); key.Append(Application.unityVersion); key.Append(PokoMemory.Rules); }
            var copy = _o.Detail.Vault.Of(key, w, h, format, mips, !srgb, Make);
            copy.Apply(false, false);
            // larger pixels would show more of the other side of a texture that repeats, also where no surface goes on behind its border
            copy.wrapModeU = at != Vector2Int.zero && t.wrapModeU == TextureWrapMode.Repeat && _o.Detail.StopsU(t) ? TextureWrapMode.Clamp : t.wrapModeU;
            copy.wrapModeV = at != Vector2Int.zero && t.wrapModeV == TextureWrapMode.Repeat && _o.Detail.StopsV(t) ? TextureWrapMode.Clamp : t.wrapModeV;
            copy.filterMode = t.filterMode; copy.anisoLevel = t.anisoLevel; copy.mipMapBias = t.mipMapBias;
            PokoPixels.SetFlag(copy, mips, false);
            return _o.Store.Add(copy, t.name);
        }

        /// <summary>The pixels as they go into this format. They are changed where they are, a second list of a large texture would take a lot of memory.</summary>
        /// <param name="from">They are encoded as sRGB. The formats with one and two channels are linear, so there the graphics card does not turn them back.</param>
        /// <param name="alpha">A shader reads the alpha. If not it was measured without it, and it would only take bits away from the colors.</param>
        internal static Color32[] Stored(Color32[] px, TextureFormat format, bool from, bool alpha)
        {
            bool red = format == TextureFormat.BC4, normal = format == TextureFormat.BC5;
            if (normal && from) Parallel.For(0, px.Length / Row + 1, n => { for (int i = n * Row, end = Math.Min(px.Length, i + Row); i < end; i++) { var p = px[i]; px[i] = new Color32(PokoPixels.ToByte(PokoPixels.ToLinear(p.r) * p.a / 255f), PokoPixels.ToByte(PokoPixels.ToLinear(p.g)), 255, 255); } });
            else if (normal) Parallel.For(0, px.Length / Row + 1, n => { for (int i = n * Row, end = Math.Min(px.Length, i + Row); i < end; i++) { var p = px[i]; px[i] = new Color32((byte)(p.r * p.a / 255), p.g, 255, 255); } });
            else if (red && from) Parallel.For(0, px.Length / Row + 1, n => { for (int i = n * Row, end = Math.Min(px.Length, i + Row); i < end; i++) px[i] = new Color32(PokoPixels.ToByte(PokoPixels.ToLinear(px[i].r)), 0, 0, 255); });
            else if (!red && (format == TextureFormat.DXT1 || !alpha)) for (var i = 0; i < px.Length; i++) px[i].a = 255;
            return px;
        }

        /// <summary>Takes the compressed blocks of the mip levels as they are. Null when they can not be read.</summary>
        /// <param name="first">New pixels for the largest level, or null to take it over as well.</param>
        public static Texture2D Exact(Texture2D t, int level, TextureFormat format, bool colors, Color32[] first)
        {
            int w = t.width >> level, h = t.height >> level;
            if (t.mipmapCount - level < 1 + Mathf.FloorToInt(Mathf.Log(Mathf.Max(w, h), 2))) return null;
            var copy = new Texture2D(w, h, format, true, !PokoPixels.IsSrgb(t));
            var size = format == TextureFormat.DXT1 || format == TextureFormat.BC4 ? 8 : 16;
            var data = copy.GetRawTextureData<byte>();
            var raw = new byte[data.Length];
            var start = 0;
            for (var m = 0; m < copy.mipmapCount; m++)
            {
                int mw = Math.Max(1, w >> m), mh = Math.Max(1, h >> m), bw = (mw + 3) / 4, bh = (mh + 3) / 4;
                if (m == 0 && first != null || mw < 4 || mh < 4)
                {
                    // new pixels, and levels smaller than a block, have to be compressed
                    var px = m == 0 && first != null ? first : PokoPixels.Decode(t, level + m);
                    var tiny = new Texture2D(bw * 4, bh * 4, TextureFormat.RGBA32, false, !PokoPixels.IsSrgb(t));
                    tiny.SetPixels32(mw == bw * 4 && mh == bh * 4 ? px : Enumerable.Range(0, bw * bh * 16).Select(i => px[Math.Min(mh - 1, i / (bw * 4)) * mw + Math.Min(mw - 1, i % (bw * 4))]).ToArray());
                    EditorUtility.CompressTexture(tiny, format, format == TextureFormat.BC7 ? TextureCompressionQuality.Best : TextureCompressionQuality.Normal);
                    tiny.GetRawTextureData<byte>().ToArray().CopyTo(raw, start);
                    PokoPixels.Drop(tiny);
                }
                else
                {
                    var blocks = PokoPixels.Blocks(t, level + m);
                    if (blocks == null) { PokoPixels.Drop(copy); return null; }
                    for (var b = 0; b < bw * bh; b++)
                        if (colors) PokoPixels.ColorBlock(blocks, b * 16 + 8, raw, start + b * 8); else Buffer.BlockCopy(blocks, b * size, raw, start + b * size, size);
                }
                start += bw * bh * size;
            }
            data.CopyFrom(raw);
            return copy;
        }
    }
}
