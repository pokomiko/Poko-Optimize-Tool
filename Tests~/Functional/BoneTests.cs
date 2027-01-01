using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace PokoOptimizedTool.FunctionalTests
{
    [TestGroup("Bones and PhysBones")]
    public sealed class BoneTests
    {
        static Material Red => TestAvatar.Material("Red");

        /// <summary>Ribbons below the chest that a skirt is weighted to. Everything that swings keeps its settings in every test.</summary>
        static TestAvatar Ribbons(int count, int bones, bool grab, out Transform[][] ribbons)
        {
            var a = new TestAvatar();
            ribbons = Enumerable.Range(0, count).Select(i => TestAvatar.Chain("Ribbon" + i, a.Chest, bones, .1f * (i + 1))).ToArray();
            a.Skinned("Skirt", a.Root.transform, ribbons.SelectMany(r => r).Append(a.Chest).ToArray(), Red);
            foreach (var r in ribbons) TestAvatar.PhysBone(r[0], grab);
            return a;
        }

        [Test("RemoveBones: bones that no mesh uses go")]
        public void RemoveBones()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", a.Root.transform, new[] { a.Hips, a.Chest }, Red);
            var chain = TestAvatar.Chain("Spare", a.Chest, 3);
            ((SkinnedMeshRenderer)a.Only).bones = new[] { a.Hips, a.Chest, chain[0] };
            a.Outfit("RemoveBones");
            Assert.IsNull(a.Find("Spare"), "unused bone");
            Assert.IsNotNull(a.Find("Chest"), "used bone");
            a.Expect("log.bones", "3");
        }

        [Test("RemoveBones: off, animated and referenced bones stay")]
        public void KeepsBones()
        {
            foreach (var why in new[] { "off", "animated", "referenced" })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", Red);
                TestAvatar.Chain("Spare", a.Chest, 1);
                if (why == "animated") a.Toggle("Move", TestAvatar.Clip("a", ("Hips/Chest/Spare", typeof(Transform), "m_LocalPosition.x", 0)), TestAvatar.Clip("b", ("Hips/Chest/Spare", typeof(Transform), "m_LocalPosition.x", 1)));
                if (why == "referenced") a.Only.probeAnchor = a.Find("Spare");
                a.Outfit(why == "off" ? new string[0] : new[] { "RemoveBones" });
                Assert.IsNotNull(a.Find("Spare"), why);
            }
        }

        [Test("RemoveEndBones: an empty last bone becomes the endpoint of the PhysBone")]
        public void RemoveEndBones()
        {
            foreach (var on in new[] { true, false })
            {
                var a = Ribbons(1, 3, false, out var ribbons);
                var end = TestAvatar.Bone("End", ribbons[0][2], 0, -.25f);
                a.Outfit(on ? new[] { "RemoveEndBones" } : new string[0]);
                Assert.AreEqual(on, !end, "the end bone is gone");
                Assert.AreEqual(on ? new Vector3(0, -.25f, 0) : Vector3.zero, a.Root.GetComponentInChildren<VRCPhysBone>().endpointPosition, "endpoint");
                a.Expect("log.end", on ? "1 1" : null);
            }
        }

        [Test("RemoveEndBones: of two empty last bones both go")]
        public void RemovesDoubleEnds()
        {
            var a = Ribbons(1, 3, false, out var ribbons);
            TestAvatar.Chain("End", ribbons[0][2], 2);
            a.Outfit("RemoveEndBones");
            Assert.IsNull(a.Find("End"), "end bones");
            a.Expect("log.trim", "1");
            a.Expect("log.end", "1 1");
        }

        [Test("RemoveUnusedPhysBones: a PhysBone and a collider that move nothing go")]
        public void RemoveUnusedPhysBones()
        {
            foreach (var on in new[] { true, false })
            {
                var a = Ribbons(1, 2, false, out var ribbons);
                var used = a.Chest.gameObject.AddComponent<VRCPhysBoneCollider>();
                ribbons[0][0].GetComponent<VRCPhysBone>().colliders.Add(used);
                a.Hips.gameObject.AddComponent<VRCPhysBoneCollider>();
                TestAvatar.PhysBone(TestAvatar.Chain("Empty", a.Chest, 3)[0]);
                a.Outfit(on ? new[] { "RemoveUnusedPhysBones" } : new string[0]);
                Assert.AreEqual(on ? 1 : 2, a.Count<VRCPhysBone>(), "PhysBones");
                Assert.AreEqual(on ? 1 : 2, a.Count<VRCPhysBoneCollider>(), "colliders");
                Assert.IsTrue(ribbons[0][0].GetComponent<VRCPhysBone>() && used, "the used ones stay");
                a.Expect("log.pbUnused", on ? "1" : null);
                a.Expect("log.colliders", on ? "1" : null);
            }
        }

        [Test("RemoveUnusedPhysBones: one that sends a parameter stays")]
        public void KeepsPhysBonesWithParameter()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", Red);
            TestAvatar.PhysBone(TestAvatar.Chain("Tail", a.Chest, 3)[0]).parameter = "Tail";
            a.Outfit("RemoveUnusedPhysBones");
            Assert.AreEqual(1, a.Count<VRCPhysBone>(), "PhysBones");
        }

        [Test("MergePhysBones: neighbours with the same settings share one component")]
        public void MergePhysBones()
        {
            var a = Ribbons(3, 2, false, out var ribbons);
            a.Outfit("MergePhysBones");
            var merged = a.Root.GetComponentsInChildren<VRCPhysBone>(true).Single();
            a.Expect("log.pbMerged", "3 1");
            Assert.AreEqual(VRCPhysBoneBase.MultiChildType.Ignore, merged.multiChildType, "the holder does not swing");
            Assert.IsTrue(ribbons.All(r => r[0].parent == merged.GetRootTransform()), "every ribbon hangs on the holder");
        }

        [Test("MergePhysBones: other settings, another collider, a parameter or the option being off keep them apart")]
        public void KeepsPhysBonesApart()
        {
            foreach (var why in new[] { "off", "settings", "collider", "parameter" })
            {
                var a = Ribbons(2, 2, false, out var ribbons);
                var p = ribbons[0][0].GetComponent<VRCPhysBone>();
                if (why == "settings") p.pull = .5f;
                if (why == "collider") p.colliders.Add(a.Hips.gameObject.AddComponent<VRCPhysBoneCollider>());
                if (why == "parameter") foreach (var r in ribbons) r[0].GetComponent<VRCPhysBone>().parameter = "Ribbon";
                a.Outfit(why == "off" ? new string[0] : new[] { "MergePhysBones" });
                Assert.AreEqual(2, a.Count<VRCPhysBone>(), why);
            }
        }

        [Test("MergePhysBones: every bone keeps the value its curve gave it")]
        public void RefitsCurves()
        {
            var a = Ribbons(2, 4, false, out var ribbons);
            foreach (var r in ribbons) r[0].GetComponent<VRCPhysBone>().pullCurve = new AnimationCurve(new Keyframe(0, 1, 0, 0), new Keyframe(1, .25f, 0, 0));
            float Pull(VRCPhysBone p, Transform bone) { p.InitTransforms(true); return p.CalcPull(p.CalcBoneRatio(p.bones.First(b => b.transform == bone).boneChainIndex)); }
            var before = ribbons[0].Take(3).Select(b => Pull(ribbons[0][0].GetComponent<VRCPhysBone>(), b)).ToArray();
            a.Outfit("MergePhysBones");
            var merged = a.Root.GetComponentsInChildren<VRCPhysBone>(true).Single();
            for (var i = 0; i < 3; i++) Assert.AreClose(before[i], Pull(merged, ribbons[1][i]), 1e-4, "pull of bone " + i);
        }

        [Test("MergeGrabbable: grabbable ones are only joined when it is on, at most four at a time")]
        public void MergeGrabbable()
        {
            var a = Ribbons(5, 3, true, out _);
            a.Outfit("MergePhysBones");
            Assert.AreEqual(5, a.Count<VRCPhysBone>(), "off");
            a.Expect("log.pbGrab", "5");

            a = Ribbons(5, 3, true, out _);
            a.Outfit("MergePhysBones", "MergeGrabbable");
            a.Expect("log.pbMerged", "5 2");
        }

        [Test("MergeGrabbable: the left and the right side stay separate")]
        public void KeepsSidesApart()
        {
            var a = new TestAvatar();
            var ribbons = new[] { -.4f, -.3f, .3f, .4f }.Select((x, i) => TestAvatar.Chain("Ribbon" + i, a.Chest, 3, x)).ToArray();
            a.Skinned("Skirt", a.Root.transform, ribbons.SelectMany(r => r).ToArray(), Red);
            foreach (var r in ribbons) TestAvatar.PhysBone(r[0], true);
            a.Outfit("MergePhysBones", "MergeGrabbable");
            Assert.AreEqual(2, a.Count<VRCPhysBone>(), "PhysBones");
            Assert.IsTrue(ribbons[0][0].parent == ribbons[1][0].parent && ribbons[2][0].parent == ribbons[3][0].parent && ribbons[0][0].parent != ribbons[2][0].parent, "one holder for each side");
        }

        [Test("StopHiddenPhysBones: the clip that hides a skirt also stops its PhysBone")]
        public void StopHiddenPhysBones()
        {
            foreach (var on in new[] { true, false })
            {
                var a = Ribbons(1, 3, false, out _);
                a.ToggleObject("Skirt", "Skirt");
                a.Baked(on ? new[] { "StopHiddenPhysBones" } : new string[0]);
                var curves = a.NowFx.animationClips.SelectMany(c => UnityEditor.AnimationUtility.GetCurveBindings(c).Where(b => b.propertyName == "m_Enabled")
                    .Select(b => c.name + ": " + b.path + " " + b.type.Name + " " + UnityEditor.AnimationUtility.GetEditorCurve(c, b).keys[0].value)).ToArray();
                Assert.SequenceEqual(on ? new[] { "Skirt off: Hips/Chest/Ribbon0 VRCPhysBone 0", "Skirt on: Hips/Chest/Ribbon0 VRCPhysBone 1" } : new string[0], curves, "curves for the PhysBone");
                a.Expect("log.pbHidden", on ? "1" : null);
            }
        }

        [Test("StopHiddenPhysBones: a PhysBone that also moves something visible is not stopped")]
        public void KeepsSharedPhysBones()
        {
            var a = Ribbons(1, 3, false, out var ribbons);
            a.Skinned("Shirt", a.Root.transform, ribbons[0], Red);
            a.ToggleObject("Skirt", "Skirt");
            a.Baked("StopHiddenPhysBones");
            a.Expect("log.pbHidden", null);
        }
    }
}
