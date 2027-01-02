// What the tool knows about every shader, written down as tables: which setting counts, where a texture lies, and from which alpha on it is drawn.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PokoOptimizedTool.FunctionalTests
{
    [TestGroup("Shader tables")]
    public sealed class ShaderTableTests
    {
        const string Uts = "UnityChanToonShader/Toon_DoubleShadeWithFeather", Toon = "VRChat/Mobile/Toon Standard", Non = "NonToon", Poi = ".poiyomi/Poiyomi Toon";

        static readonly HashSet<string> Nothing = new HashSet<string>();
        static HashSet<string> Set(params string[] names) => new HashSet<string>(names);
        static PokoShader Of(Material m) => PokoShader.Of(m);

        /// <summary>"name" is a texture, "name*" one that is filled, "name:1" a number, "name#1,1,1,1" a color, "name=0,1,1,1" a vector and "+NAME" a keyword that is on. _MainTex and _Color are always there.</summary>
        static Material Make(string shader, string settings)
        {
            var s = new Shader { name = shader }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one); var m = new Material(s);
            foreach (var n in settings.Split(' ').Where(x => x.Length > 0))
            {
                if (n[0] == '+') { m.EnableKeyword(n.Substring(1)); continue; }
                var at = n.IndexOfAny(new[] { ':', '#', '=' }); var name = at < 0 ? n.TrimEnd('*') : n.Substring(0, at);
                var v = at < 0 ? null : n.Substring(at + 1).Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                if (s.Of(name) == null) s.With(name, at < 0 ? ShaderPropertyType.Texture : n[at] == ':' ? ShaderPropertyType.Float : n[at] == '#' ? ShaderPropertyType.Color : ShaderPropertyType.Vector);
                if (at < 0) { if (n.EndsWith("*")) m.SetTexture(name, TestAvatar.Texture(name)); } else if (v.Length == 1) m.SetFloat(name, v[0]); else m.SetVector(name, new Vector4(v[0], v[1], v[2], v[3]));
            }
            return m;
        }

        /// <summary>Asks for a list of settings which of them have an effect.</summary>
        static void Counts(Material m, string with, string without, params string[] animated)
        {
            var of = Of(m); var set = Set(animated); var all = m.shader.name + " " + string.Join(" ", m.m_ValidKeywords) + " " + string.Join(" ", animated);
            foreach (var p in with.Split(' ').Where(x => x.Length > 0)) Assert.IsFalse(of.HasNoEffect(m, p, set), $"{p} can be seen: {all}");
            foreach (var p in without.Split(' ').Where(x => x.Length > 0)) Assert.IsTrue(of.HasNoEffect(m, p, set), $"{p} can not be seen: {all}");
        }
        static string Sheet(Material m, string name) => Of(m).Sheets(m).Where(s => s.Name == name).Select(s => s.Read + " " + s.Uv + (s.Mode != null ? " " + s.Mode : "")).FirstOrDefault() ?? "none";

        // ---------------------------------------------------------------- Standard

        [Test("Standard: a keyword says which texture is read, in all versions of the shader")]
        public void KnowsStandard()
        {
            const string maps = "_MetallicGlossMap* _SpecGlossMap* _BumpMap* _BumpScale:1 _EmissionMap* _EmissionColor#1,1,1,1 _DetailMask* _DetailAlbedoMap* _DetailNormalMap* _ParallaxMap* _Parallax:.02 _Cutoff:.5 _Metallic:0 _Glossiness:.5 _GlossMapScale:1 _UVSec:0 _SpecColor#.2,.2,.2,1 _OcclusionMap* _Mode:0";
            const string always = "_MainTex _Color _OcclusionMap";
            Counts(Make("Standard", maps), always + " _Metallic _Glossiness", "_MetallicGlossMap _BumpMap _BumpScale _DetailNormalMap _DetailMask _DetailAlbedoMap _UVSec _ParallaxMap _Parallax _EmissionMap _EmissionColor _Cutoff _GlossMapScale _Mode _SmoothnessTextureChannel _SpecularHighlights _GlossyReflections");
            Counts(Make("Standard", maps + " +_METALLICGLOSSMAP +_NORMALMAP +_EMISSION +_ALPHATEST_ON +_PARALLAXMAP +_DETAIL_MULX2"), always + " _MetallicGlossMap _GlossMapScale _BumpMap _BumpScale _EmissionMap _EmissionColor _Cutoff _ParallaxMap _DetailAlbedoMap _DetailNormalMap _DetailMask _UVSec", "_Metallic _Glossiness");
            Counts(Make("Standard (Specular setup)", maps + " +_SPECGLOSSMAP"), always + " _SpecGlossMap _GlossMapScale", "_SpecColor _Glossiness"); Counts(Make("Standard (Specular setup)", maps), "_SpecColor _Glossiness", "_SpecGlossMap _GlossMapScale");
            Counts(Make("Autodesk Interactive", maps + " +_SPECGLOSSMAP"), "_SpecGlossMap", "_GlossMapScale _Glossiness"); Counts(Make("Standard", maps + " +" + PokoStandard.SmoothColor), "_GlossMapScale", "_Glossiness");
            // the light version for phones has no keywords for its maps
            Counts(Make("VRChat/Mobile/Standard Lite", maps), "_MetallicGlossMap _Metallic _Glossiness _BumpMap", "_DetailMask _DetailAlbedoMap _EmissionMap"); Counts(Make("VRChat/Mobile/Standard Lite", maps + " +_DETAIL"), "_DetailMask _DetailAlbedoMap", "");
            Assert.AreEqual("ra Main", Sheet(Make("Standard", ""), "_MetallicGlossMap"), "smoothness is in the alpha"); Assert.AreEqual("r Main", Sheet(Make("Autodesk Interactive", ""), "_MetallicGlossMap"), "only red");
            Assert.AreEqual("Standard", Of(Make("Standard", "")).Family, "family");
        }

        [Test("Standard: what is cut out, what is see-through, and the second UV of the details")]
        public void KnowsAlphaOfStandard()
        {
            float Cut(string with, params string[] animated) { var m = Make("Standard", "_Cutoff:.4 " + with); return Of(m).Cutoff(m, "_MainTex", Set(animated)); }
            Assert.AreClose(.4, Cut("+_ALPHATEST_ON"), .001, "cut"); Assert.AreClose(.8, Cut("+_ALPHATEST_ON _Color#1,1,1,.5"), .001, "a color that is half see-through"); Assert.AreEqual(-1f, Cut(""), "no keyword"); Assert.AreEqual(-1f, Cut("+_ALPHATEST_ON", "_Cutoff"), "a menu moves it"); Assert.AreEqual(-1f, Cut("+_ALPHATEST_ON", "_Color.a=0.5"), "a menu fades it");
            Assert.AreEqual(-1f, Cut("+_ALPHATEST_ON +" + PokoStandard.SmoothColor), "the alpha is the smoothness");
            foreach (var (shader, keyword, used) in new[] { ("Standard", "", false), ("Standard", "+_ALPHATEST_ON", true), ("Standard", "+_ALPHABLEND_ON", true), ("Standard", "+_ALPHAPREMULTIPLY_ON", true), ("Standard", "+" + PokoStandard.SmoothColor, true), ("VRChat/Mobile/Standard Lite", "", false) }) { var m = Make(shader, keyword); Assert.AreEqual(used, Of(m).UsesAlpha(m, "_MainTex"), shader + keyword); }
            var details = Make("Standard", "+_DETAIL_MULX2 _UVSec:0 _DetailAlbedoMap*"); Assert.AreEqual("_UVSec 1", string.Join(",", Of(details).Reroutes(details, Nothing).Select(r => r.Mode + " " + r.Last)), "the details can take the second UV"); Assert.IsFalse(Of(details).UsesChannel(details, 1, Nothing), "it is free");
            details = Make("Standard", "+_DETAIL_MULX2 _UVSec:1 _DetailAlbedoMap*"); Assert.IsFalse(Of(details).Reroutes(details, Nothing).Any(), "they have it already"); Assert.IsTrue(Of(details).UsesChannel(details, 1, Nothing), "it is taken"); Assert.IsTrue(Of(details).FollowsNoUv(details, "_DetailNormalMap") && !Of(details).FollowsNoUv(details, "_BumpMap"), "details repeat");
            var deep = Make("Standard", "_ParallaxMap* +_PARALLAXMAP"); Assert.AreEqual("why.uvEffect", Of(deep).WhyNotPack(deep, Nothing), "parallax"); deep = Make("Standard", "_ParallaxMap*"); Assert.IsNull(Of(deep).WhyNotPack(deep, Nothing), "parallax that is off");
            Assert.IsFalse(Of(Make("Standard", "+" + PokoStandard.SmoothColor)).Factors.Any(f => f.Value == "_Color"), "the color is not painted in when its alpha is the smoothness"); Assert.IsTrue(Of(Make("Standard", "")).Factors.Any(f => f.Value == "_Color"), "otherwise it is");
        }

        // ---------------------------------------------------------------- VRChat Mobile and Unlit

        [Test("VRChat Mobile and Unlit: Toon Standard has a keyword for every effect, the others have nothing to switch off")]
        public void KnowsMobile()
        {
            const string all = "_MetallicMap* _MetallicStrength:1 _GlossMap* _GlossStrength:1 _Reflectance:.5 _SpecularSharpness:0 _Matcap* _MatcapMask* _MatcapStrength:1 _RimColor#1,1,1,1 _OcclusionMap* _DetailMask* _DetailAlbedoMap* _DetailNormalMap* _DetailUV:0 _BumpMap* _BumpScale:1 _HueShiftMask* _ColorMask* _EmissionMap* _EmissionColor#1,1,1,1 _EmissionStrength:1 _EmissionUV:0 _ALMap* _Ramp*";
            const string off = "_MetallicMap _GlossMap _Reflectance _SpecularSharpness _Matcap _MatcapMask _RimColor _OcclusionMap _DetailMask _DetailAlbedoMap _DetailNormalMap _BumpMap _HueShiftMask _ColorMask _ALMap";
            Counts(Make(Toon, all), "_MainTex _Color _EmissionMap _EmissionColor _EmissionStrength _Ramp", off); Counts(Make(Toon, all + " +USE_SPECULAR +USE_MATCAP +USE_RIMLIGHT +USE_OCCLUSION_MAP +USE_DETAIL_MAPS +USE_NORMAL_MAPS +USE_HUE_SHIFT +USE_COLOR_MASK +USE_AUDIOLINK"), off, "");
            Counts(Make(Toon, all + " +USE_DETAIL_MAPS"), "_DetailAlbedoMap", "_DetailNormalMap _BumpMap");
            foreach (var n in new[] { "VRChat/Mobile/Toon Lit", "VRChat/Mobile/Bumped Diffuse", "Unlit/Texture" }) Counts(Make(n, all), off, "");
            // a glow without a color or without strength
            Counts(Make(Toon, all + " _EmissionColor#0,0,0,1"), "_EmissionColor", "_EmissionMap _EmissionUV"); Counts(Make(Toon, all + " _EmissionStrength:0"), "_EmissionStrength", "_EmissionMap"); Counts(Make(Toon, all + " _EmissionStrength:0"), "_EmissionMap", "", "_EmissionStrength"); Counts(Make(Toon, all + " _EmissionColor#0,0,0,1 +USE_AUDIOLINK"), "_EmissionMap", "");
            Assert.AreEqual("VRChat Mobile,Unlit", Of(Make(Toon, "")).Family + "," + Of(Make("Unlit/Texture", "")).Family, "families");
        }

        [Test("VRChat Mobile and Unlit: where the textures lie, which channel of a mask is read, and where the alpha is seen")]
        public void KnowsTexturesOfMobile()
        {
            var m = Make(Toon, "_GlossMap* _GlossMapChannel:3 _OcclusionMap* _OcclusionMapChannel:1 _OutlineMask* _EmissionUV:0 _EmissionMap* _DetailUV:0 _DetailAlbedoMap* +USE_DETAIL_MAPS _MatcapStrength:.5");
            foreach (var (name, want) in new[] { ("_MainTex", "rgba Main"), ("_BumpMap", "n Own"), ("_GlossMap", "a Own"), ("_OcclusionMap", "g Own"), ("_MetallicMap", "r Own"), ("_OutlineMask", "r Main"), ("_EmissionMap", "rgb Own _EmissionUV"), ("_Ramp", "none") }) Assert.AreEqual(want, Sheet(m, name), name);
            Assert.AreEqual("none", Sheet(Make("VRChat/Mobile/Toon Lit", ""), "_GlossMap"), "the simple ones have no masks"); Assert.AreEqual("n Main", Sheet(Make("VRChat/Mobile/Bumped Diffuse", ""), "_BumpMap"), "follows the main texture");
            Assert.AreEqual(1, Of(m).Elsewhere(m, "_OutlineMask").Count(), "the outline reads its mask in the corners"); Assert.AreEqual(0, Of(m).Elsewhere(m, "_GlossMap").Count(), "others are not");
            foreach (var n in new[] { "_MatCap", "_Matcap", "_Ramp", "_DetailAlbedoMap", "_DetailNormalMap" }) Assert.IsTrue(Of(m).FollowsNoUv(m, n), n); Assert.IsFalse(Of(m).FollowsNoUv(m, "_MainTex"), "main");
            Assert.AreEqual("_DetailUV", Of(m).Reroutes(m, Nothing).Single().Mode, "the details can move to the second UV"); Assert.IsFalse(Of(m).UsesChannel(m, 1, Nothing), "free"); Assert.AreClose(.5, Of(m).MatcapStrength(m, "_Matcap", "_BumpMap"), .001, "matcap");
            m = Make(Toon, "_DetailUV:1 +USE_DETAIL_MAPS"); Assert.IsTrue(Of(m).UsesChannel(m, 1, Nothing) && !Of(m).UsesChannel(m, 2, Nothing), "details"); m = Make(Toon, "_EmissionUV:1 _EmissionStrength:1"); Assert.IsTrue(Of(m).UsesChannel(m, 1, Nothing), "glow"); m = Make(Toon, "_EmissionUV:1 _EmissionStrength:0"); Assert.IsFalse(Of(m).UsesChannel(m, 1, Nothing), "a glow that is off");
            foreach (var (shader, used, cut) in new[] { ("VRChat/Mobile/Bumped Mapped Specular", true, -1f), ("Unlit/Transparent", true, -1f), ("Unlit/Transparent Cutout", true, .3f), ("Unlit/Texture", false, -1f), (Toon, false, -1f) }) { m = Make(shader, "_Cutoff:.3"); Assert.AreEqual(used, Of(m).UsesAlpha(m, "_MainTex"), shader); Assert.AreClose(cut, Of(m).Cutoff(m, "_MainTex", Nothing), .001, shader + " limit"); Assert.AreEqual(-1f, Of(m).Cutoff(m, "_MainTex", Set("_Cutoff")), shader + " moved"); }
            m = Make(Toon, "+USE_AUDIOLINK"); Assert.AreEqual("why.uvEffect", Of(m).WhyNotPack(m, Nothing), "waves of AudioLink"); m = Make(Toon, ""); Assert.IsNull(Of(m).WhyNotPack(m, Nothing), "without");
            float normal(string with) { m = Make(Toon, "_BumpScale:1 " + with); return Of(m).Strength(m, "_BumpMap"); } Assert.IsGreater(normal(""), normal("_Ramp*"), "a picture with shades can have a hard border"); m = Make(Toon, "_EmissionColor#1,1,1,1 _EmissionStrength:4"); Assert.IsGreater(1, Of(m).Strength(m, "_EmissionMap"), "a bright glow");
        }

        // ---------------------------------------------------------------- UTS2

        [Test("UTS2: an effect whose switch is zero has no effect, unless a menu can switch it on")]
        public void KnowsUts()
        {
            const string all = "_BaseColor#1,1,1,1 _1st_ShadeMap* _2nd_ShadeMap* _Use_BaseAs1st:0 _Use_1stAs2nd:0 _NormalMap* _BumpScale:1 _Is_NormalMapToBase:0 _Is_NormalMapToHighColor:0 _Is_NormalMapToRimLight:0 _GI_Intensity:0 _RimLight:0 _Set_RimLightMask* _RimLightColor#1,1,1,1 _MatCap:0 _MatCap_Sampler* _Set_MatcapMask* _Is_NormalMapForMatCap:0 _NormalMapForMatCap* "
                + "_HighColor#0,0,0,1 _HighColor_Power:0 _Is_SpecularToHighColor:0 _Is_BlendAddToHiColor:0 _HighColor_Tex* _Set_HighColorMask* _Emissive_Tex* _Emissive_Color#0,0,0,1 _Base_Speed:0 _Is_ColorShift:0 _Is_ViewShift:0 _Is_OutlineTex:0 _OutlineTex* _Outline_Width:1 _Is_BakedNormal:0 _BakedNormal* _ClippingMask* _1st_ShadeColor_Step:.5 _BaseColor_Step:.5 _AngelRing:0 _AngelRing_Sampler*";
            const string off = "_Set_RimLightMask _RimLightColor _MatCap_Sampler _Set_MatcapMask _NormalMapForMatCap _OutlineTex _BakedNormal _NormalMap _BumpScale _HighColor_Tex _Set_HighColorMask _Emissive_Tex _Base_Speed _ClippingMask _AngelRing_Sampler";
            Counts(Make(Uts, all), "_MainTex _BaseColor _1st_ShadeMap _2nd_ShadeMap _BaseColor_Step _Outline_Width _RimLight _MatCap", off + " _Color _BaseMap _utsVersion _1st_ShadeColor_Step");
            Counts(Make("UnityChanToonShader/Toon_ShadingGradeMap", all), "_1st_ShadeColor_Step", "_BaseColor_Step"); Counts(Make(Uts + "_NoOutline", all), "", "_Outline_Width _OUTLINE _Nearest_Distance");
            foreach (var (toggle, what) in new[] { ("_RimLight", "_Set_RimLightMask _RimLightColor"), ("_MatCap", "_MatCap_Sampler _Set_MatcapMask"), ("_Is_OutlineTex", "_OutlineTex"), ("_Is_BakedNormal", "_BakedNormal"), ("_AngelRing", "_AngelRing_Sampler"), ("_Is_NormalMapToBase", "_NormalMap _BumpScale"), ("_GI_Intensity", "_NormalMap"), ("_Is_NormalMapToHighColor", "_NormalMap") })
            { Counts(Make(Uts, all + " " + toggle + ":1"), what, ""); Counts(Make(Uts, all), what, "", toggle); }
            Counts(Make(Uts, all + " _Is_NormalMapToRimLight:1"), "", "_NormalMap"); Counts(Make(Uts, all + " _Is_NormalMapToRimLight:1 _RimLight:1"), "_NormalMap", ""); Counts(Make(Uts, all + " _MatCap:1"), "", "_NormalMapForMatCap"); Counts(Make(Uts, all + " _Use_BaseAs1st:1 _Use_1stAs2nd:1"), "", "_1st_ShadeMap _2nd_ShadeMap");
            // a shine: round or soft, added or not, black or not
            foreach (var (with, seen) in new[] { ("_HighColor_Power:.5", true), ("_HighColor_Power:.5 _Is_BlendAddToHiColor:1", false), ("_HighColor_Power:.5 _Is_BlendAddToHiColor:1 _HighColor#1,1,1,1", true), ("_Is_SpecularToHighColor:1", false), ("_Is_SpecularToHighColor:1 _HighColor#1,1,1,1", true) }) Counts(Make(Uts, all + " " + with), seen ? "_HighColor_Tex _Set_HighColorMask" : "", seen ? "" : "_HighColor_Tex _Set_HighColorMask"); Counts(Make(Uts, all), "_HighColor_Tex", "", "_HighColor");
            Counts(Make(Uts, all + " _Emissive_Color#1,1,1,1"), "_Emissive_Tex", ""); Counts(Make(Uts, all + " _Is_ColorShift:1 +_EMISSIVE_ANIMATION"), "_Emissive_Tex _Base_Speed", ""); Counts(Make(Uts, all + " _Is_BakedNormal:1 +_OUTLINE_POS"), "", "_BakedNormal");
        }

        [Test("UTS2: the name of the shader says what is cut out or see-through, and where the limit is")]
        public void KnowsAlphaOfUts()
        {
            float Cut(string shader, string sheet, string with = "", params string[] animated) { var m = Make("UnityChanToonShader/" + shader, "_Clipping_Level:.2 _Inverse_Clipping:0 _IsBaseMapAlphaAsClippingMask:0 _ClippingMask* " + with); return Of(m).Cutoff(m, sheet, Set(animated)); }
            Assert.AreClose(.3, Cut("Toon_DoubleShadeWithFeather_Clipping", "_ClippingMask"), .001, "mask"); Assert.AreClose(.7, Cut("Toon_DoubleShadeWithFeather_Clipping", "_ClippingMask", "_Inverse_Clipping:1"), .001, "the other way round"); Assert.AreEqual(-1f, Cut("Toon_DoubleShadeWithFeather_Clipping", "_MainTex"), "the main texture does not cut here");
            Assert.AreClose(.3, Cut("Toon_DoubleShadeWithFeather_TransClipping", "_MainTex", "_IsBaseMapAlphaAsClippingMask:1"), .001, "its alpha does here"); Assert.AreEqual(-1f, Cut("Toon_DoubleShadeWithFeather_Clipping", "_ClippingMask", "", "_Clipping_Level"), "moved"); Assert.AreEqual(-1f, Cut("Toon_DoubleShadeWithFeather", "_ClippingMask"), "nothing is cut");
            foreach (var (name, mixes, fades, alpha) in new[] { ("Toon_DoubleShadeWithFeather", false, false, false), ("Toon_DoubleShadeWithFeather_Clipping", true, false, false), ("Toon_DoubleShadeWithFeather_TransClipping", true, true, true), ("Toon_DoubleShadeWithFeather_StencilOut", true, false, false) })
            { var m = Make("UnityChanToonShader/" + name, "_IsBaseMapAlphaAsClippingMask:1"); Assert.AreEqual(mixes, PokoShader.OrderMatters(m), name + " order"); Assert.AreEqual(fades, Of(m).Fades(m, "_MainTex"), name + " fades"); Assert.AreEqual(alpha, Of(m).UsesAlpha(m, "_MainTex"), name + " alpha"); Assert.IsTrue(Of(m).UsesAlpha(m, "_ClippingMask"), "masks"); }
        }

        [Test("UTS2: where textures lie, what moves over the surface, and how strongly a small error is seen")]
        public void KnowsTexturesOfUts()
        {
            var m = Make(Uts + "_AngelRing", "_AngelRing:1 _AngelRing_Sampler* _MatCap:1 _MatCap_Sampler* _Set_MatcapMask* _MatCapColor#.5,.5,.5,1 _Is_NormalMapForMatCap:1 _NormalMapForMatCap* _BumpScaleMatcap:2 _Rotate_NormalMapForMatCapUV:0 _NormalMap* _BumpScale:.5 _BlurLevelMatcap:3"); var of = Of(m);
            foreach (var (name, want) in new[] { ("_MainTex", "rgba Main"), ("_1st_ShadeMap", "rgb Own"), ("_NormalMap", "n Own"), ("_Set_RimLightMask", "g Own"), ("_ClippingMask", "r Own"), ("_MatCap_Sampler", "none") }) Assert.AreEqual(want, Sheet(m, name), name);
            Assert.IsTrue(of.FollowsNoUv(m, "_MatCap_Sampler") && of.FollowsNoUv(m, "_AngelRing_Sampler") && !of.FollowsNoUv(m, "_MainTex"), "matcaps"); Assert.IsTrue(of.UsesChannel(m, 1, Nothing) && !of.UsesChannel(m, 2, Nothing), "the ring on the hair lies on the second UV"); Assert.IsFalse(Of(Make(Uts, "_AngelRing:1")).UsesChannel(Make(Uts, "_AngelRing:1"), 1, Nothing), "other versions have no ring");
            Assert.AreEqual("UTS2 _BaseMap _Set_MatcapMask", of.Family + " " + of.Aliases.Single() + " " + of.MatcapMask("_MatCap_Sampler"), "names"); Assert.IsNull(of.MatcapMask("_AngelRing_Sampler"), "no mask"); Assert.AreClose(.5, of.MatcapStrength(m, "_MatCap_Sampler", "_NormalMapForMatCap"), .001, "matcap"); Assert.AreEqual(0f, of.MatcapStrength(m, "_MatCap_Sampler", "_NormalMap"), "another normal map has nothing to do with it");
            Assert.AreClose(2, of.NormalScale(m, "_NormalMapForMatCap"), .001, "scale of the matcap"); Assert.AreClose(.5, of.NormalScale(m, "_NormalMap"), .001, "scale"); Assert.AreEqual(1f, of.NormalScale(m, "_MainTex"), "no normal map"); Assert.IsTrue(of.Blurs.Any(b => b.Texture == "_MatCap_Sampler" && b.Setting == "_BlurLevelMatcap"), "blur");
            Assert.IsNull(of.WhyNotPack(m, Nothing), "nothing moves"); Assert.AreEqual("why.uvEffect", of.WhyNotPack(m, Set("_Rotate_NormalMapForMatCapUV")), "a menu turns it"); var glow = Make(Uts, "_Emissive_Tex* _Emissive_Color#1,1,1,1 _Base_Speed:1 +_EMISSIVE_ANIMATION"); Assert.AreEqual("why.uvEffect", Of(glow).WhyNotPack(glow, Nothing), "a glow that runs"); glow = Make(Uts, "_Emissive_Tex* _Emissive_Color#1,1,1,1 _Base_Speed:1"); Assert.IsNull(Of(glow).WhyNotPack(glow, Nothing), "without the keyword it stands still"); glow = Make("UnityChanToonShader/Helper/Toon_OutlineObject", ""); Assert.AreEqual("why.shaderSpecial", Of(glow).WhyNotPack(glow, Nothing), "helper");
            float S(string texture, string with) { var x = Make(Uts, "_BumpScale:1 _1st_ShadeColor#.5,.5,.5,1 _2nd_ShadeColor#.5,.5,.5,1 _BaseShade_Feather:1 _1st2nd_Shades_Feather:1 _Is_NormalMapToBase:0 _Is_NormalMapToHighColor:0 _Is_NormalMapToRimLight:0 _RimLight:0 _Emissive_Color#1,1,1,1 " + with); return Of(x).Strength(x, texture); }
            foreach (var t in new[] { "_ShadingGradeMap", "_Set_1st_ShadePosition", "_NormalMap" }) Assert.IsGreater(S(t, "_Is_NormalMapToBase:1"), S(t, "_Is_NormalMapToBase:1 _BaseShade_Feather:.01"), t + ": a sharp border of the first shade"); Assert.IsGreater(S("_Set_2nd_ShadePosition", ""), S("_Set_2nd_ShadePosition", "_1st2nd_Shades_Feather:.01"), "second shade"); Assert.AreEqual(S("_Set_2nd_ShadePosition", ""), S("_Set_2nd_ShadePosition", "_BaseShade_Feather:.01"), "the first one is not its border");
            Assert.IsGreater(S("_NormalMap", ""), S("_NormalMap", "_Is_NormalMapToHighColor:1"), "a shine"); Assert.AreEqual(1f, S("_MainTex", ""), "a plain color"); Assert.IsGreater(1, S("_Emissive_Tex", "_Emissive_Color#4,4,4,1"), "a bright glow"); Assert.IsGreater(3, S("_NormalMapForMatCap", "_BumpScaleMatcap:2"), "matcap");
        }

        // ---------------------------------------------------------------- NonToon

        [Test("NonToon: textures of modules are found by their ending, and the details can take another UV")]
        public void KnowsNonToon()
        {
            var m = Make(Non, "_BaseTexture* _SharedMask* _NormalMap* _NormalMapWithRoughness:0 _Skin_DetailMask* _Shadow_ReceiveMaskTex* _Mod_MatCap* _Skin_Detail1Texture* _Skin_Detail1UV:0 _Skin_Detail2Texture _Skin_Detail2UV:2 _RenderingMode:1 _Cutoff:.5 _Gradient*"); var of = Of(m);
            Assert.AreEqual("NonToon _BaseTexture False _BaseTexture", of.Family + " " + of.MainTexture + " " + of.MainHasTiling + " " + of.SamplerOf(m, "_SharedMask"), "what it is");
            foreach (var (name, want) in new[] { ("_BaseTexture", "rgba Main"), ("_SharedMask", "rgba Main"), ("_NormalMap", "n Main"), ("_Skin_DetailMask", "rgba Main"), ("_Shadow_ReceiveMaskTex", "rgba Main"), ("_Mod_MatCap", "none"), ("_MainTex", "none"), ("_Skin_Detail1Texture", "none") }) Assert.AreEqual(want, Sheet(m, name), name);
            Assert.AreEqual("rgba Main", Sheet(Make(Non, "_NormalMap* _NormalMapWithRoughness:1"), "_NormalMap"), "a normal map that also has the roughness");
            foreach (var (name, no) in new[] { ("_Mod_MatCap", true), ("_Gradient", true), ("_Skin_Detail1Texture", true), ("_Skin_Detail2Texture", false), ("_SharedMask", false) }) Assert.AreEqual(no, of.FollowsNoUv(m, name), name);
            Assert.AreEqual("_Skin_Detail1UV", string.Join(",", of.Reroutes(m, Nothing).Select(r => r.Mode)), "only a detail that is there"); Assert.IsTrue(of.UsesChannel(m, 0, Nothing) && !of.UsesChannel(m, 2, Nothing), "channels");
            foreach (var (mode, alpha, cut) in new[] { (0, false, -1f), (1, true, .5f), (2, true, -1f) }) { m.SetFloat("_RenderingMode", mode); Assert.AreEqual(alpha, of.UsesAlpha(m, "_BaseTexture"), "alpha " + mode); Assert.AreClose(cut, of.Cutoff(m, "_BaseTexture", Nothing), .001, "limit " + mode); } m.SetFloat("_RenderingMode", 1); Assert.AreEqual(-1f, of.Cutoff(m, "_BaseTexture", Set("_Cutoff")), "moved"); Assert.AreEqual(-1f, of.Cutoff(m, "_SharedMask", Nothing), "a mask has none");
            Assert.IsNull(of.WhyNotPack(m, Nothing), "packs"); Assert.AreEqual("why.shaderSpecial", of.WhyNotPack(Make("NonToon Fur", ""), Nothing), "fur"); Assert.IsFalse(PokoShader.OrderMatters(Make(Non, "")), "order");
        }

        // ---------------------------------------------------------------- Poiyomi

        [Test("Poiyomi: the marks in the source say which settings are gone while an effect is off")]
        public void ReadsMarksOfPoiyomi() => SafetyTests.Project(new string[0], links =>
        {
            File.WriteAllLines("Assets/Poi.shader", new[]
            {
                "Shader \"x\" {", "Properties {", "_MainTex (\"Texture\", 2D) = \"white\" {}", "//ifex _EnableGlow==0", "_EnableGlow (\"Glow\", Float) = 0", "_GlowMask (\"Mask\", 2D) = \"white\" {}", "//ifex _GlowKind!=1 && isNotAnimated(_GlowKind)", "_GlowKindTex (\"Kind\", 2D) = \"white\" {}", "//endex", "_GlowMap (\"Map\", 2D) = \"white\" {}", "//endex",
                "//ifex _A>=2 && _B<3", "_AB (\"AB\", Float) = 0", "//endex", "//ifex _A<=1", "_LowA (\"A\", Float) = 0", "//endex", "//ifex _A>1", "_HighA (\"A\", Float) = 0", "//endex", "//ifex some(thing) else", "_Odd (\"Odd\", Float) = 0", "//endex", "//endex", "_After (\"After\", Float) = 0", "}", "SubShader {", "//ifex _EnableGlow==0", "_InCode (\"x\", Float) = 0"
            });
            var m = Make(Poi, "_EnableGlow:0 _GlowMask* _GlowKind:0 _GlowKindTex* _GlowMap* _A:0 _B:0 _AB:0 _LowA:0 _HighA:0 _Odd:0 _After:0 _InCode:0 m_start_Glow:0"); AssetDatabase.Place(m.shader, "Assets/Poi.shader"); PokoShader.ForgetAll();
            Counts(m, "_MainTex _EnableGlow _AB _HighA _Odd _After _InCode", "_GlowMask _GlowKindTex _GlowMap _LowA m_start_Glow footer_x shader_y"); Counts(m, "_GlowMask _GlowMap", "_GlowKindTex", "_EnableGlow"); Counts(m, "_GlowKindTex", "", "_EnableGlow", "_GlowKind");
            m.SetFloat("_EnableGlow", 1); Counts(m, "_GlowMask _GlowMap", "_GlowKindTex"); m.SetFloat("_GlowKind", 1); Counts(m, "_GlowKindTex", ""); m.SetFloat("_A", 2); Counts(m, "_LowA", "_AB _HighA"); m.SetFloat("_B", 3); Counts(m, "_AB", "");
            m.SetFloat("_EnableGlow", 0); m.SetOverrideTag("_EnableGlowAnimated", "1"); Counts(m, "_GlowMask", ""); PokoShader.ForgetAll();
        });

        [Test("Poiyomi: without the source the sections of the inspector only help to find what moves the UV")]
        public void ReadsSectionsOfPoiyomi()
        {
            PokoShader.ForgetAll(); var m = Make(Poi, "_Stub:0 m_start_Depth:0 _EnableDepth:0 _EnableParallax:1 m_end_Depth:0 _EmissionMap* _EmissionMapUV:0 _MatcapUVToBlend:0 _MatCapBlendUV1=0,0,0,0 _EmissionColor#1,1,1,1 _EmissionStrength:3 _BumpScale:2 _Matcap* _BumpMap* _BumpMapUV:0 _EmissionMap1Pan=0,0,0,0 _GlowTex* _GlowTexPan=1,0,0,0 _ToonRamp*");
            m.shader.Of("m_start_Depth").Description = "Depth --{reference_property:_EnableDepth}"; m.shader.Of("_BumpMap").Default = "bump"; foreach (var n in new[] { "_EmissionMapUV", "_MatcapUVToBlend" }) m.shader.Of(n).Attributes = new[] { "ThryWideEnum(UV0, 0, UV1, 1, UV2, 2, Panosphere, 4, Distorted UV, 6)" };
            var of = Of(m); Assert.AreEqual("Poiyomi 1", of.Family + " " + of.Factors.Count, "what it is"); Counts(m, "_EnableParallax", "m_start_Depth"); Assert.IsNull(of.WhyNotPack(m, Nothing), "a depth inside a section that is off"); m.SetFloat("_EnableDepth", 1); Assert.AreEqual("why.uvEffect", of.WhyNotPack(m, Nothing), "and on"); m.SetFloat("_EnableParallax", 0);
            Assert.IsNull(of.WhyNotPack(m, Nothing), "a matcap that is not blended by UV"); m.SetVector("_MatCapBlendUV1", new Vector4(1, 0, 0, 0)); Assert.AreEqual("why.uvEffect", of.WhyNotPack(m, Nothing), "and one that is"); m.SetFloat("_MatcapUVToBlend", 1); Assert.IsNull(of.WhyNotPack(m, Nothing), "by the second UV");
            Assert.AreEqual("n Own", Sheet(m, "_BumpMap"), "normal map"); Assert.AreEqual("rgba Own", Sheet(m, "_EmissionMap"), "glow"); Assert.AreEqual("none", Sheet(m, "_GlowTex"), "a picture that runs"); Assert.AreEqual("none", Sheet(m, "_Matcap"), "a matcap"); foreach (var (n, no) in new[] { ("_Matcap", true), ("_ToonRamp", true), ("_EmissionMap", false) }) Assert.AreEqual(no, of.FollowsNoUv(m, n), n);
            m.SetFloat("_EmissionMapUV", 1); Assert.AreEqual("none", Sheet(m, "_EmissionMap"), "on the second UV"); Assert.IsTrue(of.FollowsNoUv(m, "_EmissionMap") && of.UsesChannel(m, 1, Nothing) && !of.UsesChannel(m, 2, Nothing), "its channel"); m.SetFloat("_EmissionMapUV", 6); Assert.IsFalse(of.FollowsNoUv(m, "_EmissionMap"), "a distorted one is made from the first UV");
            Assert.AreClose(2, of.Strength(m, "_BumpMap"), .001, "normal map"); Assert.IsGreater(1, of.Strength(m, "_EmissionMap"), "a bright glow"); Assert.AreEqual(1f, of.Strength(m, "_MainTex"), "main"); Assert.IsNull(of.SamplerOf(m, "_Matcap"), "always repeats"); Assert.AreEqual("_MainTex", of.SamplerOf(m, "_EmissionMap"), "borrowed");
            PokoShader.ForgetAll();
        }

        // ---------------------------------------------------------------- lilToon and the rest

        [Test("lilToon: the sharper a border of light or shadow is, the better a normal map has to stay")]
        public void KnowsSharpLights()
        {
            const string all = "_BumpScale:1 _Bump2ndScale:1 _UseShadow:0 _ShadowColor#.2,.2,.2,1 _ShadowBlur:.5 _ShadowStrength:1 _ShadowNormalStrength:1 _UseRim:0 _RimColor#1,1,1,1 _RimBorder:.5 _RimBlur:.65 _RimFresnelPower:3.5 _UseRimShade:0 _RimShadeColor#0,0,0,1 _UseBacklight:0 _BacklightColor#1,1,1,1 _UseReflection:0 _ApplySpecular:1 _ReflectionColor#1,1,1,1 _Smoothness:.9 _SpecularToon:0 _SpecularBlur:0 _ShadowBlurMask ";
            float S(string with, string texture = "_BumpMap") { var m = Make("lilToon", all + with); return Of(m).Strength(m, texture); }
            Assert.IsGreater(S("_UseShadow:1"), S("_UseShadow:1 _ShadowBlur:.05"), "shadow"); Assert.IsGreater(S("_UseShadow:1"), S("_UseShadow:1 _ShadowBlurMask*"), "a mask for the blur can be black"); Assert.IsTrue(S("_UseShadow:1 _ShadowBlur:.05 _ShadowStrength:0") < S("_UseShadow:1 _ShadowBlur:.05"), "a shadow without strength");
            foreach (var light in new[] { "_UseRim:1 _RimBlur:.05 _RimFresnelPower:1", "_UseRimShade:1 _RimShadeBlur:.05", "_UseBacklight:1", "_UseReflection:1 _SpecularToon:1" }) Assert.IsTrue(S(light) > S(""), light); Assert.IsTrue(S("_UseReflection:1 _SpecularToon:1") > S("_UseReflection:1 _SpecularToon:1 _SpecularBlur:1"), "a soft shine"); Assert.IsTrue(S("_UseReflection:1 _SpecularToon:1", "_Bump2ndMap") > 1, "the second normal map");
            var x = Make("lilToon", ""); foreach (var (a, b, same) in new[] { (2f, 4f, true), (4f, 2f, true), (2f, 8f, false), (1f, 2f, false) }) Assert.AreEqual(same, Of(x).Alike("_OutlineZTest", a, b), a + " " + b); Assert.IsFalse(Of(x).Alike("_ZTest", 2, 4), "only the outline");
        }

        [Test("Unknown shaders are left alone: whether the order matters is read from their passes")]
        public void KnowsOtherShaders()
        {
            Material With(Action<Shader.Pass> change, string lightMode = null) { PokoShader.ForgetAll(); var m = Make("Someone/Else", ""); var p = new Shader.Pass(); if (lightMode != null) p.m_State.m_Tags.tags.Add(new Material.Tag { first = "LIGHTMODE", second = lightMode }); change(p); m.shader.m_ParsedForm.m_SubShaders.Add(new Shader.SubShader { m_Passes = { p } }); return m; }
            var one = new Shader.Fixed { name = "<noninit>", val = 1 }; var free = new Shader.Fixed { name = "_Blend", val = 1 };
            foreach (var (name, m, order) in new (string, Material, bool)[]
            {
                ("plain", With(p => { }), false), ("blends", With(p => p.m_State.rtBlend0.destBlend = one), true), ("the material decides", With(p => p.m_State.rtBlend0.destBlend = free), false), ("more light", With(p => p.m_State.rtBlend0.destBlend = one, "ForwardAdd"), false), ("shadow", With(p => p.m_State.rtBlend0.destBlend = one, "ShadowCaster"), false),
                ("stencil", With(p => p.m_State.stencilOpFront.comp = new Shader.Fixed { val = 3 }), true), ("borrowed", With(p => p.m_UseName = "OTHER/FORWARD"), true), ("a borrowed shadow", With(p => p.m_UseName = "LEGACY SHADERS/VERTEXLIT/SHADOWCASTER"), false)
            }) { Assert.AreEqual(order, PokoShader.OrderMatters(m), name); Assert.AreEqual(order, PokoShader.OrderMatters(m), name + " again"); }
            var other = With(p => { }); Assert.IsFalse(Of(other).Packs, "not for an Atlas"); Assert.IsFalse(Of(other).Family == null && Of(other).HasNoEffect(other, "_X"), "nothing is known"); Assert.AreEqual(0, Of(other).Sheets(other).Count(), "sheets");
            var of = Of(other); of.Forget(); Assert.AreEqual("why.shaderUnknown", of.WhyNotPack(other, Nothing), "the reason"); Assert.IsNull(of.Reliefs(other, "_BumpMap", Nothing, out var rest), "nobody knows its light"); Assert.AreEqual("-1 1 False False False False", $"{of.Cutoff(other, "_MainTex", Nothing)} {of.NormalScale(other, "_Any")} {of.Alike("_ZTest", 2, 4)} {of.FollowsNoUv(other, "_MainTex")} {of.UsesChannel(other, 1, Nothing)} {of.HasNoEffect(other, "_MainTex")}", "the careful answer to every question"); PokoShader.ForgetAll();
        }

        [Test("Every family: two pieces of clothes on one sheet have the same colors as before")]
        public void PacksEveryFamily()
        {
            foreach (var (shader, settings) in new[] { ("Standard", ""), (Toon, "_EmissionColor#0,0,0,1"), ("VRChat/Mobile/Toon Lit", ""), (Uts, "_BaseColor#1,1,1,1"), (Non, "_BaseTexture _RenderingMode:0"), ("Unlit/Texture", "") })
            {
                var s = new Studio(); Material M(string name, int seed) { var m = Make(shader, settings); m.name = name; m.SetTexture(Of(m).MainTexture, Studio.Picture(name, 128, Studio.Soft(128, 60 + seed * 90, 160 - seed * 60, 120))); return m; }
                Material a = M("A", 0), b = new Material(a.shader) { name = "B" }; b.SetTexture(Of(a).MainTexture, Studio.Picture("B", 128, Studio.Soft(128, 170, 90, 60))); foreach (var n in new[] { "_RenderingMode" }) if (a.HasProperty(n)) b.SetFloat(n, 0); foreach (var n in new[] { "_EmissionColor", "_BaseColor" }) if (a.HasProperty(n)) b.SetVector(n, a.GetVector(n));
                var r = s.Cloth("Dress", 0, .2f, a, b); s.Outfit("PackTextures", "MergeSlots", "MergeMaterials"); Assert.AreEqual(1, r.sharedMaterials.Length, shader + ": one material\n" + string.Join("\n", s.A.Report.Lines.Select(l => l.Key + " " + string.Join(" ", l.Args)))); Assert.IsTrue(s.Worst <= Studio.Same, shader);
            }
        }
    }
}
