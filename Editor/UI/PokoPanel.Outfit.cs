using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using S = PokoOptimizedTool.PokoStyle;

namespace PokoOptimizedTool
{
    /// <summary>The card below the avatar: one outfit is chosen, copied and optimized, and shows what it needed before and after.</summary>
    internal sealed partial class PokoPanel
    {
        static readonly string[] OutfitRows = { "meshes", "slots", "textures", "transforms", "physbones", "shapes" };

        const string OutfitPref = "PokoOptimizedTool.OutfitPreset";

        /// <summary>Outfits have their own preset, so that choosing one does not change the settings of the avatar.</summary>
        internal static PokoPreset OutfitPreset
        {
            get { var p = (PokoPreset)EditorPrefs.GetInt(OutfitPref, (int)Best); return p >= PokoPreset.Low && p <= PokoPreset.High ? p : Best; }
            set => EditorPrefs.SetInt(OutfitPref, (int)value);
        }

        /// <summary>The preset of the outfits with the exclude list and the safety settings of the avatar.</summary>
        internal static PokoSettings ForOutfit(PokoSettings avatar)
        {
            var s = avatar.Copy();
            s.Preset = OutfitPreset; s.Options = PokoOptions.For(s.Preset);
            return s;
        }

        public GameObject Outfit;
        GameObject _outfitSeen;
        PokoStats _outfitStats;
        string _outfitProblem;
        PokoOptimizedOutfit _outfitClone;
        PokoReport _outfitReport, _outfitFailed;
        List<PokoOptimizedOutfit> _outfitClones = new List<PokoOptimizedOutfit>();

        /// <summary>Only before the layout, so that one frame always shows the same things.</summary>
        void RefreshOutfit()
        {
            // the copy stands for the outfit it was made from
            var mark = Outfit ? Outfit.GetComponent<PokoOptimizedOutfit>() : null;
            if (mark && mark.Source) { Outfit = mark.Source; mark = null; }
            if (Outfit != _outfitSeen || !Outfit) { _outfitSeen = Outfit; _outfitStats = null; _outfitFailed = null; }
            _outfitClones = Avatar ? Avatar.GetComponentsInChildren<PokoOptimizedOutfit>(true).Where(c => c.Source).GroupBy(c => c.Source).Select(g => g.OrderByDescending(c => c.Folder, System.StringComparer.Ordinal).First()).ToList() : new List<PokoOptimizedOutfit>();
            if (_slow || !Outfit || mark) _outfitProblem = !Outfit ? null : mark ? "ui.outfit.lost" : PokoOutfits.Problem(Outfit);
            _outfitClone = mark ? mark : PokoOutfits.Clones(Outfit, Avatar ? Avatar : null).FirstOrDefault();
            _outfitReport = _outfitClone ? OutfitReport(_outfitClone) : null;
            if (Outfit && _outfitStats == null) _outfitStats = PokoStats.Measure(Outfit);
        }

        PokoReport OutfitReport(PokoOptimizedOutfit c)
        {
            var key = c.Folder ?? "";
            if (!_reports.TryGetValue(key, out var r)) _reports[key] = r = PokoOutfits.Report(c);
            return r;
        }

        void OutfitCard()
        {
            var report = _outfitReport;
            var id = Folded("outfit");
            Card(id, T("ui.outfit"), IsOpen(id, !_simple) ? null : Outfit ? Outfit.name : T("ui.outfit.sub"), S.Find("Prefab Icon") ?? S.Of(typeof(GameObject)), S.Pink, T("tip.outfit"), !_simple, r =>
                !Outfit ? 0 : _outfitClone ? S.Pill(r, T("ui.outfit.done"), S.Green, false, T("tip.outfit.done")) : _outfitProblem == null ? S.Pill(r, T("ui.state.ready"), S.Blue) : S.Pill(r, T("ui.state.none"), S.Grey), () =>
            {
                ChooseOutfit();
                GUILayout.Space(8);
                S.Paragraph(T("ui.outfit.preset"), S.NameBold);
                GUILayout.Space(3);
                PresetTiles(OutfitPreset, p => { OutfitPreset = p; _repaint(); });
                if (!Outfit) { GUILayout.Space(5); S.Paragraph(T("ui.outfit.none"), S.SmallWrap); OutfitList(); return; }
                if (_outfitProblem != null) { GUILayout.Space(5); S.Message(T(_outfitProblem), _outfitProblem == "ui.outfit.lost" ? S.Blue : S.Yellow, _outfitProblem == "ui.outfit.lost" ? "console.infoicon.sml" : "console.warnicon.sml"); }
                if (_outfitProblem != null && !_outfitClone) { OutfitList(); return; }
                GUILayout.Space(8);
                OutfitTiles(report);
                if (_outfitProblem == null)
                {
                    if (!PokoOutfits.AvatarOf(Outfit) && !_outfitClone) S.Message(T(EditorUtility.IsPersistent(Outfit) && Problem() == null ? "ui.outfit.file" : "ui.outfit.alone"), S.Blue, "console.infoicon.sml");
                    GUILayout.Space(4);
                    if (S.Button(Columns(1, 34)[0], T(_outfitClone ? "ui.again" : "ui.outfit.create"), S.Look.Primary, PokoText.Format("tip.outfit.create", Outfit.name + PokoInfo.CloneSuffix), S.Find("PlayButton"), true)) Later(CreateOutfit);
                }
                if (_outfitFailed != null) { GUILayout.Space(5); S.Message(PokoText.Format("ui.outfit.failed", _outfitFailed.Error), S.Red, "console.erroricon.sml"); }
                if (_outfitClone) OutfitResult(_outfitClone, report);
                OutfitList();
            });
        }

