using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEngine;

namespace nadena.dev.modular_avatar.core
{
    /// <summary>The optimizer knows the components of Modular Avatar by their names and reads their fields by name.</summary>
    public sealed class AvatarObjectReference { public string referencePath = ""; public GameObject targetObject; }
    public sealed class BlendshapeBinding { public AvatarObjectReference ReferenceMesh = new AvatarObjectReference(); public string Blendshape = "", LocalBlendshape = ""; }
    public sealed class ModularAvatarObjectToggle : MonoBehaviour { public List<AvatarObjectReference> Objects = new List<AvatarObjectReference>(); }
    public sealed class ModularAvatarBlendshapeSync : MonoBehaviour { public List<BlendshapeBinding> Bindings = new List<BlendshapeBinding>(); }
}

namespace PokoOptimizedTool.FunctionalTests
{
    [TestGroup("Meshes")]
    public sealed class MeshTests
    {
        static readonly Vector3 Up = new Vector3(0, .5f, 0), Right = new Vector3(.5f, 0, 0);

        static TestAvatar TwoMeshes()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", TestAvatar.Material("Red", TestAvatar.Texture("red")));
            a.Skinned("Shoes", TestAvatar.Material("Blue", TestAvatar.Texture("blue")));
            return a;
        }
        static string[] Shapes(Renderer r) { var m = ((SkinnedMeshRenderer)r).sharedMesh; return Enumerable.Range(0, m.blendShapeCount).Select(m.GetBlendShapeName).ToArray(); }

        [Test("MergeMeshes: two meshes on the same skeleton become one")]
        public void MergeMeshes()
        {
            var a = TwoMeshes();
            a.Outfit("MergeMeshes");
            Assert.AreEqual(2, a.Only.sharedMaterials.Length, "both materials are kept");
            a.Expect("log.merged", "Avatar_Merged 2 Shirt, Shoes");
        }

