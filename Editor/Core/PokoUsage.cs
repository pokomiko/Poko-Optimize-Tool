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
        /// <summary>How many armatures VRCFury puts onto other bones, and which ones, as far as they are known.</summary>
        int _armatureLinks;
        readonly List<(Transform bone, string suffix)> _linked = new List<(Transform, string)>();
        List<HashSet<Transform>> _byLink;
        public readonly List<ShapeEntry> ShapeEntries = new List<ShapeEntry>();
        /// <summary>Scales that toggles of VRCFury give an object. Their clips are only made later in the build.</summary>
        readonly Dictionary<Transform, Vector3> _promisedScales = new Dictionary<Transform, Vector3>();
        /// <summary>Materials used by an animation or by a single (non list) field, and those in lists that no renderer has on: these must stay the same asset.</summary>
        public readonly HashSet<Material> LockedMaterials;
        /// <summary>Materials in a list of exceptions: their textures can change, but they must not be mixed with other materials.</summary>
        public readonly HashSet<Material> LonelyMaterials = new HashSet<Material>();
        /// <summary>Every material that a component other than a renderer names, in whatever way.</summary>
        public readonly HashSet<Material> ComponentMaterials = new HashSet<Material>();
        public bool KeepsToItself(Material m) => LockedMaterials.Contains(m) || LonelyMaterials.Contains(m);

        /// <summary>Textures that TexTransTool looks for on the materials. It only finds the very same file, so no copy may take its place.</summary>
        public readonly HashSet<Texture2D> ChosenTextures = new HashSet<Texture2D>();
        /// <summary>Names of meshes that VRCFury links the shapes of others to. It has only the name of them.</summary>
        readonly HashSet<string> _linkedMeshes = new HashSet<string>();
        /// <summary>Material settings that toggles of VRCFury and lilycalInventory change. Their clips are only made later in the build. Null stands for all meshes.</summary>
        readonly List<(HashSet<Transform> on, string name)> _settings = new List<(HashSet<Transform>, string)>();

        /// <summary>The ends of the type names in a toggle of VRCFury that only shows objects or moves blendshapes.</summary>
        static readonly string[] ToggleParts = { ".Toggle", ".ObjectToggleAction", ".BlendShapeAction" };
        readonly HashSet<Component> _plainToggles = new HashSet<Component>();

        /// <summary>Objects by their name, for components that only know the last part of a path.</summary>
        readonly Dictionary<string, List<Transform>> _byName = new Dictionary<string, List<Transform>>();
        /// <summary>Objects that Modular Avatar puts in the place of others. Animations of the old object then move the new one.</summary>
        readonly Dictionary<Transform, Transform> _replaces = new Dictionary<Transform, Transform>();

        /// <summary>Objects that clips can call by an empty path, because their animator sits there or starts there.</summary>
        readonly HashSet<Transform> _starts = new HashSet<Transform>();

        public PokoUsage(GameObject root, PokoClips clips)
        {
            Root = root; _clips = clips;
            LockedMaterials = new HashSet<Material>(clips.Materials);
            var byPath = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var p = Path(t);
                if (p.Length == 0) continue;
                // EditorOnly objects are gone before other tools look for a path
                if (!byPath.TryGetValue(p, out var twin) || PokoStats.EditorOnly(twin, root.transform) && !PokoStats.EditorOnly(t, root.transform)) byPath[p] = t;
                if (!_byName.TryGetValue(t.name, out var same)) _byName[t.name] = same = new List<Transform>();
                same.Add(t);
            }
            foreach (var c in root.GetComponentsInChildren<Component>(true))
                if (c && !(c is Transform || c is PokoOptimizedAvatar)) Read(c, byPath);
            // a list can hold the colors that a menu will put on (lilycalInventory). One that is not worn yet keeps its textures, or those it shares with the worn color would be uploaded in two versions
            LockedMaterials.UnionWith(ComponentMaterials.Except(root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)));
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
            var isReplace = IsType(c, "ModularAvatarReplaceObject");
            Transform mergeTarget = null; string mergePath = null, prefix = "", suffix = "";
            var pathOnly = new HashSet<Transform>(); var direct = new HashSet<Transform>();
            var plays = false;
            bool? plainToggle = null;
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
                    if (type == SerializedPropertyType.ManagedReference) 
                    {
                        // an empty block, or one that this version of VRCFury does not know, has no type name and could be anything
                        plainToggle = plainToggle != false && ToggleParts.Any(p => it.managedReferenceFullTypename.EndsWith(p, StringComparison.Ordinal));
                        if (!it.managedReferenceFullTypename.EndsWith("ArmatureLink")) { Promise(it); continue; }
                        _armatureLinks++;
                        if (it.FindPropertyRelative("propBone")?.objectReferenceValue is GameObject bone && bone && bone.transform.IsChildOf(Root.transform)) _linked.Add((bone.transform, it.FindPropertyRelative("removeBoneSuffix")?.stringValue ?? ""));
                    }
                    else if (type == SerializedPropertyType.ObjectReference)
                    {
                        var o = it.objectReferenceValue;
                        if (!o) continue;
                        if (o is RuntimeAnimatorController || o is Motion) plays = true;
                        if (o is Material mat && !(c is Renderer))
                        {
                            ComponentMaterials.Add(mat);
                            if (!it.propertyPath.EndsWith("]")) LockedMaterials.Add(mat);
                            else if (IsListOfExceptions(it.propertyPath)) LonelyMaterials.Add(mat);
                        }
                        if (o is Texture2D chosen && it.name == "SelectTexture") ChosenTextures.Add(chosen);
                        var t = o is GameObject g ? g.transform : o is Component k ? k.transform : null;
                        if (!t || !t.IsChildOf(Root.transform)) continue;
                        if (o is Component) Add(_componentRefs, o, c);
                        Add(_refs, t, c);
                        direct.Add(t);
                        if (isMerge && it.propertyPath == "mergeTarget.targetObject") mergeTarget = t;
                        if (isReplace && t != c.transform) _replaces[c.transform] = t;
                    }
                    else if (type == SerializedPropertyType.String)
                    {
                        var text = it.stringValue;
                        if (string.IsNullOrEmpty(text)) continue;
                        if (!shapeNamesOnly) (c is VRC.SDKBase.VRC_AvatarDescriptor ? _avatarStrings : _strings).Add(text);
                        if (it.name == "baseObj") _linkedMeshes.Add(text);
                        else if (it.name == "propertyName") _settings.Add((MeshesOf(so, it.propertyPath), text.Split('.')[0]));
                        var isPath = it.name.IndexOf("path", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (byPath.TryGetValue(text, out var t)) { if (isPath || text.Contains("/")) { Add(_refs, t, c); pathOnly.Add(t); if (isReplace && t != c.transform) _replaces[c.transform] = t; } }
                        // Bone Proxy and Armature Link start at a bone of the body, so they only have the rest of the path
                        else if (isPath || it.name.IndexOf("offset", StringComparison.OrdinalIgnoreCase) >= 0) foreach (var end in EndingWith(text)) { Add(_refs, end, c); pathOnly.Add(end); }
                        if (!isMerge) continue;
                        if (it.propertyPath == "mergeTarget.referencePath") mergePath = text;
                        else if (it.propertyPath == "prefix") prefix = text;
                        else if (it.propertyPath == "suffix") suffix = text;
                    }
                }
                // not when the end was never reached
                if (plainToggle == true && guard <= 300000 && IsType(c, "VRCFury")) _plainToggles.Add(c);
            }
            if (plays && c.transform != Root.transform)
            {
                _starts.Add(c.transform);
                // VRCFury lists what it switches in the same component, but its clips start at the component or at the avatar
                if (!IsType(c, "VRCFury")) { _starts.UnionWith(direct); _starts.UnionWith(pathOnly); }
            }
            // it bends one mesh vertex by vertex, which has to be the same one with the same vertices until then
            if (IsType(c, "VRCFuryHapticPlug")) foreach (var r in PokoFury.MeshesOf(c, Root.transform)) Add(_refs, r.transform, c);
            pathOnly.ExceptWith(direct);
            foreach (var x in pathOnly) for (var t = x; t && t != Root.transform; t = t.parent) _byPath.Add(t);
            if (!isMerge) return;
            // like in Modular Avatar, the path only counts without a direct target
            if (!mergeTarget && mergePath != null && byPath.TryGetValue(mergePath, out var target)) mergeTarget = target;
            if (mergeTarget) Pair(c.transform, mergeTarget, prefix, suffix);
        }

        /// <summary>Notes how large an action of VRCFury will make an object. Its clips do not exist yet. Material settings are noted by their name, see <see cref="SettingsToCome"/>.</summary>
        void Promise(SerializedProperty action)
        {
            if (!action.managedReferenceFullTypename.EndsWith(".ScaleAction") || !(action.FindPropertyRelative("obj")?.objectReferenceValue is GameObject grown) || !grown) return;
            var scale = grown.transform.localScale * (action.FindPropertyRelative("scale")?.floatValue ?? 1);
            _promisedScales.TryGetValue(grown.transform, out var most);
            _promisedScales[grown.transform] = Vector3.Max(most, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        }

        /// <summary>The meshes whose material setting is named here. VRCFury has the mesh beside the name, lilycalInventory has a list further up. Null when all are meant, or when it can not be read.</summary>
        static HashSet<Transform> MeshesOf(SerializedObject so, string path)
        {
            for (var dot = path.LastIndexOf('.'); dot > 0; dot = path.LastIndexOf('.'))
            {
                path = path.Substring(0, dot);
                if (so.FindProperty(path + ".affectAllMeshes") is SerializedProperty all) return !all.boolValue && so.FindProperty(path + ".renderer2")?.objectReferenceValue is GameObject g && g ? new HashSet<Transform> { g.transform } : null;
                if (!(so.FindProperty(path + ".renderers") is SerializedProperty list) || !list.isArray || !list.arrayElementType.StartsWith("PPtr<", StringComparison.Ordinal)) continue;
                var found = new HashSet<Transform>(Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue as Renderer).Where(r => r).Select(r => r.transform));
                return found.Count > 0 ? found : null;
            }
            return null;
        }

        IEnumerable<Transform> EndingWith(string path)
        {
            path = path.Trim('/');
            if (!_byName.TryGetValue(path.Substring(path.LastIndexOf('/') + 1), out var same)) return Enumerable.Empty<Transform>();
            return path.IndexOf('/') < 0 ? same : same.Where(t => Path(t).EndsWith("/" + path, StringComparison.Ordinal));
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
                    // like in Modular Avatar, the path only counts without a direct target. Another object can have the same path
                    var t = target && target.transform.IsChildOf(Root.transform) ? target.transform : null;
                    if (!t && !string.IsNullOrEmpty(path)) byPath.TryGetValue(path, out t);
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

        /// <summary>The objects that a component has in its fields.</summary>
        public static HashSet<Transform> PointsAt(Component c)
        {
            var found = new HashSet<Transform>();
            using (var so = new SerializedObject(c))
            {
                var it = so.GetIterator();
                var enter = true;
                var guard = 0;
                while (it.Next(enter) && guard++ < 300000)
                {
                    enter = it.propertyType == SerializedPropertyType.Generic || it.propertyType == SerializedPropertyType.ManagedReference;
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_GameObject") continue;
                    var o = it.objectReferenceValue;
                    var t = o is GameObject g ? g.transform : o is Component k ? k.transform : null;
                    if (t) found.Add(t);
                }
            }
            return found;
        }

        /// <summary>True for a component of VRCFury that does nothing but show objects and move blendshapes. It knows no slot, material, UV or vertex number.</summary>
        public bool IsPlainToggle(Component c) => _plainToggles.Contains(c);

        public static bool IsType(Component c, string typeName) => c && c.GetType().Name == typeName;
        public bool IsHumanoid(Transform t) => _human.Contains(t);
        /// <param name="avatarToo">Also looks in the avatar descriptor, which has the names of the shapes for speech and face tracking.</param>
        public bool IsNamedInComponent(string s, bool avatarToo = true) => _strings.Contains(s) || avatarToo && _avatarStrings.Contains(s);
        /// <summary>True when VRCFury looks for a mesh with this name, to link the shapes of other meshes to it.</summary>
        public bool IsLinkedByName(string mesh) => _linkedMeshes.Contains(mesh);
        /// <summary>Settings of the materials on this object that will be animated by clips that do not exist yet.</summary>
        public IEnumerable<string> SettingsToCome(Transform t) => _settings.Where(s => s.on == null || s.on.Contains(t)).Select(s => s.name);
        /// <summary>True when a component only knows the path of this object or of something below it, so it must not get another parent.</summary>
        public bool IsFoundByPath(Transform t) => _byPath.Contains(t);

        /// <summary>Components, other than <paramref name="except"/>, that point at this object. Shape Changers are listed in <see cref="ShapeEntries"/> instead.</summary>
        public IEnumerable<Component> ReferencesTo(Transform t, Component except = null) =>
            _refs.TryGetValue(t, out var l) ? l.Where(c => c && c != except) : Enumerable.Empty<Component>();

        public bool IsComponentReferenced(Component c) => _componentRefs.TryGetValue(c, out var l) && l.Any(x => x && x != c);

        public HashSet<string> AnimatedProperties(Transform t)
        {
            if (_animated.TryGetValue(t, out var set)) return set;
            set = _clips.Properties(Path(t));
            if (_clips.Own.Count > 0 && _starts.Contains(t)) set = new HashSet<string>(set.Concat(_clips.Own));
            for (var p = t; p && p != Root.transform; p = p.parent)
            {
                if (!_replaces.TryGetValue(p, out var old)) continue;
                var below = Path(t).Substring(Path(p).Length);
                set = new HashSet<string>(set.Concat(_clips.Properties(Path(old) + below)));
            }
            return _animated[t] = set;
        }

        public bool IsAnimated(Transform t) => AnimatedProperties(t).Count > 0;

        /// <summary>True when an animation changes the scale of this object or of one above it.</summary>
        public bool IsScaled(Transform t)
        {
            for (; t && t != Root.transform; t = t.parent) if (AnimatedProperties(t).Any(p => p.StartsWith("m_LocalScale", StringComparison.Ordinal))) return true;
            return false;
        }

        /// <summary>The largest scale that an animation gives this object, or will give it when VRCFury has made it. Zero when there is none.</summary>
        public Vector3 LargestScale(Transform t)
        {
            _promisedScales.TryGetValue(t, out var most);
            if (_clips.Scales.Count == 0) return most;
            most = Vector3.Max(most, _clips.LargestScale(Path(t)));
            if (_starts.Contains(t) && _clips.Scales.TryGetValue("", out var own)) most = Vector3.Max(most, own);
            for (var p = t; p && p != Root.transform; p = p.parent)
                if (_replaces.TryGetValue(p, out var old)) most = Vector3.Max(most, _clips.LargestScale(Path(old) + Path(t).Substring(Path(p).Length)));
            return most;
        }

        static readonly HashSet<string> Movers = new HashSet<string> { "ModularAvatarBoneProxy", "ModularAvatarReplaceObject", "ModularAvatarWorldFixedObject", "ModularAvatarVisibleHeadAccessory", "ModularAvatarMergeArmature", "VRCFury" };

        /// <summary>False for the second of two objects with the same path: animations only find the first one.</summary>
        public bool IsReachedByPath(Transform t) => Twins(t).FirstOrDefault(x => x) is Transform first ? first == t : true;

        /// <summary>True when another object has the same path, so that the animations of the first one go over to it when the first one is gone.</summary>
        public bool HasTwin(Transform t) => Twins(t).Any(x => x && x != t);

        /// <summary>True for the first of several objects with the same path. Without it, animations that other tools only make later during the build would find the next one.</summary>
        public bool HidesTwin(Transform t) => HasTwin(t) && IsReachedByPath(t);

        Dictionary<string, List<Transform>> _twins;
        List<Transform> Twins(Transform t)
        {
            if (_twins == null)
            {
                _twins = new Dictionary<string, List<Transform>>();
                foreach (var x in Root.GetComponentsInChildren<Transform>(true))
                {
                    var path = Path(x);
                    if (!_twins.TryGetValue(path, out var l)) _twins[path] = l = new List<Transform>(1);
                    l.Add(x);
                }
            }
            return _twins.TryGetValue(Path(t), out var all) ? all : new List<Transform>();
        }

        /// <summary>The nearest parent that could be switched on or off. Objects with the same one are always shown together.</summary>
        public Transform ActivityDomain(Transform t)
        {
            // it gets another parent while building, so nothing it is below now can hide it
            if (t.GetComponents<MonoBehaviour>().Any(c => c && Movers.Contains(c.GetType().Name))) return t;
            for (var a = t.parent; a; a = a.parent)
            {
                if (a == Root.transform) return a;
                // a mesh, a PhysBone or a collider only follows the object it points at and never switches it
                if (!a.gameObject.activeSelf || ReferencesTo(a).Any(c => !(c is Renderer || c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase)) || AnimatedProperties(a).Contains("m_IsActive")) return a;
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
            if (_armatureLinks == 0) return false;
            // a link only joins bones of its own armature with bones outside of it
            if (_byLink == null)
            {
                var all = Root.GetComponentsInChildren<Transform>(true);
                _byLink = _linked.Distinct().Select(link =>
                {
                    var inside = new HashSet<Transform>(link.bone.GetComponentsInChildren<Transform>(true));
                    // the bones of a prop can have an addition to their names that VRCFury takes away. When it is not told which one, it is what the linked bone has more in its name than the one it joins
                    var extra = !string.IsNullOrWhiteSpace(link.suffix) ? new[] { link.suffix }
                        : all.Where(x => !inside.Contains(x) && x.name.Length > 0 && link.bone.name.Contains(x.name)).Select(x => link.bone.name.Replace(x.name, "")).Where(s => s.Length > 0).Distinct().ToArray();
                    IEnumerable<string> Names(Transform x) => inside.Contains(x) ? extra.Select(s => x.name.Replace(s, "")).Prepend(x.name) : new[] { x.name };
                    var names = new HashSet<string>(inside.SelectMany(Names));
                    names.IntersectWith(all.Where(x => !inside.Contains(x)).Select(x => x.name));
                    return new HashSet<Transform>(all.Where(x => Names(x).Any(names.Contains)));
                }).ToList();
            }
            if (_byLink.Any(l => l.Contains(t))) return true;
            if (_linked.Count == _armatureLinks) return false;
            // not all of them could be read, so every name that occurs twice may be one of theirs
            if (_nameCount == null) _nameCount = Root.GetComponentsInChildren<Transform>(true).GroupBy(x => x.name).ToDictionary(g => g.Key, g => g.Count());
            return _nameCount.TryGetValue(t.name, out var n) && n > 1;
        }
    }
}
