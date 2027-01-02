using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRC.SDKBase { public abstract class VRC_SpatialAudioSource : MonoBehaviour { } }
namespace VRC.SDK3.Avatars.Components { public sealed class VRCSpatialAudioSource : VRC.SDKBase.VRC_SpatialAudioSource { } }
namespace VRC.Dynamics { public abstract class VRCConstraintBase : MonoBehaviour { public Transform TargetTransform; } public sealed class VRCParentConstraint : VRCConstraintBase { public Transform Source; } }

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>Savings on the finished avatar: what they take away, and above all what they must leave alone.</summary>
    [TestGroup("Savings")]
    public sealed class SavingsTests
    {
        // ---------------------------------------------------------------- materials that a menu swaps

        /// <summary>The matcap of these is switched off.</summary>
        static Material Dress(string color)
        {
            var m = TestAvatar.Material(color, TestAvatar.Texture(color), TestAvatar.LilToon);
            m.SetTexture("_MatCapTex", TestAvatar.Texture("matcap"));
            return m;
        }

        static AnimationClip Puts(string path, int slot, params Material[] materials)
        {
            var clip = new AnimationClip { name = "puts " + materials[0].name };
            AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding { path = path, type = typeof(SkinnedMeshRenderer), propertyName = "m_Materials.Array.data[" + slot + "]", isPPtrCurve = true }, materials.Select((m, i) => new ObjectReferenceKeyframe { time = i, value = m }).ToArray());
            return clip;
        }

        static Material[] Swapped(TestAvatar a) => a.NowFx.animationClips.Distinct().SelectMany(c => AnimationUtility.GetObjectReferenceCurveBindings(c).SelectMany(b => AnimationUtility.GetObjectReferenceCurve(c, b))).Select(k => (Material)k.value).ToArray();
        static int MatCaps(IEnumerable<Material> all) => all.Distinct().Count(m => m.GetTexture("_MatCapTex"));

        sealed class Closet
        {
            public readonly TestAvatar A = new TestAvatar();
            public readonly Material Red = Dress("red"), Blue = Dress("blue"), Green = Dress("green");
            public readonly SkinnedMeshRenderer Dressed;
            public Closet()
            {
                Dressed = A.Skinned("Dress", Red);
                A.Skinned("Body", TestAvatar.Material("skin"));
                A.Toggle("Color", Puts("Dress", 0, Red), Puts("Dress", 0, Blue, Green));
            }
        }

        [Test("The colors of a menu lose the textures of switched-off effects, and the animator puts on the new materials")]
        public void CleansSwappedMaterials()
        {
            var c = new Closet();
            c.A.Baked("RemoveUnusedTextures");
            var now = Swapped(c.A);
            Assert.AreEqual("red blue green", string.Join(" ", now.Select(m => m.GetTexture("_MainTex").name)), "the same colors in the same order");
            Assert.AreEqual(0, MatCaps(now), "matcaps that nobody sees");
            Assert.IsTrue(now[0] == c.Dressed.sharedMaterial, "the mesh and the animator have the same material");
            Assert.IsTrue(now.All(m => m != c.Red && m != c.Blue && m != c.Green), "new materials instead of changed files");
            c.A.Expect("log.unusedTextures", "3");
        }

        [Test("Before the other tools are done, swapped materials stay as they are")]
        public void WaitsForTheFinishedAvatar()
        {
            var c = new Closet();
            c.A.Outfit("RemoveUnusedTextures");
            Assert.SequenceEqual(new[] { c.Red, c.Blue, c.Green }, Swapped(c.A), "the same files");
            Assert.IsTrue(c.Dressed.sharedMaterial == c.Red, "also on the mesh");
        }

        [Test("An effect that an animation switches on keeps its textures on every color")]
        public void KeepsAnimatedEffectsOfColors()
        {
            var c = new Closet();
            c.A.AddLayer("Shine", new AnimatorState { name = "On", motion = TestAvatar.Clip("shine", ("Dress", typeof(SkinnedMeshRenderer), "material._UseMatCap", 1f)) });
            c.A.Baked("RemoveUnusedTextures");
            Assert.SequenceEqual(new[] { c.Red, c.Blue, c.Green }, Swapped(c.A), "the same files");
        }

        [Test("A color stays the same file when something else than the animator names it")]
        public void KeepsColorsThatOthersName()
        {
            foreach (var who in new[] { "component", "list", "old animator", "other animator", "excluded", "other setting" })
            {
                var c = new Closet();
                var other = TestAvatar.Bone("Other", c.A.Root.transform).gameObject;
                switch (who)
                {
                    case "component": other.AddComponent<ModularAvatarMaterialSetter>().material = c.Blue; break;
                    case "list": other.AddComponent<Anatawa12.AvatarOptimizer.MaterialList>().materials = new[] { c.Blue }; break;
                    case "old animator": case "other animator":
                        var old = new AnimatorController { name = "old", layers = new[] { new AnimatorControllerLayer { name = "old", stateMachine = new AnimatorStateMachine { states = new[] { new ChildAnimatorState { state = new AnimatorState { motion = Puts("Dress", 0, c.Blue) } } } } } } };
                        (who == "old animator" ? c.A.Root : other).AddComponent<Animator>().runtimeAnimatorController = old; break;
                    case "excluded": c.A.Settings.Excluded.Add(c.A.Skinned("Statue", c.Blue).gameObject); break;
                    case "other setting":
                        var clip = new AnimationClip { name = "odd" };
                        AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding { path = "Dress", type = typeof(Light), propertyName = "m_CustomSkybox", isPPtrCurve = true }, new[] { new ObjectReferenceKeyframe { value = c.Blue } });
                        c.A.AddLayer("Odd", new AnimatorState { name = "On", motion = clip }); break;
                }
                c.A.Baked("RemoveUnusedTextures");
                Assert.IsTrue(Swapped(c.A).Contains(c.Blue), who + ": blue stays");
                Assert.AreEqual(1, MatCaps(Swapped(c.A)), who + ": the others do not have to");
            }
        }

        [Test("Every mesh and slot that the animator puts a color on is known")]
        public void KnowsThePlacesOfColors()
        {
            var c = new Closet();
            var two = c.A.Skinned("Hat", TestAvatar.Material("straw"), c.Red);
            c.A.AddLayer("Hat", new AnimatorState { name = "On", motion = Puts("Hat", 1, c.Blue) });
            var o = new PokoOptimizer(c.A.Root, c.A.Settings, new PokoReport(), PokoStore.InBuild(_ => { }, null));
            o.Baked();
            var swaps = new PokoSwaps(o, new PokoAnimator(o));
            Assert.AreEqual("blue0 green0 red0", string.Join(" ", swaps.On(c.Dressed).Select(p => p.m.name + p.slot).OrderBy(x => x)), "the dress");
            Assert.AreEqual("blue1", string.Join(" ", swaps.On(two).Select(p => p.m.name + p.slot)), "the hat");
            Assert.IsTrue(swaps.IsNear(c.Red) && !swaps.IsNear(two.sharedMaterials[0]), "only what shares a texture is looked at again");
            Assert.AreEqual(12, PokoSwaps.SlotOf("m_Materials.Array.data[12]"), "a slot");
            Assert.AreEqual(-1, PokoSwaps.SlotOf("m_Materials.Array.size"), "no slot");
        }

        [Test("A color with a texture that is no file only changes where the new material can be stored")]
        public void KeepsColorsThatCanNotBeStored()
        {
            foreach (var stored in new[] { true, false })
            {
                var c = new Closet();
                foreach (var m in new[] { c.Red, c.Blue, c.Green }) foreach (var n in new[] { "_MainTex", "_MatCapTex" }) m.GetTexture(n).Stored = stored || m != c.Blue;
                var o = new PokoOptimizer(c.A.Root, c.A.Settings, new PokoReport(), PokoStore.InFolder("Assets/Test"));
                o.Baked();
                Assert.AreEqual(stored ? "blue green red" : "green red", string.Join(" ", new PokoSwaps(o, new PokoAnimator(o)).Free.Select(m => m.name).OrderBy(x => x)), stored ? "all are files" : "one is not");
            }
        }

        [Test("When the last step fails after the colors were changed, the avatar gets its own materials and clips back")]
        public void PutsColorsBack()
        {
            var c = new Closet();
            c.A.Settings.Options.RemoveUnusedTextures = true;
            var report = new PokoReport();
            var store = PokoStore.InBuild(_ => { }, null);
            var tries = 0;
            PokoGuard.Run(c.A.Root, c.A.Settings, report, () => new PokoOptimizer(c.A.Root, c.A.Settings, report, store), o =>
            {
                o.Baked();
                if (tries++ > 0) return;
                Assert.IsTrue(!Swapped(c.A).Contains(c.Blue), "the first try has changed the colors");
                // the name of the step is forgotten at the end, so this stands for an error inside of it
                PokoOptimizer.Failing = step => { if (step != "formats") return; PokoOptimizer.Failing = null; throw new Exception("test"); };
                o.Baked();
            }, store);
            Assert.AreEqual(2, tries, "tried again");
            Assert.SequenceEqual(new[] { c.Red, c.Blue, c.Green }, Swapped(c.A), "the animator");
            Assert.IsTrue(c.A.Root.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterial == c.Red), "the mesh");
        }

        // ---------------------------------------------------------------- textures of an earlier shader

        static Material Converted(Shader shader, params string[] old)
        {
            var m = TestAvatar.Material("converted", TestAvatar.Texture("color"), shader);
            foreach (var n in old) m.SetTexture(n, TestAvatar.Texture(n));
            return m;
        }

        [Test("Textures of an earlier shader go on the finished avatar, but not those that VRChat or a world can show")]
        public void DropsTexturesOfAnEarlierShader()
        {
            string Left(Material m) => string.Join(" ", new[] { "_ShadeTexture", "_OcclusionMap", "_Udon_VideoTex", "_MainTex" }.Where(n => m.GetTexture(n)));
            var old = new[] { "_ShadeTexture", "_OcclusionMap", "_Udon_VideoTex" };
            foreach (var (shader, baked, left) in new[] { (TestAvatar.LilToon, true, "_OcclusionMap _Udon_VideoTex _MainTex"), (TestAvatar.LilToon, false, "_ShadeTexture _OcclusionMap _Udon_VideoTex _MainTex"), (new Shader { name = "Someone/Special" }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one), true, "_ShadeTexture _OcclusionMap _Udon_VideoTex _MainTex") })
            {
                var a = new TestAvatar();
                var r = a.Skinned("Mesh", Converted(shader, old));
                if (baked) a.Baked("RemoveUnusedTextures"); else a.Outfit("RemoveUnusedTextures");
                Assert.AreEqual(left, Left(r.sharedMaterial), shader.name + (baked ? "" : ", before the other tools"));
            }
        }

        // ---------------------------------------------------------------- hidden objects

        [Test("A hidden prop goes together with its physics, sound and constraints")]
        public void RemovesHiddenProps()
        {
            foreach (var type in new[] { typeof(Rigidbody), typeof(Collider), typeof(Joint), typeof(Cloth), typeof(VRC.SDK3.Avatars.Components.VRCSpatialAudioSource), typeof(VRC.Dynamics.VRCParentConstraint), typeof(ModularAvatarRemoveVertexColor) })
            {
                var a = new TestAvatar();
                a.Skinned("Body", TestAvatar.Material("skin"));
                var prop = TestAvatar.Static("Prop", a.Hips, TestAvatar.Material("wood"));
                prop.gameObject.AddComponent(type);
                prop.gameObject.SetActive(false);
                a.Outfit("RemoveUnusedObjects");
                Assert.AreEqual(type == typeof(ModularAvatarRemoveVertexColor), (bool)a.Find("Prop"), type.Name);
            }
        }

        [Test("A hidden constraint that moves something outside stays, and so does a prop that is pointed at or can be shown")]
        public void KeepsHiddenPropsInUse()
        {
            foreach (var why in new[] { "target inside", "target outside", "pointed at", "toggled" })
            {
                var a = new TestAvatar();
                a.Skinned("Body", TestAvatar.Material("skin"));
                var prop = TestAvatar.Static("Prop", a.Hips, TestAvatar.Material("wood"));
                var c = prop.gameObject.AddComponent<VRC.Dynamics.VRCParentConstraint>();
                // where it looks does not matter
                c.Source = a.Chest;
                c.TargetTransform = why == "target outside" ? TestAvatar.Bone("Moved", a.Root.transform) : why == "target inside" ? prop.transform : null;
                if (why == "pointed at") TestAvatar.Bone("Setup", a.Root.transform).gameObject.AddComponent<ModularAvatarMaterialSetter>().targetObject = prop.gameObject;
                if (why == "toggled") a.ToggleObject("Prop", "Hips/Prop");
                prop.gameObject.SetActive(false);
                a.Outfit("RemoveUnusedObjects");
                Assert.AreEqual(why != "target inside", (bool)a.Find("Prop"), why);
            }
        }

        [Test("Physics on an object that is shown stays")]
        public void KeepsPhysicsOfShownObjects()
        {
            var a = new TestAvatar();
            var prop = TestAvatar.Static("Prop", a.Hips, TestAvatar.Material("wood"));
            prop.gameObject.AddComponent<Rigidbody>();
            prop.enabled = false;
            a.Outfit("RemoveUnusedObjects");
            Assert.IsTrue(prop && prop.GetComponent<Rigidbody>(), "its mesh is hidden, but the object is not");
        }

        // ---------------------------------------------------------------- the texture limit

        [Test("The texture limit of the project is changed once for all textures, and comes back also after an error")]
        public void ChangesTheTextureLimitOnce()
        {
            var seen = new List<string>();
            try
            {
                QualitySettings.globalTextureMipmapLimit = 2;
                PokoOptimizer.Failing = step => seen.Add(step + QualitySettings.globalTextureMipmapLimit);
                var a = new TestAvatar();
                a.Skinned("Body", TestAvatar.Material("skin"));
                a.Outfit("RemoveUnusedTextures", "CompactFormats");
                Assert.IsTrue(seen.Contains("scan2") && seen.Contains("measure0") && seen.Contains("formats0"), string.Join(" ", seen));
                Assert.AreEqual(2, QualitySettings.globalTextureMipmapLimit, "after the work");
                PokoOptimizer.Failing = step => { if (step == "formats") throw new Exception("test"); };
                Assert.Throws<Exception>(() => a.Outfit(), "the step fails");
                Assert.AreEqual(2, QualitySettings.globalTextureMipmapLimit, "after an error");
            }
            finally { PokoOptimizer.Failing = null; QualitySettings.globalTextureMipmapLimit = 0; }
        }
    }
}
