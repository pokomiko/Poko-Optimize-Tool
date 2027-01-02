using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using Object = UnityEngine.Object;

namespace nadena.dev.modular_avatar.core
{
    public sealed class ModularAvatarBoneProxy : MonoBehaviour { public string subPath = ""; }
    public sealed class ModularAvatarWorldFixedObject : MonoBehaviour { }
    public sealed class ModularAvatarReplaceObject : MonoBehaviour { public AvatarObjectReference targetObject = new AvatarObjectReference(); }
    public sealed class ModularAvatarMergeAnimator : MonoBehaviour { public RuntimeAnimatorController animator; }
}
namespace VF.Model { [Managed] public sealed class ScaleAction : ArmatureLink { public GameObject obj; public float scale = 1; } }

namespace PokoOptimizedTool.FunctionalTests
{
    using nadena.dev.modular_avatar.core;

    /// <summary>
    /// Mistakes of earlier versions that no other test would notice. The list of all of them, with the test for each, is docs~/BUGS.md.
    /// <see cref="TestAvatar"/> compares the picture of the avatar for every combination of toggles by itself.
    /// </summary>
    [TestGroup("Mistakes of earlier versions")]
    public sealed class HistoryTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static Material Of(string name, float r = 1, float g = 0, float b = 0) { var m = TestAvatar.Material(name); m.color = new Color(r, g, b, 1); return m; }
        static Material Red => Of("Red");
        static readonly string[] Meshes = { "MergeMeshes", "MergeSlots", "MergeMaterials", "MergeStaticMeshes", "RemoveBlendShapes", "MergeSameShapes" };

        // ---------------------------------------------------------------- meshes

        [Test("1.2.0: a mesh that is always hidden is not merged with one that is always visible")]
        public void KeepsHiddenMeshesApart()
        {
            foreach (var how in new[] { "object", "renderer", "parent", "clips" })
            {
                var a = new TestAvatar(); a.Skinned("Shirt", Red); var folder = TestAvatar.Bone("Folder", a.Root.transform); var r = a.Skinned("Secret", how == "parent" ? folder : a.Root.transform, new[] { a.Hips, a.Chest }, Of("Blue", 0, 0, 1));
                if (how == "object" || how == "clips") r.gameObject.SetActive(false); if (how == "renderer") r.enabled = false; if (how == "parent") folder.gameObject.SetActive(false);
                // a menu that has nothing to show any more writes "off" in both of its clips
                if (how == "clips") { a.Toggle("Secret", TestAvatar.Clip("no", ("Secret", typeof(GameObject), "m_IsActive", 0)), TestAvatar.Clip("never", ("Secret", typeof(GameObject), "m_IsActive", 0))); }
                a.Outfit(Meshes); a.Baked(Meshes); Assert.AreEqual(2, a.Count<Renderer>(), "renderers, hidden by its " + how);
            }
        }

        [Test("1.2.0: when two objects have the same path, the animation of the first one never moves over to the second")]
        public void KeepsTheFirstTwin()
        {
            foreach (var late in new[] { false, true })
            {
                var a = new TestAvatar(); a.Skinned("Shirt", Of("Green", 0, 1)); a.Skinned("Coat", Red); a.Skinned("Coat", Of("Blue", 0, 0, 1)); a.ToggleObject("Coat", "Coat");
                if (late) a.Baked(Meshes.Concat(new[] { "RemoveUnusedObjects", "MergeToggleLayers", "RemoveUselessLayers" }).ToArray()); else a.Outfit(Meshes.Append("RemoveUnusedObjects").ToArray());
                Assert.IsNotNull(a.Root.transform.Cast<Transform>().FirstOrDefault(t => t.name == "Coat"), "the one that the animation finds");
            }
            // the first one is hidden and could go, but a tool can still make an animation for it
            var b = new TestAvatar(); b.Skinned("Coat", Red).gameObject.SetActive(false); b.Skinned("Coat", Of("Blue", 0, 0, 1)); b.Outfit("RemoveUnusedObjects"); Assert.AreEqual(2, b.Count<Renderer>(), "before the build");
        }

        [Test("1.2.0: a color that an animation changes on one mesh does not reach another one")]
        public void KeepsAnimatedColorsApart()
        {
            foreach (var late in new[] { false, true })
            {
                var a = new TestAvatar(); a.Skinned("Shirt", Red); a.Skinned("Coat", Red);
                a.Toggle("Tint", TestAvatar.Clip("off", ("Coat", typeof(SkinnedMeshRenderer), "material._Color.g", 0)), TestAvatar.Clip("on", ("Coat", typeof(SkinnedMeshRenderer), "material._Color.g", 1)));
                if (late) a.Baked(Meshes); else a.Outfit(Meshes); Assert.AreEqual(2, a.Count<Renderer>(), "renderers");
            }
        }

