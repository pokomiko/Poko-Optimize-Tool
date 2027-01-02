using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PokoOptimizedTool.OfflineTests;
using UnityEngine;
using UnityEngine.Rendering;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>What the tool knows about the shaders: settings that do count, and textures that can not move to an Atlas.</summary>
    [TestGroup("Shaders")]
    public sealed class ShaderTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>A name that ends with Tex, Map or Mask is a texture, one with a sign behind it a vector (=) or a color (#), and everything else a number.</summary>
        static Shader Make(string name, params string[] settings)
        {
            var s = new Shader { name = name }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one);
            foreach (var n in settings)
                if (n.EndsWith("=")) s.With(n.TrimEnd('='), ShaderPropertyType.Vector);
                else if (n.EndsWith("#")) s.With(n.TrimEnd('#'), ShaderPropertyType.Color);
                else s.With(n, n.EndsWith("Tex") || n.EndsWith("Map") || n.EndsWith("Mask") ? ShaderPropertyType.Texture : ShaderPropertyType.Float);
            return s;
        }

        static HashSet<string> Set(params string[] names) => new HashSet<string>(names);
        static string Why(Material m, params string[] animated) => PokoShader.Of(m).WhyNotPack(m, Set(animated));

        // ---------------------------------------------------------------- lilToon

        [Test("lilToon: a gem shows its smoothness and its cubemap without the switch for reflections")]
        public void KeepsReflectionOfGems()
        {
            foreach (var (name, smooth, cube) in new[] { ("Hidden/lilToonGem", true, true), ("Hidden/lilToonRefractionBlur", true, false), ("lilToon", false, false) })
            {
                var m = TestAvatar.Material("Stone", TestAvatar.Texture("stone"), Make(name, "_UseReflection", "_ApplyReflection", "_SmoothnessTex", "_ReflectionCubeTex", "_ReflectionColorTex"));
                foreach (var n in new[] { "_SmoothnessTex", "_ReflectionCubeTex", "_ReflectionColorTex" }) m.SetTexture(n, TestAvatar.Texture(n));
                var a = new TestAvatar();
                a.Skinned("Ring", m);
                a.Outfit("RemoveUnusedTextures");
                m = a.Only.sharedMaterial;
                Assert.AreEqual(smooth, (bool)m.GetTexture("_SmoothnessTex"), name + " smoothness");
                Assert.AreEqual(cube, (bool)m.GetTexture("_ReflectionCubeTex"), name + " cubemap");
                Assert.IsFalse(m.GetTexture("_ReflectionColorTex"), name + " color, which none of them reads");
            }
        }

        [Test("lilToon: gems with another smoothness stay two materials")]
        public void KeepsDifferentGems()
        {
            foreach (var name in new[] { "Hidden/lilToonGem", "lilToon" })
            {
                var shader = Make(name, "_UseReflection", "_Smoothness", "_Reflectance");
                foreach (var setting in new[] { "_Smoothness", "_Reflectance" })
                {
                    Material a = new Material(shader), b = new Material(shader);
                    b.SetFloat(setting, .5f);
                    Assert.AreEqual(name == "lilToon", PokoMaterials.Same(a, b, Set()), name + setting);
                }
                var tiled = new Material(Make(name, "_SmoothnessTex"));
                tiled.SetTextureScale("_MainTex", Vector2.one * 2);
                Assert.AreEqual(name == "lilToon" ? 0 : 1, PokoShader.Of(tiled).Elsewhere(tiled, "_SmoothnessTex").Count(st => st == new Vector4(2, 2, 0, 0)), name + " smoothness with the main tiling alone");
            }
        }

        [Test("lilToon: a glow with a depth does not move to an Atlas")]
        public void KeepsDeepGlow()
        {
            foreach (var n in new[] { "_Emission", "_Emission2nd" })
            {
                var m = new Material(Make("lilToon", "_Use" + n.Substring(1), n + "Map", n + "Map_UVMode", n + "ParallaxDepth"));
                m.SetTexture(n + "Map", TestAvatar.Texture("glow"));
                m.SetFloat(n + "ParallaxDepth", .05f);
                Assert.IsNull(Why(m), n + " is off");
                Assert.AreEqual("why.uvEffect", Why(m, "_Use" + n.Substring(1)), n + " can be switched on");
                m.SetFloat("_Use" + n.Substring(1), 1);
                Assert.AreEqual("why.uvEffect", Why(m), n);
                m.SetFloat(n + "Map_UVMode", 1);
                Assert.IsNull(Why(m), n + " with another UV, which stays as it is");
                m.SetFloat(n + "Map_UVMode", 0); m.SetFloat(n + "ParallaxDepth", 0);
                Assert.IsNull(Why(m), n + " without depth");
                Assert.AreEqual("why.uvEffect", Why(m, n + "ParallaxDepth"), n + " with an animated depth");
            }
        }

        [Test("lilToon: effects that turn or fade with the object keep the mesh apart")]
        public void KnowsEffectsOfTheObject()
        {
            bool Uses(string name, Action<Material> change, params string[] animated)
            {
                var m = new Material(Make(name, "_UseShadow", "_ShadowMaskType", "_LightDirectionOverride=", "_DistanceFadeMode", "_DistanceFade=", "_FakeShadowVector="));
                m.SetVector("_LightDirectionOverride", new Vector4(.001f, .002f, .001f, 0)); m.SetVector("_DistanceFade", new Vector4(.1f, .01f, 0, 0)); m.SetVector("_FakeShadowVector", new Vector4(0, 0, 0, .05f));
                change(m);
                return PokoShader.Of(m).UsesPlace(m, Set(animated));
            }
            const string lil = "lilToon", fake = "_lil/[Optional] lilToonFakeShadow";
            Assert.IsFalse(Uses(lil, m => { }), "as it comes");
            Assert.IsFalse(Uses(lil, m => m.SetFloat("_UseShadow", 1)), "a normal shadow");
            Assert.IsFalse(Uses(lil, m => m.SetFloat("_ShadowMaskType", 2)), "the shadow is off");
            foreach (var type in new[] { 1, 2 }) Assert.IsTrue(Uses(lil, m => { m.SetFloat("_UseShadow", 1); m.SetFloat("_ShadowMaskType", type); }), "shadow of a face " + type);
            Assert.IsTrue(Uses(lil, m => m.SetFloat("_ShadowMaskType", 2), "_UseShadow"), "shadow that can be switched on");
            Assert.IsTrue(Uses(lil, m => m.SetVector("_LightDirectionOverride", new Vector4(0, 1, 0, 1))), "light");
            Assert.IsTrue(Uses(lil, m => { }, "_LightDirectionOverride"), "animated light");
            Assert.IsFalse(Uses(lil, m => m.SetFloat("_DistanceFadeMode", 1)), "a fade without strength");
            Assert.IsFalse(Uses(lil, m => m.SetVector("_DistanceFade", new Vector4(.1f, .01f, 1, 0))), "a fade by the distance of the surface");
            Assert.IsTrue(Uses(lil, m => { m.SetFloat("_DistanceFadeMode", 1); m.SetVector("_DistanceFade", new Vector4(.1f, .01f, 1, 0)); }), "fade");
            Assert.IsFalse(Uses(fake, m => { }), "a shadow away from the light");
            Assert.IsTrue(Uses(fake, m => m.SetVector("_FakeShadowVector", new Vector4(0, -1, 0, .05f))), "a shadow with a direction");

            foreach (var type in new[] { 0, 2 })
            {
                var a = new TestAvatar();
                a.Skinned("Shirt", TestAvatar.Material("Red"));
                var face = TestAvatar.Material("Mask", null, Make(lil, "_UseShadow", "_ShadowMaskType"));
                face.SetFloat("_UseShadow", 1); face.SetFloat("_ShadowMaskType", type);
                TestAvatar.Static("Mask", a.Chest, face);
                a.Outfit("MergeMeshes", "MergeStaticMeshes");
                Assert.AreEqual(type == 0 ? 1 : 2, a.Count<Renderer>(), "renderers with type " + type);
            }
        }

        [Test("lilToon: textures of a dissolve or a shadow color that an animation switches on stay")]
        public void KeepsAnimatedDissolve()
        {
            var shader = Make("lilToonCutout", "_DissolveMask", "_DissolveParams=", "_Shadow2ndColor#", "_Shadow2ndColorTex", "_Shadow3rdColor#", "_Shadow3rdColorTex");
            foreach (var (texture, setting, path) in new[] { ("_DissolveMask", "_DissolveParams", ".x"), ("_Shadow2ndColorTex", "_Shadow2ndColor", ".a"), ("_Shadow3rdColorTex", "_Shadow3rdColor", ".a") })
                foreach (var moves in new[] { true, false })
                {
                    var m = TestAvatar.Material("Dress", TestAvatar.Texture("dress"), shader);
                    m.SetTexture(texture, TestAvatar.Texture("mask"));
                    var a = new TestAvatar();
                    a.Skinned("Dress", m);
                    if (moves) a.AddLayer("Vanish", new UnityEditor.Animations.AnimatorState { name = "On", motion = TestAvatar.Clip("on", ("Dress", typeof(SkinnedMeshRenderer), "material." + setting + path, 1)) });
                    a.Outfit("RemoveUnusedTextures");
                    Assert.AreEqual(moves, (bool)a.Only.sharedMaterial.GetTexture(texture), texture + (moves ? " animated" : " off for good"));
                }
            Assert.AreEqual("why.uvEffect", Why(new Material(shader), "_DissolveParams"), "a dissolve that can be switched on reads the UV");
            Assert.IsNull(Why(new Material(shader)), "one that stays off does not");
            var second = new Material(Make("lilToon", "_UseMain2ndTex", "_Main2ndDissolveParams="));
            second.SetVector("_Main2ndDissolveParams", new Vector4(2, 0, .5f, .1f));
            Assert.AreEqual("why.uvEffect", Why(second, "_UseMain2ndTex"), "the layer with the dissolve can be switched on");
            Assert.IsNull(Why(second), "the layer stays off");
        }

        [Test("lilToon: shadow colors that are tables stay out of an Atlas")]
        public void KeepsColorTables()
        {
            var m = new Material(Make("lilToon", "_ShadowColorType", "_ShadowColorTex", "_Shadow2ndColorTex", "_Shadow3rdColorTex"));
            foreach (var type in new[] { 0, 1 })
            {
                m.SetFloat("_ShadowColorType", type);
                var s = PokoShader.Of(m);
                foreach (var n in new[] { "_ShadowColorTex", "_Shadow2ndColorTex", "_Shadow3rdColorTex" })
                {
                    Assert.AreEqual(type == 0, s.Sheets(m).Any(x => x.Name == n), n + " moves, type " + type);
                    Assert.AreEqual(type == 1, s.FollowsNoUv(m, n), n + " follows no UV, type " + type);
                }
                Assert.IsNull(Why(m), "the rest can move");
            }
            Assert.AreEqual("why.uvEffect", Why(m, "_ShadowColorType"), "animated");
        }

        // ---------------------------------------------------------------- Poiyomi

        [Test("Poiyomi: a texture that an animation moves keeps a material out of an Atlas")]
        public void KeepsAnimatedPan()
        {
            var m = new Material(Make(".poiyomi/Poiyomi Toon", "_MainTexPan=", "_MainTexUV", "_MainTexStochastic", "_DetailTex", "_DetailTexPan=", "_UVSettingsTiling0=", "_UVSettingsOffset0=", "_UVSettingsPan0="));
            m.SetVector("_UVSettingsTiling0", Vector4.one);
            m.SetTexture("_MainTex", TestAvatar.Texture("main"));
            Assert.IsNull(Why(m), "nothing moves");
            Assert.IsNull(Why(m, "_DetailTexPan", "_Color"), "there is no picture to move");
            foreach (var n in new[] { "_MainTexPan", "_MainTexStochastic", "_UVSettingsTiling0", "_UVSettingsOffset0", "_UVSettingsPan0" }) Assert.AreEqual("why.uvEffect", Why(m, n), n);
            m.SetFloat("_MainTexUV", 1);
            Assert.IsNull(Why(m, "_MainTexPan"), "another UV stays as it is");
        }

        // ---------------------------------------------------------------- the plan of an Atlas, which has no door from outside

        static object New(string type) => Activator.CreateInstance(typeof(PokoSheets).GetNestedType(type, Hidden), true);
        static object Get(object o, string field) => o.GetType().GetField(field, Hidden).GetValue(o);
        static void Put(object o, string field, object value) => o.GetType().GetField(field, Hidden).SetValue(o, value);
        static object Call(object on, string method, params object[] with)
        {
            try { return typeof(PokoSheets).GetMethods(Hidden).Single(m => m.Name == method && m.GetParameters().Length == with.Length && m.GetParameters()[0].ParameterType == with[0].GetType()).Invoke(on, with); }
            catch (TargetInvocationException e) { throw e.InnerException; }
        }

        static object Item(Material m)
        {
            var i = New("Item");
            Put(i, "M", m); Put(i, "S", PokoShader.Of(m));
            foreach (var s in PokoShader.Of(m).Sheets(m).Where(s => m.HasProperty(s.Name))) ((IDictionary)Get(i, "Sheets"))[s.Name] = s;
            return i;
        }

        static PokoSheets Sheets()
        {
            var a = new TestAvatar();
            a.Settings.Options.MergeMaterials = true;
            var o = new PokoOptimizer(a.Root, a.Settings, new PokoReport(), PokoStore.InFolder("Assets/Test"));
            typeof(PokoOptimizer).GetProperty("Clips").SetValue(o, new PokoClips(a.Root, o.CurvesOf));
            o.Refresh();
            return new PokoSheets(o, null, null);
        }

        [Test("An outline color is not painted where the light replaces it")]
        public void KeepsLitOutline()
        {
            var shader = Make("Hidden/lilToonOutline", "_OutlineTex", "_OutlineColor#", "_OutlineLitApplyTex", "_OutlineLitColor#");
            bool Can(float apply, float alpha, params string[] animated)
            {
                Material a = new Material(shader), b = new Material(shader);
                a.SetColor("_OutlineColor", Color.white); b.SetColor("_OutlineColor", Color.black);
                foreach (var m in new[] { a, b }) { m.SetFloat("_OutlineLitApplyTex", apply); m.SetColor("_OutlineLitColor", new Color(1, 1, 1, alpha)); }
                object x = Item(a), y = Item(b);
                ((HashSet<string>)Get(y, "Animated")).UnionWith(animated);
                return (bool)Call(null, "CanPaint", x, y, "_OutlineColor");
            }
            Assert.IsFalse(Can(1, 1), "the light shows the texture");
            Assert.IsFalse(Can(1, 0, "_OutlineLitColor"), "the light can be switched on");
            Assert.IsTrue(Can(0, 1), "the light has a plain color");
            Assert.IsTrue(Can(1, 0), "there is no light");
        }

        [Test("Materials that read one picture with different UVs are not joined")]
        public void KeepsReroutedPictures()
        {
            var shader = Make("lilToon", "_UseEmission", "_EmissionMap", "_EmissionMap_UVMode");
            var glow = TestAvatar.Texture("glow");
            foreach (var rerouted in new[] { true, false })
                foreach (var turned in new[] { true, false })
                {
                    Material a = new Material(shader), b = new Material(shader);
                    foreach (var m in new[] { a, b }) { m.SetFloat("_UseEmission", 1); m.SetTexture("_EmissionMap", glow); }
                    object x = Item(a), y = Item(b);
                    ((IDictionary)Get(x, "Tex"))["_EmissionMap"] = glow;
                    if (rerouted) { ((IDictionary)Get(y, "Sheets")).Remove("_EmissionMap"); ((List<PokoShader.Reroute>)Get(y, "Reroutes")).Add(new PokoShader.Reroute { Mode = "_EmissionMap_UVMode" }); }
                    else ((IDictionary)Get(y, "Tex"))["_EmissionMap"] = glow;
                    var with = turned ? new[] { y, x, null } : new[] { x, y, null };
                    Assert.AreEqual(!rerouted, (bool)typeof(PokoSheets).GetMethod("Test", Hidden).Invoke(Sheets(), with), rerouted ? "one of them keeps its UV" : "both move");
                }
        }

        [Test("The sheet of an outline is not cut off when its tiling also moves an alpha mask")]
        public void KeepsOutlineSheetWhole()
        {
            foreach (var mask in new[] { true, false })
            {
                var item = Item(new Material(Make("Hidden/lilToonCutoutOutline", "_OutlineTex", "_AlphaMask")));
                object plan = New("Plan"), blend = New("Blend"), unit = New("Unit");
                Put(blend, "Members", Listed(item));
                ((IList)Get(unit, "Items")).Add(item); Put(unit, "Clusters", Activator.CreateInstance(unit.GetType().GetField("Clusters", Hidden).FieldType));
                var content = (IDictionary)Get(blend, "Content");
                var value = 0f;
                foreach (var n in mask ? new[] { "_MainTex", "_OutlineTex", "_AlphaMask" } : new[] { "_MainTex", "_OutlineTex" })
                {
                    var recipe = New("Recipe");
                    Put(recipe, "Const", Vector4.one * (value += .2f));
                    var of = (IDictionary)Activator.CreateInstance(content.GetType().GetGenericArguments()[1]);
                    of[item] = recipe; content[n] = of;
                    ((IDictionary)Get(unit, "Content"))[n] = recipe;
                }
                ((IList)Get(plan, "Blends")).Add(blend); ((IList)Get(plan, "Units")).Add(unit);
                Call(Sheets(), "Sheets", plan);
                var tiled = ((IEnumerable)Get(plan, "Sheets")).Cast<object>().ToDictionary(s => ((List<string>)Get(s, "Props")).Single(), s => (bool)Get(s, "Tiled"));
                Assert.AreEqual(!mask, tiled["_OutlineTex"], mask ? "with an alpha mask" : "alone");
                if (mask) Assert.IsTrue(tiled["_AlphaMask"], "the mask itself can be cut off");
            }
        }

        static IList Listed(object item)
        {
            var l = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(item.GetType()));
            l.Add(item);
            return l;
        }
    }
}
