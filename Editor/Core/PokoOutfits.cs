using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Makes the optimized copy "Name (Optimized)" of a single outfit. The work is done on a hidden copy of the whole avatar, so the tool knows
    /// which parts of the outfit a menu, an animation or another object needs. Everything outside of the outfit counts as excluded,
    /// and only the finished outfit is placed next to the original.
    /// </summary>
    internal static class PokoOutfits
    {
        const string ReportFile = "Report.json";


        /// <summary>The optimized copies of an outfit, newest first.</summary>
        public static PokoOptimizedOutfit[] Clones(GameObject source) => source ? PokoFiles.Find<PokoOptimizedOutfit>().Where(c => c.Source == source).OrderByDescending(c => c.Folder, StringComparer.Ordinal).ToArray() : new PokoOptimizedOutfit[0];

        /// <summary>The copies a new one can take the place of. An outfit from a file can also have copies on other avatars, and those stay.</summary>
        public static PokoOptimizedOutfit[] Clones(GameObject source, GameObject avatar) => Clones(source).Where(c => !EditorUtility.IsPersistent(source) || AvatarOf(c.gameObject) == avatar).ToArray();

        public static PokoReport Report(PokoOptimizedOutfit clone) => clone && !string.IsNullOrEmpty(clone.Folder) ? PokoReport.Load(clone.Folder + "/" + ReportFile) : null;

        // ---------------------------------------------------------------- finding outfits

        static bool HasMeshes(Transform t) => t.GetComponentsInChildren<Renderer>(true).Any(r => r is SkinnedMeshRenderer || r is MeshRenderer);

        /// <summary>Objects of the avatar that look like one outfit or one accessory. Objects that only group others are looked into.</summary>
        public static List<Transform> Of(GameObject avatar)
        {
            var found = new List<Transform>();
            var hips = Hips(avatar);
            Visit(avatar.transform);
            return found;

            void Visit(Transform parent)
            {
                foreach (Transform t in parent)
                {
                    // the skeleton of the avatar, its body and copies that were made here are no outfits
                    if (hips && hips.IsChildOf(t) || t.GetComponent<Renderer>() || t.GetComponent<PokoOptimizedOutfit>() || !HasMeshes(t)) continue;
                    if (IsGroup(t)) Visit(t); else found.Add(t);
                }
            }
        }

        /// <summary>True for an object that is only there to sort others, such as "--- Outfits ---".</summary>
        static bool IsGroup(Transform t)
        {
            if (PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) || t.GetComponents<Component>().Length > 1) return false;
            foreach (Transform c in t) if (c.GetComponent<Renderer>()) return false;
            // meshes that hang on bones of a neighbour belong together with it
            foreach (var s in t.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var own = Below(t, s.transform);
                if (s.bones.Any(b => b && b.IsChildOf(t) && Below(t, b) != own)) return false;
            }
            return true;
        }

        static Transform Below(Transform top, Transform t)
        {
            while (t != top && t.parent != top) t = t.parent;
            return t;
        }

        /// <summary>The hips of the avatar itself. Outfits have bones with the same names, but further down.</summary>
        static Transform Hips(GameObject avatar)
        {
            if (!avatar.TryGetComponent<Animator>(out var a) || !a.avatar || !a.avatar.isHuman) return null;
            var name = a.avatar.humanDescription.human.FirstOrDefault(h => h.humanName == "Hips").boneName;
            var todo = new Queue<Transform>();
            todo.Enqueue(avatar.transform);
            while (todo.Count > 0)
            {
                var t = todo.Dequeue();
                if (t.name == name) return t;
                foreach (Transform c in t) todo.Enqueue(c);
            }
            return null;
        }

        /// <summary>The avatar an outfit belongs to, or null.</summary>
        public static GameObject AvatarOf(GameObject outfit)
        {
            var d = outfit && !EditorUtility.IsPersistent(outfit) ? outfit.GetComponentInParent<VRCAvatarDescriptor>(true) : null;
            return d ? d.gameObject : null;
        }

        /// <summary>Why this can not be optimized as an outfit, as a text key. Null when it can.</summary>
        public static string Problem(GameObject outfit)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "ui.playMode";
            if (outfit.GetComponentInChildren<VRCAvatarDescriptor>(true)) return "ui.outfit.isAvatar";
            if (!HasMeshes(outfit.transform)) return "ui.outfit.empty";
            if (PokoFiles.IsPrefabRoot(outfit)) return "ui.prefabMode";
            var avatar = AvatarOf(outfit);
            if (!avatar) return null;
            var hips = Hips(avatar);
            var face = avatar.GetComponent<VRCAvatarDescriptor>().VisemeSkinnedMesh;
            return hips && hips.IsChildOf(outfit.transform) || face && face.transform.IsChildOf(outfit.transform) ? "ui.outfit.isBody" : null;
        }

        // ---------------------------------------------------------------- making the copy

        /// <summary>Returns the finished copy, or null with the reason in the report.</summary>
        /// <param name="outfit">An object in a scene, or a prefab file.</param>
        /// <param name="chosen">The avatar a prefab file is meant for. An outfit in the scene belongs to the avatar it is on.</param>
        public static PokoOptimizedOutfit Create(GameObject outfit, GameObject chosen, PokoSettings settings, out PokoReport report)
        {
            var time = System.Diagnostics.Stopwatch.StartNew();
            var file = EditorUtility.IsPersistent(outfit);
            var avatar = file ? chosen : AvatarOf(outfit);
            report = new PokoReport { Avatar = outfit.name, Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Mode = PokoMode.CreateClone, Preset = settings.Preset };
            GameObject clone = null; string folder = null; PokoStore store = null;
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                Progress("step.outfit", 0);
                // switched off, so that no script of another tool wakes up on the copy
                var holder = EditorUtility.CreateGameObjectWithHideFlags("Poko", HideFlags.HideAndDontSave);
                holder.SetActive(false);
                SceneManager.MoveGameObjectToScene(holder, scene);
                var real = new Dictionary<Object, Object>();
                GameObject root, copy;
                if (avatar)
                {
                    root = Object.Instantiate(avatar, holder.transform);
                    root.name = avatar.name;
                    Match(avatar, root, real);
                    if (root.TryGetComponent<PokoOptimizedAvatar>(out var own)) Object.DestroyImmediate(own);
                }
                else
                {
                    root = new GameObject("Avatar");
                    root.transform.SetParent(holder.transform, false);
                }
                if (avatar && !file) copy = PokoPreview.Twin(outfit, avatar.transform, root.transform);
                else copy = Object.Instantiate(outfit, root.transform);
                copy.name = outfit.name;
                // an older copy of the same outfit must not hold on to its materials and textures
                foreach (var old in root.GetComponentsInChildren<PokoOptimizedOutfit>(true).Where(o => o.Source == outfit).ToArray()) if (!copy.transform.IsChildOf(old.transform)) Object.DestroyImmediate(old.gameObject);
                var marks = Lift(root);

                var mine = settings.Copy();
                mine.Excluded = settings.Excluded.Select(g => Inside(g, outfit, copy)).Where(g => g).ToList();
                mine.KeptTextures.AddRange(marks.SelectMany(m => m.Textures));
                PokoOthers.Respect(root, mine);
                // everything around the outfit is left alone anyway
                mine.Excluded.RemoveAll(g => !g.transform.IsChildOf(copy.transform));
                mine.ExcludedAlone.RemoveAll(g => !g.transform.IsChildOf(copy.transform));
                if (!avatar || file)
                {
                    // nobody knows yet which parts will get a switch, and which shapes will fit the outfit to the body
                    mine.Options.RemoveUnusedObjects = mine.Options.RemoveBlendShapes = false;
                    report.Note(PokoZone.Avatar, "log.outfit.careful");
                }
                var active = copy.activeSelf;
                copy.SetActive(true);
                report.Before = PokoStats.Measure(copy);
                folder = PokoPreview.CreateFolder(outfit.name);
                store = PokoStore.InFolder(folder);
                var way = AnimationUtility.CalculateTransformPath(copy.transform, root.transform);
                var log = report; var files = store;
                var optimizer = PokoGuard.Run(root, mine, report, () => new PokoOptimizer(root, mine, log, files, Progress, copy.transform), o => o.Outfit(), store, now =>
                {
                    copy = (GameObject)now[copy];
                    foreach (var r in real.ToArray()) if (now.TryGetValue(r.Key, out var n)) { real.Remove(r.Key); if (n) real[n] = r.Value; }
                });
                // the rest of the avatar was only left out because this is about one outfit
                var excluded = new HashSet<string>(mine.Excluded.Concat(mine.ExcludedAlone).Select(g => g.name));
                report.Lines.RemoveAll(l => l.Kind == PokoLineKind.Kept && l.Args[1] == "@why.excluded" && !excluded.Contains(l.Args[0]));
                // outfits have no single switches, only their preset
                foreach (var l in report.Lines) if (l.Key == "log.pbGrab") l.Key = "log.outfit.pbGrab";
                Progress("step.save", .96f);
                report.Step("save");
                store.Finish(copy);
                report.Step(null);
                Outside(optimizer, copy.transform, way, report);

                var parent = file ? avatar ? avatar.transform : null : outfit.transform.parent;
                clone = Object.Instantiate(copy, parent);
                if (!parent && !file && clone.scene != outfit.scene) SceneManager.MoveGameObjectToScene(clone, outfit.scene);
                if (!file) clone.transform.SetSiblingIndex(outfit.transform.GetSiblingIndex() + 1);
                clone.name = PokoPreview.UniqueName(outfit.name, clone.transform);
                clone.SetActive(active);
                Connect(clone, real, root.transform, way, avatar ? AnimationUtility.CalculateTransformPath(clone.transform, avatar.transform) : clone.name);
                report.After = PokoStats.Measure(clone);
                report.Seconds = (float)time.Elapsed.TotalSeconds;
                var mark = clone.AddComponent<PokoOptimizedOutfit>();
                mark.Source = outfit; mark.Folder = folder;
                var used = new HashSet<Object>(EditorUtility.CollectDependencies(new Object[] { clone }));
                mark.Textures = store.Textures.Concat(optimizer.Judged).Where(t => t && used.Contains(t)).Distinct().ToList();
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
                PokoPreview.DeleteFolder(folder);
                return null;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                EditorUtility.ClearProgressBar();
            }
        }

        static GameObject Inside(GameObject g, GameObject outfit, GameObject copy) => g ? PokoPreview.Twin(g, outfit.transform, copy.transform) : null;

        /// <summary>Remembers for every object and component of the copy which one it was copied from.</summary>
        static void Match(GameObject from, GameObject to, Dictionary<Object, Object> real)
        {
            Transform[] here = from.GetComponentsInChildren<Transform>(true), there = to.GetComponentsInChildren<Transform>(true);
            if (here.Length != there.Length) throw new InvalidOperationException("The copy of the avatar is not complete.");
            for (var i = 0; i < here.Length; i++)
            {
                real[there[i].gameObject] = here[i].gameObject;
                Component[] a = here[i].GetComponents<Component>(), b = there[i].GetComponents<Component>();
                for (var k = 0; k < Math.Min(a.Length, b.Length); k++) if (a[k] && b[k]) real[b[k]] = a[k];
            }
        }

        /// <summary>
        /// The outfit has come from the hidden avatar. What it uses there (bones, colliders, anchors) is replaced by the same things on the real one,
        /// and the paths Modular Avatar has written down for its own parts lead to the new outfit.
        /// </summary>
        static void Connect(GameObject clone, Dictionary<Object, Object> real, Transform hidden, string from, string to)
        {
            foreach (var c in clone.GetComponentsInChildren<Component>(true))
            {
                if (!c || c is Transform) continue;
                using (var so = new SerializedObject(c))
                {
                    var changed = false;
                    var it = so.GetIterator();
                    for (var enter = true; it.Next(enter);)
                    {
                        var type = it.propertyType;
                        enter = type == SerializedPropertyType.Generic || type == SerializedPropertyType.ManagedReference;
                        if (type == SerializedPropertyType.ObjectReference)
                        {
                            var o = it.objectReferenceValue;
                            var t = o is GameObject g ? g.transform : o is Component k ? k.transform : null;
                            if (!t || !t.IsChildOf(hidden)) continue;
                            it.objectReferenceValue = real.TryGetValue(o, out var r) ? r : null;
                            changed = true;
                        }
                        else if (type == SerializedPropertyType.String && it.name == "referencePath")
                        {
                            var text = it.stringValue;
                            if (text != from && !text.StartsWith(from + "/", StringComparison.Ordinal)) continue;
                            it.stringValue = to + text.Substring(from.Length);
                            changed = true;
                        }
                    }
                    if (changed) so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        /// <summary>Lists what else on the avatar controls the original outfit. It does not know the copy yet.</summary>
        static void Outside(PokoOptimizer o, Transform copy, string way, PokoReport report)
        {
            // the last steps have taken bones away
            o.Refresh();
            var names = new List<string>();
            foreach (var t in copy.GetComponentsInChildren<Transform>(true))
                foreach (var c in o.Usage.ReferencesTo(t))
                    if (!c.transform.IsChildOf(copy) && !(c is Renderer) && !names.Contains(c.name)) names.Add(c.name);
            foreach (var e in o.Usage.ShapeEntries)
                if (e.Changer && e.Target && e.Target.IsChildOf(copy) && !e.Changer.transform.IsChildOf(copy) && !names.Contains(e.Changer.name)) names.Add(e.Changer.name);
            const int most = 8;
            if (names.Count > 0) report.Note(PokoZone.Avatar, "log.outfit.outside", string.Join(", ", names.Take(most)) + (names.Count > most ? " +" + (names.Count - most) : ""));
            var paths = o.Clips.Paths.Keys.Count(p => p == way || p.StartsWith(way + "/", StringComparison.Ordinal));
            if (paths > 0) report.Note(PokoZone.Animator, "log.outfit.clips", paths);
        }

        // ---------------------------------------------------------------- taking it back

        /// <summary>Removes the copy together with the files that were made for it.</summary>
        public static void Remove(PokoOptimizedOutfit clone)
        {
            var folder = clone.Folder;
            PokoFiles.Destroy(clone.gameObject);
            PokoFiles.GiveUp(new[] { folder });
        }

        /// <summary>The new copy takes the place and the name of the old ones.</summary>
        public static void Replace(IEnumerable<PokoOptimizedOutfit> old, PokoOptimizedOutfit clone)
        {
            var any = false;
            foreach (var c in old) if (c && c != clone) { Remove(c); any = true; }
            if (any && clone && clone.Source) clone.name = PokoPreview.UniqueName(clone.Source.name, clone.transform);
        }

        // ---------------------------------------------------------------- when the avatar itself is optimized or uploaded

        internal sealed class Mark { public Transform At; public GameObject Source; public string Folder; public List<Texture2D> Textures; }

        /// <summary>Takes the marks off a copy of an avatar, so they are no part of what is optimized.</summary>
        public static List<Mark> Lift(GameObject root)
        {
            var marks = new List<Mark>();
            foreach (var c in root.GetComponentsInChildren<PokoOptimizedOutfit>(true))
            {
                marks.Add(new Mark { At = c.transform, Source = c.Source, Folder = c.Folder, Textures = c.Textures.Where(t => t).ToList() });
                Object.DestroyImmediate(c);
            }
            return marks;
        }

        /// <summary>A clone of the avatar still uses the files of its outfits, so the marks go back on it.</summary>
        public static void PutBack(IEnumerable<Mark> marks, GameObject root)
        {
            foreach (var m in marks)
            {
                var c = (m.At ? m.At.gameObject : root).AddComponent<PokoOptimizedOutfit>();
                c.Folder = m.Folder; c.Textures = m.Textures;
            }
        }

        static void Progress(string key, float value) => EditorUtility.DisplayProgressBar(PokoInfo.Title, PokoText.Get(key), value);
    }
}