        [Test("1.1.3: meshes with different colors stay apart when one animation changes the color of all of them, because Unity would give all slots the first color")]
        public void KeepsDifferentRestColors()
        {
            foreach (var same in new[] { false, true })
            {
                var a = new TestAvatar(); a.Skinned("Shirt", Red); a.Skinned("Coat", same ? Of("Red2") : Of("Green", 0, 1));
                (string, Type, string, float)[] Both(float v) => new[] { ("Shirt", typeof(SkinnedMeshRenderer), "material._Color.g", v), ("Coat", typeof(SkinnedMeshRenderer), "material._Color.g", v) };
                // a layer that is not always on leaves moments in which nothing writes the color
                a.Toggle("Tint", TestAvatar.Clip("off"), TestAvatar.Clip("on", Both(.5f)));
                a.Toggle("Show", TestAvatar.Clip("hide", ("Shirt", typeof(GameObject), "m_IsActive", 0), ("Coat", typeof(GameObject), "m_IsActive", 0)), TestAvatar.Clip("show", ("Shirt", typeof(GameObject), "m_IsActive", 1), ("Coat", typeof(GameObject), "m_IsActive", 1)));
                a.Baked("MergeMeshes"); Assert.AreEqual(same ? 1 : 2, a.Count<Renderer>(), same ? "equal colors" : "different colors");
            }
        }

        [Test("1.1.3: two meshes whose shapes have the same name that must not change stay apart, and the upload goes on")]
        public void KeepsEqualFixedNamesApart()
        {
            var a = new TestAvatar(); foreach (var n in new[] { "Shirt", "Coat" }) { var r = a.Skinned(n, Red); TestAvatar.Shape(r, "Smile", Vector3.up); }
            TestAvatar.Bone("Tool", a.Root.transform).gameObject.AddComponent<ModularAvatarBoneProxy>().subPath = "Smile";
            a.ToggleObject("Show", "Shirt", "Coat"); a.Baked("MergeMeshes", "RemoveBlendShapes"); Assert.AreEqual(2, a.Count<Renderer>(), "renderers");
        }

        [Test("1.2.0: the face Body is not merged while Keep MMD is on")]
        public void KeepsTheFace()
        {
            foreach (var keep in new[] { true, false })
            {
                var a = new TestAvatar(); a.Settings.KeepMmd = keep; var body = a.Skinned("Body", Red); foreach (var n in new[] { "a", "Blink", "まばたき" }) TestAvatar.Shape(body, n, Vector3.up); a.Skinned("Shirt", Red);
                a.Outfit("MergeMeshes", "RemoveBlendShapes"); var left = a.Root.transform.Cast<Transform>().FirstOrDefault(t => t.name == "Body");
                Assert.AreEqual(keep, (bool)left, "an object that dances find, Keep MMD " + keep); if (keep) Assert.AreEqual(3, left.GetComponent<SkinnedMeshRenderer>().sharedMesh.blendShapeCount, "its shapes");
            }
        }

        [Test("1.2.2: accessories with Merge meshes off, and an accessory of another setup tool, do not stop the step and stay")]
        public void TakesAccessoriesAlone()
        {
            var a = new TestAvatar(); a.Skinned("Shirt", Red); TestAvatar.Static("Hat", a.Chest, Of("Blue", 0, 0, 1)); a.Outfit("MergeStaticMeshes"); Assert.AreEqual(2, a.Count<Renderer>(), "without Merge meshes");
            foreach (var c in new[] { typeof(ModularAvatarBoneProxy), typeof(ModularAvatarWorldFixedObject) })
            {
                a = new TestAvatar(); a.Skinned("Shirt", Red); TestAvatar.Static("Hat", a.Root.transform, Of("Blue", 0, 0, 1)).gameObject.AddComponent(c); a.Outfit("MergeMeshes", "MergeStaticMeshes");
                Assert.AreEqual(2, a.Count<Renderer>(), c.Name + ": it will hang somewhere else");
            }
        }

