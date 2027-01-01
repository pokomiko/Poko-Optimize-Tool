using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase.Validation.Performance;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>Something about the avatar that its owner should know. This tool does not change it.</summary>
    internal sealed class PokoHint
    {
        /// <summary>What a click selects.</summary>
        public Object Object;
        public string Name, Path;
        /// <summary>The end of the text keys, and what is filled into these texts.</summary>
        public string Kind; public object[] Info = new object[0];
        public string Text => PokoText.Format("hint." + Kind, Info);
        public string Tip => Path + "\n\n" + PokoText.Format("tip.hint." + Kind, Info);
    }

    /// <summary>Mistakes in the avatar itself that make menus or meshes behave in a strange way, with or without this tool.</summary>
    internal static class PokoHints
    {
        public static List<PokoHint> Find(GameObject avatar)
        {
            var hints = new List<PokoHint>();
            Twins(avatar, hints);
            Defaults(avatar, hints);
            Bones(avatar, hints);
            return hints;
        }

        /// <summary>Objects that have the same path as another one, while an animation wants to change them. Unity only finds the first.</summary>
        static void Twins(GameObject avatar, List<PokoHint> hints)
        {
            var root = avatar.transform;
            var second = new List<(Transform t, string path)>();
            var seen = new HashSet<string>();
            var unreached = new HashSet<Transform>();
            foreach (var t in avatar.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                var path = AnimationUtility.CalculateTransformPath(t, root);
                if (!seen.Add(path)) second.Add((t, path));
            }
            if (second.Count == 0) return;
            var clips = new PokoClips(avatar);
            foreach (var (t, path) in second)
            {
                if (!clips.Paths.ContainsKey(path) || PokoStats.EditorOnly(t, root)) continue;
                // everything below it has the same problem
                if (t.GetComponentsInParent<Transform>(true).Any(unreached.Contains)) continue;
                unreached.Add(t);
                hints.Add(new PokoHint { Object = t.gameObject, Name = t.name, Path = path, Kind = "twin" });
            }
        }

        /// <summary>States with and without Write Defaults in one FX controller. Those with a Direct blend tree and additive layers need it, so they do not count.</summary>
        static void Defaults(GameObject avatar, List<PokoHint> hints)
        {
            var d = avatar.GetComponent<VRCAvatarDescriptor>();
            if (!d || !d.customizeAnimationLayers || d.baseAnimationLayers == null) return;
            foreach (var l in d.baseAnimationLayers)
            {
                if (l.type != VRCAvatarDescriptor.AnimLayerType.FX || l.isDefault || !(l.animatorController is AnimatorController c)) continue;
                List<string> on = new List<string>(), off = new List<string>();
                foreach (var layer in c.layers)
                {
                    if (layer.blendingMode == AnimatorLayerBlendingMode.Additive || layer.syncedLayerIndex >= 0 || !layer.stateMachine) continue;
                    foreach (var s in States(layer.stateMachine)) if (!IsDirect(s.motion)) (s.writeDefaultValues ? on : off).Add(layer.name + " / " + s.name);
                }
                if (on.Count == 0 || off.Count == 0) continue;
                const int most = 10;
                var few = on.Count <= off.Count ? on : off;
                var names = string.Join("\n", few.Take(most).Select(n => "• " + n)) + (few.Count > most ? "\n+" + (few.Count - most) : "");
                hints.Add(new PokoHint { Object = c, Name = c.name, Path = AssetDatabase.GetAssetPath(c), Kind = "defaults", Info = new object[] { on.Count, off.Count, few == on ? "On" : "Off", names } });
            }
        }

        /// <summary>Meshes that need bones which are gone. Empty places in the list that no vertex uses do no harm.</summary>
        static void Bones(GameObject avatar, List<PokoHint> hints)
        {
            foreach (var r in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = r.sharedMesh;
                if (!mesh || mesh.bindposes.Length == 0) continue;
                var bones = r.bones;
                if (bones.Length >= mesh.bindposes.Length && bones.All(b => b) || PokoStats.EditorOnly(r.transform, avatar.transform)) continue;
                var missing = new HashSet<int>();
                int points = 0, at = 0;
                var weights = mesh.GetAllBoneWeights();
                foreach (var count in mesh.GetBonesPerVertex())
                {
                    var hit = false;
                    for (var end = at + count; at < end; at++)
                    {
                        var w = weights[at];
                        if (w.weight <= 0 || w.boneIndex < bones.Length && bones[w.boneIndex]) continue;
                        missing.Add(w.boneIndex); hit = true;
                    }
                    if (hit) points++;
                }
                if (missing.Count > 0) hints.Add(new PokoHint { Object = r.gameObject, Name = r.name, Path = AnimationUtility.CalculateTransformPath(r.transform, avatar.transform), Kind = "bones", Info = new object[] { missing.Count, points } });
            }
        }

        static IEnumerable<AnimatorState> States(AnimatorStateMachine m) =>
            m.states.Where(s => s.state).Select(s => s.state).Concat(m.stateMachines.Where(x => x.stateMachine).SelectMany(x => States(x.stateMachine)));

        static bool IsDirect(Motion m) => m is BlendTree t && (t.blendType == BlendTreeType.Direct || t.children.Any(x => IsDirect(x.motion)));
    }

    /// <summary>Avatars for Quest and phones: how to recognize one, and what does not work there.</summary>
    internal static class PokoQuest
    {
        /// <summary>True for the shaders that VRChat allows there. The list comes from the installed SDK.</summary>
        public static bool Allows(Shader s) => s && Array.IndexOf(VRC.SDKBase.Validation.AvatarValidation.ShaderWhiteList, s.name) >= 0;

        static IEnumerable<Renderer> Live(GameObject avatar) => avatar.GetComponentsInChildren<Renderer>(true).Where(r => !PokoStats.EditorOnly(r.transform, avatar.transform));

        /// <summary>An avatar for Quest has the shaders for it. A few others can be left from the version for the PC.</summary>
        public static bool Is(GameObject avatar)
        {
            var materials = Live(avatar).Where(r => r is SkinnedMeshRenderer || r is MeshRenderer).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToArray();
            return materials.Count(m => Allows(m.shader)) * 2 > materials.Length;
        }

        /// <summary>Components that VRChat switches off there, see "Quest Content Limitations" in its documentation.</summary>
        static bool Works(Component c)
        {
            switch (c)
            {
                case Light _: case Camera _: case Cloth _: case AudioSource _: case Rigidbody _: case Joint _: case Collider _: case IConstraint _: return false;
                default:
                    var name = c.GetType().FullName;
                    return !(name.StartsWith("RootMotion.FinalIK.", StringComparison.Ordinal) || name == "DynamicBone" || name == "DynamicBoneCollider");
            }
        }

        /// <summary>Limits that count for all of a kind: with one more, none of them works any longer.</summary>
        static readonly AvatarPerformanceCategory[] Hard =
        {
            AvatarPerformanceCategory.PhysBoneComponentCount, AvatarPerformanceCategory.PhysBoneTransformCount, AvatarPerformanceCategory.PhysBoneColliderCount,
            AvatarPerformanceCategory.PhysBoneCollisionCheckCount, AvatarPerformanceCategory.ContactCount
        };

        /// <param name="ranks">Judged with the limits for Quest, or null.</param>
        public static List<PokoHint> Find(GameObject avatar, PokoRanks ranks)
        {
            var hints = new List<PokoHint>();
            string Way(Component c) { var p = AnimationUtility.CalculateTransformPath(c.transform, avatar.transform); return p.Length > 0 ? p : avatar.name; }
            foreach (var r in Live(avatar))
            {
                var wrong = r.sharedMaterials.Where(m => m && !Allows(m.shader)).Select(m => m.shader.name).Distinct().ToArray();
                if (wrong.Length > 0) hints.Add(new PokoHint { Object = r.gameObject, Name = r.name, Path = Way(r), Kind = "shader", Info = new object[] { string.Join(", ", wrong) } });
            }
            if (ranks != null && ranks.Mobile)
                foreach (var e in Hard.Select(ranks.Of).Where(e => e != null && e.Rating == PerformanceRating.VeryPoor))
                    hints.Add(new PokoHint { Object = avatar, Name = e.Name, Path = avatar.name, Kind = e.Category == AvatarPerformanceCategory.ContactCount ? "contacts" : "physbones", Info = new object[] { e.Value, e.Most } });
            foreach (var g in avatar.GetComponentsInChildren<Component>(true).Where(c => c && !Works(c) && !PokoStats.EditorOnly(c.transform, avatar.transform)).GroupBy(c => c.gameObject))
                hints.Add(new PokoHint { Object = g.Key, Name = g.Key.name, Path = Way(g.First()), Kind = "component", Info = new object[] { string.Join(", ", g.Select(c => c.GetType().Name).Distinct()) } });
            return hints;
        }
    }
}
