using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Dynamics.PhysBone.Components;
using Object = UnityEngine.Object;

namespace VRC.Core { public sealed class PipelineManager : MonoBehaviour { public string blueprintId = ""; } }

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>Nothing of the user may be lost: objects beside the avatar, clones, their files and their IDs.</summary>
    [TestGroup("Safety")]
    public sealed class SafetyTests
    {
        static readonly string Place = PokoInfo.Generated;

        /// <summary>A project on the disk with one folder of files for every name.</summary>
        internal static void Project(string[] names, Action<Dictionary<string, string[]>> test)
        {
            var back = Directory.GetCurrentDirectory();
            var at = Path.Combine(Path.GetTempPath(), "poko-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(at + "/Assets");
            Directory.SetCurrentDirectory(at);
            try
            {
                AssetDatabase.Links = new Dictionary<string, string[]>();
                AssetDatabase.Deleted.Clear(); AssetDatabase.Trash.Clear();
                foreach (var n in names) { Directory.CreateDirectory(Folder(n)); File.WriteAllText(Folder(n) + "/Mesh.asset", ""); }
                test(AssetDatabase.Links);
            }
            finally
            {
                AssetDatabase.Links = null;
                EditorApplication.isPlayingOrWillChangePlaymode = false;
                SessionState.SetString("PokoOptimizedTool.GivenUp", "");
                Directory.SetCurrentDirectory(back);
                Directory.Delete(at, true);
            }
        }

        static string Folder(string name) => Place + "/" + name + "_20260101_120000";
        static void Write(string path) { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, ""); }

        static PokoOptimizedAvatar Clone(GameObject source, string name, string id = "")
        {
            var g = new GameObject(name + PokoInfo.CloneSuffix);
            g.AddComponent<VRC.Core.PipelineManager>().blueprintId = id;
            var c = g.AddComponent<PokoOptimizedAvatar>();
            c.IsClone = true; c.Source = source; c.Folder = Folder(name);
            return c;
        }

        [Test("The _end bones of something else in the scene stay, also when a PhysBone of the avatar points there")]
        public void KeepsBonesOutsideOfTheAvatar()
        {
            foreach (var inside in new[] { true, false })
            {
                var a = new TestAvatar();
                var other = new GameObject("Other");
                var hair = TestAvatar.Chain("Hair", inside ? a.Chest : other.transform, 4);
                a.Skinned("Mesh", a.Root.transform, hair.Take(3).ToArray(), TestAvatar.Material("Red"));
                var p = a.Root.AddComponent<VRCPhysBone>();
                p.rootTransform = hair[0];
                a.Outfit("RemoveEndBones");
                Assert.AreEqual(!inside, (bool)hair[3], inside ? "a bone of the avatar is replaced" : "the bone of the other object stays");
            }
        }

        [Test("Files of a clone stay until the scene is saved without it, and then go into the recycle bin")]
        public void KeepsFilesOfTheSavedScene() => Project(new[] { "Old" }, links =>
        {
            var source = new TestAvatar().Root;
            SceneManager.Roots.RemoveAll(g => g != source);
            Write("Assets/Scene.unity");
            links["Assets/Scene.unity"] = new[] { Folder("Old") + "/Mesh.asset" };
            PokoPreview.Remove(Clone(source, "Old"));
            Assert.IsTrue(Directory.Exists(Folder("Old")), "after \"Don't Save\" the scene still has the clone");
            links["Assets/Scene.unity"] = new string[0];
            typeof(PokoFiles).GetMethod("Watch", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
            EditorSceneManager.Save();
            EditorApplication.delayCall();
            EditorApplication.delayCall = null;
            Assert.AreEqual(Folder("Old"), string.Join("|", AssetDatabase.Trash), "nothing uses it any more");
            Assert.AreEqual(0, AssetDatabase.Deleted.Count, "nothing is deleted for good");
            var back = Clone(source, "Old");
            Undo.undoRedoPerformed();
            Assert.IsFalse((bool)back, "Undo does not bring back a clone without its files");
        });

        [Test("A prefab the user has put into the folder of a clone keeps the folder")]
        public void KeepsFolderWithPrefab() => Project(new[] { "Old", "Plain" }, links =>
        {
            var source = new TestAvatar().Root;
            Write(Folder("Old") + "/Mine.prefab");
            links[Folder("Old") + "/Mine.prefab"] = new[] { Folder("Old") + "/Mesh.asset" };
            PokoPreview.Remove(Clone(source, "Old"));
            PokoPreview.Remove(Clone(source, "Plain"));
            Assert.AreEqual(Folder("Plain"), string.Join("|", AssetDatabase.Trash), "only the folder without a prefab goes");
        });

        [Test("In Play Mode no files go, because the clone comes back")]
        public void KeepsFilesInPlayMode() => Project(new[] { "Old" }, links =>
        {
            var source = new TestAvatar().Root;
            EditorApplication.isPlayingOrWillChangePlaymode = true;
            PokoPreview.Remove(Clone(source, "Old"));
            Assert.IsTrue(Directory.Exists(Folder("Old")), "its files are still there");
        });

        [Test("A new clone keeps the ID its uploaded predecessor got, but never the one of the original")]
        public void KeepsTheUploadId() => Project(new string[0], links =>
        {
            foreach (var (original, old, expected) in new[] { ("", "avtr_clone", "avtr_clone"), ("avtr_original", "avtr_clone", "avtr_clone"), ("avtr_original", "avtr_original", "") })
            {
                var source = new TestAvatar().Root;
                source.AddComponent<VRC.Core.PipelineManager>().blueprintId = original;
                var before = Clone(source, "Old", old);
                var now = Clone(source, "New");
                PokoPreview.Replace(new[] { before }, now);
                Assert.AreEqual(expected, now.GetComponent<VRC.Core.PipelineManager>().blueprintId, original + " / " + old);
                Assert.IsFalse((bool)before, "the old one is replaced");
            }
        });

        [Test("A new copy of an outfit from a file does not take the place of copies on other avatars")]
        public void KeepsCopiesOfOtherAvatars()
        {
            var a = new TestAvatar().Root;
            var b = new GameObject("Second");
            var file = new GameObject("Outfit") { Stored = true };
            PokoOptimizedOutfit On(GameObject avatar)
            {
                var g = new GameObject("Outfit" + PokoInfo.CloneSuffix);
                g.transform.SetParent(avatar.transform, false);
                var c = g.AddComponent<PokoOptimizedOutfit>();
                c.Source = file;
                return c;
            }
            b.AddComponent<VRC.SDK3.Avatars.Components.VRCAvatarDescriptor>();
            var onA = On(a); On(b);
            Assert.AreEqual(2, PokoOutfits.Clones(file).Length, "both copies are known");
            Assert.AreEqual(onA, PokoOutfits.Clones(file, a).Single(), "only the one on this avatar is replaced");
            Assert.AreEqual(0, PokoOutfits.Clones(file, null).Length, "without an avatar the new one is placed beside them, and both stay");
        }
    }
}