        [Test("1.2.0: when Shape Changer deletes a part of one mesh, the shape of the same name on another one does not go with it")]
        public void DeletesOnlyItsOwnPart()
        {
            var a = new TestAvatar(); var body = a.Skinned("Body2", Red); var shirt = a.Skinned("Shirt", Red); TestAvatar.Shape(body, "Shrink", Vector3.up); TestAvatar.Shape(shirt, "Shrink", Vector3.right); var half = body.sharedMesh.vertexCount;
            var changer = TestAvatar.Bone("Menu", a.Root.transform).gameObject.AddComponent<ModularAvatarShapeChanger>(); changer.Shapes.Add(new ChangedShape { Object = new AvatarObjectReference { targetObject = body.gameObject }, ShapeName = "Shrink", ChangeType = ShapeChangeType.Delete, Value = 100 });
            a.Outfit("MergeMeshes"); var mesh = ((SkinnedMeshRenderer)a.Only).sharedMesh; var moved = new Vector3[mesh.vertexCount]; mesh.GetBlendShapeFrameVertices(mesh.GetBlendShapeIndex(changer.Shapes[0].ShapeName), 0, moved, null, null);
            Assert.AreEqual(a.Only.gameObject, changer.Shapes[0].Object.targetObject, "the mesh of the entry"); Assert.AreEqual(2, mesh.blendShapeCount, "both shapes are there"); Assert.AreEqual($"{half} 0", $"{moved.Count(v => v == Vector3.up)} {moved.Count(v => v.x != 0)}", "vertices that the entry deletes, of the body and of the shirt");
        }

        [Test("1.2.5: one Shape Changer for several outfits keeps every entry when its meshes are merged into more than one")]
        public void KeepsShapeChangerEntries()
        {
            var a = new TestAvatar(); var all = new List<SkinnedMeshRenderer>();
            foreach (var group in new[] { "A", "B" }) { var folder = TestAvatar.Bone(group, a.Root.transform); folder.gameObject.AddComponent<ModularAvatarWorldFixedObject>(); foreach (var n in new[] { "1", "2" }) { var r = a.Skinned(group + n, folder, new[] { a.Hips, a.Chest }, Red); TestAvatar.Shape(r, "Fit" + group + n, Vector3.up); all.Add(r); } }
            var changer = TestAvatar.Bone("Menu", a.Root.transform).gameObject.AddComponent<ModularAvatarShapeChanger>(); foreach (var r in all) changer.Shapes.Add(new ChangedShape { Object = new AvatarObjectReference { targetObject = r.gameObject }, ShapeName = "Fit" + r.name, ChangeType = (ShapeChangeType)1, Value = 50 });
            a.Outfit("MergeMeshes");
            Assert.AreEqual(4, changer.Shapes.Count, "entries"); foreach (var e in changer.Shapes) { var r = e.Object.targetObject ? e.Object.targetObject.GetComponent<SkinnedMeshRenderer>() : null; Assert.IsTrue(r && r.sharedMesh.GetBlendShapeIndex(e.ShapeName) >= 0, e.ShapeName + " is on the mesh that its entry names"); }
        }

        [Test("1.2.5: the mesh of an SPS plug stays alone, because VRCFury bends it vertex by vertex")]
        public void KeepsPlugs()
        {
            foreach (var plug in new[] { true, false })
            {
                var a = new TestAvatar(); var bone = TestAvatar.Bone("PlugBone", a.Hips); a.Skinned("Shirt", Red); a.Skinned("Plug", a.Root.transform, new[] { bone }, Red); if (plug) bone.gameObject.AddComponent<VF.Component.VRCFuryHapticPlug>();
                a.Outfit("MergeMeshes"); Assert.AreEqual(plug ? 2 : 1, a.Count<Renderer>(), "renderers with a plug " + plug);
            }
        }

        [Test("1.2.5: a part that VRCFury will make larger is measured at that size")]
        public void KnowsPromisedScales()
        {
            var a = new TestAvatar(); var hat = TestAvatar.Bone("Hat", a.Chest); hat.localScale = Vector3.one * 2; TestAvatar.Bone("Menu", a.Root.transform).gameObject.AddComponent<VF.Model.VRCFury>().content = new VF.Model.ScaleAction { obj = hat.gameObject, scale = 5 };
            Assert.AreEqual(10f, new PokoUsage(a.Root, new PokoClips(a.Root)).LargestScale(hat).x, "scale"); Assert.AreEqual(0f, new PokoUsage(a.Root, new PokoClips(a.Root)).LargestScale(a.Chest).x, "another object");
        }

        // ---------------------------------------------------------------- bones

