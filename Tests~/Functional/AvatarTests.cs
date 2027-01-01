using System;
using System.Linq;
using System.Reflection;
using PokoOptimizedTool.OfflineTests;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace SomebodysTool { public sealed class Setup : MonoBehaviour { } }

namespace PokoOptimizedTool.FunctionalTests
{
    [TestGroup("Animator")]
    public sealed class AnimatorTests
    {
        static TestAvatar TwoToggles()
        {
            var a = new TestAvatar();
            a.Settings.KeepMmd = false;
            foreach (var name in new[] { "Shirt", "Shoes" }) a.Skinned(name, TestAvatar.Material(name));
            a.ToggleObject("A", "Shirt");
            a.ToggleObject("B", "Shoes");
            a.Looks.Add(new System.Collections.Generic.Dictionary<string, float> { ["A"] = 1, ["B"] = 1 });
            return a;
        }

        [Test("MergeToggleLayers: toggles become one layer that shows the same in every combination")]
        public void MergeToggleLayers()
        {
            var a = TwoToggles();
            a.Baked("MergeToggleLayers");
            Assert.SequenceEqual(new[] { "Base", PokoInfo.Title }, a.LayerNames, "layers");
            Assert.IsTrue(a.NowFx.parameters.All(p => p.type == AnimatorControllerParameterType.Float), "a blend tree needs numbers");
            a.Expect("log.toggleLayers", "2");
        }

        [Test("MergeToggleLayers: off, a slow transition and a property of two layers keep the layers")]
        public void KeepsToggleLayers()
        {
            foreach (var why in new[] { "off", "slow", "shared" })
            {
                var a = TwoToggles();
                if (why == "slow") a.Fx.layers[1].stateMachine.states[0].state.transitions[0].duration = 2;
                if (why == "shared") { a = new TestAvatar(); a.Settings.KeepMmd = false; a.Skinned("Shirt", TestAvatar.Material("Shirt")); a.ToggleObject("A", "Shirt"); a.ToggleObject("B", "Shirt"); }
                a.Baked(why == "off" ? new string[0] : new[] { "MergeToggleLayers" });
                Assert.SequenceEqual(new[] { "Base", "A", "B" }, a.LayerNames, why);
            }
        }

        [Test("MergeToggleLayers: a clip that relied on write defaults gets the value of the avatar")]
        public void FillsInWriteDefaults()
        {
            var a = new TestAvatar();
            a.Settings.KeepMmd = false;
            foreach (var name in new[] { "Shirt", "Shoes" })
            {
                a.Skinned(name, TestAvatar.Material(name));
                a.Toggle(name, TestAvatar.Clip(name + " off"), TestAvatar.Clip(name + " on", (name, typeof(GameObject), "m_IsActive", 0)));
            }
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", "2");
        }

        [Test("RemoveUselessLayers: layers and curves without effect go, also parameters that nothing reads")]
        public void RemoveUselessLayers()
        {
            foreach (var on in new[] { true, false })
            {
                var a = TwoToggles();
                a.AddLayer("Empty");
                a.ToggleObject("Gone", "Deleted");
                a.AddParameter("Unread");
                a.Baked(on ? new[] { "RemoveUselessLayers" } : new string[0]);
                Assert.SequenceEqual(on ? new[] { "Base", "A", "B" } : new[] { "Base", "A", "B", "Empty", "Gone" }, a.LayerNames, "layers");
                a.Expect("log.uselessLayers", on ? "2" : null);
                a.Expect("log.parameters", on ? "2" : null);
            }
        }

        [Test("RemoveUselessLayers: a dead curve goes while the rest of its clip stays")]
        public void RemovesDeadCurves()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", TestAvatar.Material("Shirt"));
            a.ToggleObject("A", "Shirt", "Deleted");
            a.Baked("RemoveUselessLayers");
            a.Expect("log.deadCurves", "2");
            Assert.IsTrue(a.NowFx.animationClips.SelectMany(UnityEditor.AnimationUtility.GetCurveBindings).All(b => b.path == "Shirt"), "only curves for the shirt");
        }

