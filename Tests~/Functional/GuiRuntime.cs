// The immediate GUI of Unity without a screen. It lays everything out below each other, remembers what was written and where the buttons are, and gives a click to the button
// at that place. Like Unity it is strict about frames: every pass has to ask for the same controls as the layout before it, and every group has to end.
using System;
using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool.FunctionalTests;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>One view that is drawn by a test.</summary>
    internal static class View
    {
        internal static float Width = 420;
        internal static float Y;
        internal static int Controls, Laid, Open;
        internal static readonly List<string> Texts = new List<string>();
        internal static readonly List<Rect> Buttons = new List<Rect>();
        internal static bool Clicked;
        internal static string Typed;

        /// <summary>One pass, like Unity calls OnGUI for one event.</summary>
        internal static void Pass(EventType type, Action draw, Vector2 mouse = default, KeyCode key = KeyCode.None)
        {
            Event.current = new Event { type = type, mousePosition = mouse, keyCode = key }; Y = 0; Controls = 0; Open = 0; GUI.enabled = true; GUI.color = GUI.contentColor = Color.white;
            if (type == EventType.Repaint) { Texts.Clear(); Buttons.Clear(); }
            try { draw(); } catch (ExitGUIException) { Event.current.Use(); return; }
            if (Open != 0) throw new InvalidOperationException(Open + " groups were not closed in " + type);
            if (type == EventType.Layout) Laid = Controls;
            // after a click the next frame has a layout of its own
            else if (Controls != Laid && Event.current.type != EventType.Used) throw new InvalidOperationException($"{Controls} controls in {type} but {Laid} in the layout");
        }
        /// <summary>A whole frame. Two of them, because the width is only known after the first.</summary>
        internal static void Show(Action draw) { for (var i = 0; i < 2; i++) { Pass(EventType.Layout, draw); Pass(EventType.Repaint, draw, new Vector2(-9, -9)); } }
        /// <summary>A click into the middle of a button. False when nothing took it.</summary>
        internal static bool Click(Rect at, Action draw) { Clicked = false; Pass(EventType.Layout, draw, at.center); Pass(EventType.MouseDown, draw, at.center); Pass(EventType.Layout, draw, at.center); Pass(EventType.MouseUp, draw, at.center); return Clicked; }
        internal static string All => string.Join("\n", Texts);

        internal static Rect Take(float width, float height)
        {
            Controls++;
            // in the layout pass nothing has a place yet
            if (Event.current.type == EventType.Layout) return new Rect(0, 0, 1, 1);
            var r = new Rect(0, Y, width > 0 ? Math.Min(width, Width) : Width, height); Y += height; return r;
        }
        internal static void Write(string text) { if (!string.IsNullOrEmpty(text) && Event.current.type == EventType.Repaint) Texts.Add(text); }
        internal static bool Button(Rect r)
        {
            if (Event.current.type == EventType.Repaint && GUI.enabled && r.width > 1) Buttons.Add(r);
            if (Event.current.type != EventType.MouseUp || !GUI.enabled || !r.Contains(Event.current.mousePosition) || r.width <= 1) return false;
            Event.current.Use(); return Clicked = true;
        }
    }
}

namespace UnityEngine
{
    public sealed class ExitGUIException : Exception { }

    public class GUIContent
    {
        public string text { get; set; } = "";
        public string tooltip { get; set; } = "";
        public Texture image { get; set; }
        public static GUIContent none { get; } = new GUIContent();
        public GUIContent() { }
        public GUIContent(string text) { this.text = text; }
        public GUIContent(string text, string tooltip) { this.text = text; this.tooltip = tooltip; }
        public GUIContent(string text, Texture image) { this.text = text; this.image = image; }
        public GUIContent(Texture image) { this.image = image; }
        public GUIContent(string text, Texture image, string tooltip) { this.text = text; this.image = image; this.tooltip = tooltip; }
    }

