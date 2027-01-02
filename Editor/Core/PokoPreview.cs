using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Makes the optimized copy "Name (Optimized)" next to the original, and takes it back again.
    /// The original is only hidden in the Scene view while the copy is there; nothing on it is changed.
    /// </summary>
    internal static class PokoPreview
    {
        const string ReportFile = "Report.json";

        /// <summary>The optimized copies of an avatar that are in the open scenes.</summary>
        public static PokoOptimizedAvatar[] Clones(GameObject source) => PokoFiles.Find<PokoOptimizedAvatar>()
            .Where(c => c.IsClone && c.Source == source && source).ToArray();

        public static PokoReport Report(PokoOptimizedAvatar clone) => clone && !string.IsNullOrEmpty(clone.Folder) ? PokoReport.Load(clone.Folder + "/" + ReportFile) : null;

        /// <summary>Returns the finished copy, or null with the reason in the report.</summary>
        public static PokoOptimizedAvatar Create(GameObject source, PokoSettings settings, out PokoReport report)
        {
            var time = System.Diagnostics.Stopwatch.StartNew();
            report = new PokoReport { Avatar = source.name, Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Mode = settings.Mode, Preset = settings.Preset };
            GameObject clone = null; string folder = null; PokoStore store = null;
            try
            {
                Progress("step.clone", 0);
                clone = Object.Instantiate(source, source.transform.parent);
                // a copy without a parent starts in the active scene, which can be another one
                if (!source.transform.parent && clone.scene != source.scene) SceneManager.MoveGameObjectToScene(clone, source.scene);
                clone.name = UniqueName(source.name, clone.transform);
                clone.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
                clone.SetActive(true);
                if (!settings.KeepAvatarId) SetAvatarId(clone, "");
                var own = settings.Copy();
                var marks = PokoOutfits.Lift(clone);
                own.KeptTextures.AddRange(marks.SelectMany(m => m.Textures));
                own.Excluded = settings.Excluded.Select(g => Twin(g, source.transform, clone.transform)).Where(g => g).ToList();
                var mark = clone.TryGetComponent<PokoOptimizedAvatar>(out var c) ? c : clone.AddComponent<PokoOptimizedAvatar>();
                mark.Settings = own; mark.IsClone = true; mark.Source = source;
                report.Before = PokoStats.Measure(clone);
                folder = CreateFolder(source.name);
                store = PokoStore.InFolder(folder);
                foreach (var i in PokoFury.Find(source)) report.Note(PokoZone.Avatar, "log.issue." + i.Kind, i.Path, i.Info);
                var made = clone; var log = report; var files = store;
                // not stored on the clone: the user has chosen it in the other tool, and it can change there
                var run = own.Copy();
                PokoOthers.Respect(clone, run);
                var optimizer = PokoGuard.Run(clone, run, report, () => new PokoOptimizer(made, run, log, files, Progress), o => o.Outfit(), store,
                    now => { foreach (var m in marks) if (!ReferenceEquals(m.At, null) && now.TryGetValue(m.At, out var at)) m.At = at as Transform; });
                Progress("step.save", .96f);
                report.Step("save");
                store.Finish(clone);
                report.Step(null);
                report.After = PokoStats.Measure(clone);
                report.Seconds = (float)time.Elapsed.TotalSeconds;
                mark.Folder = folder;
                PokoOutfits.PutBack(marks, clone);
                PokoUpload.ExcludeFromCompressor(clone, folder, optimizer.Judged);
                report.Save(folder + "/" + ReportFile);
                AssetDatabase.ImportAsset(folder + "/" + ReportFile);
                Undo.RegisterCreatedObjectUndo(clone, PokoInfo.Title);
                return mark;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                report.Error = e.Message;
                report.Debug(e.ToString());
                if (clone) Object.DestroyImmediate(clone);
                store?.Abandon();
                DeleteFolder(folder);
                return null;
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        /// <summary>Removes the copy together with the files that were made for it, and shows the original again.</summary>
        public static void Revert(GameObject source)
        {
            foreach (var c in Clones(source)) Remove(c);
            Show(source, true);
        }

        public static void Remove(PokoOptimizedAvatar clone)
        {
            var folder = clone.Folder;
            PokoFiles.Destroy(clone.gameObject);
            PokoFiles.GiveUp(new[] { folder });
        }

        /// <summary>The new copy takes the place and the name of the old ones.</summary>
        public static void Replace(IEnumerable<PokoOptimizedAvatar> old, PokoOptimizedAvatar clone)
        {
            var any = false;
            var gone = old.Where(c => c && c != clone).ToArray();
            if (clone && gone.Length == 1) KeepUploadId(gone[0], clone);
            foreach (var c in gone) { Remove(c); any = true; }
            if (any && clone && clone.Source) clone.name = UniqueName(clone.Source.name, clone.transform);
        }

        internal static void DeleteFolder(string folder)
        {
            if (PokoInfo.PlaceOf(folder) != null && !folder.Contains("..")) AssetDatabase.DeleteAsset(folder);
        }

        public static void Show(GameObject source, bool visible)
        {
            if (!source) return;
            if (visible) SceneVisibilityManager.instance.Show(source, true); else SceneVisibilityManager.instance.Hide(source, true);
        }

        public static bool IsShown(GameObject source) => source && !SceneVisibilityManager.instance.IsHidden(source, false);

        // ---------------------------------------------------------------- helpers

        /// <summary>Equal for settings that do the same. Excluded objects are named by their place, because a clone has others than its original.</summary>
        internal static string Choices(PokoSettings s)
        {
            string Way(GameObject g)
            {
                var avatar = g.GetComponentInParent<VRCAvatarDescriptor>(true);
                return avatar ? AnimationUtility.CalculateTransformPath(g.transform, avatar.transform) : g.name;
            }
            var excluded = s.Excluded.Where(g => g).Select(Way).Distinct().OrderBy(x => x, StringComparer.Ordinal);
            // the finished textures of single outfits are added by the tool itself
            var kept = s.KeptTextures.Where(t => t).Select(t => (name: t.name, path: AssetDatabase.GetAssetPath(t))).Where(t => PokoInfo.PlaceOf(t.path) == null).Select(t => t.path + ":" + t.name).Distinct().OrderBy(x => x, StringComparer.Ordinal);
            return JsonUtility.ToJson(s.Options) + s.CheckLook + s.KeepMmd + s.ReplaceOthers + "|" + string.Join("|", excluded) + "||" + string.Join("|", kept);
        }

        /// <summary>The same object inside the copy. The copy has the same order of children, so the way down from the root is the same.</summary>
        internal static GameObject Twin(GameObject g, Transform from, Transform to)
        {
            if (!g || !g.transform.IsChildOf(from)) return null;
            var way = new Stack<int>();
            for (var t = g.transform; t != from; t = t.parent) way.Push(t.GetSiblingIndex());
            foreach (var i in way) to = to.GetChild(i);
            return to.gameObject;
        }

        /// <summary>"Name (Optimized)", with a number when something beside the copy is called that already.</summary>
        internal static string UniqueName(string source, Transform copy)
        {
            var beside = copy.parent ? copy.parent.Cast<Transform>() : copy.gameObject.scene.GetRootGameObjects().Select(g => g.transform);
            var taken = new HashSet<string>(beside.Where(t => t != copy).Select(t => t.name));
            var name = source + PokoInfo.CloneSuffix;
            for (var i = 2; taken.Contains(name); i++) name = source + PokoInfo.CloneSuffix + " " + i;
            return name;
        }

        public static string Safe(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Trim(' ', '.', '-');
            // Windows opens a device for these, also with a folder before and an extension behind
            if (Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM\d|LPT\d) *(\.|$)", RegexOptions.IgnoreCase)) name = "_" + name;
            return name.Length == 0 ? "Avatar" : name.Length > 60 ? name.Substring(0, 60) : name;
        }

        internal static string CreateFolder(string avatar) => AddFolder(AssetDatabase.GenerateUniqueAssetPath(EnsureFolder(PokoInfo.Generated) + "/" + Safe(avatar) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)));

        public static string EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path)) { EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/')); AddFolder(path); }
            return path;
        }

        static string AddFolder(string path)
        {
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
            return path;
        }

        /// <summary>A clone that was uploaded has its own ID. The next one goes on with it, or its upload would become one more avatar.</summary>
        static void KeepUploadId(PokoOptimizedAvatar old, PokoOptimizedAvatar clone)
        {
            var id = PokoUpload.IdOf(old.gameObject);
            if (id.Length > 0 && PokoUpload.IdOf(clone.gameObject).Length == 0 && !(clone.Source && PokoUpload.IdOf(clone.Source) == id)) SetAvatarId(clone.gameObject, id);
        }

        static void SetAvatarId(GameObject clone, string id)
        {
            foreach (var c in clone.GetComponents<Component>())
            {
                if (!PokoUsage.IsType(c, "PipelineManager")) continue;
                using (var so = new SerializedObject(c))
                {
                    var p = so.FindProperty("blueprintId");
                    if (p == null) continue;
                    p.stringValue = id;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        static void Progress(string key, float value) => EditorUtility.DisplayProgressBar(PokoInfo.Title, PokoText.Get(key), value);
    }
}
