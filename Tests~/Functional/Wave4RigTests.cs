using System;
using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor.Animations;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace SomebodysTool { public sealed class Chain : MonoBehaviour { public Transform start; } }

namespace PokoOptimizedTool.FunctionalTests
{
    using nadena.dev.modular_avatar.core;
    using static AnimatorConditionMode;
    using When = ValueTuple<string, AnimatorConditionMode, float>;

    /// <summary>PhysBones that other tools switch or look for, and layers that compare numbers with "not equal".</summary>
    [TestGroup("PhysBones and numbers")]
    public sealed class Wave4RigTests
    {
        static Material Red => TestAvatar.Material("Red");

        static TestAvatar Ribbons(int count, int bones, out Transform[][] ribbons)
        {
            var a = new TestAvatar();
            ribbons = Enumerable.Range(0, count).Select(i => TestAvatar.Chain("Ribbon" + i, a.Chest, bones, .1f * (i + 1))).ToArray();
            a.Skinned("Skirt", a.Root.transform, ribbons.SelectMany(r => r).Append(a.Chest).ToArray(), Red);
            foreach (var r in ribbons) TestAvatar.PhysBone(r[0]);
            return a;
        }

        // ---------------------------------------------------------------- PhysBones

        [Test("MergePhysBones: a PhysBone whose object a toggle of another tool names stays alone, a common folder does not matter")]
        public void KeepsToggledPhysBonesApart()
        {
            foreach (var what in new[] { "ribbon", "own object", "folder", "bone of a PhysBone elsewhere" })
            {
                var a = Ribbons(2, 2, out var ribbons);
                GameObject named = what == "folder" ? a.Chest.gameObject : ribbons[0][0].gameObject;
                if (what == "own object" || what == "bone of a PhysBone elsewhere")
                {
                    var folder = TestAvatar.Bone("PhysBones", a.Root.transform);
                    for (var i = 0; i < 2; i++)
                    {
                        UnityEngine.Object.DestroyImmediate(ribbons[i][0].GetComponent<VRCPhysBone>());
                        var p = TestAvatar.PhysBone(TestAvatar.Bone("PB" + i, folder));
                        p.rootTransform = ribbons[i][0];
                        if (what == "own object" && i == 1) named = p.gameObject;
                    }
                }
                a.Root.AddComponent<ModularAvatarObjectToggle>().Objects.Add(new AvatarObjectReference { targetObject = named });
                a.Outfit("MergePhysBones");
                Assert.AreEqual(what == "ribbon" || what == "own object" ? 2 : 1, a.Count<VRCPhysBone>(), what);
            }
        }

        [Test("MergePhysBones: a contact or a constraint that only follows a bone does not keep its PhysBone apart")]
        public void JoinsFollowedPhysBones()
        {
            foreach (var what in new[] { "contact", "constraint of Unity", "constraint of VRChat", "head chop", "unknown" })
            {
                var a = Ribbons(2, 2, out var ribbons);
                var on = TestAvatar.Bone("Pat", a.Root.transform).gameObject;
                if (what == "contact") on.AddComponent<FollowingContact>().rootTransform = ribbons[0][0];
                if (what == "constraint of Unity") on.AddComponent<FollowingConstraint>().source = ribbons[0][0];
                if (what == "constraint of VRChat") on.AddComponent<VRC.Dynamics.VRCParentConstraint>().Source = ribbons[0][0];
                if (what == "head chop") on.AddComponent<VRCHeadChop>().target = ribbons[0][0];
                if (what == "unknown") on.AddComponent<SomebodysTool.Chain>().start = ribbons[0][0];
                a.Outfit("MergePhysBones");
                Assert.AreEqual(what == "unknown" ? 2 : 1, a.Count<VRCPhysBone>(), what);
            }
        }
        sealed class FollowingConstraint : MonoBehaviour, UnityEngine.Animations.IConstraint { public Transform source; }
        /// <summary>The tool only knows it by its name.</summary>
        sealed class VRCHeadChop : MonoBehaviour { public Transform target; }
        sealed class FollowingContact : VRC.Dynamics.ContactBase { public Transform rootTransform; }