    public class GUIStyleState { public Color textColor { get; set; } public Texture2D background { get; set; } }
    public class RectOffset { public RectOffset() { } public RectOffset(int left, int right, int top, int bottom) { this.left = left; this.right = right; this.top = top; this.bottom = bottom; } public int left, right, top, bottom; }

    public class GUIStyle
    {
        public static GUIStyle none { get; } = new GUIStyle();
        public GUIStyle() { }
        public GUIStyle(GUIStyle o) { font = o.font; fontSize = o.fontSize; fontStyle = o.fontStyle; alignment = o.alignment; wordWrap = o.wordWrap; richText = o.richText; clipping = o.clipping; padding = o.padding; margin = o.margin; border = o.border; }
        public Font font { get; set; }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public bool wordWrap { get; set; }
        public bool richText { get; set; }
        public TextClipping clipping { get; set; }
        float Size => fontSize > 0 ? fontSize : 12;
        public float lineHeight => Size * 1.25f;
        public RectOffset padding { get; set; } = new RectOffset();
        public RectOffset margin { get; set; } = new RectOffset();
        public RectOffset border { get; set; } = new RectOffset();
        public GUIStyleState normal { get; } = new GUIStyleState();
        public GUIStyleState hover { get; } = new GUIStyleState();
        public GUIStyleState active { get; } = new GUIStyleState();
        public GUIStyleState focused { get; } = new GUIStyleState();
        public GUIStyleState onNormal { get; } = new GUIStyleState();
        public GUIStyleState onHover { get; } = new GUIStyleState();
        public GUIStyleState onActive { get; } = new GUIStyleState();
        public GUIStyleState onFocused { get; } = new GUIStyleState();
        public float fixedHeight { get; set; }
        public float fixedWidth { get; set; }
        float Wide(string line) => line.Sum(c => c > 0x2E80 ? 1f : .55f) * Size;
        public Vector2 CalcSize(GUIContent content) { var lines = (content.text ?? "").Split('\n'); return new Vector2(lines.Max(Wide) + padding.left + padding.right, lines.Length * lineHeight + padding.top + padding.bottom); }
        public float CalcHeight(GUIContent content, float width) => (content.text ?? "").Split('\n').Sum(l => Math.Max(1, (float)Math.Ceiling(Wide(l) / Math.Max(20, width)))) * lineHeight + padding.top + padding.bottom;
        public Vector2 GetCursorPixelPosition(Rect position, GUIContent content, int cursorStringIndex) => new Vector2(position.x + Wide(content.text.Substring(0, Math.Min(content.text.Length, cursorStringIndex))), position.y);
        public void Draw(Rect position, GUIContent content, bool isHover, bool isActive, bool on, bool hasKeyboardFocus) => Draw(position, content, 0);
        public void Draw(Rect position, GUIContent content, int controlID) { if (Event.current.type != EventType.Repaint) throw new InvalidOperationException("a style is only drawn in a repaint"); View.Write(content.text); }
    }

    public sealed class GUISkin : ScriptableObject { public GUIStyle label = new GUIStyle(), button = new GUIStyle(), box = new GUIStyle(), textField = new GUIStyle(), verticalScrollbar = new GUIStyle(); }
    public class GUILayoutOption { internal string Kind; internal float Value; }

