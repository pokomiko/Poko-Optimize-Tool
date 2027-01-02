using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Runs the chosen steps on a copy of the avatar (a clone in the scene, or the copy that is being uploaded).
    /// Nothing outside that copy is written to: meshes, materials, textures and animations that change are always new objects.
    ///
    /// The work has two stages. <see cref="Outfit"/> runs before Modular Avatar and friends, while every outfit still has its own objects.
    /// <see cref="Baked"/> runs at the end of an upload, when all menus and toggles have been merged into the final animator.
    /// </summary>
    internal sealed class PokoOptimizer
    {
        public readonly GameObject Root;
        public readonly PokoSettings Settings;
        public readonly PokoReport Report;
        public readonly PokoStore Store;
        public PokoOptions Options => Settings.Options;
        public PokoUsage Usage { get; private set; }
        public PokoClips Clips { get; private set; }
        public PokoLook Look { get; private set; }
        /// <summary>Measures textures. Null when textures are left alone or when the graphics card can not do it.</summary>
        public PokoDetail Detail { get; private set; }
        /// <summary>Textures whose size this tool has decided, also those that stay as they are.</summary>
        public IReadOnlyList<Texture2D> Judged { get; private set; } = new Texture2D[0];

        /// <summary>Knows the textures that were made for a blur. Null while no textures are changed.</summary>
        public PokoBlur Blur { get; private set; }
        /// <summary>Materials that have to wait in the first stage, because a setup component or an animation names them. The last stage gets them from there.</summary>
        public HashSet<Material> Waited = new HashSet<Material>();
        readonly HashSet<Transform> _excluded = new HashSet<Transform>();
        readonly PokoForeign _foreign;
        readonly Action<string, float> _progress;

        /// <param name="only">When given, just this object and what is below it is optimized. The rest is only read, to know what is in use.</param>
        public PokoOptimizer(GameObject root, PokoSettings settings, PokoReport report, PokoStore store, Action<string, float> progress = null, Transform only = null)
        {
            // its own lists, because textures are added here that the user has not chosen. The options stay the same object, see GiveUp
            Settings = settings.Copy(); Settings.Options = settings.Options;
            Root = root; Report = report; Store = store; _progress = progress;
            PokoShader.ForgetAll();
            if (only) _excluded.UnionWith(root.GetComponentsInChildren<Transform>(true).Where(t => !t.IsChildOf(only)));
            foreach (var g in settings.Excluded)
                if (g && g.transform.IsChildOf(root.transform)) _excluded.UnionWith(g.GetComponentsInChildren<Transform>(true));
            foreach (var g in Settings.ExcludedAlone) if (g && g.transform.IsChildOf(root.transform)) _excluded.Add(g.transform);
            _foreign = new PokoForeign(root);
            _excluded.UnionWith(_foreign.Own);
        }

        public bool IsExcluded(Transform t) => t && _excluded.Contains(t);
        /// <summary>True for an object of another setup tool. These count as excluded, too.</summary>
        public bool IsForeign(Transform t) => t && _foreign.Own.Contains(t);
        /// <summary>True when another setup tool could look for this object by its name, so it must not disappear.</summary>
        public bool MayBeSearched(Transform t) => t && (_foreign.Own.Contains(t) || _foreign.Near.Contains(t));
        /// <summary>True when this object or anything below it was excluded, so it can not be removed.</summary>
        public bool HoldsExcluded(Transform t) => _excluded.Count > 0 && t.GetComponentsInChildren<Transform>(true).Any(_excluded.Contains);

        public void Refresh()
        {
            Usage = new PokoUsage(Root, Clips);
            Settings.KeptTextures.AddRange(Usage.ChosenTextures.Except(Settings.KeptTextures));
        }

        readonly Dictionary<AnimationClip, EditorCurveBinding[]> _bindings = new Dictionary<AnimationClip, EditorCurveBinding[]>();
        /// <summary>The curves of a clip, read once in a run. Only for reading. Clips that change are new copies, which are finished before anyone asks for their curves.</summary>
        public EditorCurveBinding[] CurvesOf(AnimationClip clip)
        {
            if (!_bindings.TryGetValue(clip, out var all)) _bindings[clip] = all = AnimationUtility.GetCurveBindings(clip);
            return all;
        }

        string _step;
        string[] _by;

        /// <param name="by">The options this step belongs to. When it fails, these are switched off.</param>
        void Step(string key, float at, params string[] by)
        {
            _step = key; _by = by;
            Report.Step(key);
            _progress?.Invoke("step." + key, at);
            Failing?.Invoke(key);
        }

        /// <summary>For testing: called at the start of every step.</summary>
        internal static Action<string> Failing;

        /// <summary>Switches off what the current step belongs to, after it has failed. Null when nothing was on, because then it can not be left out.</summary>
        public PokoZone? GiveUp(out string step)
        {
            step = _step;
            var any = false;
            foreach (var name in _by ?? new string[0])
            {
                var field = typeof(PokoOptions).GetField(name);
                if (!(bool)field.GetValue(Options)) continue;
                field.SetValue(Options, false);
                any = true;
            }
            if (!any) return null;
            switch (step)
            {
                case "meshes": return PokoZone.Mesh;
                case "materials": case "slots": return PokoZone.Material;
                case "measure": case "textures": case "formats": return PokoZone.Texture;
                case "bones": return PokoZone.Bone;
                case "physbones": return PokoZone.PhysBone;
                case "animator": return PokoZone.Animator;
                default: return PokoZone.Avatar;
            }
        }

        /// <summary>Steps on the avatar as it stands in the scene.</summary>
        public void Outfit()
        {
            Step("scan", .02f);
            Clips = new PokoClips(Root, CurvesOf);
            Refresh();
            Waited = new HashSet<Material>(Usage.LockedMaterials);
            foreach (var g in Settings.Excluded) if (g && IsExcluded(g.transform)) Report.Keep(PokoZone.Avatar, g.name, "why.excluded");
            foreach (var n in _foreign.Names) Report.Keep(PokoZone.Avatar, n, "why.tool");
            using (Look = Settings.CheckLook ? new PokoLook() : null)
            {
                if (Options.RemoveUnusedObjects) { Step("objects", .05f, nameof(PokoOptions.RemoveUnusedObjects)); if (new PokoCleaner(this).RemoveUnusedObjects()) Refresh(); }
                var meshes = new PokoMeshes(this);
                if (Options.MergeMeshes || Options.RemoveBlendShapes) { Step("meshes", .1f, nameof(PokoOptions.MergeMeshes), nameof(PokoOptions.MergeStaticMeshes), nameof(PokoOptions.RemoveBlendShapes), nameof(PokoOptions.MergeSameShapes), nameof(PokoOptions.RemoveHiddenPolygons)); meshes.Merge(); Refresh(); }
                var materials = new PokoMaterials(this);
                if (Options.MergeMaterials) { Step("materials", .25f, nameof(PokoOptions.MergeMaterials)); materials.Unite(); }
                if (Options.MergeSlots) { Step("slots", .28f, nameof(PokoOptions.MergeSlots)); meshes.MergeSlots(); }
                Textures(meshes, materials);
            }
            Look = null;
            PhysBones();
            if (Options.RemoveBones) { Step("bones", .92f, nameof(PokoOptions.RemoveBones)); new PokoCleaner(this).RemoveUnusedBones(); }
            Report.Step(null);
        }

        void PhysBones()
        {
            if (!(Options.RemoveEndBones || Options.MergePhysBones || Options.RemoveUnusedPhysBones)) return;
            Step("physbones", .82f, nameof(PokoOptions.RemoveUnusedPhysBones), nameof(PokoOptions.RemoveEndBones), nameof(PokoOptions.MergePhysBones));
            var pb = new PokoPhysBones(this);
            if (Options.RemoveUnusedPhysBones) { Step("physbones", .83f, nameof(PokoOptions.RemoveUnusedPhysBones)); if (pb.RemoveUnused()) Refresh(); }
            if (Options.RemoveEndBones) { Step("physbones", .84f, nameof(PokoOptions.RemoveEndBones)); if (pb.TrimDoubleEnds()) Refresh(); }
            if (Options.MergePhysBones) { Step("physbones", .86f, nameof(PokoOptions.MergePhysBones)); if (pb.Merge()) Refresh(); }
            if (Options.RemoveEndBones) { Step("physbones", .9f, nameof(PokoOptions.RemoveEndBones)); if (pb.ReplaceEndBones()) Refresh(); }
        }

        /// <summary>Only what changes the number of PhysBones. Finds out in a moment how many of them an upload will leave.</summary>
        public void PhysBonesOnly()
        {
            Clips = new PokoClips(Root, CurvesOf);
            Refresh();
            if (Options.RemoveUnusedObjects && new PokoCleaner(this).RemoveUnusedObjects()) Refresh();
            PhysBones();
        }

        void Textures(PokoMeshes meshes, PokoMaterials materials)
        {
            var formats = Options.CompactFormats || Options.FitTextures || Options.ShrinkTextures;
            using (PokoPixels.FullSize())
            try
            {
                if (Options.PackTextures || formats)
                {
                    Step("measure", .29f, nameof(PokoOptions.PackTextures), nameof(PokoOptions.CompactFormats), nameof(PokoOptions.FitTextures), nameof(PokoOptions.ShrinkTextures));
                    try
                    {
                        Blur = new PokoBlur(this);
                        if (Blur.Run(materials)) Refresh();
                        Detail = new PokoDetail(this);
                    }
                    catch (NotSupportedException e) { Report.Note(PokoZone.Texture, "log.noGraphics"); Report.Debug("[texture] " + e.Message); }
                }
                if (Options.PackTextures && Detail != null) { Step("textures", .3f, nameof(PokoOptions.PackTextures)); new PokoSheets(this, materials, p => _progress?.Invoke("step.textures", .3f + p * .4f)).Run(); Refresh(); }
                if (Options.MergeSlots) { Step("slots", .71f, nameof(PokoOptions.MergeSlots)); meshes.MergeSlots(); }
                if (formats || Options.RemoveUnusedTextures) { Step("formats", .72f, nameof(PokoOptions.RemoveUnusedTextures), nameof(PokoOptions.CompactFormats), nameof(PokoOptions.FitTextures), nameof(PokoOptions.ShrinkTextures)); new PokoFormats(this, materials).Run(); }
                Blur?.Finish();
                if (Detail != null) Judged = Detail.Judged().ToArray();
            }
            finally { Detail?.Dispose(); Detail = null; Blur = null; }
        }

        /// <summary>Steps on the finished avatar during an upload, after Modular Avatar and VRCFury have done their work.</summary>
        public void Baked()
        {
            Step("scan", .02f);
            DropHiddenTwins();
            var others = PokoOthers.On(Root);
            Clips = new PokoClips(PokoClips.Finished(Root), CurvesOf);
            Refresh();
            // the setup components of Modular Avatar and VRCFury are gone, so now it is certain what nothing can switch on
            if (Options.RemoveUnusedObjects) { Step("objects", .1f, nameof(PokoOptions.RemoveUnusedObjects)); if (new PokoCleaner(this).RemoveUnusedObjects()) Refresh(); }
            PokoAnimator animator = null;
            var changed = false;
            if (Options.MergeToggleLayers || Options.RemoveUselessLayers || Options.StopHiddenPhysBones)
            {
                Step("animator", .2f, nameof(PokoOptions.MergeToggleLayers), nameof(PokoOptions.RemoveUselessLayers), nameof(PokoOptions.StopHiddenPhysBones));
                animator = new PokoAnimator(this);
            }
            if (others.OptimizesFx) Report.Note(PokoZone.Animator, others.FxText, others.Names);
            else if (Options.MergeToggleLayers || Options.RemoveUselessLayers) { Step("animator", .3f, nameof(PokoOptions.MergeToggleLayers), nameof(PokoOptions.RemoveUselessLayers)); changed |= animator.Change(animator.Layers); }
            if (changed) { Clips = new PokoClips(PokoClips.Finished(Root), CurvesOf); Refresh(); }
            if (Options.RemoveUnusedPhysBones) { Step("physbones", .63f, nameof(PokoOptions.RemoveUnusedPhysBones)); if (new PokoPhysBones(this).RemoveUnused()) Refresh(); }
            if (others.Names.Length == 0 && (Options.MergeMeshes || Options.RemoveBlendShapes || Options.MergeSameShapes || Options.RemoveBones))
            {
                Step("meshes", .65f, nameof(PokoOptions.MergeMeshes), nameof(PokoOptions.RemoveBlendShapes), nameof(PokoOptions.MergeSameShapes), nameof(PokoOptions.RemoveHiddenPolygons), nameof(PokoOptions.RemoveBones));
                using (Look = Settings.CheckLook && Options.MergeMeshes ? new PokoLook() : null) new PokoFinish(this, animator ?? new PokoAnimator(this)).Run();
                Look = null;
                // no Refresh: only meshes that nothing refers to are gone, and PokoUsage leaves those out by itself
                // skin that was shrunk away may have been the last thing that a PhysBone moved
                if (Options.RemoveUnusedPhysBones && Options.RemoveHiddenPolygons && Options.RemoveBlendShapes) { Step("physbones", .73f, nameof(PokoOptions.RemoveUnusedPhysBones)); if (new PokoPhysBones(this).RemoveUnused()) Refresh(); }
            }
            // also without joined meshes: some slots only became free or equal when the other tools were done
            if (Options.MergeSlots && others.Names.Length == 0) { Step("slots", .735f, nameof(PokoOptions.MergeSlots)); new PokoMeshes(this).MergeSlots(); }
            // after the meshes: one that is made of several has a single switch for all of its PhysBones
            if (Options.StopHiddenPhysBones && !others.StopsPhysBones) { Step("physbones", .74f, nameof(PokoOptions.StopHiddenPhysBones)); if (animator.Change(animator.StopHiddenPhysBones)) { Clips = new PokoClips(PokoClips.Finished(Root), CurvesOf); Refresh(); } }
            if (Options.RemoveUselessLayers && !others.OptimizesFx) { Step("animator", .75f, nameof(PokoOptions.RemoveUselessLayers)); if (animator.Change(animator.Leftovers)) { Clips = new PokoClips(PokoClips.Finished(Root), CurvesOf); Refresh(); } }
            if (Options.RemoveBones) { Step("bones", .8f, nameof(PokoOptions.RemoveBones)); new PokoCleaner(this).RemoveUnusedBones(); }
            Swaps(animator ?? new PokoAnimator(this));
            Report.Step(null);
        }

        /// <summary>
        /// VRChat removes EditorOnly objects right after this. Until then an animation finds such an object instead of the real one with the same path,
        /// so those go now. The others stay, because another tool may still read them.
        /// </summary>
        void DropHiddenTwins()
        {
            var all = Root.GetComponentsInChildren<Transform>(true).ToLookup(t => PokoStats.EditorOnly(t, Root.transform));
            if (!all[true].Any()) return;
            string Path(Transform t) => AnimationUtility.CalculateTransformPath(t, Root.transform);
            var real = new HashSet<string>(all[false].Select(Path));
            // one that was below another is gone together with it
            foreach (var t in all[true]) if (t && real.Contains(Path(t))) Object.DestroyImmediate(t.gameObject);
        }

        /// <summary>Textures of materials that a menu swaps. They had to wait until only the animator names these materials.</summary>
        void Swaps(PokoAnimator animator)
        {
            var formats = Options.CompactFormats || Options.FitTextures || Options.ShrinkTextures;
            if (!formats && !Options.RemoveUnusedTextures || !Root.GetComponent<VRCAvatarDescriptor>()) return;
            Step("formats", .85f, nameof(PokoOptions.RemoveUnusedTextures), nameof(PokoOptions.CompactFormats), nameof(PokoOptions.FitTextures), nameof(PokoOptions.ShrinkTextures));
            Clips = new PokoClips(PokoClips.Finished(Root), CurvesOf); Refresh();
            var swaps = new PokoSwaps(this, animator);
            if (swaps.Free.Count > 0 && !swaps.CanChange()) return;
            using (PokoPixels.FullSize())
            try
            {
                Blur = new PokoBlur(this);
                if (formats && swaps.Free.Count > 0)
                    try { Detail = new PokoDetail(this, swaps); }
                    catch (NotSupportedException e) { Report.Debug("[texture] " + e.Message); }
                new PokoFormats(this, new PokoMaterials(this), swaps).Run();
                if (Detail != null) Judged = Detail.Judged().ToArray();
            }
            finally { Detail?.Dispose(); Detail = null; Blur = null; }
        }

        public static bool IsAvatar(GameObject g) => g && g.GetComponent<VRCAvatarDescriptor>();
    }

    /// <summary>Other optimizers on the same avatar. Steps they do themselves are left to them.</summary>
    internal readonly struct PokoOthers
    {
        public readonly bool OptimizesFx, StopsPhysBones;
        public readonly string Names;
        /// <summary>What the report says about the FX layers, as a text key.</summary>
        public readonly string FxText;

        PokoOthers(bool fx, bool pb, string names, string text) { OptimizesFx = fx; StopsPhysBones = pb; Names = names; FxText = text; }

        /// <summary>One of them, for the panel. The kind is the end of the text keys.</summary>
        internal sealed class Found { public GameObject Object; public MonoBehaviour Component; public string Name, Kind; }

        public static List<Found> Find(GameObject root)
        {
            var found = new List<Found>();
            if (!root) return found;
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!c) continue;
                switch (c.GetType().Name)
                {
                    case "d4rkAvatarOptimizer" when IsActive(c.transform, root.transform) && IsOn(c, D4rkSwitch): found.Add(new Found { Object = c.gameObject, Component = c, Name = "d4rkAvatarOptimizer", Kind = "d4rk" }); break;
                    case "TraceAndOptimize": case "AAOTraceAndOptimize": found.Add(new Found { Object = c.gameObject, Component = c, Name = "AAO: Avatar Optimizer", Kind = "aao" }); break;
                    case "TextureCompressor": found.Add(new Found { Object = c.gameObject, Component = c, Name = "LAC: Avatar Compressor", Kind = "lac" }); break;
                }
            }
            return found;
        }

        const string D4rkSwitch = "settings.ApplyOnUpload";
        /// <summary>A switch in the settings of another tool. One that its version does not have counts as on.</summary>
        static bool IsOn(Component c, string setting)
        {
            using (var so = new SerializedObject(c)) return so.FindProperty(setting)?.boolValue ?? true;
        }

        /// <summary>d4rkAvatarOptimizer does nothing on an object that is switched off. The avatar itself can be hidden in the scene and is still uploaded.</summary>
        static bool IsActive(Transform t, Transform root)
        {
            for (; t && t != root; t = t.parent) if (!t.gameObject.activeSelf) return false;
            return true;
        }

        /// <summary>True when this tool does the work of the other one. Not with settings that leave out what the other one is there for.</summary>
        public static bool Replaces(PokoSettings s, string kind) =>
            s.ReplaceOthers && (kind == "lac" ? s.Options.FitTextures || s.Options.ShrinkTextures : s.Options.MergeMeshes && s.Options.MergeToggleLayers);

        /// <summary>
        /// Adds what the other optimizers were told to leave alone to the exclusions here, when this tool does their work. Changes nothing on the avatar,
        /// so a clone can ask for it as well: most of its steps are done long before the upload.
        /// </summary>
        public static void Respect(GameObject root, PokoSettings settings)
        {
            foreach (var f in Find(root).Where(f => Replaces(settings, f.Kind)))
                using (var so = new SerializedObject(f.Component)) Respect(root, settings, so, f.Kind);
        }

        static void Respect(GameObject root, PokoSettings settings, SerializedObject so, string kind)
        {
            var list = so.FindProperty(kind == "d4rk" ? "ExcludeTransforms" : "debugOptions.exclusions");
            var below = so.FindProperty("ExcludeTransformChildren");
            for (var i = 0; list != null && list.isArray && i < list.arraySize; i++)
            {
                var o = list.GetArrayElementAtIndex(i).objectReferenceValue;
                var g = o is Transform t && t ? t.gameObject : o as GameObject;
                if (!g) continue;
                // AAO only means the object itself, and d4rkAvatarOptimizer asks about the children
                var all = g.transform.childCount == 0 || kind == "d4rk" && (below == null || !below.isArray || i >= below.arraySize || below.GetArrayElementAtIndex(i).boolValue);
                (all ? settings.Excluded : settings.ExcludedAlone).Add(g);
            }
            settings.KeptTextures.AddRange(Listed(so, "ExcludedTextures").OfType<Texture2D>());
            settings.KeptTextures.AddRange(Frozen(so));
            var paths = so.FindProperty("ExcludedPaths");
            var starts = Enumerable.Range(0, paths != null && paths.isArray ? paths.arraySize : 0).Select(i => paths.GetArrayElementAtIndex(i).stringValue).Where(s => !string.IsNullOrEmpty(s)).ToArray();
            if (starts.Length == 0) return;
            // the dependencies also have the materials that only an animation puts on, and the renderers those that are no files
            var materials = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Concat(EditorUtility.CollectDependencies(new Object[] { root }).OfType<Material>()).Where(m => m).Distinct();
            settings.KeptTextures.AddRange(materials.SelectMany(m => m.GetTexturePropertyNames().Where(m.HasProperty).Select(m.GetTexture)).OfType<Texture2D>().Where(t => t).Distinct()
                .Where(t => AssetDatabase.GetAssetPath(t) is string at && starts.Any(s => at.StartsWith(s, StringComparison.Ordinal))));
        }

        /// <summary>
        /// Switches the other optimizers off on the copy that is uploaded. What they were told to leave alone is left alone here as well.
        /// Other components of AAO stay, because someone has chosen what they do. Returns the names of the replaced ones.
        /// </summary>
        public static string Replace(GameObject root, PokoSettings settings)
        {
            var names = new SortedSet<string>(StringComparer.Ordinal);
            // told to work on every avatar, d4rkAvatarOptimizer adds itself when it finds no component. One that is switched off keeps it away
            if (Replaces(settings, "d4rk") && EditorPrefs.GetBool("d4rkpl4y3r_AvatarOptimizer_DoOptimizeWithDefaultSettingsWhenNoComponent", false) && !root.GetComponentsInChildren<MonoBehaviour>().Any(c => PokoUsage.IsType(c, "d4rkAvatarOptimizer")))
            {
                var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("d4rkAvatarOptimizer")).FirstOrDefault(t => t != null);
                if (type != null) root.AddComponent(type);
            }
            foreach (var f in Find(root).Where(f => Replaces(settings, f.Kind)))
            {
                var c = f.Component;
                using (var so = new SerializedObject(c))
                {
                    Respect(root, settings, so, f.Kind);
                    if (f.Kind == "d4rk")
                    {
                        var on = so.FindProperty(D4rkSwitch);
                        // another version, where it can not be switched off. It keeps its steps then
                        if (on == null) continue;
                        on.boolValue = false;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                if (f.Kind != "d4rk") Object.DestroyImmediate(c);
                names.Add(f.Name);
            }
            return string.Join(", ", names);
        }

        static IEnumerable<Object> Listed(SerializedObject so, string path)
        {
            var list = so.FindProperty(path);
            for (var i = 0; list != null && list.isArray && i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is Object o && o) yield return o;
        }

        /// <summary>Textures that Avatar Compressor was told to leave at their full size.</summary>
        static IEnumerable<Texture2D> Frozen(SerializedObject so)
        {
            var list = so.FindProperty("FrozenTextures");
            for (var i = 0; list != null && list.isArray && i < list.arraySize; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("Skip")?.boolValue != true && e.FindPropertyRelative("Divisor")?.intValue != 1) continue;
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(e.FindPropertyRelative("TextureGuid")?.stringValue ?? ""));
                if (texture) yield return texture;
            }
        }

        public static PokoOthers On(GameObject root)
        {
            // Avatar Compressor takes no step away: it gets the textures that are left, see PokoUpload.ExcludeFromCompressor
            var found = Find(root).Where(f => f.Kind != "lac").ToArray();
            return new PokoOthers(found.Length > 0, found.Any(f => f.Kind == "d4rk"), string.Join(", ", found.Select(f => f.Name).Distinct().OrderBy(n => n)),
                found.Any(f => IsOn(f.Component, f.Kind == "d4rk" ? "settings.OptimizeFXLayer" : "optimizeAnimator")) ? "log.fxOther" : "log.fxOff");
        }
    }
}
