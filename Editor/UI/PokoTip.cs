using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using S = PokoOptimizedTool.PokoStyle;

namespace PokoOptimizedTool
{
    /// <summary>
    /// The explanation that appears when the mouse rests on something. Drawn by the tool itself: the hover texts of Unity are small,
    /// have no title and show Thai marks wrongly.
    /// </summary>
    internal static class PokoTip
    {
        const double Delay = .3;

        static string _text, _shown;
        static Rect _area;
        static Color _color, _accent = S.Blue;
        static double _since;

        /// <summary>The color of the card that is being drawn.</summary>
        public static Color Accent { set => _accent = value; }
        /// <summary>The mouse rests on something, so the panel has to be drawn again soon.</summary>
        public static bool Waiting { get; private set; }

        /// <summary>True while the mouse is over a window that can show the panel.</summary>
        public static bool Hovered { get { var w = EditorWindow.mouseOverWindow; return w && (w is PokoWindow || w.GetType().Name == "InspectorWindow" || w.GetType().Name == "PropertyEditor"); } }

        /// <summary>Text for an area. When areas lie inside each other the smallest one below the mouse counts.</summary>
        public static void Area(Rect r, string text)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text) || !r.Contains(Event.current.mousePosition) || !Hovered) return;
            var s = GUIUtility.GUIToScreenRect(r);
            if (_text != null && s.width * s.height > _area.width * _area.height) return;
            _text = text; _area = s; _color = _accent;
        }

        /// <summary>Has to come last, so that the text lies above everything else.</summary>
        public static void Draw(float width)
        {
            if (Event.current.type != EventType.Repaint) return;
            var text = _text;
            _text = null;
            _accent = S.Blue;
            if (text == null) { _shown = null; Waiting = false; return; }
            if (text != _shown) { _shown = text; _since = EditorApplication.timeSinceStartup; }
            Waiting = EditorApplication.timeSinceStartup - _since < Delay;
            if (Waiting) return;

            var view = Visible(width);
            var below = GUIUtility.ScreenToGUIRect(_area);
            var cut = text.IndexOf("\n\n", StringComparison.Ordinal);
            string head = cut < 0 ? null : text.Substring(0, cut), body = cut < 0 ? text : text.Substring(cut + 2);
            var w = Mathf.Min(380, view.width - 16);
            var inner = w - 26;
            if (head == null) { var one = S.TipBody.CalcSize(new GUIContent(body)).x + 2; if (one < inner) { inner = Mathf.Ceil(one); w = inner + 26; } }
            var high = head == null ? 0 : S.TipHead.CalcHeight(new GUIContent(head), inner) + 5;
            var h = high + S.TipBody.CalcHeight(new GUIContent(body), inner) + 18;
            var x = Mathf.Clamp(Event.current.mousePosition.x - 20, view.x + 8, Mathf.Max(view.x + 8, view.xMax - w - 8));
            var y = below.yMax + 5;
            if (y + h > view.yMax - 4 && below.y - h - 5 > view.y) y = below.y - h - 5;
            y = Mathf.Max(view.y + 4, Mathf.Min(y, view.yMax - h - 4));
            var r = new Rect(Mathf.Round(x), Mathf.Round(y), w, Mathf.Ceil(h));
            for (var i = 3; i > 0; i--) S.Box(new Rect(r.x - i, r.y - i + 2, r.width + i * 2, r.height + i * 2), new Color(0, 0, 0, .10f), 7 + i);
            S.Box(r, S.TipBack, 6);
            S.Frame(r, S.A(_color, .75f), 6);
            S.Box(new Rect(r.x + 5, r.y + 8, 3, r.height - 16), _color, 1.5f);
            if (head != null) S.Text(new Rect(r.x + 16, r.y + 9, inner, high), head, S.TipHead);
            S.Text(new Rect(r.x + 16, r.y + 9 + high, inner, r.height - high - 12), body, S.TipBody);
        }

        static readonly PropertyInfo Clip = typeof(GUIUtility).Assembly.GetType("UnityEngine.GUIClip")?.GetProperty("visibleRect", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        /// <summary>The part of the panel that is on the screen.</summary>
        static Rect Visible(float width)
        {
            try { if (Clip?.GetValue(null) is Rect r && r.width > 50 && r.height > 50) return r; }
            catch (TargetInvocationException) { }
            var mouse = Event.current.mousePosition;
            return new Rect(0, mouse.y - 300, width, 600);
        }
    }
}