    public static class GUI
    {
        public static Color color { get; set; }
        public static Color contentColor { get; set; }
        public static Color backgroundColor { get; set; }
        public static bool enabled { get; set; } = true;
        public static bool changed { get; set; }
        public static GUISkin skin { get; set; } = new GUISkin();
        static void Picture(Texture image) { if (ReferenceEquals(image, null)) throw new ArgumentNullException(nameof(image)); }
        public static void DrawTexture(Rect position, Texture image) => Picture(image);
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode) => Picture(image);
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend) => Picture(image);
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend, float imageAspect, Color color, float borderWidth, float borderRadius) => Picture(image);
        public static void DrawTextureWithTexCoords(Rect position, Texture image, Rect texCoords, bool alphaBlend = true) => Picture(image);
        public static void Label(Rect position, string text, GUIStyle style) => View.Write(text);
        public static void Label(Rect position, GUIContent content, GUIStyle style) => View.Write(content.text);
        public static bool Button(Rect position, GUIContent content, GUIStyle style) { View.Write(content.text); return View.Button(position); }
        public static int GetControlID(FocusType focus, Rect position) => 1;
        public static void BeginClip(Rect position) => View.Open++;
        public static void EndClip() => View.Open--;
        public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect, params GUILayoutOption[] options) { View.Open++; return scrollPosition; }
        public static void EndScrollView() => View.Open--;
        public static void SetNextControlName(string name) { }
        public static string tooltip { get; set; } = "";
    }

    public static class GUILayout
    {
        static GUILayoutOption O(string kind, float value) => new GUILayoutOption { Kind = kind, Value = value };
        public static GUILayoutOption Width(float width) => O("width", width);
        public static GUILayoutOption Height(float height) => O("height", height);
        public static GUILayoutOption MinWidth(float minWidth) => O("", minWidth);
        public static GUILayoutOption MinHeight(float minHeight) => O("", minHeight);
        public static GUILayoutOption MaxWidth(float maxWidth) => O("", maxWidth);
        public static GUILayoutOption ExpandWidth(bool expand) => O("", 0);
        public static GUILayoutOption ExpandHeight(bool expand) => O("", 0);
        internal static float Of(GUILayoutOption[] options, string kind, float otherwise) => options.FirstOrDefault(o => o.Kind == kind)?.Value ?? otherwise;
        public static void Space(float pixels) => View.Take(0, pixels);
        public static void FlexibleSpace() => View.Take(0, 0);
        public static void BeginHorizontal(params GUILayoutOption[] options) => View.Open++;
        public static void BeginHorizontal(GUIStyle style, params GUILayoutOption[] options) => View.Open++;
        public static void EndHorizontal() => View.Open--;
        public static void BeginVertical(params GUILayoutOption[] options) => View.Open++;
        public static void BeginVertical(GUIStyle style, params GUILayoutOption[] options) => View.Open++;
        public static void EndVertical() => View.Open--;
        public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options) { View.Open++; return scrollPosition; }
        public static void EndScrollView() => View.Open--;
        public static bool Button(string text, GUIStyle style, params GUILayoutOption[] options) => Button(new GUIContent(text), style, options);
        public static bool Button(GUIContent content, GUIStyle style, params GUILayoutOption[] options) { View.Write(content.text); return View.Button(GUILayoutUtility.GetRect(content, style, options)); }
        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options) => Label(new GUIContent(text), style, options);
        public static void Label(GUIContent content, GUIStyle style, params GUILayoutOption[] options) { GUILayoutUtility.GetRect(content, style, options); View.Write(content.text); }
        public static string TextField(string text, GUIStyle style, params GUILayoutOption[] options) { GUILayoutUtility.GetRect(new GUIContent(text), style, options); return Event.current.type == EventType.KeyDown && View.Typed != null ? View.Typed : text; }
    }

    public static class GUILayoutUtility
    {
        static Rect _last;
        public static Rect GetRect(float width, float height, params GUILayoutOption[] options) => _last = View.Take(GUILayout.Of(options, "width", width), GUILayout.Of(options, "height", height));
        public static Rect GetRect(GUIContent content, GUIStyle style, params GUILayoutOption[] options) { var w = GUILayout.Of(options, "width", View.Width); return _last = View.Take(w, GUILayout.Of(options, "height", style.wordWrap ? style.CalcHeight(content, w) : style.CalcSize(content).y)); }
        public static Rect GetLastRect() => _last;
    }

    public static class Resources { public static T Load<T>(string path) where T : Object => UnityEditor.EditorGUIUtility.whiteTexture as T; }

    public sealed class Event
    {
        public static Event current { get; set; }
        public EventType type { get; set; }
        public Vector2 mousePosition { get; set; }
        public int button { get; set; }
        public KeyCode keyCode { get; set; }
        public EventType GetTypeForControl(int controlID) => type;
        public void Use() => type = EventType.Used;
    }

    public static class GUIUtility
    {
        public static string systemCopyBuffer { get; set; }
        public static int hotControl { get; set; }
        public static int keyboardControl { get; set; }
        public static int GetControlID(FocusType focus) => 1;
        public static int GetControlID(int hint, FocusType focus, Rect rect) => hint;
        public static Rect GUIToScreenRect(Rect guiRect) => guiRect;
        public static Rect ScreenToGUIRect(Rect screenRect) => screenRect;
        /// <summary>Leaves the frame at once.</summary>
        public static void ExitGUI() => throw new ExitGUIException();
    }
}

