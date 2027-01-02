using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    internal sealed class PokoMeshes
    {
        readonly PokoOptimizer _o;
        PokoUsage Usage => _o.Usage;
        public PokoMeshes(PokoOptimizer o) { _o = o; }

        // ---------------------------------------------------------------- merging

        sealed class Sync { public string Key; public object Binding; public string Local; }

        public void Merge()
        {
            var groups = new Dictionary<string, List<Renderer>>();
            var order = new List<string>();
            foreach (var r in _o.Root.GetComponentsInChildren<Renderer>(true))
            {
                // a mesh without bones is only looked at when it can join one that has them
                if (!(r is SkinnedMeshRenderer || r is MeshRenderer && _o.Options.MergeStaticMeshes && _o.Options.MergeMeshes)) continue;
                var why = WhyFixed(r);
                if (why != null) { if (why.Length > 0) _o.Report.Keep(PokoZone.Mesh, r.name, why); continue; }
                var key = GroupKey(r);
                if (!groups.TryGetValue(key, out var l)) { groups[key] = l = new List<Renderer>(); order.Add(key); }
                l.Add(r);
            }
            // a mesh without bones joins a skinned group in the same place; it never becomes skinned just for itself
            foreach (var key in order.Where(k => k.StartsWith("static|")).ToArray())
            {
                var set = groups[key];
                var home = order.FirstOrDefault(k => !k.StartsWith("static|") && k.EndsWith(key.Substring(6)));
                if (home != null) groups[home].AddRange(set);
                groups.Remove(key);
            }
            foreach (var key in order)
            {
                if (!groups.TryGetValue(key, out var all)) continue;
                all = all.OrderBy(Place).ToList();
                if (!_o.Options.MergeMeshes) { foreach (var r in all) MergeGroup(new List<Renderer> { r }); continue; }
                foreach (var set in ByShape(all))
                {
                    // see-through meshes are sorted by distance as long as they are separate, so joining them needs a look
                    var risky = set.Count > 1 && !Quiet(set);
                    if (!risky) { MergeGroup(set); continue; }
                    if (_o.Look != null && TryMerge(set)) continue;
                    foreach (var part in ByQueue(set)) MergeGroup(part);
                }
            }
        }

        int Place(Renderer r) => Array.IndexOf(_order ??= _o.Root.GetComponentsInChildren<Transform>(true), r.transform);
        Transform[] _order;

        /// <summary>Null when the mesh is free to be rebuilt, otherwise the reason (empty: nothing to report).</summary>
        string WhyFixed(Renderer r)
        {
            var s = r as SkinnedMeshRenderer;
            var mesh = s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
            if (!mesh || PokoStats.EditorOnly(r.transform, _o.Root.transform)) return "";
            if (_o.IsExcluded(r.transform)) return "";
            if (!mesh.isReadable) return "why.unreadable";
            if (!PlainMesh(r)) return "why.format";
            if (s)
            {
                if (r.transform == _o.Root.transform || r.transform.childCount > 0 || s.bones.Any(b => b && b == r.transform)) return "why.children";
                if (r.GetComponents<Component>().Any(c => !c || !(c is Transform || c == r || PokoUsage.IsType(c, "ModularAvatarBlendshapeSync") || PokoUsage.IsType(c, "ModularAvatarShapeChanger")))) return "why.component";
            }
            // the object of a mesh without bones stays as a bone, so other components on it do no harm, unless they work on the mesh or switch it
            else if (r.transform == _o.Root.transform || r.GetComponents<Component>().Any(c => !c || Usage.IsComponentReferenced(c) || NeedsMesh(c))) return "why.component";
            if (!r.gameObject.activeSelf || !r.enabled) return "why.toggle";
            if (s ? Usage.IsAnimated(r.transform) : Usage.AnimatedProperties(r.transform).Any(p => p == "m_IsActive" || p == "m_Enabled" || p.StartsWith("material.") || p.StartsWith("m_Materials"))) return "why.animated";
            if (Usage.ReferencesTo(r.transform).Any(c => c.transform != r.transform) || s && (PokoFinish.Dances(_o, s) || Usage.IsLinkedByName(r.name))) return "why.referenced";
            if (r.sharedMaterials.Any(m => m && SpecialShader(m))) return "why.shader";
            // without a root bone the merged mesh measures from another place
            return !(s && s.rootBone) && UsesPlace(_o, r) ? "why.shader" : null;
        }

        /// <summary>
        /// True when a component of another tool can work on its own object: it changes the mesh (Avatar Optimizer, Meshia) or is a toggle for it without naming it (lilycalInventory).
        /// Those of VRChat only need the object.
        /// </summary>
        static bool NeedsMesh(Component c) => c is MonoBehaviour && !(c is PokoOptimizedOutfit) && !(c.GetType().Namespace ?? "").StartsWith("VRC.", StringComparison.Ordinal);

        /// <summary>True when a mesh with this material can not be joined with others.</summary>
        internal static bool SpecialShader(Material m) => NeedsNumbers(m) || m.GetTag("DisableBatching", false, "False") == "True";

        /// <summary>Pictures in which a shader looks up every vertex by its number: VRCFury SPS and Thry's TPS.</summary>
        static readonly string[] ByNumber = { "_SPS_Bake", "_TPS_BakedMesh" };

        /// <summary>True when the shader knows vertices by their number. A mesh that is built again gives them new ones, so it has to stay as it is.</summary>
        internal static bool NeedsNumbers(Material m)
        {
            var n = m.shader.name.ToLowerInvariant();
            if (n.Contains("penetrat") || n.Contains("orifice") || ByNumber.Any(p => m.HasProperty(p) && m.GetTexture(p))) return true;
            return m.HasProperty("_IDMaskCompile") && m.GetFloat("_IDMaskCompile") != 0 && m.HasProperty("_IDMaskFrom") && m.GetFloat("_IDMaskFrom") == 8;
        }

        /// <summary>True when a material of this renderer measures from the place of the mesh itself. That is the root bone, or the object of a mesh without bones.</summary>
        internal static bool UsesPlace(PokoOptimizer o, Renderer r)
        {
            var animated = AnimatedSettings(o, r);
            return r.sharedMaterials.Any(m => m && PokoShader.Of(m).UsesPlace(m, animated));
        }

        public static bool PlainMesh(Renderer r)
        {
            var s = r as SkinnedMeshRenderer;
            var m = s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
            if (!m || r.sharedMaterials.Length != m.subMeshCount || m.subMeshCount == 0) return false;
            for (var i = 0; i < m.subMeshCount; i++) if (m.GetTopology(i) != MeshTopology.Triangles) return false;
            // without normals Unity lights a mesh without bones differently from one with bones
            if (!s) return m.HasVertexAttribute(VertexAttribute.Normal);
            var bones = s.bones;
            if (m.bindposes.Length == 0 || bones.Length < m.bindposes.Length || m.GetBonesPerVertex().Length != m.vertexCount) return false;
            // what hangs on a missing bone stays where the object itself is, and that would be another place after merging
            return bones.All(b => b) || m.GetAllBoneWeights().All(w => w.weight == 0 || bones[w.boneIndex]);
        }

        string GroupKey(Renderer r)
        {
            var s = r as SkinnedMeshRenderer;
            var mesh = PokoMeshBuilder.Part.Of(r).Mesh;
            var common = string.Join("|", "", Usage.ActivityDomain(r.transform).GetInstanceID(), r.gameObject.layer, r.tag, r.shadowCastingMode, r.receiveShadows, r.lightProbeUsage, r.reflectionProbeUsage,
                r.allowOcclusionWhenDynamic, r.renderingLayerMask, r.sortingLayerID, r.sortingOrder, mesh.HasVertexAttribute(VertexAttribute.Normal), mesh.HasVertexAttribute(VertexAttribute.Tangent));
            return s ? string.Join("|", s.rootBone ? s.rootBone.GetInstanceID() : 0, r.probeAnchor ? r.probeAnchor.GetInstanceID() : 0, s.quality, s.skinnedMotionVectors) + common : "static" + common;
        }

        /// <summary>Components look blendshapes up by name, so meshes that need different values for the same name stay apart.</summary>
        IEnumerable<List<Renderer>> ByShape(List<Renderer> all)
        {
            var buckets = new List<(List<Renderer> members, Dictionary<string, float> shapes)>();
            foreach (var r in all)
            {
                var s = r as SkinnedMeshRenderer;
                var named = s ? Enumerable.Range(0, s.sharedMesh.blendShapeCount).Select(i => (n: s.sharedMesh.GetBlendShapeName(i), w: s.GetBlendShapeWeight(i))).Where(x => Usage.IsNamedInComponent(x.n)).ToArray() : new (string n, float w)[0];
                var bucket = buckets.FirstOrDefault(b => !named.Any(x => b.shapes.TryGetValue(x.n, out var w) && w != x.w));
                if (bucket.members == null) buckets.Add(bucket = (new List<Renderer>(), new Dictionary<string, float>()));
                bucket.members.Add(r);
                foreach (var x in named) bucket.shapes[x.n] = x.w;
            }
            // a mesh without bones needs a partner
            return buckets.Select(b => b.members).Where(m => m.Any(r => r is SkinnedMeshRenderer));
        }

        static int[] Queues(Renderer r) => r.sharedMaterials.Where(m => m && PokoShader.OrderMatters(m)).Select(m => m.renderQueue).Distinct().ToArray();
        /// <summary>True when no two of them have see-through materials of the same render queue.</summary>
        internal static bool Quiet(List<Renderer> set) => set.SelectMany(Queues).GroupBy(q => q).All(g => g.Count() == 1);

        List<List<Renderer>> ByQueue(List<Renderer> all)
        {
            var parts = Apart(all);
            foreach (var p in parts.Where(p => p.Count == 1 && Queues(p[0]).Length > 0)) _o.Report.Keep(PokoZone.Mesh, p[0].name, "why.transparent");
            return parts.Where(p => p.Any(r => r is SkinnedMeshRenderer)).ToList();
        }

        /// <summary>Splits them into sets that are <see cref="Quiet"/>.</summary>
        internal static List<List<Renderer>> Apart(List<Renderer> all)
        {
            var buckets = new List<(List<Renderer> members, HashSet<int> queues)>();
            foreach (var r in all)
            {
                var queues = Queues(r);
                var bucket = buckets.FirstOrDefault(b => !queues.Any(b.queues.Contains));
                if (bucket.members == null) buckets.Add(bucket = (new List<Renderer>(), new HashSet<int>()));
                bucket.members.Add(r); bucket.queues.UnionWith(queues);
            }
            return buckets.Select(b => b.members).ToList();
        }

        /// <summary>Joins see-through meshes and keeps the result only when it looks the same from all sides.</summary>
        bool TryMerge(List<Renderer> set)
        {
            var before = _o.Look.Take(set);
            // the clothes over the skin that was shrunk away are not in the picture, so it only goes when the meshes are joined for good
            var merged = Join(set, out var apply, out var discard, false);
            if (merged == null) return false;
            var difference = _o.Look.Compare(before, _o.Look.Take(new[] { merged }, before));
            var ok = _o.Look.Judge(_o.Report, set[0].transform.parent.name, difference);
            if (!ok) { discard(); return false; }
            if (_o.Options.RemoveHiddenPolygons && set.OfType<SkinnedMeshRenderer>().Any(Shrinks)) { discard(); Join(set, out apply, out _); }
            apply();
            return true;
        }

        static bool Shrinks(SkinnedMeshRenderer r) => Enumerable.Range(0, r.sharedMesh.blendShapeCount).Any(i => r.GetBlendShapeWeight(i) != 0 && PokoMeshBuilder.IsShrink(r.sharedMesh.GetBlendShapeName(i)));

        void MergeGroup(List<Renderer> set) { if (Join(set, out var apply, out _) != null) apply(); }

        /// <summary>Builds the joined mesh on its own object. The caller decides whether it replaces the sources.</summary>
        /// <param name="last">False for a try, which still has the skin that was shrunk away.</param>
        Renderer Join(List<Renderer> set, out Action apply, out Action discard, bool last = true)
        {
            apply = discard = null;
            var first = set.OfType<SkinnedMeshRenderer>().First();
            var parts = new List<PokoMeshBuilder.Part>();
            var materials = new List<Material>();
            foreach (var r in set)
            {
                var part = PokoMeshBuilder.Part.Of(r);
                part.OutSlot = Enumerable.Range(materials.Count, part.Mesh.subMeshCount).ToArray();
                part.DropShrunk = last && _o.Options.RemoveHiddenPolygons;
                if (!(r is SkinnedMeshRenderer)) part.Rigid = r.transform;
                parts.Add(part);
                materials.AddRange(r.sharedMaterials);
            }

            // blendshapes: keep the driven ones, make the fixed ones part of the mesh, drop the ones at zero
            var shapes = new List<PokoMeshBuilder.Shape>();
            var byKey = new Dictionary<string, PokoMeshBuilder.Shape>();
            var names = new HashSet<string>();
            var bindings = new List<Sync>();
            var renamed = new Dictionary<(int part, string shape), string>();
            int removed = 0, joined = 0;
            for (var p = 0; p < set.Count; p++)
            {
                var mesh = parts[p].Mesh;
                var sync = ReadSync(set[p]);
                for (var i = 0; i < mesh.blendShapeCount && set[p] is SkinnedMeshRenderer; i++)
                {
                    var n = mesh.GetBlendShapeName(i);
                    var w = parts[p].Weights[i];
                    var driver = sync.FirstOrDefault(s => s.Local == n);
                    var changers = string.Join(";", Usage.ShapeEntries.Where(e => e.Target == set[p].transform && e.Shape == n).Select(e => e.Changer.GetInstanceID() + "," + e.Type + "," + e.Value.ToString("R")).OrderBy(x => x, StringComparer.Ordinal));
                    var frames = Enumerable.Range(0, mesh.GetBlendShapeFrameCount(i)).Select(f => mesh.GetBlendShapeFrameWeight(i, f)).ToArray();
                    var named = Usage.IsNamedInComponent(n);
                    if (driver == null && changers.Length == 0 && !named && _o.Options.RemoveBlendShapes)
                    {
                        if (w == 0) { removed++; continue; }
                        if (frames.Length == 1 && frames[0] != 0) { parts[p].Bake.Add(i); removed++; continue; }
                    }
                    var driven = driver != null ? driver.Key : "";
                    // shapes that follow the same slider always move together, whatever they are called
                    var free = _o.Options.MergeSameShapes && driven.Length > 0 && !named && changers.Length == 0;
                    var key = (free ? "" : n) + "|" + w.ToString("R") + "|" + driven + "|" + changers + "|" + string.Join(",", frames);
                    if (!byKey.TryGetValue(key, out var shape) || !free && shape.Sources.Any(s => s.part == p))
                    {
                        var unique = n;
                        for (var k = 2; !names.Add(unique); k++) unique = n + "_" + k;
                        byKey[key] = shape = new PokoMeshBuilder.Shape { Name = unique, Weight = w };
                        shapes.Add(shape);
                        if (driver != null) bindings.Add(new Sync { Binding = driver.Binding, Local = unique });
                    }
                    else if (shape.Sources.Any(s => s.part == p)) joined++;
                    shape.Sources.Add((p, i));
                    renamed[(p, n)] = shape.Name;
                }
            }
            if (set.Count == 1 && removed + joined == 0) return null;

            var parent = set.Count == 1 ? first.transform.parent : CommonParent(set);
            if (set.Count > 1)
            {
                var mirrored = (first.rootBone ? first.rootBone : parent).localToWorldMatrix.determinant < 0;
                for (var p = 0; p < set.Count; p++) parts[p].Flip = PokoMeshBuilder.Mirrored(set[p]) != mirrored;
            }
            var name = set.Count == 1 ? first.name : parent.name + "_Merged";
            var built = PokoMeshBuilder.Build(Usage, name, parts, materials.Count, shapes);
            _o.Store.Add(built.Mesh, name);

            var go = new GameObject(set.Count == 1 ? name : UniqueChild(parent, name)) { layer = first.gameObject.layer, tag = first.gameObject.tag };
            go.transform.SetParent(parent, false);
            var target = go.AddComponent<SkinnedMeshRenderer>();
            EditorUtility.CopySerialized(first, target);
            if (set.Count == 1) { go.transform.localPosition = first.transform.localPosition; go.transform.localRotation = first.transform.localRotation; go.transform.localScale = first.transform.localScale; }
            var bounds = MergeBounds(set, first.rootBone ? first.rootBone : go.transform);
            MakeRoom(ref bounds, set, first.rootBone ? first.rootBone : go.transform, Usage);
            target.sharedMesh = built.Mesh;
            target.bones = built.Bones;
            target.sharedMaterials = materials.ToArray();
            target.localBounds = bounds;
            target.updateWhenOffscreen = set.OfType<SkinnedMeshRenderer>().Any(r => r.updateWhenOffscreen);
            for (var i = 0; i < shapes.Count; i++) target.SetBlendShapeWeight(i, shapes[i].Weight);

            var count = removed;
            var same = joined;
            discard = () => { _o.Store.Drop(built.Mesh); Object.DestroyImmediate(go); };
            apply = () =>
            {
                if (set.Count == 1)
                {
                    // keep the object itself, so everything that points at it stays valid
                    EditorUtility.CopySerialized(target, first);
                    Object.DestroyImmediate(go);
                    WriteSync(new List<Renderer> { first }, first.gameObject, bindings);
                }
                else
                {
                    var changed = Usage.ShapeEntries.Any(e => e.Changer && set.Any(r => r.transform == e.Target || r.transform == e.Changer.transform));
                    WriteSync(set, go, bindings);
                    MoveShapeEntries(set, go, renamed);
                    foreach (var r in set.Where(r => r is SkinnedMeshRenderer))
                        foreach (var c in r.GetComponents<Component>())
                            if (PokoUsage.IsType(c, "ModularAvatarShapeChanger")) EditorUtility.CopySerialized(c, go.AddComponent(c.GetType()));
                    // see-through meshes at the same distance are drawn in hierarchy order, so take the place of the first one
                    var place = set[0].transform;
                    while (place.parent != parent) place = place.parent;
                    go.transform.SetSiblingIndex(place.GetSiblingIndex());
                    _o.Report.Done(PokoZone.Mesh, "log.merged", go.name, set.Count, string.Join(", ", set.Select(r => r.name)));
                    foreach (var r in set)
                    {
                        if (r is SkinnedMeshRenderer) { Object.DestroyImmediate(r.gameObject); continue; }
                        var f = r.GetComponent<MeshFilter>();
                        Object.DestroyImmediate(r); Object.DestroyImmediate(f);
                    }
                    // entries have been moved or taken out, and the next group has to find them where they are now
                    if (changed) _o.Refresh();
                }
                if (count > 0) _o.Report.Done(PokoZone.Mesh, "log.shapes", name, count);
                if (same > 0) _o.Report.Done(PokoZone.Mesh, "log.sameShapes", name, same);
                var dropped = parts.Sum(x => x.Dropped);
                if (dropped > 0) _o.Report.Done(PokoZone.Mesh, "log.hiddenPolygons", name, dropped);
            };
            return target;
        }

        static Transform CommonParent(List<Renderer> set)
        {
            var p = set[0].transform.parent;
            while (!set.All(r => r.transform.IsChildOf(p))) p = p.parent;
            return p;
        }

        static string UniqueChild(Transform parent, string name)
        {
            var n = name;
            for (var i = 2; parent.Cast<Transform>().Any(c => c.name == n); i++) n = name + "_" + i;
            return n;
        }

        /// <summary>
        /// The bounds of a skinned mesh only follow its root bone. A mesh without bones had its own, which followed its object, so now there has to be room
        /// for every place that object can get to when the bones in between turn.
        /// </summary>
        internal static void MakeRoom(ref Bounds bounds, IEnumerable<Renderer> set, Transform target, PokoUsage usage)
        {
            foreach (var r in set)
            {
                var t = r.transform;
                if (r is SkinnedMeshRenderer || t == target || t.parent == target && !usage.IsAnimated(t)) continue;
                var common = t;
                while (common.parent && !target.IsChildOf(common)) common = common.parent;
                float way = 0, size = 0;
                foreach (var end in new[] { t, target }) for (var x = end; x != common; x = x.parent) way += (x.position - x.parent.position).magnitude;
                var box = r.localBounds;
                for (var i = 0; i < 8; i++)
                    size = Mathf.Max(size, (t.localToWorldMatrix.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1))) - t.position).magnitude);
                var m = target.localToWorldMatrix;
                var least = Mathf.Min(m.MultiplyVector(Vector3.right).magnitude, Mathf.Min(m.MultiplyVector(Vector3.up).magnitude, m.MultiplyVector(Vector3.forward).magnitude));
                if (least > 1e-6f) bounds.Encapsulate(new Bounds(Vector3.zero, Vector3.one * ((way + size) * 2 / least)));
            }
        }

        internal static Bounds MergeBounds(List<Renderer> set, Transform target)
        {
            var points = new List<Vector3>();
            foreach (var r in set)
            {
                var s = r as SkinnedMeshRenderer;
                var from = s && s.rootBone ? s.rootBone : r.transform;
                var box = r.localBounds;
                if (from == target) { points.Add(box.min); points.Add(box.max); continue; }
                var m = target.worldToLocalMatrix * from.localToWorldMatrix;
                for (var i = 0; i < 8; i++) points.Add(m.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1))));
            }
            var b = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) b.Encapsulate(p);
            return b;
        }

        // ---------------------------------------------------------------- Modular Avatar components (read and written by name, so the package stays optional)

        static List<Sync> ReadSync(Renderer r)
        {
            var list = new List<Sync>();
            var c = r.GetComponents<Component>().FirstOrDefault(x => PokoUsage.IsType(x, "ModularAvatarBlendshapeSync"));
            if (!c) return list;
            using (var so = new SerializedObject(c))
            {
                var b = so.FindProperty("Bindings");
                for (var i = 0; b != null && i < b.arraySize; i++)
                {
                    var e = b.GetArrayElementAtIndex(i);
                    var source = e.FindPropertyRelative("Blendshape").stringValue;
                    var local = e.FindPropertyRelative("LocalBlendshape").stringValue;
                    if (string.IsNullOrEmpty(local)) local = source;
                    var curve = e.FindPropertyRelative("RemapCurve");
                    var keys = curve == null ? "" : string.Join(";", curve.animationCurveValue.keys.Select(k => k.time + "," + k.value + "," + k.inTangent + "," + k.outTangent));
                    var valid = e.FindPropertyRelative("RemapCurveIsValid");
                    list.Add(new Sync { Local = local, Binding = e.boxedValue, Key = e.FindPropertyRelative("ReferenceMesh.referencePath").stringValue + ":" + source + ":" + (valid != null && valid.boolValue ? keys : "") });
                }
            }
            return list;
        }

        static void WriteSync(List<Renderer> set, GameObject target, List<Sync> bindings)
        {
            var source = set.SelectMany(r => r.GetComponents<Component>()).FirstOrDefault(c => PokoUsage.IsType(c, "ModularAvatarBlendshapeSync"));
            if (!source || bindings.Count == 0) return;
            var copy = source.gameObject == target ? source : target.AddComponent(source.GetType());
            if (copy != source) EditorUtility.CopySerialized(source, copy);
            using (var so = new SerializedObject(copy))
            {
                var b = so.FindProperty("Bindings");
                b.arraySize = bindings.Count;
                for (var i = 0; i < bindings.Count; i++)
                {
                    var e = b.GetArrayElementAtIndex(i);
                    e.boxedValue = bindings[i].Binding;
                    e.FindPropertyRelative("LocalBlendshape").stringValue = bindings[i].Local;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Shape Changers that moved a shape of one of the old meshes now move the shape of the joined mesh.</summary>
        void MoveShapeEntries(List<Renderer> set, GameObject target, Dictionary<(int part, string shape), string> renamed)
        {
            var part = new Dictionary<Transform, int>();
            for (var i = 0; i < set.Count; i++) part[set[i].transform] = i;
            var path = Usage.Path(target.transform);
            foreach (var g in Usage.ShapeEntries.Where(e => e.Changer && e.Target && part.ContainsKey(e.Target)).GroupBy(e => e.Changer).ToArray())
                using (var so = new SerializedObject(g.Key))
                {
                    var list = so.FindProperty("m_shapes");
                    var seen = new HashSet<string>();
                    var drop = new List<int>();
                    foreach (var e in g)
                    {
                        if (!renamed.TryGetValue((part[e.Target], e.Shape), out var shape)) { drop.Add(e.Index); continue; }
                        if (!seen.Add(shape + "|" + e.Type)) { drop.Add(e.Index); continue; }
                        var item = list.GetArrayElementAtIndex(e.Index);
                        item.FindPropertyRelative("Object.referencePath").stringValue = path;
                        item.FindPropertyRelative("Object.targetObject").objectReferenceValue = target;
                        item.FindPropertyRelative("ShapeName").stringValue = shape;
                    }
                    foreach (var i in drop.OrderByDescending(i => i)) list.DeleteArrayElementAtIndex(i);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
        }

        // ---------------------------------------------------------------- material slots

        static readonly HashSet<string> SafeReferences = new HashSet<string>
        {
            "VRCAvatarDescriptor", "ModularAvatarBlendshapeSync", "ModularAvatarShapeChanger", "ModularAvatarObjectToggle", "ModularAvatarMenuItem", "ModularAvatarMeshSettings", "PokoOptimizedAvatar"
        };

        /// <summary>True when nothing depends on the number or order of this renderer's material slots.</summary>
        public static bool SlotsAreFree(PokoOptimizer o, Renderer r) => WhySlotsFixed(o, r) == null;

        /// <summary>Null when the material slots may change, otherwise the reason.</summary>
        public static string WhySlotsFixed(PokoOptimizer o, Renderer r)
        {
            if (o.IsExcluded(r.transform)) return o.IsForeign(r.transform) ? "why.tool" : "why.excluded";
            if (!(r is SkinnedMeshRenderer || r is MeshRenderer)) return "why.particle";
            if (PokoStats.EditorOnly(r.transform, o.Root.transform) || !PlainMesh(r)) return "why.format";
            if (!PokoMeshBuilder.Part.Of(r).Mesh.isReadable) return "why.unreadable";
            if (r.sharedMaterials.Any(m => m && NeedsNumbers(m))) return "why.shader";
            if (!r.GetComponents<Component>().All(c => c && (c is Transform || c == r || c is MeshFilter || c is VRC.Dynamics.VRCPhysBoneBase || SafeReferences.Contains(c.GetType().Name) || o.Usage.IsPlainToggle(c)))) return "why.component";
            if (!o.Usage.ReferencesTo(r.transform).All(c => SafeReferences.Contains(c.GetType().Name) || c is SkinnedMeshRenderer || c is VRC.Dynamics.VRCPhysBoneBase || o.Usage.IsPlainToggle(c))) return "why.referenced";
            return o.Usage.AnimatedProperties(r.transform).Any(p => p.StartsWith("m_Materials")) ? "why.slotsFixed" : null;
        }

        /// <summary>Material settings that an animation changes on this renderer (on all of its slots at once), now or when other tools have made theirs. For the alpha of a color the values are there too, see <see cref="PokoShader.AlphaMoves"/>.</summary>
        public static HashSet<string> AnimatedSettings(PokoOptimizer o, Renderer r)
        {
            // nobody knows the values of clips that do not exist yet
            var set = new HashSet<string>(o.Usage.SettingsToCome(r.transform).SelectMany(n => new[] { n, n + ".a=NaN" }));
            foreach (var p in o.Usage.AnimatedProperties(r.transform))
            {
                if (!p.StartsWith("material.")) continue;
                var n = p.Substring(9);
                var dot = n.IndexOf('.');
                set.Add(dot < 0 ? n : n.Substring(0, dot));
                if (dot > 0 && n.IndexOf(".a=", dot, StringComparison.Ordinal) == dot) set.Add(n);
            }
            return set;
        }

        /// <summary>
        /// New slot of every old slot. Surfaces that cover each other are drawn slot by slot, so a see-through slot may only move up
        /// when no other slot of the same render queue lies in between.
        /// </summary>
        public static int[] MergedSlots(Material[] mats, Func<Material, Material, bool> same, out List<Material> slots)
        {
            slots = new List<Material>();
            var target = new int[mats.Length];
            for (var i = 0; i < mats.Length; i++)
            {
                var found = -1;
                for (var k = slots.Count - 1; k >= 0 && found < 0; k--)
                {
                    if (mats[i] && slots[k] && (slots[k] == mats[i] || same(slots[k], mats[i]))) { found = k; break; }
                    if (mats[i] && slots[k] && PokoShader.OrderMatters(mats[i]) && slots[k].renderQueue == mats[i].renderQueue) break;
                }
                if (found < 0) { found = slots.Count; slots.Add(mats[i]); }
                target[i] = found;
            }
            return target;
        }

        public void MergeSlots()
        {
            foreach (var r in _o.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterials.Length < 2 || !SlotsAreFree(_o, r)) continue;
                var old = r.sharedMaterials;
                var animated = AnimatedSettings(_o, r);
                var target = MergedSlots(old, (a, b) => !Usage.KeepsToItself(a) && !Usage.KeepsToItself(b) && PokoMaterials.Same(a, b, animated), out var slots);
                if (slots.Count == old.Length) continue;
                Rebuild(_o, r, target, slots.ToArray());
                _o.Report.Done(PokoZone.Material, "log.slots", r.name, old.Length, slots.Count);
            }
        }

        /// <summary>Gives a renderer new slots (and optionally new UVs) while every blendshape stays as it was.</summary>
        public static void Rebuild(PokoOptimizer o, Renderer r, int[] outSlot, Material[] materials, int[][] move = null, List<Vector4> moves = null, List<int> keeps = null)
        {
            var part = PokoMeshBuilder.Part.Of(r);
            part.OutSlot = outSlot; part.Move = move; part.Moves = moves; part.Keeps = keeps;
            var mesh = part.Mesh;
            if (o.Store.Made(mesh) && PokoMeshBuilder.Repaint(part, materials.Length) is Mesh again)
            {
                o.Store.Add(again, r.name);
                if (r is SkinnedMeshRenderer same)
                {
                    var bounds = same.localBounds;
                    same.sharedMesh = again;
                    same.sharedMaterials = materials;
                    same.localBounds = bounds;
                    for (var i = 0; i < part.Weights.Length; i++) same.SetBlendShapeWeight(i, part.Weights[i]);
                }
                else
                {
                    again.bounds = mesh.bounds;
                    r.GetComponent<MeshFilter>().sharedMesh = again;
                    r.sharedMaterials = materials;
                }
                return;
            }
            var shapes = Enumerable.Range(0, mesh.blendShapeCount).Select(i => new PokoMeshBuilder.Shape { Name = mesh.GetBlendShapeName(i), Weight = r is SkinnedMeshRenderer ? part.Weights[i] : 0, Sources = { (0, i) } }).ToList();
            var built = PokoMeshBuilder.Build(o.Usage, mesh.name, new List<PokoMeshBuilder.Part> { part }, materials.Length, shapes);
            o.Store.Add(built.Mesh, r.name);
            if (r is SkinnedMeshRenderer s)
            {
                var bounds = s.localBounds;
                s.sharedMesh = built.Mesh;
                s.bones = built.Bones;
                s.sharedMaterials = materials;
                s.localBounds = bounds;
                for (var i = 0; i < shapes.Count; i++) s.SetBlendShapeWeight(i, shapes[i].Weight);
            }
            else
            {
                built.Mesh.bounds = mesh.bounds;
                r.GetComponent<MeshFilter>().sharedMesh = built.Mesh;
                r.sharedMaterials = materials;
            }
        }
    }
}
