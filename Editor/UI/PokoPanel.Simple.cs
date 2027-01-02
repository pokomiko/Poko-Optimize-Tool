using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using S = PokoOptimizedTool.PokoStyle;

namespace PokoOptimizedTool
{
    /// <summary>The simple view with what most people need, and the pictures before and after.</summary>
    internal sealed partial class PokoPanel
    {
        internal const string SimplePref = "PokoOptimizedTool.Simple";

        /// <summary>Only changes before a layout, so that one frame always shows the same things.</summary>
        bool _simple;

        /// <summary>New users start with the simple view. Whoever has used the tool before keeps the window as they know it.</summary>
        static bool IsSimple()
        {
            if (!EditorPrefs.HasKey(SimplePref)) EditorPrefs.SetBool(SimplePref, !PokoWindow.WasUsed && !PokoText.WasChosen);
            return EditorPrefs.GetBool(SimplePref);
        }

        void SetSimple(bool simple) { EditorPrefs.SetBool(SimplePref, simple); _repaint(); GUIUtility.ExitGUI(); }

        /// <summary>Simple or Advanced, one switch with two halves.</summary>
        void ViewSwitch()
        {
            Padded(() =>
            {
                var r = GUILayoutUtility.GetRect(0, 28, GUILayout.ExpandWidth(true));
                S.Box(r, S.Inset, 14);
                S.Frame(r, S.CardEdge, 14);
                for (var i = 0; i < 2; i++)
                {
                    var simple = i == 0; var chosen = simple == _simple;
                    var half = new Rect(r.x + 3 + i * (r.width - 6) / 2, r.y + 3, (r.width - 6) / 2, r.height - 6);
                    if (chosen) S.Box(half, S.Pastel, 11); else S.RowHover(half);
                    var name = T(simple ? "ui.view.simple" : "ui.view.advanced");
                    S.Text(half, name, S.NameCenter, chosen ? S.OnPastel : S.TextColor);
                    if (S.Click(half, name + "\n\n" + T(simple ? "tip.view.simple" : "tip.view.advanced")) && !chosen) SetSimple(simple);
                }
            });
            GUILayout.Space(8);
        }

        /// <summary>Cards that not everybody needs start closed in the simple view, and each view remembers its own.</summary>
        string Folded(string id) => _simple ? id + ".simple" : id;

        /// <summary>The steps of the simple view have numbers.</summary>
        string Step(int number, string title) => _simple && _window ? number + ". " + title : title;

        /// <summary>One line instead of the yellow boxes. What can stop an upload is always shown in full.</summary>
        void Notes()
        {
            var count = _hints.Count + _others.Count;
            if (count == 0) return;
            var r = GUILayoutUtility.GetRect(0, 26, GUILayout.ExpandWidth(true));
            S.Box(r, S.A(S.Yellow, .12f), 5);
            S.RowHover(r);
            S.Icon(new Rect(r.x + 8, r.y + 5, 16, 16), S.Find("console.infoicon.sml"));
            var used = S.Pill(new Rect(r.x, r.y, r.width - 8, r.height), T("ui.view.advanced"), S.Yellow);
            S.Text(new Rect(r.x + 30, r.y, r.width - used - 46, r.height), PokoText.Format("ui.view.notes", count), S.Name);
            var names = _hints.Select(h => h.Name).Concat(_others.Select(o => o.Name)).Distinct().Take(8);
            if (S.Click(r, T("tip.view.notes") + "\n\n" + string.Join("\n", names))) SetSimple(false);
            GUILayout.Space(6);
        }

        /// <summary>In the simple view the size of the file only matters when it is too large.</summary>
        bool TooLarge()
        {
            var built = LastBuild();
            return built != null ? built.Download > PokoSize.Most(Mobile, false) || built.Unpacked > PokoSize.Most(Mobile, true) : Look().Packed > PokoSize.Most(Mobile, false) || Look().Estimate > PokoSize.Most(Mobile, true);
        }

        // ---------------------------------------------------------------- pictures

        /// <summary>There are pictures of the clone that the Result card shows.</summary>
        bool _pictured;
        /// <summary>Where the line between the two pictures is, for as long as Unity is open.</summary>
        static float _split = .5f;
        static int _pictureView;

        void RefreshPictures()
        {
            var own = Component;
            var clone = own && own.IsClone ? own : _clones.FirstOrDefault();
            _pictured = clone && PokoPictures.Has(clone.Folder);
        }

