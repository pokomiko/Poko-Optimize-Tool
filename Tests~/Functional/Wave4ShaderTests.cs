using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using PokoOptimizedTool.OfflineTests;
using UnityEngine;
using UnityEngine.Rendering;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>What decides how small a texture may become: where it lies, and from which alpha on it is seen.</summary>
    [TestGroup("Wave 4 shaders")]
    public sealed class Wave4ShaderTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const string Lil = "lilToon", Cutout = "Hidden/lilToonCutout", Outline = "Hidden/lilToonCutoutOutline", Poi = ".poiyomi/Poiyomi Toon", Locked = "Hidden/Locked/.poiyomi/Poiyomi Toon/x";

        /// <summary>A switch or a name that ends with GlobalMask is a number. Otherwise one that ends with Tex, Map or Mask is a texture, one with a sign behind it a vector (=) or a color (#), and everything else a number.</summary>
        static Material Make(string name, params string[] settings)
        {
            var s = new Shader { name = name }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one);
            foreach (var n in settings)
                if (n.EndsWith("=")) s.With(n.TrimEnd('='), ShaderPropertyType.Vector);
                else if (n.EndsWith("#")) s.With(n.TrimEnd('#'), ShaderPropertyType.Color, 0, Vector4.one);
                else s.With(n, !n.StartsWith("_Use") && !n.EndsWith("GlobalMask") && new[] { "Tex", "Map", "Mask", "NoiseTexture" }.Any(n.EndsWith) ? ShaderPropertyType.Texture : ShaderPropertyType.Float);
            return new Material(s);
        }

        static Material With(Material m, params (string name, float value)[] settings) { m = new Material(m); foreach (var (n, v) in settings) m.SetFloat(n, v); return m; }
        static Material With(Material m, string name, Vector4 value) { m = new Material(m); m.SetVector(name, value); return m; }
        static HashSet<string> Set(params string[] names) => new HashSet<string>(names);
        static bool Moves(Material m, params string[] animated) => PokoShader.Of(m).MovesUv(m, Set(animated));
        static string Why(Material m, params string[] animated) => PokoShader.Of(m).WhyNotPack(m, Set(animated));
        static float Cut(Material m, string sheet, params string[] animated) => PokoShader.Of(m).Cutoff(m, sheet, Set(animated));
        static bool Elsewhere(Material m, string sheet, params string[] animated) => PokoShader.Of(m).IsElsewhere(m, PokoShader.Of(m).Sheets(m).Single(s => s.Name == sheet), Set(animated));

        // ---------------------------------------------------------------- where a texture lies

        [Test("lilToon: effects that only hide parts of the surface do not move its textures")]
        public void KnowsWhatMovesInLilToon()
        {
            var m = Make(Lil, "_UseParallax", "_ShiftBackfaceUV", "_IDMaskCompile", "_IDMask1", "_UDIMDiscardCompile", "_UDIMDiscardRow0_0", "_DissolveParams=", "_ShadowColorType", "_UseEmission", "_EmissionMap", "_EmissionMap_UVMode", "_EmissionParallaxDepth");
            Assert.IsFalse(Moves(m), "nothing is on");
            foreach (var (name, hiding) in new[]
            {
                ("ID mask", With(m, ("_IDMaskCompile", 1), ("_IDMask1", 1))), ("UDIM discard", With(m, ("_UDIMDiscardCompile", 1), ("_UDIMDiscardRow0_0", 1))), ("dissolve", With(m, "_DissolveParams", new Vector4(2, 0, .5f, .1f)))
            })
            {
                Assert.AreEqual("why.uvEffect", Why(hiding), name + " stays away from an Atlas");
                Assert.IsFalse(Moves(hiding), name);
                Assert.IsTrue(Moves(With(hiding, ("_UseParallax", 1))), name + " together with parallax");
            }
            foreach (var n in new[] { "_UseParallax", "_ShiftBackfaceUV" })
            {
                Assert.IsTrue(Moves(With(m, (n, 1))), n);
                Assert.IsTrue(Moves(m, n), n + " in a menu");
                Assert.AreEqual("why.uvEffect", Why(m, n), n + " in a menu and an Atlas");
            }
            Assert.IsTrue(Moves(m, "_ShadowColorType"), "shadow colors that become tables");
            Assert.IsTrue(Moves(With(m, ("_UseEmission", 1), ("_EmissionParallaxDepth", .1f))), "a glow with a depth");
        }

        [Test("lilToon: a moved UV is also seen on the variants that can not move to an Atlas")]
        public void KnowsWhatMovesInVariants()
        {
            foreach (var name in new[] { "Hidden/lilToonRefraction", "Hidden/lilToonFur" })
            {
                var m = Make(name, "_UseParallax", "_ShiftBackfaceUV");
                Assert.IsFalse(Moves(m), name);
                foreach (var n in new[] { "_UseParallax", "_ShiftBackfaceUV" }) Assert.IsTrue(Moves(With(m, (n, 1))), name + n);
                Assert.AreEqual("why.shaderSpecial", Why(With(m, ("_UseParallax", 1))), name + " reason");
            }
        }

        static Material Poiyomi(string name)
        {
            var choices = new[] { "_MainTexUV", "_UDIMDiscardUV", "_UVTileDissolveUV", "_GlitterUV", "_TextFPSUV", "_TruchetUV", "_DissolveNoiseTextureUV", "_RestUV" };
            var m = Make(name, choices.Concat(new[] { "_PoiParallax", "_UVSettingsTiling0=", "_UVSettingsOffset0=", "_UVSettingsPan0=", "_EnableDissolve", "_EnableUDIMDiscardOptions", "_DissolveMaskGlobalMask", "_DissolveNoiseTexture", "_GlitterEnable" }).ToArray());
            foreach (var c in choices) m.shader.Of(c).Attributes = new[] { "ThryWideEnum(UV0, 0, UV1, 1)" };
            m.SetFloat("_RestUV", 1);
            m.SetVector("_UVSettingsTiling0", Vector4.one);
            return m;
        }

        [Test("Poiyomi: locked or not, only effects that move the UV of the surface count as such")]
        public void KnowsWhatMovesInPoiyomi()
        {
            foreach (var name in new[] { Poi, Locked, ".poiyomi/Poiyomi Toon World" })
            {
                PokoShader.ForgetAll();
                var m = Poiyomi(name);
                string why = name == Poi ? "why.uvEffect" : name == Locked ? "why.locked" : "why.shaderSpecial";
                Assert.IsFalse(Moves(m), name + " as it comes");
                foreach (var n in new[] { "_EnableUDIMDiscardOptions", "_EnableDissolve", "_GlitterEnable" })
                {
                    Assert.IsFalse(Moves(With(m, (n, 1))), name + n);
                    Assert.AreEqual(why, Why(With(m, (n, 1))), name + n + " stays away from an Atlas");
                }
                Assert.IsTrue(Moves(With(m, ("_PoiParallax", 1))), name + " parallax");
                Assert.IsTrue(Moves(With(m, "_UVSettingsTiling0", new Vector4(2, 2, 0, 0))), name + " tiling of the whole UV");
                Assert.IsTrue(Moves(With(m, ("_RestUV", 0))), name + " another choice");
                Assert.IsFalse(Moves(With(m, ("_DissolveMaskGlobalMask", 1))), name + " mask without a dissolve");
                Assert.IsTrue(Moves(With(m, ("_EnableDissolve", 1), ("_DissolveMaskGlobalMask", 1))), name + " mask with a dissolve");
                Assert.IsTrue(Elsewhere(With(m, ("_EnableDissolve", 1)), "_DissolveNoiseTexture"), name + " noise");
                Assert.IsTrue(Elsewhere(m, "_DissolveNoiseTexture", "_EnableDissolve"), name + " noise in a menu");
                Assert.IsFalse(Elsewhere(m, "_DissolveNoiseTexture"), name + " noise of nothing");
                Assert.IsFalse(Elsewhere(With(m, ("_EnableDissolve", 1)), "_MainTex"), name + " main texture");
            }
        }

        [Test("Poiyomi: an effect that locking gave another name is found by its tag")]
        public void KnowsRenamedEffects()
        {
            foreach (var name in new[] { Poi, Locked })
            {
                var m = Make(name);
                Assert.IsFalse(Moves(m), name);
                m.SetOverrideTag("_PoiParallaxAnimated", "2");
                Assert.AreEqual(name == Locked, Moves(m), name + " with the tag");
            }
        }

        [Test("lilToon: a main texture that runs takes the maps along that follow it")]
        public void KnowsWhatRunsAlong()
        {
            var m = Make(Outline, "_MainTex_ScrollRotate=", "_OutlineTex_ScrollRotate=", "_BumpMap", "_AlphaMask", "_EmissionMap", "_EmissionMap_ScrollRotate=", "_OutlineTex");
            var along = new Dictionary<string, bool> { { "_MainTex", true }, { "_BumpMap", true }, { "_ShadowStrengthMask", true }, { "_EmissionMap", false }, { "_OutlineTex", false } };
            foreach (var n in along.Keys)
            {
                Assert.IsFalse(Elsewhere(m, n), n + " stands still");
                Assert.AreEqual(along[n], Elsewhere(With(m, "_MainTex_ScrollRotate", new Vector4(0, .1f, 0, 0)), n), n);
                Assert.AreEqual(along[n], Elsewhere(m, n, "_MainTex_ScrollRotate"), n + " in a menu");
            }
            var outline = With(m, "_OutlineTex_ScrollRotate", new Vector4(0, .1f, 0, 0));
            Assert.IsTrue(Elsewhere(outline, "_AlphaMask"), "the mask on the outline");
            Assert.IsFalse(Elsewhere(outline, "_BumpMap"), "the outline moves nothing else");
        }

        [Test("lilToon: maps do not move to an Atlas when an empty main texture makes them run")]
        public void KeepsMapsOfAnEmptyMainTexture()
        {
            string Check(Material m, params string[] animated)
            {
                var type = typeof(PokoSheets).GetNestedType("Item", Hidden);
                var item = Activator.CreateInstance(type, true);
                type.GetField("M", Hidden).SetValue(item, m); type.GetField("S", Hidden).SetValue(item, PokoShader.Of(m));
                ((HashSet<string>)type.GetField("Animated", Hidden).GetValue(item)).UnionWith(animated);
                return (string)typeof(PokoSheets).GetMethod("Check", Hidden).Invoke(Optimizer(new TestAvatar(), o => new PokoSheets(o, null, null)), new[] { item, null });
            }
            var empty = Make(Lil, "_MainTex_ScrollRotate=", "_BumpMap");
            Assert.IsNull(Check(empty), "stands still");
            Assert.AreEqual("why.uvEffect", Check(With(empty, "_MainTex_ScrollRotate", new Vector4(.1f, 0, 0, 0))), "runs");
            foreach (var n in new[] { "_MainTex_ScrollRotate", "_MainTex_ST" }) Assert.AreEqual("why.uvEffect", Check(empty, n), n + " in a menu");
        }

        [Test("lilToon: the second and the third color texture have a place as long as nothing moves them")]
        public void KnowsPlaceOfLayers()
        {
            foreach (var n in new[] { "_Main2ndTex", "_Main3rdTex" })
            {
                var flags = new[] { "_UVMode", "IsDecal", "IsLeftOnly", "IsRightOnly", "ShouldCopy", "ShouldFlipMirror", "ShouldFlipCopy", "IsMSDF", "Angle", "AlphaMode" }.Select(x => n + x).ToArray();
                var m = Make(Lil, flags.Concat(new[] { n, n + "_ScrollRotate=", n + "DecalAnimation=", n + "DecalSubParam=" }).ToArray());
                m.SetVector(n + "DecalAnimation", new Vector4(1, 1, 1, 30)); m.SetVector(n + "DecalSubParam", new Vector4(1, 1, 0, 1));
                m.SetTextureScale(n, new Vector2(2, 3)); m.SetTextureOffset(n, new Vector2(.1f, .2f));
                m.SetTextureScale("_MainTex", new Vector2(4, 4));
                Vector4? At(Material x, params string[] animated) => PokoShader.Of(x).PlaceOf(x, n, Set(animated));
                Assert.AreEqual(new Vector4(2, 3, .1f, .2f), At(m, "_Color", "_UseMain2ndTex", "_Color2nd"), n + " lies on the mesh UV");
                foreach (var f in flags) Assert.IsFalse(At(With(m, (f, 1))).HasValue, f);
                foreach (var (f, v) in new[] { ("_ScrollRotate", new Vector4(0, 0, 0, 1)), ("DecalAnimation", new Vector4(4, 4, 16, 30)), ("DecalAnimation", new Vector4(1, 1, 2, 30)), ("DecalSubParam", new Vector4(.5f, 1, 0, 1)), ("DecalSubParam", new Vector4(1, 1, .1f, 1)) })
                    Assert.IsFalse(At(With(m, n + f, v)).HasValue, n + f + v);
                foreach (var f in new[] { "_ST", "Angle", "_ScrollRotate" }) Assert.IsFalse(At(m, n + f).HasValue, n + f + " in a menu");
                Assert.IsFalse(PokoShader.Of(m).PlaceOf(m, "_AudioLinkMask", Set()).HasValue, "others stay unknown");

                var color = n == "_Main2ndTex" ? "_Color2nd" : "_Color3rd";
                var bright = Make(Lil, n, color + "#");
                Assert.AreClose(1, PokoShader.Of(bright).Strength(bright, n), 1e-4, n + " in white");
                bright = With(bright, color, new Vector4(8, 8, 8, 1));
                Assert.AreClose(Math.Pow(8, 1 / 2.2), PokoShader.Of(bright).Strength(bright, n), 1e-3, n + " that glows");
            }
        }

        // ---------------------------------------------------------------- from which alpha on it is seen

        static T Optimizer<T>(TestAvatar a, Func<PokoOptimizer, T> ask)
        {
            var o = new PokoOptimizer(a.Root, a.Settings, new PokoReport(), PokoStore.InFolder("Assets/Test"));
            typeof(PokoOptimizer).GetProperty("Clips").SetValue(o, new PokoClips(a.Root, o.CurvesOf));
            o.Refresh();
            return ask(o);
        }

        sealed class PropertyAction : MonoBehaviour { public string propertyName; }

        [Test("A color menu only counts for the cut-out edge when a clip changes the alpha")]
        public void KnowsAlphaOfColorClips()
        {
            foreach (var (alpha, own, moves) in new[] { (1f, 1f, false), (.5f, .5f, false), (.5f, 1f, true), (1f, .5f, true) })
            {
                var m = With(Make(Cutout, "_Cutoff"), ("_Cutoff", .4f));
                m.SetColor("_Color", new Color(1, 1, 1, own));
                var a = new TestAvatar();
                a.Skinned("Hair", m);
                (string, Type, string, float) C(string channel, float v) => ("Hair", typeof(SkinnedMeshRenderer), "material._Color." + channel, v);
                a.AddLayer("Color", new UnityEditor.Animations.AnimatorState { name = "On", motion = TestAvatar.Clip("red", C("r", 1), C("g", 0), C("b", 0), C("a", alpha)) });
                var animated = Optimizer(a, o => PokoMeshes.AnimatedSettings(o, a.Only));
                Assert.IsTrue(animated.Contains("_Color"), "the color itself");
                Assert.AreEqual(moves, PokoShader.AlphaMoves(m, "_Color", animated), $"alpha {own} to {alpha}");
                Assert.AreClose(moves ? -1 : .4f / own, PokoShader.Of(m).Cutoff(m, "_MainTex", animated), 1e-4, $"limit with alpha {own} to {alpha}");
            }
            // another tool will make the clip, so nobody knows its values
            var later = new TestAvatar();
            later.Skinned("Hair", With(Make(Cutout, "_Cutoff"), ("_Cutoff", .4f)));
            later.Root.AddComponent<PropertyAction>().propertyName = "_Color.r";
            Assert.IsTrue(PokoShader.AlphaMoves(later.Only.sharedMaterial, "_Color", Optimizer(later, o => PokoMeshes.AnimatedSettings(o, later.Only))), "a clip to come");

            var color = Make(Cutout, "_Color2nd#");
            Assert.IsTrue(PokoShader.AlphaMoves(color, "_Color", Set("_Color.a=NaN")), "a value that can not be read");
            Assert.IsTrue(PokoShader.AlphaMoves(color, "_Color", Set("_Color_Hair.a=0.5")), "a setting that was renamed by locking");
            Assert.IsFalse(PokoShader.AlphaMoves(color, "_Color", Set("_Color2nd.a=0.5", "_Color", "_Color.a=1")), "another color");
        }

        [Test("lilToon: the cut-out edge is unknown when a menu moves it")]
        public void KnowsMovedEdgeInLilToon()
        {
            var m = With(Make(Outline, "_Cutoff", "_AlphaMask", "_AlphaMaskMode", "_AlphaMaskValue", "_AlphaMaskScale", "_OutlineTex", "_OutlineColor#", "_UseMain2ndTex", "_Main2ndTexAlphaMode", "_Color2nd#"), ("_Cutoff", .5f), ("_AlphaMaskScale", 1));
            var sheets = new[] { "_MainTex", "_OutlineTex", "_AlphaMask" };
            foreach (var n in new[] { "_AlphaMaskValue", "_AlphaMaskScale", "_Color", "_OutlineColor", "_Color2nd" }) foreach (var s in sheets.Take(2)) Assert.AreClose(.5, Cut(m, s, n), 1e-5, s + " without a mask, animated " + n);
            foreach (var mode in new[] { 1, 2 })
            {
                var masked = With(m, ("_AlphaMaskMode", mode));
                foreach (var s in sheets)
                {
                    Assert.AreClose(.5, Cut(masked, s, "_Color", "_Color.a=1", "_OutlineColor.a=1"), 1e-5, s + " at rest");
                    foreach (var n in new[] { "_Cutoff", "_AlphaMaskMode", "_AlphaMaskValue", "_AlphaMaskScale" }) Assert.AreEqual(-1f, Cut(masked, s, n), s + " with " + n);
                }
                Assert.AreEqual(mode == 1 ? .5f : -1, Cut(masked, "_AlphaMask", "_Color.a=0.5"), "a mask of mode " + mode + " and the color");
                Assert.AreEqual(mode == 1 ? .5f : -1, Cut(masked, "_AlphaMask", "_OutlineColor.a=0.5"), "a mask of mode " + mode + " and the color of the outline");
            }
            Assert.AreEqual(-1f, Cut(m, "_MainTex", "_AlphaMaskMode"), "a mask that can be switched on");
            Assert.AreEqual(-1f, Cut(m, "_MainTex", "_Color.a=0.5"), "color");
            Assert.AreClose(.5, Cut(m, "_MainTex", "_OutlineColor.a=0.5"), 1e-5, "the outline has a color of its own");
            Assert.AreEqual(-1f, Cut(m, "_OutlineTex", "_OutlineColor.a=0.5"), "color of the outline");
            var layer = With(m, ("_UseMain2ndTex", 1), ("_Main2ndTexAlphaMode", 1));
            Assert.AreClose(.5, Cut(layer, "_MainTex", "_Color2nd.a=1"), 1e-5, "a layer at rest");
            foreach (var n in new[] { "_Color2nd.a=0.5", "_UseMain2ndTex", "_Main2ndTexAlphaMode" }) Assert.AreEqual(-1f, Cut(layer, "_MainTex", n), "a layer with " + n);
            Assert.AreClose(.5, Cut(m, "_MainTex", "_UseMain2ndTex"), 1e-5, "a layer that leaves the alpha alone");
        }

        [Test("lilToon: with a dither or on strands of fur there is no cut-out edge")]
        public void KnowsDitherInLilToon()
        {
            var m = With(Make(Cutout, "_Cutoff", "_UseDither", "_AlphaToMask"), ("_Cutoff", .5f), ("_AlphaToMask", 1));
            Assert.AreClose(.5, Cut(m, "_MainTex"), 1e-5, "without");
            Assert.AreEqual(-1f, Cut(With(m, ("_UseDither", 1)), "_MainTex"), "with");
            Assert.AreEqual(-1f, Cut(m, "_MainTex", "_UseDither"), "in a menu");
            var fur = With(Make("Hidden/lilToonFurCutout", "_Cutoff"), ("_Cutoff", .5f));
            Assert.AreEqual(-1f, Cut(fur, "_MainTex"), "fur");
            Assert.AreClose(.5, PokoShader.Of(fur).Cutoff(fur, "_MainTex", null), 1e-5, "the surface below the fur");
        }

        [Test("Poiyomi: the cut-out edge is unknown with a dither, samples, an added alpha or a menu that moves it")]
        public void KnowsEdgeInPoiyomi()
        {
            var m = With(Make(Poi, "_Mode", "_Cutoff", "_AlphaDithering", "_AlphaToCoverage", "_AlphaSharpenedA2C", "_AlphaMod", "_MainAlphaMaskMode", "_AlphaMaskValue"), ("_Mode", 1), ("_Cutoff", .5f));
            Assert.AreClose(.5, Cut(m, "_MainTex", "_Color", "_Color.a=1", "_AlphaMaskValue", "_AlphaSharpenedA2C"), 1e-5, "at rest");
            foreach (var n in new[] { "_AlphaDithering", "_AlphaToCoverage", "_AlphaMod" })
            {
                if (n != "_AlphaMod") Assert.AreEqual(-1f, Cut(With(m, (n, 1)), "_MainTex"), n);
                Assert.AreEqual(-1f, Cut(m, "_MainTex", n), n + " in a menu");
            }
            Assert.AreClose(.6, Cut(With(m, ("_AlphaMod", -.1f)), "_MainTex"), 1e-5, "a fixed shift of the alpha moves the edge as well");
            var sharp = With(m, ("_AlphaToCoverage", 1), ("_AlphaSharpenedA2C", 1));
            Assert.AreClose(.5, Cut(sharp, "_MainTex"), 1e-5, "samples with a sharp border");
            Assert.AreEqual(-1f, Cut(sharp, "_MainTex", "_AlphaSharpenedA2C"), "a sharp border that can go");
            foreach (var n in new[] { "_Cutoff", "_MainAlphaMaskMode", "_Color.a=0.5" }) Assert.AreEqual(-1f, Cut(m, "_MainTex", n), n);
            Assert.AreEqual(-1f, Cut(With(m, ("_MainAlphaMaskMode", 2)), "_MainTex", "_AlphaMaskValue"), "value of the mask");
            m.SetOverrideTag("_CutoffAnimated", "1");
            Assert.AreEqual(-1f, Cut(m, "_MainTex"), "a tag");
            Assert.AreClose(.5, PokoShader.Of(m).Cutoff(m, "_MainTex", null), 1e-5, "the edge as it is now");
        }

        [Test("Other shaders: the cut-out edge is unknown when a menu moves it")]
        public void KnowsMovedEdgeInOthers()
        {
            var standard = With(Make("Standard", "_Cutoff"), ("_Cutoff", .5f));
            standard.EnableKeyword("_ALPHATEST_ON");
            var uts = With(Make("UnityChanToonShader/Toon_DoubleShadeWithFeather_Clipping", "_ClippingMask", "_Clipping_Level", "_Inverse_Clipping"), ("_Clipping_Level", .1f));
            foreach (var (m, sheet, limit, settings) in new[]
            {
                (standard, "_MainTex", .5, new[] { "_Cutoff", "_Color.a=0.5" }), (uts, "_ClippingMask", .4, new[] { "_Clipping_Level", "_Inverse_Clipping", "_IsBaseMapAlphaAsClippingMask" }),
                (With(Make("Unlit/Transparent Cutout", "_Cutoff"), ("_Cutoff", .5f)), "_MainTex", .5, new[] { "_Cutoff" })
            })
            {
                Assert.AreClose(limit, Cut(m, sheet, "_Color", "_Color.a=1"), 1e-5, m.shader.name);
                foreach (var n in settings) Assert.AreEqual(-1f, Cut(m, sheet, n), m.shader.name + " " + n);
            }
        }

        [Test("What is known about a shader arrives where the textures are judged")]
        public void UsesWhatItKnows()
        {
            // without a graphics card nothing can be measured, so only the first part of the work is done
            (bool unplaced, int uses, bool soft, int limits) Judge(Material m, string texture, params string[] animated)
            {
                foreach (var n in m.GetTexturePropertyNames()) m.SetTexture(n, TestAvatar.Texture(n));
                var detail = (PokoDetail)RuntimeHelpers.GetUninitializedObject(typeof(PokoDetail));
                foreach (var n in new[] { "_entries", "_contrasts" }) { var f = typeof(PokoDetail).GetField(n, Hidden); f.SetValue(detail, Activator.CreateInstance(f.FieldType)); }
                typeof(PokoDetail).GetMethod("Read", Hidden).Invoke(detail, new[] { m, Set(animated), RuntimeHelpers.GetUninitializedObject(typeof(PokoSurface.Slot)), false });
                var e = ((IDictionary)typeof(PokoDetail).GetField("_entries", Hidden).GetValue(detail))[m.GetTexture(texture)];
                object Get(string n) => e.GetType().GetField(n, Hidden).GetValue(e);
                return ((bool)Get("Unplaced"), ((ICollection)Get("Uses")).Count, (bool)Get("SoftAlpha"), (int)Get("Limits").GetType().GetProperty("Count").GetValue(Get("Limits")));
            }
            var m = With(Make(Cutout, "_Cutoff", "_IDMaskCompile", "_IDMask1", "_UseParallax", "_MainTex_ScrollRotate=", "_BumpMap", "_UseMain2ndTex", "_Main2ndTex", "_Main2ndTexIsDecal"), ("_Cutoff", .5f), ("_UseMain2ndTex", 1));
            Assert.AreEqual((false, 1, false, 1), Judge(With(m, ("_IDMaskCompile", 1), ("_IDMask1", 1)), "_MainTex"), "with an ID mask");
            Assert.AreEqual((true, 0, false, 1), Judge(With(m, ("_UseParallax", 1)), "_MainTex"), "with parallax");
            Assert.AreEqual((false, 1, true, 1), Judge(m, "_MainTex", "_Color.a=0.5"), "with an alpha in a menu, where the edge of now counts as well");
            Assert.AreEqual((true, 0), (Judge(With(m, "_MainTex_ScrollRotate", new Vector4(0, .1f, 0, 0)), "_BumpMap").unplaced, Judge(With(m, "_MainTex_ScrollRotate", new Vector4(0, .1f, 0, 0)), "_BumpMap").uses), "a normal map that runs along");
            Assert.AreEqual((false, 1, true, 0), Judge(m, "_Main2ndTex"), "the second color texture");
            Assert.AreEqual((true, 0, true, 0), Judge(With(m, ("_Main2ndTexIsDecal", 1)), "_Main2ndTex"), "a decal");
            Assert.AreEqual((true, 0, true, 0), Judge(With(m, ("_UseParallax", 1)), "_Main2ndTex"), "the second color texture with parallax");
        }

        // ---------------------------------------------------------------- the rest

        [Test("lilToon: the mask for AudioLink stays when a menu switches its glow on")]
        public void KeepsAudioLinkOfAMenu()
        {
            foreach (var (target, toggle) in new[] { ("_AudioLink2Emission", "_UseEmission"), ("_AudioLink2Emission2nd", "_UseEmission2nd"), ("_AudioLink2Main2nd", "_UseMain2ndTex"), ("_AudioLink2Main3rd", "_UseMain3rdTex") })
            {
                var m = With(Make(Lil, "_UseAudioLink", target, toggle, "_AudioLinkMask", "_AudioLinkUVMode"), ("_UseAudioLink", 1), (target, 1), ("_AudioLinkUVMode", 3));
                bool Gone(params string[] animated) => PokoShader.Of(m).HasNoEffect(m, "_AudioLinkMask", Set(animated));
                Assert.IsTrue(Gone(), target + " is off for good");
                Assert.IsFalse(Gone(toggle), target + " can be switched on");
                var other = With(m, ("_AudioLinkUVMode", 4));
                Assert.IsTrue(PokoMaterials.Same(m, other, Set()), target + " off for good looks the same");
                Assert.IsFalse(PokoMaterials.Same(m, other, Set(toggle)), target + " looks different when it is switched on");
            }
        }

        [Test("Poiyomi: the tags of a material are read once in a run")]
        public void ReadsTagsOnce()
        {
            PokoShader.ForgetAll();
            Material a = Make(Poi), b = new Material(a);
            a.SetOverrideTag("_ColorAnimated", "1");
            Assert.IsFalse(PokoShader.Of(a).SameTags(a, b), "different");
            b.SetOverrideTag("_ColorAnimated", "1");
            Assert.IsFalse(PokoShader.Of(a).SameTags(a, b), "not read again");
            PokoShader.ForgetAll();
            Assert.IsTrue(PokoShader.Of(a).SameTags(a, b), "the next run");
        }
    }
}