        [Test("1.1.0: an object that another tool finds by the end of its path stays, and so do its parents")]
        public void KeepsShortPaths()
        {
            foreach (var path in new[] { "Chest/Spare", "Spare" })
            {
                var a = new TestAvatar(); a.Skinned("Shirt", a.Root.transform, new[] { a.Hips }, Red); TestAvatar.Bone("Spare", a.Chest); TestAvatar.Bone("Other", a.Chest); TestAvatar.Bone("Prop", a.Root.transform).gameObject.AddComponent<ModularAvatarBoneProxy>().subPath = path;
                a.Outfit("RemoveBones", "RemoveUnusedObjects"); Assert.IsNotNull(a.Find("Spare"), path); Assert.IsNull(a.Find("Other"), "one that nobody names");
            }
        }

        [Test("1.1.0: an object that takes the place of another one follows the switches of the old one")]
        public void FollowsReplacedObjects()
        {
            foreach (var replaces in new[] { true, false })
            {
                var a = new TestAvatar(); a.Skinned("Shirt", Red); a.Skinned("Old", Red); var now = a.Skinned("New", Red); a.ToggleObject("Old", "Old"); if (replaces) now.gameObject.AddComponent<ModularAvatarReplaceObject>().targetObject.targetObject = a.Find("Old").gameObject;
                Assert.AreEqual(replaces, new PokoUsage(a.Root, new PokoClips(a.Root)).IsAnimated(now.transform), "is switched like the old one"); a.Outfit("MergeMeshes"); Assert.AreEqual(replaces, (bool)a.Find("New"), "stays alone");
            }
        }

        [Test("1.2.1: on Quest merging PhysBones stops before the limit of 64 transforms, above which VRChat switches all of them off")]
        public void StopsAtTheQuestLimit()
        {
            foreach (var mobile in new[] { true, false })
            {
                var a = new TestAvatar(); PokoPixels.Pretend = mobile; var bones = new List<Transform>();
                // every joined group moves one bone more: 21 pairs of chains with 3 bones are 63 * 2 transforms on the PC, and here exactly at the limit
                for (var i = 0; i < 16; i++) { var at = TestAvatar.Bone("At" + i, a.Chest, i); foreach (var side in new[] { 0, 1 }) { var c = TestAvatar.Chain($"R{i}_{side}", at, 2, side * .1f); TestAvatar.PhysBone(c[0]).pull = .1f + i * .05f; bones.AddRange(c); } }
                a.Skinned("Skirt", a.Root.transform, bones.ToArray(), Red); a.Outfit("MergePhysBones"); int count = a.Count<VRCPhysBone>(), moved = a.Root.GetComponentsInChildren<VRCPhysBone>().Sum(p => { p.InitTransforms(true); return p.bones.Count; });
                if (mobile) Assert.IsTrue(moved <= 64, $"{moved} transforms, {count} PhysBones"); else Assert.AreEqual(16, count, "on the PC every pair is joined");
            }
        }

        // ---------------------------------------------------------------- layers

        static void Edit(TestAvatar a, int layer, Action<AnimatorControllerLayer> change) { var l = a.Fx.layers; change(l[layer]); a.Fx.layers = l; }

        [Test("1.1.3: an empty layer that a Layer Control fades stays, and the numbers in the controls follow when others go")]
        public void KeepsFadedLayers()
        {
            var a = new TestAvatar(); a.Settings.KeepMmd = false; a.Skinned("Hat", Red); a.AddLayer("Empty"); a.AddLayer("Faded"); a.ToggleObject("Hat", "Hat");
            var control = new VRCAnimatorLayerControl { playable = VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.FX, layer = 2 }; a.AddLayer("Control", new AnimatorState { name = "C", behaviours = new StateMachineBehaviour[] { control } });
            a.Baked("RemoveUselessLayers"); Assert.SequenceEqual(new[] { "Base", "Faded", "Hat", "Control" }, a.LayerNames, "layers");
            Assert.AreEqual(1, a.NowFx.layers[3].stateMachine.states[0].state.behaviours.OfType<VRCAnimatorLayerControl>().Single().layer, "the number in the control"); Assert.AreEqual(2, control.layer, "the file of the user");
        }

