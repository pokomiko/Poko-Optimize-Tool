using System;
using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEngine;

// like in VRCFury. Only the base is another one, because the field of the fake component holds an ArmatureLink
namespace VF.Model.Feature
{
    [Managed] public sealed class Toggle : ArmatureLink { public State state = new State(); }
}
namespace VF.Model
{
    public sealed class State { public List<StateAction.Action> actions = new List<StateAction.Action>(); }
}
namespace VF.Model.StateAction
{
    [Managed] public abstract class Action { }
    [Managed] public sealed class ObjectToggleAction : Action { public GameObject obj; }
    [Managed] public sealed class BlendShapeAction : Action { public string blendShape = ""; public Renderer renderer; public bool allRenderers = true; }
    [Managed] public sealed class MaterialAction : Action { public Renderer renderer; public int materialIndex; }
}

namespace PokoOptimizedTool.FunctionalTests
{
    using VF.Model;
    using VF.Model.StateAction;

    /// <summary>Slots, materials and sheets that were kept apart for no reason.</summary>
    [TestGroup("Wave 4 materials")]
    public sealed class Wave4MaterialTests
    {
        static Material Red => TestAvatar.Material("Red");

        static VRCFury Toggle(GameObject on, params VF.Model.StateAction.Action[] actions)
        {
            var fury = on.AddComponent<VRCFury>();
            fury.content = new VF.Model.Feature.Toggle { state = new State { actions = actions.ToList() } };
            return fury;
        }

        [Test("MergeSlots: a VRCFury toggle that only shows a mesh or moves its shapes does not keep the slots, any other one does")]
        public void MergesSlotsOfToggledMeshes()
        {
            var cases = new (string what, int slots, Action<SkinnedMeshRenderer, GameObject> set)[]
            {
                ("no toggle", 1, (r, g) => { }),
                ("object", 1, (r, g) => Toggle(g, new ObjectToggleAction { obj = r.gameObject })),
                ("blendshape", 1, (r, g) => Toggle(g, new BlendShapeAction { blendShape = "Slim", renderer = r, allRenderers = false }, new ObjectToggleAction { obj = r.gameObject })),
                ("on the mesh itself", 1, (r, g) => Toggle(r.gameObject, new ObjectToggleAction { obj = r.gameObject })),
                ("material in the same toggle", 2, (r, g) => Toggle(g, new MaterialAction { renderer = r }, new ObjectToggleAction { obj = r.gameObject })),
                ("material in another toggle", 2, (r, g) => { Toggle(g, new ObjectToggleAction { obj = r.gameObject }); Toggle(g, new MaterialAction { renderer = r }); }),
                ("action without a type", 2, (r, g) => Toggle(g, null, new ObjectToggleAction { obj = r.gameObject })),
                ("material on the mesh itself", 2, (r, g) => Toggle(r.gameObject, new MaterialAction { materialIndex = 1 })),
                ("nothing in it, on the mesh itself", 2, (r, g) => r.gameObject.AddComponent<VRCFury>().content = null),
                ("another feature on the mesh itself", 2, (r, g) => r.gameObject.AddComponent<VRCFury>())
            };
            foreach (var (what, slots, set) in cases)
            {
                var a = new TestAvatar();
                var red = Red;
                var shirt = a.Skinned("Shirt", red, red);
                TestAvatar.Shape(shirt, "Slim", Vector3.up);
                set(shirt, TestAvatar.Bone("Setup", a.Root.transform).gameObject);
                a.Outfit("MergeSlots");
                Assert.AreEqual(slots, shirt.sharedMaterials.Length, what);
                Assert.AreEqual(1, shirt.sharedMesh.blendShapeCount, "shapes, " + what);
            }
        }

