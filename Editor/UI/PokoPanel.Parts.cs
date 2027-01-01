using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using S = PokoOptimizedTool.PokoStyle;

namespace PokoOptimizedTool
{
    /// <summary>What makes the avatar heavy, part by part, and how large its file is.</summary>
    internal sealed partial class PokoPanel
    {
        // ---------------------------------------------------------------- file size

        PokoSize _size; GameObject _sizeOf; bool _sizeMobile; double _sizeTime;

        /// <summary>The numbers of the last build. Looked up again after a moment, because an upload can end while the window is open.</summary>
        PokoSize LastBuild()
        {
            var now = EditorApplication.timeSinceStartup;
            if (Event.current.type != EventType.Layout || _sizeOf == Avatar && _sizeMobile == Mobile && now - _sizeTime < 1) return _size;
            _sizeOf = Avatar; _sizeMobile = Mobile; _sizeTime = now;
            return _size = PokoSize.Of(Avatar, Mobile);
        }

        void FileSize()
        {
            var built = LastBuild();
            GUILayout.Space(4);
            var head = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
            var side = S.Pill(new Rect(head.x, head.y, head.width - 4, head.height), built != null ? PokoText.Format("ui.size.built", built.Date) : T("ui.size.estimate"), built != null ? S.Green : S.Grey);
            S.Text(new Rect(head.x, head.y, head.width - side - 10, head.height), T("ui.size"), S.NameBold);
            S.Tip(head, T("ui.size") + "\n\n" + T(built != null ? "tip.size.built" : "tip.size.estimate"));
            SizeRow("download", built?.Download ?? Look().Packed, PokoSize.Most(Mobile, false), built == null);
            var unpacked = built?.Unpacked ?? 0;
            SizeRow("unpacked", unpacked > 0 ? unpacked : built == null ? Look().Estimate : 0, PokoSize.Most(Mobile, true), built == null);
        }

        /// <param name="bytes">0 when it is not known.</param>
        static void SizeRow(string name, long bytes, long most, bool estimate)
        {
            string Whole(long b) => (b / 1048576.0).ToString("0");
            var part = bytes / (double)most;
            var fill = PokoGauge.FillOf(bytes, most);
            var numbers = (bytes <= 0 ? "?" : (estimate ? "~ " : "") + (estimate && bytes >= 10 << 20 ? Whole(bytes) : Mb(bytes))) + " / " + Whole(most) + " MB";
            Meter(S.Of(name == "download" ? PokoZone.Avatar : PokoZone.Texture), T("stat." + name), numbers, part, bytes <= 0 ? "?" : (part * 100).ToString("N0") + "%", bytes <= 0 ? S.Grey : ColorOf(fill), "Upload", null,
                T("stat." + name) + "\n" + numbers + (bytes > 0 && fill == PokoFill.Over ? "\n" + T(estimate ? "ui.size.maybe" : "ui.size.over") : "") + "\n\n" + PokoText.Format("tip.size." + name, Whole(most)));
        }

        // ---------------------------------------------------------------- heaviest parts

        const string HeavyPref = "PokoOptimizedTool.HeavyByPolygons";

        void HeavyParts()
        {
            var scan = Look();
            if (scan.Parts.All.Count < 2) return;
            GUILayout.Space(4);
            Fold("heavy", PokoText.Format("ui.heavy", scan.Parts.All.Count), T("tip.heavy"), true, () =>
            {
                var polygons = EditorPrefs.GetBool(HeavyPref, false);
                var head = GUILayoutUtility.GetRect(0, 22, GUILayout.ExpandWidth(true));
                string a = T("stat.textures"), b = T("stat.triangles");
                var room = (head.width - 34) / 2;
                float wa = Mathf.Min(room, S.PillWidth(a) + 16), wb = Mathf.Min(room, S.PillWidth(b) + 16);
                void Tab(Rect r, string text, bool byPolygons)
                {
                    var chosen = polygons == byPolygons;
                    S.Box(r, chosen ? S.Pastel : S.Inset, 10);
                    S.Text(r, text, S.SmallCenter, chosen ? S.OnPastel : S.TextColor);
                    if (S.Click(r, T("tip.heavy.sort"))) { EditorPrefs.SetBool(HeavyPref, byPolygons); GUIUtility.ExitGUI(); }
                }
                Tab(new Rect(head.x, head.y, wa, 20), a, false);
                Tab(new Rect(head.x + wa + 4, head.y, wb, 20), b, true);
                if (S.Button(new Rect(head.xMax - 24, head.y, 24, 20), "", S.Look.Quiet, T("tip.rescan"), S.Find("Refresh"))) { _scan = null; _outfitStats = null; GUIUtility.ExitGUI(); }
                GUILayout.Space(3);
                Without(scan);

                double texture = Math.Max(1, scan.Stats.TextureBytes), triangles = Math.Max(1, scan.Stats.Triangles);
                var parts = scan.Parts.All.OrderByDescending(p => polygons ? p.Triangles : p.TextureBytes).ThenByDescending(p => polygons ? p.TextureBytes : p.Triangles).ToArray();
                const int few = 6;
                var all = IsOpen("heavy.all", false);
                foreach (var p in all ? parts : parts.Take(few))
                {
                    double ofTexture = p.TextureBytes / texture, ofTriangles = p.Triangles / triangles;
                    var share = polygons ? ofTriangles : ofTexture;
                    string mb = (p.TextureBytes > 0 ? Mb(p.TextureBytes) : "0") + " MB", count = p.Triangles.ToString("N0");
                    var tip = p.Path + "\n\n" + PokoText.Format("tip.heavy.part", count, Share(ofTriangles), mb, Share(ofTexture), p.Meshes) + "\n\n" + T(p.Outfit ? "tip.heavy.outfit" : "tip.heavy.mesh");
                    var on = !_without.Contains(p.Object);
                    const float tick = 24;
                    var color = on ? S.ColorOf(polygons ? PokoZone.Mesh : PokoZone.Texture) : S.Grey;
                    var r = Meter(S.Find(p.Outfit ? "Prefab Icon" : "") ?? S.Of(PokoZone.Mesh), p.Name, polygons ? count : mb, on ? share : 0, Share(share), color, polygons ? mb : count + " " + b, null, null, tick);
                    S.Tick(new Rect(r.x + 4, r.y + 7, 16, 16), on, S.Green);
                    if (S.Click(new Rect(r.x, r.y, tick, r.height), T("tip.heavy.tick")) && p.Object) { if (on) _without.Add(p.Object); else _without.Remove(p.Object); GUIUtility.ExitGUI(); }
                    if (!S.Click(new Rect(r.x + tick, r.y, r.width - tick, r.height), tip) || !p.Object) continue;
                    if (p.Outfit) Outfit = p.Object;
                    var target = p.Object;
                    Later(() => ShowObjects(new[] { target }));
                    GUIUtility.ExitGUI();
                }
                if (parts.Length <= few) return;
                var more = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
                S.RowHover(more);
                S.Text(more, all ? T("ui.closeAll") : PokoText.Format("ui.more", parts.Length - few), S.SmallCenter);
                if (S.Click(more)) { SetOpen("heavy.all", !all); GUIUtility.ExitGUI(); }
            });
        }

