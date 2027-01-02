using System;
using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>Single steps that must leave something alone because it would move or react in another way.</summary>
    [TestGroup("Steps")]
    public sealed class StepTests
    {
        static Material Red => TestAvatar.Material("Red");

        /// <summary>Components of other tools, as Avatar Optimizer has them.</summary>
        [RequireComponent(typeof(VRCPhysBone))] sealed class NeedsPhysBone : MonoBehaviour { }
        [RequireComponent(typeof(Transform))] sealed class NeedsNothing : MonoBehaviour { }

        // ---------------------------------------------------------------- PhysBones

        [Test("An unused PhysBone below another one goes, and the one above does not get its bones")]
        public void KeepsForksOfOuterPhysBones()
        {
            var a = new TestAvatar();
            var tail = TestAvatar.Chain("Tail", a.Hips, 4);
            var ribbon = TestAvatar.Chain("Ribbon", tail[1], 2, .1f);
            a.Skinned("Mesh", a.Root.transform, tail, TestAvatar.Material("Red"));
            var outer = TestAvatar.PhysBone(tail[0]); TestAvatar.PhysBone(ribbon[0]);
            string Bones() { outer.InitTransforms(true); return string.Join(" ", outer.bones.Select(x => x.transform.name + x.childCount)); }
            var before = Bones();
            a.Outfit("RemoveUnusedPhysBones");
            Assert.AreEqual(1, a.Count<VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone>(), "the unused one is gone");
            Assert.AreEqual(before, Bones(), "the chain above");
        }

        [Test("A mesh of a second outfit with the same name does not follow the toggle of the first")]
        public void KeepsSecondOutfitOfTheSameNameVisible()
        {
            foreach (var toggled in new[] { true, false })
            {
                var a = new TestAvatar();
                var one = TestAvatar.Bone("Outfit", a.Root.transform); var two = TestAvatar.Bone("Outfit", a.Root.transform);
                a.Skinned("Shirt", one, new[] { a.Hips }, TestAvatar.Material("Red"));
                a.Skinned("Shoes", two, new[] { a.Chest }, TestAvatar.Material("Shoes"));
                if (toggled) a.ToggleObject("Show", "Outfit");
                a.Baked("MergeMeshes");
                Assert.AreEqual(toggled ? 2 : 1, a.Count<Renderer>(), toggled ? "only the first is switched" : "nothing switches them");
            }
        }

        [Test("MergePhysBones: a PhysBone that another component requires stays, because Unity would not remove it")]
        public void KeepsRequiredPhysBones()
        {
            foreach (var required in new[] { true, false })
            {
                var a = new TestAvatar();
                var ribbons = new[] { .1f, .2f }.Select((x, i) => TestAvatar.Chain("Ribbon" + i, a.Chest, 3, x)).ToArray();
                a.Skinned("Skirt", a.Root.transform, ribbons.SelectMany(r => r).ToArray(), Red);
                foreach (var r in ribbons)
                {
                    TestAvatar.PhysBone(r[0]);
                    if (required) r[0].gameObject.AddComponent<NeedsPhysBone>(); else r[0].gameObject.AddComponent<NeedsNothing>();
                }
                a.Outfit("MergePhysBones");
                Assert.AreEqual(required ? 2 : 1, a.Count<VRCPhysBone>(), required ? "required" : "another component");
            }
        }

        [Test("RemoveEndBones: without MergePhysBones the greyed out MergeGrabbable does not change the length of a tip")]
        public void KeepsLengthOfTips()
        {
            foreach (var merge in new[] { false, true })
            {
                var a = new TestAvatar();
                var root = TestAvatar.Bone("Ribbons", a.Chest);
                var ribbons = new[] { .1f, .2f }.Select((x, i) => TestAvatar.Chain("Ribbon" + i, root, 2, x)).ToArray();
                a.Skinned("Skirt", a.Root.transform, ribbons.SelectMany(r => r).ToArray(), Red);
                TestAvatar.Bone("End0", ribbons[0][1], 0, -.1f); TestAvatar.Bone("End1", ribbons[1][1], 0, -.103f);
                TestAvatar.PhysBone(root);
                a.Outfit(merge ? new[] { "RemoveEndBones", "MergeGrabbable", "MergePhysBones" } : new[] { "RemoveEndBones", "MergeGrabbable" });
                Assert.AreEqual(merge, !a.Find("End0") && !a.Find("End1"), merge ? "both options" : "only the greyed out one");
            }
        }

        // ---------------------------------------------------------------- objects

        [Test("RemoveUnusedObjects: a hidden object at the end of a chain stays, because the bone above swings towards it")]
        public void KeepsHiddenObjectsOfChains()
        {
            foreach (var swings in new[] { true, false })
            {
                var a = new TestAvatar();
                var ear = TestAvatar.Chain("Ear", a.Chest, 3);
                a.Skinned("Hair", a.Root.transform, ear, Red);
                if (swings) TestAvatar.PhysBone(ear[0]);
                TestAvatar.Static("Earring", ear[2], TestAvatar.Material("Gold")).gameObject.SetActive(false);
                a.Outfit("RemoveUnusedObjects");
                Assert.AreEqual(swings ? 1 : 0, ear[2].childCount, swings ? "with a PhysBone" : "without one");
            }
        }

        [Test("RemoveUnusedObjects: a hidden outfit goes together with its own PhysBones")]
        public void RemovesHiddenOutfitsWithPhysBones()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", Red);
            var outfit = TestAvatar.Bone("Outfit", a.Root.transform);
            var ribbon = TestAvatar.Chain("Ribbon", outfit, 3);
            a.Skinned("Skirt", outfit, ribbon, TestAvatar.Material("Blue"));
            TestAvatar.PhysBone(ribbon[0]);
            outfit.gameObject.SetActive(false);
            a.Outfit("RemoveUnusedObjects");
            Assert.IsNull(a.Find("Outfit"), "nothing else needs it");
        }

        // ---------------------------------------------------------------- animator

        /// <summary>Two dresses that are shown by comparing one whole number.</summary>
        static TestAvatar Numbers((AnimatorConditionMode mode, float than) on, (AnimatorConditionMode mode, float than) off, AnimatorControllerParameterType type, float normal, float[] menu, params float[] looks)
        {
            var a = new TestAvatar();
            a.Settings.KeepMmd = false;
            a.Looks.Clear();
            a.Descriptor.customExpressions = true;
            a.Descriptor.expressionParameters = ScriptableObject.CreateInstance<VRCExpressionParameters>();
            a.Descriptor.expressionParameters.parameters = new[] { new VRCExpressionParameters.Parameter { name = "Number", valueType = VRCExpressionParameters.ValueType.Int, defaultValue = normal } };
            a.Descriptor.expressionsMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            a.Descriptor.expressionsMenu.controls = menu.Select(v => new VRCExpressionsMenu.Control { type = VRCExpressionsMenu.Control.ControlType.Toggle, value = v, parameter = new VRCExpressionsMenu.Control.Parameter { name = "Number" } }).ToList();
            a.Fx.parameters = new[] { new AnimatorControllerParameter { name = "Number", type = type, defaultInt = (int)normal, defaultFloat = normal } };
            for (var i = 0; i < 2; i++)
            {
                a.Skinned("Dress" + i, TestAvatar.Material("Dress" + i));
                AnimatorState no = new AnimatorState { name = "Off", motion = TestAvatar.Clip("off" + i, ("Dress" + i, typeof(GameObject), "m_IsActive", 0)) }, yes = new AnimatorState { name = "On", motion = TestAvatar.Clip("on" + i, ("Dress" + i, typeof(GameObject), "m_IsActive", 1)) };
                AnimatorStateTransition To(AnimatorState to, (AnimatorConditionMode mode, float than) when) => new AnimatorStateTransition { destinationState = to, conditions = new[] { new AnimatorCondition { mode = when.mode, threshold = when.than, parameter = "Number" } } };
                no.transitions = new[] { To(yes, on) };
                yes.transitions = new[] { To(no, off) };
                a.AddLayer("Dress" + i, no, yes);
            }
            foreach (var v in looks) a.Looks.Add(new Dictionary<string, float> { ["Number"] = v });
            return a;
        }

        [Test("MergeToggleLayers: a number that only comes from outside keeps its layers, whatever its normal value is")]
        public void KeepsLayersWithNumbersFromOutside()
        {
            foreach (var type in new[] { AnimatorControllerParameterType.Int, AnimatorControllerParameterType.Float })
                foreach (var normal in new[] { 0f, 150f })
                    foreach (var menu in new[] { new float[0], new[] { 1f } })
                    {
                        // the value between the limit and the next known number must not become half of both
                        var a = Numbers((AnimatorConditionMode.Greater, 100), (AnimatorConditionMode.Less, 50), type, normal, menu, 0, 49, 101, 120, 200);
                        a.Baked("MergeToggleLayers");
                        a.Expect("log.toggleLayers", null);
                    }
        }

        [Test("MergeToggleLayers: numbers that a menu sets on both sides of the limit still become one layer")]
        public void MergesLayersWithNumbersOfMenus()
        {
            var a = Numbers((AnimatorConditionMode.Greater, 0), (AnimatorConditionMode.Less, 1), AnimatorControllerParameterType.Int, 0, new[] { 3f }, 0, 3);
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", "2");
        }

        [Test("MergeToggleLayers: the first and the last number of a menu become one layer with the others")]
        public void MergesTheEndsOfAMenu()
        {
            foreach (var bracket in new[] { false, true })
            {
                var a = Numbers((AnimatorConditionMode.Equals, 0), (AnimatorConditionMode.Less, 0), AnimatorControllerParameterType.Int, 0, new[] { 0f, 1 }, 0, 1);
                var layers = a.Fx.layers;
                for (var i = 0; i < 2; i++)
                {
                    AnimatorCondition When(AnimatorConditionMode mode, int than) => new AnimatorCondition { mode = mode, threshold = than, parameter = "Number" };
                    var states = layers[layers.Length - 2 + i].stateMachine.states.Select(s => s.state).ToArray();
                    states[0].transitions = new[] { new AnimatorStateTransition { destinationState = states[1], conditions = bracket ? new[] { When(AnimatorConditionMode.Greater, i - 1), When(AnimatorConditionMode.Less, i + 1) } : new[] { When(AnimatorConditionMode.Equals, i) } } };
                    states[1].transitions = new[] { AnimatorConditionMode.Greater, AnimatorConditionMode.Less }.Select(m => new AnimatorStateTransition { destinationState = states[0], conditions = new[] { When(m, i) } }).ToArray();
                }
                a.Baked("MergeToggleLayers");
                a.Expect("log.toggleLayers", "2");
            }
        }

        [Test("MergePhysBones: chains that ignore one of their own bones are joined, one that ignores another bone is not")]
        public void JoinsChainsThatIgnoreTheirOwnBones()
        {
            foreach (var own in new[] { true, false })
            {
                var a = new TestAvatar();
                var ribbons = new[] { .1f, .2f }.Select((x, i) => TestAvatar.Chain("Ribbon" + i, a.Chest, 3, x)).ToArray();
                a.Skinned("Skirt", a.Root.transform, ribbons.SelectMany(r => r).ToArray(), TestAvatar.Material("Red"));
                var bows = ribbons.Select(r => TestAvatar.Chain("Bow" + r[0].name, r[1], 2, .1f)[0]).ToArray();
                for (var i = 0; i < 2; i++) TestAvatar.PhysBone(ribbons[i][0]).ignoreTransforms = new List<Transform> { own ? bows[i] : a.Hips };
                a.Outfit("MergePhysBones");
                Assert.AreEqual(own ? 1 : 2, a.Count<VRCPhysBone>(), own ? "its own bones" : "another bone");
                if (!own) continue;
                var joined = a.Root.GetComponentInChildren<VRCPhysBone>(true);
                joined.InitTransforms(true);
                Assert.IsFalse(joined.bones.Any(x => x.transform.name.StartsWith("Bow")), "the bows still do not swing");
            }
        }

        // ---------------------------------------------------------------- meshes at the end of a build

        [Test("MergeMeshes: values that only layer 1 or 2 hides keep meshes apart, because dances switch these layers off")]
        public void DancesSwitchOffLayers()
        {
            foreach (var (layer, mmd) in new[] { (1, true), (2, true), (3, true), (1, false) })
            {
                var a = new TestAvatar();
                a.Settings.KeepMmd = mmd;
                var shader = new Shader { name = "Unlit/Glow" }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one).With("_Glow", ShaderPropertyType.Float);
                foreach (var name in new[] { "Shirt", "Shoes" })
                {
                    var m = TestAvatar.Material(name, null, shader);
                    m.SetFloat("_Glow", name == "Shirt" ? .25f : .75f);
                    a.Skinned(name, m);
                }
                while (a.Fx.layers.Length < layer) a.AddLayer("Empty");
                a.AddLayer("Glow", new AnimatorState { name = "Glow", motion = TestAvatar.Clip("Glow", ("Shirt", typeof(SkinnedMeshRenderer), "material._Glow", 1), ("Shoes", typeof(SkinnedMeshRenderer), "material._Glow", 1)) });
                a.Baked("MergeMeshes");
                Assert.AreEqual(mmd && layer < 3 ? 2 : 1, a.Count<Renderer>(), "layer " + layer + (mmd ? "" : " without dances"));
            }
        }

        [Test("MergeMeshes: a shape of another mesh does not get a name on the face that dances look for")]
        public void KeepsDanceNamesFree()
        {
            foreach (var mmd in new[] { true, false })
            {
                var a = new TestAvatar();
                a.Settings.KeepMmd = mmd;
                TestAvatar.Shape(a.Skinned("Body", Red), "Blink", Vector3.up);
                TestAvatar.Shape(a.Skinned("Ears", TestAvatar.Material("Blue")), "Down", Vector3.right);
                (string, Type, string, float)[] To(float v) => new[] { ("Ears", typeof(SkinnedMeshRenderer), "blendShape.Down", v) };
                a.Toggle("Ears", TestAvatar.Clip("up", To(0)), TestAvatar.Clip("down", To(100)));
                a.Baked("MergeMeshes");
                var mesh = ((SkinnedMeshRenderer)a.Only).sharedMesh;
                Assert.SequenceEqual(new[] { "Blink", mmd ? "Down_2" : "Down" }, Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray(), mmd ? "with dances" : "without dances");
            }
        }
    }
}
