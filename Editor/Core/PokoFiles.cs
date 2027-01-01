using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// The folders in Generated, one for every optimized copy. A folder may only go when really nothing uses it:
    /// no copy in an open scene, no prefab, no other scene, and no other copy that was made from this one.
    /// </summary>
    internal static class PokoFiles
    {
        /// <summary>Folders the user has given up while something still used them. They go together with their last user.</summary>
        const string GivenUp = "PokoOptimizedTool.GivenUp";

        static readonly Regex Name = new Regex(@"_(\d{8}_\d{6})( \d+)?$");
        static readonly HashSet<string> Users = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".unity", ".prefab", ".mat", ".asset", ".controller", ".overrideController", ".anim", ".playable" };

        // ---------------------------------------------------------------- copies

        /// <summary>All components of a kind in the open scenes, and in the prefab that is open in Prefab Mode.</summary>
        public static T[] Find<T>() where T : Component
        {
            var found = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var top = PrefabRoot();
            return top ? found.Concat(top.GetComponentsInChildren<T>(true)).Distinct().ToArray() : found;
        }

        static GameObject PrefabRoot() { var stage = PrefabStageUtility.GetCurrentPrefabStage(); return stage ? stage.prefabContentsRoot : null; }

        /// <summary>A prefab has one root, so nothing can be placed next to it in Prefab Mode.</summary>
        public static bool IsPrefabRoot(GameObject g) => g && g == PrefabRoot();

        /// <summary>Takes a copy out of its scene. Unity has to ask before the scene is closed, because the saved one still has the copy.</summary>
        public static void Destroy(GameObject copy)
        {
            var scene = copy.scene;
            // its files go as well, so Undo and Redo must not bring back a copy without meshes and textures
            Undo.ClearUndo(copy);
            Object.DestroyImmediate(copy);
            if (!Application.isPlaying && scene.IsValid() && scene.isLoaded) EditorSceneManager.MarkSceneDirty(scene);
        }

        // ---------------------------------------------------------------- folders

        /// <summary>Only folders that were made for a copy, never something the user has put there.</summary>
        static bool IsOurs(string folder) => PokoInfo.PlaceOf(folder) is string place && folder.LastIndexOf('/') == place.Length && Name.IsMatch(folder);

        static IEnumerable<string> All() => PokoInfo.Places.Where(AssetDatabase.IsValidFolder).SelectMany(AssetDatabase.GetSubFolders).Where(IsOurs);

        /// <summary>The folder of ours a file is in, or null.</summary>
        static string FolderOf(string path)
        {
            var place = PokoInfo.PlaceOf(path);
            if (place == null) return null;
            var end = path.IndexOf('/', place.Length + 1);
            return end < 0 ? null : path.Substring(0, end);
        }

        /// <summary>Folders without a copy in the open scenes. Quick enough for every frame; the exact answer is <see cref="Unused"/>.</summary>
        public static string[] WithoutCopy()
        {
            var all = All().ToArray();
            if (all.Length == 0) return all;
            var marked = Marked();
            return all.Where(f => !marked.Contains(f)).ToArray();
        }

        static HashSet<string> Marked() => new HashSet<string>(Find<PokoOptimizedAvatar>().Where(c => c.IsClone).Select(c => c.Folder).Concat(Find<PokoOptimizedOutfit>().Select(c => c.Folder)).Where(f => !string.IsNullOrEmpty(f)));

        /// <summary>Folders that no scene, no prefab and no other file of the project uses.</summary>
        public static string[] Unused()
        {
            var all = All().ToArray();
            if (all.Length == 0) return all;
            var used = Used(all, new string[0], true);
            return all.Where(f => !used.Contains(f)).ToArray();
        }

        /// <param name="folders">The folders in question.</param>
        /// <param name="certain">Folders that count as used without looking.</param>
        /// <param name="saved">Also count what the saved files of the open scenes use, not only what is in them now.</param>
        static HashSet<string> Used(string[] folders, IEnumerable<string> certain, bool saved)
        {
            var used = Marked();
            used.UnionWith(certain);
            // what is in the open scenes, also without our component
            var roots = new List<Object>();
            var open = new HashSet<string>();
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded) continue;
                // helpers that are never saved do not count: NDMF keeps copies of the renderers it has shown, long after the avatar is gone
                roots.AddRange(s.GetRootGameObjects().Where(g => (g.hideFlags & HideFlags.DontSaveInEditor) == 0));
                if (!saved) open.Add(s.path);
            }
            var top = PrefabRoot();
            if (top) { roots.Add(top); if (!saved) open.Add(PrefabStageUtility.GetCurrentPrefabStage().assetPath); }
            foreach (var o in EditorUtility.CollectDependencies(roots.ToArray())) if (o && FolderOf(AssetDatabase.GetAssetPath(o)) is string f) used.Add(f);

            // a file can only use a folder when it was written after the folder was made
            var since = folders.Select(Made).DefaultIfEmpty(DateTime.MaxValue).Min();
            var links = new Dictionary<string, HashSet<string>>();
            foreach (var file in new DirectoryInfo("Assets").EnumerateFiles("*", SearchOption.AllDirectories))
            {
                if (!Users.Contains(file.Extension) || file.LastWriteTime < since) continue;
                var path = "Assets" + file.FullName.Substring(Application.dataPath.Length).Replace('\\', '/');
                if (open.Contains(path)) continue;
                var home = FolderOf(path);
                foreach (var d in AssetDatabase.GetDependencies(path, false))
                {
                    var f = FolderOf(d);
                    if (f == null || f == home) continue;
                    if (home == null || !IsOurs(home)) { used.Add(f); continue; }
                    if (!links.TryGetValue(home, out var to)) links[home] = to = new HashSet<string>();
                    to.Add(f);
                }
            }
            // what a used folder leans on is used as well
            var todo = new Stack<string>(used);
            while (todo.Count > 0) if (links.TryGetValue(todo.Pop(), out var next)) foreach (var f in next) if (used.Add(f)) todo.Push(f);
            return used;
        }

        /// <summary>When a folder was made, with a day to spare for clocks and time zones.</summary>
        static DateTime Made(string folder)
        {
            var text = Name.Match(folder).Groups[1].Value;
            return DateTime.TryParseExact(text, "yyyyMMdd_HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) && t.Year > 2000 ? t.AddDays(-1) : DateTime.MinValue;
        }

        /// <summary>The user does not want these copies any more. Their files go now, or together with the last thing that uses them.</summary>
        public static void GiveUp(IEnumerable<string> folders)
        {
            var gone = new HashSet<string>(SessionState.GetString(GivenUp, "").Split('|').Concat(folders).Where(f => IsOurs(f) && AssetDatabase.IsValidFolder(f)));
            if (gone.Count == 0) return;
            var used = Used(gone.ToArray(), All().Where(f => !gone.Contains(f)), false);
            foreach (var f in gone.Where(f => !used.Contains(f)).ToArray()) { AssetDatabase.DeleteAsset(f); gone.Remove(f); }
            SessionState.SetString(GivenUp, string.Join("|", gone));
            foreach (var f in gone.Intersect(folders)) Debug.Log("[" + PokoInfo.Title + "] " + PokoText.Format("log.filesKept", f), AssetDatabase.LoadMainAssetAtPath(f));
        }

        /// <summary>Puts folders that nothing uses into the recycle bin.</summary>
        public static void Clean(IEnumerable<string> folders)
        {
            var unused = new HashSet<string>(Unused());
            var gone = new HashSet<string>(SessionState.GetString(Cleaned, "").Split('|').Where(f => f.Length > 0));
            foreach (var f in folders) if (unused.Contains(f) && AssetDatabase.MoveAssetToTrash(f)) gone.Add(f);
            SessionState.SetString(Cleaned, string.Join("|", gone));
        }

        /// <summary>Folders that went to the recycle bin since Unity was started.</summary>
        const string Cleaned = "PokoOptimizedTool.Cleaned";

        [InitializeOnLoadMethod]
        static void Watch() => Undo.undoRedoPerformed += DropEmpty;

        /// <summary>A copy that was deleted can not be taken out of the history of Undo. So when it comes back without its files it is taken away again.</summary>
        static void DropEmpty()
        {
            var cleaned = SessionState.GetString(Cleaned, "");
            if (cleaned.Length == 0) return;
            var gone = new HashSet<string>(cleaned.Split('|').Where(f => !AssetDatabase.IsValidFolder(f)));
            foreach (var c in Find<PokoOptimizedAvatar>().Where(c => c.IsClone && gone.Contains(c.Folder)).Select(c => c.gameObject).Concat(Find<PokoOptimizedOutfit>().Where(c => gone.Contains(c.Folder)).Select(c => c.gameObject)).ToArray())
            {
                if (!c) continue;
                Debug.Log("[" + PokoInfo.Title + "] " + PokoText.Format("log.filesGone", c.name));
                Destroy(c);
            }
        }

        public static long Size(string folder)
        {
            try { return new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length); }
            catch (IOException) { return 0; }
        }
    }
}