        void ChooseOutfit()
        {
            var r = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
            var text = T("ui.outfit.choose");
            var w = Mathf.Min(r.width * .5f, S.PillWidth(text) + 18);
            var field = new Rect(r.x, r.y, r.width - w - 6, r.height);
            var now = (GameObject)EditorGUI.ObjectField(field, Outfit, typeof(GameObject), true);
            S.Tip(field, T("tip.outfit.field"));
            if (now != Outfit)
            {
                // a part of a prefab file stands for the whole file
                Outfit = now && EditorUtility.IsPersistent(now) ? now.transform.root.gameObject : now;
                GUIUtility.ExitGUI();
            }
            using (new EditorGUI.DisabledScope(Problem() != null))
                if (S.Button(new Rect(r.xMax - w, r.y, w, 20), text, S.Look.Normal, T("tip.outfit.choose"))) { OutfitMenu(); GUIUtility.ExitGUI(); }
        }

        /// <summary>All outfits of the avatar, in the groups they have in the scene.</summary>
        void OutfitMenu()
        {
            // a slash would open another menu
            string Name(Transform t) => t.name.Replace('/', '\u2215');
            var menu = new GenericMenu();
            var found = PokoOutfits.Of(Avatar);
            if (found.Count == 0) menu.AddDisabledItem(new GUIContent(T("ui.outfit.nothing")));
            foreach (var t in found)
            {
                var g = t.gameObject;
                var group = t.parent == Avatar.transform ? "" : Name(t.parent).Trim('-', ' ', '=', '_') + "/";
                menu.AddItem(new GUIContent((group == "/" ? "" : group) + Name(t) + (_outfitClones.Any(c => c.Source == g) ? "  \u2713" : "")), Outfit == g, () => { Outfit = g; _repaint(); });
            }
            menu.ShowAsContext();
        }

        /// <summary>Six fields like those of the avatar. After optimizing they show both numbers.</summary>
        void OutfitTiles(PokoReport report)
        {
            var both = report?.Before != null && report.After != null;
            var rows = OutfitRows.Select(n => PokoStats.Rows.First(x => x.Name == n)).ToArray();
            var per = Inner > 780 ? 6 : Inner > (both ? 430 : 350) ? 3 : 2;
            for (var i = 0; i < rows.Length; i += per)
            {
                var cells = Columns(per, both ? 47 : 34, 5);
                for (var k = 0; k < per && i + k < rows.Length; k++)
                {
                    var row = rows[i + k]; var c = cells[k];
                    var name = T("stat." + row.Name);
                    if (!both)
                    {
                        S.Box(c, S.Inset, 5);
                        S.Icon(new Rect(c.x + 6, c.y + 8, 18, 18), S.Of(row.Zone));
                        S.Text(new Rect(c.x + 30, c.y + 2, c.width - 32, 17), Show(row, row.Get(_outfitStats)), S.NameBold);
                        S.Text(new Rect(c.x + 30, c.y + 17, c.width - 32, 14), name, S.Tiny);
                        S.Tip(c, name + "\n\n" + T("tip.stat." + row.Name));
                        continue;
                    }
                    double before = row.Get(report.Before), after = row.Get(report.After);
                    BothTile(c, S.Of(row.Zone), name, Show(row, before), Show(row, after), before, after, T("tip.stat." + row.Name));
                }
                GUILayout.Space(5);
            }
        }

        /// <summary>One field with the number before, the number after and a bar.</summary>
        static void BothTile(Rect c, Texture icon, string name, string old, string now, double before, double after, string tip)
        {
            S.Box(c, S.Inset, 5);
            S.Icon(new Rect(c.x + 6, c.y + 8, 18, 18), icon);
            var change = Percent(before, after, out var color);
            var from = old + " \u2192 ";
            var wide = S.Small.CalcSize(new GUIContent(from)).x;
            S.Text(new Rect(c.x + 30, c.y + 3, wide, 17), from, S.Small);
            var end = S.Tiny.CalcSize(new GUIContent(change)).x + 2;
            S.Text(new Rect(c.x + 30 + wide, c.y + 2, c.width - wide - end - 36, 17), now, S.NameBold);
            S.Text(new Rect(c.xMax - end - 6, c.y + 4, end, 14), change, S.Tiny, S.Ink(color));
            S.Text(new Rect(c.x + 30, c.y + 18, c.width - 36, 14), name, S.Tiny);
            S.Bar(new Rect(c.x + 8, c.yMax - 9, c.width - 16, 4), before <= 0 ? 1 : (float)(after / before), color);
            S.Tip(c, name + "\n" + T("ui.before") + ": " + old + "\n" + T("ui.after") + ": " + now + "\n\n" + tip);
        }

