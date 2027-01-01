using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Unity writes Thai without moving the marks: a tone mark lands on top of the vowel below it, so "ที่" looks like "ที".
    /// Such marks are taken out of the text here and drawn again where they belong. All other languages pass through unchanged.
    /// </summary>
    internal static class PokoThai
    {
        struct Mark { public int At; public string Char; public bool Up, Left; }
        sealed class Cut { public string Plain; public Mark[] Marks; }

        static readonly Dictionary<string, Cut> Cuts = new Dictionary<string, Cut>();
        static readonly Dictionary<(string, GUIStyle, int, int), Vector2[]> Places = new Dictionary<(string, GUIStyle, int, int), Vector2[]>();
        static readonly Dictionary<GUIStyle, GUIStyle> Singles = new Dictionary<GUIStyle, GUIStyle>();
        /// <summary>How far marks move to the left, away from the tail of a tall letter, as a part of the font size.</summary>
        const float Aside = .14f;
        static readonly Mark[] None = new Mark[0];
        /// <summary>Unity draws nothing for a mark that stands alone, so each one gets a space in front, and is moved back by its width.</summary>
        const string Carrier = "\u00A0";

        static bool Vowel(char c) => c == '\u0E31' || c >= '\u0E34' && c <= '\u0E37' || c == '\u0E47' || c == '\u0E4D';
        /// <summary>Marks below the letter, which keep the preceding consonant active for a following tone mark.</summary>
        static bool Below(char c) => c >= '\u0E38' && c <= '\u0E3A';
        static bool Tone(char c) => c >= '\u0E48' && c <= '\u0E4C';
        /// <summary>Letters with a tail that reaches up into the marks.</summary>
        static bool Tall(char c) => c == 'ป' || c == 'ฝ' || c == 'ฟ' || c == 'ฬ';

        /// <summary>Has to be called when the styles are made again, for example after a change of the editor skin.</summary>
        public static void Forget() { Places.Clear(); Singles.Clear(); }

        static Cut Of(string text)
        {
            if (Cuts.TryGetValue(text, out var cut)) return cut;
            if (Cuts.Count > 4000) Cuts.Clear();
            List<Mark> marks = null;
            StringBuilder plain = null;
            char letter = ' ';
            var above = false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                bool up = false, left = false;
                if (Vowel(c)) { left = Tall(letter); above = true; }
                else if (Tone(c)) { up = above || i + 1 < text.Length && text[i + 1] == '\u0E33'; left = Tall(letter); }
                else if (!Below(c)) { letter = c; above = false; }
                if (!up && !left) { plain?.Append(c); continue; }
                if (plain == null) { plain = new StringBuilder(text, 0, i, text.Length); marks = new List<Mark>(); }
                marks.Add(new Mark { At = plain.Length, Char = Carrier + c, Up = up, Left = left });
            }
            return Cuts[text] = new Cut { Plain = plain?.ToString() ?? text, Marks = marks?.ToArray() ?? None };
        }

        /// <summary>True when a tone mark stands above a vowel. Such a word needs more room at the top.</summary>
        public static bool High(string text)
        {
            foreach (var m in Of(text ?? "").Marks) if (m.Up) return true;
            return false;
        }

        public static void Draw(Rect r, string text, GUIStyle style)
        {
            var cut = Of(text ?? "");
            style.Draw(r, new GUIContent(cut.Plain), false, false, false, false);
            if (cut.Marks.Length == 0) return;
            if (!Singles.TryGetValue(style, out var single)) Singles[style] = single = new GUIStyle(style) { alignment = TextAnchor.UpperLeft, wordWrap = false, clipping = TextClipping.Overflow };
            // the whole text: "ปี่" and "ปี" are the same without their marks
            var key = (text, style, Mathf.RoundToInt(r.width), Mathf.RoundToInt(r.height));
            if (!Places.TryGetValue(key, out var places))
            {
                if (Places.Count > 4000) Places.Clear();
                var content = new GUIContent(cut.Plain);
                places = new Vector2[cut.Marks.Length];
                for (var i = 0; i < places.Length; i++) places[i] = style.GetCursorPixelPosition(new Rect(0, 0, r.width, r.height), content, cut.Marks[i].At);
                Places[key] = places;
            }
            var space = single.GetCursorPixelPosition(new Rect(0, 0, 100, style.lineHeight), new GUIContent(Carrier + "\u0E48"), 1).x;
            float up = Mathf.Round(style.fontSize * .30f), left = Mathf.Round(style.fontSize * Aside);
            for (var i = 0; i < places.Length; i++)
            {
                var p = places[i]; var m = cut.Marks[i];
                // the rest of the text was cut off here
                if (p.x > r.width + 1 || p.y < -style.lineHeight / 2 || p.y > r.height) continue;
                single.Draw(new Rect(Mathf.Round(r.x + p.x - space - (m.Left ? left : 0)), Mathf.Round(r.y + p.y - (m.Up ? up : 0)), 1, style.lineHeight), new GUIContent(m.Char), false, false, false, false);
            }
        }
    }
}
