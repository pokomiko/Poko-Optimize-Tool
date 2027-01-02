using System;
using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace VF.Model
{
    // the field of the fake VRCFury component holds an ArmatureLink, so its other features are made from that one
    [Managed] public sealed class FullController : ArmatureLink { public List<ControllerEntry> controllers = new List<ControllerEntry>(); public List<BindingRewrite> rewriteBindings = new List<BindingRewrite>(); }
    public sealed class ControllerEntry { public GuidController controller = new GuidController(); }
    public sealed class GuidController { public string id = ""; public RuntimeAnimatorController objRef; }
    public sealed class BindingRewrite { public string from = "", to = ""; public bool delete; }
    [Managed] public sealed class Toggle : ArmatureLink { public List<MaterialPropertyAction> actions = new List<MaterialPropertyAction>(); }
    [Managed] public sealed class MaterialPropertyAction { public GameObject renderer2; public bool affectAllMeshes; public string propertyName = ""; }
    [Managed] public sealed class BlendShapeLink : ArmatureLink { public string baseObj = ""; }
}

namespace jp.lilxyzw.lilycalinventory.runtime
{
    public sealed class Prop : MonoBehaviour { public string menuName = ""; }
    public sealed class ItemToggler : MonoBehaviour { public ParametersPerMenu parameter = new ParametersPerMenu(); }
    public sealed class ParametersPerMenu { public MaterialReplacer[] materialReplacers = new MaterialReplacer[0]; public MaterialPropertyModifier[] materialPropertyModifiers = new MaterialPropertyModifier[0]; }
    public sealed class MaterialReplacer { public Renderer renderer; public Material[] replaceTo = new Material[0]; }
    public sealed class MaterialPropertyModifier { public Renderer[] renderers = new Renderer[0]; public FloatModifier[] floatModifiers = new FloatModifier[0]; }
    public sealed class FloatModifier { public string propertyName = ""; }
}

namespace net.rs64.TexTransTool
{
    public sealed class TextureSelector { public Texture2D SelectTexture; }
    public sealed class TextureBlender : MonoBehaviour { public TextureSelector TargetTexture = new TextureSelector(); public Texture2D BlendTexture; }
}

namespace Anatawa12.AvatarOptimizer
{
    [RequireComponent(typeof(Renderer))] public abstract class EditSkinnedMeshComponent : MonoBehaviour { }
    public sealed class RemoveMeshByMask : EditSkinnedMeshComponent { }
    public sealed class MaterialList : MonoBehaviour { public Material[] materials = new Material[0]; }
}

namespace nadena.dev.modular_avatar.core
{
    public sealed class ModularAvatarRemoveVertexColor : MonoBehaviour { }
    public sealed class ModularAvatarMaterialSetter : MonoBehaviour { public GameObject targetObject; public Material material; }
}

namespace PokoOptimizedTool.FunctionalTests
{
    using Anatawa12.AvatarOptimizer;
    using jp.lilxyzw.lilycalinventory.runtime;
    using VF.Model;

    /// <summary>What other tools will do with the avatar later in the build, as far as their components tell it.</summary>
    [TestGroup("Other tools")]
    public sealed class ForeignTests
    {
        static GameObject Setup(TestAvatar a) => TestAvatar.Bone("Setup", a.Root.transform).gameObject;

        /// <summary>Names a material setting in a toggle of one of the tools, for one mesh or for all.</summary>
        static void Names(TestAvatar a, string tool, string setting, Renderer on)
        {
            if (tool == "lilycalInventory")
                Setup(a).AddComponent<ItemToggler>().parameter.materialPropertyModifiers = new[] { new MaterialPropertyModifier { renderers = on ? new[] { on } : new Renderer[0], floatModifiers = new[] { new FloatModifier { propertyName = setting } } } };
            else
                Setup(a).AddComponent<VRCFury>().content = new Toggle { actions = { new MaterialPropertyAction { propertyName = setting, affectAllMeshes = !on, renderer2 = on ? on.gameObject : null } } };
        }

        static Material MatCap(string name)
        {
            var m = TestAvatar.Material(name, TestAvatar.Texture(name), TestAvatar.LilToon);
            m.SetTexture("_MatCapTex", TestAvatar.Texture("matcap"));
            return m;
        }

