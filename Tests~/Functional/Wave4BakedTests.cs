using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace nadena.dev.modular_avatar.core
{
    public enum ShapeChangeType { Delete, Set }
    public sealed class ChangedShape { public AvatarObjectReference Object = new AvatarObjectReference(); public string ShapeName = ""; public ShapeChangeType ChangeType; public float Value; }
    public sealed class ModularAvatarShapeChanger : MonoBehaviour { internal List<ChangedShape> m_shapes = new List<ChangedShape>(); public List<ChangedShape> Shapes => m_shapes; }
    public sealed class ModularAvatarMergeArmature : MonoBehaviour { public AvatarObjectReference mergeTarget = new AvatarObjectReference(); public string prefix = "", suffix = ""; }
}

namespace PokoOptimizedTool.FunctionalTests
{
    using nadena.dev.modular_avatar.core;

    /// <summary>Two objects with the same path, and animations that are easily taken for something else.</summary>
    [TestGroup("Finished avatar")]
    public sealed class Wave4BakedTests
    {
        static readonly Vector3 Up = new Vector3(0, .5f, 0);

        static Transform EditorOnly(TestAvatar a, string name)
        {
            var t = TestAvatar.Bone(name, a.Root.transform);
            t.gameObject.tag = "EditorOnly";
            return t;
        }

        // ---------------------------------------------------------------- EditorOnly objects

        [Test("MergeMeshes: a toggled outfit stays apart when an EditorOnly object above it has the same path")]
        public void KeepsToggledOutfitBehindEditorOnlyTwin()
        {
            var a = new TestAvatar();
            var old = EditorOnly(a, "Outfit");
            TestAvatar.Bone("Shirt", old); TestAvatar.Bone("Part", old);
            EditorOnly(a, "Notes");
            a.Skinned("Shirt", TestAvatar.Bone("Outfit", a.Root.transform), new[] { a.Hips }, TestAvatar.Material("Red"));
            a.Skinned("Shoes", a.Root.transform, new[] { a.Chest }, TestAvatar.Material("Shoes"));
            a.ToggleObject("Show", "Outfit");
            a.Baked("MergeMeshes");
            Assert.AreEqual(2, a.Count<Renderer>(), "meshes");
            Assert.IsTrue(!old, "the one that VRChat would remove");
            Assert.IsNotNull(a.Find("Notes"), "an EditorOnly object that hides nothing");
        }

        [Test("RemoveBlendShapes: an animated shape stays when an EditorOnly mesh above has the same path")]
        public void KeepsAnimatedShapeBehindEditorOnlyTwin()
        {
            var a = new TestAvatar();
            // not "Body", because the shapes of that one stay for dances anyway
            EditorOnly(a, "Face");
            var face = a.Skinned("Face", TestAvatar.Material("Skin"));
            TestAvatar.Shape(face, "Smile", Up);
            a.Toggle("Smile", TestAvatar.Clip("a", ("Face", typeof(SkinnedMeshRenderer), "blendShape.Smile", 0)), TestAvatar.Clip("b", ("Face", typeof(SkinnedMeshRenderer), "blendShape.Smile", 100)));
            a.Baked("RemoveBlendShapes");
            Assert.AreEqual(1, face.sharedMesh.blendShapeCount, "shapes");
        }

        [Test("MergeToggleLayers: the normal values come from the real object, not from an EditorOnly one with the same path")]
        public void TakesNormalValuesFromTheRealObject()
        {
            var a = new TestAvatar();
            a.Settings.KeepMmd = false;
            foreach (var name in new[] { "Shirt", "Shoes" })
            {
                EditorOnly(a, name).gameObject.SetActive(false);
                a.Skinned(name, TestAvatar.Material(name));
                a.Toggle(name, null, TestAvatar.Clip(name + " off", (name, typeof(GameObject), "m_IsActive", 0)));
            }
            // Baked compares the looks
            a.Baked("MergeToggleLayers");
            a.Expect("log.toggleLayers", "2");
        }

        // ---------------------------------------------------------------- targets of Modular Avatar

        [Test("RemoveBlendShapes: a Shape Changer means its direct target, and with a path only the one that is not EditorOnly")]
        public void FindsTheTargetOfAShapeChanger()
        {
            foreach (var how in new[] { "direct", "path", "none" })
            {
                var a = new TestAvatar();
                SkinnedMeshRenderer old = a.Skinned("Body_base", TestAvatar.Material("Old")), body = a.Skinned("Body_base", TestAvatar.Material("Skin"));
                if (how == "path") old.gameObject.tag = "EditorOnly"; else old.gameObject.SetActive(false);
                foreach (var r in new[] { old, body }) TestAvatar.Shape(r, "Shrink_Chest", Up);
                if (how != "none")
                    TestAvatar.Bone("Setup", a.Root.transform).gameObject.AddComponent<ModularAvatarShapeChanger>().Shapes.Add(new ChangedShape
                        { Object = new AvatarObjectReference { referencePath = "Body_base", targetObject = how == "direct" ? body.gameObject : null }, ShapeName = "Shrink_Chest", ChangeType = ShapeChangeType.Set, Value = 100 });
                a.Outfit("RemoveBlendShapes");
                Assert.AreEqual(how == "none" ? 0 : 1, body.sharedMesh.blendShapeCount, "shapes, " + how);
            }
        }

