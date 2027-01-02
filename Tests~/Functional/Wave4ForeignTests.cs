using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using jp.lilxyzw.lilycalinventory.runtime;
using nadena.dev.modular_avatar.core;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>Other optimizers and setup tools on the avatar, and the parts of the panel and the upload around them.</summary>
    [TestGroup("Other tools 2")]
    public sealed class Wave4ForeignTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static object Call(Type type, string method, params object[] args) => type.GetMethod(method, Hidden).Invoke(null, args);

        /// <summary>An empty project on the disk.</summary>
        static void Project(Action test)
        {
            var back = Directory.GetCurrentDirectory();
            var at = Path.Combine(Path.GetTempPath(), "poko-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(at + "/Assets");
            Directory.SetCurrentDirectory(at);
            try { AssetDatabase.Links = new Dictionary<string, string[]>(); test(); }
            finally
            {
                AssetDatabase.Links = null;
                EditorApplication.isPlayingOrWillChangePlaymode = false;
                Directory.SetCurrentDirectory(back);
                Directory.Delete(at, true);
            }
        }

        /// <summary>The matcap of these is switched off.</summary>
        static Material Dress(string color)
        {
            var m = TestAvatar.Material(color, TestAvatar.Texture(color), TestAvatar.LilToon);
            m.SetTexture("_MatCapTex", TestAvatar.Texture("matcap"));
            return m;
        }
        static bool HasMatCap(Material m) => m.GetTexture("_MatCapTex");

        static AnimationClip Puts(string path, Material m)
        {
            var clip = new AnimationClip { name = "puts " + m.name };
            AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding { path = path, type = typeof(SkinnedMeshRenderer), propertyName = "m_Materials.Array.data[0]", isPPtrCurve = true }, new[] { new ObjectReferenceKeyframe { value = m } });
            return clip;
        }

        static void Only(PokoSettings s, params string[] options)
        {
            s.Preset = PokoPreset.Custom;
            // there is no graphics card
            s.CheckLook = false;
            s.Options = new PokoOptions();
            foreach (var name in options) typeof(PokoOptions).GetField(name).SetValue(s.Options, true);
        }

        [Test("The colors of a menu are also cleaned when another optimizer is on the avatar, because that one does not")]
        public void CleansColorsBesideOthers()
        {
            foreach (var other in new[] { typeof(TraceAndOptimize), typeof(d4rkAvatarOptimizer) })
            {
                var a = new TestAvatar();
                Material red = Dress("red"), blue = Dress("blue");
                a.Skinned("Dress", red);
                a.Toggle("Color", Puts("Dress", red), Puts("Dress", blue));
                a.Root.AddComponent(other);
                a.Baked("RemoveUnusedTextures");
                var now = a.NowFx.animationClips.Distinct().SelectMany(c => AnimationUtility.GetObjectReferenceCurveBindings(c).SelectMany(b => AnimationUtility.GetObjectReferenceCurve(c, b))).Select(k => (Material)k.value).ToArray();
                Assert.AreEqual("red blue", string.Join(" ", now.Select(m => m.GetTexture("_MainTex").name)), other.Name + ": the colors");
                Assert.AreEqual(0, now.Count(HasMatCap), other.Name + ": matcaps that nobody sees");
            }
        }

        [Test("A color in a component list that is not worn yet counts as a user of its textures, one that is worn can change")]
        public void KnowsColorsInLists()
        {
            var a = new TestAvatar();
            Material red = Dress("red"), blue = Dress("blue");
            var dress = a.Skinned("Dress", red);
            TestAvatar.Bone("Menu", a.Root.transform).gameObject.AddComponent<ItemToggler>().parameter.materialReplacers = new[] { new MaterialReplacer { renderer = dress, replaceTo = new[] { blue } }, new MaterialReplacer { renderer = dress, replaceTo = new[] { red } } };
            a.Run(o =>
            {
                o.Outfit();
                PokoFormats.Materials(o, out var locked);
                Assert.IsTrue(locked.Contains(blue), "what both share has to wait for the finished avatar");
                Assert.IsFalse(locked.Contains(red), "the worn one does not wait");
            }, "RemoveUnusedTextures");
            Assert.IsFalse(HasMatCap(dress.sharedMaterial), "the worn one is done");
        }

        [Test("A material that a setup component has put on for good is finished in the last stage")]
        public void CleansMaterialsThatHadToWait() => Project(() =>
        {
            foreach (var how in new[] { "worn", "clone", "excluded", "still named", "never named" })
            {
                var a = new TestAvatar();
                Material red = Dress("red"), blue = Dress("blue");
                var dress = a.Skinned("Dress", red);
                var tool = TestAvatar.Bone("Setup", a.Root.transform).gameObject.AddComponent<ModularAvatarMaterialSetter>();
                if (how != "never named") tool.material = blue;
                var c = a.Root.AddComponent<PokoOptimizedAvatar>();
                Only(c.Settings, "RemoveUnusedTextures");
                c.IsClone = how == "clone";
                if (how == "excluded") c.Settings.Excluded.Add(dress.gameObject);
                var store = PokoStore.InBuild(_ => { }, null);
                PokoUpload.Outfit(a.Root, store);
                if (how != "still named") Object.DestroyImmediate(tool);
                dress.sharedMaterial = blue;
                PokoUpload.Baked(a.Root, store);
                Assert.AreEqual(how != "worn" && how != "clone", HasMatCap(dress.sharedMaterial), how);
                Assert.IsTrue(HasMatCap(blue), how + ": the file stays as it was");
            }
        });

        /// <summary>A controller that can not be read at the moment.</summary>
        sealed class BrokenController : RuntimeAnimatorController
        {
            public bool Broken = true;
            public override AnimationClip[] animationClips => Broken ? throw new InvalidOperationException("no clips today") : new AnimationClip[0];
        }

        [Test("A clone whose materials can not be looked through is uploaded all the same, and only what had to wait stays as it is")]
        public void UploadsClonesThatCanNotBeRead() => Project(() =>
        {
            foreach (var broken in new[] { false, true })
            {
                var a = new TestAvatar();
                Material red = Dress("red"), blue = Dress("blue");
                var dress = a.Skinned("Dress", red);
                var tool = TestAvatar.Bone("Setup", a.Root.transform).gameObject.AddComponent<ModularAvatarMaterialSetter>();
                tool.material = blue;
                var controller = new BrokenController { Broken = broken };
                TestAvatar.Bone("Toy", a.Root.transform).gameObject.AddComponent<Animator>().runtimeAnimatorController = controller;
                var c = a.Root.AddComponent<PokoOptimizedAvatar>();
                Only(c.Settings, "RemoveUnusedTextures");
                c.IsClone = true;
                var store = PokoStore.InBuild(_ => { }, null);
                PokoUpload.Outfit(a.Root, store);
                Object.DestroyImmediate(tool);
                dress.sharedMaterial = blue;
                controller.Broken = false;
                PokoUpload.Baked(a.Root, store);
                Assert.AreEqual(broken, HasMatCap(dress.sharedMaterial), "waited, broken " + broken);
                var report = PokoReport.Load(PokoUpload.ReportPath(a.Root.name));
                Assert.AreEqual("", report.Error, "error, broken " + broken);
                Assert.AreEqual(broken, report.DebugLines.Any(l => l.Contains("no clips today")), "the reason is in the report, broken " + broken);
            }
        });

        [Test("ReplaceOthers: textures in the excluded folders of Avatar Compressor are kept")]
        public void KeepsExcludedFolders()
        {
            var a = new TestAvatar();
            Texture2D logo = TestAvatar.Texture("logo"), other = TestAvatar.Texture("other"), swapped = TestAvatar.Texture("swapped"), unsaved = TestAvatar.Texture("unsaved");
            logo.Stored = other.Stored = swapped.Stored = true;
            a.Skinned("Shirt", TestAvatar.Material("One", logo), TestAvatar.Material("Two", other), TestAvatar.Material("Three", unsaved));
            a.AddLayer("Color", new UnityEditor.Animations.AnimatorState { name = "On", motion = Puts("Shirt", TestAvatar.Material("Four", swapped)) });
            var lac = a.Root.AddComponent<TextureCompressor>();
            string Start(Texture2D t) => AssetDatabase.GetAssetPath(t).Replace(".asset", "");
            lac.ExcludedPaths.AddRange(new[] { Start(logo), "", " ", Start(swapped), Start(other).ToUpperInvariant() });
            a.Settings.Options.FitTextures = true;
            PokoOthers.Respect(a.Root, a.Settings);
            Assert.AreEqual(0, a.Settings.KeptTextures.Count, "the other tool stays and does it itself");
            a.Settings.ReplaceOthers = true;
            PokoOthers.Replace(a.Root, a.Settings);
            Assert.AreEqual("logo swapped", string.Join(" ", a.Settings.KeptTextures.Select(t => t.name).OrderBy(n => n)), "kept textures");
        }

        [Test("ReplaceOthers: a clone leaves alone what was excluded in the other tools, and its stored settings stay those of the user")]
        public void ClonesKeepExclusionsOfOthers() => Project(() =>
        {
            foreach (var on in new[] { true, false })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Red")); a.Skinned("Shoes", TestAvatar.Material("Blue"));
                var d4rk = a.Root.AddComponent<d4rkAvatarOptimizer>();
                // the object itself is left alone anyway, because a component names it
                var feet = TestAvatar.Bone("Feet", a.Root.transform);
                foreach (var n in new[] { "Shirt", "Shoes" }) a.Find(n).SetParent(feet, false);
                d4rk.ExcludeTransforms.Add(feet);
                Only(a.Settings, "MergeMeshes", "MergeToggleLayers");
                a.Settings.ReplaceOthers = on;
                var clone = PokoPreview.Create(a.Root, a.Settings, out var report);
                Assert.AreEqual("", report.Error ?? "", "error");
                Assert.AreEqual(on ? 2 : 1, clone.GetComponentsInChildren<Renderer>(true).Length, "renderers, " + (on ? "replaced" : "left to it"));
                Assert.AreEqual(PokoPreview.Choices(a.Settings), PokoPreview.Choices(clone.Settings), "nothing looks changed");
                Assert.AreEqual(0, clone.Settings.Excluded.Count, "stored exclusions");
                Assert.IsTrue(clone.GetComponent<d4rkAvatarOptimizer>().settings.ApplyOnUpload, "the other tool is only switched off while uploading");
            }
        });

        [Test("ReplaceOthers: a single outfit leaves alone what was excluded in the other tools")]
        public void OutfitsKeepExclusionsOfOthers() => Project(() =>
        {
            foreach (var on in new[] { true, false })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Red")); a.Skinned("Shoes", TestAvatar.Material("Blue"));
                var d4rk = a.Root.AddComponent<d4rkAvatarOptimizer>();
                var outfit = TestAvatar.Bone("Outfit", a.Root.transform); var feet = TestAvatar.Bone("Feet", outfit);
                foreach (var n in new[] { "Shirt", "Shoes" }) a.Find(n).SetParent(feet, false);
                d4rk.ExcludeTransforms.Add(feet); d4rk.ExcludeTransforms.Add(TestAvatar.Bone("Elsewhere", a.Root.transform));
                Only(a.Settings, "MergeMeshes", "MergeToggleLayers");
                a.Settings.ReplaceOthers = on;
                var clone = PokoOutfits.Create(outfit.gameObject, null, a.Settings, out var report);
                Assert.AreEqual("", report.Error ?? "", "error");
                Assert.AreEqual(on ? 2 : 1, clone.GetComponentsInChildren<Renderer>(true).Length, "renderers, " + (on ? "replaced" : "left to it"));
                Assert.IsFalse(report.Lines.Any(l => l.Args.Contains("Elsewhere")), "the report is about the outfit");
                Assert.AreEqual(0, a.Settings.Excluded.Count, "settings of the user");
            }
        });

        [Test("ReplaceOthers: the forecast of the PhysBones knows what the other tool was told to leave alone")]
        public void ForecastKnowsExclusionsOfOthers()
        {
            var counts = new List<int>();
            // the SDK asks the tool which ones will be gone
            Call(typeof(PokoUploadCount), "Install");
            try
            {
                foreach (var on in new[] { false, true })
                {
                    var a = new TestAvatar();
                    var clothes = TestAvatar.Bone("Clothes", a.Hips);
                    var skirt = TestAvatar.Bone("Skirt", clothes);
                    var bones = new List<Transform>();
                    foreach (var side in new[] { "Left", "Right" }) { var chain = TestAvatar.Chain(side, skirt, 3, side == "Left" ? 1 : 2); TestAvatar.PhysBone(chain[0]); bones.AddRange(chain); }
                    a.Skinned("Mesh", a.Root.transform, bones.ToArray(), TestAvatar.Material("Red"));
                    a.Root.AddComponent<d4rkAvatarOptimizer>().ExcludeTransforms.Add(clothes);
                    var c = a.Root.AddComponent<PokoOptimizedAvatar>();
                    Only(c.Settings, "MergePhysBones", "MergeMeshes", "MergeToggleLayers");
                    PokoUploadCount.Of(a.Root);
                    c.Settings.ReplaceOthers = on;
                    var plan = PokoUploadCount.Of(a.Root);
                    Assert.AreEqual(2, plan.Before, "now");
                    counts.Add(plan.After);
                }
            }
            finally { VRC.SDKBase.Validation.Performance.AvatarPerformance.ShouldIgnoreComponent = null; }
            Assert.AreEqual("1 2", string.Join(" ", counts), "after the upload, also when the option was only changed now");
        }

        [Test("d4rkAvatarOptimizer on an object that is switched off does nothing, so its steps are done here")]
        public void SeesSwitchedOffTools()
        {
            foreach (var (which, count) in new[] { ("object", 1), ("parent", 1), ("avatar", 2), ("none", 2) })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Red")); a.Skinned("Shoes", TestAvatar.Material("Blue"));
                a.ToggleObject("Outfit", "Shirt", "Shoes");
                a.Settings.Options.MergeMeshes = a.Settings.Options.MergeToggleLayers = true;
                var parent = TestAvatar.Bone("Tools", a.Root.transform); var at = TestAvatar.Bone("Optimizer", parent);
                at.gameObject.AddComponent<d4rkAvatarOptimizer>();
                if (which == "object") at.gameObject.SetActive(false); else if (which == "parent") parent.gameObject.SetActive(false); else if (which == "avatar") a.Root.SetActive(false);
                Assert.AreEqual(count == 2, (bool)Call(typeof(PokoBench), "RunsLate", a.Root), which + ": the Benchmark says that something is missing");
                Assert.AreEqual(count - 1, PokoOthers.Find(a.Root).Count, which + ": found");
                a.Root.SetActive(true);
                if (which == "avatar") continue;
                a.Baked();
                Assert.AreEqual(count, a.Count<Renderer>(), which + ": renderers");
            }
        }

        [Test("When the other tool has its FX step switched off, the layers stay and the report says why")]
        public void SaysThatLayersStay()
        {
            foreach (var (d4rk, aao, key) in new[] { (false, (bool?)null, "log.fxOff"), (true, null, "log.fxOther"), (false, false, "log.fxOff"), (false, true, "log.fxOther") })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Red")); a.Skinned("Shoes", TestAvatar.Material("Blue"));
                a.ToggleObject("A", "Shirt"); a.ToggleObject("B", "Shoes");
                a.Root.AddComponent<d4rkAvatarOptimizer>().settings.OptimizeFXLayer = d4rk;
                if (aao != null) a.Root.AddComponent<TraceAndOptimize>().optimizeAnimator = aao.Value;
                var before = a.LayerNames;
                a.Baked("MergeToggleLayers");
                Assert.SequenceEqual(before, a.LayerNames, "layers");
                Assert.AreEqual(key, a.Report.Lines.Select(l => l.Key).Single(k => k.StartsWith("log.fxO")), d4rk + " " + aao);
            }
        }

        [Test("A clone that is a prefab file or the root in Prefab Mode can not be taken away")]
        public void KeepsClonesInPrefabs()
        {
            string Stays(PokoOptimizedAvatar c) => (string)Call(typeof(PokoPanel), "Stays", c);
            var clone = new TestAvatar().Root.AddComponent<PokoOptimizedAvatar>();
            Assert.IsNull(Stays(clone), "in the scene");
            try
            {
                PrefabStageUtility.Current = new PrefabStage { prefabContentsRoot = clone.gameObject };
                Assert.AreEqual("ui.revertMode", Stays(clone), "the root in Prefab Mode");
                PrefabStageUtility.Current.prefabContentsRoot = new GameObject("Other");
                Assert.IsNull(Stays(clone), "another prefab is open");
            }
            finally { PrefabStageUtility.Current = null; }
            clone.Stored = true;
            Assert.AreEqual("ui.prefabFile", Stays(clone), "a file");
        }

        [Test("Without NDMF the avatars of Play Mode keep their files until it ends")]
        public void KeepsFilesOfTheFirstAvatarInPlayMode() => Project(() =>
        {
            TestAvatar Start(bool play)
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Red")); a.Skinned("Shoes", TestAvatar.Material("Blue"));
                var c = a.Root.AddComponent<PokoOptimizedAvatar>();
                Only(c.Settings, "MergeMeshes");
                c.Settings.InPlayMode = play;
                Assert.IsTrue(new PokoUploadOutfit().OnPreprocessAvatar(a.Root) && new PokoUploadBaked().OnPreprocessAvatar(a.Root), "it works");
                return a;
            }
            bool Whole(TestAvatar a) => ((SkinnedMeshRenderer)a.Only).sharedMesh;
            Call(typeof(PokoUploadOutfit), "Watch");
            EditorApplication.isPlayingOrWillChangePlaymode = true;
            TestAvatar first = Start(true), second = Start(true);
            Assert.IsTrue(Whole(first), "the mesh of the first one");
            Assert.IsTrue(Whole(second), "the mesh of the second one");
            EditorApplication.isPlayingOrWillChangePlaymode = false;
            EditorApplication.Change(PlayModeStateChange.EnteredEditMode);
            Assert.IsFalse(Directory.Exists(PokoUploadOutfit.Folder), "after Play Mode");
            // uploads come one by one
            first = Start(false); Start(false);
            Assert.IsFalse(Whole(first), "the next upload cleans up");
            new PokoUploadBaked().OnPostprocessAvatar();
            Assert.IsFalse(Directory.Exists(PokoUploadOutfit.Folder), "after an upload");
        });

        [Test("Whether a benchmark belongs to this avatar is asked once a second, and at once for another avatar or result")]
        public void AsksSeldomForTheNumberOfAnAvatar()
        {
            GameObject one = new GameObject("Bench"), two = new GameObject("Bench");
            void Store(GameObject g) => Call(typeof(PokoBench), "Remember", g, new PokoBenchResult { Error = "x" });
            int Asks(Action what) { var before = GlobalObjectId.Asked; what(); return GlobalObjectId.Asked - before; }
            GlobalObjectId.Saved = true;
            try
            {
                Store(one);
                Assert.AreEqual(1, Asks(() => { for (var i = 0; i < 10; i++) Assert.IsTrue(PokoBench.Of(one) != null, "its own"); }), "ten events");
                Assert.IsNull(PokoBench.Of(two), "another avatar with this name");
                Assert.IsTrue(PokoBench.Of(one) != null, "back again");
                Store(two);
                Assert.IsNull(PokoBench.Of(one), "the result is now the one of the other avatar");
                Assert.IsTrue(PokoBench.Of(two) != null, "and it is known at once");
                EditorApplication.Later += 2;
                Event.current = new Event { type = EventType.Repaint };
                Assert.AreEqual(0, Asks(() => PokoBench.Of(two)), "one frame shows the same");
                Event.current.type = EventType.Layout;
                Assert.AreEqual(1, Asks(() => PokoBench.Of(two)), "a moment later");
            }
            finally { GlobalObjectId.Saved = false; EditorApplication.Later = 0; Event.current = null; }
        }

        [Test("The vertices that shapes move are counted right in a mesh of any size")]
        public void CountsMovedVertices()
        {
            foreach (var size in new[] { 1, 8191, 8192, 8193, 30000 })
            {
                var mesh = new Mesh();
                mesh.SetVertices(new List<Vector3>(new Vector3[size]));
                Vector3[] p = new Vector3[size], n = new Vector3[size], t = new Vector3[size];
                for (var i = 0; i < size; i++) { if (i % 3 == 0) p[i].x = 1; if (i % 5 == 0) n[i].y = -1; if (i == size - 1) t[i].z = .5f; }
                mesh.AddBlendShapeFrame("one", 100, p, n, t);
                mesh.AddBlendShapeFrame("two", 100, p, new Vector3[size], new Vector3[size]);
                long both = Enumerable.Range(0, size).Count(i => i % 3 == 0 || i % 5 == 0 || i == size - 1), moved = Enumerable.Range(0, size).Count(i => i % 3 == 0);
                Assert.AreEqual(both + moved, PokoSize.MovedVertices(mesh), size + " vertices");
            }
        }
    }
}
