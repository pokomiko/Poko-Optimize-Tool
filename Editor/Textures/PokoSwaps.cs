using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Materials that a menu swaps, like the colors of an outfit. While the outfits still have their own setup components nobody knows every place that
    /// names such a material, so it stays as it is. On the finished avatar only the animator names it, and the animator can be told the new one.
    /// </summary>
    internal sealed class PokoSwaps
    {
        /// <summary>Swapped materials that nothing but renderers and the avatar's own animator names, and that are really shown somewhere. Also those that had to wait for the same reason and are simply worn now.</summary>
        public readonly HashSet<Material> Free = new HashSet<Material>();
        readonly HashSet<Material> _stay, _near;
        readonly Dictionary<Renderer, HashSet<(Material m, int slot)>> _places = new Dictionary<Renderer, HashSet<(Material, int)>>();
        readonly PokoAnimator _animator;

        public PokoSwaps(PokoOptimizer o, PokoAnimator animator)
        {
            _animator = animator;
            var clips = animator.AllClips();
            // the controller in the Animator of the avatar is an old one and is never changed here. What it names would be uploaded in both versions
            var old = o.Root.TryGetComponent<Animator>(out var a) && a.runtimeAnimatorController ? a.runtimeAnimatorController.animationClips.Where(c => c) : Enumerable.Empty<AnimationClip>();
            _stay = new HashSet<Material>(new PokoClips(o.Clips.Read.Except(clips).Concat(old).Distinct()).Materials);
            _stay.UnionWith(o.Usage.ComponentMaterials);
            var byPath = o.Root.GetComponentsInChildren<Renderer>(true).ToLookup(r => o.Usage.Path(r.transform));
            foreach (var r in byPath.SelectMany(g => g)) if (o.IsExcluded(r.transform)) _stay.UnionWith(r.sharedMaterials.Where(m => m));
            foreach (var clip in clips)
                foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    var swapped = AnimationUtility.GetObjectReferenceCurve(clip, b).Select(k => k.value).OfType<Material>().Where(m => m).Distinct().ToArray();
                    if (swapped.Length == 0) continue;
                    var slot = SlotOf(b.propertyName);
                    if (slot < 0 || b.type == null || !typeof(Renderer).IsAssignableFrom(b.type)) { _stay.UnionWith(swapped); continue; }
                    // an animation only finds the first object with this path, but the others cost nothing to look at
                    foreach (var r in byPath[b.path])
                    {
                        if (o.IsExcluded(r.transform)) { _stay.UnionWith(swapped); continue; }
                        if (PokoStats.EditorOnly(r.transform, o.Root.transform)) continue;
                        if (!_places.TryGetValue(r, out var l)) _places[r] = l = new HashSet<(Material, int)>();
                        foreach (var m in swapped) l.Add((m, slot));
                    }
                }
            var free = new HashSet<Material>(_places.Values.SelectMany(l => l).Select(p => p.m));
            // what had to wait in the first stage can be on a mesh by now without any clip, because another tool has put it there for good
            free.UnionWith(byPath.SelectMany(g => g).Where(r => !o.IsExcluded(r.transform) && !PokoStats.EditorOnly(r.transform, o.Root.transform)).SelectMany(r => r.sharedMaterials).Where(m => m && o.Waited.Contains(m)));
            // in a folder a material with a texture that only exists in memory gets no file, and a stored clip would lose it
            if (o.Store.Folder != null) _stay.UnionWith(free.Where(m => Of(m).Any(t => !EditorUtility.IsPersistent(t))));
            // clips can name files that are gone
            _stay.RemoveWhere(m => !m);
            Free.UnionWith(free.Where(m => !_stay.Contains(m)));
            var textures = new HashSet<Texture>(Free.SelectMany(Of));
            _near = new HashSet<Material>(byPath.SelectMany(g => g).SelectMany(r => r.sharedMaterials).Concat(o.Usage.LockedMaterials).Where(m => m && (Free.Contains(m) || Of(m).Any(textures.Contains))));
        }

        static IEnumerable<Texture> Of(Material m) => m.GetTexturePropertyNames().Where(m.HasProperty).Select(m.GetTexture).Where(t => t);

        /// <summary>The number in m_Materials.Array.data[3], or -1.</summary>
        internal static int SlotOf(string property)
        {
            const string start = "m_Materials.Array.data[";
            return property.StartsWith(start, StringComparison.Ordinal) && property.EndsWith("]", StringComparison.Ordinal) && int.TryParse(property.Substring(start.Length, property.Length - start.Length - 1), out var n) ? n : -1;
        }

        /// <summary>What the animator puts on this renderer.</summary>
        public IEnumerable<(Material m, int slot)> On(Renderer r) => _places.TryGetValue(r, out var l) ? l : Enumerable.Empty<(Material, int)>();
        /// <summary>True for a swapped material and for every other one that shares a texture with it. The rest was finished before.</summary>
        public bool IsNear(Material m) => _near.Contains(m);
        /// <summary>Takes the materials that can change out of this list, and adds those that something else names.</summary>
        public void Lock(HashSet<Material> locked) { locked.UnionWith(_stay); locked.ExceptWith(Free); }

        /// <summary>Makes sure that the animator can be changed later on. False when it has to stay, and then so do the materials.</summary>
        public bool CanChange() => _animator.CanSwap(Free);
        /// <summary>The animator puts on the new materials from now on.</summary>
        public void Replace(Dictionary<Material, Material> map) => _animator.Swap(map);
    }
}