        [Test("RemoveUnusedTextures: an effect that a toggle of VRCFury or lilycalInventory will switch on keeps its texture, others do not")]
        public void KeepsTexturesOfToggledEffects()
        {
            foreach (var tool in new[] { "VRCFury", "lilycalInventory" })
                foreach (var (setting, all) in new[] { ("_UseMatCap", true), ("_UseMatCap", false), ("_Color", true) })
                {
                    var a = new TestAvatar();
                    Renderer shirt = a.Skinned("Shirt", MatCap("Cloth")), shoes = a.Skinned("Shoes", MatCap("Leather"));
                    Names(a, tool, setting, all ? null : shirt);
                    a.Outfit("RemoveUnusedTextures");
                    var what = tool + ", " + setting + (all ? " on all" : " on the shirt");
                    Assert.AreEqual(setting == "_UseMatCap", (bool)shirt.sharedMaterial.GetTexture("_MatCapTex"), "shirt, " + what);
                    Assert.AreEqual(setting == "_UseMatCap" && all, (bool)shoes.sharedMaterial.GetTexture("_MatCapTex"), "shoes, " + what);
                }
        }

        [Test("MergeMaterials: what a toggle will change on one mesh only must not be shared with another one")]
        public void KeepsMaterialsWithToggledSettingsApart()
        {
            foreach (var setting in new[] { "_MatCapColor", "_Color" })
            {
                var a = new TestAvatar();
                // the colors of a matcap that is off differ, and nobody can see that
                Material one = MatCap("One"), two = new Material(one) { name = "Two" };
                two.SetColor("_MatCapColor", new Color(1, 0, 0, 1));
                a.Skinned("Shirt", one); a.Skinned("Shoes", two);
                Names(a, "VRCFury", setting, null);
                a.Outfit("MergeMaterials");
                Assert.AreEqual(setting == "_Color" ? 1 : 2, a.Root.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterial).Distinct().Count(), setting);
            }
        }

        [Test("Textures that TexTransTool looks for stay the same file, and the settings of the user do not change")]
        public void KeepsChosenTextures()
        {
            var real = PokoMaterials.SamePicture;
            try
            {
                PokoMaterials.SamePicture = (x, y) => true;
                foreach (var how in new[] { "target", "only blended in" })
                {
                    var a = new TestAvatar();
                    Texture2D Picture() { var t = TestAvatar.Texture("picture"); var h = new Hash128(); h.Append("picture"); t.imageContentsHash = h; return t; }
                    Texture2D one = Picture(), two = Picture();
                    a.Skinned("Shirt", TestAvatar.Material("First", one));
                    var shoes = a.Skinned("Shoes", TestAvatar.Material("Second", two));
                    var tool = Setup(a).AddComponent<net.rs64.TexTransTool.TextureBlender>();
                    if (how == "target") tool.TargetTexture.SelectTexture = two; else tool.BlendTexture = two;
                    var kept = -1;
                    a.Run(o => { o.Outfit(); kept = o.Settings.KeptTextures.Count; }, "MergeMaterials");
                    Assert.AreEqual(how == "target", shoes.sharedMaterial.GetTexture("_MainTex") == two, how);
                    Assert.AreEqual(how == "target" ? 1 : 0, kept, "every step knows it, " + how);
                    Assert.AreEqual(0, a.Settings.KeptTextures.Count, "the list of the user");
                }
            }
            finally { PokoMaterials.SamePicture = real; }
        }

        [Test("Paths that a Full Controller rewrites count as animated")]
        public void FollowsRewrittenPaths()
        {
            foreach (var (from, to, delete, stays) in new[] { ("Jacket", "", false, true), ("Jacket", "Jacket v2", false, true), ("Coat", "", false, false), ("Jacket", "", true, false) })
            {
                var a = new TestAvatar();
                var jacket = TestAvatar.Bone("Jacket v2", a.Root.transform);
                TestAvatar.Static("Hood", jacket, TestAvatar.Material("Red")).gameObject.SetActive(false);
                var clip = TestAvatar.Clip("Hood on", ("Jacket/Hood", typeof(GameObject), "m_IsActive", 1f));
                var machine = new AnimatorStateMachine { name = "Hood", states = new[] { new ChildAnimatorState { state = new AnimatorState { name = "On", motion = clip } } } };
                var full = new FullController { rewriteBindings = { new BindingRewrite { from = from, to = to, delete = delete } } };
                full.controllers.Add(new ControllerEntry { controller = new GuidController { objRef = new AnimatorController { name = "Jacket", layers = new[] { new AnimatorControllerLayer { name = "Hood", stateMachine = machine, defaultWeight = 1 } } } } });
                jacket.gameObject.AddComponent<VRCFury>().content = full;
                a.Outfit("RemoveUnusedObjects");
                Assert.AreEqual(stays, (bool)a.Find("Hood"), from + " -> " + to + (delete ? " (removed)" : ""));
            }
        }

