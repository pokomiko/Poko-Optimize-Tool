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
        readonly HashSet<Transform> _excluded = new HashSet<Transform>();
        readonly PokoForeign _foreign;
        readonly Action<string, float> _progress;

        /// <param name="only">When given, just this object and what is below it is optimized. The rest is only read, to know what is in use.</param>
        public PokoOptimizer(GameObject root, PokoSettings settings, PokoReport report, PokoStore store, Action<string, float> progress = null, Transform only = null)
        {
            Root = root; Settings = settings; Report = report; Store = store; _progress = progress;
            PokoShader.ForgetAll();
            if (only) _excluded.UnionWith(root.GetComponentsInChildren<Transform>(true).Where(t => !t.IsChildOf(only)));
            foreach (var g in settings.Excluded)
                if (g && g.transform.IsChildOf(root.transform)) _excluded.UnionWith(g.GetComponentsInChildren<Transform>(true));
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

        public void Refresh() => Usage = new PokoUsage(Root, Clips);

        void Step(string key, float at) { Report.Step(key); _progress?.Invoke("step." + key, at); }

        /// <summary>Steps on the avatar as it stands in the scene.</summary>
        public void Outfit()
        {
            Step("scan", .02f);
            Clips = new PokoClips(Root);
            Refresh();
            foreach (var g in Settings.Excluded) if (g && IsExcluded(g.transform)) Report.Keep(PokoZone.Avatar, g.name, "why.excluded");
            foreach (var n in _foreign.Names) Report.Keep(PokoZone.Avatar, n, "why.tool");
            using (Look = Settings.CheckLook ? new PokoLook() : null)
            {
                if (Options.RemoveUnusedObjects) { Step("objects", .05f); new PokoCleaner(this).RemoveUnusedObjects(); Refresh(); }
                var meshes = new PokoMeshes(this);
                if (Options.MergeMeshes || Options.RemoveBlendShapes || Options.MergeStaticMeshes) { Step("meshes", .1f); meshes.Merge(); Refresh(); }
                var materials = new PokoMaterials(this);
                if (Options.MergeMaterials) { Step("materials", .25f); materials.Unite(); }
                if (Options.MergeSlots) { Step("slots", .28f); meshes.MergeSlots(); }
                Textures(meshes, materials);
            }
            Look = null;
            PhysBones();
            if (Options.RemoveBones) { Step("bones", .92f); new PokoCleaner(this).RemoveUnusedBones(); Refresh(); }
            Report.Step(null);
        }

        void PhysBones()
        {
            if (!(Options.RemoveEndBones || Options.MergePhysBones || Options.RemoveUnusedPhysBones)) return;
            Step("physbones", .82f);
            var pb = new PokoPhysBones(this);
            if (Options.RemoveUnusedPhysBones) { pb.RemoveUnused(); Refresh(); }
            if (Options.RemoveEndBones) { pb.TrimDoubleEnds(); Refresh(); }
            if (Options.MergePhysBones) { pb.Merge(); Refresh(); }
            if (Options.RemoveEndBones) { pb.ReplaceEndBones(); Refresh(); }
        }

        /// <summary>Only what changes the number of PhysBones. Finds out in a moment how many of them an upload will leave.</summary>
        public void PhysBonesOnly()
        {
            Clips = new PokoClips(Root);
            Refresh();
            if (Options.RemoveUnusedObjects) { new PokoCleaner(this).RemoveUnusedObjects(); Refresh(); }
            PhysBones();
        }

        void Textures(PokoMeshes meshes, PokoMaterials materials)
        {
            var formats = Options.CompactFormats || Options.FitTextures || Options.ShrinkTextures;
            try
            {
                if (Options.PackTextures || formats)
                {
                    Step("measure", .29f);
                    try
                    {
                        Blur = new PokoBlur(this);
                        if (Blur.Run(materials)) Refresh();
                        Detail = new PokoDetail(this);
                    }
                    catch (NotSupportedException e) { Report.Note(PokoZone.Texture, "log.noGraphics"); Report.Debug("[texture] " + e.Message); }
                }
                if (Options.PackTextures && Detail != null) { Step("textures", .3f); new PokoSheets(this, materials, p => _progress?.Invoke("step.textures", .3f + p * .4f)).Run(); Refresh(); }
                if (Options.MergeSlots) meshes.MergeSlots();
                if (formats || Options.RemoveUnusedTextures) { Step("formats", .72f); new PokoFormats(this, materials).Run(); }
                Blur?.Finish();
                if (Detail != null) Judged = Detail.Judged().ToArray();
            }
            finally { Detail?.Dispose(); Detail = null; Blur = null; }
        }

        /// <summary>Steps on the finished avatar during an upload, after Modular Avatar and VRCFury have done their work.</summary>
        public void Baked()
        {
            Step("scan", .02f);
            var others = PokoOthers.On(Root);
            Clips = new PokoClips(PokoClips.Finished(Root));
            Refresh();
            var animator = new PokoAnimator(this);
            if (others.OptimizesFx) Report.Note(PokoZone.Animator, "log.fxOther", others.Names);
            else if (Options.MergeToggleLayers || Options.RemoveUselessLayers) { Step("animator", .3f); animator.Run(animator.Layers); }
            if (Options.StopHiddenPhysBones && !others.StopsPhysBones) { Step("physbones", .6f); animator.Run(animator.StopHiddenPhysBones); }
            Clips = new PokoClips(PokoClips.Finished(Root));
            Refresh();
            if (Options.RemoveUnusedPhysBones) { new PokoPhysBones(this).RemoveUnused(); Refresh(); }
            if (others.Names.Length == 0 && (Options.MergeMeshes || Options.RemoveBlendShapes || Options.MergeSameShapes || Options.RemoveBones))
            {
                Step("meshes", .65f);
                using (Look = Settings.CheckLook && Options.MergeMeshes ? new PokoLook() : null) new PokoFinish(this, animator).Run();
                Look = null;
                Refresh();
            }
            if (Options.RemoveUselessLayers && !others.OptimizesFx) { Step("animator", .75f); animator.Run(animator.Leftovers); Clips = new PokoClips(PokoClips.Finished(Root)); Refresh(); }
            if (Options.RemoveBones) { Step("bones", .8f); new PokoCleaner(this).RemoveUnusedBones(); }
            Report.Step(null);
        }

        public static bool IsAvatar(GameObject g) => g && g.GetComponent<VRCAvatarDescriptor>();
    }

    /// <summary>Other optimizers on the same avatar. Steps they do themselves are left to them.</summary>
    internal readonly struct PokoOthers
    {
        public readonly bool OptimizesFx, StopsPhysBones;
        public readonly string Names;

        PokoOthers(bool fx, bool pb, string names) { OptimizesFx = fx; StopsPhysBones = pb; Names = names; }

        /// <summary>One of them, for the panel. The kind is the end of the text keys.</summary>
        internal sealed class Found { public GameObject Object; public string Name, Kind; }

        public static List<Found> Find(GameObject root)
        {
            var found = new List<Found>();
            if (!root) return found;
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!c) continue;
                switch (c.GetType().Name)
                {
                    case "d4rkAvatarOptimizer": found.Add(new Found { Object = c.gameObject, Name = "d4rkAvatarOptimizer", Kind = "d4rk" }); break;
                    case "TraceAndOptimize": case "AAOTraceAndOptimize": found.Add(new Found { Object = c.gameObject, Name = "AAO: Avatar Optimizer", Kind = "aao" }); break;
                    case "TextureCompressor": found.Add(new Found { Object = c.gameObject, Name = "LAC: Avatar Compressor", Kind = "lac" }); break;
                }
            }
            return found;
        }

        public static PokoOthers On(GameObject root)
        {
            // Avatar Compressor takes no step away: it gets the textures that are left, see PokoUpload.ExcludeFromCompressor
            var found = Find(root).Where(f => f.Kind != "lac").ToArray();
            return new PokoOthers(found.Length > 0, found.Any(f => f.Kind == "d4rk"), string.Join(", ", found.Select(f => f.Name).Distinct().OrderBy(n => n)));
        }
    }
}
