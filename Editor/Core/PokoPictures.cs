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
    /// Pictures of an avatar and its optimized clone from the same places, for comparing them by eye. They are kept in the Library folder of the project,
    /// so nothing is added to the assets, and only as long as the files of the clone are there.
    /// </summary>
    internal static class PokoPictures
    {
        /// <summary>What can be seen: all of the front, the face, the clothes from the neck to the thighs, all of the back. The names are also the text keys of the user interface.</summary>
        public static readonly string[] Views = { "body", "face", "torso", "back" };
        const int Size = 1024;

        internal static string Home = PokoInfo.Library + "/pictures";

        static string PlaceOf(string folder) => Home + "/" + Path.GetFileName(folder);
        static string FileOf(string folder, int view, bool after) => PlaceOf(folder) + "/" + Views[view] + (after ? ".after.png" : ".before.png");

        /// <summary>There is at least one view. Clones of earlier versions do not have all of them.</summary>
        public static bool Has(string folder) => !string.IsNullOrEmpty(folder) && Views.Select((_, i) => i).Any(i => File.Exists(FileOf(folder, i, false)) && File.Exists(FileOf(folder, i, true)));

        // ---------------------------------------------------------------- taking

        /// <summary>Draws both as they are in their scene right now. Only reads from them. False when that was not possible.</summary>
        public static bool Take(GameObject source, PokoOptimizedAvatar clone)
        {
            if (!source || !clone || string.IsNullOrEmpty(clone.Folder)) return false;
            try
            {
                var views = Places(source);
                byte[][] before = Of(source, views), after = Of(clone.gameObject, views);
                Prune();
                Directory.CreateDirectory(PlaceOf(clone.Folder));
                for (var i = 0; i < Views.Length; i++) { File.WriteAllBytes(FileOf(clone.Folder, i, false), before[i]); File.WriteAllBytes(FileOf(clone.Folder, i, true), after[i]); }
                return true;
            }
            catch (Exception e)
            {
                // the clone itself is fine without pictures
                Debug.LogWarning("[" + PokoInfo.Title + "] No pictures: " + e);
                return false;
            }
            finally { Forget(); }
        }

        static byte[][] Of(GameObject avatar, (Vector3 at, float turn, float half)[] views) =>
            PokoLook.Portraits(avatar.transform, Seen(avatar), Size, views.Select(v => (v.at, Quaternion.Euler(0, v.turn, 0), PokoLook.DistanceFor(v.half))).ToArray());

        /// <summary>What is switched on. The avatar itself may be hidden, because one of the two usually is.</summary>
        internal static List<Renderer> Seen(GameObject avatar)
        {
            var root = avatar.transform;
            bool On(Transform t) { for (; t && t != root; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; }
            return avatar.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && On(r.transform) && !PokoStats.EditorOnly(r.transform, root)
                && (r is SkinnedMeshRenderer s ? s.sharedMesh : r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh)).ToList();
        }

        static (Vector3, float, float)[] Places(GameObject avatar)
        {
            Measure(avatar, out var feet, out var eyes);
            var size = Mathf.Max(.01f, eyes.y - feet.y);
            var middle = new Vector3(feet.x, feet.y + size * .56f, feet.z);
            return new[] { (middle, 180f, size * .68f), (eyes + Vector3.up * size * .02f, 180f, size * .2f), (new Vector3(feet.x, feet.y + size * .66f, feet.z), 180f, size * .3f), (middle, 0f, size * .68f) };
        }

        /// <summary>Where the feet and the eyes are, seen from the avatar. Its origin can also be at the hips. False when nothing tells it.</summary>
        internal static bool Measure(GameObject avatar, out Vector3 feet, out Vector3 eyes)
        {
            var root = avatar.transform; var back = Quaternion.Inverse(root.rotation);
            Vector3 Own(Vector3 p) => back * (p - root.position);
            var body = avatar.GetComponent<Animator>();
            Transform Bone(HumanBodyBones b) => body && body.isHuman ? body.GetBoneTransform(b) : null;
            Transform head = Bone(HumanBodyBones.Head), left = Bone(HumanBodyBones.LeftFoot), right = Bone(HumanBodyBones.RightFoot);
            if (head && left && right)
            {
                // the ankle is a little above the floor and the eyes a little above the neck
                Vector3 h = Own(head.position), l = Own(left.position), r = Own(right.position);
                float low = Mathf.Min(l.y, r.y), size = h.y - low;
                if (size > .01f) { feet = new Vector3((l.x + r.x) / 2, low - size * .06f, (l.z + r.z) / 2); eyes = new Vector3(h.x, h.y + size * .06f, h.z); return true; }
            }
            var seen = avatar.GetComponentsInChildren<Renderer>(!avatar.activeInHierarchy).Where(r => r.enabled && (r is SkinnedMeshRenderer || r is MeshRenderer) && r.bounds.size.y > 0).Select(r => r.bounds).ToArray();
            feet = Vector3.zero; eyes = new Vector3(0, 1.4f, 0);
            if (seen.Length == 0) return false;
            var all = seen[0]; foreach (var b in seen) all.Encapsulate(b);
            var center = Own(all.center);
            feet = new Vector3(center.x, center.y - all.extents.y, center.z);
            eyes = new Vector3(center.x, Mathf.Max(feet.y + .01f, feet.y + all.size.y * .92f), center.z);
            return true;
        }

        /// <summary>Pictures of clones whose files are gone.</summary>
        static void Prune()
        {
            if (!Directory.Exists(Home)) return;
            foreach (var d in Directory.GetDirectories(Home)) if (!PokoInfo.Places.Any(p => Directory.Exists(p + "/" + Path.GetFileName(d)))) Directory.Delete(d, true);
        }

        // ---------------------------------------------------------------- showing

        static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();

        [InitializeOnLoadMethod]
        static void Start() => AssemblyReloadEvents.beforeAssemblyReload += Forget;

        /// <summary>The picture, or null. The last few stay loaded, because the window is drawn all the time.</summary>
        public static Texture2D Get(string folder, int view, bool after)
        {
            var file = FileOf(folder, view, after);
            if (Loaded.TryGetValue(file, out var t) && t) return t;
            if (Loaded.Count >= Views.Length * 4) Forget();
            byte[] bytes;
            try { bytes = File.ReadAllBytes(file); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
            t = new Texture2D(2, 2, TextureFormat.RGB24, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            if (!t.LoadImage(bytes, true))
            {
                // a damaged file: without it the window offers to take the pictures again
                Object.DestroyImmediate(t);
                try { File.Delete(file); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                return null;
            }
            return Loaded[file] = t;
        }

        internal static void Forget()
        {
            foreach (var t in Loaded.Values) if (t) Object.DestroyImmediate(t);
            Loaded.Clear();
        }
    }
}