        [Test("Paths are rewritten like in VRCFury")]
        public void RewritesPaths()
        {
            string Way(string path, params (string, string, bool)[] rules) => PokoFury.Rewrite(path, rules);
            Assert.AreEqual("Hood", Way("Jacket/Hood", ("Jacket/", "", false)), "prefix taken away");
            Assert.AreEqual("Outfit/Jacket/Hood", Way("Jacket/Hood", ("", "Outfit", false)), "prefix added");
            Assert.AreEqual("Hood", Way("Jacket/Hood", ("Jacket", "/", false)), "from the avatar on");
            Assert.AreEqual("Coat", Way("Jacket", ("Jacket", "Coat/", false)), "the object itself");
            Assert.AreEqual("", Way("Jacket", ("Jacket", "", false)), "the start of the clip");
            Assert.AreEqual("Jackets/Hood", Way("Jackets/Hood", ("Jacket", "", false)), "another name that starts the same way");
            Assert.AreEqual("C/Hood", Way("A/Hood", ("A", "B", false), ("B", "C", false)), "one rule after the other");
            Assert.IsNull(Way("A/Hood", ("A", "", true)), "removed");
        }

        [Test("MergeStaticMeshes: a mesh stays when a component of another tool on it can change or switch it")]
        public void KeepsMeshesThatComponentsNeed()
        {
            foreach (var (type, count) in new[] { (typeof(RemoveMeshByMask), 2), (typeof(nadena.dev.modular_avatar.core.ModularAvatarRemoveVertexColor), 2), (typeof(Prop), 2), (typeof(nadena.dev.modular_avatar.core.ModularAvatarMaterialSetter), 2), (typeof(VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBoneCollider), 1) })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Red"));
                TestAvatar.Static("Hat", a.Root.transform, TestAvatar.Material("Blue")).gameObject.AddComponent(type);
                // a setter that names its own object
                if (a.Find("Hat").TryGetComponent<nadena.dev.modular_avatar.core.ModularAvatarMaterialSetter>(out var setter)) setter.targetObject = setter.gameObject;
                a.Outfit("MergeMeshes", "MergeStaticMeshes");
                Assert.AreEqual(count, a.Count<Renderer>(), type.Name);
            }
        }

        [Test("The mesh that VRCFury links shapes to keeps its name and its shapes")]
        public void KeepsLinkedMeshes()
        {
            foreach (var linked in new[] { true, false })
            {
                var a = new TestAvatar();
                TestAvatar.Shape(a.Skinned("Body_base", TestAvatar.Material("Red")), "Slim", new Vector3(0, .5f, 0), 100);
                a.Skinned("Shirt", TestAvatar.Material("Blue"));
                var fury = Setup(a).AddComponent<VRCFury>();
                // another text with this name, like the name of a menu, does not matter
                if (linked) fury.content = new BlendShapeLink { baseObj = "Body_base" }; else fury.content.removeBoneSuffix = "Body_base";
                a.Outfit("MergeMeshes", "RemoveBlendShapes");
                var body = a.Find("Body_base");
                Assert.AreEqual(linked, (bool)body, "its object");
                if (linked) Assert.AreEqual(1, body.GetComponent<SkinnedMeshRenderer>().sharedMesh.blendShapeCount, "its shapes");
            }
        }

        [Test("A list with a material for every slot keeps its length and order, other lists name every material once")]
        public void KeepsMaterialsInTheirSlots()
        {
            var a = new TestAvatar();
            Material old = TestAvatar.Material("Old"), now = TestAvatar.Material("New"), used = TestAvatar.Material("Used"), copy = TestAvatar.Material("Copy"), other = TestAvatar.Material("Other");
            var shirt = a.Skinned("Shirt", now, used, other);
            var toggle = Setup(a).AddComponent<ItemToggler>();
            toggle.parameter.materialReplacers = new[] { new MaterialReplacer { renderer = shirt, replaceTo = new[] { old, old, null, used, other } } };
            var list = Setup(a).AddComponent<MaterialList>();
            list.materials = new[] { old, old, used, other };
            PokoMaterials.ReplaceInLists(a.Root, new Dictionary<Material, Material> { [old] = now, [used] = copy });
            Assert.SequenceEqual(new[] { now, now, null, used, other }, toggle.parameter.materialReplacers[0].replaceTo, "one for each slot");
            Assert.SequenceEqual(new[] { now, used, copy, other }, list.materials, "a plain list");
        }
    }
}
