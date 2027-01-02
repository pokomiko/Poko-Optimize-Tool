using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>What the animations of the avatar touch: object paths with their properties, and materials that are swapped in.</summary>
    internal sealed class PokoClips
    {
        public readonly Dictionary<string, HashSet<string>> Paths = new Dictionary<string, HashSet<string>>();
        public readonly HashSet<Material> Materials = new HashSet<Material>();
        /// <summary>What clips change on the object that has the animator itself, without the movements of the body.</summary>
        public readonly HashSet<string> Own = new HashSet<string>();
        /// <summary>The largest scale that the clips give an object, by its path.</summary>
        public readonly Dictionary<string, Vector3> Scales = new Dictionary<string, Vector3>();
        /// <summary>The clips that all of this was read from.</summary>
        public readonly AnimationClip[] Read;
        static readonly HashSet<string> None = new HashSet<string>();

        /// <param name="curves">Reads the curves of a clip, for a caller that has read them before.</param>
        public PokoClips(GameObject root, Func<AnimationClip, EditorCurveBinding[]> curves = null) : this(All(root), curves, PokoFury.Rewrites(root)) { }

        /// <param name="rewrites">How VRCFury will change the paths of a clip. What the clip says itself counts as well, because something else can play it too.</param>
        public PokoClips(IEnumerable<AnimationClip> clips, Func<AnimationClip, EditorCurveBinding[]> curves = null, ILookup<AnimationClip, Func<string, string>> rewrites = null)
        {
            curves = curves ?? AnimationUtility.GetCurveBindings;
            Read = clips.ToArray();
            foreach (var clip in Read)
            {
                var ways = rewrites?[clip].ToArray() ?? new Func<string, string>[0];
                IEnumerable<string> Ways(string path) => ways.Select(w => w(path)).Where(p => p != null).Prepend(path);
                foreach (var b in curves(clip))
                {
                    var alphas = b.propertyName.StartsWith("material.", StringComparison.Ordinal) && b.propertyName.EndsWith(".a", StringComparison.Ordinal) ? Alphas(clip, b) : null;
                    foreach (var path in Ways(b.path))
                    {
                        Add(path, b);
                        if (alphas != null) foreach (var a in alphas) Add(path, a);
                        if (b.propertyName.StartsWith("m_LocalScale.", StringComparison.Ordinal)) Scale(clip, b, path);
                    }
                }
                foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    foreach (var path in Ways(b.path)) Add(path, b);
                    foreach (var k in AnimationUtility.GetObjectReferenceCurve(clip, b)) if (k.value is Material m) Materials.Add(m);
                }
            }
        }

        /// <summary>Unity only lists stored files as dependencies, so controllers that a build still has in memory are asked for their clips.</summary>
        public static IEnumerable<AnimationClip> All(GameObject root)
        {
            var clips = new HashSet<AnimationClip>(EditorUtility.CollectDependencies(new Object[] { root }).OfType<AnimationClip>());
            void Take(RuntimeAnimatorController c) { if (c) clips.UnionWith(c.animationClips.Where(x => x)); }
            foreach (var a in root.GetComponentsInChildren<Animator>(true)) Take(a.runtimeAnimatorController);
            foreach (var d in root.GetComponentsInChildren<VRCAvatarDescriptor>(true))
                foreach (var layers in new[] { d.baseAnimationLayers, d.specialAnimationLayers })
                    if (layers != null) foreach (var l in layers) Take(l.animatorController);
            return clips;
        }

        /// <summary>
        /// The clips of a finished avatar. The controller in the Animator of the avatar itself is left out, because VRChat plays the ones in the
        /// descriptor instead. While uploading it still is the controller from before the build, with names that no longer mean anything.
        /// </summary>
        public static HashSet<AnimationClip> Finished(GameObject root)
        {
            var clips = new HashSet<AnimationClip>();
            var avatar = root.GetComponent<VRCAvatarDescriptor>();
            if (avatar)
                foreach (var layers in new[] { avatar.baseAnimationLayers, avatar.specialAnimationLayers })
                    if (layers != null) foreach (var l in layers) if (l.animatorController) clips.UnionWith(l.animatorController.animationClips.Where(x => x));
            Brought(root, clips, null);
            return clips;
        }

        /// <summary>Adds the clips that components below the avatar bring along. With <paramref name="controllers"/> the clips of those are left out, because they can get others.</summary>
        public static void Brought(GameObject root, HashSet<AnimationClip> clips, HashSet<RuntimeAnimatorController> controllers)
        {
            var seen = new HashSet<Object>();
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (!c || c is Transform || c is Renderer || c is VRCAvatarDescriptor || c is Animator && c.gameObject == root) continue;
                using (var so = new SerializedObject(c))
                {
                    var it = so.GetIterator();
                    for (var enter = true; it.Next(enter);)
                    {
                        enter = it.propertyType == SerializedPropertyType.Generic || it.propertyType == SerializedPropertyType.ManagedReference;
                        if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                        var o = it.objectReferenceValue;
                        // objects of the scene are looked at by themselves
                        if (!o || o is GameObject || o is Component || !(o is Motion || o is RuntimeAnimatorController || o is ScriptableObject) || !seen.Add(o)) continue;
                        if (o is RuntimeAnimatorController r) { if (controllers != null) controllers.Add(r); else clips.UnionWith(r.animationClips.Where(x => x)); }
                        else clips.UnionWith(EditorUtility.CollectDependencies(new[] { o }).OfType<AnimationClip>());
                    }
                }
            }
        }

        /// <summary>
        /// The smallest and the largest alpha that a clip gives a color, written behind the name of the setting ("material._Color.a=0.5"). A recorded color always has all four
        /// channels, so the name alone does not tell whether the alpha changes as well. Not a number when it can not be read.
        /// </summary>
        static EditorCurveBinding[] Alphas(AnimationClip clip, EditorCurveBinding b)
        {
            var keys = AnimationUtility.GetEditorCurve(clip, b)?.keys;
            return (keys == null || keys.Length == 0 ? new[] { float.NaN } : new[] { keys.Min(k => k.value), keys.Max(k => k.value) }).Distinct()
                .Select(v => { var a = b; a.propertyName += "=" + v.ToString("R", CultureInfo.InvariantCulture); return a; }).ToArray();
        }

        void Scale(AnimationClip clip, EditorCurveBinding b, string path)
        {
            var curve = AnimationUtility.GetEditorCurve(clip, b);
            if (curve == null || curve.length == 0) return;
            Scales.TryGetValue(path, out var most);
            var axis = b.propertyName[b.propertyName.Length - 1] - 'x';
            if (axis < 0 || axis > 2) return;
            most[axis] = Mathf.Max(most[axis], curve.keys.Max(k => Mathf.Abs(k.value)));
            Scales[path] = most;
        }

        /// <summary>The path can end like the one in a clip, see <see cref="Properties"/>.</summary>
        public Vector3 LargestScale(string path)
        {
            var most = Vector3.zero;
            for (var p = path; p.Length > 0;)
            {
                if (Scales.TryGetValue(p, out var s)) most = Vector3.Max(most, s);
                var i = p.IndexOf('/');
                if (i < 0) break;
                p = p.Substring(i + 1);
            }
            return most;
        }

        void Add(string path, EditorCurveBinding b)
        {
            if (string.IsNullOrEmpty(path)) { if (b.type != typeof(Animator)) Own.Add(b.propertyName); return; }
            if (!Paths.TryGetValue(path, out var set)) Paths[path] = set = new HashSet<string>();
            set.Add(b.propertyName);
        }

        /// <summary>
        /// Clips can be relative to the avatar or to an object below it (Modular Avatar, VRCFury), so every ending of the path counts as a match.
        /// </summary>
        public HashSet<string> Properties(string path)
        {
            HashSet<string> found = null;
            for (var p = path; p.Length > 0;)
            {
                if (Paths.TryGetValue(p, out var set)) { if (found == null) found = new HashSet<string>(set); else found.UnionWith(set); }
                var i = p.IndexOf('/');
                if (i < 0) break;
                p = p.Substring(i + 1);
            }
            return found ?? None;
        }
    }
}
