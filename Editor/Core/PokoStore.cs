using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Keeps everything the tool makes in memory while it works. Only what the finished avatar really uses is stored at the end,
    /// so no half finished file is left behind.
    /// </summary>
    internal sealed class PokoStore
    {
        readonly HashSet<Object> _made = new HashSet<Object>();
        /// <summary>What <see cref="Finish"/> has kept. The avatar uses it now, so a step that fails later must not take it away.</summary>
        readonly HashSet<Object> _done = new HashSet<Object>();
        readonly HashSet<string> _names = new HashSet<string>();
        readonly Action<Object> _save;
        /// <summary>Where a build keeps its files. PCSS for VRC finds the converted copy of a material by its path, so every material needs a file of its own.</summary>
        readonly string _materials;
        /// <summary>Folder of a clone. Null while uploading, then the build stores the objects itself.</summary>
        public readonly string Folder;

        PokoStore(string folder, Action<Object> save, string materials) { Folder = folder; _save = save; _materials = materials; }

        /// <param name="save">Stores one object with the build.</param>
        /// <param name="container">Any file of the build. New materials are placed beside it.</param>
        public static PokoStore InBuild(Action<Object> save, Object container)
        {
            var path = container ? AssetDatabase.GetAssetPath(container) : "";
            return new PokoStore(null, save, path.Length > 0 ? Path.GetDirectoryName(path).Replace('\\', '/') : null);
        }

        public static PokoStore InFolder(string folder) => new PokoStore(folder, null, null);

        public bool Made(Object o) => o && _made.Contains(o);
        public IEnumerable<Texture2D> Textures => _done.Concat(_made).OfType<Texture2D>().Where(t => t);

        static readonly HashSet<int> Pictures = new HashSet<int>();
        /// <summary>True for a texture that this tool has made, also in an earlier step of the same build or for a clone.</summary>
        public static bool IsOurs(Texture t) => Pictures.Contains(t.GetInstanceID()) || PokoInfo.PlaceOf(AssetDatabase.GetAssetPath(t)) != null;

        public T Add<T>(T o, string name) where T : Object
        {
            o.name = Unique(name);
            _made.Add(o);
            if (o is Texture) Pictures.Add(o.GetInstanceID());
            return o;
        }

        /// <summary>For parts of an animator: they keep their name because the animator window and other tools show it.</summary>
        public T AddPart<T>(T o) where T : Object { _made.Add(o); return o; }

        /// <summary>Forgets something that turned out not to be needed.</summary>
        public void Drop(Object o)
        {
            if (!_made.Remove(o) || !o || EditorUtility.IsPersistent(o)) return;
            _names.Remove(o.name.ToLowerInvariant());
            Object.DestroyImmediate(o);
        }

        string Unique(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Trim(' ', '.', '-');
            if (name.Length == 0) name = "Object";
            if (name.Length > 60) name = name.Substring(0, 60);
            var n = name;
            for (var i = 2; !_names.Add(n.ToLowerInvariant()); i++) n = name + "_" + i;
            return n;
        }

        /// <summary>Stores what the avatar uses and forgets the rest.</summary>
        public void Finish(GameObject root)
        {
            Keep(root);
            _done.UnionWith(_made);
            _made.Clear();
        }

        void Keep(GameObject root)
        {
            var used = Used(root);
            foreach (var o in _made.Where(o => o && !used.Contains(o)).ToArray())
            {
                _made.Remove(o);
                if (!EditorUtility.IsPersistent(o)) Object.DestroyImmediate(o);
            }
            var kept = _made.Where(o => o && !EditorUtility.IsPersistent(o)).OrderBy(o => o.GetType().Name).ThenBy(o => o.name, StringComparer.Ordinal).ToArray();
            if (Folder == null)
            {
                // a material file can only point to textures that are stored already, and a clip to such materials
                Together(kept.Where(o => o is Mesh || o is Texture), _save);
                Together(kept.OfType<Material>(), m =>
                {
                    if (_materials == null || Loose(m)) _save(m);
                    else AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(_materials + "/" + m.name + ".mat"));
                });
                Together(kept.Where(o => !(o is Mesh || o is Texture || o is Material)), _save);
                return;
            }
            // it stays in the scene, next to the textures it needs
            kept = kept.Where(o => !(o is Material m && Loose(m))).ToArray();
            if (kept.Length == 0) return;
            // an upload may have nothing to keep, so its folder is only made now
            PokoPreview.EnsureFolder(Folder);
            var containers = new List<Object>();
            Together(new[] { ("Meshes", kept.Where(o => o is Mesh)), ("Textures", kept.Where(o => o is Texture)), ("Animator", kept.Where(o => !(o is Mesh || o is Texture || o is Material))) }, g =>
            {
                var items = g.Item2.ToArray();
                if (items.Length == 0) return;
                var container = ScriptableObject.CreateInstance<PokoAssets>();
                AssetDatabase.CreateAsset(container, AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + g.Item1 + ".asset"));
                foreach (var o in items) AssetDatabase.AddObjectToAsset(o, container);
                containers.Add(container);
            });
            Together(kept.OfType<Material>(), m => AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + m.name + ".mat")));
            // only our own files: writing down everything the user has changed in the project would take time, and it is not for us to decide
            foreach (var o in containers.Concat(kept.OfType<Material>())) AssetDatabase.SaveAssetIfDirty(o);
        }

        /// <summary>True for a material with a texture that is no file and not made here. A material file would lose that texture.</summary>
        bool Loose(Material m) => m.GetTexturePropertyNames().Any(n => m.GetTexture(n) is Texture t && t && !_made.Contains(t) && !_done.Contains(t) && !EditorUtility.IsPersistent(t));

        /// <summary>Unity needs much less time for many files when it imports them in one go.</summary>
        static void Together<T>(IEnumerable<T> items, Action<T> store)
        {
            AssetDatabase.StartAssetEditing();
            try { foreach (var o in items) store(o); }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        /// <summary>Removes everything that was not finished, after an error. New work can be stored afterwards.</summary>
        public void Abandon()
        {
            foreach (var o in _made) if (o && !EditorUtility.IsPersistent(o)) Object.DestroyImmediate(o);
            _made.Clear();
            _names.Clear();
            foreach (var o in _done) if (o) _names.Add(o.name.ToLowerInvariant());
        }

        /// <summary>Everything of ours that the avatar can reach. Unity only lists stored files as dependencies, so this looks for itself.</summary>
        HashSet<Object> Used(GameObject root)
        {
            var used = new HashSet<Object>();
            var todo = new Stack<Object>();
            void Take(Object o)
            {
                if (!o || !_made.Contains(o) || !used.Add(o)) return;
                if (o is AnimationClip clip)
                    foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip)) foreach (var k in AnimationUtility.GetObjectReferenceCurve(clip, b)) Take(k.value);
                else if (!(o is Mesh || o is Texture)) todo.Push(o);
            }
            foreach (var c in root.GetComponentsInChildren<Component>(true))
                if (c is SkinnedMeshRenderer s) { Take(s.sharedMesh); foreach (var m in s.sharedMaterials) Take(m); }
                else if (c is Renderer r) foreach (var m in r.sharedMaterials) Take(m);
                else if (c is MeshFilter f) Take(f.sharedMesh);
                else if (c && !(c is Transform)) todo.Push(c);
            while (todo.Count > 0)
                using (var so = new SerializedObject(todo.Pop()))
                {
                    var it = so.GetIterator();
                    for (var enter = true; it.Next(enter);)
                    {
                        enter = it.propertyType == SerializedPropertyType.Generic;
                        if (it.propertyType == SerializedPropertyType.ObjectReference) Take(it.objectReferenceValue);
                    }
                }
            return used;
        }
    }
}
