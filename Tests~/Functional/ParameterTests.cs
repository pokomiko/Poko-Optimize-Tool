// Which parameters can become part of a blend tree, and what stops them. A wrong answer here shows half of two outfits in the game.
using System;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor.Animations;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using Change = VRC.SDKBase.VRC_AvatarParameterDriver.ChangeType;

namespace PokoOptimizedTool.FunctionalTests
{
    using When = ValueTuple<string, AnimatorConditionMode, float>;

    [TestGroup("Parameters")]
    public sealed class ParameterTests
    {
        const AnimatorConditionMode Is = AnimatorConditionMode.Equals, Not = AnimatorConditionMode.NotEqual;

        /// <summary>Three toggles. They become one layer, unless something can set the first one to a value in between.</summary>
        static TestAvatar Toggles(string first)
        {
            var a = new TestAvatar(); a.Settings.KeepMmd = false;
            foreach (var n in new[] { first, "Bag", "Coat" }) { a.Skinned(n, TestAvatar.Material(n)); a.ToggleObject(n, n); }
            return a;
        }

        /// <summary>Two dresses that compare one whole number.</summary>
        static TestAvatar Dresses(params float[] menu)
        {
            var a = Wave4RigTests.Wardrobe(new float[] { 0, 1, 2, 3, 5, 255 }, ("Number", menu));
            foreach (var v in new[] { 1, 2 }) Wave4RigTests.Dress(a, "Dress" + v, new When[] { ("Number", Is, v) }, new When[] { ("Number", Not, v) });
            return a;
        }

        /// <summary>A layer that goes straight to the state of a number and keeps the last one for all others.</summary>
        static void Waits(TestAvatar a, string name, params float[] numbers)
        {
            var states = Wave4RigTests.Dress(a, name, new When[0], new When[0]);
            foreach (var s in states) s.transitions = new AnimatorStateTransition[0];
            a.Fx.layers.Last().stateMachine.anyStateTransitions = numbers.Select((n, i) => new AnimatorStateTransition { destinationState = states[i % 2], duration = 0, conditions = new[] { new AnimatorCondition { parameter = "Number", mode = Is, threshold = n } } }).ToArray();
        }

        static AnimatorState Control(TestAvatar a) { var s = new AnimatorState { name = "Control" }; a.AddLayer("Control", s); return s; }

        static void Drive(TestAvatar a, Change type, string name, float value = 0, string source = null, bool convert = false)
        {
            var d = ScriptableObject.CreateInstance<VRCAvatarParameterDriver>();
            d.parameters.Add(new VRC.SDKBase.VRC_AvatarParameterDriver.Parameter { type = type, name = name, value = value, source = source, convertRange = convert });
            Control(a).behaviours = new StateMachineBehaviour[] { d };
        }

        [Test("MergeToggleLayers: a number that a puppet, a driver or an animation can set to anything keeps its layers")]
        public void KeepsNumbersThatCanBeAnything()
        {
            foreach (var (what, merged) in new[] { ("nothing", "2"), ("radial", null), ("two axes", null), ("four axes", null), ("driver sets", "2"), ("driver adds", null), ("driver draws", null), ("driver copies", null), ("driver converts", null), ("speed", null), ("mirror", null), ("offset", null), ("animation", null) })
            {
                var a = Dresses(0, 1, 2);
                void Puppet(VRCExpressionsMenu.Control.ControlType type) => a.Descriptor.expressionsMenu.controls.Add(new VRCExpressionsMenu.Control { type = type, subParameters = new[] { null, new VRCExpressionsMenu.Control.Parameter { name = "Number" } } });
                if (what == "radial") Puppet(VRCExpressionsMenu.Control.ControlType.RadialPuppet);
                if (what == "two axes") Puppet(VRCExpressionsMenu.Control.ControlType.TwoAxisPuppet);
                if (what == "four axes") Puppet(VRCExpressionsMenu.Control.ControlType.FourAxisPuppet);
                if (what == "driver sets") Drive(a, Change.Set, "Number", 2);
                if (what == "driver adds") Drive(a, Change.Add, "Number", 1);
                if (what == "driver draws") Drive(a, Change.Random, "Number");
                if (what == "driver copies") { a.AddParameter("Other", AnimatorControllerParameterType.Float); Drive(a, Change.Copy, "Number", source: "Other"); }
                if (what == "driver converts") { a.AddParameter("Other", AnimatorControllerParameterType.Float); Drive(a, Change.Copy, "Number", source: "Other", convert: true); }
                if (what == "speed") { var s = Control(a); s.speedParameterActive = true; s.speedParameter = "Number"; }
                if (what == "mirror") Control(a).mirrorParameter = "Number";
                if (what == "offset") { var s = Control(a); s.cycleOffsetParameterActive = true; s.cycleOffsetParameter = "Number"; }
                if (what == "animation") Control(a).motion = TestAvatar.Clip("writes", ("", typeof(Animator), "Number", .5f));
                a.Baked("MergeToggleLayers");
                Assert.AreEqual(merged, a.Said("log.toggleLayers"), what);
            }
        }

