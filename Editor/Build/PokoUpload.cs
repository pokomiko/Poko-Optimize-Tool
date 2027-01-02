using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase.Editor.BuildPipeline;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// "Apply on Upload": VRChat makes a temporary copy of the avatar for every upload, and the work is done on that copy.
    /// The avatar in the scene stays as it is.
    /// </summary>
    internal static class PokoUpload
    {
        /// <summary>The upload has to stop. The message is written for the person who uploads.</summary>
        public sealed class Stopped : InvalidOperationException
        {
            public readonly string Avatar, Reason;
            public Stopped(string avatar, string reason, Exception e) : base(PokoText.Format("ui.uploadFailed", avatar, reason), e) { Avatar = avatar; Reason = reason; }
        }

        sealed class Job { public PokoSettings Settings; public PokoReport Report; public HashSet<Material> Waited = new HashSet<Material>(); public bool Clone; public int PhysBones, Colliders; public System.Diagnostics.Stopwatch Time; }

        /// <summary>Set by the NDMF plugin. The steps then run inside NDMF, in the right order with Modular Avatar.</summary>
        public static bool HandledByNdmf;
        /// <summary>Set while a copy is finished only to be measured. That is no upload, so its report must not replace the one of the last upload.</summary>
        public static PokoReport Benchmark;
        static readonly Dictionary<GameObject, Job> Jobs = new Dictionary<GameObject, Job>();

        public static string ReportPath(string avatar) => PokoInfo.Library + "/" + PokoPreview.Safe(avatar) + ".json";

        /// <summary>The SDK builds a copy, and Unity puts this behind its name once.</summary>
        static string NameOf(GameObject copy) => copy.name.EndsWith("(Clone)", StringComparison.Ordinal) ? copy.name.Substring(0, copy.name.Length - 7).Trim() : copy.name.Trim();

        /// <summary>The avatar in the open scenes that this copy was made from. Null when several could be it.</summary>
        static GameObject SourceOf(GameObject copy)
        {
            var all = Object.FindObjectsByType<VRCAvatarDescriptor>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(d => d.gameObject).Where(g => !g.transform.IsChildOf(copy.transform)).ToArray();
            foreach (var name in new[] { NameOf(copy), copy.name.Trim() })
            {
                var same = all.Where(g => g.name.Trim() == name).ToArray();
                foreach (var like in new Func<GameObject, bool>[] { g => IdOf(g) == IdOf(copy), g => g.transform.localPosition == copy.transform.localPosition && g.transform.localRotation == copy.transform.localRotation })
                    if (same.Length > 1) same = same.Where(like).ToArray();
                if (same.Length > 0) return same.Length == 1 ? same[0] : null;
            }
            return null;
        }

        /// <summary>The number of the avatar on the server of VRChat, empty before its first upload.</summary>
        internal static string IdOf(GameObject avatar)
        {
            var c = avatar.GetComponents<Component>().FirstOrDefault(x => PokoUsage.IsType(x, "PipelineManager"));
            if (!c) return "";
            using (var so = new SerializedObject(c)) return so.FindProperty("blueprintId")?.stringValue ?? "";
        }

        /// <summary>The report of the last upload of this avatar or clone, or null.</summary>
        public static PokoReport LastOf(GameObject avatar)
        {
            var report = PokoReport.Load(ReportPath(avatar.name));
            return report != null && PokoSize.IsOf(report.Id, avatar) ? report : null;
        }

        /// <summary>First stage, before Modular Avatar. An optimized clone has this stage behind it already.</summary>
        public static void Outfit(GameObject root, PokoStore store)
        {
            foreach (var old in Jobs.Keys.Where(k => !k).ToArray()) Jobs.Remove(old);
            Jobs.Remove(root);
            // outfits that were optimized one by one are finished, also when the avatar itself does not use this tool
            var outfits = PokoOutfits.Lift(root);
            // finished textures have the format of the platform that was active when they were made
            var adapted = PokoAdapt.Run(root, store, PokoPixels.Mobile);
            foreach (var o in outfits) o.Textures = o.Textures.Select(t => adapted.TryGetValue(t, out var now) ? now : t).ToList();
            foreach (var o in outfits) ExcludeFromCompressor(root, o.Folder, o.Textures);
            var component = root.GetComponent<PokoOptimizedAvatar>();
            if (component && component.IsClone && adapted.Count > 0) ExcludeFromCompressor(root, null, adapted.Values);
            // now, because a step that fails later takes everything back that was not finished
            if (adapted.Count > 0) store.Finish(root);
            if (!component) return;
            var clone = component.IsClone;
            var settings = component.Settings.Copy();
            settings.KeptTextures.AddRange(outfits.SelectMany(o => o.Textures));
            // a clone is compared with the avatar it was made from, as in its own report
            var first = clone ? PokoPreview.Report(component)?.Before : null;
            Object.DestroyImmediate(component);
            // play mode has to start quickly, so there only the finished clone gets its last steps, unless it was asked for
            if (!clone && (settings.Mode != PokoMode.ApplyOnUpload || EditorApplication.isPlayingOrWillChangePlaymode && !settings.InPlayMode)) return;
            var replaced = PokoOthers.Replace(root, settings);
            var job = new Job { Settings = settings, Clone = clone, Time = System.Diagnostics.Stopwatch.StartNew() };
            var source = SourceOf(root);
            job.Report = new PokoReport { Avatar = source ? source.name : NameOf(root), Id = source ? PokoSize.IdOf(source) : "", Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Mode = settings.Mode, Preset = settings.Preset };
            Jobs[root] = job;
            job.Report.Before = first ?? PokoStats.Measure(root);
            PokoUploadCount.Count(root, out job.PhysBones, out job.Colliders);
            if (replaced.Length > 0) job.Report.Note(PokoZone.Avatar, "log.replaced", replaced);
            if (adapted.Count > 0) job.Report.Note(PokoZone.Texture, "log.adapted", adapted.Count);
            Run(root, job, () =>
            {
                if (clone)
                {
                    // the first stage of a clone was done long ago, but these materials had to wait there as well. Without this list only a few textures stay larger
                    try { job.Waited = new PokoUsage(root, new PokoClips(root)).LockedMaterials; }
                    catch (Exception e) { job.Report.Debug(e.ToString()); }
                    return;
                }
                var optimizer = PokoGuard.Run(root, settings, job.Report, () => new PokoOptimizer(root, settings, job.Report, store, Progress), o => o.Outfit(), store);
                job.Waited = optimizer.Waited;
                Save(job, store, root);
                ExcludeFromCompressor(root, store.Folder, store.Textures.Concat(optimizer.Judged));
            });
            job.Report.After = PokoStats.Measure(root);
            job.Time.Stop();
        }

        /// <summary>Second stage, when Modular Avatar and VRCFury are done and the final animator exists.</summary>
        public static void Baked(GameObject root, PokoStore store)
        {
            if (!Jobs.TryGetValue(root, out var job)) return;
            Jobs.Remove(root);
            job.Time.Start();
            var before = PokoStats.Measure(root);
            var after = before;
            Run(root, job, () =>
            {
                var optimizer = PokoGuard.Run(root, job.Settings, job.Report, () => new PokoOptimizer(root, job.Settings, job.Report, store, Progress) { Waited = job.Waited }, o => o.Baked(), store);
                Save(job, store, root);
                ExcludeFromCompressor(root, store.Folder, store.Textures.Concat(optimizer.Judged));
                after = PokoStats.Measure(root);
                // the SDK has let this avatar through because of the forecast, so now it has to be true
                PokoUploadCount.Count(root, out var bones, out var colliders);
                if (!job.Clone && (TooMany(job.PhysBones, bones) || TooMany(job.Colliders, colliders)))
                    throw new Exception(PokoText.Format("ui.tooManyPb", bones, colliders, PokoUploadCount.Most));
            });
            // only the finished avatar has all layers; the other numbers compare the avatar as it stands in the scene
            job.Report.Before.Layers = before.Layers;
            job.Report.After.Layers = after.Layers;
            job.Report.Before.Parameters = before.Parameters; job.Report.After.Parameters = after.Parameters;
            if (job.Report.After.PhysBones > after.PhysBones && before.PhysBones > after.PhysBones) job.Report.After.PhysBones -= before.PhysBones - after.PhysBones;
            job.Report.Debug($"[upload] finished avatar: {after.Meshes} meshes, {after.Slots} slots, {after.TextureBytes / 1048576f:0.0} MB textures, {after.Transforms} transforms, {after.PhysBones} PhysBones, {after.Layers} FX layers");
            job.Report.Seconds = (float)job.Time.Elapsed.TotalSeconds;
            Remember(job);
            Debug.Log($"[{PokoInfo.Title} v{PokoInfo.Version}] {job.Report.Avatar}: {before.Meshes} meshes, {after.Slots} slots, {after.Layers} FX layers, {job.Report.Seconds:0.0} s");
        }

        static bool TooMany(int before, int after) => before > PokoUploadCount.Most && after > PokoUploadCount.Most;

        static void Run(GameObject root, Job job, Action work)
        {
            try { work(); }
            catch (Exception e)
            {
                // a half finished avatar must not be uploaded, and nothing more is done with it
                Jobs.Remove(root);
                job.Report.Error = e.Message;
                job.Report.Debug(e.ToString());
                Remember(job);
                throw new Stopped(job.Report.Avatar, e.Message, e);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        /// <summary>The window shows the last upload. Play mode is none.</summary>
        static void Remember(Job job)
        {
            if (Benchmark != null) { Benchmark.Error = job.Report.Error; Benchmark.After = job.Report.After; Benchmark.Lines = job.Report.Lines; }
            else if (!EditorApplication.isPlayingOrWillChangePlaymode) job.Report.Save(ReportPath(job.Report.Avatar));
        }

        static void Save(Job job, PokoStore store, GameObject root)
        {
            Progress("step.save", .96f);
            job.Report.Step("save");
            store.Finish(root);
            job.Report.Step(null);
        }

        static void Progress(string key, float value) => EditorUtility.DisplayProgressBar(PokoInfo.Title, PokoText.Get(key), value);

        /// <summary>
        /// Avatar Compressor would shrink the finished textures a second time, and also those that were left large because their detail can be seen.
        /// Both go on its list of exceptions. It still takes care of all others.
        /// </summary>
        public static void ExcludeFromCompressor(GameObject root, string folder, IEnumerable<Texture2D> textures)
        {
            foreach (var c in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!PokoUsage.IsType(c, "TextureCompressor")) continue;
                using (var so = new SerializedObject(c))
                {
                    var paths = so.FindProperty("ExcludedPaths"); var list = so.FindProperty("ExcludedTextures");
                    if (!string.IsNullOrEmpty(folder) && paths != null && paths.isArray) { paths.arraySize++; paths.GetArrayElementAtIndex(paths.arraySize - 1).stringValue = folder + "/"; }
                    if (textures != null && list != null && list.isArray) foreach (var t in textures.Where(t => t).Distinct()) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = t; }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
    }

    /// <summary>Used when NDMF is not installed or too old. Runs before Modular Avatar and VRCFury.</summary>
    internal sealed class PokoUploadOutfit : IVRCSDKPreprocessAvatarCallback
    {
        internal static string Folder => PokoInfo.Generated + "/_Upload";
        public int callbackOrder => -12000;

        /// <summary>In Play Mode every avatar of the scene comes by here, and those before still use their files. They go when it ends.</summary>
        internal static void Clear() { if (!EditorApplication.isPlayingOrWillChangePlaymode && AssetDatabase.IsValidFolder(Folder)) AssetDatabase.DeleteAsset(Folder); }

        [InitializeOnLoadMethod]
        static void Watch() => EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) Clear(); };

        public bool OnPreprocessAvatar(GameObject avatar)
        {
            if (PokoUpload.HandledByNdmf || !avatar.GetComponent<PokoOptimizedAvatar>() && !avatar.GetComponentInChildren<PokoOptimizedOutfit>(true)) return true;
            Clear();
            return PokoUploadBaked.Try(() => PokoUpload.Outfit(avatar, PokoStore.InFolder(Folder + "/Outfit")));
        }
    }

    internal sealed class PokoUploadBaked : IVRCSDKPreprocessAvatarCallback, IVRCSDKPostprocessAvatarCallback
    {
        public int callbackOrder => -1030;

        public bool OnPreprocessAvatar(GameObject avatar) =>
            PokoUpload.HandledByNdmf || Try(() => PokoUpload.Baked(avatar, PokoStore.InFolder(PokoUploadOutfit.Folder + "/Baked")));

        public void OnPostprocessAvatar() => PokoUploadOutfit.Clear();

        internal static bool Try(Action work)
        {
            try { work(); return true; }
            catch (Exception e) { Debug.LogException(e); return false; }
        }
    }
}