        [Test("RemoveEndBones: end bones below an object that an unknown tool points at stay")]
        public void KeepsEndBonesOfOtherTools()
        {
            foreach (var used in new[] { true, false })
                foreach (var length in new[] { 1, 2 })
                {
                    var a = Ribbons(1, 3, out var ribbons);
                    TestAvatar.Chain("End", ribbons[0][2], length);
                    TestAvatar.Bone("Tool", a.Root.transform).gameObject.AddComponent<SomebodysTool.Chain>().start = used ? ribbons[0][0] : null;
                    a.Outfit("RemoveEndBones");
                    Assert.AreEqual(used ? length : 0, a.Root.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("End")), "end bones, " + (used ? "used" : "not used"));
                }
        }

        [Test("StopHiddenPhysBones: a hidden mesh may have its root bone or probe anchor in the chain, another mesh may not")]
        public void StopsPhysBonesWithRootBones()
        {
            foreach (var what in new[] { "root bone", "probe anchor", "visible mesh" })
            {
                var a = Ribbons(1, 3, out var ribbons);
                var skirt = (SkinnedMeshRenderer)a.Only;
                if (what == "root bone") skirt.rootBone = ribbons[0][0];
                if (what == "probe anchor") skirt.probeAnchor = ribbons[0][1];
                if (what == "visible mesh") a.Skinned("Shirt", a.Root.transform, new[] { a.Chest }, Red).rootBone = ribbons[0][0];
                a.ToggleObject("Skirt", "Skirt");
                a.Baked("StopHiddenPhysBones");
                a.Expect("log.pbHidden", what == "visible mesh" ? null : "1");
            }
        }

        [Test("StopHiddenPhysBones: meshes that one toggle hides and that become one also stop their PhysBone")]
        public void StopsPhysBonesOfJoinedMeshes()
        {
            foreach (var join in new[] { true, false })
            {
                var a = Ribbons(1, 3, out var ribbons);
                a.Skinned("Lace", a.Root.transform, ribbons[0], Red);
                a.ToggleObject("Skirt", "Skirt", "Lace");
                a.Baked(join ? new[] { "MergeMeshes", "StopHiddenPhysBones" } : new[] { "StopHiddenPhysBones" });
                Assert.AreEqual(join ? 1 : 2, a.Count<Renderer>(), "meshes");
                a.Expect("log.pbHidden", join ? "1" : null);
                var curves = a.NowFx.animationClips.SelectMany(c => UnityEditor.AnimationUtility.GetCurveBindings(c)).Count(b => b.propertyName == "m_Enabled" && b.path == "Hips/Chest/Ribbon0");
                Assert.AreEqual(join ? 2 : 0, curves, "curves for the PhysBone");
            }
        }

        [Test("MergePhysBones: settings that do nothing and empty colliders do not keep chains apart, everything else does")]
        public void IgnoresSettingsWithoutEffect()
        {
            foreach (var (what, joined) in new[] { ("angle without limit", true), ("angle with limit", false), ("falloff without gravity", true), ("falloff with gravity", false), ("empty collider", true), ("other collider", false), ("order of colliders", false), ("stiffness", false) })
            {
                var a = Ribbons(2, 2, out var ribbons);
                var p = ribbons.Select(r => r[0].GetComponent<VRCPhysBone>()).ToArray();
                var c = new[] { a.Hips, a.Chest }.Select(t => (VRCPhysBoneColliderBase)t.gameObject.AddComponent<VRCPhysBoneCollider>()).ToArray();
                if (what.StartsWith("angle")) { p[0].maxAngleX = 30; p[0].maxAngleZ = 20; p[0].limitRotation = new Vector3(1, 2, 3); }
                if (what == "angle with limit") foreach (var x in p) x.limitType = VRCPhysBoneBase.LimitType.Angle;
                if (what.StartsWith("falloff")) p[0].gravityFalloff = .5f;
                if (what == "falloff with gravity") foreach (var x in p) x.gravity = .1f;
                if (what == "empty collider") { p[0].colliders.AddRange(new[] { c[0], null, c[1] }); p[1].colliders.AddRange(c); }
                if (what == "other collider") { p[0].colliders.Add(c[0]); p[1].colliders.Add(c[1]); }
                if (what == "order of colliders") { p[0].colliders.AddRange(c); p[1].colliders.AddRange(c.Reverse()); }
                if (what == "stiffness") p[0].stiffness = .7f;
                a.Outfit("MergePhysBones");
                Assert.AreEqual(joined ? 1 : 2, a.Count<VRCPhysBone>(), what);
            }
        }