        [Test("MergeToggleLayers: the numbers that a driver sets count like those of the menu")]
        public void KnowsTheNumbersOfDrivers()
        {
            foreach (var drives in new[] { true, false })
            {
                var a = Wave4RigTests.Wardrobe(new float[] { 0, 3 }, ("Number", new float[0]));
                foreach (var n in new[] { "Hat", "Bag" }) Waits(a, n, 0, 3);
                if (drives) Drive(a, Change.Set, "Number", 3);
                a.Baked("MergeToggleLayers");
                Assert.AreEqual(drives ? "2" : null, a.Said("log.toggleLayers"), "driver " + drives);
            }
        }

        [Test("MergeToggleLayers: a switch that a contact or a PhysBone writes stays a switch, a distance or an angle does not")]
        public void KeepsNumbersOfContactsAndPhysBones()
        {
            foreach (var (what, merged) in new[] { ("Constant", "3"), ("OnEnter", "3"), ("Proximity", "2"), ("Tail_IsGrabbed", "3"), ("Tail_IsPosed", "3"), ("Tail_Angle", "2"), ("Tail_Stretch", "2"), ("Tail_Squish", "2") })
            {
                var a = Toggles(what);
                if (what.StartsWith("Tail")) TestAvatar.PhysBone(TestAvatar.Chain("Tail", a.Chest, 2)[0]).parameter = "Tail";
                else { var c = a.Chest.gameObject.AddComponent<ContactReceiver>(); c.parameter = what; c.receiverType = (ContactReceiver.ReceiverType)Enum.Parse(typeof(ContactReceiver.ReceiverType), what); }
                a.Baked("MergeToggleLayers");
                Assert.AreEqual(merged, a.Said("log.toggleLayers"), what);
            }
        }

        [Test("MergeToggleLayers: a normal value that is not in the menu counts as well")]
        public void KnowsNormalValues()
        {
            foreach (var where in new[] { "nowhere", "animator", "parameters" })
            {
                var a = Wave4RigTests.Wardrobe(where == "nowhere" ? new float[] { 0, 1 } : new float[] { 0, 1, 5 }, ("Number", new float[] { 0, 1 }));
                foreach (var n in new[] { "Hat", "Bag" }) Waits(a, n, 0, 1);
                if (where == "animator") a.Fx.parameters = new[] { new AnimatorControllerParameter { name = "Number", type = AnimatorControllerParameterType.Int, defaultInt = 5 } };
                if (where == "parameters") a.Descriptor.expressionParameters.parameters[0].defaultValue = 5;
                a.Baked("MergeToggleLayers");
                // no state belongs to 5, so the layers keep the last one
                Assert.AreEqual(where == "nowhere" ? "2" : null, a.Said("log.toggleLayers"), where);
            }
        }

        [Test("MergeToggleLayers: \"not equal\" with a number that has decimals keeps its layers, because Unity can not compare those")]
        public void KeepsNotEqualWithDecimals()
        {
            var a = Dresses(0, 1, 2); a.Looks.Clear();
            a.Fx.parameters = new[] { new AnimatorControllerParameter { name = "Number", type = AnimatorControllerParameterType.Float } };
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", null);
        }

        [Test("MergeToggleLayers: a layer with too many combinations stays")]
        public void KeepsLayersWithTooManyValues()
        {
            foreach (var (numbers, merged) in new[] { (2, "2"), (3, (string)null) })
            {
                var names = Enumerable.Range(0, numbers).Select(i => "N" + i).ToArray();
                var a = Wave4RigTests.Wardrobe(new float[] { 0, 3, 4 }, names.Select(n => (n, new float[] { 0, 1, 2, 3, 4 })).ToArray());
                foreach (var v in new[] { 2, 3 }) Wave4RigTests.Dress(a, "Dress" + v, names.Select(n => (n, Is, (float)v)).ToArray(), names.Select(n => (n, Not, (float)v)).ToArray());
                a.Baked("MergeToggleLayers");
                Assert.AreEqual(merged, a.Said("log.toggleLayers"), numbers + " numbers");
            }
        }
    }
}
