using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    internal sealed class PokoMaterials
    {
        readonly PokoOptimizer _o;
        public PokoMaterials(PokoOptimizer o) { _o = o; }

        /// <summary>A copy that looks the same. On its own the constructor sets the keywords from the numbers in the inspector, and those two do not always match.</summary>
        public static Material Copy(Material m) => new Material(m) { shaderKeywords = m.shaderKeywords };

        /// <summary>
        /// Names of the settings that differ between two materials, without those that can not be seen in one of them.
        /// Null when they can never share a draw call (other shader, render queue, keywords or passes).
        /// </summary>
        /// <param name="first">Stop at the first difference, for a caller that only wants to know whether there is one.</param>
        public static List<string> Differences(Material a, Material b, ISet<string> animated, bool first = false)
        {
            if (a.shader != b.shader || a.renderQueue != b.renderQueue) return null;
            // the two lightmap flags only count for light that is baked or calculated for a scene, and no avatar is part of that
            if (a.enableInstancing != b.enableInstancing) return null;
            if (!new HashSet<string>(a.shaderKeywords).SetEquals(b.shaderKeywords)) return null;
            var s = a.shader;
            for (var i = 0; i < a.passCount; i++)
            {
                var pass = s.FindPassTagValue(i, new ShaderTagId("LightMode")).name;
                if (!string.IsNullOrEmpty(pass) && a.GetShaderPassEnabled(pass) != b.GetShaderPassEnabled(pass)) return null;
            }
            foreach (var tag in new[] { "RenderType", "VRCFallback", "IgnoreProjector" })
                if (a.GetTag(tag, false, "") != b.GetTag(tag, false, "")) return null;
            var profile = PokoShader.Of(a);
            if (!profile.SameTags(a, b)) return null;
            var list = new List<string>();
            for (int i = 0, count = s.GetPropertyCount(); i < count && !(first && list.Count > 0); i++)
            {
                var n = s.GetPropertyName(i);
                var same = true;
                switch (s.GetPropertyType(i))
                {
                    case ShaderPropertyType.Texture: same = a.GetTexture(n) == b.GetTexture(n) && a.GetTextureOffset(n) == b.GetTextureOffset(n) && a.GetTextureScale(n) == b.GetTextureScale(n); break;
                    case ShaderPropertyType.Color: same = a.GetColor(n).Equals(b.GetColor(n)); break;
                    case ShaderPropertyType.Vector: same = a.GetVector(n).Equals(b.GetVector(n)); break;
                    case ShaderPropertyType.Int: same = a.GetInteger(n) == b.GetInteger(n); break;
                    default: { float x = a.GetFloat(n), y = b.GetFloat(n); same = x == y || profile.Alike(n, x, y); break; }
                }
                if (same) continue;
                if (animated != null && animated.Contains(n)) { list.Add(n); continue; }
                if (profile.HasNoEffect(a, n, animated) || profile.HasNoEffect(b, n, animated)) continue;
                list.Add(n);
            }
            return list;
        }

        public static bool Same(Material a, Material b, ISet<string> animated) => a == b || Differences(a, b, animated, true) is List<string> d && d.Count == 0;

        /// <summary>Compares whole blocks of memory. One value after the other takes seconds for large textures.</summary>
        internal static bool SameBytes<T>(T[] a, T[] b) where T : struct => MemoryMarshal.AsBytes(a.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(b.AsSpan()));

        /// <summary>For testing: compares two pictures without a graphics card.</summary>
        internal static Func<Texture2D, Texture2D, bool> SamePicture = (a, b) =>
        {
            try { return PokoPixels.Blocks(a, 0) is byte[] x ? PokoPixels.Blocks(b, 0) is byte[] y && SameBytes(x, y) : SameBytes(PokoPixels.Decode(a, 0), PokoPixels.Decode(b, 0)); }
            // what can not be read stays
            catch (Exception) { return false; }
        };

        /// <summary>Outfits often bring their own copy of the same matcap or mask. Everything uses the first one then, and the others need no memory any more.</summary>
        void ShareTextures()
        {
            var all = PokoFormats.Materials(_o, out var stay);
            stay.UnionWith(all.Keys.Where(_o.Usage.KeepsToItself));
            var kept = new HashSet<Texture>(_o.Settings.KeptTextures.Where(t => t));
            IEnumerable<Texture2D> Of(Material m) => m.GetTexturePropertyNames().Where(n => m.HasProperty(n)).Select(m.GetTexture).OfType<Texture2D>().Where(t => t && !kept.Contains(t) && t.imageContentsHash.isValid);
            var map = new Dictionary<Texture2D, Texture2D>();
            // those that have to stay come first, so that it is the other ones that go
            foreach (var same in stay.SelectMany(Of).Concat(all.Keys.SelectMany(Of)).Distinct().GroupBy(t => (t.imageContentsHash, t.width, t.height, t.graphicsFormat, t.mipmapCount, t.wrapModeU, t.wrapModeV, t.filterMode, t.anisoLevel, t.mipMapBias)).Where(g => g.Count() > 1))
            {
                var firsts = new List<Texture2D>();
                foreach (var t in same)
                {
                    var first = firsts.Find(f => PokoPixels.IsNormalMap(f) == PokoPixels.IsNormalMap(t) && SamePicture(f, t));
                    if (first) map[t] = first; else firsts.Add(t);
                }
            }
            if (map.Count == 0) return;
            var needed = new HashSet<Texture2D>(stay.SelectMany(Of));
            var own = new Dictionary<Material, Material>();
            foreach (var m in all.Keys.Where(m => !stay.Contains(m) && Of(m).Any(map.ContainsKey)).ToArray())
            {
                var copy = _o.Store.Made(m) ? m : own[m] = _o.Store.Add(Copy(m), m.name);
                foreach (var n in m.GetTexturePropertyNames()) if (m.HasProperty(n) && m.GetTexture(n) is Texture2D t && t && map.TryGetValue(t, out var first)) copy.SetTexture(n, first);
            }
            var gone = map.Keys.Where(t => !needed.Contains(t)).ToArray();
            Replace(own);
            if (gone.Length > 0) _o.Report.Done(PokoZone.Texture, "log.sameTextures", gone.Length, (gone.Sum(PokoPixels.Bytes) / 1048576f).ToString("0.0"));
        }

        /// <summary>Materials that draw exactly the same become one material, also across meshes.</summary>
        public void Unite()
        {
            ShareTextures();
            var animated = new HashSet<string>();
            var users = new Dictionary<Material, List<Renderer>>();
            foreach (var r in _o.Root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (!m) continue;
                    if (!users.TryGetValue(m, out var l)) users[m] = l = new List<Renderer>();
                    if (!l.Contains(r)) l.Add(r);
                }
            var firsts = new Dictionary<Shader, List<Material>>();
            var map = new Dictionary<Material, Material>();
            foreach (var kv in users)
            {
                var m = kv.Key;
                if (_o.Usage.KeepsToItself(m) || kv.Value.Any(r => _o.IsExcluded(r.transform) || _o.Usage.AnimatedProperties(r.transform).Any(p => p.StartsWith("m_Materials")))) continue;
                animated.Clear();
                foreach (var r in kv.Value) animated.UnionWith(PokoMeshes.AnimatedSettings(_o, r));
                if (!firsts.TryGetValue(m.shader, out var l)) firsts[m.shader] = l = new List<Material>();
                var twin = l.FirstOrDefault(o => Same(o, m, animated) && Same(o, m, new HashSet<string>(users[o].SelectMany(r => PokoMeshes.AnimatedSettings(_o, r)))));
                if (twin) map[m] = twin; else l.Add(m);
            }
            if (map.Count == 0) return;
            Replace(map);
            _o.Report.Done(PokoZone.Material, "log.sameMaterials", map.Count);
        }

        /// <summary>Puts new materials on all renderers that are not excluded and into the material lists of components.</summary>
        public void Replace(Dictionary<Material, Material> map)
        {
            if (map.Count == 0) return;
            foreach (var r in _o.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (_o.IsExcluded(r.transform)) continue;
                var mats = r.sharedMaterials;
                var next = mats.Select(m => m && map.TryGetValue(m, out var n) ? n : m).ToArray();
                if (!next.SequenceEqual(mats)) r.sharedMaterials = next;
            }
            ReplaceInLists(_o.Root, map);
        }

        /// <summary>Material lists on components (for example a shadow or compressor tool) have to know the new materials as well.</summary>
        public static void ReplaceInLists(GameObject root, Dictionary<Material, Material> map)
        {
            var stillUsed = new HashSet<Material>(root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m));
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!c) continue;
                using (var so = new SerializedObject(c))
                {
                    var lists = new List<string>();
                    var it = so.GetIterator();
                    var enter = true;
                    while (it.Next(enter))
                    {
                        enter = it.propertyType == SerializedPropertyType.Generic;
                        if (it.isArray && enter && it.arrayElementType.Contains("PPtr<") && it.arrayElementType.Contains("Material")) { lists.Add(it.propertyPath); enter = false; }
                    }
                    var changed = false;
                    foreach (var path in lists)
                    {
                        var list = so.FindProperty(path);
                        var items = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue).ToList();
                        // lilycalInventory has a material for every slot of the renderer beside the list, so each one keeps its place there
                        var bySlot = so.FindProperty(path.Substring(0, path.LastIndexOf('.') + 1) + "renderer")?.propertyType == SerializedPropertyType.ObjectReference;
                        var next = new List<Object>();
                        foreach (var item in items)
                        {
                            var replaced = item is Material m && map.TryGetValue(m, out var n) ? n : null;
                            if (!replaced) { next.Add(item); continue; }
                            if (bySlot) { next.Add(stillUsed.Contains((Material)item) ? item : replaced); continue; }
                            if (stillUsed.Contains((Material)item)) next.Add(item);
                            if (!next.Contains(replaced) && !items.Contains(replaced)) next.Add(replaced);
                        }
                        if (next.SequenceEqual(items)) continue;
                        list.arraySize = next.Count;
                        for (var i = 0; i < next.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = next[i];
                        changed = true;
                    }
                    if (changed) so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
    }
}
