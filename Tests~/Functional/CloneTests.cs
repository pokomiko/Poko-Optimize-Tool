using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Dynamics.PhysBone.Components;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>The buttons of the window from start to end: a clone, a single outfit, an upload without NDMF. The original must be what it was after every one of them.</summary>
    [TestGroup("Clones and uploads")]
    public sealed class CloneTests
    {
        static Material Red => TestAvatar.Material("Red");

        /// <summary>Everything that is stored of an avatar and of what it uses.</summary>
        static string All(GameObject root) => string.Join("\n", EditorUtility.CollectDependencies(new Object[] { root }).Where(o => !(o is Shader)).Select(o => o.GetType().Name + " " + o.name + " " + PokoFields.Text(o) + (o is Texture2D t && t.HasPixels ? t.Raw.Aggregate(7, (h, b) => unchecked(h * 31 + b)).ToString() : "")).OrderBy(x => x, StringComparer.Ordinal));

        /// <summary>An avatar with something to do for every step, whose files count as those of a project.</summary>
        static Studio Dressed(out SkinnedMeshRenderer coat)
        {
            var s = new Studio(); var a = s.A;
            coat = s.Cloth("Coat", 0, .1f, Studio.Lil("Coat", Studio.Picture("coat", 128, Studio.Soft(128, 180, 60, 60), TextureFormat.DXT5))); s.Cloth("Shirt", .2f, .1f, Studio.Lil("Shirt", Studio.Picture("shirt", 128, Studio.Checker(16, Studio.C(40, 60, 200), Studio.C(70, 100, 230)))));
            TestAvatar.Shape(coat, "Unused", Vector3.up); TestAvatar.Bone("Leftover", a.Chest); s.Cloth("Hat", .4f, .05f, Studio.Lil("Hat", Studio.Picture("hat", 64, Studio.Soft(64, 90, 90, 90)))); a.ToggleObject("Hat", "Hat"); a.Looks.Clear();
            a.Descriptor.customizeAnimationLayers = true;
            foreach (var o in EditorUtility.CollectDependencies(new Object[] { a.Root }).Where(o => !(o is GameObject || o is Component))) o.Stored = true;
            return s;
        }
        static PokoSettings Settings(PokoPreset p = PokoPreset.Medium) => new PokoSettings { Preset = p, Options = PokoOptions.For(p) };
        static Transform Inside(Object o, string name) => (o is Component c ? c.gameObject : (GameObject)o).GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        static string Files() => !Directory.Exists(PokoInfo.Generated) ? "" : string.Join("\n", Directory.GetFiles(PokoInfo.Generated, "*", SearchOption.AllDirectories));

        [Test("A clone stands beside its original, has its files and its report, and every preset leaves the original as it was")]
        public void MakesClones() => SafetyTests.Project(new string[0], links =>
        {
            foreach (var p in new[] { PokoPreset.Low, PokoPreset.Medium, PokoPreset.High })
            {
                var s = Dressed(out var coat); var was = All(s.A.Root); var settings = Settings(p); settings.Excluded.Add(s.A.Find("Shirt").gameObject);
                var clone = PokoPreview.Create(s.A.Root, settings, out var report);
                Assert.AreEqual("", report.Error, p + ": error"); Assert.AreEqual(was, All(s.A.Root), p + ": the original");
                Assert.AreEqual("Avatar" + PokoInfo.CloneSuffix, clone.name, "name"); Assert.AreEqual(s.A.Root, clone.Source, "source"); Assert.IsTrue(clone.IsClone && Directory.Exists(clone.Folder), "folder");
                Assert.AreEqual("Shirt", clone.Settings.Excluded.Single().name, "what is excluded"); Assert.IsTrue(clone.Settings.Excluded[0].transform.IsChildOf(clone.transform), "is the one of the clone");
                Assert.AreEqual(s.Textures().First(t => t.name == "shirt"), clone.transform.Cast<Transform>().First(t => t.name == "Shirt").GetComponent<Renderer>().sharedMaterial.GetTexture("_MainTex"), "the excluded texture");
                Assert.IsNull(Inside(clone, "Leftover"), "the spare bone is gone"); Assert.AreEqual(report.After.Triangles, PokoPreview.Report(clone).After.Triangles, "the stored report");
                Assert.SequenceEqual(new[] { clone }, PokoPreview.Clones(s.A.Root), "found again");
                // the next one gets another name, and takes the place of the first
                var next = PokoPreview.Create(s.A.Root, settings, out _); Assert.AreEqual("Avatar" + PokoInfo.CloneSuffix + " 2", next.name, "a second one"); PokoPreview.Replace(new[] { clone }, next); Assert.IsFalse((bool)clone, "the first is gone"); Assert.AreEqual("Avatar" + PokoInfo.CloneSuffix, next.name, "its name is free again");
                PokoPreview.Show(s.A.Root, false); Assert.IsFalse(PokoPreview.IsShown(s.A.Root), "hidden");
                PokoPreview.Revert(s.A.Root); Assert.AreEqual(0, PokoPreview.Clones(s.A.Root).Length, "clones after Revert"); Assert.IsTrue(PokoPreview.IsShown(s.A.Root), "the original is seen again"); Assert.AreEqual("", Files(), "files after Revert"); Assert.AreEqual(was, All(s.A.Root), p + ": the original after Revert");
            }
        });

        [Test("A clone that can not be made leaves nothing behind, and the report says why")]
        public void CleansUpAfterErrors() => SafetyTests.Project(new string[0], links =>
        {
            var s = Dressed(out var coat); var was = All(s.A.Root); var count = SceneManager.Roots.Count;
            PokoOptimizer.Failing = step => throw new InvalidOperationException("no step works"); Debug.Expected = new List<Exception>();
            try { Assert.IsNull(PokoPreview.Create(s.A.Root, Settings(), out var report), "clone"); Assert.AreEqual("no step works", report.Error, "error"); } finally { PokoOptimizer.Failing = null; }
            Assert.AreEqual(was, All(s.A.Root), "the original"); Assert.AreEqual(count, SceneManager.Roots.Count, "objects in the scene"); Assert.AreEqual("", Files(), "files");
        });

        [Test("An excluded object that was deleted, and one of another avatar, do not stop the tool")]
        public void TakesDeletedExclusions() => SafetyTests.Project(new string[0], links =>
        {
            var s = Dressed(out var coat); var settings = Settings(PokoPreset.Low); var gone = new GameObject("Gone"); settings.Excluded.AddRange(new[] { gone, null, new GameObject("Other") }); Object.DestroyImmediate(gone); settings.KeptTextures.Add(null);
            var clone = PokoPreview.Create(s.A.Root, settings, out var report); Assert.AreEqual("", report.Error, "error"); Assert.AreEqual(0, clone.Settings.Excluded.Count, "excluded on the clone");
            Assert.AreEqual(PokoPreview.Choices(Settings(PokoPreset.Low)), PokoPreview.Choices(new PokoSettings { Preset = PokoPreset.Low, Options = PokoOptions.For(PokoPreset.Low), Excluded = new List<GameObject> { null } }), "the same choice");
        });

        [Test("The choices of two settings differ when an object or a texture was exchanged for another one")]
        public void ComparesChoices()
        {
            var s = new Studio(false); var a = s.A; GameObject x = TestAvatar.Bone("X", a.Root.transform).gameObject, y = TestAvatar.Bone("Y", a.Root.transform).gameObject;
            string With(params GameObject[] g) { var o = Settings(); o.Excluded.AddRange(g); return PokoPreview.Choices(o); }
            Assert.AreNotEqual(With(x), With(y), "another object"); Assert.AreEqual(With(x, y), With(y, x, x), "the order does not matter");
            string Keep(params Texture2D[] t) { var o = Settings(); o.KeptTextures.AddRange(t); return PokoPreview.Choices(o); }
            Assert.AreNotEqual(Keep(TestAvatar.Texture("a")), Keep(TestAvatar.Texture("b")), "another texture"); var r = Settings(); r.ReplaceOthers = true; Assert.AreNotEqual(With(), PokoPreview.Choices(r), "Replace other optimizers");
        }

        // ---------------------------------------------------------------- single outfits

        static (Studio s, GameObject outfit) Outfit()
        {
            var s = Dressed(out _); var g = TestAvatar.Bone("Dress", s.A.Root.transform).gameObject; var bones = TestAvatar.Chain("Skirt", TestAvatar.Bone("DressHips", g.transform), 3);
            var r = s.A.Skinned("Long", g.transform, bones.Take(2).ToArray(), Studio.Lil("Long", Studio.Picture("long", 128, Studio.Soft(128, 200, 180, 90), TextureFormat.DXT5))); r.rootBone = s.A.Hips; s.A.Skinned("Lace", g.transform, bones.Take(2).ToArray(), Studio.Lil("Lace", Studio.Picture("lace", 128, Studio.Soft(128, 90, 180, 200), TextureFormat.DXT5)));
            TestAvatar.PhysBone(bones[0]).colliders.Add(s.A.Hips.gameObject.AddComponent<VRCPhysBoneCollider>());
            foreach (var o in EditorUtility.CollectDependencies(new Object[] { s.A.Root }).Where(o => !(o is GameObject || o is Component))) o.Stored = true;
            return (s, g);
        }

        [Test("A single outfit: its copy uses the bones and colliders of the real avatar, and everything else stays as it was")]
        public void CopiesOutfits() => SafetyTests.Project(new string[0], links =>
        {
            var (s, outfit) = Outfit(); var was = All(s.A.Root);
            Assert.AreEqual("Dress", string.Join(",", PokoOutfits.Of(s.A.Root).Select(t => t.name)), "outfits of the avatar"); Assert.IsNull(PokoOutfits.Problem(outfit), "problem"); Assert.AreEqual(s.A.Root, PokoOutfits.AvatarOf(outfit), "its avatar");
            var copy = PokoOutfits.Create(outfit, null, Settings(), out var report);
            Assert.AreEqual("", report.Error, "error"); Assert.AreEqual("Dress" + PokoInfo.CloneSuffix, copy.name, "name"); Assert.AreEqual(outfit.transform.GetSiblingIndex() + 1, copy.transform.GetSiblingIndex(), "place");
            Assert.AreEqual(1, copy.GetComponentsInChildren<Renderer>(true).Length, "its two meshes became one"); Assert.IsTrue(copy.GetComponentsInChildren<SkinnedMeshRenderer>(true).All(r => r.rootBone == s.A.Hips && r.bones.All(b => b && b.IsChildOf(s.A.Root.transform))), "bones are real ones");
            Assert.AreEqual(s.A.Hips.GetComponent<VRCPhysBoneCollider>(), copy.GetComponentInChildren<VRCPhysBone>(true).colliders.Single(), "collider"); Assert.AreEqual(report.Before.Meshes, PokoOutfits.Report(copy).Before.Meshes, "the stored report"); Assert.IsTrue(copy.Textures.Count > 0, "its finished textures are known");
            // the avatar uses them as finished ones
            var clone = PokoPreview.Create(s.A.Root, Settings(), out var all); Assert.AreEqual("", all.Error, "a clone of the avatar with it"); Assert.AreEqual(1, clone.GetComponentsInChildren<PokoOptimizedOutfit>(true).Length, "the mark is back on the clone"); PokoPreview.Remove(clone);
            var next = PokoOutfits.Create(outfit, null, Settings(), out _); PokoOutfits.Replace(new[] { copy }, next); Assert.IsFalse((bool)copy, "replaced"); Assert.AreEqual("Dress" + PokoInfo.CloneSuffix, next.name, "its name");
            PokoOutfits.Remove(next); Assert.AreEqual("", Files(), "files"); Assert.AreEqual(was, All(s.A.Root), "the avatar");
        });

        [Test("A single outfit from a prefab file, with and without an avatar")]
        public void CopiesOutfitFiles() => SafetyTests.Project(new string[0], links =>
        {
            foreach (var on in new[] { true, false })
            {
                var (s, outfit) = Outfit(); outfit.transform.SetParent(null, true); outfit.Stored = true; SceneManager.Roots.Remove(outfit); outfit.GetComponentInChildren<VRCPhysBone>().colliders.Clear(); foreach (var r in outfit.GetComponentsInChildren<SkinnedMeshRenderer>()) r.rootBone = r.bones[0];
                var copy = PokoOutfits.Create(outfit, on ? s.A.Root : null, Settings(), out var report);
                Assert.AreEqual("", report.Error, "error"); Assert.IsTrue(report.Lines.Any(l => l.Key == "log.outfit.careful"), "nothing is removed that a menu could need"); Assert.AreEqual(on ? s.A.Root.transform : null, copy.transform.parent, "place"); Assert.IsTrue((bool)outfit, "the file");
            }
        });

        [Test("What is no outfit says why")]
        public void RefusesOutfits()
        {
            var (s, outfit) = Outfit(); var a = s.A; Assert.AreEqual("ui.outfit.isAvatar", PokoOutfits.Problem(a.Root), "the avatar"); Assert.AreEqual("ui.outfit.empty", PokoOutfits.Problem(a.Find("Leftover").gameObject), "without meshes");
            a.Descriptor.VisemeSkinnedMesh = (SkinnedMeshRenderer)a.Find("Long").GetComponent<Renderer>(); Assert.AreEqual("ui.outfit.isBody", PokoOutfits.Problem(outfit), "with the face"); a.Descriptor.VisemeSkinnedMesh = null;
            EditorApplication.isPlayingOrWillChangePlaymode = true; try { Assert.AreEqual("ui.playMode", PokoOutfits.Problem(outfit), "Play Mode"); } finally { EditorApplication.isPlayingOrWillChangePlaymode = false; }
            // an object that only sorts others is looked into
            var group = TestAvatar.Bone("--- Outfits ---", a.Root.transform); outfit.transform.SetParent(group, true); var second = TestAvatar.Bone("Coat2", group); a.Skinned("M", second, new[] { a.Hips }, Red);
            Assert.AreEqual("Dress,Coat2", string.Join(",", PokoOutfits.Of(a.Root).Select(t => t.name)), "in a group");
        }

        // ---------------------------------------------------------------- uploads

        [Test("An upload without NDMF runs both stages through the SDK, leaves a report and no files")]
        public void UploadsWithoutNdmf() => SafetyTests.Project(new string[0], links =>
        {
            foreach (var clone in new[] { false, true })
            {
                var s = Dressed(out var coat); var a = s.A; var source = a.Root; GameObject up;
                if (clone) { up = PokoPreview.Create(a.Root, Settings(), out var _).gameObject; } else { a.Root.AddComponent<PokoOptimizedAvatar>().Settings = Settings(); ((PokoOptimizedAvatar)a.Root.GetComponent<PokoOptimizedAvatar>()).Settings.Mode = PokoMode.ApplyOnUpload; up = a.Root; }
                var built = Object.Instantiate(up); built.name = up.name + "(Clone)";
                PokoUploadOutfit first = new PokoUploadOutfit(); PokoUploadBaked last = new PokoUploadBaked();
                Assert.IsTrue(first.callbackOrder < last.callbackOrder, "order"); Assert.IsTrue(first.OnPreprocessAvatar(built), "first stage"); Assert.IsNull(built.GetComponent<PokoOptimizedAvatar>(), "the component is gone"); Assert.IsTrue(last.OnPreprocessAvatar(built), "last stage");
                Assert.AreEqual(2, built.GetComponentsInChildren<Renderer>(true).Length, "coat and shirt are one mesh, the hat has a switch"); Assert.IsNull(Inside(built, "Leftover"), "spare bone");
                var report = PokoUpload.LastOf(source) ?? PokoReport.Load(PokoUpload.ReportPath(source.name)); Assert.IsNotNull(report, "report, clone " + clone); Assert.AreEqual("", report.Error, "error"); Assert.IsTrue(report.Seconds > 0, "time");
                last.OnPostprocessAvatar(); Assert.IsFalse(Directory.Exists(PokoInfo.Generated + "/_Upload"), "files of the upload");
            }
        });

        [Test("An avatar without the component is uploaded as it is, and nothing is written for it")]
        public void LeavesOtherUploadsAlone() => SafetyTests.Project(new string[0], links =>
        {
            var s = Dressed(out var coat); var was = All(s.A.Root);
            Assert.IsTrue(new PokoUploadOutfit().OnPreprocessAvatar(s.A.Root) && new PokoUploadBaked().OnPreprocessAvatar(s.A.Root), "the upload goes on"); Assert.AreEqual(was, All(s.A.Root), "the avatar"); Assert.IsFalse(Directory.Exists(PokoInfo.Generated), "a folder");
        });

        [Test("An upload that fails stops, and its report says why")]
        public void StopsBrokenUploads() => SafetyTests.Project(new string[0], links =>
        {
            var s = Dressed(out var coat); var c = s.A.Root.AddComponent<PokoOptimizedAvatar>(); c.Settings = Settings(); c.Settings.Mode = PokoMode.ApplyOnUpload;
            PokoOptimizer.Failing = step => throw new InvalidOperationException("no step works"); Debug.Expected = new List<Exception>();
            try { Assert.IsFalse(new PokoUploadOutfit().OnPreprocessAvatar(s.A.Root), "the SDK is told to stop"); } finally { PokoOptimizer.Failing = null; }
            Assert.AreEqual("no step works", PokoReport.Load(PokoUpload.ReportPath("Avatar")).Error, "error in the report"); Assert.IsTrue(new PokoUploadBaked().OnPreprocessAvatar(s.A.Root), "nothing more is done with it");
        });

        [Test("Two avatars with one name do not show each other's upload")]
        public void KeepsUploadsApart() => SafetyTests.Project(new string[0], links =>
        {
            GlobalObjectId.Saved = true;
            try
            {
                var s = Dressed(out var coat); var other = Object.Instantiate(s.A.Root); other.name = "Avatar"; new PokoReport { Avatar = "Avatar", Id = PokoSize.IdOf(s.A.Root) }.Save(PokoUpload.ReportPath("Avatar"));
                Assert.IsNotNull(PokoUpload.LastOf(s.A.Root), "its own"); Assert.IsNull(PokoUpload.LastOf(other), "the one of the other");
            }
            finally { GlobalObjectId.Saved = false; }
        });

        // ---------------------------------------------------------------- pictures

        [Test("The pictures before and after are taken from the same places, kept as long as the clone, and a broken file is taken again")]
        public void TakesPictures() => SafetyTests.Project(new string[0], links =>
        {
            var home = PokoPictures.Home; PokoPictures.Home = "Library/pictures";
            try
            {
                var s = Dressed(out var coat); var was = All(s.A.Root); var clone = PokoPreview.Create(s.A.Root, Settings(PokoPreset.Low), out var _); var hidden = s.Cloth("Hidden", .6f, .1f, Studio.Lil("x")); hidden.gameObject.SetActive(false);
                Assert.IsFalse(PokoPictures.Has(clone.Folder), "before"); Assert.IsTrue(PokoPictures.Take(s.A.Root, clone), "taken"); Assert.IsTrue(PokoPictures.Has(clone.Folder), "there");
                if (Environment.GetEnvironmentVariable("POKO_SHOW") is string show) foreach (var f in Directory.GetFiles(PokoPictures.Home, "*.png", SearchOption.AllDirectories)) File.Copy(f, show + "/" + Path.GetFileName(f), true);
                for (var v = 0; v < PokoPictures.Views.Length; v++)
                {
                    Color32[] a = PokoPictures.Get(clone.Folder, v, false).GetPixels32(), b = PokoPictures.Get(clone.Folder, v, true).GetPixels32();
                    Assert.IsTrue(a.Distinct().Count() > 3, PokoPictures.Views[v] + " shows something"); Assert.IsLess(1, a.Zip(b, (x, y) => (double)Math.Abs(x.r - y.r) + Math.Abs(x.g - y.g)).Average(), PokoPictures.Views[v] + ": both look the same");
                }
                Assert.AreEqual("Coat,Shirt,Hat", string.Join(",", PokoPictures.Seen(s.A.Root).Select(r => r.name)), "what is hidden is not in them");
                PokoPictures.Forget(); var file = Directory.GetFiles(PokoPictures.Home, "*.png", SearchOption.AllDirectories)[0]; File.WriteAllText(file, "broken"); int There() { var n = PokoPictures.Views.Length; return Enumerable.Range(0, n * 2).Count(i => PokoPictures.Get(clone.Folder, i % n, i >= n)); }
                Assert.AreEqual(PokoPictures.Views.Length * 2 - 1, There(), "a broken one is not shown"); Assert.IsFalse(File.Exists(file), "a broken one is gone"); Assert.IsTrue(PokoPictures.Has(clone.Folder), "the other views are still there");
                foreach (var f in Directory.GetFiles(PokoPictures.Home, "*.after.png", SearchOption.AllDirectories)) File.Delete(f); Assert.IsFalse(PokoPictures.Has(clone.Folder), "only from before"); Assert.IsTrue(PokoPictures.Take(s.A.Root, clone), "again"); Assert.AreEqual(PokoPictures.Views.Length * 2, There(), "all are back");
                Assert.IsFalse(PokoPictures.Take(null, clone), "without the original"); var folder = clone.Folder; PokoPreview.Remove(clone); var next = PokoPreview.Create(s.A.Root, Settings(PokoPreset.Low), out var _); PokoPictures.Take(s.A.Root, next); Assert.IsFalse(Directory.Exists(PokoPictures.Home + "/" + Path.GetFileName(folder)), "those of the clone that is gone");
            }
            finally { PokoPictures.Forget(); PokoPictures.Home = home; }
        });

        // ---------------------------------------------------------------- news

        [Test("A newer version is shown until the user hides it, and the next one is shown again")]
        public void TellsAboutNewVersions()
        {
            void Know(string version) { EditorPrefs.Kept.Clear(); EditorPrefs.SetString("PokoOptimizedTool.Latest", version); Again(); }
            void Again() => typeof(PokoUpdate).GetField("_known", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, false);
            try
            {
                Know("99.1.0"); Assert.AreEqual("99.1.0", PokoUpdate.Newer, "newer"); PokoUpdate.Hide(); Assert.IsNull(PokoUpdate.Newer, "hidden"); EditorPrefs.SetString("PokoOptimizedTool.Latest", "99.2.0"); Again(); Assert.AreEqual("99.2.0", PokoUpdate.Newer, "the next one");
                Know(PokoInfo.Version); Assert.IsNull(PokoUpdate.Newer, "this one"); Know("0.9.0"); Assert.IsNull(PokoUpdate.Newer, "an older one"); Know("nonsense"); Assert.IsNull(PokoUpdate.Newer, "nonsense"); PokoUpdate.Open(); PokoUpdate.Check();
            }
            finally { Know(""); }
        }
    }
}
