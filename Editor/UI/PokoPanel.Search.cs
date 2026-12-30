using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using S = PokoOptimizedTool.PokoStyle;

namespace PokoOptimizedTool
{
    /// <summary>The search by name below the lists of excluded objects and textures.</summary>
    internal sealed partial class PokoPanel
    {
        const string SearchField = "PokoOptimizedTool.Search";
        /// <summary>The list that is being searched, by the key of its text. Null while the search is closed.</summary>
        string _searchIn;
        string _query = "";
        Vector2 _searchScroll;
        UnityEngine.Object[] _found = new UnityEngine.Object[0];
        string _foundFor;
        double _foundTime;
        bool _focusSearch;

        void Search(string list)
        {
            _searchIn = list; _query = ""; _foundFor = null; _searchScroll = Vector2.zero; _focusSearch = list != null;
            GUIUtility.keyboardControl = 0;
            _repaint();
        }

        /// <summary>Every word has to be somewhere in the name. Names that begin with the text come first, the rest keeps its order.</summary>
        internal static T[] Matches<T>(IEnumerable<T> all, string query) where T : UnityEngine.Object
        {
            var words = query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            var text = query.Trim();
            bool In(string name, string word) => name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
            return all.Where(o => o).Select(o => (o, name: o is Texture ? o.name + " " + Path.GetFileName(AssetDatabase.GetAssetPath(o)) : o.name))
                .Where(x => words.All(w => In(x.name, w)))
                .OrderBy(x => x.name.StartsWith(text, StringComparison.OrdinalIgnoreCase) ? 0 : 1).Select(x => x.o).ToArray();
        }

        void Found<TItem>(Func<IEnumerable<TItem>> all, Func<TItem, bool> allowed, Func<TItem, string> way, Action<TItem> add) where TItem : UnityEngine.Object
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); Search(null); GUIUtility.ExitGUI(); }
            GUILayout.Space(5);
            var line = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
            GUI.SetNextControlName(SearchField);
            _query = EditorGUI.TextField(line, _query, EditorStyles.toolbarSearchField) ?? "";
            if (_query.Length == 0) S.Text(new Rect(line.x + 18, line.y - 1, line.width - 22, line.height), T("ui.search"), S.Small);
            if (_focusSearch && e.type == EventType.Repaint) { _focusSearch = false; EditorGUI.FocusTextInControl(SearchField); _repaint(); }

            // only before the layout, so that one frame always shows the same things; now and then again, because the scene can change
            var key = Avatar.GetInstanceID() + "|" + _searchIn + "|" + _query;
            if (e.type == EventType.Layout && (_foundFor != key || EditorApplication.timeSinceStartup - _foundTime > 2))
            {
                if (_foundFor != key) _searchScroll = Vector2.zero;
                _found = Matches(all(), _query);
                _foundFor = key; _foundTime = EditorApplication.timeSinceStartup;
            }
            // what was added a moment ago is not offered again
            var items = _found.OfType<TItem>().Where(allowed).ToArray();
            GUILayout.Space(3);
            if (items.Length == 0) { S.Text(GUILayoutUtility.GetRect(0, 22, GUILayout.ExpandWidth(true)), T("ui.search.nothing"), S.Small); return; }

            const float row = 24; const int most = 8;
            S.Text(GUILayoutUtility.GetRect(0, 16, GUILayout.ExpandWidth(true)), PokoText.Format("ui.search.count", items.Length), S.Tiny);
            var box = GUILayoutUtility.GetRect(0, row * Mathf.Min(items.Length, most), GUILayout.ExpandWidth(true));
            S.Box(box, S.Inset, 5);
            var inner = new Rect(0, 0, box.width - (items.Length > most ? 15 : 0), row * items.Length);
            _searchScroll = GUI.BeginScrollView(box, _searchScroll, inner);
            // an avatar can have thousands of objects, only those in sight are drawn
            var first = Mathf.Clamp((int)(_searchScroll.y / row), 0, items.Length - 1);
            for (var i = first; i < Mathf.Min(items.Length, first + most + 1); i++)
            {
                var item = items[i];
                var r = new Rect(0, row * i, inner.width, row);
                S.RowHover(r);
                S.Icon(new Rect(r.x + 5, r.y + 4, 16, 16), item is Texture2D t ? t : S.Of(typeof(TItem)));
                if (S.Button(new Rect(r.xMax - 26, r.y + 3, 22, 18), "", S.Look.Quiet, T("tip.search.add"), S.Find("Toolbar Plus"))) { add(item); GUIUtility.ExitGUI(); }
                var end = r.xMax - 32;
                var name = Mathf.Min(S.Name.CalcSize(new GUIContent(item.name)).x + 2, (end - r.x - 26) * .65f);
                S.Text(new Rect(r.x + 26, r.y, name, r.height), item.name, S.Name);
                // things with the same name are told apart by their place
                var place = item is GameObject g ? (g.transform.parent == Avatar.transform ? "" : Way(g.transform.parent.gameObject)) : (Path.GetDirectoryName(AssetDatabase.GetAssetPath(item)) ?? "").Replace('\\', '/');
                if (place.Length > 0) S.Text(new Rect(r.x + 34 + name, r.y, end - r.x - 34 - name, r.height), place, S.SmallRight);
                if (S.Click(new Rect(r.x, r.y, end - r.x, r.height), way(item))) EditorGUIUtility.PingObject(item);
            }
            GUI.EndScrollView();
        }
    }
}