        [Test("1.2.0 and 1.2.5: with an additive layer every layer stays, also an empty one, and toggles above it still become one")]
        public void KeepsLayersBesideAdditiveOnes()
        {
            var a = new TestAvatar(); a.Settings.KeepMmd = false; foreach (var n in new[] { "Hat", "Coat", "Bag" }) a.Skinned(n, Red); a.AddLayer("Empty"); a.ToggleObject("Hat", "Hat"); a.AddLayer("Add"); a.ToggleObject("Coat", "Coat"); a.ToggleObject("Bag", "Bag"); Edit(a, 3, l => l.blendingMode = AnimatorLayerBlendingMode.Additive);
            a.Baked("RemoveUselessLayers", "MergeToggleLayers"); Assert.SequenceEqual(new[] { "Base", "Empty", "Hat", "Add", PokoInfo.Title }, a.LayerNames, "layers");
        }

        [Test("1.2.0: a layer without weight that has a color stays, because Unity takes the color over anyway")]
        public void KeepsColorsOfWeightlessLayers()
        {
            foreach (var color in new[] { true, false })
            {
                var a = new TestAvatar(); a.Settings.KeepMmd = false; a.Skinned("Hat", Red); a.AddLayer("Quiet", new AnimatorState { name = "S", motion = TestAvatar.Clip("c", color ? ("Hat", typeof(SkinnedMeshRenderer), "material._Color.g", 1f) : ("Hat", typeof(GameObject), "m_IsActive", 0f)) }); Edit(a, 1, l => l.defaultWeight = 0);
                a.Baked("RemoveUselessLayers"); Assert.AreEqual(color, a.LayerNames.Contains("Quiet"), color ? "with a color" : "with a switch");
            }
        }

        [Test("1.2.2: with a synced layer no layer moves, because the override clips belong to states of another layer")]
        public void KeepsSyncedLayers()
        {
            var a = new TestAvatar(); a.Settings.KeepMmd = false; foreach (var n in new[] { "Hat", "Coat" }) { a.Skinned(n, Red); a.ToggleObject(n, n); } a.AddLayer("Empty"); a.AddLayer("Synced"); Edit(a, 4, l => l.syncedLayerIndex = 1); var was = a.LayerNames;
            foreach (var n in new[] { "MergeToggleLayers", "RemoveUselessLayers" }) typeof(PokoOptions).GetField(n).SetValue(a.Settings.Options, true);
            Assert.IsFalse(new PokoAnimator(new PokoOptimizer(a.Root, a.Settings, new PokoReport(), PokoStore.InBuild(_ => { }, null))).Layers(), "changes nothing"); Assert.SequenceEqual(was, a.LayerNames, "layers");
        }

        [Test("1.2.0: a slider without Write Defaults and with a gap between its steps stays a layer of its own")]
        public void KeepsSlidersWithGaps()
        {
            foreach (var gap in new[] { true, false })
            {
                var a = new TestAvatar(); a.Settings.KeepMmd = false; foreach (var n in new[] { "Hat", "Coat", "Bag" }) a.Skinned(n, Red); a.Looks.Clear(); foreach (var n in new[] { "Hat", "Coat" }) a.ToggleObject(n, n);
                a.Fx.parameters = a.Fx.parameters.Append(new AnimatorControllerParameter { name = "Size", type = AnimatorControllerParameterType.Float }).ToArray();
                ChildMotion C(float at, Motion m) => new ChildMotion { threshold = at, motion = m, timeScale = 1 };
                var tree = new BlendTree { blendParameter = "Size", children = new[] { C(0, TestAvatar.Clip("0", ("Bag", typeof(GameObject), "m_IsActive", 0))), C(.5f, gap ? null : TestAvatar.Clip("h", ("Bag", typeof(GameObject), "m_IsActive", 1))), C(1, TestAvatar.Clip("1", ("Bag", typeof(GameObject), "m_IsActive", 1))) } };
                a.AddLayer("Slider", new AnimatorState { name = "S", motion = tree, writeDefaultValues = false }); a.Baked("MergeToggleLayers");
                if (gap) Assert.IsTrue(a.LayerNames.Contains("Slider"), "layers: " + string.Join(",", a.LayerNames));
            }
        }

        [Test("1.1.0: when layers mix Write Defaults, the last layer without them is not merged away")]
        public void KeepsMixedDefaults()
        {
            var a = new TestAvatar(); a.Settings.KeepMmd = false; foreach (var n in new[] { "Hat", "Coat", "Bag", "Belt" }) a.Skinned(n, Red); a.Looks.Clear(); foreach (var n in new[] { "Hat", "Coat", "Bag" }) a.ToggleObject(n, n);
            foreach (var n in new[] { 1, 2 }) foreach (var s in a.Fx.layers[n].stateMachine.states) s.state.writeDefaultValues = false;
            // this one is too slow to be merged, and its first state says nothing
            a.Toggle("Belt", TestAvatar.Clip("nothing"), TestAvatar.Clip("off", ("Belt", typeof(GameObject), "m_IsActive", 0))); foreach (var s in a.Fx.layers[4].stateMachine.states) foreach (var t in s.state.transitions) t.duration = 2;
            a.Baked("MergeToggleLayers"); Assert.IsTrue(a.NowFx.layers.SelectMany(l => l.stateMachine.states).Any(s => !s.state.writeDefaultValues), "a state without Write Defaults is left: " + string.Join(",", a.LayerNames));
        }