        [Test("MergeMeshes: different bones and a turned object")]
        public void MergeMeshesWithOtherBones()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", a.Root.transform, new[] { a.Chest }, TestAvatar.Material("Red"));
            var holder = TestAvatar.Bone("Holder", a.Root.transform, 2, 3);
            holder.localRotation = new Quaternion(0, .6f, 0, .8f);
            a.Skinned("Shoes", holder, new[] { a.Hips, a.Chest }, TestAvatar.Material("Blue", TestAvatar.Texture("blue")));
            a.Outfit("MergeMeshes");
            Assert.AreEqual(2, ((SkinnedMeshRenderer)a.Only).bones.Distinct().Count(), "bones of the merged mesh");
        }

        [Test("MergeMeshes: a mesh that a toggle hides stays alone before the build")]
        public void KeepsToggledMeshes()
        {
            var a = TwoMeshes();
            a.ToggleObject("Shoes", "Shoes");
            a.Outfit("MergeMeshes");
            Assert.AreEqual(2, a.Count<Renderer>(), "renderers");
            a.Expect("log.keep", "Shoes @why.animated");
        }

        [Test("MergeMeshes: off leaves both meshes")]
        public void MergeMeshesOff()
        {
            var a = TwoMeshes();
            a.Outfit("RemoveBlendShapes");
            Assert.AreEqual(2, a.Count<Renderer>(), "renderers");
        }

        [Test("MergeMeshes: meshes that one toggle always shows together become one at the end of a build")]
        public void MergesMeshesOfOneToggle()
        {
            var a = TwoMeshes();
            a.ToggleObject("Outfit", "Shirt", "Shoes");
            a.Baked("MergeMeshes");
            a.Expect("log.merged", "Shirt 2 Shirt, Shoes");
            Assert.AreEqual(1, a.Count<Renderer>(), "renderers");
        }

        [Test("MergeMeshes: meshes with a toggle each stay apart at the end of a build")]
        public void KeepsMeshesOfTwoToggles()
        {
            var a = TwoMeshes();
            a.ToggleObject("Shirt", "Shirt");
            a.ToggleObject("Shoes", "Shoes");
            a.Baked("MergeMeshes");
            Assert.AreEqual(2, a.Count<Renderer>(), "renderers");
        }

        [Test("MergeStaticMeshes: a mesh without bones joins the skinned mesh and follows its object")]
        public void MergeStaticMeshes()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", TestAvatar.Material("Red"));
            TestAvatar.Static("Hat", a.Root.transform, TestAvatar.Material("Blue", TestAvatar.Texture("blue")));
            a.Outfit("MergeMeshes", "MergeStaticMeshes");
            a.Expect("log.merged", "Avatar_Merged 2 Shirt, Hat");
            Assert.IsTrue(((SkinnedMeshRenderer)a.Only).bones.Contains(a.Find("Hat")), "the object of the hat is now a bone");
        }

        [Test("MergeStaticMeshes: a mirrored mesh is not turned inside out")]
        public void MergesMirroredMeshes()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", TestAvatar.Material("Red"));
            var mirror = TestAvatar.Bone("Mirror", a.Root.transform);
            mirror.localScale = new Vector3(-1, 1, 1);
            TestAvatar.Static("Glove", mirror, TestAvatar.Material("Blue"));
            a.Outfit("MergeMeshes", "MergeStaticMeshes");
            a.Expect("log.merged", "Avatar_Merged 2 Shirt, Glove");
        }

        [Test("MergeStaticMeshes: off leaves the mesh without bones")]
        public void MergeStaticMeshesOff()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", TestAvatar.Material("Red"));
            TestAvatar.Static("Hat", a.Root.transform, TestAvatar.Material("Blue"));
            a.Outfit("MergeMeshes");
            Assert.AreEqual(1, a.Count<MeshRenderer>(), "the hat");
        }

        [Test("MergeStaticMeshes: an accessory on the skeleton joins and still follows its bone")]
        public void MergesAccessoriesOnTheSkeleton()
        {
            foreach (var on in new[] { "root bone", "probe anchor", "PhysBone" })
            {
                var a = new TestAvatar();
                var shirt = a.Skinned("Shirt", TestAvatar.Material("Red"));
                var bone = a.Chest;
                if (on == "probe anchor") shirt.probeAnchor = a.Chest;
                if (on == "PhysBone")
                {
                    bone = TestAvatar.Chain("Move", a.Chest, 2)[0];
                    a.Hips.gameObject.AddComponent<VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone>().rootTransform = bone;
                }
                TestAvatar.Static("Hat", bone, TestAvatar.Material("Blue"));
                a.Outfit("MergeMeshes", "MergeStaticMeshes");
                a.Expect("log.merged", "Avatar_Merged 2 Hat, Shirt");
                Assert.AreEqual(bone, a.Find("Hat").parent, on + ": the accessory stays on its bone");
            }
        }

        [Test("MergeStaticMeshes: an accessory below something that can be hidden stays apart")]
        public void KeepsAccessoriesThatCanBeHidden()
        {
            foreach (var why in new[] { "animated", "component", "hidden" })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Red"));
                var holder = TestAvatar.Bone("Holder", a.Chest);
                TestAvatar.Static("Hat", holder, TestAvatar.Material("Blue"));
                if (why == "animated") a.ToggleObject("Hat", "Hips/Chest/Holder");
                if (why == "component") a.Root.AddComponent<nadena.dev.modular_avatar.core.ModularAvatarObjectToggle>().Objects.Add(new nadena.dev.modular_avatar.core.AvatarObjectReference { targetObject = holder.gameObject });
                if (why == "hidden") holder.gameObject.SetActive(false);
                a.Outfit("MergeMeshes", "MergeStaticMeshes");
                Assert.AreEqual(1, a.Count<MeshRenderer>(), why);
            }
        }

        [Test("RemoveBlendShapes: unused shapes go, and one that is always on becomes part of the mesh")]
        public void RemoveBlendShapes()
        {
            var a = new TestAvatar();
            var r = a.Skinned("Shirt", TestAvatar.Material("Red"));
            TestAvatar.Shape(r, "Unused", Up);
            TestAvatar.Shape(r, "Fixed", Right, 50);
            a.Outfit("RemoveBlendShapes");
            Assert.AreEqual(0, Shapes(a.Only).Length, "blendshapes");
            a.Expect("log.shapes", "Shirt 2");
        }

        [Test("RemoveBlendShapes: a shape that an animation moves stays")]
        public void KeepsAnimatedShapes()
        {
            var a = new TestAvatar();
            var r = a.Skinned("Shirt", TestAvatar.Material("Red"));
            TestAvatar.Shape(r, "Unused", Up);
            TestAvatar.Shape(r, "Long", Right);
            a.Toggle("Long", TestAvatar.Clip("short", ("Shirt", typeof(SkinnedMeshRenderer), "blendShape.Long", 0)), TestAvatar.Clip("long", ("Shirt", typeof(SkinnedMeshRenderer), "blendShape.Long", 100)));
            a.Baked("RemoveBlendShapes");
            Assert.SequenceEqual(new[] { "Long" }, Shapes(a.Only), "blendshapes");
        }

        [Test("RemoveBlendShapes: off keeps every shape while merging")]
        public void RemoveBlendShapesOff()
        {
            var a = TwoMeshes();
            TestAvatar.Shape(a.Find("Shirt").GetComponent<SkinnedMeshRenderer>(), "Unused", Up);
            TestAvatar.Shape(a.Find("Shoes").GetComponent<SkinnedMeshRenderer>(), "Fixed", Right, 50);
            a.Outfit("MergeMeshes");
            Assert.SequenceEqual(new[] { "Unused", "Fixed" }, Shapes(a.Only), "blendshapes");
        }

        /// <summary>A body whose first triangle a shape pulls together to the given part of its size.</summary>
        static TestAvatar Body(string shape, float size, int bones = 2)
        {
            var a = new TestAvatar();
            var r = a.Skinned("Skin", a.Root.transform, new[] { a.Hips, a.Chest }.Take(bones).ToArray(), TestAvatar.Material("Skin"));
            var at = r.sharedMesh.vertices;
            r.sharedMesh.AddBlendShapeFrame(shape, 100, at.Select((v, i) => i < 3 ? (at[0] + new Vector3(.1f, .1f, 0) - v) * (1 - size) : Vector3.zero).ToArray(), null, null);
            r.SetBlendShapeWeight(0, 100);
            return a;
        }
        static int Triangles(TestAvatar a) => ((SkinnedMeshRenderer)a.Only).sharedMesh.GetIndices(0).Length / 3;

        [Test("RemoveHiddenPolygons: skin that a shape has shrunk away goes, in both stages")]
        public void RemoveHiddenPolygons()
        {
            foreach (var last in new[] { false, true })
            {
                var a = Body("Shrink_Arm", .01f);
                a.Looks.Clear();                                // the speck that is left of this triangle is what goes
                if (last) a.Baked("RemoveBlendShapes", "RemoveHiddenPolygons"); else a.Outfit("RemoveBlendShapes", "RemoveHiddenPolygons");
                Assert.AreEqual(1, Triangles(a), "triangles");
                Assert.AreEqual(3, ((SkinnedMeshRenderer)a.Only).sharedMesh.vertexCount, "vertices");
                a.Expect("log.hiddenPolygons", "Skin 1");
            }
        }

        [Test("RemoveHiddenPolygons: nothing goes when it is off, for a slimmer waist, another name or a whole mesh")]
        public void KeepsPolygonsThatCanBeSeen()
        {
            foreach (var (shape, size, bones, on) in new[] { ("Shrink_Arm", .01f, 2, false), ("Shrink_Waist", .8f, 2, true), ("Arm", .01f, 2, true), ("Shrink_Arm", .01f, 1, true) })
            {
                var a = Body(shape, size, bones);
                a.Outfit(on ? new[] { "RemoveBlendShapes", "RemoveHiddenPolygons" } : new[] { "RemoveBlendShapes" });
                Assert.AreEqual(bones, Triangles(a), shape + " triangles");
                a.Expect("log.hiddenPolygons", null);
            }
        }

        [Test("RemoveHiddenPolygons: skin that a menu shows again stays")]
        public void KeepsPolygonsOfAToggle()
        {
            var a = Body("Shrink_Arm", .01f);
            a.Toggle("Coat", TestAvatar.Clip("off", ("Skin", typeof(SkinnedMeshRenderer), "blendShape.Shrink_Arm", 0)), TestAvatar.Clip("on", ("Skin", typeof(SkinnedMeshRenderer), "blendShape.Shrink_Arm", 100)));
            a.Baked("RemoveBlendShapes", "RemoveHiddenPolygons");
            Assert.AreEqual(2, Triangles(a), "triangles");
        }

        static TestAvatar MovingTogether(float second)
        {
            var a = new TestAvatar();
            var r = a.Skinned("Shirt", TestAvatar.Material("Red"));
            TestAvatar.Shape(r, "Long", Up);
            TestAvatar.Shape(r, "Wide", Right);
            var type = typeof(SkinnedMeshRenderer);
            a.Toggle("Big", TestAvatar.Clip("small", ("Shirt", type, "blendShape.Long", 0), ("Shirt", type, "blendShape.Wide", 0)), TestAvatar.Clip("big", ("Shirt", type, "blendShape.Long", 100), ("Shirt", type, "blendShape.Wide", second)));
            return a;
        }

        [Test("MergeSameShapes: shapes that always move together become one, also by different amounts")]
        public void MergeSameShapes()
        {
            foreach (var second in new[] { 100f, 50f })
            {
                var a = MovingTogether(second);
                a.Baked("MergeSameShapes");
                Assert.AreEqual(1, Shapes(a.Only).Length, "blendshapes");
                a.Expect("log.sameShapes", "Shirt 1");
            }
        }

        [Test("MergeSameShapes: shapes that move at different times stay")]
        public void KeepsOtherShapes()
        {
            var a = MovingTogether(0);
            a.Toggle("Wider", TestAvatar.Clip("narrow", ("Shirt", typeof(SkinnedMeshRenderer), "blendShape.Wide", 0)), TestAvatar.Clip("wide", ("Shirt", typeof(SkinnedMeshRenderer), "blendShape.Wide", 100)));
            a.Baked("MergeSameShapes");
            Assert.AreEqual(2, Shapes(a.Only).Length, "blendshapes");
        }

        [Test("MergeSameShapes: shapes of two outfits that follow the same slider become one")]
        public void MergesSyncedShapes()
        {
            foreach (var on in new[] { true, false })
            {
                var a = TwoMeshes();
                foreach (var name in new[] { "Shirt", "Shoes" })
                {
                    var r = a.Find(name).GetComponent<SkinnedMeshRenderer>();
                    TestAvatar.Shape(r, name + "_Big", Up);
                    r.gameObject.AddComponent<nadena.dev.modular_avatar.core.ModularAvatarBlendshapeSync>().Bindings.Add(new nadena.dev.modular_avatar.core.BlendshapeBinding
                    {
                        ReferenceMesh = new nadena.dev.modular_avatar.core.AvatarObjectReference { referencePath = "Body" }, Blendshape = "Big", LocalBlendshape = name + "_Big"
                    });
                }
                a.Outfit(on ? new[] { "MergeMeshes", "MergeSameShapes" } : new[] { "MergeMeshes" });
                Assert.SequenceEqual(on ? new[] { "Shirt_Big" } : new[] { "Shirt_Big", "Shoes_Big" }, Shapes(a.Only), "blendshapes");
                var sync = a.Only.GetComponent<nadena.dev.modular_avatar.core.ModularAvatarBlendshapeSync>();
                Assert.SequenceEqual(Shapes(a.Only), sync.Bindings.Select(b => b.LocalBlendshape).ToArray(), "every shape still follows the slider");
            }
        }
    }
}
