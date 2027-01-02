using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.PhysBone.Components;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>PhysBone steps. Every change is checked: each swinging bone must keep exactly the same settings, otherwise the change is undone.</summary>
    internal sealed class PokoPhysBones
    {
        const int MaxBonesPerGroup = 128;
        /// <summary>Only one chain of a component can be grabbed at a time, so grabbable groups stay small.</summary>
        const int MaxGrabbable = 4;
        /// <summary>On Quest and phones VRChat switches off every PhysBone when all of them together move more bones than this.</summary>
        const int MostMoved = 64;
        readonly PokoOptimizer _o;
        PokoUsage Usage => _o.Usage;
        public PokoPhysBones(PokoOptimizer o) { _o = o; }

        /// <summary>A root outside of the avatar belongs to something else in the scene. A trial copy points at it as well, so nothing below it may change.</summary>
        VRCPhysBone[] All() => _o.Root.GetComponentsInChildren<VRCPhysBone>(true).Where(p => p.GetRootTransform().IsChildOf(_o.Root.transform) && !_o.IsExcluded(p.transform) && !_o.IsExcluded(p.GetRootTransform()) && !PokoStats.EditorOnly(p.transform, _o.Root.transform)).ToArray();

        // ---------------------------------------------------------------- comparison

        static bool Swings(VRCPhysBoneBase p, VRCPhysBoneBase.Bone b) =>
            b.childCount == 1 || (b.childCount == 0 && p.endpointPosition != Vector3.zero) || (b.childCount > 1 && p.multiChildType != VRCPhysBoneBase.MultiChildType.Ignore);

        static float[] Values(VRCPhysBoneBase p, VRCPhysBoneBase.Bone b)
        {
            var t = p.CalcBoneRatio(b.boneChainIndex);
            var angle = p.CalcMaxAngle(t); var rotation = p.CalcLimitRotation(t);
            var limited = p.limitType != VRCPhysBoneBase.LimitType.None; var polar = p.limitType == VRCPhysBoneBase.LimitType.Polar;
            var gravity = p.CalcGravity(t);
            return new[]
            {
                p.CalcPull(t), p.CalcSpring(t), p.integrationType == VRCPhysBoneBase.IntegrationType.Simplified ? 0 : p.CalcStiffness(t), p.CalcImmobile(t), gravity, gravity == 0 ? 0 : p.CalcGravityFalloff(t),
                limited ? angle.x : 0, polar ? angle.y : 0, limited ? rotation.x : 0, limited ? rotation.y : 0, limited ? rotation.z : 0,
                p.CalcMaxStretch(t), p.CalcMaxSquish(t), p.CalcStretchMotion(t), p.CalcRadius(p.CalcTransformRatio(b.boneChainIndex)), p.CalcRadius(p.CalcTransformRatio(b.boneChainIndex + 1))
            };
        }

        static Dictionary<Transform, float[]> Snapshot(VRCPhysBoneBase p)
        {
            p.InitTransforms(true);
            var d = new Dictionary<Transform, float[]>();
            foreach (var b in p.bones) if (Swings(p, b)) d[b.transform] = Values(p, b);
            return d;
        }

        static bool Same(Dictionary<Transform, float[]> a, Dictionary<Transform, float[]> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var kv in a)
            {
                if (!b.TryGetValue(kv.Key, out var o)) return false;
                for (var i = 0; i < o.Length; i++) if (Mathf.Abs(o[i] - kv.Value[i]) > 1e-5f * Mathf.Max(1, Mathf.Abs(o[i]))) return false;
            }
            return true;
        }

        bool IsFree(VRCPhysBone p) => !Usage.IsComponentReferenced(p) && !Usage.IsAnimated(p.transform) && !IsRequired(p);

        /// <summary>Unity refuses to remove a PhysBone while a component of another tool beside it requires one.</summary>
        static bool IsRequired(VRCPhysBone p) => p.GetComponents<Component>().Where(c => c).SelectMany(c => c.GetType().GetCustomAttributes(typeof(RequireComponent), true)).Cast<RequireComponent>()
            .Any(a => new[] { a.m_Type0, a.m_Type1, a.m_Type2 }.Any(typeof(VRCPhysBoneBase).IsAssignableFrom));

        // ---------------------------------------------------------------- unused

        /// <summary>This and the steps below return false when they changed nothing.</summary>
        public bool RemoveUnused()
        {
            var weighted = PokoUsage.WeightedBones(_o.Root);
            var removed = 0;
            foreach (var p in All())
            {
                if (!string.IsNullOrEmpty(p.parameter) || !IsFree(p)) continue;
                p.InitTransforms(true);
                var root = p.GetRootTransform();
                var moves = p.bones.Any(b => b.transform && b.transform != root && NeedsMovement(b.transform, weighted)) || NeedsMovement(root, weighted);
                // one that is switched off moves nothing, and nothing can switch it on
                if (p.enabled && (moves || root.GetComponentsInChildren<Transform>(true).Any(t => NeedsMovement(t, weighted)))) continue;
                // a PhysBone further up skips bones that have one of their own. It must not get them now, or the bone where they start would swing in another way
                var above = _o.Root.GetComponentsInChildren<VRCPhysBoneBase>(true).Where(q => q != p && root.parent && root.parent.IsChildOf(q.GetRootTransform())).Where(q =>
                {
                    q.InitTransforms(true);
                    return q.bones.Any(b => b.transform == root.parent) && q.bones.All(b => b.transform != root) && !q.ignoreTransforms.Contains(root);
                }).ToArray();
                // one that may not change, like those of the avatar around the copy of an outfit, can not be told. So this one stays
                if (above.Any(q => _o.IsExcluded(q.transform))) continue;
                foreach (var q in above) q.ignoreTransforms = q.ignoreTransforms.Append(root).ToList();
                Object.DestroyImmediate(p);
                removed++;
            }
            if (removed > 0) _o.Report.Done(PokoZone.PhysBone, "log.pbUnused", removed);

            var colliders = 0;
            var used = new HashSet<VRCPhysBoneColliderBase>(_o.Root.GetComponentsInChildren<VRCPhysBoneBase>(true).SelectMany(p => p.colliders).Where(c => c));
            foreach (var c in _o.Root.GetComponentsInChildren<VRCPhysBoneCollider>(true))
            {
                // moving or switching a collider that nothing collides with has no effect either
                if (_o.IsExcluded(c.transform) || used.Contains(c) || IsGlobal(c) || Usage.IsComponentReferenced(c)) continue;
                Object.DestroyImmediate(c);
                colliders++;
            }
            if (colliders > 0) _o.Report.Done(PokoZone.PhysBone, "log.colliders", colliders);
            return removed + colliders > 0;
        }

        static readonly System.Reflection.FieldInfo Global = typeof(VRCPhysBoneColliderBase).GetField("globalCollision");
        /// <summary>Global colliders push PhysBones without being in their lists. Older SDKs do not have them.</summary>
        static bool IsGlobal(VRCPhysBoneColliderBase c) => Global != null && Global.GetValue(c).ToString() != "False";

        bool NeedsMovement(Transform t, HashSet<Transform> weighted) =>
            weighted.Contains(t) || Usage.IsHumanoid(t) || Usage.HasCounterpart(t, true) || _o.IsExcluded(t)
            || t.GetComponents<Component>().Any(c => !(c is Transform || c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase))
            || Usage.ReferencesTo(t).Any(c => !(c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase));

        // ---------------------------------------------------------------- _end bones

        /// <summary>The last bones of a component when they only mark where the chain ends, all with (nearly) the same length. Null otherwise.</summary>
        Transform[] Tips(VRCPhysBone p, HashSet<Transform> weighted, Dictionary<Transform, int> owners, out Vector3 rest)
        {
            rest = Vector3.zero;
            if (p.endpointPosition != Vector3.zero || p.maxStretch != 0 || p.maxSquish != 0) return null;
            var list = p.bones;
            if (list.Count < 2) return null;
            var leaves = Enumerable.Range(0, list.Count).Where(i => list[i].childCount == 0).Select(i => list[i]).ToArray();
            if (leaves.Any(l => !l.transform || l.parentIndex < 0 || list[l.parentIndex].childCount != 1)) return null;
            var length = rest = leaves.Aggregate(Vector3.zero, (sum, l) => sum + l.transform.localPosition) / leaves.Length;
            var near = _o.Options.MergePhysBones && _o.Options.MergeGrabbable ? .05f : 1e-3f;
            if (length.magnitude < 1e-6f || leaves.Any(l => (l.transform.localPosition - length).magnitude > Mathf.Max(1e-6f, length.magnitude * near))) return null;
            var tips = leaves.Select(l => l.transform).ToArray();
            return tips.All(t => IsSpare(t, weighted, owners)) ? tips : null;
        }

        bool IsSpare(Transform t, HashSet<Transform> weighted, Dictionary<Transform, int> owners, int children = 0) =>
            t.childCount == children && (!owners.TryGetValue(t, out var n) || n <= 1) && !weighted.Contains(t) && t.GetComponents<Component>().Length == 1
            && !Usage.IsHumanoid(t) && !Usage.IsAnimated(t) && !Usage.HasCounterpart(t, true) && !_o.IsExcluded(t) && !_o.MayBeSearched(t)
            && !Usage.ReferencesTo(t).Any(c => !(c is VRCPhysBoneBase q && q.ignoreTransforms.Contains(t)));

        static Dictionary<Transform, int> Owners(IEnumerable<VRCPhysBone> all)
        {
            var d = new Dictionary<Transform, int>();
            foreach (var p in all) { p.InitTransforms(true); foreach (var b in p.bones) if (b.transform) d[b.transform] = (d.TryGetValue(b.transform, out var n) ? n : 0) + 1; }
            return d;
        }

        /// <summary>
        /// Some armatures end with two empty bones. The last one only turns the bone before it, and that one carries nothing, so it can go.
        /// The bones that do carry something keep their settings, which is checked before anything is removed.
        /// </summary>
        public bool TrimDoubleEnds()
        {
            var weighted = PokoUsage.WeightedBones(_o.Root);
            var all = All();
            var owners = Owners(all);
            var removed = 0;
            foreach (var p in all)
            {
                if (!string.IsNullOrEmpty(p.parameter)) continue;
                for (var round = 0; round < 8; round++)
                {
                    p.InitTransforms(true);
                    var list = p.bones;
                    var tips = new HashSet<Transform>(); var before = new HashSet<Transform>();
                    foreach (var b in list)
                    {
                        if (b.childCount != 0 || !b.transform || b.parentIndex <= 0) continue;
                        var q = list[b.parentIndex];
                        if (q.childCount != 1 || q.transform.childCount != 1 || !IsSpare(b.transform, weighted, owners) || !IsSpare(q.transform, weighted, owners, 1)) continue;
                        tips.Add(b.transform); before.Add(q.transform);
                    }
                    if (tips.Count == 0) break;
                    var old = Snapshot(p);
                    foreach (var t in before) old.Remove(t);
                    var ignore = p.ignoreTransforms;
                    p.ignoreTransforms = ignore.Concat(tips).ToList();
                    var now = Snapshot(p);
                    foreach (var t in before) now.Remove(t);
                    p.ignoreTransforms = ignore;
                    if (!Same(old, now)) { p.InitTransforms(true); break; }
                    PokoCleaner.Detach(_o.Root, tips);
                    foreach (var t in tips) { Object.DestroyImmediate(t.gameObject); removed++; }
                }
                p.InitTransforms(true);
            }
            if (removed > 0) _o.Report.Done(PokoZone.Bone, "log.trim", removed);
            return removed > 0;
        }

        public bool ReplaceEndBones()
        {
            var weighted = PokoUsage.WeightedBones(_o.Root);
            var all = All();
            var owners = Owners(all);
            int bones = 0, changed = 0;
            foreach (var p in all)
            {
                var tips = Tips(p, weighted, owners, out var rest);
                if (tips == null) continue;
                var before = Snapshot(p);
                var ignore = p.ignoreTransforms;
                p.ignoreTransforms = ignore.Concat(tips).ToList();
                p.endpointPosition = rest;
                var ok = Same(before, Snapshot(p));
                p.ignoreTransforms = ignore;
                if (!ok) { p.endpointPosition = Vector3.zero; p.InitTransforms(true); continue; }
                PokoCleaner.Detach(_o.Root, new HashSet<Transform>(tips));
                foreach (var t in tips) { Object.DestroyImmediate(t.gameObject); bones++; }
                p.InitTransforms(true);
                changed++;
            }
            if (changed > 0) _o.Report.Done(PokoZone.Bone, "log.end", bones, changed);
            return changed > 0;
        }

        // ---------------------------------------------------------------- merging

        static readonly HashSet<string> NotASetting = new HashSet<string>
        {
            "m_ObjectHideFlags", "m_CorrespondingSourceObject", "m_PrefabInstance", "m_PrefabAsset", "m_GameObject", "m_Script", "m_Name", "m_EditorClassIdentifier",
            "rootTransform", "ignoreTransforms", "multiChildType", "showGizmos", "boneOpacity", "limitOpacity", "endpointPosition"
        };

        /// <summary>Settings that do nothing without gravity or without a limit. What is left in them must not keep chains apart.</summary>
        static readonly HashSet<string> OfGravity = new HashSet<string> { "gravityFalloff", "gravityFalloffCurve" };
        static readonly HashSet<string> OfLimit = new HashSet<string> { "maxAngleX", "maxAngleXCurve", "maxAngleZ", "maxAngleZCurve", "limitRotation", "limitRotationXCurve", "limitRotationYCurve", "limitRotationZCurve" };

        static string Settings(VRCPhysBone p)
        {
            var sb = new StringBuilder();
            using (var so = new SerializedObject(p))
            {
                var it = so.GetIterator();
                var enter = true;
                while (it.Next(enter))
                {
                    enter = false;
                    if (NotASetting.Contains(it.name) || it.name.StartsWith("foldout_")) continue;
                    if (p.gravity == 0 && OfGravity.Contains(it.name) || p.limitType == VRCPhysBoneBase.LimitType.None && OfLimit.Contains(it.name)) continue;
                    // an empty entry pushes nothing. The order of the others may matter, so it counts
                    if (it.name == "colliders") { sb.Append("colliders=").Append(string.Join(",", p.colliders.Where(c => c).Select(c => c.GetInstanceID()))).Append('|'); continue; }
                    enter = it.propertyType == SerializedPropertyType.Generic;
                    sb.Append(it.propertyPath).Append('=');
                    switch (it.propertyType)
                    {
                        case SerializedPropertyType.Float: sb.Append(it.floatValue.ToString("R")); break;
                        case SerializedPropertyType.Boolean: sb.Append(it.boolValue); break;
                        case SerializedPropertyType.String: sb.Append(it.stringValue); break;
                        case SerializedPropertyType.ObjectReference: sb.Append(it.objectReferenceInstanceIDValue); break;
                        case SerializedPropertyType.Vector3: sb.Append(it.vector3Value.ToString("F7")); break;
                        case SerializedPropertyType.AnimationCurve:
                            foreach (var k in it.animationCurveValue.keys) sb.Append(k.time).Append(':').Append(k.value).Append(':').Append(k.inTangent).Append(':').Append(k.outTangent).Append(':').Append((int)k.weightedMode).Append(';');
                            break;
                        case SerializedPropertyType.Integer: case SerializedPropertyType.Enum: case SerializedPropertyType.LayerMask: case SerializedPropertyType.ArraySize: sb.Append(it.intValue); break;
                    }
                    sb.Append('|');
                }
            }
            return sb.ToString();
        }

        sealed class Chain { public VRCPhysBone P; public Transform Root; public Vector3 End; public bool Tip; public int Bones, Index, Side; }

        /// <summary>How many groups can still be joined. Each one moves a bone more, the new one that holds its chains.</summary>
        int _room = int.MaxValue;

        int Room(VRCPhysBone[] all, HashSet<Transform> weighted, Dictionary<Transform, int> owners)
        {
            if (!PokoPixels.Mobile && !PokoQuest.Is(_o.Root)) return int.MaxValue;
            var moved = 0;
            foreach (var p in _o.Root.GetComponentsInChildren<VRCPhysBoneBase>(true)) if (!PokoStats.EditorOnly(p.transform, _o.Root.transform)) { p.InitTransforms(true); moved += p.bones.Count; }
            // these are replaced right after merging
            if (_o.Options.RemoveEndBones) foreach (var p in all) moved -= Tips(p, weighted, owners, out _)?.Length ?? 0;
            // an avatar that is over the limit anyway has nothing to lose
            return moved > MostMoved ? int.MaxValue : MostMoved - moved;
        }

        /// <summary>Parts that are placed or turned by another object, but never switch it.</summary>
        static bool OnlyFollows(Component c)
        {
            if (c is ContactBase || c is IConstraint) return true;
            for (var type = c.GetType(); type != null; type = type.BaseType) if (type.Name == "VRCConstraintBase" || type.Name == "VRCHeadChop") return true;
            return false;
        }

        public bool Merge()
        {
            var weighted = PokoUsage.WeightedBones(_o.Root);
            var all = All();
            var owners = Owners(all);
            _room = Room(all, weighted, owners);
            var groups = new Dictionary<string, List<Chain>>();
            var sides = Sides();
            foreach (var p in all)
            {
                var root = p.GetRootTransform();
                var family = root.GetComponentsInChildren<Transform>(true);
                var onRoot = p.transform == root;
                var no = !root.parent || root == _o.Root.transform || !root.IsChildOf(_o.Root.transform) ? "its root is not a bone of the avatar"
                    : !p.enabled || !p.gameObject.activeSelf ? "it is switched off"
                    : !string.IsNullOrEmpty(p.parameter) ? "it sends the parameter " + p.parameter
                    : !IsFree(p) ? "it is animated or used by another component"
                    // one of several that share a component can not be switched alone. Only the object of the PhysBone counts, switching its first bone never stopped it
                    : Usage.ReferencesTo(p.transform).Any(c => !(c is Renderer || c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase || OnlyFollows(c))) ? "another component may switch its object"
                    : p.ignoreTransforms.Any(t => t && (t == root || !t.IsChildOf(root))) ? "it ignores bones of something else"
                    : Usage.IsHumanoid(root) || Usage.HasCounterpart(root, false) ? "its first bone belongs to the body"
                    : family.Any(t => Usage.IsAnimated(t) || Usage.IsHumanoid(t) || _o.IsExcluded(t)) ? "its bones are animated, excluded or a part of the body"
                    : Usage.IsFoundByPath(root) ? "another component finds it by its path"
                    : !onRoot && p.transform.IsChildOf(root) ? "it sits on one of its own bones" : null;
                if (no != null) { _o.Report.Debug($"[physbone] {root.name}: stays alone, {no}"); continue; }
                var place = onRoot ? "root" : Usage.ActivityDomain(p.transform).GetInstanceID().ToString();
                var key = root.parent.GetInstanceID() + "|" + place + "|" + Settings(p);
                if (!groups.TryGetValue(key, out var l)) groups[key] = l = new List<Chain>();
                var tips = Tips(p, weighted, owners, out var rest);
                var x = _o.Root.transform.InverseTransformPoint(p.bones.Count > 1 && p.bones[1].transform ? p.bones[1].transform.position : root.position).x;
                l.Add(new Chain { P = p, Root = root, Tip = tips != null, End = tips != null ? rest : p.endpointPosition, Bones = p.bones.Count, Index = root.GetSiblingIndex(), Side = SideOf(root, sides, x, Reach(p, root)) });
            }
            int before = 0, after = 0, grabbable = 0;
            foreach (var g in groups.Values)
            {
                if (g.Count < 2) { _o.Report.Debug($"[physbone] {g[0].Root.name}: no neighbour with the same settings under {g[0].Root.parent.name}"); continue; }
                _o.Report.Debug($"[physbone] same settings under {g[0].Root.parent.name}: " + string.Join(", ", g.Select(c => $"{c.Root.name} ({c.Bones} bones, side {c.Side}, end {(c.End.magnitude * 1000).ToString("0.0")}{(c.Tip ? " _end" : "")})")));
                var grab = g[0].P.allowGrabbing != VRCPhysBoneBase.AdvancedBool.False;
                if (grab && !_o.Options.MergeGrabbable) { grabbable += g.Count; continue; }
                // chains with an endpoint of the same length share it
                var rest = new List<Chain>();
                foreach (var same in ByEnd(g))
                {
                    if (same.Count < 2) { rest.AddRange(same); continue; }
                    foreach (var set in Sets(same, grab)) if (!Join(set, ref before, ref after)) rest.AddRange(set.Where(c => c.P));
                }
                // a chain that could lose its _end bones is better off alone: the bones would cost more than the component
                foreach (var set in Sets(rest.Where(c => c.P && !c.Tip && c.P.endpointPosition == Vector3.zero).OrderBy(c => c.Index).ToList(), grab)) Join(set, ref before, ref after);
            }
            if (before > 0) _o.Report.Done(PokoZone.PhysBone, "log.pbMerged", before, after);
            if (grabbable > 0) _o.Report.Note(PokoZone.PhysBone, "log.pbGrab", grabbable);
            return before > 0;
        }

        /// <summary>Arms and legs belong to one side of the body, wherever they are in the current pose.</summary>
        Dictionary<Transform, int> Sides()
        {
            var d = new Dictionary<Transform, int>();
            var a = _o.Root.GetComponent<Animator>();
            if (!a || !a.avatar || !a.avatar.isHuman) return d;
            var named = _o.Root.GetComponentsInChildren<Transform>(true).ToLookup(t => t.name);
            foreach (var b in a.avatar.humanDescription.human)
                if (b.humanName.StartsWith("Left", StringComparison.Ordinal) || b.humanName.StartsWith("Right", StringComparison.Ordinal))
                    foreach (var t in named[b.boneName]) d[t] = b.humanName[0] == 'L' ? -1 : 1;
            return d;
        }

        /// <summary>Distance from the first bone to the farthest one.</summary>
        static float Reach(VRCPhysBone p, Transform root) => p.bones.Max(b => b.transform ? (b.transform.position - root.position).magnitude + (b.childCount == 0 ? b.transform.TransformVector(p.endpointPosition).magnitude : 0) : 0);

        static int SideOf(Transform root, Dictionary<Transform, int> sides, float x, float reach)
        {
            for (var t = root.parent; t; t = t.parent) if (sides.TryGetValue(t, out var side)) return side;
            // nobody holds the left and the right end of a small bow at the same time
            return reach < .1f ? 0 : x > .005f ? 1 : x < -.005f ? -1 : 0;
        }

        /// <summary>Groups chains that can share one endpoint. Grabbable ribbons may differ by a few percent from the average, which moves the cloth by less than a millimeter.</summary>
        List<List<Chain>> ByEnd(List<Chain> all)
        {
            var list = new List<List<Chain>>();
            foreach (var c in all.OrderBy(c => c.Tip).ThenBy(c => c.End.magnitude).ThenBy(c => c.Index))
            {
                var near = c.Tip && _o.Options.MergeGrabbable ? .08f : 1e-3f;
                var set = list.LastOrDefault();
                if (set == null || set[0].Tip != c.Tip || (set[0].End - c.End).magnitude > Mathf.Max(1e-6f, set[0].End.magnitude * near)) list.Add(set = new List<Chain>());
                set.Add(c);
            }
            return list.Select(s => s.OrderBy(c => c.Index).ToList()).ToList();
        }

        /// <summary>Grabbable chains are joined with their neighbours on the same side of the body, so the left and the right hand can still hold one each.</summary>
        static IEnumerable<List<Chain>> Sets(List<Chain> all, bool grab)
        {
            foreach (var side in grab ? all.GroupBy(c => c.Side).Select(g => g.ToList()) : new[] { all })
            {
                var most = grab ? MaxGrabbable : int.MaxValue;
                // four, four, one would leave a single chain: spread them evenly instead
                var parts = Mathf.Max(1, Mathf.CeilToInt((float)side.Count / most));
                var per = Mathf.CeilToInt((float)side.Count / parts);
                var set = new List<Chain>(); var bones = 0;
                foreach (var c in side)
                {
                    if (set.Count > 0 && (set.Count >= per || bones + c.Bones > MaxBonesPerGroup)) { yield return set; set = new List<Chain>(); bones = 0; }
                    set.Add(c); bones += c.Bones;
                }
                if (set.Count > 0) yield return set;
            }
        }

        bool Join(List<Chain> set, ref int before, ref int after)
        {
            if (set.Count < 2) return false;
            if (_room <= 0) { _o.Report.Debug($"[physbone] {string.Join(", ", set.Select(c => c.Root.name))}: joining would move more than {MostMoved} bones, the most for Quest"); return false; }
            var roots = set.Select(c => c.Root).ToArray();
            if (roots.Distinct().Count() != roots.Length) return false;
            foreach (var c in set) c.P.InitTransforms(true);
            // the merged component must not swing at a fork, so chains that do can not take part
            if (set.Any(c => c.P.bones.Any(b => b.childCount > 1) && c.P.multiChildType != VRCPhysBoneBase.MultiChildType.Ignore)) return false;
            var parent = roots[0].parent;
            var old = new Dictionary<Transform, float[]>();
            foreach (var c in set) foreach (var kv in Snapshot(c.P)) old[kv.Key] = kv.Value;
            // a PhysBone further up may move these chains as well, and it must not notice the new object
            var above = _o.Root.GetComponentsInChildren<VRCPhysBoneBase>(true).Where(p => set.All(c => c.P != p) && parent.IsChildOf(p.GetRootTransform())).ToArray();
            var rest = above.Select(Snapshot).ToArray();
            var index = roots.Select(r => r.GetSiblingIndex()).ToArray();

            var holder = new GameObject(UniqueName(parent, roots[0].name + "_Group")) { layer = parent.gameObject.layer };
            holder.transform.SetParent(parent, false);
            holder.transform.SetSiblingIndex(index.Min());
            foreach (var r in roots) r.SetParent(holder.transform, false);
            var first = set[0].P;
            var target = first.transform == roots[0] ? holder : first.gameObject;
            var merged = target.AddComponent<VRCPhysBone>();
            EditorUtility.CopySerialized(first, merged);
            merged.rootTransform = holder.transform;
            merged.multiChildType = VRCPhysBoneBase.MultiChildType.Ignore;
            merged.ignoreTransforms = set.SelectMany(c => c.P.ignoreTransforms).Where(t => t).ToList();
            // the old components are still there, and this setting would skip every bone that has one
            var skips = SkipOthers(merged, false);

            if (Enumerable.Range(0, above.Length).All(i => Same(rest[i], Snapshot(above[i]))) && (Same(old, Snapshot(merged)) || Refit(first, merged) && Same(old, Snapshot(merged))))
            {
                foreach (var c in set) Object.DestroyImmediate(c.P);
                if (skips) SkipOthers(merged, true);
                merged.InitTransforms(true);
                before += set.Count; after++; _room--;
                return true;
            }
            _o.Report.Debug($"[physbone] {string.Join(", ", roots.Select(r => r.name))}: joining would change how they swing");
            // a curve would shift because the chains got one bone longer: put everything back
            Object.DestroyImmediate(merged);
            foreach (var r in roots) r.SetParent(parent, false);
            Object.DestroyImmediate(holder);
            foreach (var i in Enumerable.Range(0, roots.Length).OrderBy(i => index[i])) roots[i].SetSiblingIndex(index[i]);
            foreach (var c in set) c.P.InitTransforms(true);
            foreach (var p in above) p.InitTransforms(true);
            return false;
        }

        /// <summary>"Ignore other PhysBones" exists in newer SDK versions only.</summary>
        static bool SkipOthers(VRCPhysBone p, bool on)
        {
            using (var so = new SerializedObject(p))
            {
                var s = so.FindProperty("ignoreOtherPhysBones");
                if (s == null) return false;
                var was = s.boolValue;
                s.boolValue = on;
                so.ApplyModifiedPropertiesWithoutUndo();
                return was;
            }
        }

        /// <summary>The joined chains are one bone longer, so their curves are read at other places. New curves give every bone the value it had.</summary>
        static bool Refit(VRCPhysBone from, VRCPhysBone to)
        {
            from.InitTransforms(true); to.InitTransforms(true);
            var count = from.bones.Max(b => b.boneChainIndex) + 1;
            var changed = false;
            using (var so = new SerializedObject(to))
            {
                var it = so.GetIterator();
                for (var enter = true; it.Next(enter);)
                {
                    enter = it.propertyType == SerializedPropertyType.Generic;
                    if (it.propertyType != SerializedPropertyType.AnimationCurve || it.animationCurveValue.length == 0) continue;
                    var old = it.animationCurveValue;
                    var radius = it.name.StartsWith("radius", StringComparison.Ordinal);
                    var keys = new SortedDictionary<float, float>();
                    for (var i = 0; i <= count; i++)
                    {
                        if (!radius && i == count) break;
                        var time = radius ? to.CalcTransformRatio(i + 1) : to.CalcBoneRatio(i + 1);
                        if (!keys.ContainsKey(time)) keys[time] = old.Evaluate(radius ? from.CalcTransformRatio(i) : from.CalcBoneRatio(i));
                    }
                    var curve = new AnimationCurve(keys.Select(k => new Keyframe(k.Key, k.Value)).ToArray());
                    for (var i = 0; i < curve.length; i++) { AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear); }
                    it.animationCurveValue = curve;
                    changed = true;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return changed;
        }

        static string UniqueName(Transform parent, string name)
        {
            var n = name;
            for (var i = 2; parent.Cast<Transform>().Any(c => c.name == n); i++) n = name + "_" + i;
            return n;
        }
    }
}
