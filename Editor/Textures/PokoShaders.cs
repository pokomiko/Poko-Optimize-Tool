using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PokoOptimizedTool
{
    /// <summary>
    /// What the tool knows about a family of shaders: which settings have no effect, which textures follow the UV of the mesh
    /// (and can move to a shared sheet), and which values can be painted into a texture so that materials become equal.
    /// </summary>
    internal abstract class PokoShader
    {
        /// <summary>Main: only follows the main texture. MainSt: main UV with its own tiling on top. Own: mesh UV with its own tiling.</summary>
        internal enum UvKind { Main, MainSt, Own }

        internal sealed class Sheet
        {
            public string Name, Read, Mode;
            /// <summary>The last UV channel that <see cref="Mode"/> can choose.</summary>
            public int Last = 3;
            public UvKind Uv;
            public bool Normal => Read == "n";
            public bool HasAlpha => Read.IndexOf('a') >= 0;
        }

        /// <summary>A texture or effect that needs the original UV. <see cref="Mode"/> chooses the UV channel of the mesh.</summary>
        internal sealed class Reroute { public string Mode; public int Last = 3; }

        /// <summary>A feature that can be switched off for a part of the surface by painting zero into a texture (not while <see cref="Unless"/> is on).</summary>
        internal sealed class Feature { public string Toggle, Unless; public (string sheet, string channels)[] Off; }

        /// <summary>A number or color that is multiplied with a texture, so different values can be painted into the texture.</summary>
        internal sealed class Factor { public string Value, Sheet, Channels; }

        /// <summary>How a blur is written down. Level: the number of a mip level. Share: from 0 for the last level to 1 for the first. Width: in units of the UV.</summary>
        internal enum BlurKind { Level, Share, Width }

        /// <summary>A setting that blurs a texture: the shader reads a small mip level then, however near the surface is.</summary>
        internal sealed class Blur
        {
            public string Texture, Setting;
            public BlurKind Kind;
            /// <summary>While this setting is on the blur also changes from place to place.</summary>
            public string Unless;
            /// <summary>The filter of the texture is used. Otherwise two levels are always mixed.</summary>
            public bool Own;

            public float Value(Material m) => F(m, Setting, None);
            /// <summary>The value without a blur.</summary>
            public float None => Kind == BlurKind.Share ? 1 : 0;
            public bool Varies(Material m) => Unless != null && F(m, Unless) >= .5f;
            public bool Works(Material m) => m.HasProperty(Setting) && (Kind == BlurKind.Share ? Value(m) < 1 : Value(m) > 0) || Varies(m);
        }

        public abstract string Family { get; }
        public virtual bool Packs => true;
        /// <summary>Text key of the reason why the textures of this material can not be moved, or null.</summary>
        public virtual string WhyNotPack(Material m, ISet<string> animated) => null;
        /// <summary>True when the UV of the whole mesh is shifted or turned, so nobody knows where the textures lie. Also asked for materials that can not move to an Atlas for another reason.</summary>
        public virtual bool MovesUv(Material m, ISet<string> animated) => WhyNotPack(m, animated) == "why.uvEffect";
        public virtual bool HasNoEffect(Material m, string property, ISet<string> animated = null) => false;
        /// <summary>False when both materials carry different instructions for the shader (for example which settings Poiyomi keeps animated).</summary>
        public virtual bool SameTags(Material a, Material b) => true;
        /// <summary>True when an effect measures from the place of the mesh itself, so it would move when the mesh becomes a part of another one.</summary>
        public virtual bool UsesPlace(Material m, ISet<string> animated) => false;
        /// <summary>False when the shader ignores the tiling of its main texture.</summary>
        public virtual bool MainHasTiling => true;
        /// <summary>True when the alpha of this texture can be seen.</summary>
        public virtual bool UsesAlpha(Material m, string sheet) => true;
        /// <summary>The alpha from which on this texture is drawn (for a mask the value in red), or -1 when there is no such limit or an animation moves it.</summary>
        /// <param name="animated">Null for the limit of the material as it is now, whatever can move it later.</param>
        public virtual float Cutoff(Material m, string sheet, ISet<string> animated) => -1;
        /// <summary>True when the surface is also more or less see-through above that limit, so the value itself can be seen as well.</summary>
        public virtual bool Fades(Material m, string sheet) => false;
        /// <summary>How much finer the shader shows this texture than the mesh does: more than one when it draws the texture on something that is stretched, like fur.</summary>
        public virtual float Stretch(Material m, string sheet) => 1;
        protected static float Alpha(Material m, string color) => m.HasProperty(color) ? m.GetColor(color).a : 1;
        protected static bool Has(ISet<string> animated, params string[] settings) => animated != null && settings.Any(animated.Contains);
        /// <summary>
        /// True when an animation gives a color another alpha than the material has. Its values stand behind the name ("_Color.a=0.5"), because most clips for a color
        /// repeat the alpha it already has. Poiyomi can put the name of the material behind that of the setting.
        /// </summary>
        internal static bool AlphaMoves(Material m, string color, ISet<string> animated)
        {
            if (animated == null) return false;
            foreach (var a in animated)
            {
                var at = a.StartsWith(color, StringComparison.Ordinal) ? a.IndexOf(".a=", StringComparison.Ordinal) : -1;
                // not a number is never close
                if (at >= 0 && (at == color.Length || a[color.Length] == '_') && !(Mathf.Abs(float.Parse(a.Substring(at + 3), CultureInfo.InvariantCulture) - Alpha(m, color)) < .002f)) return true;
            }
            return false;
        }
        /// <summary>A limit this low only leaves out what can not be seen anyway.</summary>
        protected static float Limit(float cutoff) => cutoff > .02f && cutoff < 1 ? cutoff : -1;
        public virtual IEnumerable<Sheet> Sheets(Material m) => Enumerable.Empty<Sheet>();
        /// <summary>Other places where the shader reads this texture as well, as tiling and offset of the mesh UV.</summary>
        public virtual IEnumerable<Vector4> Elsewhere(Material m, string texture) => Enumerable.Empty<Vector4>();
        internal static Vector4 St(Material m, string texture) { Vector2 s = m.GetTextureScale(texture), o = m.GetTextureOffset(texture); return new Vector4(s.x, s.y, o.x, o.y); }
        /// <summary>Two tilings one after the other.</summary>
        protected static Vector4 Then(Vector4 a, Vector4 b) => new Vector4(a.x * b.x, a.y * b.y, a.z * b.x + b.z, a.w * b.y + b.w);
        /// <summary>Where a texture lies, as tiling and offset of the mesh UV.</summary>
        internal static Vector4 Place(UvKind kind, Vector4 main, Vector4 own) => kind == UvKind.Main ? main : kind == UvKind.Own ? own : Then(main, own);
        /// <summary>True when this texture runs or is turned on the surface.</summary>
        internal static bool Scrolls(Material m, string texture, ISet<string> animated) => m.HasProperty(texture + "_ScrollRotate") && m.GetVector(texture + "_ScrollRotate") != Vector4.zero || Has(animated, texture + "_ScrollRotate");
        /// <summary>True when this texture does not lie where its tiling says, although the UV of the mesh stays. What follows the main texture runs along with it.</summary>
        public virtual bool IsElsewhere(Material m, Sheet sheet, ISet<string> animated) => sheet.Mode != null && m.HasProperty(sheet.Mode) && m.GetFloat(sheet.Mode) != 0
            || Has(animated, sheet.Name + "_ST") || Scrolls(m, sheet.Name, animated) || sheet.Uv != UvKind.Own && Scrolls(m, MainTexture, animated);
        /// <summary>Where a texture lies that is not one of the <see cref="Sheets"/>, as tiling and offset of the mesh UV. Null when that is not known.</summary>
        public virtual Vector4? PlaceOf(Material m, string texture, ISet<string> animated) => null;
        public virtual IEnumerable<Reroute> Reroutes(Material m, ISet<string> animated) => Enumerable.Empty<Reroute>();
        /// <summary>Textures that do not follow the UV of the mesh at all (matcaps, gradients and so on).</summary>
        public virtual bool FollowsNoUv(Material m, string texture) => false;
        /// <summary>
        /// The setting with the texture that decides whether this one repeats and how it is filtered. A shader only has a few samplers to give away,
        /// so many textures borrow that of the main texture. Null: it always repeats, whatever is set.
        /// </summary>
        public virtual string SamplerOf(Material m, string texture) => texture;
        public virtual IReadOnlyList<Feature> Features => new Feature[0];
        public virtual IReadOnlyList<Factor> Factors => new Factor[0];
        /// <summary>False when the settings are written into the code of the shader, so a change in the material does nothing.</summary>
        public virtual bool CanChange(Material m) => true;
        public virtual IReadOnlyList<Blur> Blurs => new Blur[0];
        /// <summary>The blur that this texture has on the material, or null.</summary>
        public Blur BlurOf(Material m, string texture, ISet<string> animated)
        {
            // without smaller levels nothing can be blurred
            var b = Blurs.FirstOrDefault(x => x.Texture == texture);
            if (b == null || !(m.GetTexture(texture) is Texture2D t) || !t || t.mipmapCount == 1) return null;
            return b.Works(m) || animated.Contains(b.Setting) || b.Unless != null && animated.Contains(b.Unless) ? b : null;
        }
        /// <summary>True when the look depends on the number of pixels of this texture, so it can not get another size.</summary>
        public virtual bool NeedsSize(Material m, string texture, ISet<string> animated) => BlurOf(m, texture, animated) != null;
        /// <summary>How strongly the settings of the material bring out a difference in this texture; one is normal.</summary>
        public virtual float Strength(Material m, string texture) => 1;
        /// <summary>The setting that makes a normal map stronger or weaker.</summary>
        public virtual float NormalScale(Material m, string texture) => texture == "_BumpMap" ? Scale(m, "_BumpScale") : 1;
        /// <summary>A normal map that is turned down shows less of an error, and one that is turned up shows more of it.</summary>
        protected static float Scale(Material m, string setting) => Mathf.Clamp(Mathf.Abs(F(m, setting, 1)), .1f, 4);
        /// <summary>How strongly a matcap shows. A normal map decides which part of it is seen, so a small error there moves the whole shine. Zero when the matcap does not look at <paramref name="normal"/>.</summary>
        public virtual float MatcapStrength(Material m, string texture, string normal) => 1;
        /// <summary>The setting with the picture that says where a matcap shows, or null.</summary>
        public virtual string MatcapMask(string texture) => null;
        /// <summary>
        /// Everything that shows this normal map, so two versions of it can be compared by their colors. Null when that is not known, then <see cref="Strength"/> has to be enough.
        /// </summary>
        /// <param name="rest">Strength of what is not in the list, zero when it is complete.</param>
        public virtual List<PokoRelief> Reliefs(Material m, string normal, ISet<string> animated, out float rest) { rest = 0; return null; }
        /// <summary>Two values that look the same although they are not equal.</summary>
        public virtual bool Alike(string property, float a, float b) => false;
        public virtual string MainTexture => "_MainTex";
        public virtual IEnumerable<string> Aliases => Enumerable.Empty<string>();
        public virtual bool UsesChannel(Material m, int channel, ISet<string> animated) => false;
        /// <summary>Shaders can change between two runs, so nothing that was read from them is kept.</summary>
        public virtual void Forget() { }
        public static void ForgetAll() { Poi.Forget(); Mixed.Clear(); }

        static readonly PokoShader Lil = new PokoLilToon(), Poi = new PokoPoiyomi(), Non = new PokoNonToon(), Uts = new PokoUnityChan(), Standard = new PokoStandard(false), SmoothStandard = new PokoStandard(true),
            Mobile = new PokoSimple("VRChat Mobile"), Unlit = new PokoSimple("Unlit"), Rest = new PokoOtherShader();

        public static PokoShader Of(Material m)
        {
            var n = m.shader.name;
            if (Has(n, "poiyomi") || Has(n, "pcss4poi")) return Poi;
            if (Has(n, "liltoon")) return Lil;
            if (Has(n, "nontoon")) return Non;
            if (PokoUnityChan.Knows(n)) return Uts;
            if (PokoStandard.Knows(n)) return m.IsKeywordEnabled(PokoStandard.SmoothColor) ? SmoothStandard : Standard;
            return !PokoSimple.Knows(n) ? Rest : n.StartsWith("Unlit/", StringComparison.Ordinal) ? Unlit : Mobile;
        }

        protected static bool Has(string text, string part) => text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        protected static float F(Material m, string p, float missing = 0) => m.HasFloat(p) ? m.GetFloat(p) : m.HasInteger(p) ? m.GetInteger(p) : missing;
        /// <summary>A picture that is stored without a color space but seen as a color: the eye sees small differences in the dark twice as well.</summary>
        protected static float Plain(Material m, string texture) => m.GetTexture(texture) is Texture2D t && t && !PokoPixels.IsSrgb(t) ? 2 : 1;
        /// <summary>A bright color of a glowing surface, as strong as the eye sees it.</summary>
        protected static float Bright(Material m, string color, float times = 1) => m.HasProperty(color) ? Mathf.Clamp(Mathf.Pow(Mathf.Max(0, m.GetColor(color).maxColorComponent * times), 1 / 2.2f), 1, 4) : 1;

        /// <summary>True when the look depends on the order of the vertices: the strands of fur point in a direction that is made from their number.</summary>
        public static bool UsesVertexNumbers(Material m) => Has(m.shader.name, "fur");

        /// <summary>See-through materials and materials that test the stencil: the result depends on what was drawn before them.</summary>
        public static bool OrderMatters(Material m)
        {
            if (m.renderQueue > 2500 || m.GetTag("RenderType", false, "") == "Transparent") return true;
            if (F(m, "_DstBlend") != 0) return true;
            return Tests(F(m, "_StencilComp", 8)) || Of(m).Mixes(m);
        }

        /// <summary>0 = disabled, 8 = always. Only writing the stencil is fine: the surface in front wins either way.</summary>
        static bool Tests(float stencil) => stencil != 8 && stencil != 0;

        static readonly Dictionary<Shader, bool> Mixed = new Dictionary<Shader, bool>();

        /// <summary>True when the code of the shader itself blends with what is behind the surface or tests the stencil, whatever the settings of the material are.</summary>
        protected virtual bool Mixes(Material m)
        {
            if (Mixed.TryGetValue(m.shader, out var yes)) return yes;
            using (var so = new SerializedObject(m.shader))
            {
                var parts = so.FindProperty("m_ParsedForm.m_SubShaders");
                var passes = parts != null && parts.arraySize > 0 ? parts.GetArrayElementAtIndex(0).FindPropertyRelative("m_Passes") : null;
                for (var i = 0; passes != null && i < passes.arraySize && !yes; i++) yes = Mixes(passes.GetArrayElementAtIndex(i));
            }
            return Mixed[m.shader] = yes;
        }

        static bool Mixes(SerializedProperty pass)
        {
            // borrowed from another shader, so there is nothing to read here
            var other = pass.FindPropertyRelative("m_UseName")?.stringValue;
            if (!string.IsNullOrEmpty(other)) return !Has(other, "shadow") && !Has(other, "meta");
            var state = pass.FindPropertyRelative("m_State");
            if (state == null) return false;
            var tags = state.FindPropertyRelative("m_Tags.tags");
            for (var i = 0; tags != null && i < tags.arraySize; i++)
            {
                var tag = tags.GetArrayElementAtIndex(i);
                // more light is always added, and shadows have no color
                if (Has(tag.FindPropertyRelative("first").stringValue, "LightMode") && new[] { "add", "shadow", "meta", "deferred", "motion" }.Any(x => Has(tag.FindPropertyRelative("second").stringValue, x))) return false;
            }
            return Fixed(state, "rtBlend0.destBlend", 0) != 0 || new[] { "stencilOp", "stencilOpFront", "stencilOpBack" }.Any(x => Tests(Fixed(state, x + ".comp", 8)));
        }

        /// <summary>A number that is written in the shader. One that the material decides is not counted.</summary>
        static float Fixed(SerializedProperty state, string name, float free)
        {
            var value = state.FindPropertyRelative(name);
            var setting = value?.FindPropertyRelative("name")?.stringValue;
            return value == null || !string.IsNullOrEmpty(setting) && setting[0] != '<' ? free : value.FindPropertyRelative("val").floatValue;
        }
    }

    internal sealed class PokoOtherShader : PokoShader
    {
        public override string Family => "Other";
        public override bool Packs => false;
        public override string WhyNotPack(Material m, ISet<string> animated) => "why.shaderUnknown";
    }

    internal sealed class PokoLilToon : PokoShader
    {
        public override string Family => "lilToon";
        public override IEnumerable<string> Aliases => new[] { "_BaseMap", "_BaseColorMap" };

        // settings below a switch have no effect while the switch is zero
        static readonly (string toggle, string prefix, string not)[] Groups =
        {
            ("_UseMain2ndTex", "_Main2nd", null), ("_UseMain2ndTex", "_Color2nd", null), ("_UseMain3rdTex", "_Main3rd", null), ("_UseMain3rdTex", "_Color3rd", null),
            ("_UseBumpMap", "_BumpMap", null), ("_UseBumpMap", "_BumpScale", null), ("_UseBump2ndMap", "_Bump2nd", null),
            ("_UseAnisotropy", "_Anisotropy", null), ("_UseBacklight", "_Backlight", null), ("_UseShadow", "_Shadow", null), ("_UseRimShade", "_RimShade", null),
            ("_UseMatCap", "_MatCap", "_MatCap2nd"), ("_UseMatCap2nd", "_MatCap2nd", null), ("_MatCapCustomNormal", "_MatCapBump", null), ("_MatCap2ndCustomNormal", "_MatCap2ndBump", null),
            ("_UseRim", "_Rim", "_RimShade"), ("_UseGlitter", "_Glitter", null), ("_GlitterApplyShape", "_GlitterShapeTex", null), ("_GlitterApplyShape", "_GlitterAtras", null), ("_GlitterApplyShape", "_GlitterAngleRandomize", null),
            ("_UseEmission", "_Emission", "_Emission2nd"), ("_UseEmission2nd", "_Emission2nd", null), ("_EmissionUseGrad", "_EmissionGrad", null), ("_Emission2ndUseGrad", "_Emission2ndGrad", null),
            ("_UseParallax", "_Parallax", null), ("_UseParallax", "_UsePOM", null), ("_AlphaMaskMode", "_AlphaMask", null), ("_MainGradationStrength", "_MainGradationTex", null),
            ("_UseDither", "_Dither", null),
            ("_ReceiveMaskStrength", "_ReceiveMaskTex", null), ("_CastMaskStrength", "_CastMaskTex", null), ("_ShadowBiasMaskStrength", "_ShadowBiasMaskTexture", null),
            ("_ShadowColorOverrideStrength", "_ShadowColorOverrideTexture", null), ("_ShadowColorOverrideStrength", "_ShadowColorOverrideStack", null), ("_PCSSUseBakedMask", "_PCSSBakedMask", null),
            ("_UseReflection", "_Smoothness", null), ("_UseReflection", "_Metallic", null), ("_UseReflection", "_Reflect", null), ("_UseReflection", "_GSAA", null), ("_UseReflection", "_Specular", null),
            ("_UseReflection", "_ApplySpecular", null), ("_UseReflection", "_ApplyReflection", null), ("_ApplySpecular", "_Specular", null), ("_ApplySpecular", "_ApplySpecularFA", null), ("_ApplyReflection", "_ReflectionCube", null)
        };

        // only the settings window of lilToon reads these
        static readonly string[] Editor = { "_DummyProperty", "_BaseColor", "_BaseMap", "_BaseColorMap", "_lilToonVersion", "_Ramp", "_egc", "_ega", "_e2gc", "_e2ga", "_UseClippingCanceller" };
        static readonly string[] Dissolves = { "_Main2ndDissolve", "_Main3rdDissolve", "_Dissolve" };

        static bool IsPcss(Material m) => Has(m.shader.name, "PCSS");
        static bool Is(Material m, string part) => Has(m.shader.name, part);
        static bool IsMulti(Material m) => Is(m, "Multi");
        static bool IsOpaque(Material m) => IsMulti(m) ? F(m, "_TransparentMode") == 0 : !new[] { "Cutout", "Transparent", "Overlay", "Refraction", "Fur", "Gem", "FakeShadow", "Lite", "Baker" }.Any(p => Is(m, p));
        public override bool Fades(Material m, string sheet) => IsMulti(m) ? F(m, "_TransparentMode") > 1 : !IsOpaque(m) && !Is(m, "Cutout");
        // every strand of fur draws one line of the texture along its whole length
        public override float Stretch(Material m, string sheet) => (sheet == "_MainTex" || sheet == "_FurNoiseMask") && Is(m, "Fur") ? 2 : 1;
        // the settings of the material say everything here
        protected override bool Mixes(Material m) => false;
        static bool HasOutline(Material m) => IsMulti(m) ? F(m, "_UseOutline") != 0 || Is(m, "Outline") : Is(m, "Outline");

        // switched on by many outfits, but without a target they do nothing
        static bool Moves(ISet<string> animated, string prefix) => animated != null && animated.Any(a => a.StartsWith(prefix, StringComparison.Ordinal));
        static bool AudioLinkWorks(Material m, ISet<string> animated) => Moves(animated, "_AudioLink2") || Moves(animated, "_UseAudioLink") || F(m, "_UseAudioLink") != 0 &&
            (F(m, "_AudioLink2Vertex") != 0 || F(m, "_AudioLink2Main2nd") != 0 && On(m, "_UseMain2ndTex", animated) || F(m, "_AudioLink2Main3rd") != 0 && On(m, "_UseMain3rdTex", animated)
             || (F(m, "_AudioLink2Emission") != 0 || F(m, "_AudioLink2EmissionGrad") != 0) && On(m, "_UseEmission", animated) || (F(m, "_AudioLink2Emission2nd") != 0 || F(m, "_AudioLink2Emission2ndGrad") != 0) && On(m, "_UseEmission2nd", animated));
        /// <summary>Most of its ways to choose a sound only look at the angle or the place of the surface. These here read a UV or a mask.</summary>
        static bool AudioLinkReadsUv(Material m, ISet<string> animated) => AudioLinkWorks(m, animated) &&
            (Moves(animated, "_AudioLinkUVMode") || Moves(animated, "_AudioLinkVertexUVMode") || F(m, "_AudioLinkUVMode") >= 2 && F(m, "_AudioLinkUVMode") <= 4
             || (F(m, "_AudioLink2Vertex") != 0 || Moves(animated, "_AudioLink2Vertex")) && F(m, "_AudioLinkVertexUVMode") >= 2);
        // where one of these is off none of its settings count, so this has to be compared on its own
        public override bool SameTags(Material a, Material b) => AudioLinkWorks(a, null) == AudioLinkWorks(b, null) && IdMaskWorks(a, null) == IdMaskWorks(b, null) && UdimWorks(a, null) == UdimWorks(b, null);

        static bool On(Material m, string setting, ISet<string> animated) => F(m, setting) != 0 || Moves(animated, setting);
        static Vector4 V(Material m, string setting) => m.HasProperty(setting) ? m.GetVector(setting) : Vector4.zero;

        /// <summary>A gem has no switch for its reflection, and the blur behind a surface always goes by its smoothness.</summary>
        static bool Reflects(Material m, string p) => p.StartsWith("_Smoothness", StringComparison.Ordinal) ? Is(m, "Gem") || Is(m, "RefractionBlur") : (p == "_Reflectance" || p.StartsWith("_ReflectionCube", StringComparison.Ordinal)) && Is(m, "Gem");

        /// <summary>
        /// A sound that runs away from a point, for the color or for the vertices, and a dissolve that does the same. A shadow for a face, a light with a direction of its own
        /// and a shadow that is drawn beside the surface turn with the object, and a fade can go by the distance of the object.
        /// </summary>
        public override bool UsesPlace(Material m, ISet<string> animated) =>
            AudioLinkWorks(m, animated) && (F(m, "_AudioLinkUVMode") == 5 || Moves(animated, "_AudioLinkUVMode")
                || (F(m, "_AudioLink2Vertex") != 0 || Moves(animated, "_AudioLink2Vertex")) && (F(m, "_AudioLinkVertexUVMode") == 1 || Moves(animated, "_AudioLinkVertexUVMode")))
            || Dissolves.Any(d => m.HasProperty(d + "Params") && !HasNoEffect(m, d + "Params", animated) && (Mathf.Round(m.GetVector(d + "Params").x) == 3 || Moves(animated, d + "Params")))
            || On(m, "_UseShadow", animated) && On(m, "_ShadowMaskType", animated)
            || V(m, "_LightDirectionOverride").w != 0 || Moves(animated, "_LightDirectionOverride")
            || On(m, "_DistanceFadeMode", animated) && (V(m, "_DistanceFade").z != 0 || animated != null && animated.Contains("_DistanceFade"))
            || Is(m, "FakeShadow") && ((Vector3)V(m, "_FakeShadowVector") != Vector3.zero || Moves(animated, "_FakeShadowVector"));

        static bool IdMaskWorks(Material m, ISet<string> animated) => Moves(animated, "_IDMask") || F(m, "_IDMaskCompile") != 0 && (F(m, "_IDMaskControlsDissolve") != 0 || Enumerable.Range(1, 8).Any(i => F(m, "_IDMask" + i) != 0));
        static bool UdimWorks(Material m, ISet<string> animated) => Moves(animated, "_UDIMDiscard") || F(m, "_UDIMDiscardCompile") != 0 && Enumerable.Range(0, 16).Any(i => F(m, "_UDIMDiscardRow" + i / 4 + "_" + i % 4) != 0);

        public override bool HasNoEffect(Material m, string p, ISet<string> animated = null)
        {
            foreach (var e in Editor) if (p.StartsWith(e, StringComparison.Ordinal)) return true;
            foreach (var g in Groups)
            {
                if (!p.StartsWith(g.prefix, StringComparison.Ordinal) || g.not != null && p.StartsWith(g.not, StringComparison.Ordinal) || p == g.toggle) continue;
                // the shadow settings of the PCSS versions have names that start the same way but work on their own
                if (g.toggle == "_UseShadow" && (IsPcss(m) || p.StartsWith("_ShadowColorOverride", StringComparison.Ordinal) || p.StartsWith("_ShadowBias", StringComparison.Ordinal))) continue;
                if ((g.toggle == "_UseReflection" || g.toggle == "_ApplyReflection") && Reflects(m, p)) continue;
                if (m.HasProperty(g.toggle) && m.GetFloat(g.toggle) == 0 && (animated == null || !animated.Contains(g.toggle))) return true;
            }
            foreach (var d in Dissolves)
                if (p.StartsWith(d, StringComparison.Ordinal) && p != d + "Params" && m.HasProperty(d + "Params")) return m.GetVector(d + "Params").x == 0 && !Moves(animated, d + "Params");
            if (p.StartsWith("_AudioLink", StringComparison.Ordinal) || p == "_UseAudioLink") return !AudioLinkWorks(m, animated);
            if (p.StartsWith("_IDMask", StringComparison.Ordinal)) return !IdMaskWorks(m, animated);
            if (p.StartsWith("_UDIMDiscard", StringComparison.Ordinal)) return !UdimWorks(m, animated);
            if (p.StartsWith("_Outline", StringComparison.Ordinal) || p == "_UseOutline") return !HasOutline(m);
            if (p.StartsWith("_Fur", StringComparison.Ordinal)) return !Is(m, "Fur") && !IsMulti(m);
            if (p.StartsWith("_Refraction", StringComparison.Ordinal)) return !Is(m, "Refraction") && !Is(m, "Gem") && !IsMulti(m);
            if (p.StartsWith("_Gem", StringComparison.Ordinal)) return !Is(m, "Gem") && !IsMulti(m);
            if (p.StartsWith("_Tess", StringComparison.Ordinal)) return !Is(m, "Tess") && !IsMulti(m);
            if (p == "_TransparentMode") return !IsMulti(m);
            if (p.StartsWith("_AlphaMask", StringComparison.Ordinal) || p == "_Cutoff" || p == "_SubpassCutoff" || p.StartsWith("_UseDither", StringComparison.Ordinal)) return IsOpaque(m);
            if (p.StartsWith("_Shadow2nd", StringComparison.Ordinal) && p != "_Shadow2ndColor" && m.HasProperty("_Shadow2ndColor")) return m.GetColor("_Shadow2ndColor").a == 0 && !Moves(animated, "_Shadow2ndColor");
            if (p.StartsWith("_Shadow3rd", StringComparison.Ordinal) && p != "_Shadow3rdColor" && m.HasProperty("_Shadow3rdColor")) return m.GetColor("_Shadow3rdColor").a == 0 && !Moves(animated, "_Shadow3rdColor");
            return false;
        }

        public override string WhyNotPack(Material m, ISet<string> animated)
        {
            if (new[] { "fur", "gem", "refraction", "fakeshadow", "lite", "overlay", "baker" }.Any(p => Is(m, p)) || IsMulti(m) && F(m, "_TransparentMode") > 2) return "why.shaderSpecial";
            if (MovesUv(m, animated) || IdMaskWorks(m, animated) || UdimWorks(m, animated)) return "why.uvEffect";
            foreach (var d in Dissolves)
                if (m.HasProperty(d + "Params") && (m.GetVector(d + "Params").x != 0 || Moves(animated, d + "Params")) && !HasNoEffect(m, d + "Params", animated) && !ByPlace(m, d, animated)) return "why.uvEffect";
            return null;
        }

        // an ID mask, UDIM discard and a dissolve only hide parts of the surface, the textures on the rest stay where they are
        public override bool MovesUv(Material m, ISet<string> animated) =>
            On(m, "_UseParallax", animated) || On(m, "_ShiftBackfaceUV", animated) || AudioLinkReadsUv(m, animated) || Moves(animated, "_ShadowColorType")
            // a glow that seems to lie below the surface is moved by a part of the UV, and on an Atlas that part is more of the picture. This works without the switch for parallax
            || new[] { "_Emission", "_Emission2nd" }.Any(n => On(m, n + "ParallaxDepth", animated) && !HasNoEffect(m, n + "Map", animated) && (F(m, n + "Map_UVMode") == 0 || Moves(animated, n + "Map_UVMode")));

        // on the outline the mask follows the texture of the outline
        public override bool IsElsewhere(Material m, Sheet sheet, ISet<string> animated) => base.IsElsewhere(m, sheet, animated) || sheet.Name == "_AlphaMask" && HasOutline(m) && Scrolls(m, "_OutlineTex", animated);

        static readonly string[] LayerMoves = { "_UVMode", "IsDecal", "IsLeftOnly", "IsRightOnly", "ShouldCopy", "ShouldFlipMirror", "ShouldFlipCopy", "IsMSDF", "Angle", "AlphaMode" };
        /// <summary>
        /// The second and the third color texture lie on the mesh UV with their own tiling. As a decal, mirrored, turned or played as a film they are somewhere else, and one that changes the alpha
        /// decides what is cut out.
        /// </summary>
        public override Vector4? PlaceOf(Material m, string n, ISet<string> animated)
        {
            if (n != "_Main2ndTex" && n != "_Main3rdTex" || Moves(animated, n) || Scrolls(m, n, animated) || LayerMoves.Any(x => F(m, n + x) != 0)) return null;
            bool Still(string setting, float z) => !m.HasProperty(setting) || (Vector3)m.GetVector(setting) == new Vector3(1, 1, z);
            return Still(n + "DecalAnimation", 1) && Still(n + "DecalSubParam", 0) ? St(m, n) : (Vector4?)null;
        }

        /// <summary>True for a dissolve that goes by the place of the surface. Only its noise reads a UV.</summary>
        static bool ByPlace(Material m, string dissolve, ISet<string> animated) => Mathf.Round(m.GetVector(dissolve + "Params").x) == 3 && !Moves(animated, dissolve + "Params")
            && !(m.HasProperty(dissolve + "NoiseMask") && m.GetTexture(dissolve + "NoiseMask"));

        public override bool UsesAlpha(Material m, string sheet) => !IsOpaque(m) || sheet != "_MainTex" && sheet != "_OutlineTex";
        public override float Cutoff(Material m, string sheet, ISet<string> animated)
        {
            var limit = F(m, "_Cutoff", -1);
            // a dither shows every alpha as a share of the pixels. The strands of fur are cut by another rule, and only the surface below them has this limit
            if (Limit(limit) < 0 || On(m, "_UseDither", animated) || Is(m, "Fur") && animated != null || Has(animated, "_Cutoff") || On(m, "_AlphaMaskMode", animated) && Has(animated, "_AlphaMaskMode", "_AlphaMaskValue", "_AlphaMaskScale")) return -1;
            // the mask does not see the color whose alpha it replaces
            var covers = sheet == "_AlphaMask" && F(m, "_AlphaMaskMode") == 1;
            if (!covers && (sheet != "_OutlineTex" && AlphaMoves(m, "_Color", animated) || (sheet == "_OutlineTex" || sheet == "_AlphaMask" && HasOutline(m)) && AlphaMoves(m, "_OutlineColor", animated))) return -1;
            if (!covers && sheet != "_OutlineTex")
                foreach (var n in new[] { "2nd", "3rd" })
                    if (On(m, "_UseMain" + n + "Tex", animated) && On(m, "_Main" + n + "TexAlphaMode", animated) && (Has(animated, "_UseMain" + n + "Tex", "_Main" + n + "TexAlphaMode") || AlphaMoves(m, "_Color" + n, animated))) return -1;
            if (sheet == "_MainTex" || sheet == "_OutlineTex") return Limit(limit / Mathf.Max(.01f, Alpha(m, sheet == "_MainTex" ? "_Color" : "_OutlineColor")));
            // 1 takes the place of the alpha, 2 multiplies, 3 adds and 4 subtracts
            float mode = F(m, "_AlphaMaskMode"), scale = F(m, "_AlphaMaskScale", 1);
            return sheet != "_AlphaMask" || mode == 0 || Mathf.Abs(scale) < .01f ? -1 : Limit(((mode == 4 ? 1 - limit : limit) - F(m, "_AlphaMaskValue")) / scale);
        }

        static readonly Sheet[] All =
        {
            S("_MainTex", "rgba", UvKind.Main), S("_MainColorAdjustMask", "r", UvKind.Main), S("_Main2ndBlendMask", "r", UvKind.Main), S("_Main3rdBlendMask", "r", UvKind.Main),
            S("_AlphaMask", "r", UvKind.MainSt), S("_BumpMap", "n", UvKind.MainSt), S("_Bump2ndScaleMask", "r", UvKind.MainSt), S("_AnisotropyTangentMap", "n", UvKind.MainSt), S("_AnisotropyScaleMask", "r", UvKind.MainSt),
            S("_BacklightColorTex", "rgba", UvKind.MainSt), S("_ShadowStrengthMask", "rgba", UvKind.Main), S("_ShadowBorderMask", "rgb", UvKind.Main), S("_ShadowBlurMask", "rgb", UvKind.Main),
            S("_ShadowColorTex", "rgba", UvKind.Main), S("_Shadow2ndColorTex", "rgba", UvKind.Main), S("_Shadow3rdColorTex", "rgba", UvKind.Main), S("_RimShadeMask", "r", UvKind.Main),
            S("_SmoothnessTex", "r", UvKind.MainSt), S("_MetallicGlossMap", "r", UvKind.MainSt), S("_ReflectionColorTex", "rgba", UvKind.MainSt),
            S("_MatCapBlendMask", "rgb", UvKind.MainSt), S("_MatCapBumpMap", "n", UvKind.MainSt), S("_MatCap2ndBlendMask", "rgb", UvKind.MainSt), S("_MatCap2ndBumpMap", "n", UvKind.MainSt), S("_RimColorTex", "rgba", UvKind.MainSt),
            S("_EmissionBlendMask", "rgba", UvKind.MainSt), S("_Emission2ndBlendMask", "rgba", UvKind.MainSt), S("_GlitterColorTex", "rgba", UvKind.MainSt, "_GlitterColorTex_UVMode"),
            S("_EmissionMap", "rgba", UvKind.Own, "_EmissionMap_UVMode"), S("_Emission2ndMap", "rgba", UvKind.Own, "_Emission2ndMap_UVMode"),
            S("_OutlineTex", "rgba", UvKind.Own), S("_OutlineWidthMask", "r", UvKind.Main), S("_OutlineVectorTex", "n", UvKind.Main, "_OutlineVectorUVMode"),
            S("_ReceiveMaskTex", "r", UvKind.Own), S("_CastMaskTex", "r", UvKind.Own), S("_ShadowColorOverrideTexture", "rgb", UvKind.Own), S("_ShadowBiasMaskTexture", "b", UvKind.Own), S("_PCSSBakedMask", "rgb", UvKind.Own)
        };
        static Sheet S(string name, string read, UvKind uv, string mode = null) => new Sheet { Name = name, Read = read, Uv = uv, Mode = mode };
        /// <summary>True for the colors of the shadow when they are tables: the color of the surface says where they are read.</summary>
        static bool IsTable(Material m, string texture) => F(m, "_ShadowColorType") == 1 && (texture == "_ShadowColorTex" || texture == "_Shadow2ndColorTex" || texture == "_Shadow3rdColorTex");
        public override IEnumerable<Sheet> Sheets(Material m) => All.Where(s => !IsTable(m, s.Name));

        public override IEnumerable<Vector4> Elsewhere(Material m, string texture)
        {
            // in the editor this mask only has its own tiling. An upload leaves out the code for masks that move when no material needs it, and what is left also follows the main texture
            if (texture == "_EmissionBlendMask" || texture == "_Emission2ndBlendMask") yield return St(m, texture);
            // the outline goes by the tiling of its own texture
            if (texture == "_AlphaMask" && HasOutline(m) && m.HasProperty("_OutlineTex")) yield return Then(St(m, "_OutlineTex"), St(m, texture));
            // a gem ignores the tiling of this one
            if (texture == "_SmoothnessTex" && Is(m, "Gem") && m.HasProperty("_MainTex")) yield return St(m, "_MainTex");
        }

        static readonly HashSet<string> OwnSampler = new HashSet<string> { "_MainTex", "_Main2ndTex", "_Main3rdTex", "_EmissionMap", "_Emission2ndMap", "_OutlineTex", "_AudioLinkMask", "_CastMaskTex", "_ShadowBiasMaskTexture" };
        static readonly HashSet<string> Repeating = new HashSet<string>
        {
            "_ShadowStrengthMask", "_ShadowBorderMask", "_ShadowBlurMask", "_Bump2ndMap", "_ParallaxMap", "_OutlineWidthMask", "_OutlineVectorTex", "_FurLengthMask", "_FurVectorTex", "_MatCapTex", "_MatCap2ndTex", "_AudioLinkLocalMap"
        };
        public override string SamplerOf(Material m, string texture) => OwnSampler.Contains(texture) ? texture : Repeating.Contains(texture) ? null : "_MainTex";

        static readonly HashSet<string> NoUv = new HashSet<string>
        {
            "_DitherTex", "_MainGradationTex", "_ReflectionCubeTex", "_MatCapTex", "_MatCap2ndTex", "_EmissionGradTex", "_Emission2ndGradTex", "_GlitterShapeTex", "_AudioLinkLocalMap", "_PCSSDistanceGradient", "_EnvLightLevelTexture", "_IgnoreCookieTexture"
        };
        public override bool FollowsNoUv(Material m, string texture) => NoUv.Contains(texture) || IsTable(m, texture);

        public override IEnumerable<Reroute> Reroutes(Material m, ISet<string> animated)
        {
            foreach (var n in new[] { "_Main2ndTex", "_Main3rdTex", "_Bump2ndMap" })
                if (m.HasProperty(n) && !HasNoEffect(m, n, animated) && m.GetTexture(n) && F(m, n + "_UVMode") == 0) yield return new Reroute { Mode = n + "_UVMode" };
            // the sparkles are placed with the mesh UV
            if (!HasNoEffect(m, "_GlitterUVMode", animated) && m.HasProperty("_GlitterUVMode") && F(m, "_GlitterUVMode") == 0) yield return new Reroute { Mode = "_GlitterUVMode", Last = 1 };
        }

        public override bool UsesChannel(Material m, int channel, ISet<string> animated)
        {
            foreach (var n in new[] { "_Main2ndTex_UVMode", "_Main3rdTex_UVMode", "_Bump2ndMap_UVMode", "_EmissionMap_UVMode", "_Emission2ndMap_UVMode", "_GlitterColorTex_UVMode", "_GlitterUVMode", "_OutlineVectorUVMode" })
                if (m.HasProperty(n) && m.GetFloat(n) == channel && !HasNoEffect(m, n, animated)) return true;
            return channel == 1 && new[] { "_MatCapBlendUV1", "_MatCap2ndBlendUV1" }.Any(n => m.HasProperty(n) && !HasNoEffect(m, n, animated) && (Vector2)m.GetVector(n) != Vector2.zero);
        }

        static readonly Feature[] FeatureList =
        {
            Off("_UseBumpMap", ("_BumpMap", "n")), Off("_UseBump2ndMap", ("_Bump2ndScaleMask", "r")), Off("_UseMatCap", ("_MatCapBlendMask", "rgb")), Off("_UseMatCap2nd", ("_MatCap2ndBlendMask", "rgb")),
            Off("_UseReflection", ("_MetallicGlossMap", "r"), ("_ReflectionColorTex", "rgba")), Off("_UseRim", ("_RimColorTex", "rgba")), Off("_UseRimShade", ("_RimShadeMask", "r")), Off("_UseBacklight", ("_BacklightColorTex", "rgba")),
            Off("_UseEmission", ("_EmissionBlendMask", "rgba")), Off("_UseEmission2nd", ("_Emission2ndBlendMask", "rgba")), Off("_UseGlitter", ("_GlitterColorTex", "rgba")),
            OffUnless("_UseMain2ndTex", "_Main2ndTexAlphaMode", ("_Main2ndBlendMask", "r")), OffUnless("_UseMain3rdTex", "_Main3rdTexAlphaMode", ("_Main3rdBlendMask", "r"))
        };
        static Feature Off(string toggle, params (string, string)[] off) => new Feature { Toggle = toggle, Off = off };
        static Feature OffUnless(string toggle, string unless, params (string, string)[] off) => new Feature { Toggle = toggle, Unless = unless, Off = off };
        public override IReadOnlyList<Feature> Features => FeatureList;

        static readonly Blur[] BlurList =
        {
            B("_MatCapTex", "_MatCapLod", BlurKind.Level), B("_MatCap2ndTex", "_MatCap2ndLod", BlurKind.Level),
            B("_ShadowStrengthMask", "_ShadowStrengthMaskLOD", BlurKind.Width), B("_ShadowBorderMask", "_ShadowBorderMaskLOD", BlurKind.Width), B("_ShadowBlurMask", "_ShadowBlurMaskLOD", BlurKind.Width)
        };
        static Blur B(string texture, string setting, BlurKind kind) => new Blur { Texture = texture, Setting = setting, Kind = kind };
        public override IReadOnlyList<Blur> Blurs => BlurList;

        static readonly Factor[] FactorList =
        {
            X("_Color", "_MainTex", "rgba"), X("_MainTexHSVG", "_MainTex", "tone"), X("_BumpScale", "_BumpMap", "n"), X("_Bump2ndScale", "_Bump2ndScaleMask", "r"),
            X("_MatCapBlend", "_MatCapBlendMask", "rgb"), X("_MatCap2ndBlend", "_MatCap2ndBlendMask", "rgb"), X("_Smoothness", "_SmoothnessTex", "r"), X("_Metallic", "_MetallicGlossMap", "r"),
            X("_ReflectionColor", "_ReflectionColorTex", "rgba"), X("_BacklightColor", "_BacklightColorTex", "rgba"), X("_EmissionColor", "_EmissionMap", "rgba"), X("_EmissionBlend", "_EmissionBlendMask", "a"),
            X("_Emission2ndColor", "_Emission2ndMap", "rgba"), X("_Emission2ndBlend", "_Emission2ndBlendMask", "a"), X("_GlitterColor", "_GlitterColorTex", "rgba"),
            X("_OutlineColor", "_OutlineTex", "rgba"), X("_OutlineTexHSVG", "_OutlineTex", "tone"), X("_OutlineWidth", "_OutlineWidthMask", "r"),
            X("_ShadowBlur", "_ShadowBlurMask", "r"), X("_Shadow2ndBlur", "_ShadowBlurMask", "g"), X("_Shadow3rdBlur", "_ShadowBlurMask", "b"),
            X("_AlphaMaskScale", "_AlphaMask", "scale"), X("_AlphaMaskValue", "_AlphaMask", "add")
        };
        static Factor X(string value, string sheet, string channels) => new Factor { Value = value, Sheet = sheet, Channels = channels };
        public override IReadOnlyList<Factor> Factors => FactorList;

        public override float Strength(Material m, string texture)
        {
            switch (texture)
            {
                case "_MainTex": case "_OutlineTex":
                    var tone = m.HasProperty(texture + "HSVG") ? m.GetVector(texture + "HSVG") : Vector4.one;
                    return Mathf.Clamp(Mathf.Max(tone.y, tone.z), 1, 4);
                case "_BumpMap":
                    // smooth surfaces show a sharp picture of what is around them
                    var mirror = F(m, "_UseReflection") != 0 && F(m, "_ApplyReflection") != 0 ? Mathf.Pow(Mathf.Clamp01(F(m, "_Smoothness", 1)), 4) * Mathf.Clamp01(Mathf.Max(F(m, "_Metallic"), F(m, "_Reflectance"))) * 5 : 0;
                    return Scale(m, "_BumpScale") * Mathf.Max(mirror, Bend(m));
                case "_MatCapBumpMap": return 3 * Scale(m, "_MatCapBumpScale");
                case "_MatCap2ndBumpMap": return 3 * Scale(m, "_MatCap2ndBumpScale");
                // the last one moves the outline itself
                case "_AnisotropyTangentMap": case "_OutlineVectorTex": return 3;
                // it moves the strands of light
                case "_AnisotropyShiftNoiseMask": return Mathf.Clamp(3 * Mathf.Max(Mathf.Abs(F(m, "_AnisotropyShiftNoiseScale")), Mathf.Abs(F(m, "_Anisotropy2ndShiftNoiseScale"))), 1, 4);
                // it decides how wide a shine is, so it moves the border of it; the smoother the surface already is the further
                case "_SmoothnessTex":
                    if (!Shines(m)) return 1;
                    float smooth = Mathf.Clamp(F(m, "_Smoothness", 1), 0, .95f), at = IsSharp(m) ? Mathf.Clamp(F(m, "_SpecularBorder", .5f), .05f, .95f) : .5f;
                    return Mathf.Clamp(Light(m, "_ReflectionColor", false) * smooth / (1 - smooth) * 2 * at * -Mathf.Log(at) / (IsSharp(m) ? Mathf.Clamp(F(m, "_SpecularBlur"), .02f, 1) : 1), 1, 20);
                case "_Bump2ndMap": return Scale(m, "_Bump2ndScale") * Bend(m);
                // it moves the border of the shadow, and the sharper that is the more a small difference changes
                case "_ShadowBorderMask":
                    var shift = m.HasProperty("_ShadowAOShift") ? m.GetVector("_ShadowAOShift") : new Vector4(1, 0, 1, 0);
                    return Mathf.Clamp(Shade(m, F(m, "_ShadowPostAO") == 0) * Mathf.Max(1, Mathf.Max(Mathf.Abs(shift.x), Mathf.Abs(shift.z))), .5f, 8);
                case "_ShadowBlurMask": return Mathf.Clamp(Shade(m, false) * 2, .5f, 2);
                case "_ShadowStrengthMask": return F(m, "_ShadowMaskType") == 2 ? 4 : Mathf.Clamp(Shade(m, false), .5f, 1);
                case "_AlphaMask": return Scale(m, "_AlphaMaskScale");
                case "_EmissionMap": return Bright(m, "_EmissionColor");
                case "_Emission2ndMap": return Bright(m, "_Emission2ndColor");
                case "_Main2ndTex": return Bright(m, "_Color2nd");
                case "_Main3rdTex": return Bright(m, "_Color3rd");
                case "_EmissionBlendMask": return Bright(m, "_EmissionColor") * Plain(m, texture);
                case "_Emission2ndBlendMask": return Bright(m, "_Emission2ndColor") * Plain(m, texture);
                // these decide how much of a color or a light is added
                case "_Main2ndBlendMask": case "_Main3rdBlendMask": case "_MatCapBlendMask": case "_MatCap2ndBlendMask": case "_RimColorTex": case "_RimShadeMask": case "_ReflectionColorTex": case "_GlitterColorTex": case "_BacklightColorTex":
                    return Plain(m, texture);
                default: return 1;
            }
        }

        public override string MatcapMask(string texture) => texture == "_MatCap2ndTex" ? "_MatCap2ndBlendMask" : "_MatCapBlendMask";

        public override float NormalScale(Material m, string texture) => texture switch
        {
            "_BumpMap" => Scale(m, "_BumpScale"), "_Bump2ndMap" => Scale(m, "_Bump2ndScale"), "_MatCapBumpMap" => Scale(m, "_MatCapBumpScale"), "_MatCap2ndBumpMap" => Scale(m, "_MatCap2ndBumpScale"), _ => 1
        };

        static readonly string[] LightSettings =
        {
            "_UseShadow", "_Shadow", "_UseMatCap", "_MatCap", "_UseRim", "_Rim", "_UseReflection", "_Reflect", "_Smoothness", "_Metallic", "_ApplySpecular", "_Specular", "_ApplyReflection", "_UseBacklight", "_Backlight"
        };

        public override List<PokoRelief> Reliefs(Material m, string normal, ISet<string> animated, out float rest)
        {
            rest = 0;
            var own = normal == "_MatCapBumpMap" || normal == "_MatCap2ndBumpMap";
            // some bend what is behind them, and a menu can switch on a light that is off now
            if (!own && normal != "_BumpMap" && normal != "_Bump2ndMap" || Is(m, "Gem") || Is(m, "Refraction") || animated.Any(a => LightSettings.Any(l => a.StartsWith(l, StringComparison.Ordinal)))) return null;
            var scale = NormalScale(m, normal);
            var list = new List<PokoRelief>();
            float Of(string setting) => scale * Mathf.Clamp01(F(m, setting, 1));
            float Bright(string color) { if (!m.HasProperty(color)) return 0; var c = m.GetColor(color); return Mathf.Clamp01(c.a) * Mathf.Clamp(c.linear.maxColorComponent, 0, 2); }

            foreach (var n in new[] { "_MatCap", "_MatCap2nd" })
            {
                if (F(m, "_Use" + n.Substring(1)) == 0 || !m.HasProperty(n + "Tex") || !(m.GetTexture(n + "Tex") is Texture2D picture) || !picture || MatcapStrength(m, n + "Tex", normal) <= 0) continue;
                var mask = MatcapMask(n + "Tex");
                var known = m.HasProperty(mask) && !animated.Contains(mask) && St(m, mask) == St(m, normal) ? m.GetTexture(mask) as Texture2D : null;
                // only the other normal maps can be turned down for a matcap
                list.AddRange(PokoRelief.Matcap(own ? scale : Of(n + "NormalStrength"), picture, St(m, n + "Tex"), F(m, n + "Lod"), F(m, n + "Blend", 1) * Bright(n + "Color"), (int)F(m, n + "BlendMode", 1), known));
            }
            if (own) return list;

            if (F(m, "_UseShadow") != 0)
            {
                // a table gives every color a shade of its own
                if (F(m, "_ShadowColorType") == 1) return null;
                var strength = Mathf.Clamp01(F(m, "_ShadowStrength", 1));
                // where the mask for the blur is black the border is sharp
                var sharp = m.HasProperty("_ShadowBlurMask") && m.GetTexture("_ShadowBlurMask");
                // a shade makes the colors darker, so on black clothes there is not much of it
                var plain = F(m, "_UseMain2ndTex") == 0 && F(m, "_UseMain3rdTex") == 0 && F(m, "_MainGradationStrength") == 0 && St(m, "_MainTex") == St(m, normal)
                    && (!m.HasProperty("_MainTexHSVG") || m.GetVector("_MainTexHSVG") == new Vector4(0, 1, 1, 1)) && !animated.Any(a => a.StartsWith("_Main", StringComparison.Ordinal) || a.StartsWith("_Color", StringComparison.Ordinal));
                var under = plain ? m.GetTexture("_MainTex") as Texture2D : null;
                var tint = plain ? Least(m.GetColor("_Color").linear, Color.white) : Color.white;
                Texture2D Drawn(string n) => m.HasProperty(n + "ColorTex") ? m.GetTexture(n + "ColorTex") as Texture2D : null;
                var shades = new[] { "_Shadow", "_Shadow2nd", "_Shadow3rd" }.Where(n => m.HasProperty(n + "Color")).ToArray();
                // the main color without a shade. When a shade has a picture of its own it takes a look at some places to see how different they are
                var main = new[] { tint };
                if (shades.Any(n => Drawn(n))) { main = under ? Few(under).Select(c => c * tint).ToArray() : Enumerable.Repeat(tint, Places * Places).ToArray(); under = null; }
                var darker = Mathf.Clamp01(F(m, "_ShadowMainStrength"));
                var lit = main;
                foreach (var n in shades)
                {
                    var c = m.GetColor(n + "Color").linear;
                    var alpha = n == "_Shadow" ? 1 : Mathf.Clamp01(c.a);
                    var drawn = Drawn(n) ? Few(Drawn(n)) : null;
                    var dark = main.Select((color, i) =>
                    {
                        var shade = (drawn != null ? Color.Lerp(color, drawn[i], drawn[i].a) : color) * c;
                        shade = Least(Color.Lerp(shade, shade * (main.Length > 1 ? color : new Color(.3f, .3f, .3f)), darker), color);
                        return Color.Lerp(lit[i], Color.Lerp(color, shade, strength), alpha);
                    }).ToArray();
                    // the channel that changes the most, and nearly the worst one of these places
                    var steps = Enumerable.Range(0, main.Length * 3).Select(i => (lit: lit[i / 3][i % 3], dark: dark[i / 3][i % 3])).OrderBy(x => Mathf.Abs(Mathf.LinearToGammaSpace(x.lit) - Mathf.LinearToGammaSpace(x.dark))).ToArray();
                    var worst = steps[steps.Length - 1 - steps.Length / 50];
                    list.Add(PokoRelief.Shade(Of(n + "NormalStrength"), F(m, n + "Border", .5f), sharp ? 0 : F(m, n + "Blur", .1f), worst.lit, worst.dark, under));
                    lit = dark;
                }
            }
            if (F(m, "_UseRim") != 0) list.Add(PokoRelief.Rim(Of("_RimNormalStrength"), F(m, "_RimBorder", .5f), F(m, "_RimBlur", .65f), F(m, "_RimFresnelPower", 3.5f), .2f, Bright("_RimColor")));
            if (F(m, "_UseRimShade") != 0 && m.HasProperty("_RimShadeColor"))
            {
                var c = m.GetColor("_RimShadeColor");
                list.Add(PokoRelief.Rim(Of("_RimShadeNormalStrength"), F(m, "_RimShadeBorder", .5f), F(m, "_RimShadeBlur", 1), F(m, "_RimShadeFresnelPower", 1), 1, -c.a * (1 - Mathf.Min(c.linear.r, Mathf.Min(c.linear.g, c.linear.b)))));
            }
            // only seen against the light
            if (F(m, "_UseBacklight") != 0) list.Add(PokoRelief.Shade(Of("_BacklightNormalStrength"), F(m, "_BacklightBorder", .35f), F(m, "_BacklightBlur", .05f), .2f + Bright("_BacklightColor") * .3f, .2f));
            if (F(m, "_UseReflection") != 0)
            {
                var smooth = Mathf.Clamp01(F(m, "_Smoothness", 1));
                var roughness = Mathf.Max(.002f, (1 - smooth) * (1 - smooth));
                var metal = Mathf.Clamp01(F(m, "_Metallic"));
                if (F(m, "_ApplySpecular") != 0)
                {
                    // on hair it is a long line that can be sharp in one direction
                    if (F(m, "_UseAnisotropy") != 0) rest = Of("_SpecularNormalStrength") * Mathf.Clamp(Bright("_ReflectionColor") * 3, 0, 3);
                    else list.Add(IsSharp(m) ? PokoRelief.Shine(Of("_SpecularNormalStrength"), F(m, "_SpecularBorder", .5f), F(m, "_SpecularBlur"), 1 / roughness, Bright("_ReflectionColor"))
                        : PokoRelief.SoftShine(Of("_SpecularNormalStrength"), roughness, Bright("_ReflectionColor") * Mathf.Lerp(F(m, "_Reflectance", .04f), 1, metal)));
                }
                // smooth surfaces show a sharp picture of what is around them, and nobody knows what that is
                if (F(m, "_ApplyReflection") != 0) rest = Mathf.Max(rest, Of("_ReflectionNormalStrength") * Mathf.Pow(smooth, 4) * Mathf.Clamp01(Mathf.Max(metal, F(m, "_Reflectance"))) * 5);
            }
            return list;
        }

        static Color Least(Color a, Color b) => new Color(Mathf.Min(a.r, b.r), Mathf.Min(a.g, b.g), Mathf.Min(a.b, b.b), a.a);

        const int Places = 16;

        /// <summary>The colors of a picture in some places spread over it, black when it is too large to look at.</summary>
        static Color[] Few(Texture2D t)
        {
            var level = 0;
            while (level + 1 < t.mipmapCount && t.width >> level + 1 >= Places && t.height >> level + 1 >= Places) level++;
            int w = Math.Max(1, t.width >> level), h = Math.Max(1, t.height >> level);
            if ((long)w * h > 1 << 20) return Enumerable.Repeat(Color.black, Places * Places).ToArray();
            var px = PokoPixels.Decode(t, level);
            var srgb = PokoPixels.IsSrgb(t);
            return Enumerable.Range(0, Places * Places).Select(i =>
            {
                Color c = px[(i / Places * 2 + 1) * h / (2 * Places) * w + (i % Places * 2 + 1) * w / (2 * Places)];
                return srgb ? c.linear : c;
            }).ToArray();
        }

        public override float MatcapStrength(Material m, string texture, string normal)
        {
            var n = texture == "_MatCap2ndTex" ? "_MatCap2nd" : "_MatCap";
            // a matcap with a normal map of its own does not look at the other ones
            var own = normal == "_MatCapBumpMap" || normal == "_MatCap2ndBumpMap";
            if (own ? normal != n + "BumpMap" : F(m, n + "CustomNormal") != 0) return 0;
            var color = m.HasProperty(n + "Color") ? m.GetColor(n + "Color") : Color.white;
            return F(m, n + "Blend", 1) * (own ? 1 : F(m, n + "NormalStrength", 1)) * color.a * Mathf.Clamp(color.maxColorComponent, 0, 2);
        }

        /// <summary>How much the color changes when the light changes: the darkest shadow color, and with <paramref name="edge"/> also how sharp the border of the shadow is.</summary>
        static float Shade(Material m, bool edge)
        {
            if (F(m, "_UseShadow") == 0) return 0;
            var most = 0f;
            // where the mask for the blur is black the border is sharp
            var sharp = m.HasProperty("_ShadowBlurMask") && m.GetTexture("_ShadowBlurMask");
            foreach (var layer in new[] { "_Shadow", "_Shadow2nd", "_Shadow3rd" })
            {
                if (!m.HasProperty(layer + "Color")) continue;
                var c = m.GetColor(layer + "Color");
                var dark = (1 - Mathf.Clamp01(Mathf.Min(c.r, Mathf.Min(c.g, c.b)))) * (layer == "_Shadow" ? 1 : c.a);
                most = Mathf.Max(most, dark / (!edge ? 1 : sharp ? .05f : Mathf.Max(.05f, F(m, layer + "Blur", .1f))));
            }
            return most * Mathf.Clamp01(F(m, "_ShadowStrength", 1));
        }

        /// <summary>How much the color changes when the surface turns a little. The sharper the border of a light or a shadow is, the further it moves.</summary>
        static float Bend(Material m)
        {
            float Edge(string n, float border, float blur, float power, bool shine = false) => F(m, n + "NormalStrength", 1) * Steep(F(m, n + "Border", border), F(m, n + "Blur", blur), Mathf.Clamp(power, .1f, 50), shine);
            // light and shadow go from one side to the other within half a turn
            var most = Shade(m, true) * .5f;
            if (F(m, "_UseRim") != 0) most = Mathf.Max(most, Light(m, "_RimColor", false) * Edge("_Rim", .5f, .65f, F(m, "_RimFresnelPower", 3.5f)));
            if (F(m, "_UseRimShade") != 0) most = Mathf.Max(most, Light(m, "_RimShadeColor", true) * Edge("_RimShade", .5f, 1, F(m, "_RimShadeFresnelPower", 1)));
            // only seen against the light
            if (F(m, "_UseBacklight") != 0) most = Mathf.Max(most, Light(m, "_BacklightColor", false) * F(m, "_BacklightNormalStrength", 1) / Mathf.Clamp(F(m, "_BacklightBlur", .05f), .05f, 1) * .25f);
            if (Shines(m)) most = Mathf.Max(most, Light(m, "_ReflectionColor", false) * Edge("_Specular", .5f, IsSharp(m) ? 0 : 1, 1 / Mathf.Pow(1 - Mathf.Clamp(F(m, "_Smoothness", 1), 0, .85f), 2), true));
            // a drawn shine has a hard border, and in white it is seen best of all
            return Mathf.Clamp(most, 1, Shines(m) && IsSharp(m) && F(m, "_SpecularBlur") < .1f ? 5 : 3);
        }

        static bool Shines(Material m) => F(m, "_UseReflection") != 0 && F(m, "_ApplySpecular") != 0;
        static bool IsSharp(Material m) => F(m, "_SpecularToon") != 0;
        static float Light(Material m, string color, bool dark)
        {
            if (!m.HasProperty(color)) return 0;
            var c = m.GetColor(color);
            return c.a * (dark ? 1 - Mathf.Clamp01(Mathf.Min(c.r, Mathf.Min(c.g, c.b))) : Mathf.Clamp(c.maxColorComponent, 0, 2));
        }

        /// <summary>
        /// How much a light changes at most while the surface turns. Its brightness is a power of the angle, below the border it is cut off, and the blur says how soft that is.
        /// A shine is brightest where the surface looks at the light, a rim light where it looks to the side.
        /// </summary>
        static float Steep(float border, float blur, float power, bool shine)
        {
            float low = Mathf.Clamp01(border - blur * .5f), high = Mathf.Max(low + .05f, Mathf.Clamp01(border + blur * .5f)), last = 0, most = 0;
            const float turn = .03f;
            for (var i = 0; i * turn < Mathf.PI / 2; i++)
            {
                var cos = Mathf.Cos(i * turn);
                var now = Mathf.Clamp01((Mathf.Pow(shine ? cos : 1 - cos, power) - low) / (high - low));
                // what is seen from the side only covers little space
                if (i > 0) most = Mathf.Max(most, Mathf.Abs(now - last) / turn * (shine ? 1 : Mathf.Sqrt(cos)));
                last = now;
            }
            return most;
        }

        // Less and LessEqual only differ where the outline lies exactly in the surface, and there it faces away
        public override bool Alike(string property, float a, float b) => property == "_OutlineZTest" && (a == 2 || a == 4) && (b == 2 || b == 4);
    }

    /// <summary>
    /// Poiyomi Toon and Poiyomi Pro. Every texture has companions that say which UV it uses ("UV"), how it moves ("Pan")
    /// and whether it is broken up ("Stochastic"), so the rule is the same for all of them. The source tells which settings are cut away
    /// while an effect is off ("//ifex _Effect==0 ... //endex"); Poiyomi itself reads those marks when a material is locked.
    /// </summary>
    internal sealed class PokoPoiyomi : PokoShader
    {
        public override string Family => "Poiyomi";
        protected override bool Mixes(Material m) => false;
        static readonly HashSet<string> Repeating = new HashSet<string>
        {
            "_Matcap", "_Matcap2", "_Matcap3", "_Matcap4", "_DepthBulgeMask", "_Heightmask", "_LightDataSDFMap", "_LookAtMask", "_MetallicGlossMap", "_OutlineMask", "_PathingMap", "_PathingMaskMap", "_ReflectionColorTex",
            "_ShadowBorderMask", "_SmoothnessTex", "_UzumoreMask", "_VertexBasicsMask", "_VertexGlitchingMask", "_VertexGlitchMap", "_VertexManipulationHeightMask", "_DissolveDetailNoise", "_DissolveNoiseTexture"
        };
        public override string SamplerOf(Material m, string texture) => Repeating.Contains(texture) ? null : "_MainTex";

        static readonly Blur[] BlurList = new[] { "", "2", "3", "4" }.Select(n => new Blur { Texture = "_Matcap" + n, Setting = "_Matcap" + n + "Smoothness", Unless = "_Matcap" + n + "MaskSmoothnessApply", Kind = BlurKind.Share }).ToArray();
        public override IReadOnlyList<Blur> Blurs => BlurList;

        public override bool NeedsSize(Material m, string texture, ISet<string> animated)
        {
            if (base.NeedsSize(m, texture, animated)) return true;
            bool On(string p) => F(m, p) != 0 || IsAnimated(m, p, animated);
            // drawn as squares, letters with sharp edges, and pictures that get the shape of their texture
            if (texture == "_MainTex") return On("_MainPixelMode");
            if (texture == "_GlitterTexture") return On("_GlitterTexturePixelMode");
            if (texture == "_TextGlyphs") return true;
            return texture.StartsWith("_DecalTexture", StringComparison.Ordinal) && On("_Decal" + (texture.Length > 13 ? texture.Substring(13) : "0") + "AspectRatioMode");
        }

        static readonly string[] Special = { "fur", "grab", "refraction", "fake shadow", "world", "two pass" };
        // read with the view direction, a gradient position or the screen
        static readonly string[] NoUvParts = { "ramp", "gradation", "gradient", "cubemap", "skinlut", "ltc", "dfg", "noisetexture3d", "ditheringnoise", "bluenoise", "envlightleveltexture", "ignorecookietexture" };
        // these have a UV choice like other textures, but are drawn at one place of the UV, mirrored or shifted
        static readonly string[] Placed = { "_DecalTexture", "_FlipbookTexArray", "_SDFShadingTexture", "_VideoPixelTexture", "_ParallaxInternalMap" };
        // switches of effects that change the UV, read a texture along another direction or blur it
        static readonly string[] Moving =
        {
            "_EnableParallax", "_PoiParallax", "_EnableDistortion", "_UVDistortionEnabled", "_EnableUDIMDiscardOptions", "_EnableDissolve", "_VideoEffectsEnable", "_RimUseMainTexUV", "_Rim2UseMainTexUV", "_UVSettingsShiftBackfaceUV",
            "_AudioLinkDebugEnabled", "_BWClothUV", "_LightDataSDFMapLOD", "_SkinDiffuseSoftnessEnabled", "_EmissionCenterOutEnabled", "_EmissionCenterOutEnabled1", "_EmissionCenterOutEnabled2", "_EmissionCenterOutEnabled3",
            "_GlobalMaskTexture0Split", "_GlobalMaskTexture1Split", "_GlobalMaskTexture2Split", "_GlobalMaskTexture3Split", "_UVSettingsAngle0", "_UVSettingsRotate0"
        };

        /// <summary>A part of the shader that does nothing while its condition is true.</summary>
        sealed class Block
        {
            static readonly Regex Still = new Regex(@"^isNotAnimated\(\s*(\w+)\s*\)$"), Test = new Regex(@"^(\w+)\s*(==|!=|<=|>=|<|>)\s*(-?\d+(?:\.\d+)?)$");
            readonly List<(string name, string sign, float value)> _tests = new List<(string, string, float)>();
            readonly HashSet<string> _names = new HashSet<string>();

            public Block(string condition)
            {
                foreach (var text in condition.Split(new[] { "&&" }, StringSplitOptions.None).Select(x => x.Trim()))
                {
                    var still = Still.Match(text);
                    if (still.Success) { _names.Add(still.Groups[1].Value); continue; }
                    var test = Test.Match(text);
                    // a condition this tool can not read counts as never true
                    if (!test.Success) { _tests.Clear(); return; }
                    _names.Add(test.Groups[1].Value);
                    _tests.Add((test.Groups[1].Value, test.Groups[2].Value, float.Parse(test.Groups[3].Value, CultureInfo.InvariantCulture)));
                }
            }

            /// <summary>The switch of an effect stands inside its own block, but it does have an effect.</summary>
            public bool Mentions(string property) => _names.Contains(property);

            public bool IsOff(Material m, ISet<string> animated)
            {
                if (_tests.Count == 0) return false;
                foreach (var (name, sign, value) in _tests)
                {
                    if (!m.HasProperty(name)) return false;
                    var v = F(m, name);
                    if (!(sign == "==" ? v == value : sign == "!=" ? v != value : sign == "<=" ? v <= value : sign == ">=" ? v >= value : sign == "<" ? v < value : v > value)) return false;
                }
                return _names.All(n => !IsAnimated(m, n, animated));
            }
        }

        /// <summary>What does not depend on the material.</summary>
        sealed class Source
        {
            public readonly Dictionary<string, Block[]> Blocks = new Dictionary<string, Block[]>();
            /// <summary>Settings that choose a UV, with the names of their values.</summary>
            public readonly Dictionary<string, Dictionary<int, string>> Choices = new Dictionary<string, Dictionary<int, string>>();
            /// <summary>False when the blocks are only known from the sections of the inspector (older versions).</summary>
            public bool Exact;
        }

        static readonly Dictionary<Shader, Source> Sources = new Dictionary<Shader, Source>();
        static readonly Regex Property = new Regex(@"([A-Za-z_]\w*)\s*\(\s*"""), Section = new Regex(@"reference_property:\s*(\w+)");

        static Source Read(Shader shader)
        {
            if (Sources.TryGetValue(shader, out var s)) return s;
            Sources[shader] = s = new Source();
            for (var i = 0; i < shader.GetPropertyCount(); i++)
                foreach (var a in shader.GetPropertyAttributes(i))
                {
                    var open = a.IndexOf('(');
                    if (open < 0 || a.IndexOf("UV0", StringComparison.Ordinal) < 0) continue;
                    var words = a.Substring(open + 1).TrimEnd(')').Split(',').Select(x => x.Trim()).ToArray();
                    var names = new Dictionary<int, string>();
                    for (var w = 0; w + 1 < words.Length; w += 2) if (int.TryParse(words[w + 1], out var v)) names[v] = words[w];
                    s.Choices[shader.GetPropertyName(i)] = names;
                }
            var path = AssetDatabase.GetAssetPath(shader);
            if (File.Exists(path)) ReadMarks(s, File.ReadLines(path));
            s.Exact = s.Blocks.Count > 0;
            if (!s.Exact) ReadSections(s, shader);
            return s;
        }

        static void ReadMarks(Source s, IEnumerable<string> lines)
        {
            var open = new List<Block>();
            foreach (var line in lines)
            {
                var text = line.Trim();
                if (text.StartsWith("SubShader", StringComparison.Ordinal)) return;
                if (text.StartsWith("//ifex", StringComparison.Ordinal)) { open.Add(new Block(text.Substring(6))); continue; }
                if (text.StartsWith("//endex", StringComparison.Ordinal)) { if (open.Count > 0) open.RemoveAt(open.Count - 1); continue; }
                if (open.Count == 0 || text.StartsWith("//", StringComparison.Ordinal)) continue;
                var p = Property.Match(text);
                if (p.Success) s.Blocks[p.Groups[1].Value] = open.ToArray();
            }
        }

        static void ReadSections(Source s, Shader shader)
        {
            var open = new List<Block>();
            for (var i = 0; i < shader.GetPropertyCount(); i++)
            {
                var n = shader.GetPropertyName(i);
                if (n.StartsWith("m_start_", StringComparison.Ordinal))
                {
                    var toggle = Section.Match(shader.GetPropertyDescription(i));
                    open.Add(new Block(toggle.Success ? toggle.Groups[1].Value + "==0" : ""));
                }
                else if (n.StartsWith("m_end_", StringComparison.Ordinal)) { if (open.Count > 0) open.RemoveAt(open.Count - 1); }
                else if (open.Count > 0) s.Blocks[n] = open.ToArray();
            }
        }

        public override void Forget() { Sources.Clear(); AllTags.Clear(); }

        // Poiyomi stores in tags which settings stay animated after locking
        static bool IsAnimated(Material m, string p, ISet<string> animated) => animated != null && animated.Contains(p) || m.GetTag(p + "Animated", false, "").Length > 0;

        static bool IsOff(Source s, Material m, string p, ISet<string> animated) => s.Blocks.TryGetValue(p, out var blocks) && blocks.Any(b => !b.Mentions(p) && b.IsOff(m, animated));

        // ---------------------------------------------------------------- UV

        enum From { First, Elsewhere, Mixed }

        static readonly string[] ElsewhereNames = { "uv1", "uv2", "uv3", "pano", "world", "local", "matcap", "screen", "depth" };

        /// <summary>Which UV a setting chooses. Mixed ones are calculated from the first UV of the mesh.</summary>
        static From Chosen(Source s, Material m, string choice)
        {
            var v = Mathf.RoundToInt(F(m, choice));
            if (!s.Choices.TryGetValue(choice, out var names) || !names.TryGetValue(v, out var name)) return v == 0 ? From.First : v <= 5 || v >= 8 && v <= 10 ? From.Elsewhere : From.Mixed;
            return name == "UV0" ? From.First : !Has(name, "distort") && !Has(name, "polar") && ElsewhereNames.Any(x => Has(name, x)) ? From.Elsewhere : From.Mixed;
        }

        /// <summary>The setting of a texture with this ending, for example _MainTex and "Pan". The second copy of an effect has its number behind the ending.</summary>
        static string Setting(Material m, string texture, string ending)
        {
            if (m.HasProperty(texture + ending)) return texture + ending;
            if (m.HasProperty(texture + "_" + ending)) return texture + "_" + ending;
            var cut = texture.EndsWith("__1", StringComparison.Ordinal) ? texture.Length - 3 : char.IsDigit(texture[texture.Length - 1]) ? texture.Length - 1 : texture.Length;
            var n = texture.Substring(0, cut) + ending + texture.Substring(cut);
            return m.HasProperty(n) ? n : null;
        }

        public override bool CanChange(Material m) => !m.shader.name.StartsWith("Hidden/Locked", StringComparison.Ordinal);
        public override string WhyNotPack(Material m, ISet<string> animated) =>
            !CanChange(m) ? "why.locked" : Special.Any(p => Has(m.shader.name, p)) ? "why.shaderSpecial" : NeedsUv(m, animated) != null ? "why.uvEffect" : null;

        // these only hide parts of the surface, and the textures on the rest stay where they are
        static readonly string[] Hiding = { "_EnableDissolve", "_EnableUDIMDiscardOptions" };
        // each of these is only read for the pattern of its own effect, and the textures have other choices
        static readonly HashSet<string> Patterns = new HashSet<string>
        {
            "_UDIMDiscardUV", "_UDIMFaceDiscardUV", "_UVTileDissolveUV", "_GlitterUV", "_ALDecalUV", "_ALVolumeColorUV", "_TextFPSUV", "_TextPositionUV", "_TextTimeUV", "_TextUTCTimeUV", "_TextNumericUV", "_TruchetUV"
        };
        static readonly string[] UvSettings = { "_UVSettingsTiling0", "_UVSettingsOffset0", "_UVSettingsPan0" };

        /// <summary>A locked material keeps the settings of the effects that are on. One that stays animated can have another name there, then only its tag is left.</summary>
        public override bool MovesUv(Material m, ISet<string> animated) => !CanChange(m) && Moving.Except(Hiding).Concat(UvSettings).Any(p => !m.HasProperty(p) && IsAnimated(m, p, null)) || NeedsUv(m, animated, true) != null;

        static bool Dissolves(Source s, Material m, ISet<string> animated) => (F(m, "_EnableDissolve") != 0 || IsAnimated(m, "_EnableDissolve", animated)) && !IsOff(s, m, "_EnableDissolve", animated);
        // a small error in the noise moves the hard border of a dissolve
        public override bool IsElsewhere(Material m, Sheet sheet, ISet<string> animated) => base.IsElsewhere(m, sheet, animated) || sheet.Name.StartsWith("_Dissolve", StringComparison.Ordinal) && Dissolves(Read(m.shader), m, animated);

        /// <summary>The first effect that needs the UV as it is, or null.</summary>
        /// <param name="moved">Only those that move the textures of the surface.</param>
        string NeedsUv(Material m, ISet<string> animated, bool moved = false)
        {
            var s = Read(m.shader);
            foreach (var p in moved ? Moving.Except(Hiding) : Moving) if (m.HasProperty(p) && (F(m, p) != 0 || IsAnimated(m, p, animated)) && !IsOff(s, m, p, animated)) return p;
            // a mask for the whole material becomes a part of that hard border
            if (moved && Dissolves(s, m, animated) && (F(m, "_DissolveMaskGlobalMask") != 0 || IsAnimated(m, "_DissolveMaskGlobalMask", animated))) return "_DissolveMaskGlobalMask";
            if (m.HasProperty("_UVSettingsTiling0") && ((Vector2)m.GetVector("_UVSettingsTiling0") != Vector2.one || (Vector2)m.GetVector("_UVSettingsOffset0") != Vector2.zero || (Vector2)m.GetVector("_UVSettingsPan0") != Vector2.zero
                || UvSettings.Any(p => IsAnimated(m, p, animated)))) return "_UVSettingsTiling0";
            // a picture that stands still now can be moved by an animation
            foreach (var t in Sheets(m).Select(x => x.Name).Where(n => m.GetTexture(n) && !IsOff(s, m, n, animated)))
                foreach (var ending in new[] { "Pan", "Stochastic" })
                    if (Setting(m, t, ending) is string p && IsAnimated(m, p, animated)) return p;
            var textures = new HashSet<string>(m.GetTexturePropertyNames().Where(t => !Placed.Any(p => t.StartsWith(p, StringComparison.Ordinal))).Select(t => Setting(m, t, "UV")).Where(c => c != null));
            foreach (var choice in s.Choices.Keys)
                if (!textures.Contains(choice) && !(moved && Patterns.Contains(choice)) && m.HasProperty(choice) && !IsOff(s, m, choice, animated) && Counts(m, choice) && (Chosen(s, m, choice) != From.Elsewhere || IsAnimated(m, choice, animated))) return choice;
            return null;
        }

        /// <summary>Some choices only matter together with another setting.</summary>
        static bool Counts(Material m, string choice)
        {
            switch (choice)
            {
                // seen only through textures that choose this UV
                case "_PolarUV": case "_DistortionUvToDistort": return false;
                case "_ToonRampUVSelector": return F(m, "_ToonRampCount", 1) > 1;
                case "_PoiPBRGlintUV": return F(m, "_PoiPBRGlints") != 0;
                case "_MochieMetallicMasksUV": return F(m, "_PBRSplitMaskSample") != 0;
                case "_MatcapUVToBlend": return Blends(m, "_MatCapBlendUV1");
                case "_Matcap2UVToBlend": return Blends(m, "_MatCap2ndBlendUV1");
                case "_Matcap3UVToBlend": return Blends(m, "_MatCap3rdBlendUV1");
                case "_Matcap4UVToBlend": return Blends(m, "_MatCap4thBlendUV1");
                default: return true;
            }
        }

        static bool Blends(Material m, string p) => m.HasProperty(p) && (Vector2)m.GetVector(p) != Vector2.zero;

        public override IEnumerable<Sheet> Sheets(Material m)
        {
            var s = Read(m.shader);
            foreach (var n in m.GetTexturePropertyNames())
            {
                if (!m.HasProperty(n) || NoUvParts.Any(p => Has(n, p)) || Placed.Any(p => n.StartsWith(p, StringComparison.Ordinal))) continue;
                var choice = Setting(m, n, "UV");
                if (choice == null ? n != "_MainTex" : Chosen(s, m, choice) != From.First) continue;
                if (Setting(m, n, "Stochastic") is string mix && F(m, mix) != 0 || Setting(m, n, "Pan") is string pan && (Vector2)m.GetVector(pan) != Vector2.zero) continue;
                var i = m.shader.FindPropertyIndex(n);
                yield return new Sheet { Name = n, Read = i >= 0 && m.shader.GetPropertyTextureDefaultName(i) == "bump" ? "n" : "rgba", Uv = UvKind.Own };
            }
        }

        // a matcap texture has no UV choice of its own
        public override bool FollowsNoUv(Material m, string texture) =>
            NoUvParts.Any(p => Has(texture, p)) || (Setting(m, texture, "UV") is string choice ? Chosen(Read(m.shader), m, choice) == From.Elsewhere : Has(texture, "matcap"));

        public override bool UsesChannel(Material m, int channel, ISet<string> animated)
        {
            var s = Read(m.shader);
            return s.Choices.Keys.Any(c => m.HasProperty(c) && !IsOff(s, m, c, animated) && Mathf.RoundToInt(F(m, c)) == channel);
        }

        // ---------------------------------------------------------------- settings

        public override bool SameTags(Material a, Material b) => Tags(a) == Tags(b);

        // every pair of materials is compared, and nothing changes the tags meanwhile
        static readonly Dictionary<Material, string> AllTags = new Dictionary<Material, string>();

        static string Tags(Material m)
        {
            if (AllTags.TryGetValue(m, out var known)) return known;
            using (var so = new SerializedObject(m))
            {
                var map = so.FindProperty("stringTagMap");
                var tags = new List<string>();
                for (var i = 0; map != null && i < map.arraySize; i++)
                {
                    var e = map.GetArrayElementAtIndex(i);
                    var name = e.FindPropertyRelative("first").stringValue;
                    var value = e.FindPropertyRelative("second").stringValue;
                    if (value.Length > 0 && name.EndsWith("Animated", StringComparison.Ordinal)) tags.Add(name + "=" + value);
                }
                tags.Sort(StringComparer.Ordinal);
                return AllTags[m] = string.Join(";", tags);
            }
        }

        public override float Strength(Material m, string texture)
        {
            if (texture == "_BumpMap") return Scale(m, "_BumpScale");
            if (!texture.StartsWith("_EmissionMap", StringComparison.Ordinal)) return 1;
            var number = texture.Substring(12);
            return Bright(m, "_EmissionColor" + number, Mathf.Max(1, F(m, "_EmissionStrength" + number, 1)));
        }

        // rendering mode 1 is cutout
        public override float Cutoff(Material m, string sheet, ISet<string> animated)
        {
            bool Moves(params string[] settings) => animated != null && settings.Any(p => IsAnimated(m, p, animated));
            bool On(string p) => F(m, p) != 0 || Moves(p);
            if (sheet != "_MainTex" || F(m, "_Mode") != 1) return -1;
            // a dither and the samples of a pixel show every alpha as a share of the surface, unless it gets a sharp border first
            if (On("_AlphaDithering") || On("_AlphaToCoverage") && (F(m, "_AlphaSharpenedA2C") == 0 || Moves("_AlphaSharpenedA2C"))) return -1;
            if (Moves("_AlphaMod", "_Cutoff") || On("_MainAlphaMaskMode") && Moves("_MainAlphaMaskMode", "_AlphaMaskValue", "_AlphaMaskBlendStrength", "_AlphaMaskInvert") || AlphaMoves(m, "_Color", animated)) return -1;
            return Limit((F(m, "_Cutoff", -1) - F(m, "_AlphaMod")) / Mathf.Max(.01f, Alpha(m, "_Color")));
        }

        static readonly Factor[] Tint = { new Factor { Value = "_Color", Sheet = "_MainTex", Channels = "rgba" } };
        public override IReadOnlyList<Factor> Factors => Tint;

        // headlines, buttons and notes of the inspector
        static readonly string[] Labels = { "m_", "s_start_", "s_end_", "g_start_", "g_end_", "footer_", "shader_", "_ForgotToLock" };

        public override bool HasNoEffect(Material m, string p, ISet<string> animated = null)
        {
            if (Labels.Any(l => p.StartsWith(l, StringComparison.Ordinal))) return true;
            var s = Read(m.shader);
            return s.Exact && IsOff(s, m, p, animated);
        }
    }

    /// <summary>NonToon by lilxyzw. Base texture, shared mask, normal map and detail mask share the first UV without tiling.</summary>
    internal sealed class PokoNonToon : PokoShader
    {
        public override string Family => "NonToon";
        protected override bool Mixes(Material m) => false;
        public override string MainTexture => "_BaseTexture";
        public override bool MainHasTiling => false;
        public override string SamplerOf(Material m, string texture) => "_BaseTexture";

        public override string WhyNotPack(Material m, ISet<string> animated) => Has(m.shader.name, "fur") ? "why.shaderSpecial" : null;
        public override bool UsesAlpha(Material m, string sheet) => sheet != "_BaseTexture" || F(m, "_RenderingMode", 1) != 0;
        public override float Cutoff(Material m, string sheet, ISet<string> animated) => sheet == "_BaseTexture" && F(m, "_RenderingMode", 1) == 1 && !Has(animated, "_Cutoff") ? Limit(F(m, "_Cutoff", -1)) : -1;

        // modules put their own name in front of their settings, so these are found by their ending
        static readonly string[] BySuffix = { "_ReceiveMaskTex", "_CastMaskTex", "_ShadowColorOverrideTexture", "_ShadowBiasMaskTexture", "_PCSSBakedMask" };
        static readonly string[] NoUvParts = { "MatCap", "Gradient", "Dither", "EnvLightLevelTexture", "IgnoreCookieTexture" };

        public override IEnumerable<Sheet> Sheets(Material m)
        {
            foreach (var n in m.GetTexturePropertyNames())
            {
                if (n == "_NormalMap") yield return new Sheet { Name = n, Read = F(m, "_NormalMapWithRoughness") != 0 ? "rgba" : "n", Uv = UvKind.Main };
                else if (n == "_BaseTexture" || n == "_SharedMask" || n.EndsWith("_DetailMask", StringComparison.Ordinal) || BySuffix.Any(s => n.EndsWith(s, StringComparison.Ordinal))) yield return new Sheet { Name = n, Read = "rgba", Uv = UvKind.Main };
            }
        }

        public override IEnumerable<Reroute> Reroutes(Material m, ISet<string> animated)
        {
            foreach (var n in Details(m)) if (F(m, n.uv) == 0) yield return new Reroute { Mode = n.uv };
        }

        public override bool UsesChannel(Material m, int channel, ISet<string> animated) => Details(m).Any(n => F(m, n.uv) == channel);

        static IEnumerable<(string uv, string)> Details(Material m)
        {
            var seen = new HashSet<string>();
            foreach (var n in m.GetTexturePropertyNames())
            {
                var at = n.LastIndexOf("_Detail", StringComparison.Ordinal);
                if (at < 0 || !m.GetTexture(n) || at + 7 >= n.Length || !char.IsDigit(n[at + 7])) continue;
                var uv = n.Substring(0, at + 8) + "UV";
                if (m.HasProperty(uv) && seen.Add(uv)) yield return (uv, n);
            }
        }

        public override bool FollowsNoUv(Material m, string texture) => NoUvParts.Any(p => Has(texture, p)) || Details(m).Any(d => texture.StartsWith(d.uv.Substring(0, d.uv.Length - 2), StringComparison.Ordinal));
    }
}