        // ---------------------------------------------------------------- numbers

        const AnimatorConditionMode Is = AnimatorConditionMode.Equals;
        static readonly float[] Some = { 0, 1, 2, 3, 4, 5, 7, 8, 100, 254, 255 };

        static AnimatorStateTransition To(AnimatorState to, float duration, params When[] when) =>
            new AnimatorStateTransition { destinationState = to, duration = duration, conditions = when.Select(w => new AnimatorCondition { parameter = w.Item1, mode = w.Item2, threshold = w.Item3 }).ToArray() };

        /// <summary>An avatar whose menu sets these numbers, without any layer that uses them.</summary>
        internal static TestAvatar Wardrobe(float[] looks, params (string name, float[] menu)[] numbers)
        {
            var a = new TestAvatar();
            a.Settings.KeepMmd = false;
            a.Descriptor.customExpressions = true;
            a.Descriptor.expressionParameters = ScriptableObject.CreateInstance<VRCExpressionParameters>();
            a.Descriptor.expressionParameters.parameters = numbers.Select(n => new VRCExpressionParameters.Parameter { name = n.name, valueType = VRCExpressionParameters.ValueType.Int }).ToArray();
            a.Descriptor.expressionsMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            a.Descriptor.expressionsMenu.controls = numbers.SelectMany(n => n.menu.Select(v => new VRCExpressionsMenu.Control { type = VRCExpressionsMenu.Control.ControlType.Toggle, value = v, parameter = new VRCExpressionsMenu.Control.Parameter { name = n.name } })).ToList();
            a.Fx.parameters = numbers.Select(n => new AnimatorControllerParameter { name = n.name, type = AnimatorControllerParameterType.Int }).ToArray();
            foreach (var n in numbers) foreach (var look in a.Looks.ToArray()) { a.Looks.Remove(look); foreach (var v in looks) a.Looks.Add(new Dictionary<string, float>(look) { [n.name] = v }); }
            return a;
        }

        /// <summary>A layer for one dress. It goes on when all of the first conditions hold, and off when one of the others does.</summary>
        internal static AnimatorState[] Dress(TestAvatar a, string name, When[] on, When[] off, float duration = 0)
        {
            a.Skinned(name, TestAvatar.Material(name));
            AnimatorState no = new AnimatorState { name = "Off", motion = TestAvatar.Clip(name + " off", (name, typeof(GameObject), "m_IsActive", 0)) }, yes = new AnimatorState { name = "On", motion = TestAvatar.Clip(name + " on", (name, typeof(GameObject), "m_IsActive", 1)) };
            no.transitions = new[] { To(yes, duration, on) };
            yes.transitions = off.Select(w => To(no, duration, w)).ToArray();
            a.AddLayer(name, no, yes);
            return new[] { no, yes };
        }
        static void Dress(TestAvatar a, string name, string number, float value, float duration = 0) => Dress(a, name, new When[] { (number, Is, value) }, new When[] { (number, NotEqual, value) }, duration);

        static AnimatorControllerParameterType Type(TestAvatar a, string name) => a.NowFx.parameters.Single(p => p.name == name).type;

        [Test("MergeToggleLayers: dresses with equal and not equal become one layer, also for numbers that nothing sets")]
        public void MergesNotEqual()
        {
            foreach (var menu in new[] { new float[] { 0, 1, 3 }, new float[] { 0, 1, 2, 3 }, new float[] { 255 }, new float[0] })
            {
                var a = Wardrobe(Some, ("Number", menu));
                Dress(a, "Dress1", "Number", 1);
                Dress(a, "Dress3", "Number", 3);
                Dress(a, "Dress255", "Number", 255);
                a.Baked("MergeToggleLayers");
                a.Expect("log.toggleLayers", "3");
                Assert.AreEqual(AnimatorControllerParameterType.Float, Type(a, "Number"), "type");
            }
        }