        [Test("KeepMmd keeps the first three layers in place")]
        public void KeepsMmdLayers()
        {
            foreach (var keep in new[] { true, false })
            {
                var a = new TestAvatar();
                a.Settings.KeepMmd = keep;
                foreach (var name in new[] { "Left", "Right", "Extra" }) a.AddLayer(name);
                a.Baked("RemoveUselessLayers");
                Assert.SequenceEqual(keep ? new[] { "Base", "Left", "Right" } : new[] { "Base" }, a.LayerNames, "layers");
            }
        }
    }

    [TestGroup("Avatar")]
    public sealed class AvatarTests
    {
        /// <summary>A bit of everything.</summary>
        static TestAvatar Dressed()
        {
            var a = new TestAvatar();
            var shared = TestAvatar.Texture("cloth");
            TestAvatar.Shape(a.Skinned("Body", TestAvatar.Material("Skin", TestAvatar.Texture("skin"))), "Unused", Vector3.up);
            a.Skinned("Shirt", TestAvatar.Material("Cloth", shared), TestAvatar.Material("Cloth copy", shared));
            var ribbons = new[] { .2f, .3f }.Select((x, i) => TestAvatar.Chain("Ribbon" + i, a.Chest, 3, x)).ToArray();
            a.Skinned("Skirt", a.Root.transform, ribbons.SelectMany(r => r).ToArray(), TestAvatar.Material("Silk", TestAvatar.Texture("silk")));
            foreach (var r in ribbons) { TestAvatar.PhysBone(r[0]); TestAvatar.Bone("End", r[2]); }
            TestAvatar.Static("Hat", a.Root.transform, TestAvatar.Material("Felt"));
            TestAvatar.Bone("Leftover", a.Chest);
            a.AddLayer("Empty 1");
            a.AddLayer("Empty 2");
            a.ToggleObject("Skirt", "Skirt");
            a.ToggleObject("Hat", "Hat");
            return a;
        }

        [Test("RemoveUnusedObjects: hidden, empty and switched off things go")]
        public void RemoveUnusedObjects()
        {
            foreach (var on in new[] { true, false })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Shirt"));
                a.Skinned("Hidden", TestAvatar.Material("Hidden")).gameObject.SetActive(false);
                a.Skinned("Toggled", TestAvatar.Material("Toggled")).gameObject.SetActive(false);
                a.ToggleObject("Toggled", "Toggled");
                TestAvatar.Static("Disabled", a.Root.transform, TestAvatar.Material("Disabled")).enabled = false;
                TestAvatar.Bone("Empty", a.Root.transform);
                a.Outfit(on ? new[] { "RemoveUnusedObjects" } : new string[0]);
                foreach (var name in new[] { "Hidden", "Disabled", "Empty" }) Assert.AreEqual(on, !a.Find(name), name + " is gone");
                Assert.IsTrue(a.Find("Toggled") && a.Find("Shirt"), "what can be seen stays");
                a.Expect("log.hidden", on ? "Hidden" : null);
                a.Expect("log.renderers", on ? "1" : null);
            }
        }

        [Test("An excluded object stays exactly as it is")]
        public void LeavesExcludedObjects()
        {
            var a = Dressed();
            a.Settings.Options = PokoOptions.For(PokoPreset.High);
            var body = a.Find("Body").GetComponent<SkinnedMeshRenderer>();
            var was = PokoFields.Text(body);
            a.Settings.Excluded.Add(body.gameObject);
            a.Outfit();
            Assert.AreEqual(was, PokoFields.Text(body), "renderer");
            a.Expect("log.keep", "Body @why.excluded");
        }

        [Test("Objects of a tool that is not known stay")]
        public void LeavesForeignTools()
        {
            var a = new TestAvatar();
            TestAvatar.Bone("Thing", TestAvatar.Bone("Tool", a.Root.transform).gameObject.AddComponent<SomebodysTool.Setup>().transform);
            a.Outfit("RemoveUnusedObjects");
            Assert.IsNotNull(a.Find("Thing"), "an object of the tool");
            a.Expect("log.keep", "Tool @why.tool");
        }

        [Test("Every preset makes a dressed avatar smaller without changing its look")]
        public void Presets()
        {
            var renderers = new int[3];
            foreach (var preset in new[] { PokoPreset.Low, PokoPreset.Medium, PokoPreset.High })
            {
                var a = Dressed();
                a.Settings.Options = PokoOptions.For(preset);
                a.Outfit();
                a.Baked();
                Assert.IsTrue(!a.Find("End") && !a.Find("Leftover"), preset + ": spare bones are gone");
                Assert.AreEqual(preset == PokoPreset.Low ? 2 : 1, a.Count<VRCPhysBone>(), preset + ": PhysBones");
                renderers[(int)preset] = a.Count<Renderer>();
            }
            Assert.SequenceEqual(new[] { 4, 3, 3 }, renderers, "renderers for low, medium and high");
        }

        [Test("With every option off nothing changes")]
        public void NothingOn()
        {
            var a = Dressed();
            string All() => string.Join("\n", a.Root.GetComponentsInChildren<Component>(true).Select(c => c.name + c.GetType().Name + PokoFields.Text(c)));
            var before = All();
            a.Outfit();
            a.Baked();
            Assert.AreEqual(before, All(), "components");
            Assert.AreEqual(0, a.Report.Lines.Count, "report lines");
        }

        [Test("A step that fails is left out, and everything else is still done")]
        public void LeavesOutFailedSteps()
        {
            var a = Dressed();
            a.Settings.Options = new PokoOptions { MergeMeshes = true, RemoveBones = true };
            var report = new PokoReport();
            var store = PokoStore.InBuild(_ => { }, null);
            var failed = 0;
            PokoOptimizer.Failing = step => { if (step == "meshes" && failed++ < 5) throw new InvalidOperationException("broken"); };
            try { PokoGuard.Run(a.Root, a.Settings, report, () => new PokoOptimizer(a.Root, a.Settings, report, store), o => o.Outfit(), store); }
            finally { PokoOptimizer.Failing = null; }
            Assert.AreEqual(4, a.Count<Renderer>(), "the meshes are back");
            Assert.IsNull(a.Find("Leftover"), "the spare bone is gone");
            Assert.AreEqual("@step.meshes broken", report.Lines.Where(l => l.Key == "log.skipped").Select(l => string.Join(" ", l.Args)).SingleOrDefault(), "report");
            Assert.IsTrue(a.Settings.Options.MergeMeshes, "the settings of the user stay");
        }

        [Test("Every option has a test that starts with its name")]
        public void EveryOptionHasATest()
        {
            var tests = TestRunner.Discover(Assembly.GetExecutingAssembly());
            var missing = typeof(PokoOptions).GetFields().Select(f => f.Name).Where(n => !tests.Any(t => t.Method.Name == n && t.Description.StartsWith(n + ":"))).ToArray();
            Assert.AreEqual("", string.Join(", ", missing), "options without a test");
        }
    }
}