        [Test("MergeSlots: equal slots also become one at the end of a build when there is nothing to join")]
        public void MergesSlotsInTheLastStage()
        {
            foreach (var (what, slots) in new[] { ("alone", 1), ("with all mesh steps", 1), ("switched off", 2), ("another optimizer", 2), ("a menu swaps one", 2), ("see-through in between", 3) })
            {
                var a = new TestAvatar();
                var red = Red;
                Material veil = TestAvatar.Material("Veil"), clear = TestAvatar.Material("Clear");
                veil.color = Color.black;
                veil.renderQueue = clear.renderQueue = 3000;
                var shirt = what == "see-through in between" ? a.Skinned("Shirt", clear, veil, clear) : a.Skinned("Shirt", red, red);
                if (what == "another optimizer") a.Root.AddComponent<TraceAndOptimize>();
                if (what == "a menu swaps one")
                {
                    var clip = new AnimationClip { name = "Swap" };
                    var slot = EditorCurveBinding.FloatCurve("Shirt", typeof(SkinnedMeshRenderer), "m_Materials.Array.data[1]");
                    slot.isPPtrCurve = true;
                    AnimationUtility.SetObjectReferenceCurve(clip, slot, new[] { new ObjectReferenceKeyframe { value = TestAvatar.Material("Blue") } });
                    a.Toggle("Swap", TestAvatar.Clip("Nothing"), clip);
                }
                if (what == "with all mesh steps") a.Baked("MergeSlots", "MergeMeshes", "RemoveBlendShapes", "RemoveBones"); else if (what == "switched off") a.Baked("MergeMeshes"); else a.Baked("MergeSlots");
                Assert.AreEqual(slots, shirt.sharedMaterials.Length, what);
            }
        }

        [Test("MergeMaterials: lightmap flags do not keep equal materials apart, the emission keyword and instancing do")]
        public void IgnoresLightmapFlags()
        {
            foreach (var (what, materials, set) in new (string, int, Action<Material>)[]
            {
                ("lightmap flags", 1, m => m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive),
                ("light from both sides", 1, m => m.doubleSidedGI = true),
                ("emission", 2, m => m.shaderKeywords = new[] { "_EMISSION" }),
                ("instancing", 2, m => m.enableInstancing = true)
            })
            {
                var a = new TestAvatar();
                Material one = Red, two = Red;
                set(two);
                a.Skinned("Shirt", one); a.Skinned("Shoes", two);
                a.Outfit("MergeMaterials");
                Assert.AreEqual(materials, a.Root.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial).Distinct().Count(), what);
            }
        }

        [Test("PackTextures: a small sheet is allowed for materials that have no textures, and large ones have the same limit as before")]
        public void AllowsSmallSheetsForColors()
        {
            const long MB = 1 << 20;
            Assert.IsTrue(PokoSheets.IsWorthIt(0, 0, 2, 5600), "three plain colors");
            Assert.IsFalse(PokoSheets.IsWorthIt(0, 0, 2, 70000), "a large sheet for nothing but colors");
            Assert.IsTrue(PokoSheets.IsWorthIt(20 * MB, 20 * MB, 2, 20 * MB), "as large as before");
            Assert.IsFalse(PokoSheets.IsWorthIt(20 * MB, 20 * MB, 2, 20 * MB + 1), "larger than before");
            Assert.IsTrue(PokoSheets.IsWorthIt(5 * MB, 20 * MB, 2, 6 * MB), "a slot is worth a little");
            Assert.IsFalse(PokoSheets.IsWorthIt(5 * MB, 20 * MB, 2, 7 * MB), "but not that much");
        }

        [Test("Two pictures are only the same when every byte is, up to the last one")]
        public void ComparesEveryByte()
        {
            foreach (var n in new[] { 0, 1, 7, 64, 1003 })
            {
                var bytes = Enumerable.Range(0, n).Select(i => (byte)(i * 7)).ToArray();
                var colors = bytes.Select(b => new Color32(b, 1, 2, 3)).ToArray();
                Assert.IsTrue(PokoMaterials.SameBytes(bytes, bytes.ToArray()) && PokoMaterials.SameBytes(colors, colors.ToArray()), "equal, " + n);
                Assert.IsFalse(PokoMaterials.SameBytes(bytes, bytes.Append((byte)0).ToArray()) || PokoMaterials.SameBytes(colors.Append(default).ToArray(), colors), "another length, " + n);
                if (n == 0) continue;
                var other = bytes.ToArray(); other[n - 1]++;
                var others = colors.ToArray(); others[n - 1].a++;
                Assert.IsFalse(PokoMaterials.SameBytes(bytes, other) || PokoMaterials.SameBytes(colors, others), "the last byte, " + n);
            }
        }
    }
}
