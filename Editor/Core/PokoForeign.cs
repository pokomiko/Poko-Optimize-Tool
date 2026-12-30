using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Objects of other setup tools (Avatar Pose System, VirtualLens2 and the like). While building, such a tool looks for its own objects by
    /// names that are only written in its code, so nothing on the avatar tells that they are needed. An object that is switched off or empty
    /// may be exactly the one it asks for, and without it the upload fails.
    /// </summary>
    internal sealed class PokoForeign
    {
        /// <summary>Tools that find their objects by references or paths, which <see cref="PokoUsage"/> can read, and components that are no setup tool.</summary>
        static readonly string[] Known =
        {
            "UnityEngine.", "TMPro.", "VRC.", "VRCSDK2.", "VF.", "nadena.dev.", "Anatawa12.", "d4rkpl4y3r.", "PokoOptimizedTool.", "lilToon.", "jp.lilxyzw.", "io.github.azukimochi.",
            "dev.limitex.", "HoriCraft.", "KRT.", "net.narazaka.", "Net.Narazaka.", "Meshia."
        };
        static readonly HashSet<string> KnownNames = new HashSet<string> { "d4rkAvatarOptimizer", "DynamicBone", "DynamicBoneCollider" };

        /// <summary>What belongs to a tool. All of it stays exactly as it is.</summary>
        public readonly HashSet<Transform> Own = new HashSet<Transform>();
        /// <summary>What a tool points at, with everything below. It can be optimized, but no object may disappear.</summary>
        public readonly HashSet<Transform> Near = new HashSet<Transform>();
        /// <summary>The topmost objects of the tools, for the report.</summary>
        public readonly List<string> Names = new List<string>();

        public PokoForeign(GameObject root)
        {
            var body = new HashSet<Transform>();
            foreach (var a in root.GetComponentsInChildren<Animator>(true))
            {
                if (!a.avatar || !a.avatar.isHuman) continue;
                var names = new HashSet<string>(a.avatar.humanDescription.human.Select(h => h.boneName));
                // outfits and tools have bones with the same names, but further down
                foreach (var same in a.GetComponentsInChildren<Transform>(true).Where(t => names.Contains(t.name)).GroupBy(t => t.name))
                    for (var t = same.OrderBy(Depth).First(); t; t = t.parent) body.Add(t);
            }
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!c || IsKnown(c.GetType())) continue;
                Take(c.transform, true);
                foreach (var t in PokoUsage.PointsAt(c)) Take(t, false);
                if (c.GetType().FullName != "VirtualLens2.VirtualLensSettings") continue;
                // these are searched on the whole avatar, because a camera of your own can hold them too
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "VirtualLensOrigin" || t.name == "VirtualLensPreview") Near.Add(t);
            }

            void Take(Transform t, bool own)
            {
                if (t == root.transform || !t.IsChildOf(root.transform)) return;
                // a component on the body or on a whole outfit does not make the body or the outfit a part of the tool
                if (body.Contains(t)) { Near.Add(t); return; }
                var family = t.GetComponentsInChildren<Transform>(true);
                if (own && !family.Any(x => x.GetComponents<MonoBehaviour>().Any(m => PokoUsage.IsType(m, "ModularAvatarMergeArmature"))))
                {
                    if (Own.Add(t)) Names.Add(t.name);
                    Own.UnionWith(family);
                }
                else Near.UnionWith(family);
            }
        }

        static int Depth(Transform t) { var n = 0; for (; t; t = t.parent) n++; return n; }

        static bool IsKnown(Type t) => t.Namespace == null ? KnownNames.Contains(t.Name) : Known.Any((t.Namespace + ".").StartsWith);
    }
}