        /// <summary>Parts without a tick. Only for trying out: nothing on the avatar is changed.</summary>
        readonly HashSet<GameObject> _without = new HashSet<GameObject>();
        PokoParts _withoutOf; int _withoutCount; PokoParts.Sum _saved;

        /// <summary>What the avatar would need without the parts that have no tick.</summary>
        void Without(Scan scan)
        {
            if (_withoutOf != scan.Parts || _withoutCount != _without.Count)
            {
                // another avatar, or a part that was deleted in the meantime
                _without.RemoveWhere(g => !g || scan.Parts.All.All(p => p.Object != g));
                _withoutOf = scan.Parts; _withoutCount = _without.Count;
                _saved = scan.Parts.Of(_without);
            }
            if (_without.Count == 0) return;
            var stats = scan.Stats;
            var box = EditorGUILayout.BeginVertical(S.Tray);
            S.Box(box, S.A(S.Blue, .10f), 5);
            S.Frame(box, S.A(S.Blue, .45f), 5);
            GUILayout.Space(4);
            var head = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
            string all = T("ui.without.reset"), show = T("ui.without.select");
            float wa = Mathf.Min(head.width * .3f, S.PillWidth(all) + 12), ws = Mathf.Min(head.width * .3f, S.PillWidth(show) + 12);
            if (S.Button(new Rect(head.xMax - wa, head.y, wa, 20), all, S.Look.Quiet, T("tip.without.reset"))) { _without.Clear(); GUIUtility.ExitGUI(); }
            if (S.Button(new Rect(head.xMax - wa - ws - 4, head.y, ws, 20), show, S.Look.Quiet, T("tip.without.select"))) { var chosen = _without.ToArray(); Later(() => ShowObjects(chosen)); }
            var title = new Rect(head.x, head.y, head.width - wa - ws - 10, 20);
            S.Text(title, PokoText.Format("ui.without", _without.Count), S.NameBold);
            S.Tip(title, T("tip.without"));
            GUILayout.Space(4);
            var tiles = new (Texture icon, string name, string tip, double before, double saved, string form)[]
            {
                (S.Of(PokoZone.Texture), "stat.textures", "tip.stat.textures", stats.TextureBytes / 1048576.0, _saved.TextureBytes / 1048576.0, "N1"),
                (S.Of(PokoZone.Mesh), "stat.triangles", "tip.stat.triangles", stats.Triangles, _saved.Triangles, "N0"),
                (S.Of(PokoZone.PhysBone), "stat.physbones", "tip.stat.physbones", stats.PhysBones, _saved.PhysBones, "N0"),
                (S.Of(PokoZone.Avatar), "ui.without.file", "tip.without.file", scan.Estimate / 1048576.0, _saved.FileBytes / 1048576.0, "N0")
            };
            var per = Inner > 780 ? 4 : Inner > 340 ? 2 : 1;
            for (var i = 0; i < tiles.Length; i += per)
            {
                var cells = Columns(per, 47, 5);
                for (var x = 0; x < per; x++)
                {
                    var t = tiles[i + x]; var after = Math.Max(0, t.before - t.saved);
                    BothTile(cells[x], t.icon, T(t.name), t.before.ToString(t.form), after.ToString(t.form), t.before, after, T(t.tip));
                }
                GUILayout.Space(5);
            }
            S.Paragraph(T("ui.without.note"), S.SmallWrap);
            GUILayout.Space(4);
            EditorGUILayout.EndVertical();
            GUILayout.Space(5);
        }

        static string Share(double part) => part > 0 && part < .005 ? "< 1%" : (part * 100).ToString("0") + "%";
    }
}