        void OutfitResult(PokoOptimizedOutfit clone, PokoReport report)
        {
            GUILayout.Space(6);
            var r = Columns(4, 26, 4);
            var source = Outfit && !EditorUtility.IsPersistent(Outfit) && Outfit != clone.gameObject ? Outfit : null;
            if (S.Button(r[0], T("ui.outfit.select"), S.Look.Normal, T("tip.select"))) Later(() => Select(clone ? clone.gameObject : null));
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(clone.Folder)))
                if (S.Button(r[1], T("ui.outfit.files"), S.Look.Normal, T("tip.files"))) EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(clone.Folder));
            using (new EditorGUI.DisabledScope(!source))
            {
                var shown = !source || PokoPreview.IsShown(source);
                if (S.Button(r[2], T(shown ? "ui.outfit.hide" : "ui.outfit.show"), S.Look.Normal, T("tip.outfit.hide"))) PokoPreview.Show(source, !shown);
            }
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                if (S.Button(r[3], T("ui.revert"), S.Look.Remove, T(EditorApplication.isPlayingOrWillChangePlaymode ? "ui.playMode" : "tip.outfit.revert"))) Later(() => RevertOutfit(clone, source));
            GUILayout.Space(5);
            S.Message(T(source ? "ui.outfit.use" : "ui.outfit.useFile"), S.Blue, "console.infoicon.sml");
            if (report == null) return;
            GUILayout.Space(3);
            S.Paragraph(report.Date + "  ·  " + report.Preset + "  ·  " + report.Seconds.ToString("0.0") + " s", S.Small);
            if (!_simple) Lists(report, clone.Folder);
        }

        /// <summary>The outfits of this avatar that were optimized one by one. A click shows the one it belongs to.</summary>
        void OutfitList()
        {
            if (_outfitClones.Count < 2) return;
            GUILayout.Space(2);
            Fold("outfits", PokoText.Format("ui.outfit.list", _outfitClones.Count), T("tip.outfit.list"), true, () =>
            {
                foreach (var c in _outfitClones)
                {
                    var row = GUILayoutUtility.GetRect(0, 21, GUILayout.ExpandWidth(true));
                    var report = OutfitReport(c);
                    S.RowHover(row);
                    var used = 0f;
                    if (report?.Before != null && report.After != null)
                    {
                        used = S.Pill(row, Percent(report.Before.TextureBytes, report.After.TextureBytes, out var color), color) + 6;
                        var numbers = Mb(report.Before.TextureBytes) + " \u2192 " + Mb(report.After.TextureBytes) + " MB";
                        var w = S.Small.CalcSize(new GUIContent(numbers)).x + 4;
                        S.Text(new Rect(row.xMax - used - w, row.y, w, row.height), numbers, S.Small);
                        used += w + 6;
                    }
                    S.Text(new Rect(row.x + 2, row.y, row.width - used - 4, row.height), c.Source.name, Outfit == c.Source ? S.NameBold : S.Name);
                    if (S.Click(row, T("tip.outfit.list"))) { Outfit = c.Source; GUIUtility.ExitGUI(); }
                }
            });
        }

        // ---------------------------------------------------------------- actions

        void CreateOutfit()
        {
            if (!Outfit || PokoOutfits.Problem(Outfit) != null) return;
            var avatar = Problem() == null ? Avatar : null;
            var old = PokoOutfits.Clones(Outfit, avatar);
            if (old.Length > 0)
            {
                var choice = EditorUtility.DisplayDialogComplex(PokoInfo.Title, PokoText.Format("ui.askReplace", string.Join(", ", old.Select(c => c.name))), T("ui.replace"), T("ui.cancel"), T("ui.keepBoth"));
                if (choice == 1) return;
                if (choice == 2) old = new PokoOptimizedOutfit[0];
            }
            PokoBench.Stop();
            var clone = PokoOutfits.Create(Outfit, avatar, ForOutfit(Settings), out var report);
            ForgetOutfit();
            if (!clone) { _outfitFailed = report; return; }
            // the old one is only given up when there is a new one
            PokoOutfits.Replace(old, clone);
            EditorGUIUtility.PingObject(clone.gameObject);
        }

        void RevertOutfit(PokoOptimizedOutfit clone, GameObject source)
        {
            if (!clone || !EditorUtility.DisplayDialog(PokoInfo.Title, PokoText.Format("ui.outfit.askRevert", clone.name), T("ui.revert"), T("ui.cancel"))) return;
            PokoBench.Stop();
            PokoOutfits.Remove(clone);
            if (source) PokoPreview.Show(source, true);
            ForgetOutfit();
        }

        void ForgetOutfit()
        {
            _reports.Clear();
            _scan = null;
            _outfitStats = null;
            _outfitFailed = null;
        }
    }
}
