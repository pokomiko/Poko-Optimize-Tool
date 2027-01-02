using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// The VRChat SDK counts the PhysBones of the avatar in the scene, before anything is optimized, and refuses to build when there are more
    /// than 256. With "Apply on Upload" most of them would be merged during that build. So the merging is tried on a hidden copy, and the SDK is
    /// told to leave out exactly those components that will be gone. The finished avatar is counted again before it is uploaded.
    /// </summary>
    internal static class PokoUploadCount
    {
        /// <summary>The SDK does not build an avatar with more PhysBones, or with more colliders for them.</summary>
        public const int Most = 256;

        public sealed class Plan
        {
            public int Before, After, CollidersBefore, CollidersAfter;
            public bool Fits => After <= Most && CollidersAfter <= Most;
            internal string Key, Options;
            /// <summary>The avatar has changed since, and as soon as it stays the same for a moment there will be a new plan.</summary>
            public bool Waits { get; internal set; }
            internal string Seen;
            internal double Looked, Pause;
            internal readonly HashSet<int> Gone = new HashSet<int>();
        }

        static readonly Dictionary<int, Plan> Plans = new Dictionary<int, Plan>();
        static readonly Dictionary<int, double> Checked = new Dictionary<int, double>();
        static bool _working;
        /// <summary>Set while the panel counts an avatar for itself, see <see cref="Of"/>.</summary>
        public static bool Calm;
        /// <summary>A new plan while it is checked with the SDK.</summary>
        static Plan _trial;

        [InitializeOnLoadMethod]
        static void Install()
        {
            // other tools use the same place, so theirs is asked as well
            var others = AvatarPerformance.ShouldIgnoreComponent;
            AvatarPerformance.ShouldIgnoreComponent = c => (others?.Invoke(c) ?? false) || WillBeGone(c);
        }

        /// <summary>The numbers that decide whether the SDK builds the avatar, counted by the SDK itself.</summary>
        public static void Count(GameObject avatar, out int bones, out int colliders)
        {
            var stats = new AvatarPerformanceStats(false);
            AvatarPerformance.CalculatePerformanceStats(avatar.name, avatar, stats, false);
            bones = stats.physBone?.componentCount ?? 0;
            colliders = stats.physBone?.colliderCount ?? 0;
        }

        static bool WillBeGone(Component c)
        {
            if (!(c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase)) return false;
            if (_working) return _trial != null && _trial.Gone.Contains(c.GetInstanceID());
            var avatar = c.GetComponentInParent<VRCAvatarDescriptor>(true);
            var plan = avatar ? Of(avatar.gameObject, Calm) : null;
            return plan != null && plan.Gone.Contains(c.GetInstanceID());
        }

        /// <summary>What will be left of the PhysBones after the next upload. Null when nothing is optimized during the upload.</summary>
        /// <param name="calm">For showing it while someone works on the avatar: gives the last plan until the avatar has stayed the same for a moment.</param>
        public static Plan Of(GameObject avatar, bool calm = false)
        {
            if (_working || EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.IsPersistent(avatar)) return null;
            if (!avatar.TryGetComponent<PokoOptimizedAvatar>(out var c) || c.IsClone || c.Settings.Mode != PokoMode.ApplyOnUpload) return null;
            var o = c.Settings.Copy().Options;
            if (!(o.MergePhysBones || o.RemoveUnusedPhysBones || o.RemoveUnusedObjects)) return null;
            var id = avatar.GetInstanceID(); var now = EditorApplication.timeSinceStartup;
            Plans.TryGetValue(id, out var plan);
            var options = JsonUtility.ToJson(o) + c.Settings.Excluded.Count + c.Settings.ReplaceOthers;
            // the SDK asks for every single component
            if (plan != null && plan.Options == options && Checked.TryGetValue(id, out var last) && now - last < 1) return plan;
            if (calm && plan != null && plan.Options == options && now - plan.Looked < 1) return plan;
            var key = options + Key(avatar, c.Settings);
            if (calm && plan != null && plan.Options == options && plan.Key != key && (plan.Seen != key || now < plan.Pause))
            {
                // the SDK must not get this one, so it is not marked as checked
                plan.Seen = key; plan.Looked = now; plan.Waits = true;
                return plan;
            }
            if (plan == null || plan.Key != key)
            {
                Plans[id] = plan = Make(avatar, key); plan.Options = options;
                // on a large avatar this takes long, so there it is not done as often
                var end = EditorApplication.timeSinceStartup;
                plan.Pause = end + (end - now) * 10;
            }
            plan.Waits = false;
            Checked[id] = EditorApplication.timeSinceStartup;
            return plan;
        }

        /// <summary>Controllers and clips in components of other tools. Looking for them takes a while, so they are remembered until one of these components changes.</summary>
        static readonly Dictionary<int, (string key, HashSet<RuntimeAnimatorController> controllers, HashSet<AnimationClip> clips)> Brought = new Dictionary<int, (string, HashSet<RuntimeAnimatorController>, HashSet<AnimationClip>)>();

        static string Key(GameObject avatar, PokoSettings s)
        {
            StringBuilder key = new StringBuilder(), tools = new StringBuilder();
            foreach (var g in s.Excluded) if (g) key.Append('|').Append(g.GetInstanceID());
            void Note(StringBuilder to, Object o) => to.Append('|').Append(o ? o.GetInstanceID() : 0).Append(':').Append(o ? EditorUtility.GetDirtyCount(o) : 0);
            void Changed(Object o) => Note(key, o);
            void Plays(RuntimeAnimatorController c) { Changed(c); if (c) foreach (var clip in c.animationClips) Changed(clip); }
            foreach (var c in avatar.GetComponentsInChildren<Component>(true))
            {
                // one that is switched off can be removed, and its bones with it
                if (c is Renderer r) key.Append(r.enabled ? '+' : '-');
                if (c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase) key.Append('|').Append(c.GetInstanceID()).Append(':').Append(EditorUtility.GetDirtyCount(c)).Append(PokoStats.EditorOnly(c.transform, avatar.transform) ? "-" : "+").Append(c.transform.parent ? c.transform.parent.GetInstanceID() : 0);
                // a menu of another tool can need a PhysBone, and a mesh can move with it. The settings of this tool are in the key already
                else if (c is MonoBehaviour && !(c is PokoOptimizedAvatar) || c is Animator) Note(tools, c);
                else if (c is SkinnedMeshRenderer skin) Changed(skin.sharedMesh);
            }
            // what an animation changes has to stay
            if (avatar.TryGetComponent<VRCAvatarDescriptor>(out var d))
                foreach (var layers in new[] { d.baseAnimationLayers, d.specialAnimationLayers })
                    foreach (var l in layers ?? new VRCAvatarDescriptor.CustomAnimLayer[0])
                    {
                        if (l.animatorController) Plays(l.animatorController);
                    }
            // Merge Animator, Full Controller and the like
            var id = avatar.GetInstanceID(); var now = tools.ToString();
            if (!Brought.TryGetValue(id, out var brought) || brought.key != now)
            {
                Brought[id] = brought = (now, new HashSet<RuntimeAnimatorController>(), new HashSet<AnimationClip>());
                PokoClips.Brought(avatar, brought.clips, brought.controllers);
            }
            foreach (var c in brought.controllers) Plays(c);
            foreach (var clip in brought.clips) Changed(clip);
            key.Append(now).Append('|');
            // what is switched off can be removed or stays alone
            foreach (var t in avatar.GetComponentsInChildren<Transform>(true)) key.Append(t.gameObject.activeSelf ? '1' : '0');
            return key.Append('|').Append(avatar.GetComponentsInChildren<Renderer>(true).Length).ToString();
        }

        static Component[] Counted(GameObject root) =>
            root.GetComponentsInChildren<Component>(true).Where(c => (c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase) && !PokoStats.EditorOnly(c.transform, root.transform)).ToArray();

        static Plan Make(GameObject avatar, string key)
        {
            var plan = new Plan { Key = key };
            var here = Counted(avatar);
            _working = true;
            // when the SDK itself can not count, the next question has to be answered again
            try { Count(avatar, out plan.Before, out plan.CollidersBefore); }
            catch { _working = false; throw; }
            plan.After = plan.Before; plan.CollidersAfter = plan.CollidersBefore;
            var scene = EditorSceneManager.NewPreviewScene();
            var store = PokoStore.InBuild(o => { }, null);
            try
            {
                // switched off, so that no script of another tool wakes up on the copy
                var holder = EditorUtility.CreateGameObjectWithHideFlags("Poko", HideFlags.HideAndDontSave);
                holder.SetActive(false);
                SceneManager.MoveGameObjectToScene(holder, scene);
                var copy = Object.Instantiate(avatar, holder.transform);
                copy.name = avatar.name;
                var there = Counted(copy);
                if (there.Length != here.Length) return plan;
                var own = copy.GetComponent<PokoOptimizedAvatar>();
                var copied = own.Settings.Copy();
                Object.DestroyImmediate(own);
                PokoOutfits.Lift(copy);
                // the upload leaves these alone as well, see PokoOthers.Replace
                PokoOthers.Respect(copy, copied);
                new PokoOptimizer(copy, copied, new PokoReport(), store).PhysBonesOnly();

                foreach (var bones in new[] { true, false })
                {
                    var gone = Enumerable.Range(0, here.Length).Where(i => here[i] is VRCPhysBoneBase == bones && !there[i]).Select(i => here[i].GetInstanceID()).ToList();
                    // every group gets a new component, so one of its old ones still counts
                    var made = Counted(copy).Count(c => c is VRCPhysBoneBase == bones && Array.IndexOf(there, c) < 0);
                    gone.RemoveRange(0, Mathf.Min(made, gone.Count));
                    plan.Gone.UnionWith(gone);
                }
                _trial = plan;
                Count(avatar, out plan.After, out plan.CollidersAfter);
            }
            catch (Exception e)
            {
                // without a sure result the SDK counts everything, as it would without this tool
                plan.Gone.Clear();
                plan.After = plan.Before; plan.CollidersAfter = plan.CollidersBefore;
                Debug.LogWarning($"[{PokoInfo.Title}] The PhysBones could not be counted in advance: {e}");
            }
            finally
            {
                store.Abandon();
                EditorSceneManager.ClosePreviewScene(scene);
                _trial = null;
                _working = false;
            }
            return plan;
        }
    }
}