        // ---------------------------------------------------------------- materials and pictures

        [Test("1.2.4: lilToon materials with and without AudioLink are different")]
        public void TellsAudioLinkApart()
        {
            var s = new Shader { name = "lilToon" }.With("_MainTex", UnityEngine.Rendering.ShaderPropertyType.Texture).With("_Color", UnityEngine.Rendering.ShaderPropertyType.Color, 0, Vector4.one).With("_UseAudioLink", UnityEngine.Rendering.ShaderPropertyType.Int).With("_AudioLink2Emission", UnityEngine.Rendering.ShaderPropertyType.Int).With("_UseEmission", UnityEngine.Rendering.ShaderPropertyType.Int);
            Material Make(bool on) { var m = new Material(s) { name = "M" + on }; m.SetInteger("_UseEmission", 1); m.SetInteger("_AudioLink2Emission", 1); m.SetInteger("_UseAudioLink", on ? 1 : 0); return m; }
            Assert.IsFalse(PokoMaterials.Same(Make(true), Make(false), new HashSet<string>()), "on and off"); Assert.IsTrue(PokoMaterials.Same(Make(true), Make(true), new HashSet<string>()), "both on");
        }

        [Test("1.2.4: the comparison of pictures sees a pattern that moved by a pixel or two, and not the noise of a compression")]
        public void SeesMovedPatterns()
        {
            new TestAvatar(); GraphicsCard.On = true;
            using (var look = new PokoLook())
            {
                PokoLook.Shots Shot(Func<int, int, int> gray) { var s = new PokoLook.Shots(); s.Images.Add(Enumerable.Range(0, 512 * 512).Select(i => { var v = (byte)gray(i % 512, i / 512); return new Color32(v, v, v, 255); }).ToArray()); return s; }
                int Stripes(int x) => x / 4 % 2 == 0 ? 90 : 160; var plain = Shot((x, y) => Stripes(x));
                Assert.AreEqual(0f, look.Compare(plain, Shot((x, y) => Stripes(x))), "the same"); Assert.IsGreater(6, look.Compare(plain, Shot((x, y) => Stripes(x + 1))), "moved by one"); Assert.IsGreater(6, look.Compare(plain, Shot((x, y) => Stripes(x + 2))), "moved by two");
                Assert.IsLess(6, look.Compare(plain, Shot((x, y) => Stripes(x) + (x + y) % 3 - 1)), "noise"); Assert.IsGreater(6, look.Compare(plain, Shot((x, y) => Stripes(x) + (x < 16 && y < 16 ? 12 : 0)), out var place), "another color in one corner"); Assert.AreEqual("0 0 0", $"{place.x} {place.y / 16} {place.z / 16}", "where");
            }
        }

        // ---------------------------------------------------------------- numbers of the window

        static string Key(TestAvatar a) => (string)typeof(PokoUploadCount).GetMethod("Key", Hidden).Invoke(null, new object[] { a.Root, a.Settings });
        static int Mark(TestAvatar a) => (int)typeof(PokoPanel).GetMethod("MarkOf", Hidden).Invoke(null, new object[] { a.Root });