        [Test("RemoveBones: Merge Armature means its direct target, and with a path only the one that is not EditorOnly")]
        public void FindsTheTargetOfMergeArmature()
        {
            foreach (var how in new[] { "direct", "path", "none" })
            {
                var a = new TestAvatar();
                Transform old = TestAvatar.Bone("Armature", a.Root.transform), real = TestAvatar.Bone("Armature", a.Root.transform);
                if (how == "path") old.gameObject.tag = "EditorOnly";
                var tail = TestAvatar.Bone("Tail", real);
                // the body does not use the tail itself, only the outfit does
                a.Skinned("Shirt", a.Root.transform, new[] { a.Hips, a.Chest }, TestAvatar.Material("Red")).bones = new[] { a.Hips, a.Chest, tail };
                var outfit = TestAvatar.Bone("Outfit", a.Root.transform);
                a.Skinned("Skirt", outfit, new[] { TestAvatar.Bone("Tail", outfit) }, TestAvatar.Material("Blue"));
                if (how != "none") outfit.gameObject.AddComponent<ModularAvatarMergeArmature>().mergeTarget = new AvatarObjectReference { referencePath = "Armature", targetObject = how == "direct" ? real.gameObject : null };
                a.Outfit("RemoveBones");
                Assert.AreEqual(how != "none", (bool)tail, "the bone that the outfit is merged onto, " + how);
            }
        }

        // ---------------------------------------------------------------- animator

        [Test("RemoveUselessLayers: a clip keeps its length when all of its curves go, also a length of zero")]
        public void KeepsTheLengthOfEmptyClips()
        {
            foreach (var length in new[] { 0f, .5f })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Red"));
                var wait = TestAvatar.Clip("wait", ("Gone", typeof(GameObject), "m_IsActive", 1));
                if (length > 0) AnimationUtility.SetEditorCurve(wait, EditorCurveBinding.FloatCurve("Gone", typeof(GameObject), "m_IsActive"), new AnimationCurve(new Keyframe(0, 1, 0, 0), new Keyframe(length, 1, 0, 0)));
                a.Toggle("Shirt", wait, TestAvatar.Clip("off", ("Shirt", typeof(GameObject), "m_IsActive", 0)));
                a.Baked("RemoveUselessLayers");
                a.Expect("log.deadCurves", "1");
                Assert.AreEqual(length, a.NowFx.animationClips.Single(c => c.name == "wait").length, "length");
            }
        }

        [Test("MergeMeshes: the switch of a PhysBone is not the switch of the mesh beside it")]
        public void KeepsSwitchedMeshApartFromPhysBone()
        {
            foreach (var both in new[] { false, true })
            {
                var a = new TestAvatar();
                SkinnedMeshRenderer hair = a.Skinned("Hair", TestAvatar.Material("Red")), dress = a.Skinned("Dress", TestAvatar.Material("Blue"));
                hair.gameObject.AddComponent<VRCPhysBone>().rootTransform = TestAvatar.Chain("Ribbon", a.Chest, 2)[0];
                AnimationClip Clip(string name, float on)
                {
                    var clip = TestAvatar.Clip(name, ("Hair", typeof(VRCPhysBone), "m_Enabled", on), ("Dress", typeof(SkinnedMeshRenderer), "m_Enabled", on));
                    if (both) AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Hair", typeof(SkinnedMeshRenderer), "m_Enabled"), new AnimationCurve(new Keyframe(0, on, 0, 0)));
                    return clip;
                }
                a.Toggle("Dress", Clip("off", 0), Clip("on", 1));
                a.Baked("MergeMeshes");
                Assert.AreEqual(both ? 1 : 2, a.Count<Renderer>(), both ? "both meshes are switched" : "only the dress is switched");
            }
        }

        [Test("MergeToggleLayers: with an override controller in another slot every layer stays, because it may count them")]
        public void KeepsLayersWithOverrideControllers()
        {
            foreach (var covered in new[] { true, false })
            {
                var a = new TestAvatar();
                a.Settings.KeepMmd = false;
                foreach (var name in new[] { "Shirt", "Shoes" }) { a.Skinned(name, TestAvatar.Material(name)); a.ToggleObject(name, name); }
                var layers = a.LayerNames;
                var action = new AnimatorController { name = "Action", layers = new[] { new AnimatorControllerLayer { name = "Action", defaultWeight = 1, stateMachine = new AnimatorStateMachine { name = "Action" } } } };
                a.Descriptor.baseAnimationLayers = a.Descriptor.baseAnimationLayers.Append(new VRCAvatarDescriptor.CustomAnimLayer
                    { type = VRCAvatarDescriptor.AnimLayerType.Action, animatorController = covered ? new AnimatorOverrideController { name = "Override", runtimeAnimatorController = action } : (RuntimeAnimatorController)action }).ToArray();
                a.Baked("MergeToggleLayers");
                Assert.AreEqual(covered, layers.SequenceEqual(a.LayerNames), covered ? "override controller" : "plain controller");
            }
        }
    }
}