        void Pictures(PokoOptimizedAvatar clone)
        {
            if (string.IsNullOrEmpty(clone.Folder)) return;
            Fold("pictures", T("ui.pictures"), T("tip.pictures"), true, () =>
            {
                var source = clone.Source;
                void Take() { if (source && clone && !TakePictures(source, clone)) EditorUtility.DisplayDialog(PokoInfo.Title, T("ui.pictures.failed"), T("ui.ok")); }
                void Offer(string tip)
                {
                    var b = Columns(1, 30)[0];
                    using (new EditorGUI.DisabledScope(!source))
                        if (S.Button(b, T("ui.pictures.take"), S.Look.Normal, T(tip), S.Find("Camera Icon"))) Later(Take);
                }
                if (!_pictured) { Offer("tip.pictures.take"); return; }
                var head = GUILayoutUtility.GetRect(0, 22, GUILayout.ExpandWidth(true));
                var room = (head.width - 30) / PokoPictures.Views.Length - 4;
                var x = head.x;
                for (var i = 0; i < PokoPictures.Views.Length; i++)
                {
                    var text = T("ui.pictures." + PokoPictures.Views[i]); var chosen = i == _pictureView;
                    var tab = new Rect(x, head.y, Mathf.Min(room, S.PillWidth(text) + 16), 20);
                    S.Box(tab, chosen ? S.Pastel : S.Inset, 10);
                    S.Text(tab, text, S.SmallCenter, chosen ? S.OnPastel : S.TextColor);
                    if (S.Click(tab)) { _pictureView = i; GUIUtility.ExitGUI(); }
                    x = tab.xMax + 4;
                }
                using (new EditorGUI.DisabledScope(!source))
                    if (S.Button(new Rect(head.xMax - 24, head.y, 24, 20), "", S.Look.Quiet, T("tip.pictures.again"), S.Find("Refresh"))) Later(Take);
                GUILayout.Space(3);
                Texture2D before = PokoPictures.Get(clone.Folder, _pictureView, false), after = PokoPictures.Get(clone.Folder, _pictureView, true);
                // a clone of an earlier version does not have every view
                if (!before || !after) { Offer("tip.pictures.again"); return; }
                var size = Mathf.Min(Inner - 6, 520);
                var area = GUILayoutUtility.GetRect(0, size, GUILayout.ExpandWidth(true));
                Compare(new Rect(Mathf.Round(area.x + (area.width - size) / 2), area.y, size, size), before, after);
                GUILayout.Space(4);
                S.Paragraph(T("ui.pictures.drag"), S.SmallCenter);
            });
            GUILayout.Space(4);
        }

        /// <summary>Two pictures on top of each other. The line between them follows the mouse.</summary>
        static void Compare(Rect r, Texture before, Texture after)
        {
            var e = Event.current;
            var id = GUIUtility.GetControlID("PokoCompare".GetHashCode(), FocusType.Passive, r);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when e.button == 0 && r.Contains(e.mousePosition):
                    GUIUtility.hotControl = id;
                    Move();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == id: Move(); break;
                case EventType.MouseUp when GUIUtility.hotControl == id: GUIUtility.hotControl = 0; e.Use(); break;
            }
            void Move() { _split = Mathf.Clamp01((e.mousePosition.x - r.x) / r.width); GUI.changed = true; e.Use(); }

            EditorGUIUtility.AddCursorRect(r, MouseCursor.ResizeHorizontal);
            S.Box(r, S.Inset, 8);
            if (e.type != EventType.Repaint) return;
            var line = Mathf.Round(r.width * _split);
            void Half(Texture t, float from, float to)
            {
                if (!t || to <= from) return;
                GUI.BeginClip(new Rect(r.x + from, r.y, to - from, r.height));
                GUI.DrawTexture(new Rect(-from, 0, r.width, r.height), t, ScaleMode.StretchToFill, false, 0, Color.white, 0, 8);
                GUI.EndClip();
            }
            Half(before, 0, line);
            Half(after, line, r.width);
            S.Frame(r, S.CardEdge, 8);
            // each name stays on its own side and goes when there is no room left for it
            void Name(string text, bool left)
            {
                var w = S.PillWidth(text) + 8;
                var b = new Rect(left ? r.x + 10 : r.xMax - w - 10, r.y + 10, w, 20);
                if (left ? b.xMax + 6 > r.x + line : b.x - 6 < r.x + line) return;
                S.Box(b, new Color(0, 0, 0, .55f), 10);
                S.Text(b, text, S.SmallCenter, Color.white);
            }
            Name(T("ui.before"), true);
            Name(T("ui.after"), false);
            var at = r.x + line;
            S.Box(new Rect(at - 1, r.y, 2, r.height), Color.white);
            var knob = new Rect(Mathf.Clamp(at - 15, r.x - 4, r.xMax - 26), r.center.y - 15, 30, 30);
            S.Box(new Rect(knob.x - 1, knob.y, 32, 32), new Color(0, 0, 0, .25f), 16);
            S.Box(knob, S.Pastel, 15);
            S.Frame(knob, Color.white, 15, 2);
            S.Text(knob, "\u2039  \u203A", S.NameCenter, S.OnPastel);
        }

        /// <summary>False when there are no pictures afterwards.</summary>
        static bool TakePictures(GameObject source, PokoOptimizedAvatar clone)
        {
            EditorUtility.DisplayProgressBar(PokoInfo.Title, T("step.pictures"), .98f);
            try { return PokoPictures.Take(source, clone); }
            finally { EditorUtility.ClearProgressBar(); }
        }
    }
}