        [Test("MergeToggleLayers: a layer that stays and needs \"not equal\" keeps its number whole")]
        public void KeepsNotEqualInOtherLayers()
        {
            foreach (var why in new[] { "slow", "MMD", "not in the parameters" })
            {
                var a = Wardrobe(Some, ("Number", new float[] { 0, 1, 2, 3 }));
                if (why == "MMD") { a.Settings.KeepMmd = true; Dress(a, "Hat", "Number", 3); a.AddLayer("Two"); }
                if (why == "not in the parameters") a.Descriptor.expressionParameters.parameters = new VRCExpressionParameters.Parameter[0];
                Dress(a, "Dress1", "Number", 1);
                Dress(a, "Dress2", "Number", 2);
                if (why == "slow") Dress(a, "Hat", "Number", 3, 1);
                a.Baked("MergeToggleLayers");
                a.Expect("log.toggleLayers", null);
                Assert.AreEqual(AnimatorControllerParameterType.Int, Type(a, "Number"), why);
            }
        }

        [Test("MergeToggleLayers: a layer that has to stay also keeps its other numbers whole, toggles without them still become one")]
        public void KeepsNumbersOfDroppedLayers()
        {
            var a = Wardrobe(new float[] { 0, 1, 2, 7 }, ("A", new float[] { 0, 1 }), ("B", new float[] { 0, 1, 2 }), ("C", new float[] { 0, 1, 2 }));
            Dress(a, "Slow", "A", 1, 1);
            Dress(a, "Both", new When[] { ("A", Is, 1), ("B", Is, 1) }, new When[] { ("A", NotEqual, 1), ("B", NotEqual, 1) });
            Dress(a, "B1", "B", 1); Dress(a, "B2", "B", 2);
            Dress(a, "C1", "C", 1); Dress(a, "C2", "C", 2);
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", "2");
            Assert.SequenceEqual(new[] { "Base", "Slow", "Both", "B1", "B2", PokoInfo.Title }, a.LayerNames, "layers");
            Assert.AreEqual(AnimatorControllerParameterType.Int, Type(a, "B"), "the second number");
        }

        [Test("MergeToggleLayers: a layer that stays because of write defaults keeps its number whole")]
        public void KeepsNumbersOfLayersWithoutDefaults()
        {
            foreach (var defaults in new[] { true, false })
            {
                var a = Wardrobe(Some, ("Number", new float[] { 0, 1, 2, 3 }));
                // this one stays, and its first state relies on write defaults
                var slow = Dress(a, "Hat", new When[] { ("Number", Greater, 2) }, new When[] { ("Number", Less, 3) }, 1);
                slow[0].motion = null;
                a.Find("Hat").gameObject.SetActive(false);
                foreach (var s in Dress(a, "Dress1", new When[] { ("Number", Is, 1) }, new When[] { ("Number", NotEqual, 1) })) s.writeDefaultValues = defaults;
                foreach (var n in new[] { 2, 3 }) Dress(a, "Dress" + n, new When[] { ("Number", Greater, n - 1) }, new When[] { ("Number", Less, n) });
                a.Baked("MergeToggleLayers");
                a.Expect("log.toggleLayers", defaults ? "3" : null);
                Assert.AreEqual(defaults ? AnimatorControllerParameterType.Float : AnimatorControllerParameterType.Int, Type(a, "Number"), "type");
            }
        }

        [Test("MergeToggleLayers: a layer that keeps the last dress for other numbers still does that when another one uses \"not equal\"")]
        public void KeepsTheLastDress()
        {
            var a = Wardrobe(Some, ("Number", new float[] { 0, 1, 2 }));
            var any = Dress(a, "Hat", new When[0], new When[0]);
            foreach (var s in any) s.transitions = new AnimatorStateTransition[0];
            a.Fx.layers.Last().stateMachine.anyStateTransitions = new[] { To(any[0], 0, ("Number", Is, 0)), To(any[0], 0, ("Number", Is, 1)), To(any[1], 0, ("Number", Is, 2)) };
            Dress(a, "Dress1", "Number", 1);
            Dress(a, "Dress2", "Number", 2);
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", "2");
            Assert.SequenceEqual(new[] { "Base", "Hat", PokoInfo.Title }, a.LayerNames, "layers");
        }

