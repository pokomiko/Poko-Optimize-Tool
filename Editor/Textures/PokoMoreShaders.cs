using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// The Standard shader of Unity in its three versions, and Standard Lite of VRChat for Android. All maps follow the tiling of the main texture,
    /// only the detail maps have one of their own. A keyword says which of them are read.
    /// </summary>
    internal sealed class PokoStandard : PokoShader
    {
        const string Lite = "VRChat/Mobile/Standard Lite", Specular = "Standard (Specular setup)", Roughness = "Autodesk Interactive", OldRoughness = "Standard (Roughness setup)";
        /// <summary>The alpha of the main texture says how smooth the surface is, so the color of the material can not be painted into it.</summary>
        internal const string SmoothColor = "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A";
        readonly bool _smoothColor;
        public PokoStandard(bool smoothColor) { _smoothColor = smoothColor; }

        internal static bool Knows(string shader) => shader == "Standard" || shader == Specular || shader == Roughness || shader == OldRoughness || shader == Lite;
        public override string Family => "Standard";
        static bool IsLite(Material m) => m.shader.name == Lite;
        static bool IsRough(Material m) => m.shader.name == Roughness || m.shader.name == OldRoughness;
        static bool HasDetail(Material m) => m.IsKeywordEnabled(IsLite(m) ? "_DETAIL" : "_DETAIL_MULX2");
        /// <summary>The map that says how smooth the surface is, or null.</summary>
        static string Gloss(Material m) => IsLite(m) ? "_MetallicGlossMap" : m.shader.name == "Standard" ? m.IsKeywordEnabled("_METALLICGLOSSMAP") ? "_MetallicGlossMap" : null : m.IsKeywordEnabled("_SPECGLOSSMAP") ? "_SpecGlossMap" : null;

        static readonly Sheet[] All =
        {
            S("_MainTex", "rgba"), S("_BumpMap", "n"), S("_MetallicGlossMap", "ra"), S("_SpecGlossMap", "rgba"), S("_OcclusionMap", "g"), S("_EmissionMap", "rgb"), S("_DetailMask", "a")
        };
        // only the red of these is read here
        static readonly Sheet[] Rough = All.Select(s => s.Name == "_MetallicGlossMap" || s.Name == "_SpecGlossMap" ? S(s.Name, "r") : s).ToArray();
        static Sheet S(string name, string read) => new Sheet { Name = name, Read = read, Uv = UvKind.Main };
        public override IEnumerable<Sheet> Sheets(Material m) => IsRough(m) ? Rough : All;

        static bool Cuts(Material m) => m.IsKeywordEnabled("_ALPHATEST_ON");
        public override bool UsesAlpha(Material m, string sheet) => sheet != "_MainTex" || !IsLite(m) && (_smoothColor || Cuts(m) || m.IsKeywordEnabled("_ALPHABLEND_ON") || m.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"));
        public override float Cutoff(Material m, string sheet, ISet<string> animated) => sheet == "_MainTex" && Cuts(m) && !_smoothColor && !Has(animated, "_Cutoff") && !AlphaMoves(m, "_Color", animated) ? Limit(F(m, "_Cutoff", -1) / Mathf.Max(.01f, Alpha(m, "_Color"))) : -1;

        public override bool HasNoEffect(Material m, string p, ISet<string> animated = null)
        {
            bool Without(string keyword) => !IsLite(m) && !m.IsKeywordEnabled(keyword);
            switch (p)
            {
                case "_MetallicGlossMap": return Without("_METALLICGLOSSMAP");
                case "_SpecGlossMap": return Without("_SPECGLOSSMAP");
                case "_BumpMap": case "_BumpScale": return Without("_NORMALMAP");
                case "_DetailNormalMap": case "_DetailNormalMapScale": return !HasDetail(m) || Without("_NORMALMAP");
                case "_DetailMask": case "_DetailAlbedoMap": case "_UVSec": return !HasDetail(m);
                case "_ParallaxMap": case "_Parallax": return !m.IsKeywordEnabled("_PARALLAXMAP");
                case "_EmissionMap": case "_EmissionColor": return !m.IsKeywordEnabled("_EMISSION");
                case "_Cutoff": return !Cuts(m);
                // the map takes their place
                case "_Metallic": return !Without("_METALLICGLOSSMAP") && !IsLite(m);
                case "_SpecColor": return !Without("_SPECGLOSSMAP") && !IsLite(m);
                case "_Glossiness": return !IsLite(m) && (Gloss(m) != null || _smoothColor && !IsRough(m));
                case "_GlossMapScale": return IsRough(m) || Gloss(m) == null && !_smoothColor;
                // only the inspector reads these, the shader has a keyword instead
                case "_Mode": case "_SmoothnessTextureChannel": case "_SpecularHighlights": case "_GlossyReflections": return true;
                default: return false;
            }
        }

        public override string WhyNotPack(Material m, ISet<string> animated) => m.HasProperty("_ParallaxMap") && m.GetTexture("_ParallaxMap") && m.IsKeywordEnabled("_PARALLAXMAP") ? "why.uvEffect" : null;

        public override bool FollowsNoUv(Material m, string texture) => texture == "_DetailAlbedoMap" || texture == "_DetailNormalMap";
        public override IEnumerable<Reroute> Reroutes(Material m, ISet<string> animated)
        {
            if (HasDetail(m) && F(m, "_UVSec") == 0) yield return new Reroute { Mode = "_UVSec", Last = 1 };
        }
        public override bool UsesChannel(Material m, int channel, ISet<string> animated) => channel == 1 && HasDetail(m) && F(m, "_UVSec") != 0;

        static readonly Factor[] Tint = { new Factor { Value = "_Color", Sheet = "_MainTex", Channels = "rgba" }, new Factor { Value = "_EmissionColor", Sheet = "_EmissionMap", Channels = "rgba" }, new Factor { Value = "_BumpScale", Sheet = "_BumpMap", Channels = "n" } };
        public override IReadOnlyList<Factor> Factors => _smoothColor ? Tint.Skip(1).ToArray() : Tint;

        public override float Strength(Material m, string texture)
        {
            if (texture == "_EmissionMap") return Bright(m, "_EmissionColor") * Plain(m, texture);
            if (texture != "_BumpMap" && texture != "_DetailNormalMap") return 1;
            // light gets weaker without steps here, so a wrong direction shows everywhere, and on smooth surfaces it also bends the picture of what is around them
            var map = Gloss(m) != null;
            var smooth = F(m, !IsLite(m) && (map || _smoothColor) ? "_GlossMapScale" : "_Glossiness", 1);
            if (IsRough(m)) smooth = map ? 1 : 1 - smooth;
            var shine = m.IsKeywordEnabled("_METALLICGLOSSMAP") || m.IsKeywordEnabled("_SPECGLOSSMAP") ? 1 : Mathf.Max(F(m, "_Metallic"), m.HasProperty("_SpecColor") ? m.GetColor("_SpecColor").maxColorComponent : 0);
            return Scale(m, texture == "_BumpMap" ? "_BumpScale" : "_DetailNormalMapScale") * Mathf.Clamp(Mathf.Pow(Mathf.Clamp01(smooth), 4) * Mathf.Clamp(shine, .2f, 1) * 6, 2.5f, 5);
        }
    }

    /// <summary>The other shaders of VRChat for Android and the simplest ones of Unity. Toon Standard has a keyword for every effect, the rest hardly has settings.</summary>
    internal sealed class PokoSimple : PokoShader
    {
        // in these the alpha of the main texture can be seen
        const string Shiny = "VRChat/Mobile/Bumped Mapped Specular", Glass = "Unlit/Transparent", Cut = "Unlit/Transparent Cutout";
        static readonly HashSet<string> Names = new HashSet<string>
        {
            "VRChat/Mobile/Toon Lit", "VRChat/Mobile/Diffuse", "VRChat/Mobile/MatCap Lit", "VRChat/Mobile/Bumped Diffuse", Shiny, "VRChat/Mobile/Toon Standard", "VRChat/Mobile/Toon Standard (Outline)", "Unlit/Texture", Glass, Cut
        };
        internal static bool Knows(string shader) => Names.Contains(shader);
        readonly string _family;
        public PokoSimple(string family) { _family = family; }
        public override string Family => _family;
        static bool IsToon(Material m) => m.shader.name.StartsWith("VRChat/Mobile/Toon Standard", StringComparison.Ordinal);

        // the material says which channel of a mask is read
        static readonly string[] Masks = { "_MetallicMap", "_GlossMap", "_MatcapMask", "_OcclusionMap", "_DetailMask", "_HueShiftMask", "_OutlineMask" };
        public override IEnumerable<Sheet> Sheets(Material m)
        {
            yield return new Sheet { Name = "_MainTex", Read = "rgba", Uv = UvKind.Main };
            yield return new Sheet { Name = "_BumpMap", Read = "n", Uv = IsToon(m) ? UvKind.Own : UvKind.Main };
            if (!IsToon(m)) yield break;
            // the outline asks this mask in the corners of the mesh, where only the plain UV is known
            foreach (var n in Masks) yield return new Sheet { Name = n, Read = "rgba"[Mathf.Clamp(Mathf.RoundToInt(F(m, n + "Channel")), 0, 3)].ToString(), Uv = n == "_OutlineMask" ? UvKind.Main : UvKind.Own };
            yield return new Sheet { Name = "_ColorMask", Read = "rgba", Uv = UvKind.Own };
            yield return new Sheet { Name = "_EmissionMap", Read = "rgb", Uv = UvKind.Own, Mode = "_EmissionUV", Last = 1 };
        }
        public override IEnumerable<Vector4> Elsewhere(Material m, string texture) { if (texture == "_OutlineMask") yield return new Vector4(1, 1, 0, 0); }

        public override bool UsesAlpha(Material m, string sheet) => sheet != "_MainTex" || m.shader.name == Shiny || m.shader.name == Glass || m.shader.name == Cut;
        public override float Cutoff(Material m, string sheet, ISet<string> animated) => sheet == "_MainTex" && m.shader.name == Cut && !Has(animated, "_Cutoff") ? Limit(F(m, "_Cutoff", -1)) : -1;

        // settings that begin like this do nothing without the keyword
        static readonly (string keyword, string prefix)[] Groups =
        {
            ("USE_SPECULAR", "_Metallic"), ("USE_SPECULAR", "_Gloss"), ("USE_SPECULAR", "_Reflectance"), ("USE_SPECULAR", "_SpecularSharpness"), ("USE_MATCAP", "_Matcap"), ("USE_RIMLIGHT", "_Rim"), ("USE_OCCLUSION_MAP", "_Occlusion"),
            ("USE_DETAIL_MAPS", "_Detail"), ("USE_NORMAL_MAPS", "_Bump"), ("USE_NORMAL_MAPS", "_DetailNormalMap"), ("USE_HUE_SHIFT", "_HueShift"), ("USE_HUE_SHIFT", "_DetailHueShift"), ("USE_HUE_SHIFT", "_EmissionHueShift"),
            ("USE_COLOR_MASK", "_ColorMask"), ("USE_AUDIOLINK", "_AL"), ("USE_AUDIOLINK", "_AudioLink")
        };

        public override bool HasNoEffect(Material m, string p, ISet<string> animated = null)
        {
            if (!IsToon(m)) return false;
            foreach (var (keyword, prefix) in Groups) if (p.StartsWith(prefix, StringComparison.Ordinal) && !m.IsKeywordEnabled(keyword)) return true;
            if (!p.StartsWith("_Emission", StringComparison.Ordinal) || p == "_EmissionColor" || p == "_EmissionStrength") return false;
            var dark = m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent <= 0 || F(m, "_EmissionStrength", 1) == 0;
            return dark && !m.IsKeywordEnabled("USE_AUDIOLINK") && (animated == null || !animated.Contains("_EmissionColor") && !animated.Contains("_EmissionStrength"));
        }

        // the bars and waves run across the UV
        public override string WhyNotPack(Material m, ISet<string> animated) => IsToon(m) && m.IsKeywordEnabled("USE_AUDIOLINK") ? "why.uvEffect" : null;

        static readonly HashSet<string> NoUv = new HashSet<string> { "_MatCap", "_Matcap", "_Ramp", "_DetailAlbedoMap", "_DetailNormalMap" };
        public override bool FollowsNoUv(Material m, string texture) => NoUv.Contains(texture);
        static bool HasDetail(Material m) => IsToon(m) && m.IsKeywordEnabled("USE_DETAIL_MAPS");
        public override IEnumerable<Reroute> Reroutes(Material m, ISet<string> animated)
        {
            if (HasDetail(m) && F(m, "_DetailUV") == 0) yield return new Reroute { Mode = "_DetailUV", Last = 1 };
        }
        public override bool UsesChannel(Material m, int channel, ISet<string> animated) => IsToon(m) && channel == 1 && (HasDetail(m) && F(m, "_DetailUV") != 0 || !HasNoEffect(m, "_EmissionUV", animated) && F(m, "_EmissionUV") != 0);

        static readonly Factor[] Tint = { new Factor { Value = "_Color", Sheet = "_MainTex", Channels = "rgba" }, new Factor { Value = "_EmissionColor", Sheet = "_EmissionMap", Channels = "rgba" }, new Factor { Value = "_BumpScale", Sheet = "_BumpMap", Channels = "n" } };
        public override IReadOnlyList<Factor> Factors => Tint;

        public override float MatcapStrength(Material m, string texture, string normal) => F(m, "_MatcapStrength", 1);
        public override float Strength(Material m, string texture)
        {
            if (texture == "_EmissionMap") return Bright(m, "_EmissionColor", Mathf.Max(1, F(m, "_EmissionStrength", 1))) * Plain(m, texture);
            if (texture != "_BumpMap" && texture != "_DetailNormalMap") return 1;
            // the picture with the shades can have hard borders, and the normal map moves them
            return Scale(m, texture == "_BumpMap" ? "_BumpScale" : "_DetailNormalMapScale") * (m.HasProperty("_Ramp") && m.GetTexture("_Ramp") ? 3.5f : 2.5f);
        }
    }

    /// <summary>
    /// Unity-chan Toon Shader 2. Every texture has a tiling of its own on the first UV, and the switches of the effects are numbers.
    /// What is drawn see-through and what is cut out stands in the name of the shader.
    /// </summary>
    internal sealed class PokoUnityChan : PokoShader
    {
        public override string Family => "UTS2";
        internal static bool Knows(string shader) => shader.StartsWith("UnityChanToonShader/", StringComparison.Ordinal);
        public override IEnumerable<string> Aliases => new[] { "_BaseMap" };
        static bool Is(Material m, string part) => Has(m.shader.name, part);
        static bool Fading(Material m) => Is(m, "TransClipping") || Is(m, "Transparent");
        static bool Cuts(Material m) => Is(m, "Clipping") || Is(m, "Transparent");
        static bool Grades(Material m) => Is(m, "ShadingGradeMap");
        static bool Glows(Material m) => m.IsKeywordEnabled("_EMISSIVE_ANIMATION");

        static readonly Sheet[] All =
        {
            S("_MainTex", "rgba", UvKind.Main), S("_1st_ShadeMap", "rgb"), S("_2nd_ShadeMap", "rgb"), S("_NormalMap", "n"), S("_Set_1st_ShadePosition", "r"), S("_Set_2nd_ShadePosition", "r"), S("_ShadingGradeMap", "r"),
            S("_HighColor_Tex", "rgb"), S("_Set_HighColorMask", "g"), S("_Set_RimLightMask", "g"), S("_Set_MatcapMask", "g"), S("_NormalMapForMatCap", "n"), S("_Emissive_Tex", "rgba"), S("_ClippingMask", "r"),
            S("_OutlineTex", "rgb"), S("_Outline_Sampler", "r"), S("_BakedNormal", "rgb")
        };
        static Sheet S(string name, string read, UvKind uv = UvKind.Own) => new Sheet { Name = name, Read = read, Uv = uv };
        public override IEnumerable<Sheet> Sheets(Material m) => All;

        /// <summary>The texture that says where the surface is cut out.</summary>
        static string Cutter(Material m) => !Cuts(m) ? null : Fading(m) && F(m, "_IsBaseMapAlphaAsClippingMask") != 0 ? "_MainTex" : "_ClippingMask";
        public override bool UsesAlpha(Material m, string sheet) => sheet != "_MainTex" || Cutter(m) == "_MainTex";
        public override float Cutoff(Material m, string sheet, ISet<string> animated) => sheet != Cutter(m) || Has(animated, "_Clipping_Level", "_Inverse_Clipping", "_IsBaseMapAlphaAsClippingMask") ? -1 : Limit(F(m, "_Inverse_Clipping") != 0 ? .5f + F(m, "_Clipping_Level") : .5f - F(m, "_Clipping_Level"));
        public override bool Fades(Material m, string sheet) => Fading(m);
        // the outline of what is cut out is drawn over what lies behind it
        protected override bool Mixes(Material m) => Cuts(m) || Is(m, "StencilOut");

        // settings below a switch have no effect while the switch is zero
        static readonly (string toggle, string[] settings)[] Groups =
        {
            ("_RimLight", new[] { "_RimLight", "_Is_LightColor_RimLight", "_Is_NormalMapToRimLight", "_LightDirection_MaskOn", "_Tweak_LightDirection_MaskLevel", "_Add_Antipodean_RimLight", "_Ap_", "_Is_LightColor_Ap_RimLight", "_Set_RimLightMask", "_Tweak_RimLightMaskLevel" }),
            ("_MatCap", new[] { "_MatCap", "_BlurLevelMatcap", "_Is_LightColor_MatCap", "_Is_BlendAddToMatCap", "_Tweak_MatCapUV", "_Rotate_MatCapUV", "_CameraRolling_Stabilizer", "_Is_NormalMapForMatCap", "_NormalMapForMatCap", "_BumpScaleMatcap",
                "_Rotate_NormalMapForMatCapUV", "_Is_UseTweakMatCapOnShadow", "_TweakMatCapOnShadow", "_Set_MatcapMask", "_Tweak_MatcapMaskLevel", "_Inverse_MatcapMask", "_Is_Ortho" }),
            ("_Is_NormalMapForMatCap", new[] { "_NormalMapForMatCap", "_BumpScaleMatcap", "_Rotate_NormalMapForMatCapUV" }), ("_Is_OutlineTex", new[] { "_OutlineTex" }), ("_Is_BakedNormal", new[] { "_BakedNormal" }),
            ("_Add_Antipodean_RimLight", new[] { "_Ap_", "_Is_LightColor_Ap_RimLight" }), ("_AngelRing", new[] { "_AngelRing", "_Is_LightColor_AR", "_AR_Offset", "_ARSampler_AlphaOn" }), ("_Is_UseTweakMatCapOnShadow", new[] { "_TweakMatCapOnShadow" }),
            ("_Is_UseTweakHighColorOnShadow", new[] { "_TweakHighColorOnShadow" })
        };
        static readonly string[] Outline = { "_Outline", "_OUTLINE", "_Farthest_Distance", "_Nearest_Distance", "_Is_BlendBaseColor", "_Is_LightColor_Outline", "_Is_OutlineTex", "_Is_BakedNormal", "_BakedNormal", "_Offset_Z" };
        static readonly string[] Shine = { "_HighColor_Tex", "_Set_HighColorMask", "_Tweak_HighColorMaskLevel", "_Is_LightColor_HighColor", "_Is_NormalMapToHighColor", "_Is_UseTweakHighColorOnShadow", "_TweakHighColorOnShadow" };
        static readonly string[] Motion = { "_Base_Speed", "_Scroll_Emissive", "_Rotate_EmissiveUV", "_Is_PingPong_Base", "_Is_ColorShift", "_ColorShift", "_Is_ViewShift", "_ViewShift", "_Is_ViewCoord_Scroll" };
        // each of the two ways to make shades leaves the settings of the other one in the material
        static readonly string[] Graded = { "_1st_ShadeColor_Step", "_1st_ShadeColor_Feather", "_2nd_ShadeColor_Step", "_2nd_ShadeColor_Feather" }, Feathered = { "_BaseColor_Step", "_BaseShade_Feather", "_ShadeColor_Step", "_1st2nd_Shades_Feather" };
        // only the inspector reads these, or the shader writes over them
        static readonly HashSet<string> Editor = new HashSet<string> { "_Color", "_BaseMap", "_simpleUI", "_utsVersion", "_utsTechnique", "_EMISSIVE" };

        static bool Begins(string p, string[] names) => names.Any(n => p.StartsWith(n, StringComparison.Ordinal));

        public override bool HasNoEffect(Material m, string p, ISet<string> animated = null)
        {
            bool Still(params string[] names) => animated == null || !names.Any(animated.Contains);
            bool Is0(string n) => m.HasProperty(n) && F(m, n) == 0 && Still(n);
            if (Editor.Contains(p)) return true;
            foreach (var (toggle, settings) in Groups) if (p != toggle && Begins(p, settings) && Is0(toggle)) return true;
            if (Begins(p, Outline) && Is(m, "NoOutline")) return true;
            if (p == "_BakedNormal" && m.IsKeywordEnabled("_OUTLINE_POS")) return true;
            if (p == "_1st_ShadeMap") return F(m, "_Use_BaseAs1st") == 1 && Still("_Use_BaseAs1st");
            if (p == "_2nd_ShadeMap") return F(m, "_Use_1stAs2nd") == 1 && Still("_Use_1stAs2nd");
            if ((Grades(m) ? Feathered : Graded).Contains(p)) return true;
            if (p == "_ClippingMask") return Cutter(m) != p && Still("_IsBaseMapAlphaAsClippingMask");
            if (Begins(p, Motion)) return !Glows(m);
            if (p == "_NormalMap" || p == "_BumpScale")
                return Is0("_Is_NormalMapToBase") && Is0("_Is_NormalMapToHighColor") && (Is0("_Is_NormalMapToRimLight") || Is0("_RimLight")) && Is0("_GI_Intensity") && (!Glows(m) || Is0("_Is_ViewShift"));
            if (Begins(p, Shine))
            {
                if (!Still("_HighColor", "_HighColor_Power", "_Is_SpecularToHighColor", "_Is_BlendAddToHiColor") || !m.HasProperty("_HighColor")) return false;
                var round = F(m, "_Is_SpecularToHighColor") != 0;
                // a black shine still darkens what is below it, unless it is added
                return !round && F(m, "_HighColor_Power") == 0 || m.GetColor("_HighColor").maxColorComponent <= 0 && (round || F(m, "_Is_BlendAddToHiColor") != 0);
            }
            if (p == "_Emissive_Tex")
                return m.HasProperty("_Emissive_Color") && m.GetColor("_Emissive_Color").maxColorComponent <= 0 && Still("_Emissive_Color") && (!Glows(m) || Is0("_Is_ColorShift") && Is0("_Is_ViewShift"));
            return false;
        }

        public override string WhyNotPack(Material m, ISet<string> animated)
        {
            bool Seen(string n) => m.HasProperty(n) && m.GetTexture(n) && !HasNoEffect(m, n, animated);
            bool Moves(string n) => F(m, n) != 0 || animated != null && animated.Contains(n);
            if (Is(m, "Helper")) return "why.shaderSpecial";
            // the light runs across the UV
            if (Glows(m) && Seen("_Emissive_Tex") && (Moves("_Base_Speed") || Moves("_Is_ViewCoord_Scroll"))) return "why.uvEffect";
            // turned around the center of the UV
            return Seen("_NormalMapForMatCap") && Moves("_Rotate_NormalMapForMatCapUV") ? "why.uvEffect" : null;
        }

        public override bool FollowsNoUv(Material m, string texture) => texture == "_MatCap_Sampler" || texture == "_AngelRing_Sampler";
        public override bool UsesChannel(Material m, int channel, ISet<string> animated) => channel == 1 && Is(m, "AngelRing") && !HasNoEffect(m, "_AngelRing_Sampler", animated);

        static readonly Blur[] BlurList =
        {
            new Blur { Texture = "_MatCap_Sampler", Setting = "_BlurLevelMatcap", Kind = BlurKind.Level, Own = true }, new Blur { Texture = "_ShadingGradeMap", Setting = "_BlurLevelSGM", Kind = BlurKind.Level, Own = true }
        };
        public override IReadOnlyList<Blur> Blurs => BlurList;

        /// <summary>How much the color changes when the light on the surface changes: how dark a shade is, and how sharp its border is. Most materials have a hard border, there one step of 255 already moves it.</summary>
        static float Edge(Material m, bool first)
        {
            var color = first ? "_1st_ShadeColor" : "_2nd_ShadeColor";
            var soft = Mathf.Max(.01f, F(m, Grades(m) ? color + "_Feather" : first ? "_BaseShade_Feather" : "_1st2nd_Shades_Feather", 1));
            if (!m.HasProperty(color)) return 1 / soft;
            var c = m.GetColor(color);
            // the maps for the shades can be darker than their colors
            return Mathf.Max(.3f, 1 - Mathf.Clamp01(Mathf.Min(c.r, Mathf.Min(c.g, c.b)))) / soft;
        }
        static float Edge(Material m) => Mathf.Max(Edge(m, true), Edge(m, false));

        public override float Strength(Material m, string texture)
        {
            switch (texture)
            {
                case "_NormalMap":
                    // the usual border of a shade has no softness at all, so on a flat surface a small difference moves it far
                    var border = F(m, "_Is_NormalMapToBase") != 0 ? Mathf.Clamp(Edge(m) * .5f, 1, 5) : 1;
                    return Scale(m, "_BumpScale") * (F(m, "_Is_NormalMapToHighColor") != 0 || F(m, "_Is_NormalMapToRimLight") != 0 && F(m, "_RimLight") != 0 ? Mathf.Max(3, border) : border);
                case "_NormalMapForMatCap": return 3 * Scale(m, "_BumpScaleMatcap");
                // light times this map is compared with a limit
                case "_ShadingGradeMap": return Mathf.Clamp(Edge(m), .5f, 40);
                // black is always in the shade, and everything that is not completely black is lit
                case "_Set_1st_ShadePosition": return Mathf.Clamp(Edge(m, true), .5f, 40);
                case "_Set_2nd_ShadePosition": return Mathf.Clamp(Edge(m, false), .5f, 40);
                case "_Emissive_Tex": return Bright(m, "_Emissive_Color") * Plain(m, texture);
                default: return 1;
            }
        }

        public override float NormalScale(Material m, string texture) => texture == "_NormalMapForMatCap" ? Scale(m, "_BumpScaleMatcap") : texture == "_NormalMap" ? Scale(m, "_BumpScale") : 1;
        public override float MatcapStrength(Material m, string texture, string normal)
        {
            // the picture on the hair follows the mesh, and the other normal map has nothing to do with this one
            if (texture != "_MatCap_Sampler" || normal != "_NormalMapForMatCap") return 0;
            return m.HasProperty("_MatCapColor") ? Mathf.Clamp(m.GetColor("_MatCapColor").maxColorComponent, 0, 2) : 1;
        }
        public override string MatcapMask(string texture) => texture == "_MatCap_Sampler" ? "_Set_MatcapMask" : null;
    }
}