        [Test("1.2.5: the forecast of the PhysBones notices changed animations, meshes, and the animations that other tools bring")]
        public void ForecastSeesEverything()
        {
            var a = new TestAvatar(); var r = a.Skinned("Hat", Red); a.ToggleObject("Hat", "Hat"); var brought = new AnimatorController { name = "Brought" }; var clip = TestAvatar.Clip("c", ("Hat", typeof(GameObject), "m_IsActive", 1)); brought.layers = new[] { new AnimatorControllerLayer { name = "L", stateMachine = new AnimatorStateMachine { states = new[] { new ChildAnimatorState { state = new AnimatorState { motion = clip } } } } } };
            var merge = TestAvatar.Bone("Prop", a.Root.transform).gameObject.AddComponent<ModularAvatarMergeAnimator>(); var was = Key(a);
            void Sees(string what, Action change) { change(); var now = Key(a); Assert.AreNotEqual(was, now, what); Assert.AreEqual(now, Key(a), what + ", and then it is calm"); was = now; }
            Sees("a controller in Merge Animator", () => { merge.animator = brought; EditorUtility.SetDirty(merge); }); Sees("a clip of that controller", () => EditorUtility.SetDirty(clip)); Sees("the FX controller", () => EditorUtility.SetDirty(a.Fx)); Sees("a clip of the avatar", () => EditorUtility.SetDirty(a.Fx.animationClips[0]));
            Sees("another mesh", () => r.sharedMesh = Object.Instantiate(r.sharedMesh)); Sees("an object that is switched off", () => r.gameObject.SetActive(false)); Sees("a new PhysBone", () => TestAvatar.PhysBone(a.Chest)); Sees("an excluded object", () => a.Settings.Excluded.Add(r.gameObject)); Sees("a bone that is removed on upload", () => a.Chest.gameObject.tag = "EditorOnly");
        }

        [Test("1.2.2 and 1.2.1: the numbers of the window are counted again after every kind of change")]
        public void WindowSeesChanges()
        {
            var a = new TestAvatar(); var t = TestAvatar.Texture("t"); var m = TestAvatar.Material("M", t); var r = a.Skinned("Hat", m); var was = Mark(a); Assert.AreEqual(was, Mark(a), "nothing changed");
            void Sees(string what, Action change) { change(); var now = Mark(a); Assert.AreNotEqual(was, now, what); was = now; }
            Sees("another texture", () => m.SetTexture("_MainTex", TestAvatar.Texture("other"))); Sees("another size", () => ((Texture2D)m.GetTexture("_MainTex")).width = 32); Sees("another shader", () => m.shader = TestAvatar.LilToon); Sees("another material", () => r.sharedMaterial = Red); Sees("one more slot", () => r.sharedMaterials = new[] { Red, Red }); Sees("another mesh", () => r.sharedMesh = Object.Instantiate(r.sharedMesh)); Sees("a new object", () => a.Skinned("Coat", Red)); Sees("one that was deleted", () => Object.DestroyImmediate(a.Find("Coat").gameObject));
        }

        [Test("1.2.2: when the SDK can not count once, the forecast is made again the next time")]
        public void ForecastRecovers()
        {
            var a = new TestAvatar(); var ribbons = Enumerable.Range(0, 3).Select(i => TestAvatar.Chain("R" + i, a.Chest, 2, i * .1f)).ToArray(); a.Skinned("Skirt", a.Root.transform, ribbons.SelectMany(x => x).ToArray(), Red); foreach (var x in ribbons) TestAvatar.PhysBone(x[0]);
            var c = a.Root.AddComponent<PokoOptimizedAvatar>(); c.Settings = new PokoSettings { Mode = PokoMode.ApplyOnUpload, Preset = PokoPreset.Medium, Options = PokoOptions.For(PokoPreset.Medium) }; var others = VRC.SDKBase.Validation.Performance.AvatarPerformance.ShouldIgnoreComponent; var broken = true;
            VRC.SDKBase.Validation.Performance.AvatarPerformance.ShouldIgnoreComponent = x => broken ? throw new InvalidOperationException("not ready") : false;
            typeof(PokoUploadCount).GetMethod("Install", Hidden).Invoke(null, null);
            try
            {
                Assert.Throws<InvalidOperationException>(() => PokoUploadCount.Of(a.Root), "the error is told"); broken = false; var plan = PokoUploadCount.Of(a.Root);
                Assert.AreEqual("3 1 True", $"{plan.Before} {plan.After} {plan.Fits}", "before, after and whether it fits"); Assert.AreEqual(3, a.Count<VRCPhysBone>(), "nothing was merged on the avatar itself"); Assert.AreEqual(plan, PokoUploadCount.Of(a.Root), "asked once more: the same plan");
                c.Settings.Mode = PokoMode.CreateClone; Assert.IsNull(PokoUploadCount.Of(a.Root), "without Apply on Upload");
            }
            finally { VRC.SDKBase.Validation.Performance.AvatarPerformance.ShouldIgnoreComponent = others; }
        }

        // ---------------------------------------------------------------- files and limits

