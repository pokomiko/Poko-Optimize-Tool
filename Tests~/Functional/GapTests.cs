using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace VF.Model
{
    /// <summary>The optimizer knows VRCFury by the names of its types and fields.</summary>
    [Managed] public class ArmatureLink { public GameObject propBone; public string removeBoneSuffix = ""; }
    public sealed class VRCFury : MonoBehaviour { public ArmatureLink content = new ArmatureLink(); }
}

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>Savings that used to be missed, and the cases in which they must not be made.</summary>
    [TestGroup("Gaps")]
    public sealed class GapTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static Material Red => TestAvatar.Material("Red");
        static Material Glass(string name) { var m = TestAvatar.Material(name); m.renderQueue = 3000; return m; }

        // ---------------------------------------------------------------- objects and PhysBones

        [Test("An outfit that nothing can switch on goes at the end of a build, when its setup component is gone")]
        public void RemovesHiddenOutfitsInTheLastStage()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", Red);
            a.Skinned("Hidden", TestAvatar.Material("Hidden")).gameObject.SetActive(false);
            a.Skinned("Toggled", TestAvatar.Material("Toggled")).gameObject.SetActive(false);
            a.ToggleObject("Toggled", "Toggled");
            var setup = a.Find("Hidden").gameObject.AddComponent<nadena.dev.modular_avatar.core.ModularAvatarObjectToggle>();
            a.Outfit("RemoveUnusedObjects");
            Assert.IsNotNull(a.Find("Hidden"), "before the build its component could still do something");
            UnityEngine.Object.DestroyImmediate(setup);
            a.Baked("RemoveUnusedObjects");
            Assert.IsNull(a.Find("Hidden"), "nothing can show it any more");
            Assert.IsNotNull(a.Find("Toggled"), "the animator can show this one");
        }

        [Test("A PhysBone that is switched off for good goes, one that is on stays")]
        public void RemovesDeadPhysBones()
        {
            foreach (var on in new[] { true, false })
            {
                var a = new TestAvatar();
                var ribbon = TestAvatar.Chain("Ribbon", a.Chest, 3);
                a.Skinned("Skirt", a.Root.transform, ribbon, Red);
                TestAvatar.PhysBone(ribbon[0]).enabled = on;
                a.Outfit("RemoveUnusedPhysBones");
                Assert.AreEqual(on ? 1 : 0, a.Count<VRCPhysBone>(), on ? "on" : "off");
            }
        }

        [Test("StopHiddenPhysBones leaves a PhysBone alone when its path leads to another object")]
        public void KeepsPhysBonesOfTwins()
        {
            var a = new TestAvatar();
            TestAvatar.Chain("Ribbon", a.Chest, 1);
            var second = TestAvatar.Chain("Ribbon", a.Chest, 3);
            a.Skinned("Skirt", a.Root.transform, second, Red).gameObject.SetActive(false);
            var bone = TestAvatar.PhysBone(second[0]);
            a.ToggleObject("Skirt", "Skirt");
            a.Baked("StopHiddenPhysBones");
            Assert.IsTrue(bone.enabled, "no curve could switch it on again");
            a.Expect("log.pbHidden", null);
        }

        [Test("An Armature Link only holds back PhysBones with names that it can join")]
        public void ArmatureLinkOnlyBlocksItsOwnBones()
        {
            // without a suffix VRCFury takes what the linked bone has more in its name than the bone it joins
            foreach (var (linked, suffix, told) in new[] { (false, "", true), (true, "", true), (true, "_Hat", true), (false, "_Hat", true), (true, ".Hat", false), (false, ".Hat", false) })
            {
                var a = new TestAvatar();
                var ribbons = new[] { .1f, .2f }.Select((x, i) => TestAvatar.Chain("Ribbon" + i, a.Chest, 3, x)).ToArray();
                a.Skinned("Skirt", a.Root.transform, ribbons.SelectMany(r => r).ToArray(), Red);
                foreach (var r in ribbons) TestAvatar.PhysBone(r[0]);
                // the same names a second time, somewhere else on the avatar
                var other = TestAvatar.Bone(told ? "Other" : a.Chest.name + suffix, a.Root.transform);
                TestAvatar.Chain("Ribbon0" + suffix, other, 1); TestAvatar.Chain("Ribbon1" + suffix, other, 1);
                var hat = TestAvatar.Bone("HatArmature", a.Root.transform);
                var link = hat.gameObject.AddComponent<VF.Model.VRCFury>().content;
                link.propBone = linked ? other.gameObject : hat.gameObject; link.removeBoneSuffix = told ? suffix : "";
                a.Outfit("MergePhysBones");
                Assert.AreEqual(linked ? 2 : 1, a.Count<VRCPhysBone>(), linked ? "these bones get joined by name" : "the link has nothing to do with them");
            }
        }

        // ---------------------------------------------------------------- meshes

        [Test("MergeMeshes: see-through meshes of one queue stay apart without a look, and the others are joined anyway")]
        public void SplitsSeeThroughMeshesInTheLastStage()
        {
            var a = new TestAvatar();
            foreach (var m in new[] { Red, TestAvatar.Material("Blue"), Glass("Lace"), Glass("Veil") }) a.Skinned(m.name, m);
            a.ToggleObject("Outfit", "Red", "Blue", "Lace", "Veil");
            a.Baked("MergeMeshes");
            Assert.AreEqual(2, a.Count<Renderer>(), "renderers");
            Assert.IsTrue(a.Root.GetComponentsInChildren<Renderer>(true).All(r => r.sharedMaterials.Count(m => m.renderQueue == 3000) == 1), "one see-through material each");
        }

        [Test("MergeStaticMeshes: a hat that one toggle shows together with the shirt joins it at the end of a build")]
        public void MergesAccessoriesInTheLastStage()
        {
            foreach (var together in new[] { true, false })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", Red);
                TestAvatar.Static("Hat", a.Chest, TestAvatar.Material("Blue"));
                if (together) a.ToggleObject("Outfit", "Shirt", "Hips/Chest/Hat"); else { a.ToggleObject("Shirt", "Shirt"); a.ToggleObject("Hat", "Hips/Chest/Hat"); }
                a.Baked("MergeMeshes", "MergeStaticMeshes");
                Assert.AreEqual(together ? 1 : 2, a.Count<Renderer>(), together ? "always shown together" : "a toggle each");
                Assert.IsNotNull(a.Find("Hat"), "its object stays as a bone");
            }
        }

        [Test("MergeStaticMeshes: the bounds have room for an accessory wherever its bone goes")]
        public void MakesRoomForAccessories()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", Red);
            var hand = TestAvatar.Chain("Arm", a.Chest, 3)[2];
            var far = a.Hips.InverseTransformPoint(TestAvatar.Static("Sword", hand, TestAvatar.Material("Blue")).transform.position).magnitude;
            a.Outfit("MergeMeshes", "MergeStaticMeshes");
            var bounds = ((SkinnedMeshRenderer)a.Only).localBounds;
            foreach (var side in new[] { Vector3.up, Vector3.right, Vector3.forward }) Assert.IsTrue(Vector3.Dot(bounds.max, side) >= far && Vector3.Dot(bounds.min, side) <= -far, "room towards " + side);
        }

        static Shader Lil(params string[] settings) { var s = new Shader { name = "lilToon" }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one).With("_IDMaskFrom", ShaderPropertyType.Int, 8); foreach (var n in settings) s.With(n, ShaderPropertyType.Int); return s; }

        [Test("A mesh whose shader knows vertices by their number is never built again, others are")]
        public void KeepsVertexNumbers()
        {
            foreach (var from in new[] { 8, 0 })
                foreach (var option in new[] { "RemoveBlendShapes", "MergeSlots" })
                    foreach (var last in new[] { false, true })
                    {
                        if (last && option == "MergeSlots") continue;
                        var a = new TestAvatar();
                        var mask = TestAvatar.Material("Mask", null, Lil("_IDMaskCompile", "_IDMask1"));
                        mask.SetInteger("_IDMaskCompile", 1); mask.SetInteger("_IDMask1", 1); mask.SetInteger("_IDMaskFrom", from);
                        var blue = TestAvatar.Material("Blue");
                        var mesh = a.Skinned("Body", mask, blue, blue).sharedMesh;
                        TestAvatar.Shape((SkinnedMeshRenderer)a.Only, "Unused", Vector3.up);
                        if (last) a.Baked(option); else a.Outfit(option);
                        Assert.AreEqual(from == 8, ((SkinnedMeshRenderer)a.Only).sharedMesh == mesh, option + (last ? " at the end" : "") + ", mask from " + from);
                    }
        }

        [Test("A mesh with a shader that deforms it stays alone in both stages")]
        public void KeepsDeformingShadersApart()
        {
            var baked = new Shader { name = "Some/Toon" }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one).With("_SPS_Bake", ShaderPropertyType.Texture);
            foreach (var on in new[] { true, false })
                foreach (var last in new[] { false, true })
                {
                    var a = new TestAvatar();
                    var special = TestAvatar.Material("Special", null, baked);
                    if (on) special.SetTexture("_SPS_Bake", TestAvatar.Texture("bake"));
                    a.Skinned("Shirt", Red); a.Skinned("Special", special);
                    if (last) a.Baked("MergeMeshes"); else a.Outfit("MergeMeshes");
                    Assert.AreEqual(on ? 2 : 1, a.Count<Renderer>(), (on ? "with" : "without") + " its picture" + (last ? " at the end" : ""));
                }
            // a shader says so itself when it needs the mesh as it is
            foreach (var last in new[] { false, true })
            {
                var a = new TestAvatar(); var alone = TestAvatar.Material("Alone"); alone.SetOverrideTag("DisableBatching", "True"); a.Skinned("Shirt", Red); a.Skinned("Special", alone);
                if (last) a.Baked("MergeMeshes"); else a.Outfit("MergeMeshes");
                Assert.AreEqual(2, a.Count<Renderer>(), "forbids batching" + (last ? " at the end" : ""));
            }
        }

        [Test("An accessory with an effect that measures from its own place stays alone")]
        public void KeepsEffectsByPlace()
        {
            foreach (var mode in new[] { 5, 1 })
                foreach (var last in new[] { false, true })
                {
                    var a = new TestAvatar();
                    var glow = TestAvatar.Material("Glow", null, Lil("_UseEmission", "_UseAudioLink", "_AudioLink2Emission", "_AudioLinkUVMode"));
                    foreach (var n in new[] { "_UseEmission", "_UseAudioLink", "_AudioLink2Emission" }) glow.SetInteger(n, 1);
                    glow.SetInteger("_AudioLinkUVMode", mode);
                    a.Skinned("Shirt", Red); TestAvatar.Static("Hat", a.Chest, glow);
                    if (last) a.Baked("MergeMeshes", "MergeStaticMeshes"); else a.Outfit("MergeMeshes", "MergeStaticMeshes");
                    Assert.AreEqual(mode == 5 ? 2 : 1, a.Count<Renderer>(), "mode " + mode + (last ? " at the end" : ""));
                }
        }

        [Test("One mesh that looks different when it is joined does not keep the others apart")]
        public void JoinsAroundAMisfit()
        {
            for (var odd = -1; odd < 8; odd++)
            {
                var a = new TestAvatar();
                var set = Enumerable.Range(0, 6).Select(i => (Renderer)a.Skinned("Mesh" + i, TestAvatar.Material("m" + i))).Concat(Enumerable.Range(6, 2).Select(i => (Renderer)TestAvatar.Static("Mesh" + i, a.Chest, TestAvatar.Material("m" + i)))).ToList();
                var alone = set.Take(6).ToList();
                var joined = new List<List<Renderer>>();
                var tries = 0;
                Assert.IsTrue(PokoFinish.JoinParts(set, (part, keep) => { tries++; if (odd >= 0 && part.Contains(set[odd])) return false; if (keep) joined.Add(part.ToList()); return true; }, alone), "something is joined");
                var all = joined.SelectMany(j => j).ToList();
                Assert.AreEqual(all.Count, all.Distinct().Count(), "nothing is joined twice");
                Assert.IsTrue(joined.All(j => j.Count > 1 && j.Any(r => r is SkinnedMeshRenderer)), "only real merges");
                Assert.IsFalse(alone.Any(all.Contains), "what was joined is not built again");
                Assert.AreEqual(1, joined.Count, "the others become one mesh");
                Assert.AreEqual(odd < 0 ? 8 : 7, all.Count, "joined without " + odd);
                Assert.IsTrue(tries <= 6, "pictures without " + odd + ": " + tries);
            }
        }

        [Test("New slots and UVs on a mesh of this tool give the same mesh as building it again")]
        public void RepaintsLikeBuilding()
        {
            var a = new TestAvatar();
            var r = a.Skinned("Shirt", Red, TestAvatar.Material("Blue"), TestAvatar.Material("Green"));
            TestAvatar.Shape(r, "Wide", Vector3.right, 50);
            PokoMeshBuilder.Part Part()
            {
                var p = PokoMeshBuilder.Part.Of(r);
                p.OutSlot = new[] { 0, 1, 0 };
                p.Move = Enumerable.Range(0, 3).Select(s => Enumerable.Repeat(s - 1, p.Mesh.vertexCount).ToArray()).ToArray();
                p.Moves = new List<Vector4> { new Vector4(.5f, .5f, 0, .5f), new Vector4(.25f, .25f, .5f, 0) };
                return p;
            }
            Mesh quick = PokoMeshBuilder.Repaint(Part(), 2), full = PokoMeshBuilder.Build(new PokoUsage(a.Root, new PokoClips(new AnimationClip[0])), "x", new List<PokoMeshBuilder.Part> { Part() }, 2, new List<PokoMeshBuilder.Shape> { new PokoMeshBuilder.Shape { Name = "Wide", Sources = { (0, 0) } } }).Mesh;
            string[] Corners(Mesh m, int slot) { var p = m.vertices; var uv = m.uv; var d = new Vector3[p.Length]; m.GetBlendShapeFrameVertices(0, 0, d, null, null); return m.GetIndices(slot).Select(v => p[v] + " " + uv[v] + " " + d[v]).ToArray(); }
            for (var slot = 0; slot < 2; slot++) Assert.SequenceEqual(Corners(full, slot), Corners(quick, slot), "slot " + slot);
            // one vertex in two slots that go to different places needs to be there twice
            var shared = Part();
            shared.Mesh.SetTriangles(new[] { 0, 1, 2 }, 1);
            Assert.IsNull(PokoMeshBuilder.Repaint(shared, 2), "a vertex with two places");
        }

        // ---------------------------------------------------------------- toggles of Modular Avatar

        /// <summary>Two toggles that only write the value that is not normal, above a layer with the normal values.</summary>
        static TestAvatar Reactive(float normal)
        {
            var a = new TestAvatar();
            a.Settings.KeepMmd = false;
            foreach (var name in new[] { "Shirt", "Shoes" }) a.Skinned(name, TestAvatar.Material(name));
            a.AddLayer("Defaults", new AnimatorState { name = "Defaults", motion = TestAvatar.Clip("Defaults", ("Shirt", typeof(GameObject), "m_IsActive", normal), ("Shoes", typeof(GameObject), "m_IsActive", normal)) });
            foreach (var name in new[] { "Shirt", "Shoes" }) a.Toggle(name, null, TestAvatar.Clip(name + " off", (name, typeof(GameObject), "m_IsActive", 0)));
            return a;
        }

        [Test("MergeToggleLayers: toggles above a layer with the normal values become one")]
        public void MergesTogglesAboveDefaults()
        {
            var a = Reactive(1);
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", "2");
            Assert.SequenceEqual(new[] { "Base", "Defaults", PokoInfo.Title }, a.LayerNames, "layers");
        }

        [Test("MergeToggleLayers: toggles become one when the layer below them has other values than the avatar")]
        public void MergesTogglesAboveOtherValues()
        {
            var a = Reactive(0);
            // the merged layer takes the values of the layer below, and Baked compares the looks before and after
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", "2");
            Assert.SequenceEqual(new[] { "Base", "Defaults", PokoInfo.Title }, a.LayerNames, "layers");
        }

        [Test("MergeToggleLayers: a whole number that the animator has with decimals counts like one without")]
        public void MergesTogglesWithFloatNumbers()
        {
            var a = new TestAvatar();
            a.Settings.KeepMmd = false;
            a.Looks.Clear();
            a.Descriptor.customExpressions = true;
            a.Descriptor.expressionParameters = ScriptableObject.CreateInstance<VRCExpressionParameters>();
            a.Descriptor.expressionParameters.parameters = new[] { new VRCExpressionParameters.Parameter { name = "Outfit", valueType = VRCExpressionParameters.ValueType.Int } };
            a.Fx.parameters = new[] { new AnimatorControllerParameter { name = "Outfit", type = AnimatorControllerParameterType.Float } };
            for (var i = 1; i < 3; i++)
            {
                a.Skinned("Dress" + i, TestAvatar.Material("Dress" + i));
                AnimatorState off = new AnimatorState { name = "Off", motion = TestAvatar.Clip("off" + i, ("Dress" + i, typeof(GameObject), "m_IsActive", 0)) }, on = new AnimatorState { name = "On", motion = TestAvatar.Clip("on" + i, ("Dress" + i, typeof(GameObject), "m_IsActive", 1)) };
                AnimatorCondition When(AnimatorConditionMode mode, float than) => new AnimatorCondition { mode = mode, threshold = than, parameter = "Outfit" };
                off.transitions = new[] { new AnimatorStateTransition { destinationState = on, conditions = new[] { When(AnimatorConditionMode.Greater, i - .5f), When(AnimatorConditionMode.Less, i + .5f) } } };
                on.transitions = new[] { new AnimatorStateTransition { destinationState = off, conditions = new[] { When(AnimatorConditionMode.Less, i - .5f) } }, new AnimatorStateTransition { destinationState = off, conditions = new[] { When(AnimatorConditionMode.Greater, i + .5f) } } };
                a.AddLayer("Dress" + i, off, on);
            }
            for (var value = 0; value < 3; value++) a.Looks.Add(new Dictionary<string, float> { ["Outfit"] = value });
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", "2");
        }

        // ---------------------------------------------------------------- textures

        [Test("lilToon: only AudioLink and dissolve settings that read a UV keep a material out of an Atlas")]
        public void PacksAudioLinkByAngle()
        {
            var shader = new Shader { name = "lilToon" }.With("_MainTex", ShaderPropertyType.Texture).With("_UseEmission", ShaderPropertyType.Float).With("_UseAudioLink", ShaderPropertyType.Float).With("_AudioLink2Emission", ShaderPropertyType.Float)
                .With("_AudioLinkUVMode", ShaderPropertyType.Float, 1).With("_AudioLink2Vertex", ShaderPropertyType.Float).With("_AudioLinkVertexUVMode", ShaderPropertyType.Float, 1)
                .With("_DissolveParams", ShaderPropertyType.Vector, 0, Vector4.zero).With("_DissolveNoiseMask", ShaderPropertyType.Texture);
            string Why(Action<Material> change, params string[] animated)
            {
                var m = new Material(shader);
                foreach (var on in new[] { "_UseEmission", "_UseAudioLink", "_AudioLink2Emission" }) m.SetFloat(on, 1);
                change(m);
                return PokoShader.Of(m).WhyNotPack(m, new HashSet<string>(animated));
            }
            foreach (var mode in new[] { 0, 1, 5 }) Assert.IsNull(Why(m => m.SetFloat("_AudioLinkUVMode", mode)), "mode " + mode);
            foreach (var mode in new[] { 2, 3, 4 }) Assert.AreEqual("why.uvEffect", Why(m => m.SetFloat("_AudioLinkUVMode", mode)), "mode " + mode);
            Assert.AreEqual("why.uvEffect", Why(m => { }, "_AudioLinkUVMode"), "animated mode");
            Assert.AreEqual("why.uvEffect", Why(m => { m.SetFloat("_AudioLink2Vertex", 1); m.SetFloat("_AudioLinkVertexUVMode", 2); }), "vertices by UV");
            Assert.IsNull(Why(m => m.SetVector("_DissolveParams", new Vector4(3, 0, .5f, .1f))), "dissolve by place");
            Assert.AreEqual("why.uvEffect", Why(m => m.SetVector("_DissolveParams", new Vector4(2, 0, .5f, .1f))), "dissolve by UV");
            Assert.AreEqual("why.uvEffect", Why(m => { m.SetVector("_DissolveParams", new Vector4(3, 0, .5f, .1f)); m.SetTexture("_DissolveNoiseMask", TestAvatar.Texture("noise")); }), "noise");

            Material on = new Material(shader), off = new Material(shader);
            foreach (var m in new[] { on, off }) { m.SetFloat("_UseEmission", 1); m.SetFloat("_AudioLink2Emission", 1); }
            on.SetFloat("_UseAudioLink", 1);
            Assert.IsFalse(PokoMaterials.Same(on, off, new HashSet<string>()), "with and without AudioLink are different");
        }

        [Test("lilToon: materials with and without an ID mask or UDIM discard are different")]
        public void ComparesMasks()
        {
            var shader = Lil("_IDMaskCompile", "_IDMask1", "_UDIMDiscardCompile", "_UDIMDiscardRow0_0");
            bool Same(params string[] on)
            {
                Material a = new Material(shader), b = new Material(shader);
                foreach (var n in on) a.SetInteger(n, 1);
                return PokoMaterials.Same(a, b, new HashSet<string>());
            }
            Assert.IsFalse(Same("_IDMaskCompile", "_IDMask1"), "ID mask");
            Assert.IsFalse(Same("_UDIMDiscardCompile", "_UDIMDiscardRow0_0"), "UDIM discard");
            Assert.IsTrue(Same("_IDMask1", "_UDIMDiscardRow0_0"), "settings of something that is off");
        }

        [Test("MergeMaterials: copies of one picture become one texture, and then equal materials become one")]
        public void SharesEqualTextures()
        {
            var real = PokoMaterials.SamePicture;
            try
            {
                foreach (var how in new[] { "equal", "other pixels", "other filter", "kept" })
                {
                    PokoMaterials.SamePicture = (x, y) => how != "other pixels";
                    var a = new TestAvatar();
                    Texture2D Picture() { var t = TestAvatar.Texture("picture"); var h = new Hash128(); h.Append("picture"); t.imageContentsHash = h; return t; }
                    Texture2D one = Picture(), two = Picture();
                    if (how == "other filter") two.filterMode = FilterMode.Point;
                    if (how == "kept") a.Settings.KeptTextures.Add(two);
                    a.Skinned("Shirt", TestAvatar.Material("First", one)); a.Skinned("Shoes", TestAvatar.Material("Second", two));
                    a.Outfit("MergeMaterials");
                    Assert.AreEqual(how == "equal" ? 1 : 2, a.Root.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial.GetTexture("_MainTex")).Distinct().Count(), "textures, " + how);
                    Assert.AreEqual(how == "equal" ? 1 : 2, a.Root.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial).Distinct().Count(), "materials, " + how);
                }
            }
            finally { PokoMaterials.SamePicture = real; }
        }

        [Test("A Quest clone that is uploaded for the PC gets small opaque textures")]
        public void AdaptsOpaqueTextures()
        {
            Assert.AreEqual(TextureFormat.DXT1, PokoAdapt.Format(5.12f, false, false, () => true), "opaque");
            Assert.AreEqual(TextureFormat.BC7, PokoAdapt.Format(5.12f, false, false, () => false), "see-through");
            Assert.AreEqual(TextureFormat.BC7, PokoAdapt.Format(8, false, false, () => true), "chosen for its quality");
            Assert.AreEqual(TextureFormat.BC5, PokoAdapt.Format(5.12f, false, true, () => true), "normal map");
            Assert.AreEqual(TextureFormat.ASTC_5x5, PokoAdapt.Format(4, true, false, () => true), "the other way");
        }

        [Test("Steps of the animator say whether they changed something")]
        public void AnimatorStepsReportChanges()
        {
            foreach (var change in new[] { true, false })
            {
                var a = Reactive(1);
                if (!change) a.Fx.layers = a.Fx.layers.Take(2).ToArray();
                a.Settings.Options.MergeToggleLayers = true;
                PokoClips before = null; var same = false;
                PokoOptimizer now = null;
                PokoOptimizer.Failing = step => { if (step == "scan") return; if (before == null) before = now.Clips; else same = now.Clips == before; };
                try { a.Run(o => { now = o; o.Settings.Options.RemoveUnusedPhysBones = true; o.Baked(); same = o.Clips == before; }); }
                finally { PokoOptimizer.Failing = null; }
                Assert.AreEqual(!change, same, change ? "read again" : "nothing to read again");
            }
        }

        [Test("An outfit that is switched off stays while a visible mesh needs one of its bones")]
        public void KeepsHiddenOutfitsWithSharedBones()
        {
            foreach (var shared in new[] { true, false })
            {
                var a = new TestAvatar();
                var outfit = TestAvatar.Bone("Outfit", a.Root.transform);
                var bone = TestAvatar.Bone("Sleeve", outfit);
                a.Skinned("Inside", outfit, new[] { bone }, Red);
                a.Skinned("Shirt", a.Root.transform, shared ? new[] { a.Hips, bone } : new[] { a.Hips }, TestAvatar.Material("Blue"));
                outfit.gameObject.SetActive(false);
                a.Outfit("RemoveUnusedObjects");
                Assert.AreEqual(shared, (bool)a.Find("Outfit"), shared ? "its bone is needed" : "nothing needs it");
            }
        }

        [Test("Parts on an Atlas get the same places as when every position is tried one by one")]
        public void PacksLikeOneByOne()
        {
            var sheets = typeof(PokoOptimizer).Assembly.GetType("PokoOptimizedTool.PokoSheets");
            var shape = sheets.GetNestedType("Shape", Hidden);
            var pack = sheets.GetMethod("Pack", Hidden);
            var random = new System.Random(7);
            for (var run = 0; run < 40; run++)
            {
                int width = new[] { 20, 63, 64, 65, 100, 128, 200 }[run % 7], rows = 90;
                var parts = Enumerable.Range(0, 25).Select(_ =>
                {
                    var size = new Vector2Int(random.Next(1, run % 3 == 0 ? Math.Min(width, 90) : 18) , random.Next(1, 9));
                    var min = new Vector2Int(random.Next(-5, 5), random.Next(-5, 5));
                    var s = Activator.CreateInstance(shape, min, size);
                    for (var y = 0; y < size.y; y++) for (var x = 0; x < size.x; x++) if (random.Next(3) > 0) shape.GetMethod("Add").Invoke(s, new object[] { x + min.x, y + min.y });
                    return s;
                }).ToArray();
                var order = Array.CreateInstance(shape, parts.Length);
                parts.CopyTo(order, 0);
                var (places, _) = ((Vector2Int[], int))pack.Invoke(null, new object[] { order, width, rows });

                var used = new bool[width, rows];
                var expected = new List<Vector2Int>();
                foreach (var s in parts)
                {
                    var min = (Vector2Int)shape.GetField("Min").GetValue(s); var size = (Vector2Int)shape.GetField("Size").GetValue(s);
                    var cells = ((Vector2Int[])shape.GetProperty("Cells").GetValue(s)).Select(c => new Vector2Int(c.x - min.x, c.y - min.y)).ToArray();
                    var at = (from y in Enumerable.Range(0, rows - size.y + 1) from x in Enumerable.Range(0, width - size.x + 1) where cells.All(c => !used[x + c.x, y + c.y]) select (Vector2Int?)new Vector2Int(x, y)).FirstOrDefault();
                    if (at == null) { expected = null; break; }
                    expected.Add(at.Value);
                    foreach (var c in cells) used[at.Value.x + c.x, at.Value.y + c.y] = true;
                }
                Assert.AreEqual(expected == null, places == null, $"run {run}: there is room");
                if (expected != null) Assert.SequenceEqual(expected, places, $"run {run}, width {width}");
            }
        }

        [Test("Image files that are not needed make room for the ones that are")]
        public void ReadAheadForgetsSkippedFiles()
        {
            var folder = Path.Combine(Path.GetTempPath(), "poko-ahead-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var files = Enumerable.Range(0, 60).Select(i => Path.Combine(folder, i + ".png")).ToArray();
                foreach (var f in files) File.WriteAllBytes(f, new byte[4]);
                using (var ahead = new PokoAhead())
                {
                    var open = (System.Collections.IDictionary)typeof(PokoAhead).GetField("_open", Hidden).GetValue(ahead);
                    var most = (long)typeof(PokoAhead).GetField("Most", Hidden).GetValue(null);
                    ahead.Expect(files.Select(f => (f, most / 10)));
                    for (var i = 0; i < files.Length; i += 3)
                    {
                        if (i > 0) Assert.IsTrue(open.Contains(files[i]), "file " + i + " was read in advance");
                        ahead.Take(files[i]);
                        Assert.IsTrue(open.Count <= 10, "no more than there is room for");
                    }
                }
            }
            finally
            {
                // a file that is no longer wanted can still be open for a moment
                for (var n = 0; ; n++)
                    try { Directory.Delete(folder, true); break; }
                    catch (IOException) when (n < 100) { System.Threading.Thread.Sleep(20); }
            }
        }

        // ---------------------------------------------------------------- forecast

        [Test("The forecast of the PhysBones notices when an object is switched on or off")]
        public void ForecastSeesSwitches()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", Red);
            string Key() => (string)typeof(PokoUploadCount).GetMethod("Key", Hidden).Invoke(null, new object[] { a.Root, a.Settings });
            var before = Key();
            Assert.AreEqual(before, Key(), "nothing changed");
            a.Find("Shirt").gameObject.SetActive(false);
            Assert.IsTrue(before != Key(), "switched off");
            before = Key();
            a.Skinned("Shoes", Red);
            Assert.IsTrue(before != Key(), "another mesh");
            before = Key();
            a.Fx.layers = new AnimatorControllerLayer[0];
            a.Toggle("Shirt", null, TestAvatar.Clip("on", ("Shirt", typeof(GameObject), "m_IsActive", 1)));
            Assert.IsTrue(before != Key(), "a new animation");
            before = Key();
            a.Find("Shirt").gameObject.AddComponent<nadena.dev.modular_avatar.core.ModularAvatarObjectToggle>();
            Assert.IsTrue(before != Key(), "a menu of another tool");
        }
    }
}