        [Test("MergeToggleLayers: a layer that waits for certain numbers still becomes one with a layer that has a limit, and shows one dress for numbers in between")]
        public void MergesEqualBesideLimits()
        {
            var a = Wardrobe(new float[] { 0, 1, 2, 5 }, ("Number", new float[] { 0, 1, 2, 5 }));
            var any = Dress(a, "Hat", new When[0], new When[0]);
            foreach (var s in any) s.transitions = new AnimatorStateTransition[0];
            a.Fx.layers.Last().stateMachine.anyStateTransitions = new[] { To(any[0], 0, ("Number", Is, 0)), To(any[0], 0, ("Number", Is, 1)), To(any[0], 0, ("Number", Is, 2)), To(any[1], 0, ("Number", Is, 5)) };
            Dress(a, "Dress1", new When[] { ("Number", Greater, 0) }, new When[] { ("Number", Less, 1) });
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", "2");
            var tree = a.NowFx.layers.Last().stateMachine.states.Single().state.motion as BlendTree;
            Assert.IsTrue(tree.children.Select(c => c.motion).OfType<BlendTree>().Any(t => t.children.Select(c => c.threshold).SequenceEqual(new float[] { 0, 1, 2, 4, 5 })), "the number before the next dress");
        }

        [Test("MergeToggleLayers: avatars that compare numbers in all ways look the same for every number from 0 to 255")]
        public void EveryNumberLooksTheSame()
        {
            var every = Enumerable.Range(0, 256).Select(v => (float)v).ToArray();
            When N(AnimatorConditionMode mode, float than) => ("Number", mode, than);
            // dresses with the conditions that put them on and those that take them off, and how many of them become one
            var avatars = new (string merged, (When[] on, When[] off)[] dresses)[]
            {
                ("3", new[] { (new[] { N(Is, 0) }, new[] { N(NotEqual, 0) }), (new[] { N(Is, 3) }, new[] { N(NotEqual, 3) }), (new[] { N(Is, 255) }, new[] { N(NotEqual, 255) }) }),
                ("2", new[] { (new[] { N(NotEqual, 4) }, new[] { N(Is, 4) }), (new[] { N(Greater, 9) }, new[] { N(Less, 10) }) }),
                ("3", new[] { (new[] { N(Greater, 2), N(Less, 6) }, new[] { N(Less, 3), N(Greater, 5) }), (new[] { N(Greater, 2), N(NotEqual, 5) }, new[] { N(Less, 3), N(Is, 5) }), (new[] { N(Less, 1) }, new[] { N(Greater, 0) }) }),
                // between 50 and 100 the second one keeps what it had, so it stays as it is
                ("2", new[] { (new[] { N(Is, 7) }, new[] { N(NotEqual, 7) }), (new[] { N(Greater, 100) }, new[] { N(Less, 50) }), (new[] { N(NotEqual, 200), N(NotEqual, 201) }, new[] { N(Is, 200), N(Is, 201) }) }),
                // the second one never goes off
                (null, new[] { (new[] { N(Is, 1) }, new[] { N(NotEqual, 1) }), (new[] { N(Is, 2) }, new When[0]) }),
            };
            foreach (var menu in new[] { new float[0], new float[] { 0, 1, 3 }, new float[] { 2, 5, 10, 250 } })
                for (var n = 0; n < avatars.Length; n++)
                {
                    var a = Wardrobe(every, ("Number", menu));
                    for (var i = 0; i < avatars[n].dresses.Length; i++) Dress(a, "Dress" + i, avatars[n].dresses[i].on, avatars[n].dresses[i].off);
                    a.Baked("MergeToggleLayers");
                    Assert.AreEqual(avatars[n].merged, a.Said("log.toggleLayers"), "avatar " + n + " with a menu of " + menu.Length);
                }
        }
    }
}