namespace UnityEditor
{
    public class Editor : ScriptableObject
    {
        public Object target { get; internal set; }
        public virtual void OnInspectorGUI() { }
        public virtual bool UseDefaultMargins() => true;
        public virtual bool RequiresConstantRepaint() => false;
        public void Repaint() { }
    }

    public class EditorWindow : ScriptableObject
    {
        /// <summary>The window below the mouse, which decides whether tips are shown.</summary>
        internal static EditorWindow Hovered;
        public static EditorWindow mouseOverWindow => Hovered;
        public GUIContent titleContent { get; set; }
        public Vector2 minSize { get; set; }
        public Vector2 maxSize { get; set; }
        public Rect position { get; set; }
        public bool wantsMouseMove { get; set; }
        public bool wantsMouseEnterLeaveWindow { get; set; }
        internal static EditorWindow Last;
        public static T GetWindow<T>(string title = null, bool focus = true) where T : EditorWindow { var w = CreateInstance<T>(); Last = w; typeof(T).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(w, null); return w; }
        public void Show() { }
        public void Repaint() { }
        public void Focus() { }
    }

    public static class PlayerSettings { public static ColorSpace colorSpace => ColorSpace.Linear; }
    public sealed class SceneView : EditorWindow { public static SceneView lastActiveSceneView => null; public void FrameSelected() { } }

    public static class AssetPreview
    {
        public static void SetPreviewTextureCacheSize(int size) { }
        public static Texture2D GetAssetPreview(Object asset) => null;
        public static Texture2D GetMiniThumbnail(Object obj) => EditorGUIUtility.whiteTexture;
        public static bool IsLoadingAssetPreview(int instanceID) => false;
    }

    public sealed class GenericMenu
    {
        public delegate void MenuFunction();
        /// <summary>What the last menu offered.</summary>
        internal static readonly List<(string text, bool on, MenuFunction work)> Shown = new List<(string, bool, MenuFunction)>();
        readonly List<(string, bool, MenuFunction)> _items = new List<(string, bool, MenuFunction)>();
        public void AddItem(GUIContent content, bool on, MenuFunction func) => _items.Add((content.text, on, func));
        public void AddDisabledItem(GUIContent content) => _items.Add((content.text, false, null));
        public void AddSeparator(string path) { }
        public void ShowAsContext() { Shown.Clear(); Shown.AddRange(_items); }
    }

    public static class DragAndDrop
    {
        public static Object[] objectReferences { get; set; } = new Object[0];
        public static DragAndDropVisualMode visualMode { get; set; }
        public static void AcceptDrag() { }
    }

    public static class EditorGUI
    {
        public sealed class DisabledScope : IDisposable { readonly bool _was = GUI.enabled; public DisabledScope(bool disabled) { GUI.enabled &= !disabled; } public void Dispose() => GUI.enabled = _was; }
        public static void DrawRect(Rect rect, Color color) { }
        public static void AddCursorRect(Rect position, MouseCursor mouse) { }
        /// <summary>What a test puts into the next field for an object.</summary>
        internal static Object Put;
        internal static Object Field(Object obj, Type type) { View.Write(obj ? obj.name : "None"); if (Put && type.IsInstanceOfType(Put) && Event.current.type == EventType.DragPerform) { var o = Put; Put = null; GUI.changed = true; return o; } return obj; }
        public static Object ObjectField(Rect position, Object obj, Type objType, bool allowSceneObjects) => Field(obj, objType);
        public static string TextField(Rect position, string text, GUIStyle style) => Event.current.type == EventType.KeyDown && View.Typed != null ? View.Typed : text;
        public static void FocusTextInControl(string name) { }
        static readonly Stack<bool> Checks = new Stack<bool>();
        public static void BeginChangeCheck() { Checks.Push(GUI.changed); GUI.changed = false; }
        public static bool EndChangeCheck() { var now = GUI.changed; GUI.changed |= Checks.Pop(); return now; }
    }

