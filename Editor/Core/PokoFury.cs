using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Knows what stops an upload with VRCFury, so that it can be told before a clone is made, which would have the same problem:
    /// Full Controllers with a menu, parameters or controller that is empty or gone ("You're missing some files needed for this VRCFury asset"),
    /// and the Blendshape Optimizer of newer versions.
    /// VRCFury is only read by the names of its fields: it does not have to be installed, and when the names change nothing is found.
    /// </summary>
    internal static class PokoFury
    {
        /// <summary>One problem of one object.</summary>
        internal sealed class Issue
        {
            public GameObject Object;
            /// <summary>The way from the avatar to the object.</summary>
            public string Name, Path;
            /// <summary>The end of the text keys, and what is filled into these texts.</summary>
            public string Kind, Info;
            /// <summary>VRCFury always stops because of this one. The others depend on what else is on the avatar.</summary>
            public bool Certain;
            public string Text => PokoText.Format("issue." + Kind, Info);
            public string Tip => Path + "\n\n" + PokoText.Format("tip.issue." + Kind, Info);
        }

        /// <summary>In the order in which VRCFury looks at them.</summary>
        static readonly (string list, string field, string label)[] Slots =
        {
            ("prms", "parameters", "Parameters"), ("controllers", "controller", "Controller"), ("menus", "menu", "Menu")
        };

        public static List<Issue> Find(GameObject avatar)
        {
            var issues = new List<Issue>();
            foreach (var c in Components(avatar))
                using (var so = new SerializedObject(c))
                {
                    var content = so.FindProperty("content");
                    if (Is(content, "FullController"))
                    {
                        // very old components may have gaps, VRCFury leaves these out
                        if (content.FindPropertyRelative("allowMissingAssets") is SerializedProperty allowed && allowed.boolValue) continue;
                        var fields = Slots.SelectMany(s => Empty(content.FindPropertyRelative(s.list), s.field, s.label)).ToArray();
                        if (fields.Length > 0) Add(c, "gap", string.Join(", ", fields), true);
                    }
                    // newer versions also remove shapes that hardly move anything, like the mouth of silence (vrc.v_sil),
                    // and face tracking tools that ask for them stop the upload
                    else if (Is(content, "BlendshapeOptimizer") && IsAfterSafe(Version)) Add(c, "shapes", Version, false);
                }
            return issues;

            void Add(Component c, string kind, string info, bool certain)
            {
                var path = AnimationUtility.CalculateTransformPath(c.transform, avatar.transform);
                issues.Add(new Issue { Object = c.gameObject, Name = c.name, Path = path.Length > 0 ? path : avatar.name, Kind = kind, Info = info, Certain = certain });
            }
        }

        /// <summary>The last version that was tested in full. 1.1504 still keeps every shape that is in use, 1.1543 and 1.1565 also remove those that are nearly empty.</summary>
        const int LastSafe = 1499;
        static string _version;

        /// <summary>The installed version, or nothing. A new one always comes with a reload of the scripts.</summary>
        public static string Version => _version ?? (_version = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.vrcfury.vrcfury")?.version ?? "");

        /// <summary>True for versions after 1.1499, whatever their last number is.</summary>
        internal static bool IsAfterSafe(string version)
        {
            var parts = (version ?? "").Split('.');
            return parts.Length > 1 && int.TryParse(parts[0], out var major) && int.TryParse(parts[1].Split('-')[0], out var minor) && (major > 1 || major == 1 && minor > LastSafe);
        }

        static IEnumerable<MonoBehaviour> Components(GameObject avatar) => !avatar ? Enumerable.Empty<MonoBehaviour>() :
            avatar.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c && c.GetType().FullName == "VF.Model.VRCFury" && !PokoStats.EditorOnly(c.transform, avatar.transform));

        /// <summary>
        /// The mesh that an SPS plug (VRCFuryHapticPlug) finds by itself, in the same way as VRCFury: the one on its object, or the one with the most
        /// vertices on the bones below. When the others together have more of them, joining these could change the choice, so they are in the list as well.
        /// Meshes that are named in the plug are not.
        /// </summary>
        public static IReadOnlyList<Renderer> MeshesOf(Component plug, Transform root)
        {
            bool old;
            using (var so = new SerializedObject(plug))
            {
                if (!(so.FindProperty("autoRenderer") is SerializedProperty auto) || !auto.boolValue) return new Renderer[0];
                old = so.FindProperty("useLegacyRendererFinder") is SerializedProperty way && way.boolValue;
            }
            SkinnedMeshRenderer[] skins = null;
            for (var t = plug.transform; t; t = t == root ? null : t.parent)
            {
                var own = t.GetComponents<Renderer>();
                if (own.Length > 0) return own;
                if (old)
                {
                    var near = t == plug.transform ? t.GetComponentsInChildren<Renderer>(true) : t.Cast<Transform>().SelectMany(x => x.GetComponents<Renderer>()).ToArray();
                    if (near.Length > 0) return near;
                    continue;
                }
                skins = skins ?? root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh && !PokoStats.EditorOnly(r.transform, root)).ToArray();
                var below = new HashSet<Transform>(t.GetComponentsInChildren<Transform>(true));
                var found = skins.Where(r => !below.Contains(r.transform)).Select(r => (mesh: r, count: VerticesOn(r, below))).Where(x => x.count > 0).OrderByDescending(x => x.count).ToArray();
                if (found.Length > 0) return found.Take(found.Skip(1).Sum(x => x.count) > found[0].count ? found.Length : 1).Select(x => x.mesh).ToArray();
            }
            return new Renderer[0];
        }

        static int VerticesOn(SkinnedMeshRenderer r, HashSet<Transform> bones)
        {
            var all = r.bones.Select(b => b && bones.Contains(b)).ToArray();
            if (!all.Any(x => x)) return 0;
            var weights = r.sharedMesh.GetAllBoneWeights();
            int count = 0, at = 0;
            foreach (var per in r.sharedMesh.GetBonesPerVertex())
            {
                for (var i = at; i < at + per; i++) if (weights[i].weight > 0 && weights[i].boneIndex < all.Length && all[weights[i].boneIndex]) { count++; break; }
                at += per;
            }
            return count;
        }

        /// <summary>How Full Controllers change the paths in their clips while building. A way gives null for a curve that VRCFury removes.</summary>
        public static ILookup<AnimationClip, Func<string, string>> Rewrites(GameObject avatar)
        {
            var found = new List<(AnimationClip clip, Func<string, string> way)>();
            foreach (var c in Components(avatar))
                using (var so = new SerializedObject(c))
                {
                    var content = so.FindProperty("content");
                    if (!Is(content, "FullController") || !(content.FindPropertyRelative("rewriteBindings") is SerializedProperty list) || !(content.FindPropertyRelative("controllers") is SerializedProperty files)) continue;
                    var rules = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i)).Select(r => (r.FindPropertyRelative("from")?.stringValue ?? "", r.FindPropertyRelative("to")?.stringValue ?? "", r.FindPropertyRelative("delete")?.boolValue ?? false)).ToArray();
                    if (rules.Length == 0) continue;
                    for (var i = 0; i < files.arraySize; i++)
                        if (files.GetArrayElementAtIndex(i).FindPropertyRelative("controller")?.FindPropertyRelative("objRef")?.objectReferenceValue is RuntimeAnimatorController file && file)
                            found.AddRange(file.animationClips.Where(x => x).Distinct().Select(x => (x, (Func<string, string>)(path => Rewrite(path, rules)))));
                }
            return found.ToLookup(f => f.clip, f => f.way);
        }

        /// <summary>The same as in VRCFury: every rule gets what the one before has made. A slash at the start means the avatar, and here every path starts there.</summary>
        internal static string Rewrite(string path, IEnumerable<(string from, string to, bool delete)> rules)
        {
            string End(string s) => s.Length > 1 ? s.Substring(0, 1) + s.Substring(1).TrimEnd('/') : s;
            foreach (var rule in rules)
            {
                string from = End(rule.from), to = End(rule.to), rest;
                if (from == "") rest = path;
                else if (path.StartsWith(from + "/", StringComparison.Ordinal)) rest = path.Substring(from.Length + 1);
                else if (path == from) rest = "";
                else continue;
                if (rule.delete) return null;
                path = to == "" || rest.StartsWith("/", StringComparison.Ordinal) ? rest : rest == "" ? to : to == "/" ? "/" + rest : to + "/" + rest;
            }
            return path.Trim('/');
        }

        static bool Is(SerializedProperty content, string feature) =>
            content != null && content.propertyType == SerializedPropertyType.ManagedReference && content.managedReferenceFullTypename.EndsWith("." + feature);

        /// <summary>One line for every object, for messages.</summary>
        public static string List(IReadOnlyCollection<Issue> issues, int most = 8) =>
            string.Join("\n", issues.Take(most).Select(i => "• " + i.Path + ": " + i.Text)) + (issues.Count > most ? "\n+" + (issues.Count - most) : "");

        static IEnumerable<string> Empty(SerializedProperty list, string field, string label)
        {
            if (list == null || !list.isArray) yield break;
            for (var i = 0; i < list.arraySize; i++)
            {
                var file = list.GetArrayElementAtIndex(i).FindPropertyRelative(field);
                var target = file?.FindPropertyRelative("objRef"); var id = file?.FindPropertyRelative("id");
                if (target == null || id == null || target.objectReferenceValue) continue;
                // "guid:number|path|name", so a file that is gone can still be named
                var parts = id.stringValue.Split('|');
                var path = AssetDatabase.GUIDToAssetPath(parts[0].Split(':')[0]);
                // VRCFury finds this one again by itself
                if (path.Length > 0 && AssetDatabase.LoadMainAssetAtPath(path)) continue;
                yield return parts.Length > 1 && parts[1].Length > 0 ? label + " (" + parts[1] + ")" : label;
            }
        }
    }
}
