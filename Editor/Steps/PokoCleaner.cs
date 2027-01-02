using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using VRC.Dynamics;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>Removes objects, components and bones that nothing uses. Objects are only taken away, never moved, so the draw order stays.</summary>
    internal sealed class PokoCleaner
    {
        readonly PokoOptimizer _o;
        PokoUsage Usage => _o.Usage;
        public PokoCleaner(PokoOptimizer o) { _o = o; }

        /// <summary>Points unused bone entries at the nearest bone that stays, so no renderer is left with a missing bone.</summary>
        public static void Detach(GameObject root, HashSet<Transform> dead)
        {
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones = r.bones;
                var changed = false;
                for (var i = 0; i < bones.Length; i++)
                {
                    if (!bones[i] || !dead.Contains(bones[i])) continue;
                    while (dead.Contains(bones[i])) bones[i] = bones[i].parent;
                    changed = true;
                }
                if (changed) r.bones = bones;
            }
            foreach (var p in root.GetComponentsInChildren<VRCPhysBoneBase>(true)) p.ignoreTransforms.RemoveAll(t => t && dead.Contains(t));
        }

        bool IsUsed(Transform t) => Usage.ReferencesTo(t).Any() || Usage.IsAnimated(t) || Usage.IsHumanoid(t) || Usage.HasCounterpart(t, false) || Usage.IsNamedInComponent(t.name) || _o.IsExcluded(t) || _o.MayBeSearched(t);

        /// <summary>Parts that do nothing by themselves while their object is switched off. Anything else (setup components of other tools, scripts) keeps the object.</summary>
        static bool IsPassive(Component c) => c is Transform || c is MeshRenderer || c is SkinnedMeshRenderer || c is MeshFilter || c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase || c is ContactBase
            || c is ParticleSystem || c is ParticleSystemRenderer || c is TrailRenderer || c is LineRenderer || c is Light || c is AudioSource;

        /// <summary>
        /// Parts that do nothing below an object that is never switched on. On one that is shown they do, so this only counts for whole hidden objects.
        /// </summary>
        /// <param name="family">Everything that would go.</param>
        static bool SleepsIn(HashSet<Transform> family, Component c)
        {
            if (c is Rigidbody || c is Joint || c is Collider || c is Cloth || c is IConstraint) return true;
            for (var type = c.GetType(); type != null; type = type.BaseType)
            {
                if (type.Name == "VRC_SpatialAudioSource") return true;
                if (type.Name != "VRCConstraintBase") continue;
                // this one can move another object than its own. Nobody knows here whether it starts with that before it is switched on
                using (var so = new SerializedObject(c))
                    return so.FindProperty("TargetTransform") is SerializedProperty p && (!p.objectReferenceValue || p.objectReferenceValue is Transform t && family.Contains(t));
            }
            return false;
        }

        // ---------------------------------------------------------------- objects

        /// <summary>False when there was nothing to remove.</summary>
        public bool RemoveUnusedObjects()
        {
            var root = _o.Root.transform;
            var renderers = 0;
            foreach (var r in _o.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.enabled && !(r is SkinnedMeshRenderer s && !s.sharedMesh) || !(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;
                var t = r.transform;
                if (_o.IsExcluded(t) || _o.MayBeSearched(t) || PokoStats.EditorOnly(t, root) || Usage.IsComponentReferenced(r) || Usage.ReferencesTo(t).Any() || Usage.IsNamedInComponent(t.name) || Usage.AnimatedProperties(t).Any(p => p != "m_IsActive")) continue;
                if (t.GetComponents<Component>().Any(c => !c || !IsPassive(c))) continue;
                var filter = t.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (filter) Object.DestroyImmediate(filter);
                renderers++;
            }
            if (renderers > 0) _o.Report.Done(PokoZone.Avatar, "log.renderers", renderers);

            // switched off, and nothing on the avatar can switch it on
            var bones = new Dictionary<Transform, HashSet<Transform>>();
            foreach (var r in _o.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var b in r.bones)
                {
                    if (!b) continue;
                    if (!bones.TryGetValue(b, out var users)) bones[b] = users = new HashSet<Transform>();
                    users.Add(r.transform);
                }
            var hidden = new List<Transform>();
            FindHidden(root, bones, hidden);
            foreach (var t in hidden)
            {
                _o.Report.Done(PokoZone.Avatar, "log.hidden", t.name);
                Object.DestroyImmediate(t.gameObject);
            }
            // the PhysBones of those objects are gone as well
            _chains = null;

            var empty = 0;
            Empty(root);
            if (empty > 0) _o.Report.Done(PokoZone.Avatar, "log.empty", empty);
            return renderers + hidden.Count + empty > 0;

            bool Empty(Transform t)
            {
                foreach (var c in t.Cast<Transform>().ToArray()) Empty(c);
                if (t == root || t.childCount > 0 || t.GetComponents<Component>().Length > 1 || bones.ContainsKey(t) || PokoStats.EditorOnly(t, root) || IsUsed(t) || IsChain(t) || Usage.HidesTwin(t)) return false;
                Object.DestroyImmediate(t.gameObject);
                empty++;
                return true;
            }
        }

        /// <param name="bones">The meshes that have each bone in their list.</param>
        void FindHidden(Transform t, Dictionary<Transform, HashSet<Transform>> bones, List<Transform> found)
        {
            foreach (Transform c in t)
            {
                if (c.CompareTag("EditorOnly")) continue;
                if (!c.gameObject.activeSelf && CanGo(c, bones)) found.Add(c);
                else FindHidden(c, bones, found);
            }
        }

        bool CanGo(Transform t, Dictionary<Transform, HashSet<Transform>> bones)
        {
            if (Usage.AnimatedProperties(t).Contains("m_IsActive") || Usage.IsNamedInComponent(t.name)) return false;
            var family = new HashSet<Transform>(t.GetComponentsInChildren<Transform>(true));
            // a PhysBone that stays counts it as a bone, switched off or not, so without it the bone above would swing in another way
            if (IsChain(t) && _o.Root.GetComponentsInChildren<VRCPhysBoneBase>(true).Any(p => !family.Contains(p.transform) && p.bones.Any(b => b.transform == t))) return false;
            foreach (var x in family)
            {
                if (_o.IsExcluded(x) || _o.MayBeSearched(x) || Usage.IsHumanoid(x) || Usage.HasCounterpart(x, false)) return false;
                // without this one, its animations would find the other object with the same path
                if (Usage.HasTwin(x) && (Usage.IsAnimated(x) || Usage.IsReachedByPath(x))) return false;
                foreach (var c in x.GetComponents<Component>()) if (!c || !IsPassive(c) && !SleepsIn(family, c)) return false;
                if (Usage.ReferencesTo(x).Any(c => !family.Contains(c.transform))) return false;
                if (bones.TryGetValue(x, out var users) && !users.IsSubsetOf(family)) return false;
            }
            return true;
        }

        HashSet<Transform> _chains;

        /// <summary>Bones that belong to a PhysBone. Even one without weights can hold the tip of a chain.</summary>
        bool IsChain(Transform t)
        {
            if (_chains == null)
            {
                _chains = new HashSet<Transform>();
                foreach (var p in _o.Root.GetComponentsInChildren<VRCPhysBoneBase>(true))
                {
                    p.InitTransforms(true);
                    _chains.UnionWith(p.bones.Select(b => b.transform).Where(b => b));
                    _chains.Add(p.GetRootTransform());
                }
            }
            return _chains.Contains(t);
        }

        // ---------------------------------------------------------------- bones

        public void RemoveUnusedBones()
        {
            var weighted = PokoUsage.WeightedBones(_o.Root);
            var bones = new HashSet<Transform>();
            foreach (var r in _o.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var b in r.bones)
                    if (b && b != _o.Root.transform && b.IsChildOf(_o.Root.transform) && !bones.Contains(b)) bones.UnionWith(b.GetComponentsInChildren<Transform>(true));
            var dead = new HashSet<Transform>();
            Visit(_o.Root.transform);
            Detach(_o.Root, dead);
            var count = dead.Count;
            foreach (var t in dead.Where(t => !dead.Contains(t.parent)).ToArray()) Object.DestroyImmediate(t.gameObject);
            if (count > 0) _o.Report.Done(PokoZone.Bone, "log.bones", count);

            bool Visit(Transform t)
            {
                var all = true;
                foreach (Transform c in t) all &= Visit(c);
                if (!all || !bones.Contains(t) || weighted.Contains(t) || IsChain(t) || Usage.IsHumanoid(t) || Usage.HidesTwin(t)) return false;
                if (t.GetComponents<Component>().Length > 1 || Usage.IsAnimated(t) || Usage.HasCounterpart(t, true) || _o.IsExcluded(t) || _o.MayBeSearched(t)) return false;
                if (Usage.ReferencesTo(t).Any(c => !(c is VRCPhysBoneBase p && p.ignoreTransforms.Contains(t)))) return false;
                dead.Add(t);
                return true;
            }
        }
    }
}
