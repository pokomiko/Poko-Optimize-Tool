using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>Colors, icons and small controls, shared by the window and the inspector.</summary>
    internal static class PokoStyle
    {
        internal enum Look { Primary, Normal, Quiet, Remove }

        public static readonly Color Blue = new Color(.30f, .60f, 1), Teal = new Color(.18f, .77f, .71f), Pink = new Color(1, .36f, .54f), Orange = new Color(1, .71f, .28f),
            Purple = new Color(.61f, .48f, 1), Green = new Color(.36f, .81f, .53f), Red = new Color(1, .38f, .34f), Yellow = new Color(1, .80f, .25f), Grey = new Color(.55f, .57f, .60f);

        /// <summary>The light pastel blue of the buttons, and the dark letters on it.</summary>
        public static readonly Color Pastel = new Color(.66f, .85f, .98f), OnPastel = new Color(.07f, .20f, .34f);

        static bool Dark => EditorGUIUtility.isProSkin;
        static Color G(float dark, float light) { var v = Dark ? dark : light; return new Color(v, v, v); }
        public static Color CardBack => G(.255f, .87f);
        public static Color CardEdge => G(.14f, .62f);
        public static Color Inset => G(.205f, .82f);
        public static Color HeroBack => Dark ? new Color(.17f, .17f, .18f) : new Color(.93f, .93f, .94f);
        public static Color Line => G(.19f, .75f);
        public static Color TipBack => G(.13f, .97f);
        public static Color TextColor => G(.86f, .08f);
        public static Color Dim => Dark ? new Color(1, 1, 1, .64f) : new Color(0, 0, 0, .66f);
        static Color Hover => Dark ? new Color(1, 1, 1, .045f) : new Color(0, 0, 0, .045f);
        /// <summary>Strong enough to be read as text on the current skin.</summary>
        public static Color Ink(Color accent) => Dark ? Color.Lerp(accent, Color.white, .25f) : Color.Lerp(accent, Color.black, .45f);
        public static Color A(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        // ---------------------------------------------------------------- text styles

        static readonly Dictionary<string, GUIStyle> Styles = new Dictionary<string, GUIStyle>();
        static bool _madeForDark;
        static PokoLanguage _madeFor;
        static int _extra;

        static GUIStyle Style(string name, Func<GUIStyle> make)
        {
            var language = PokoText.Language;
            if (_madeForDark != Dark || _madeFor != language)
            {
                Styles.Clear(); Shorts.Clear(); PokoThai.Forget(); _madeForDark = Dark; _madeFor = language;
                // the letters of the normal Thai font are drawn smaller than others at the same size
                _extra = language == PokoLanguage.Thai && !Own(language, false, out _) ? 1 : 0;
            }
            if (!Styles.TryGetValue(name, out var s)) Styles[name] = s = make();
            return s;
        }

        static readonly Dictionary<PokoLanguage, Font> Fonts = new Dictionary<PokoLanguage, Font>();

        /// <summary>The friendly round fonts that come with the tool (SIL Open Font License), normal and bold.</summary>
        static readonly Dictionary<PokoLanguage, (string normal, string bold)> Files = new Dictionary<PokoLanguage, (string, string)>
        {
            [PokoLanguage.English] = ("Mitr-Regular.ttf", "Mitr-SemiBold.ttf"),
            [PokoLanguage.Thai] = ("Mitr-Regular.ttf", "Mitr-SemiBold.ttf"),
            [PokoLanguage.Japanese] = ("MPLUSRounded1c-Medium.ttf", "MPLUSRounded1c-Bold.ttf"),
            [PokoLanguage.Korean] = ("Jua-Regular.ttf", "Jua-Regular.ttf"),
            // ZCOOL KuaiLe with the English letters of Mitr, in one file: a font that borrows letters makes Unity 6 write errors to the console
            [PokoLanguage.Chinese] = ("PokoChinese-Regular.ttf", "PokoChinese-SemiBold.ttf"),
            // the same files: the letters of Traditional Chinese that ZCOOL KuaiLe does not have come from M PLUS Rounded 1c
            [PokoLanguage.ChineseTraditional] = ("PokoChinese-Regular.ttf", "PokoChinese-SemiBold.ttf")
        };
        static readonly Dictionary<string, Font> Loaded = new Dictionary<string, Font>();

        /// <summary>The font for a language, or null for the normal font of the editor.</summary>
        /// <param name="ready">True when the letters of the font are as bold as they should be.</param>
        static Font Own(PokoLanguage language, bool bold, out bool ready)
        {
            ready = false;
            if (!Files.TryGetValue(language, out var files)) return SystemFont(language);
            var file = bold ? files.bold : files.normal;
            if (!Loaded.TryGetValue(file, out var font) || !font) Loaded[file] = font = Asset<Font>("Editor/UI/Fonts/" + file);
            ready = font;
            return font ? font : SystemFont(language);
        }

        /// <summary>
        /// The font of the system for languages with very many letters. Unity 6 would fall back to the same one, but then it writes an error
        /// to the console each time the texture of the font is full. Null means that the normal font of the editor is used.
        /// </summary>
        static Font SystemFont(PokoLanguage language)
        {
#if UNITY_6000_0_OR_NEWER && UNITY_EDITOR_WIN
            var name = language == PokoLanguage.Japanese ? "Yu Gothic UI" : language == PokoLanguage.Korean ? "Malgun Gothic" : language == PokoLanguage.Chinese ? "Microsoft YaHei UI" : language == PokoLanguage.ChineseTraditional ? "Microsoft JhengHei UI" : null;
            if (name == null) return null;
            if (Fonts.TryGetValue(language, out var font)) return font;
            if (Fonts.Count == 0) AssemblyReloadEvents.beforeAssemblyReload += () => { foreach (var f in Fonts.Values) if (f) UnityEngine.Object.DestroyImmediate(f); };
            font = Font.GetOSInstalledFontNames().Contains(name) ? Font.CreateDynamicFontFromOSFont(name, 12) : null;
            if (font) font.hideFlags = HideFlags.HideAndDontSave;
            return Fonts[language] = font;
#else
            return null;
#endif
        }

        static GUIStyle Label(string name, int size, FontStyle font, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false, bool clip = true) => Style(name, () =>
        {
            var s = new GUIStyle(EditorStyles.label) { fontSize = size < 14 ? size + _extra : size, fontStyle = font, alignment = anchor, wordWrap = wrap, clipping = clip ? TextClipping.Clip : TextClipping.Overflow, richText = false, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            foreach (var state in new[] { s.normal, s.hover, s.active, s.focused, s.onNormal, s.onHover, s.onActive, s.onFocused }) state.textColor = color;
            var own = Own(PokoText.Language, font == FontStyle.Bold, out var ready);
            if (own) s.font = own;
            if (ready) s.fontStyle = FontStyle.Normal;
            return s;
        });

        public static GUIStyle Hero => Label("hero", 19, FontStyle.Bold, TextColor);
        public static GUIStyle HeroSub => Label("heroSub", 11, FontStyle.Normal, Dim);
        public static GUIStyle Title => Label("title", 13, FontStyle.Bold, TextColor);
        public static GUIStyle Name => Label("name", 12, FontStyle.Normal, TextColor);
        public static GUIStyle NameBold => Label("nameBold", 12, FontStyle.Bold, TextColor);
        public static GUIStyle NameWrap => Label("nameWrap", 12, FontStyle.Normal, TextColor, TextAnchor.UpperLeft, true);
        public static GUIStyle Small => Label("small", 11, FontStyle.Normal, Dim);
        public static GUIStyle SmallRight => Label("smallRight", 11, FontStyle.Normal, Dim, TextAnchor.MiddleRight);
        public static GUIStyle SmallWrap => Label("smallWrap", 11, FontStyle.Normal, Dim, TextAnchor.UpperLeft, true);
        public static GUIStyle SmallCenter => Label("smallCenter", 11, FontStyle.Normal, Dim, TextAnchor.MiddleCenter, true);
        public static GUIStyle Tiny => Label("tiny", 10, FontStyle.Normal, Dim);
        public static GUIStyle TinyCenter => Label("tinyCenter", 10, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        public static GUIStyle RankName => Label("rankName", 10, FontStyle.Normal, Dim, TextAnchor.MiddleCenter);
        public static GUIStyle NameBoldWrap => Label("nameBoldWrap", 12, FontStyle.Bold, TextColor, TextAnchor.UpperLeft, true);
        public static GUIStyle NameCenter => Label("nameCenter", 12, FontStyle.Bold, TextColor, TextAnchor.MiddleCenter);
        public static GUIStyle SmallWrapMiddle => Label("smallWrapMiddle", 11, FontStyle.Normal, Dim, TextAnchor.MiddleLeft, true);
        public static GUIStyle NumberPlain => Label("numberPlain", 14, FontStyle.Normal, TextColor, TextAnchor.MiddleCenter);
        public static GUIStyle Number => Label("number", 16, FontStyle.Bold, TextColor);
        public static GUIStyle NumberRight => Label("numberRight", 12, FontStyle.Bold, TextColor, TextAnchor.MiddleRight);
        public static GUIStyle Mono => Label("mono", 11, FontStyle.Normal, TextColor);
        static GUIStyle Center => Label("center", 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        static GUIStyle Chip => Label("chip", 10, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        public static GUIStyle Card => Style("card", () => new GUIStyle { margin = new RectOffset(6, 6, 0, 6), padding = new RectOffset(4, 0, 0, 0) });
        public static GUIStyle Body => Style("body", () => new GUIStyle { padding = new RectOffset(10, 10, 8, 10) });
        public static GUIStyle Fold => Style("fold", () => new GUIStyle { padding = new RectOffset(6, 0, 2, 6) });
        public static GUIStyle Tray => Style("tray", () => new GUIStyle { padding = new RectOffset(6, 6, 2, 2) });
        public static GUIStyle TipHead => Label("tipHead", 12, FontStyle.Bold, TextColor, TextAnchor.UpperLeft, true);
        public static GUIStyle TipBody => Label("tipBody", 12, FontStyle.Normal, G(.80f, .14f), TextAnchor.UpperLeft, true);

        // ---------------------------------------------------------------- shapes

        public static void Box(Rect r, Color c, float radius = 0)
        {
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, EditorGUIUtility.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radius);
        }

        public static void Frame(Rect r, Color c, float radius = 0, float width = 1)
        {
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, EditorGUIUtility.whiteTexture, ScaleMode.StretchToFill, true, 0, c, width, radius);
        }

        public static void Icon(Rect r, Texture t, float alpha = 1, Color? tint = null)
        {
            if (t && Event.current.type == EventType.Repaint) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true, 0, A(tint ?? Color.white, alpha * (GUI.enabled ? 1 : .5f)), 0, 0);
        }

        /// <summary>An icon on a square in the color of its zone.</summary>
        public static void Badge(Rect r, Texture icon, Color accent)
        {
            Box(r, A(accent, Dark ? .20f : .28f), 5);
            var pad = Mathf.Round(r.width * .14f);
            Icon(new Rect(r.x + pad, r.y + pad, r.width - pad * 2, r.height - pad * 2), icon);
        }

        /// <summary>Hover text for an area that was drawn by hand.</summary>
        public static void Tip(Rect r, string text) => PokoTip.Area(r, text);

        public static void Text(Rect r, string text, GUIStyle style, Color? color = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!style.wordWrap) text = Short(text, style, r.width);
            var old = GUI.contentColor;
            // the color of the style is multiplied with this, so colored text uses a white style
            if (color.HasValue) { style = White(style); GUI.contentColor = color.Value; }
            // a little room above and below, so that no mark is cut off; the text itself does not move
            if (style.alignment == TextAnchor.MiddleLeft || style.alignment == TextAnchor.MiddleCenter || style.alignment == TextAnchor.MiddleRight) r = new Rect(r.x, r.y - 3, r.width, r.height + 6);
            PokoThai.Draw(r, text, style);
            GUI.contentColor = old;
        }

        static readonly Dictionary<(string, GUIStyle, int), string> Shorts = new Dictionary<(string, GUIStyle, int), string>();

        /// <summary>As much of a line as fits. The end of a path says more than its beginning.</summary>
        static string Short(string text, GUIStyle style, float width)
        {
            if (string.IsNullOrEmpty(text)) return text;
            bool Fits(string t) => style.CalcSize(new GUIContent(t)).x <= width + 1.5f;
            var key = (text, style, Mathf.RoundToInt(width));
            if (Shorts.TryGetValue(key, out var made)) return made;
            if (Shorts.Count > 4000) Shorts.Clear();
            if (Fits(text)) return Shorts[key] = text;
            var last = text.LastIndexOf('/');
            var part = last > 0 ? "…" + text.Substring(last) : text;
            if (Fits(part)) return Shorts[key] = part;
            while (part.Length > 1 && !Fits(part + "…")) part = part.Substring(0, part.Length - 1);
            return Shorts[key] = part + "…";
        }

        /// <summary>Text that takes as many lines as it needs.</summary>
        public static void Paragraph(string text, GUIStyle style) => Text(GUILayoutUtility.GetRect(new GUIContent(text), style, GUILayout.ExpandWidth(true)), text, style);

        static GUIStyle White(GUIStyle s) => Style("white" + s.fontSize + s.fontStyle + s.alignment + s.wordWrap + (s.font ? s.font.name : ""), () =>
        {
            var w = new GUIStyle(s);
            foreach (var state in new[] { w.normal, w.hover, w.active, w.focused }) state.textColor = Color.white;
            return w;
        });

        // ---------------------------------------------------------------- controls

        static GUIStyle Mark => Label("mark", 11, FontStyle.Bold, Color.white);

        /// <summary>True when the name of a choice fits into one line, and the word below it as well.</summary>
        public static bool TileFits(float width, string name, bool icon, string mark = null) =>
            Title.CalcSize(new GUIContent(name)).x <= width - 34 - (icon ? 31 : 0) && (mark == null || Mark.CalcSize(new GUIContent(mark)).x <= width - 16 - (icon ? 31 : 0));

        public static float PillWidth(string text) => Mathf.Ceil(Chip.CalcSize(new GUIContent(text)).x) + 14;

        /// <summary>A small rounded label. Returns its width, so several can stand in a row.</summary>
        public static float Pill(Rect right, string text, Color c, bool strong = false, string tip = null)
        {
            var w = PillWidth(text);
            var r = new Rect(right.xMax - w, right.y + (right.height - 16) / 2, w, 16);
            Box(r, strong ? c : A(c, Dark ? .22f : .30f), 8);
            Text(r, text, Chip, strong ? (Color)new Color(.08f, .08f, .09f) : Ink(c));
            Tip(r, tip);
            return w;
        }

        public static bool Click(Rect r, string tip = null)
        {
            EditorGUIUtility.AddCursorRect(r, MouseCursor.Link);
            Tip(r, tip);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        static bool Over(Rect r) => GUI.enabled && r.Contains(Event.current.mousePosition);

        public static void Switch(Rect r, bool on, Color accent)
        {
            r = new Rect(r.x, r.y + (r.height - 18) / 2, 32, 18);
            var dim = GUI.enabled ? 1 : .45f;
            Box(r, A(on ? accent : G(.36f, .62f), dim), 9);
            Box(new Rect(on ? r.xMax - 16 : r.x + 2, r.y + 2, 14, 14), new Color(1, 1, 1, dim), 7);
        }

        /// <summary>A small box with or without a tick.</summary>
        public static void Tick(Rect r, bool on, Color accent)
        {
            Box(r, on ? A(accent, Dark ? .30f : .40f) : Inset, 4);
            Frame(r, on ? accent : CardEdge, 4);
            if (on) Icon(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Find("TestPassed"));
        }

        public static bool Button(Rect r, string text, Look look, string tip = null, Texture icon = null, bool big = false)
        {
            // light pastel blue with dark letters; what removes something stays red
            Color back, edge, ink = OnPastel;
            switch (look)
            {
                case Look.Primary: back = Pastel; edge = new Color(.50f, .74f, .94f); break;
                case Look.Remove: back = Dark ? new Color(.223f, .216f, .22f) : new Color(.95f, .90f, .90f); edge = new Color(.69f, .51f, .50f); ink = Dark ? new Color(1, .82f, .80f) : new Color(.50f, .12f, .10f); break;
                case Look.Quiet: back = Dark ? new Color(.64f, .81f, .93f) : new Color(.85f, .93f, .99f); edge = new Color(.50f, .70f, .87f); break;
                default: back = Dark ? Pastel : new Color(.76f, .89f, .98f); edge = new Color(.50f, .72f, .90f); break;
            }
            var dim = GUI.enabled ? 1 : .42f;
            // dark letters fade into a button that is off much sooner than light ones
            var inkDim = GUI.enabled ? 1 : look == Look.Remove ? dim : .85f;
            var over = Over(r);
            var down = over && Event.current.type == EventType.Repaint && GUIUtility.hotControl != 0;
            if (over) back = Color.Lerp(back, down ? Color.black : Color.white, down ? .12f : .10f);
            Box(r, A(back, dim), 5);
            Frame(r, A(edge, dim * (over ? 1 : .75f)), 5);
            if (text.Length == 0 && icon) Icon(new Rect(r.center.x - 7, r.center.y - 7, 14, 14), icon, inkDim, look == Look.Remove ? Color.white : ink);
            var style = big ? Label("bigButton", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter) : Center;
            var w = Mathf.Min(style.CalcSize(new GUIContent(text)).x, r.width - 8);
            var i = icon && text.Length > 0 ? (big ? 20 : 14) : 0;
            var x = r.x + (r.width - w - (i > 0 ? i + 5 : 0)) / 2;
            if (i > 0 && x > r.x + 3) Icon(new Rect(x, r.y + (r.height - i) / 2, i, i), icon, inkDim, look == Look.Remove ? Color.white : ink);
            // dark letters cannot be seen above the edge of a low button
            var lower = r.height < 24 && PokoThai.High(text) ? 2 : 0;
            Text(new Rect(i > 0 && x > r.x + 3 ? x + i + 5 : r.x + 4, r.y + lower, i > 0 && x > r.x + 3 ? w + 2 : r.width - 8, r.height), text, style, A(ink, inkDim));
            if (GUI.enabled) EditorGUIUtility.AddCursorRect(r, MouseCursor.Link);
            Tip(r, tip);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>A large choice with a name and one line below it. The chosen one has a colored edge.</summary>
        public static bool Tile(Rect r, string name, string sub, bool chosen, Color accent, string tip, Texture icon = null, string mark = null, string markTip = null)
        {
            var over = Over(r);
            Box(r, chosen ? A(accent, Dark ? .17f : .22f) : over ? Color.Lerp(Inset, Color.white, .06f) : Inset, 6);
            Frame(r, chosen ? accent : CardEdge, 6, chosen ? 2 : 1);
            var x = r.x + 10;
            if (icon) { Badge(new Rect(x, r.y + 9, 24, 24), icon, accent); x += 31; }
            Text(new Rect(x, r.y + 8, r.xMax - x - 24, 17), name, Title);
            if (chosen) Icon(new Rect(r.xMax - 23, r.y + 8, 16, 16), Find("TestPassed"));
            var top = r.y + 26;
            if (mark != null)
            {
                Text(new Rect(x, top, r.xMax - x - 6, 15), mark, Mark, Ink(accent));
                top += 15;
            }
            Text(new Rect(x, top, r.xMax - x - 8, r.yMax - top - 4), sub, SmallWrap);
            if (mark != null && markTip != null) tip = tip + "\n\n" + mark + " " + markTip;
            return Click(r, tip);
        }

        public static float TileHeight(float width, string sub, bool icon, bool mark) =>
            26 + (mark ? 15 : 0) + SmallWrap.CalcHeight(new GUIContent(sub), Mathf.Max(40, width - 18 - (icon ? 31 : 0))) + 9;

        public static void Bar(Rect r, float part, Color accent)
        {
            Box(r, G(.17f, .74f), r.height / 2);
            part = Mathf.Clamp01(part);
            if (part > 0) Box(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * part), r.height), accent, r.height / 2);
        }

        /// <summary>Highlights a row below the mouse.</summary>
        public static void RowHover(Rect r) { if (Over(r)) Box(r, Hover, 4); }

        public static void Divider()
        {
            var r = GUILayoutUtility.GetRect(0, 1, GUILayout.ExpandWidth(true));
            Box(r, Line);
        }

        /// <param name="below">Draws more below the text, inside of the box.</param>
        public static void Message(string text, Color accent, string icon, Action below = null)
        {
            var r = EditorGUILayout.BeginHorizontal(Style("message", () => new GUIStyle { padding = new RectOffset(9, 9, 7, 7), margin = new RectOffset(0, 0, 3, 3) }));
            Box(r, A(accent, Dark ? .13f : .20f), 5);
            Frame(r, A(accent, .45f), 5);
            var i = GUILayoutUtility.GetRect(16, 16, GUILayout.Width(16), GUILayout.Height(16));
            Icon(i, Find(icon));
            GUILayout.Space(7);
            EditorGUILayout.BeginVertical();
            Paragraph(text, NameWrap);
            below?.Invoke();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        // ---------------------------------------------------------------- icons

        static readonly Dictionary<string, Texture> Icons = new Dictionary<string, Texture>();

        /// <summary>A picture that comes with the editor. Null when this version does not have it.</summary>
        public static Texture Find(string name)
        {
            var key = (Dark ? "d_" : "") + name;
            if (Icons.TryGetValue(key, out var t) && t) return t;
            t = EditorGUIUtility.FindTexture(key);
            if (!t) t = EditorGUIUtility.FindTexture(name);
            return Icons[key] = t;
        }

        public static Texture Of(Type type)
        {
            var key = (Dark ? "d:" : "l:") + type.Name;
            if (Icons.TryGetValue(key, out var t) && t) return t;
            return Icons[key] = EditorGUIUtility.ObjectContent(null, type).image;
        }

        public static Texture Of(PokoZone zone)
        {
            switch (zone)
            {
                case PokoZone.Mesh: return Of(typeof(Mesh));
                case PokoZone.Material: return Of(typeof(Material));
                case PokoZone.Texture: return Of(typeof(Texture2D));
                case PokoZone.Bone: return Of(typeof(CharacterJoint));
                case PokoZone.PhysBone: return Of(typeof(SpringJoint));
                case PokoZone.Animator: return Of(typeof(UnityEditor.Animations.AnimatorController));
                default: return Of(typeof(GameObject));
            }
        }

        public static Color ColorOf(PokoZone zone)
        {
            switch (zone)
            {
                case PokoZone.Mesh: return Blue;
                case PokoZone.Material: return Pink;
                case PokoZone.Texture: return Orange;
                case PokoZone.Bone: return Teal;
                case PokoZone.PhysBone: return Green;
                case PokoZone.Animator: return Purple;
                default: return Yellow;
            }
        }

        static Texture _logo;

        /// <summary>Icon.png lies next to the Editor folder, wherever the tool was put.</summary>
        public static Texture Logo
        {
            get
            {
                if (_logo) return _logo;
                var own = Asset<Texture2D>("Icon.png");
                return _logo = own ? own : Of(typeof(GameObject));
            }
        }

        /// <summary>A file of the tool, wherever its folder was put.</summary>
        static T Asset<T>(string file) where T : UnityEngine.Object
        {
            foreach (var guid in AssetDatabase.FindAssets("PokoOptimizedTool.Editor t:asmdef"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path.Substring(0, path.LastIndexOf("/Editor/", StringComparison.Ordinal) + 1) + file);
                if (asset) return asset;
            }
            return null;
        }
    }
}
