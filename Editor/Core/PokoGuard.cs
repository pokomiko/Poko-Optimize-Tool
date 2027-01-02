using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Runs the steps so that a single one that fails does not take everything else with it. The avatar goes back to how it was before the first
    /// step, the options of the failed step are switched off, and the work starts again. Only an error that belongs to no option stops the work.
    /// </summary>
    internal static class PokoGuard
    {
        /// <param name="moved">Called after the avatar was put back, with the new object for every old one.</param>
        public static PokoOptimizer Run(GameObject root, PokoSettings settings, PokoReport report, Func<PokoOptimizer> make, Action<PokoOptimizer> work, PokoStore store, Action<Dictionary<Object, Object>> moved = null)
        {
            var options = settings.Options;
            settings.Options = options.Copy();
            var skipped = new List<(PokoZone zone, string step, string reason, string all)>();
            var start = report.Mark();
            using (var spare = new Spare(root))
            {
                try
                {
                    while (true)
                    {
                        var optimizer = make();
                        try { work(optimizer); return optimizer; }
                        catch (Exception e)
                        {
                            var zone = optimizer.GiveUp(out var step);
                            // nothing that could be left out, or nothing to go back to
                            if (zone == null || !spare.Ready) throw;
                            skipped.Add((zone.Value, step, e.Message, e.ToString()));
                            Debug.LogWarning($"[{PokoInfo.Title}] {report.Avatar}: \"{step}\" failed and is left out. Everything else is done without it.\n{e}");
                            store.Abandon();
                            // on a clone these settings are part of what is put back
                            var left = settings.Options.Copy();
                            var now = spare.PutBack();
                            settings.Options = left;
                            List<GameObject> Now(List<GameObject> old) => old.Where(g => !ReferenceEquals(g, null)).Select(g => g && !now.ContainsKey(g) ? g : now.TryGetValue(g, out var n) ? n as GameObject : null).Where(g => g).ToList();
                            settings.Excluded = Now(settings.Excluded);
                            settings.ExcludedAlone = Now(settings.ExcludedAlone);
                            moved?.Invoke(now);
                            report.BackTo(start);
                            foreach (var s in skipped) { if (!report.Skipped.Any(l => l.Args[0] == "@step." + s.step && l.Args[1] == s.reason)) report.Note(s.zone, "log.skipped", "@step." + s.step, s.reason); report.Debug($"[skipped] {s.step}: {s.all}"); }
                        }
                    }
                }
                finally { settings.Options = options; }
            }
        }

        /// <summary>A hidden copy of the avatar as it was.</summary>
        internal sealed class Spare : IDisposable
        {
            readonly GameObject _root;
            readonly Scene _scene;
            readonly GameObject _holder, _copy;
            GameObject[] _objects;
            Component[][] _parts;
            public readonly bool Ready;

            public Spare(GameObject root)
            {
                _root = root;
                // play mode has no scenes like this one, so there an error still stops the work
                if (EditorApplication.isPlaying) return;
                _scene = EditorSceneManager.NewPreviewScene();
                // switched off, so that no script of another tool wakes up on the copy
                _holder = EditorUtility.CreateGameObjectWithHideFlags("Poko", HideFlags.HideAndDontSave);
                _holder.SetActive(false);
                SceneManager.MoveGameObjectToScene(_holder, _scene);
                _copy = Object.Instantiate(root, _holder.transform);
                Remember(root);
                Ready = _copy.GetComponentsInChildren<Transform>(true).Length == _objects.Length;
            }

            void Remember(GameObject g)
            {
                _objects = g.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject).ToArray();
                _parts = _objects.Select(o => o.GetComponents<Component>()).ToArray();
            }

            /// <summary>The root stays the same object, because the build holds on to it. Everything below it is new.</summary>
            public Dictionary<Object, Object> PutBack()
            {
                var fresh = Object.Instantiate(_copy, _holder.transform);
                Transform[] all = fresh.GetComponentsInChildren<Transform>(true);
                Component[][] parts = all.Select(t => t.GetComponents<Component>()).ToArray();
                for (var i = _root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(_root.transform.GetChild(i).gameObject);

                // what stands for the root and its components in the fresh copy
                var own = new Dictionary<Object, Object> { [fresh] = _root };
                var before = _parts[0];
                foreach (var c in _root.GetComponents<Component>().Reverse()) if (c && Array.IndexOf(before, c) < 0) Object.DestroyImmediate(c);
                for (var k = 0; k < parts[0].Length; k++)
                {
                    var from = parts[0][k];
                    if (!from) continue;
                    var to = k < before.Length && before[k] ? before[k] : _root.AddComponent(from.GetType());
                    if (!to) continue;
                    own[from] = to;
                    if (!(from is Transform)) EditorUtility.CopySerialized(from, to);
                }
                foreach (var child in fresh.transform.Cast<Transform>().ToArray()) child.SetParent(_root.transform, false);
                foreach (var c in _root.GetComponentsInChildren<Component>(true)) if (c && !(c is Transform)) Point(c, own);
                Object.DestroyImmediate(fresh);

                var moved = new Dictionary<Object, Object>();
                for (var i = 0; i < _objects.Length; i++)
                {
                    moved[_objects[i]] = i == 0 ? _root : all[i].gameObject;
                    for (var k = 0; k < _parts[i].Length; k++)
                        if (!ReferenceEquals(_parts[i][k], null)) moved[_parts[i][k]] = i > 0 ? parts[i][k] : own.TryGetValue(parts[0][k], out var r) ? r : null;
                }
                Remember(_root);
                return moved;
            }

            static void Point(Component c, Dictionary<Object, Object> own)
            {
                using (var so = new SerializedObject(c))
                {
                    var changed = false;
                    var it = so.GetIterator();
                    for (var enter = true; it.Next(enter);)
                    {
                        enter = it.propertyType == SerializedPropertyType.Generic || it.propertyType == SerializedPropertyType.ManagedReference;
                        if (it.propertyType != SerializedPropertyType.ObjectReference || !(it.objectReferenceValue is Object o) || !o || !own.TryGetValue(o, out var now)) continue;
                        it.objectReferenceValue = now;
                        changed = true;
                    }
                    if (changed) so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            public void Dispose() { if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene); }
        }
    }
}
