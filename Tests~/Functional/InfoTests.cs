using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDKBase.Validation.Performance;
using Object = UnityEngine.Object;

namespace VF.Model { [Managed] public sealed class BlendshapeOptimizer : ArmatureLink { } }
namespace VF.Component { public sealed class VRCFuryHapticPlug : MonoBehaviour { public bool autoRenderer = true, useLegacyRendererFinder; } }

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>What the window tells about an avatar: mistakes in it, its parts, its ranks, and the report. None of this may change anything.</summary>
    [TestGroup("What the window tells")]
    public sealed class InfoTests
    {
        static Material Red => TestAvatar.Material("Red");
        /// <summary>The installed version of VRCFury, or what is really there.</summary>
        static void Fury(string version) => typeof(PokoFury).GetField("_version", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, version);
        static string Kinds(IEnumerable<PokoHint> hints) => string.Join(", ", hints.Select(h => h.Kind + " " + h.Name));
        static void Spoken(IEnumerable<PokoHint> hints) { foreach (var h in hints) foreach (var t in new[] { h.Text, h.Tip }) { Assert.IsTrue(t.Length > 10, "text of " + h.Kind); Assert.DoesNotContain("{", t, "everything is filled in: " + t); Assert.DoesNotContain("hint.", t, "a text, not its key"); } }

        // ---------------------------------------------------------------- mistakes in the avatar

        [Test("Hint: an object that no animation can reach, because another one has the same path")]
        public void FindsTwins()
        {
            var a = new TestAvatar(); foreach (var _ in new[] { 1, 2 }) TestAvatar.Bone("Child", a.Skinned("Hat", Red).transform); a.Skinned("Coat", Red); a.Skinned("Coat", Red);
            a.ToggleObject("Hat", "Hat", "Hat/Child");
            var hints = PokoHints.Find(a.Root); Assert.AreEqual("twin Hat", Kinds(hints), "the second hat, once, and not the coats that nothing animates"); Assert.AreEqual(a.Root.transform.GetComponentsInChildren<Transform>(true).Last(t => t.name == "Hat").gameObject, hints[0].Object, "what a click selects");
            Spoken(hints);
            ((GameObject)hints[0].Object).tag = "EditorOnly";
            Assert.AreEqual("", Kinds(PokoHints.Find(a.Root)), "one that is removed on upload does no harm");
        }

        [Test("Hint: layers with and without Write Defaults in one controller, but not those that need it")]
        public void FindsMixedDefaults()
        {
            var a = new TestAvatar(); a.Descriptor.customizeAnimationLayers = true; a.Skinned("Hat", Red); a.ToggleObject("Hat", "Hat");
            Assert.AreEqual("", Kinds(PokoHints.Find(a.Root)), "all of them write defaults");
            a.AddLayer("Off", new AnimatorState { name = "One", writeDefaultValues = false });
            var hints = PokoHints.Find(a.Root); Assert.AreEqual("defaults FX", Kinds(hints), "mixed"); Assert.Contains("Off / One", hints[0].Tip, "the few that differ are named"); Spoken(hints);
            a = new TestAvatar(); a.Descriptor.customizeAnimationLayers = true; a.AddLayer("Off", new AnimatorState { name = "One", writeDefaultValues = false });
            a.Fx.layers = a.Fx.layers.Skip(1).ToArray(); a.AddLayer("Tree", new AnimatorState { name = "Direct", motion = new BlendTree { blendType = BlendTreeType.Direct } });
            var l = a.Fx.layers; a.AddLayer("More", new AnimatorState { name = "Add" }); l = a.Fx.layers; l[2].blendingMode = AnimatorLayerBlendingMode.Additive; a.Fx.layers = l;
            Assert.AreEqual("", Kinds(PokoHints.Find(a.Root)), "a direct tree and an additive layer need it");
        }

        [Test("Hint: a mesh whose bones are gone, but not an empty place that no vertex uses")]
        public void FindsMissingBones()
        {
            var a = new TestAvatar(); var lost = TestAvatar.Bone("Lost", a.Chest); var r = a.Skinned("Coat", a.Root.transform, new[] { a.Hips, lost }, Red); a.Skinned("Shirt", Red);
            Assert.AreEqual("", Kinds(PokoHints.Find(a.Root)), "everything is there");
            Object.DestroyImmediate(lost.gameObject);
            var hints = PokoHints.Find(a.Root); Assert.AreEqual("bones Coat", Kinds(hints), "one bone is gone"); Assert.AreEqual("1 3", string.Join(" ", hints[0].Info), "bones and vertices"); Spoken(hints);
            r.bones = new[] { a.Hips }; Assert.AreEqual("bones Coat", Kinds(PokoHints.Find(a.Root)), "a list that is too short");
        }

        [Test("Quest: an avatar is recognized by its shaders, and what does not work there is listed")]
        public void KnowsQuest()
        {
            var phone = new Shader { name = "VRChat/Mobile/Toon Lit" }.With("_MainTex", UnityEngine.Rendering.ShaderPropertyType.Texture);
            var a = new TestAvatar(); Material ok = TestAvatar.Material("ok", null, phone), ok2 = TestAvatar.Material("ok2", null, phone); a.Skinned("Body", ok); a.Skinned("Coat", ok2); a.Skinned("Left", Red);
            Assert.IsTrue(PokoQuest.Is(a.Root), "most of it has shaders for phones");
            TestAvatar.Bone("Lamp", a.Hips).gameObject.AddComponent<Light>();
            for (var i = 0; i < 9; i++) TestAvatar.PhysBone(TestAvatar.Bone("PB" + i, a.Hips));
            var hints = PokoQuest.Find(a.Root, PokoRanks.Measure(a.Root, true));
            Assert.AreEqual("shader Left, physbones PhysBoneComponentCount, component Lamp", Kinds(hints), "hints"); Assert.AreEqual("9 8", string.Join(" ", hints[1].Info), "PhysBones and the most"); Spoken(hints);
            Assert.AreEqual("shader Left, component Lamp", Kinds(PokoQuest.Find(a.Root, null)), "without ranks");
            a.Find("Coat").GetComponent<Renderer>().sharedMaterial = Red; Assert.IsFalse(PokoQuest.Is(a.Root), "most of it is for the PC");
            Assert.IsFalse(PokoQuest.Allows(null), "a missing shader");
        }

        // ---------------------------------------------------------------- VRCFury

        [Test("VRCFury: a Full Controller without its files and the Blendshape Optimizer of a new version are found, and the texts name them")]
        public void FindsFuryIssues()
        {
            var a = new TestAvatar(); var on = TestAvatar.Bone("Prop", a.Root.transform).gameObject; var f = on.AddComponent<VF.Model.VRCFury>();
            var full = new VF.Model.FullController(); full.controllers.Add(new VF.Model.ControllerEntry()); f.content = full;
            var issues = PokoFury.Find(a.Root); Assert.AreEqual(1, issues.Count, "issues"); Assert.AreEqual("gap Prop Controller True", $"{issues[0].Kind} {issues[0].Path} {issues[0].Info} {issues[0].Certain}", "what");
            Assert.Contains("Controller", issues[0].Text, "text"); Assert.Contains("Prop", issues[0].Tip, "tip"); Assert.Contains("Prop", PokoFury.List(issues), "list");
            full.controllers[0].controller.objRef = a.Fx; Assert.AreEqual(0, PokoFury.Find(a.Root).Count, "with its file");
            full.controllers[0].controller.objRef = null; on.tag = "EditorOnly"; Assert.AreEqual(0, PokoFury.Find(a.Root).Count, "removed on upload"); Assert.AreEqual(0, PokoFury.Find(null).Count, "no avatar");
            on.tag = "Untagged"; f.content = new VF.Model.BlendshapeOptimizer();
            foreach (var (version, count) in new[] { ("1.1499.0", 0), ("1.1565.0", 1), ("", 0) }) { Fury(version); Assert.AreEqual(count, PokoFury.Find(a.Root).Count, "Blendshape Optimizer with " + version); }
            Fury(null);
            Assert.Contains("+2", PokoFury.List(Enumerable.Range(0, 10).Select(i => new PokoFury.Issue { Path = "P" + i, Kind = "gap", Info = "Menu" }).ToArray()), "a long list is cut");
        }

        [Test("VRCFury: the mesh that an SPS plug finds by its bones, in the new way and in the old one")]
        public void FindsPlugMeshes()
        {
            foreach (var old in new[] { false, true })
            {
                var a = new TestAvatar(); var bone = TestAvatar.Bone("PlugBone", a.Hips); var tip = TestAvatar.Bone("Tip", bone); a.Skinned("Body", Red); var mesh = a.Skinned("Plug", a.Root.transform, new[] { bone, tip }, Red);
                var plug = bone.gameObject.AddComponent<VF.Component.VRCFuryHapticPlug>(); plug.useLegacyRendererFinder = old;
                Assert.AreEqual(old ? "Body,Plug" : "Plug", string.Join(",", PokoFury.MeshesOf(plug, a.Root.transform).Select(r => r.name)), "on its bones, old way " + old);
                plug.autoRenderer = false; Assert.AreEqual(0, PokoFury.MeshesOf(plug, a.Root.transform).Count, "the user has named the meshes"); plug.autoRenderer = true;
                // a second one with as many vertices: joining the two could change the choice
                a.Skinned("Cover", a.Root.transform, new[] { bone, tip }, Red); a.Skinned("Third", a.Root.transform, new[] { bone, tip }, Red);
                if (!old) Assert.AreEqual(3, PokoFury.MeshesOf(plug, a.Root.transform).Count, "others that could be chosen instead");
                TestAvatar.Static("On", tip, Red); var at = tip.gameObject.AddComponent<VF.Component.VRCFuryHapticPlug>(); at.useLegacyRendererFinder = old; Assert.AreEqual(old ? "On" : "Plug", string.Join(",", PokoFury.MeshesOf(at, a.Root.transform).Take(1).Select(r => r.name)), "below it");
                var own = TestAvatar.Static("Own", a.Hips, Red).gameObject.AddComponent<VF.Component.VRCFuryHapticPlug>(); Assert.AreEqual("Own", PokoFury.MeshesOf(own, a.Root.transform).Single().name, "on its own object");
            }
        }

        // ---------------------------------------------------------------- parts, ranks and sizes

        [Test("Parts: outfits and single meshes with what only they need, and what is saved without them")]
        public void WeighsParts()
        {
            var a = new TestAvatar(); Texture2D shared = TestAvatar.Texture("shared"), own = TestAvatar.Texture("own"), icon = TestAvatar.Texture("icon"), label = TestAvatar.Texture("label");
            var outfit = TestAvatar.Bone("Dress", a.Root.transform); var bones = new[] { TestAvatar.Bone("DressHips", outfit) };
            a.Skinned("Top", outfit, bones, TestAvatar.Material("A", own)); a.Skinned("Skirt", outfit, bones, TestAvatar.Material("B", shared)); a.Skinned("Body", TestAvatar.Material("C", shared)); TestAvatar.PhysBone(bones[0]);
            a.Skinned("Gone", Red).gameObject.tag = "EditorOnly";
            a.Descriptor.customExpressions = true; var menu = new VRCExpressionsMenu { controls = new List<VRCExpressionsMenu.Control>() }; menu.controls.Add(new VRCExpressionsMenu.Control { icon = icon, subMenu = menu, labels = new[] { new VRCExpressionsMenu.Control.Label { icon = label } } }); a.Descriptor.expressionsMenu = menu;
            var parts = new PokoParts(a.Root); var bytes = PokoPixels.Bytes(own);
            Assert.AreEqual("Dress True 2, Body False 1", string.Join(", ", parts.All.Select(p => $"{p.Name} {p.Outfit} {p.Meshes}")), "parts");
            Assert.AreEqual(bytes, parts.All[0].TextureBytes, "textures that only the dress uses"); Assert.AreEqual(0L, parts.All[1].TextureBytes, "the body shares its texture");
            Assert.AreEqual(2, parts.All[0].Triangles, "triangles");
            var dress = parts.Of(new[] { outfit.gameObject }); Assert.AreEqual($"2 1 {bytes}", $"{dress.Triangles} {dress.PhysBones} {dress.TextureBytes}", "without the dress");
            var all = parts.Of(new[] { outfit.gameObject, parts.All[1].Object }); Assert.AreEqual(bytes * 2, all.TextureBytes, "without both the shared one goes as well");
            Assert.IsTrue(all.FileBytes < parts.FileBytes, "the icons of the menu stay"); Assert.IsTrue(parts.PackedBytes > 0 && parts.PackedBytes <= parts.FileBytes, "download");
            Assert.AreEqual(0, parts.Of(new GameObject[0]).Triangles, "nothing chosen");
        }

        [Test("Ranks: the worst come first, with the numbers and the limits of the SDK, and nothing is shown when it can not judge")]
        public void ShowsRanks()
        {
            var a = new TestAvatar(); for (var i = 0; i < 3; i++) a.Skinned("M" + i, Red, Red); for (var i = 0; i < 40; i++) TestAvatar.PhysBone(TestAvatar.Bone("PB" + i, a.Hips));
            var r = PokoRanks.Measure(a.Root, false);
            Assert.AreEqual("PhysBoneComponentCount", r.Entries[0].Category.ToString(), "the worst"); Assert.AreEqual("40 32", r.Entries[0].Value + " " + r.Entries[0].Most, "number and limit"); Assert.AreEqual(PerformanceRating.VeryPoor, r.Overall, "all in all");
            Assert.AreEqual("Polygons 12 70,000", $"{r.Of(AvatarPerformanceCategory.PolyCount).Name} {r.Of(AvatarPerformanceCategory.PolyCount).Value} {r.Of(AvatarPerformanceCategory.PolyCount).Most}", "polygons"); Assert.AreEqual(4, r.Entries[0].Steps.Count, "a limit for every rank");
            Assert.AreEqual(1, r.With(PerformanceRating.VeryPoor).Length, "very poor ones"); Assert.IsNull(r.Of(AvatarPerformanceCategory.AABB), "what the SDK does not judge"); Assert.AreEqual("Very Poor", PokoRanks.NameOf(PerformanceRating.VeryPoor), "name");
            Assert.AreEqual(PerformanceRating.VeryPoor, PokoRanks.Measure(a.Root, true).Of(AvatarPerformanceCategory.SkinnedMeshCount).Rating, "on phones");
            AvatarPerformance.ShouldIgnoreComponent = _ => throw new InvalidOperationException("another version");
            try { Assert.IsNull(PokoRanks.Measure(a.Root, false), "an SDK that fails"); } finally { AvatarPerformance.ShouldIgnoreComponent = null; }
            Assert.IsNotNull(PokoRanks.Measure(a.Root, false), "and the next time it works again");
        }

        [Test("Limits: nearly full, full and over, with the numbers of the SDK and without them")]
        public void ShowsLimits()
        {
            var a = new TestAvatar(); var s = PokoStats.Measure(a.Root); s.TextureBytes = 150L << 20; s.PhysBones = 231; s.Triangles = 70001; s.Parameters = 10;
            foreach (var silent in new[] { false, true })
            {
                VRC.SDKBase.Validation.Performance.Stats.AvatarPerformanceStats.Silent = silent;
                try
                {
                    Assert.AreEqual("textures Near, physbones Near, triangles Over, parameters Fine", string.Join(", ", PokoGauge.Of(s, false).Select(g => g.Name + " " + g.Fill)), "PC");
                    Assert.AreEqual(300 / 256.0, PokoGauge.Of(s, false, 300)[1].Part, "the forecast counts when there is one"); Assert.AreEqual(8.0, PokoGauge.Of(s, true)[1].Most, "phones have a smaller limit");
                }
                finally { VRC.SDKBase.Validation.Performance.Stats.AvatarPerformanceStats.Silent = false; }
            }
        }

        // ---------------------------------------------------------------- the report

        [Test("Report: everything is in the text, in every language, and it is the same after it was saved and loaded")]
        public void WritesTheReport()
        {
            var a = new TestAvatar(); var t = TestAvatar.Texture("cloth"); a.Skinned("Coat", TestAvatar.Material("Red", t));
            var r = new PokoReport { Avatar = "Eku", Date = "2027-01-02 12:00", Before = PokoStats.Measure(a.Root), After = PokoStats.Measure(a.Root), Seconds = 2.5f, Error = "nothing" }; r.After.Parameters = 12;
            r.Done(PokoZone.Mesh, "log.merged", "Coat", 2, "A, B"); r.Keep(PokoZone.Texture, "Hat", "why.look"); r.Keep(PokoZone.Texture, "Hat", "why.look"); r.Textures.Add(new PokoTextureLine("Coat", new[] { t, t }, new[] { t })); r.Merged.Add(new PokoMerged { Owner = "Coat", Result = "Assets/x/Red_Merged.mat", Sources = new[] { "Assets/a/One.mat", "" } });
            r.Step("meshes"); using (r.Time("look")) { } r.Step(null); r.Debug("the end");
            var text = r.ToText();
            foreach (var part in new[] { "Eku", "ERROR: nothing", "synced parameters: 12 of 256", "== Mesh", "== Texture", "cloth 64x64 RGBA32", "One + -", "Red_Merged", "[time] meshes", "look 0", "the end" }) Assert.Contains(part, text, "part of the text");
            Assert.AreEqual(1, r.Lines.Count(l => l.Kind == PokoLineKind.Kept), "the same reason once"); Assert.AreEqual(r.Textures[0].Before, r.Textures[0].After * 2, "sizes");
            var file = Path.Combine(Path.GetTempPath(), "poko-report-" + Environment.ProcessId, "Report.json");
            r.Save(file); Assert.AreEqual(text, PokoReport.Load(file).ToText(), "after loading"); File.WriteAllText(file, "{ broken"); Assert.IsNull(PokoReport.Load(file), "a broken file"); Directory.Delete(Path.GetDirectoryName(file), true); Assert.IsNull(PokoReport.Load(file), "no file");
        }

        [Test("Parameters: the cost of the synced ones, and that another tool may still change it")]
        public void CountsParameters()
        {
            var a = new TestAvatar(); Assert.IsTrue(PokoStats.Measure(a.Root).Parameters <= 0, "none");
            a.Descriptor.customExpressions = true; a.Descriptor.expressionParameters = new VRCExpressionParameters { parameters = new[] { new VRCExpressionParameters.Parameter { name = "A", valueType = VRCExpressionParameters.ValueType.Bool }, new VRCExpressionParameters.Parameter { name = "B", valueType = VRCExpressionParameters.ValueType.Int } } };
            Assert.AreEqual(9, PokoStats.Measure(a.Root).Parameters, "one bit and eight");
            Assert.IsFalse(PokoParameters.HasFury(a.Root), "without VRCFury"); TestAvatar.Bone("F", a.Root.transform).gameObject.AddComponent<VF.Model.VRCFury>(); Assert.IsTrue(PokoParameters.HasFury(a.Root), "with VRCFury");
        }
    }
}
