using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.Dynamics;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Finds out what the avatar still needs: which objects are animated, which are pointed at by a component,
    /// and which bones carry weights. Every step asks this class first and leaves anything in use alone.
    /// </summary>
    internal sealed class PokoUsage
    {
        /// <summary>One line of a Modular Avatar Shape Changer.</summary>
        internal sealed class ShapeEntry { public Component Changer; public int Index; public Transform Target; public string Shape; public int Type; public float Value; }

        public readonly GameObject Root;
        readonly PokoClips _clips;
        readonly Dictionary<Transform, HashSet<string>> _animated = new Dictionary<Transform, HashSet<string>>();
        readonly Dictionary<Transform, List<Component>> _refs = new Dictionary<Transform, List<Component>>();
        readonly Dictionary<Object, List<Component>> _componentRefs = new Dictionary<Object, List<Component>>();
        readonly HashSet<string> _strings = new HashSet<string>(), _avatarStrings = new HashSet<string>();
        readonly HashSet<Transform> _byPath = new HashSet<Transform>();
        readonly HashSet<Transform> _human = new HashSet<Transform>();
        readonly HashSet<Transform> _mergedInto = new HashSet<Transform>(), _mergedFrom = new HashSet<Transform>();
        Dictionary<string, int> _nameCount;
        bool _hasArmatureLink;
        public readonly List<ShapeEntry> ShapeEntries = new List<ShapeEntry>();
        /// <summary>Materials used by an animation or by a single (non list) field: these must stay the same asset.</summary>
        public readonly HashSet<Material> LockedMaterials;
        /// <summary>Materials in a list of exceptions: their textures can change, but they must not be mixed with other materials.</summary>
        public readonly HashSet<Material> LonelyMaterials = new HashSet<Material>();
        public bool KeepsToItself(Material m) => LockedMaterials.Contains(m) || LonelyMaterials.Contains(m);

        public PokoUsage(GameObject root, PokoClips clips)
        {
            Root = root; _clips = clips;
            LockedMaterials = new HashSet<Material>(clips.Materials);
            var byPath = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var p = Path(t);
                if (p.Length > 0 && !byPath.ContainsKey(p)) byPath[p] = t;
            }
            foreach (var c in root.GetComponentsInChildren<Component>(true))
                if (c && !(c is Transform || c is PokoOptimizedAvatar)) Read(c, byPath);
            foreach (var a in root.GetComponentsInChildren<Animator>(true))
            {
                if (!a.avatar || !a.avatar.isHuman) continue;
                var names = new HashSet<string>(a.avatar.humanDescription.human.Select(h => h.boneName));
                foreach (var t in a.GetComponentsInChildren<Transform>(true)) if (names.Contains(t.name)) _human.Add(t);
                // the armature of an outfit has bones with the same names, but the animator does not move those
                _human.ExceptWith(_mergedFrom);
            }
        }

        public string Path(Transform t) => AnimationUtility.CalculateTransformPath(t, Root.transform);

        /// <summary>Other tools have lists of materials they must not touch. Mixed with other materials, such a material would lose its exception.</summary>
        static bool IsListOfExceptions(string path) =>
            path.IndexOf("exclu", StringComparison.OrdinalIgnoreCase) >= 0 || path.IndexOf("ignore", StringComparison.OrdinalIgnoreCase) >= 0;

        void Read(Component c, Dictionary<string, Transform> byPath)
        {
            if (c is SkinnedMeshRenderer s) { if (s.rootBone) Add(_refs, s.rootBone, c); if (s.probeAnchor) Add(_refs, s.probeAnchor, c); return; }
            if (IsType(c, "ModularAvatarShapeChanger")) { ReadShapeChanger(c, byPath); return; }
            var shapeNamesOnly = IsType(c, "ModularAvatarBlendshapeSync");
            var isMerge = IsType(c, "ModularAvatarMergeArmature");
            Transform mergeTarget = null; string mergePath = null, prefix = "", suffix = "";
            var pathOnly = new HashSet<Transform>(); var direct = new HashSet<Transform>();
            using (var so = new SerializedObject(c))
            {
                var it = so.GetIterator();
                var enter = true;
                var guard = 0;
                while (it.Next(enter) && guard++ < 300000)
                {
                    var type = it.propertyType;
                    enter = type == SerializedPropertyType.Generic || type == SerializedPropertyType.ManagedReference;
                    switch (it.name)
                    {
                        case "m_GameObject": case "m_Script": case "m_CorrespondingSourceObject": case "m_PrefabInstance": case "m_PrefabAsset": enter = false; continue;
                        case "m_Materials": if (c is Renderer) { enter = false; continue; } break;
                    }
                    if (type == SerializedPropertyType.ManagedReference) { if (it.managedReferenceFullTypename.EndsWith("ArmatureLink")) _hasArmatureLink = true; }
                    else if (type == SerializedPropertyType.ObjectReference)
                    {
                        var o = it.objectReferenceValue;
                        if (!o) continue;
                        if (o is Material mat && !(c is Renderer))
                        {
                            if (!it.propertyPath.EndsWith("]")) LockedMaterials.Add(mat);
                            else if (IsListOfExceptions(it.propertyPath)) LonelyMaterials.Add(mat);
                        }
                        var t = o is GameObject g ? g.transform : o is Component k ? k.transform : null;
                        if (!t || !t.IsChildOf(Root.transform)) continue;
                        if (o is Component) Add(_componentRefs, o, c);
                        Add(_refs, t, c);
                        direct.Add(t);
                        if (isMerge && it.propertyPath == "mergeTarget.targetObject") mergeTarget = t;
                    }
                    else if (type == SerializedPropertyType.String)
                    {
                        var text = it.stringValue;
                        if (string.IsNullOrEmpty(text)) continue;
                        if (!shapeNamesOnly) (c is VRC.SDKBase.VRC_AvatarDescriptor ? _avatarStrings : _strings).Add(text);
                        if (byPath.TryGetValue(text, out var t) && (text.Contains("/") || it.name.IndexOf("path", StringComparison.OrdinalIgnoreCase) >= 0)) { Add(_refs, t, c); pathOnly.Add(t); }
                        if (!isMerge) continue;
                        if (it.propertyPath == "mergeTarget.referencePath") mergePath = text;
                        else if (it.propertyPath == "prefix") prefix = text;
                        else if (it.propertyPath == "suffix") suffix = text;
                    }
                }
            }
            pathOnly.ExceptWith(direct);
            foreach (var x in pathOnly) for (var t = x; t && t != Root.transform; t = t.parent) _byPath.Add(t);
            if (!isMerge) return;
            if (mergePath != null && byPath.TryGetValue(mergePath, out var target)) mergeTarget = target;
            if (mergeTarget) Pair(c.transform, mergeTarget, prefix, suffix);
        }

        void ReadShapeChanger(Component c, Dictionary<string, Transform> byPath)
        {
            using (var so = new SerializedObject(c))
            {
                var list = so.FindProperty("m_shapes");
                for (var i = 0; list != null && i < list.arraySize; i++)
                {
                    var e = list.GetArrayElementAtIndex(i);
                    var path = e.FindPropertyRelative("Object.referencePath")?.stringValue;
                    var target = e.FindPropertyRelative("Object.targetObject")?.objectReferenceValue as GameObject;
                    var t = target ? target.transform : null;
                    if (!string.IsNullOrEmpty(path) && byPath.TryGetValue(path, out var found)) t = found;
                    ShapeEntries.Add(new ShapeEntry
                    {
                        Changer = c, Index = i, Target = t, Shape = e.FindPropertyRelative("ShapeName")?.stringValue ?? "",
                        Type = e.FindPropertyRelative("ChangeType")?.intValue ?? 0, Value = e.FindPropertyRelative("Value")?.floatValue ?? 0
                    });
                }
            }
        }

        /// <summary>Modular Avatar merges bones with the same name into each other while building. Those pairs have to stay.</summary>
        void Pair(Transform outfit, Transform body, string prefix, string suffix)
        {
            foreach (Transform o in outfit)
            {
                var n = o.name;
                if (n.StartsWith(prefix, StringComparison.Ordinal) && n.EndsWith(suffix, StringComparison.Ordinal) && n.Length > prefix.Length + suffix.Length) n = n.Substring(prefix.Length, n.Length - prefix.Length - suffix.Length);
                foreach (Transform b in body)
                {
                    if (b.name != n || b == outfit) continue;
                    _mergedFrom.Add(o); _mergedInto.Add(b);
                    Pair(o, b, prefix, suffix);
                    break;
                }
            }
        }

        static void Add<T>(Dictionary<T, List<Component>> d, T key, Component c)
        {
            if (!d.TryGetValue(key, out var l)) d[key] = l = new List<Component>();
            if (l.Count == 0 || l[l.Count - 1] != c) l.Add(c);
        }

        public static bool IsType(Component c, string typeName) => c && c.GetType().Name == typeName;
        public bool IsHumanoid(Transform t) => _human.Contains(t);
        /// <param name="avatarToo">Also looks in the avatar descriptor, which has the names of the shapes for speech and face tracking.</param>
        public bool IsNamedInComponent(string s, bool avatarToo = true) => _strings.Contains(s) || avatarToo && _avatarStrings.Contains(s);
        /// <summary>True when a component only knows the path of this object or of something below it, so it must not get another parent.</summary>
        public bool IsFoundByPath(Transform t) => _byPath.Contains(t);

        /// <summary>Components, other than <paramref name="except"/>, that point at this object. Shape Changers are listed in <see cref="ShapeEntries"/> instead.</summary>
        public IEnumerable<Component> ReferencesTo(Transform t, Component except = null) =>
            _refs.TryGetValue(t, out var l) ? l.Where(c => c && c != except) : Enumerable.Empty<Component>();

        public bool IsComponentReferenced(Component c) => _componentRefs.TryGetValue(c, out var l) && l.Any(x => x && x != c);

        public HashSet<string> AnimatedProperties(Transform t)
        {
            if (!_animated.TryGetValue(t, out var set)) _animated[t] = set = _clips.Properties(Path(t));
            return set;
        }

        public bool IsAnimated(Transform t) => AnimatedProperties(t).Count > 0;

        /// <summary>The nearest parent that could be switched on or off. Objects with the same one are always shown together.</summary>
        public Transform ActivityDomain(Transform t)
        {
            for (var a = t.parent; a; a = a.parent)
            {
                if (a == Root.transform) return a;
                if (!a.gameObject.activeSelf || ReferencesTo(a).Any() || AnimatedProperties(a).Contains("m_IsActive")) return a;
                if (a.GetComponents<Component>().Any(c => !c || !(c is Transform || c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase))) return a;
            }
            return Root.transform;
        }

        public static HashSet<Transform> WeightedBones(GameObject root)
        {
            var used = new HashSet<Transform>();
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!r.sharedMesh) continue;
                var bones = r.bones;
                var hit = new bool[bones.Length];
                foreach (var w in r.sharedMesh.GetAllBoneWeights()) if (w.weight > 0 && w.boneIndex < hit.Length) hit[w.boneIndex] = true;
                for (var i = 0; i < bones.Length; i++) if (hit[i] && bones[i]) used.Add(bones[i]);
            }
            return used;
        }

        /// <summary>True when an outfit armature will be merged onto this bone (or this bone onto the body) by name at build time.</summary>
        public bool HasCounterpart(Transform t, bool baseSideOnly)
        {
            if (_mergedInto.Contains(t) || (!baseSideOnly && _mergedFrom.Contains(t))) return true;
            if (!_hasArmatureLink) return false;
            if (_nameCount == null) _nameCount = Root.GetComponentsInChildren<Transform>(true).GroupBy(x => x.name).ToDictionary(g => g.Key, g => g.Count());
            return _nameCount.TryGetValue(t.name, out var n) && n > 1;
        }
    }
}