        static PokoSettings Medium => new PokoSettings { Preset = PokoPreset.Medium, Options = PokoOptions.For(PokoPreset.Medium) };
        static TestAvatar Dressed()
        {
            var a = new TestAvatar(); a.Skinned("Shirt", TestAvatar.Material("Red")); a.Skinned("Coat", TestAvatar.Material("Blue")); a.ToggleObject("Hat", "Hat"); a.ToggleObject("Bag", "Bag"); foreach (var n in new[] { "Hat", "Bag" }) a.Skinned(n, Red); a.Descriptor.customizeAnimationLayers = true;
            foreach (var o in EditorUtility.CollectDependencies(new Object[] { a.Root }).Where(o => !(o is GameObject || o is Component))) o.Stored = true; return a;
        }

        [Test("1.2.2 and 1.2.0: a clone or an outfit that Undo brings back without its files is taken away again, one with files stays")]
        public void DropsClonesWithoutFiles() => SafetyTests.Project(new string[0], links =>
        {
            var before = Undo.undoRedoPerformed; SessionState.Clear();
            try
            {
                Undo.undoRedoPerformed = null; typeof(PokoFiles).GetMethod("Watch", Hidden).Invoke(null, null); var a = Dressed(); PokoOptimizedAvatar gone = PokoPreview.Create(a.Root, Medium, out _), stays = PokoPreview.Create(a.Root, Medium, out _); string folder = gone.Folder, name = gone.name; PokoPreview.Remove(gone); Assert.IsFalse(AssetDatabase.IsValidFolder(folder), "its files are in the recycle bin");
                GameObject Back() { var g = new GameObject(name); UnityEngine.SceneManagement.SceneManager.Roots.Add(g); var c = g.AddComponent<PokoOptimizedAvatar>(); c.IsClone = true; c.Folder = folder; return g; }
                var back = Back(); Undo.undoRedoPerformed(); Assert.IsFalse((bool)back, "after Undo"); back = Back(); Undo.undoRedoPerformed(); Assert.IsFalse((bool)back, "after Redo"); Assert.IsTrue((bool)stays && (bool)a.Root, "the other clone and the original");
                // the user has taken the files out of the recycle bin
                System.IO.Directory.CreateDirectory(folder); back = Back(); Undo.undoRedoPerformed(); Assert.IsTrue((bool)back, "with its files it can stay");
            }
            finally { Undo.undoRedoPerformed = before; SessionState.Clear(); }
        });

        [Test("1.1.0: a clone writes its own files and no other ones that the user has changed but not saved")]
        public void SavesOnlyItsOwnFiles() => SafetyTests.Project(new string[0], links =>
        {
            AssetDatabase.Saved.Clear(); var a = Dressed(); var theirs = new HashSet<Object>(EditorUtility.CollectDependencies(new Object[] { a.Root })); foreach (var o in theirs) EditorUtility.SetDirty(o); var clone = PokoPreview.Create(a.Root, Medium, out var report); Assert.AreEqual("", report.Error, "error");
            Assert.IsFalse(AssetDatabase.Saved.Any(theirs.Contains), "files of the user: " + string.Join(", ", AssetDatabase.Saved.Where(theirs.Contains).Select(o => o.name))); foreach (var o in AssetDatabase.Saved.Where(o => o)) Assert.IsTrue(AssetDatabase.GetAssetPath(o).StartsWith(clone.Folder + "/", StringComparison.Ordinal), AssetDatabase.GetAssetPath(o));
        });

        [Test("1.1.0: work on an animator that takes too long is left out, the avatar gets its animator back, and everything else is still done")]
        public void LeavesOutWhatTakesTooLong()
        {
            var seconds = PokoLimit.Seconds;
            try
            {
                foreach (var slow in new[] { true, false })
                {
                    PokoLimit.Seconds = slow ? -1 : seconds; var a = Dressed(); a.Settings.KeepMmd = false; for (var i = 0; i < 12; i++) a.ToggleObject("T" + i, "Hat" + i); a.Looks.RemoveRange(1, a.Looks.Count - 1); var fx = a.NowFx; var names = string.Join(",", a.LayerNames);
                    a.Outfit("MergeMeshes"); a.Baked("MergeToggleLayers", "RemoveUselessLayers"); Assert.AreEqual(slow, names == string.Join(",", a.LayerNames), "layers, slow " + slow); Assert.AreEqual(slow, a.Report.Lines.Any(l => l.Args.Contains("@why.tooMuch")), "the reason"); Assert.AreEqual(slow, a.Report.DebugLines.Any(l => l.Contains("[limit]")), "how long it took"); Assert.AreEqual(3, a.Count<SkinnedMeshRenderer>(), "the shirt and the coat were joined");
                }
            }
            finally { PokoLimit.Seconds = seconds; }
        }
    }
}