    public static class EditorGUILayout
    {
        public sealed class ScrollViewScope : IDisposable
        {
            public Vector2 scrollPosition;
            public ScrollViewScope(Vector2 scrollPosition, params GUILayoutOption[] options) { this.scrollPosition = scrollPosition; View.Open++; }
            public ScrollViewScope(Vector2 scrollPosition, bool alwaysShowHorizontal, bool alwaysShowVertical, GUIStyle horizontalScrollbar, GUIStyle verticalScrollbar, GUIStyle background, params GUILayoutOption[] options) : this(scrollPosition, options) { }
            public void Dispose() => View.Open--;
        }
        static Rect Begin() { View.Open++; return new Rect(0, View.Y, View.Width, 20); }
        public static Rect BeginHorizontal(GUIStyle style, params GUILayoutOption[] options) => Begin();
        public static Rect BeginHorizontal(params GUILayoutOption[] options) => Begin();
        public static void EndHorizontal() => View.Open--;
        public static Rect BeginVertical(GUIStyle style, params GUILayoutOption[] options) => Begin();
        public static Rect BeginVertical(params GUILayoutOption[] options) => Begin();
        public static void EndVertical() => View.Open--;
        public static void HelpBox(string message, MessageType type) { View.Take(0, 40); View.Write(message); }
        public static Object ObjectField(Object obj, Type objType, bool allowSceneObjects, params GUILayoutOption[] options) { View.Take(0, 18); return EditorGUI.Field(obj, objType); }
        public static Object ObjectField(string label, Object obj, Type objType, bool allowSceneObjects, params GUILayoutOption[] options) => ObjectField(obj, objType, allowSceneObjects, options);
        public static bool Toggle(bool value, params GUILayoutOption[] options) { View.Take(0, 18); return value; }
        public static int Popup(int selectedIndex, string[] displayedOptions, params GUILayoutOption[] options) { View.Take(0, 18); return selectedIndex; }
        public static void BeginChangeCheck() => EditorGUI.BeginChangeCheck();
        public static bool EndChangeCheck() => EditorGUI.EndChangeCheck();
    }

    public static class EditorGUIUtility
    {
        public static bool isProSkin { get; internal set; } = true;
        public static Texture2D whiteTexture { get; } = new Texture2D(4, 4) { name = "white" };
        public static string systemCopyBuffer { get; set; }
        internal static readonly List<Object> Pinged = new List<Object>();
        public static void PingObject(Object obj) => Pinged.Add(obj);
        public static void AddCursorRect(Rect position, MouseCursor mouse) { }
        public static float singleLineHeight => 18;
        public static GUIContent IconContent(string name) => new GUIContent(whiteTexture);
        public static GUIContent ObjectContent(Object obj, Type type) => new GUIContent(obj ? obj.name : "None", whiteTexture);
        public static Texture2D FindTexture(string name) => whiteTexture;
    }

    public static class EditorStyles
    {
        public static GUIStyle label { get; } = new GUIStyle();
        public static GUIStyle boldLabel { get; } = new GUIStyle();
        public static GUIStyle miniLabel { get; } = new GUIStyle();
        public static GUIStyle wordWrappedLabel { get; } = new GUIStyle { wordWrap = true };
        public static GUIStyle textField { get; } = new GUIStyle();
        public static GUIStyle foldout { get; } = new GUIStyle();
        public static GUIStyle toolbarSearchField { get; } = new GUIStyle();
    }
}

namespace UnityEditorInternal { public static class InternalEditorUtility { public static void RepaintAllViews() { } } }
