using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using S = PokoOptimizedTool.PokoStyle;

namespace PokoOptimizedTool
{
    /// <summary>The benchmark, and how full the limits of VRChat are.</summary>
    internal sealed partial class PokoPanel
    {
        internal static Color ColorOf(PokoFill fill) => fill == PokoFill.Over ? S.Red : fill == PokoFill.Near ? S.Yellow : S.Green;

        /// <summary>Less is green, more is red, and the same keeps the usual color of the text.</summary>
        internal static Color? ColorOf(int direction) => direction < 0 ? S.Green : direction > 0 ? S.Red : (Color?)null;

        // ---------------------------------------------------------------- limits

        void Limits(PokoStats stats, string title, PokoRanks ranks = null, int? physBones = null)
        {
            var head = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
            var side = Platform(new Rect(head.x, head.y, head.width - 4, head.height));
            S.Text(new Rect(head.x, head.y, head.width - side - 10, head.height), title, S.NameBold);
            S.Tip(head, title + "\n\n" + T("tip.limits"));
            foreach (var g in PokoGauge.Of(stats, Mobile, physBones))
            {
                var numbers = Number(g.Name, g.Value) + " / " + Number(g.Name, g.Most, true);
                // which limit this is
                var kind = g.Name == "parameters" || g.Name == "physbones" && !Mobile ? "Upload" : "Rank Poor";
                var rank = RankOf(ranks, g.Name);
                if (rank != null) kind = PokoRanks.NameOf(rank.Rating) + (kind == "Upload" ? "  ·  Upload" : "");
                Meter(S.Of(g.Zone), T("stat." + g.Name), numbers, g.Part, (g.Part * 100).ToString("N0") + "%", ColorOf(g.Fill), kind, rank == null ? null : PokoRanks.IconOf(rank.Rating),
                    T("stat." + g.Name) + "\n" + numbers + "\n" + T("ui.fill." + g.Fill) + "\n\n" + PokoText.Format("tip.limit." + g.Name + (g.Name == "physbones" && Mobile ? ".mobile" : ""), Number(g.Name, g.Most, true)) + (g.Name == "parameters" && ranks != null && Look().Fury ? "\n\n" + T("tip.parameters.fury") : "") + (rank != null ? "\n\n" + RankTip(rank) : ""));
            }
        }

        /// <summary>One line with a name, its numbers and a bar below. The small word and symbol behind the name only show where there is room for them. Returns the place of the line.</summary>
        /// <param name="left">Room that is kept free at the start.</param>
        static Rect Meter(Texture icon, string name, string numbers, double part, string percent, Color color, string kind, Texture mark, string tip, float left = 0)
        {
            var r = GUILayoutUtility.GetRect(0, 33, GUILayout.ExpandWidth(true));
            S.RowHover(r);
            var line = new Rect(r.x + 4 + left, r.y + 3, r.width - 8 - left, 18);
            var used = Mathf.Max(48, S.Pill(line, percent, color, true));
            S.Icon(new Rect(line.x, line.y + 1, 16, 16), icon);
            var w = S.NumberRight.CalcSize(new GUIContent(numbers)).x + 4;
            S.Text(new Rect(line.xMax - used - w - 6, line.y, w, line.height), numbers, S.NumberRight, S.Ink(color));
            var free = line.width - used - w - 32;
            S.Text(new Rect(line.x + 22, line.y, free, line.height), name, S.Name);
            float x = S.Name.CalcSize(new GUIContent(name)).x + 7;
            if (mark && x + 14 <= free) { S.Icon(new Rect(line.x + 22 + x, line.y + 2, 14, 14), mark); x += 19; }
            var wide = S.Tiny.CalcSize(new GUIContent(kind ?? "")).x + 2;
            if (kind != null && x + wide <= free) S.Text(new Rect(line.x + 22 + x, line.y + 1, wide, line.height), kind, S.Tiny);
            S.Bar(new Rect(line.x, r.y + 24, line.width, 5), (float)part, color);
            S.Tip(r, tip);
            return r;
        }

        static string Number(string name, double value, bool limit = false) => value.ToString(name == "textures" && !limit ? "N1" : "N0");

        // ---------------------------------------------------------------- benchmark

        // the two avatars that the user has chosen, for as long as Unity is open. 0: chosen by the tool, -1: left empty
        const string PairOf = "PokoOptimizedTool.Bench.Of", PairFirst = "PokoOptimizedTool.Bench.First", PairSecond = "PokoOptimizedTool.Bench.Second";
        bool _notAvatar;

        /// <summary>The avatars to compare: what the user has put into the fields, otherwise this avatar and its newest clone. Without an avatar in the window the fields start empty.</summary>
        (GameObject first, GameObject second) Pair(PokoOptimizedAvatar only)
        {
            var newest = _clones.FirstOrDefault();
            var first = only && only.Source ? only.Source : only || Problem() == null ? Avatar : null;
            var second = only ? only.gameObject : newest ? newest.gameObject : null;
            if (SessionState.GetInt(PairOf, 0) != Mine) return (first, second);
            GameObject Chosen(string key) { var id = SessionState.GetInt(key, 0); return id == 0 || id == -1 ? null : EditorUtility.InstanceIDToObject(id) as GameObject; }
            var a = Chosen(PairFirst); var b = Chosen(PairSecond);
            return (a ? a : first, b ? b : SessionState.GetInt(PairSecond, 0) == -1 ? null : second);
        }

        /// <summary>Whose choice it is. 0 for a window without an avatar.</summary>
        int Mine => Avatar ? Avatar.GetInstanceID() : 0;

        void Choose(string key, GameObject g)
        {
            if (SessionState.GetInt(PairOf, 0) != Mine) ForgetPair();
            SessionState.SetInt(PairOf, Mine);
            SessionState.SetInt(key, g ? g.GetInstanceID() : key == PairSecond ? -1 : 0);
        }

        static void ForgetPair() { SessionState.EraseInt(PairOf); SessionState.EraseInt(PairFirst); SessionState.EraseInt(PairSecond); }

        /// <summary>One of the two fields of the benchmark.</summary>
        void PairField(string key, GameObject now, string name, Color accent)
        {
            var r = GUILayoutUtility.GetRect(0, 24, GUILayout.ExpandWidth(true));
            var w = Mathf.Min(r.width * .42f, Mathf.Max(S.Name.CalcSize(new GUIContent(T("ui.bench.first"))).x, S.Name.CalcSize(new GUIContent(T("ui.bench.second"))).x) + 16);
            S.Box(new Rect(r.x + 1, r.y + 5, 3, 14), accent, 1.5f);
            S.Text(new Rect(r.x + 10, r.y, w - 10, r.height), T(name), S.Name);
            S.Tip(new Rect(r.x, r.y, w, r.height), T(name) + "\n\n" + T(name.Replace("ui.", "tip.")));
            var next = (GameObject)EditorGUI.ObjectField(new Rect(r.x + w, r.y + 2, r.width - w, 20), now, typeof(GameObject), true);
            if (next == now) return;
            next = AvatarOf(next);
            _notAvatar = next && !PokoOptimizer.IsAvatar(next);
            if (!_notAvatar) Choose(key, next);
            _repaint();
            GUIUtility.ExitGUI();
        }

        void BenchCard(PokoOptimizedAvatar only)
        {
            // the window always has it, because both avatars can be put into its own fields
            if (!only && !_window && Problem() != null || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var (avatar, other) = Pair(only);
            var mine = avatar && PokoBench.Running && PokoBench.Avatar == avatar;
            var result = PokoBench.Of(avatar);
            if (PokoBench.Running) Loading = true;
            Card("bench", "Benchmark", mine && Closed("bench") ? T("step.bench") + "  " + (PokoBench.Progress * 100).ToString("0") + "%" : result == null || mine || result.Error.Length > 0 ? T("ui.bench.sub") : result.Date + "  ·  " + result.Seconds.ToString("0") + " s", S.Find("Profiler.GPU") ?? S.Of(PokoZone.Avatar), S.Teal, "Benchmark\n\n" + T("tip.bench"), true, null, () =>
            {
                using (new EditorGUI.DisabledScope(PokoBench.Running))
                {
                    PairField(PairFirst, avatar, "ui.bench.first", S.Grey);
                    PairField(PairSecond, other, "ui.bench.second", S.Teal);
                }
                // the same avatar twice is only a comparison when the tool is on it and works during the upload
                var twice = avatar && avatar == other && !(avatar.TryGetComponent<PokoOptimizedAvatar>(out var own) && !own.IsClone && own.Settings.Mode == PokoMode.ApplyOnUpload);
                if (_notAvatar) S.Message(T("ui.bench.notAvatar"), S.Yellow, "console.warnicon.sml");
                else if (!avatar) S.Message(T("ui.bench.noAvatar"), S.Blue, "console.infoicon.sml");
                else if (twice) S.Message(T("ui.bench.twice"), S.Yellow, "console.warnicon.sml");
                else if (!other) S.Paragraph(T("ui.bench.empty"), S.SmallWrap);
                GUILayout.Space(6);
                if (mine)
                {
                    var bar = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
                    S.Text(bar, T("step.bench") + "  " + (PokoBench.Progress * 100).ToString("0") + "%", S.Small);
                    S.Bar(GUILayoutUtility.GetRect(0, 6, GUILayout.ExpandWidth(true)), PokoBench.Progress, S.Teal);
                    GUILayout.Space(8);
                    if (S.Button(Columns(1, 28)[0], T("ui.bench.stop"), S.Look.Remove, T("tip.bench.stop"))) Later(PokoBench.Stop);
                    return;
                }
                if (result != null && result.Error.Length > 0) S.Message(PokoText.Format("ui.bench.failed", result.Error), S.Red, "console.erroricon.sml");
                else if (result != null)
                {
                    if (result.First.Length > 0)
                    {
                        var names = result.First + "  →  " + (result.Second.Length > 0 ? result.Second : T("ui.bench.now"));
                        var line = GUILayoutUtility.GetRect(0, 18, GUILayout.ExpandWidth(true));
                        S.Text(line, names, S.Small);
                        S.Tip(line, names);
                    }
                    if (result.Of != PokoBench.Mark(only ? only.Settings : Settings, other)) S.Message(T("ui.bench.old"), S.Yellow, "console.warnicon.sml");
                    Measured("cpu", result.Cpu, "ms", PokoZone.Animator, false);
                    Measured("animator", result.Animator, "ms", PokoZone.Animator, true);
                    Measured("render", result.Render, "ms", PokoZone.Mesh, true);
                    Measured("gpu", result.Gpu, "ms", PokoZone.Material, false);
                    Measured("texture", result.Texture, "MB", PokoZone.Texture, false);
                    if (result.Counted) Fold("benchNumbers", T("ui.moreNumbers"), T("tip.bench.counts"), false, () =>
                    {
                        foreach (var row in PokoStats.Rows.Where(x => x.Name != "textures"))
                            Measured(T("stat." + row.Name), T("tip.stat." + row.Name), new PokoMeasured { Before = row.Get(result.FirstStats), After = row.Get(result.SecondStats), Valid = true }, "", row.Zone, true);
                    });
                    if (result.Problem) S.Message(T("ui.bench.problem"), S.Yellow, "console.warnicon.sml");
                    if (result.Late.Length > 0) S.Message(PokoText.Format("ui.bench.late", result.Late), S.Blue, "console.infoicon.sml");
                    if (result.Compressor && result.Texture.After > result.Texture.Before) S.Message(T("ui.lacSize"), S.Yellow, "console.warnicon.sml");
                    if (result.Compressor) S.Message(T("ui.bench.compressor"), S.Blue, "console.infoicon.sml");
                    GUILayout.Space(4);
                }
                else if (avatar) S.Paragraph(T("ui.bench.none"), S.SmallWrap);
                GUILayout.Space(4);
                using (new EditorGUI.DisabledScope(!avatar || PokoBench.Running || twice))
                    if (S.Button(Columns(1, 30)[0], T(result == null ? "ui.bench.start" : "ui.bench.again"), S.Look.Primary, T("tip.bench"), S.Find("PlayButton"))) { var s = only ? only.Settings : Settings; Later(() => { if (avatar) PokoBench.Start(avatar, s, other); }); }
            });
        }

        void Measured(string name, PokoMeasured m, string unit, PokoZone zone, bool part) => Measured(T("bench." + name), T("tip.bench." + name), m, unit, zone, part);

        void Measured(string title, string tip, PokoMeasured m, string unit, PokoZone zone, bool part)
        {
            var color = ColorOf(m.Direction);
            var r = GUILayoutUtility.GetRect(0, part ? 19 : 30, GUILayout.ExpandWidth(true));
            if (!part) S.Box(new Rect(r.x, r.y + 1, r.width, r.height - 2), S.Inset, 5);
            var line = new Rect(r.x + 6, r.y, r.width - 12, r.height);
            var change = !m.Valid ? "—" : m.Direction == 0 ? T("ui.same") : m.Before <= 0 ? "+" + m.After.ToString("N0") : (m.Change < 0 ? "−" : "+") + Math.Max(1, Math.Abs(m.Change * 100)).ToString("0") + "%";
            var used = Mathf.Max(56, color == null ? S.PillWidth(change) : S.Pill(line, change, color.Value, !part));
            if (color == null) S.Text(new Rect(line.xMax - S.PillWidth(change), line.y, S.PillWidth(change), line.height), change, S.NameCenter);
            var left = part ? 24 : 0;
            if (!part) S.Icon(new Rect(line.x, line.y + 7, 16, 16), S.Of(zone));
            var format = unit == "" ? "N0" : unit == "MB" ? "N1" : m.Before < 1 ? "0.000" : "0.00";
            var numbers = m.Valid ? m.Before.ToString(format) + "  →  " + m.After.ToString(format) + " " + unit : T("ui.bench.missing");
            var style = part ? S.SmallRight : S.NumberRight;
            var w = Mathf.Min(style.CalcSize(new GUIContent(numbers)).x + 4, line.width * .62f);
            S.Text(new Rect(line.xMax - used - w - 6, line.y, w, line.height), numbers, style, color == null ? (Color?)null : S.Ink(color.Value));
            S.Text(new Rect(line.x + 22 + left - (part ? 22 : 0), line.y, line.width - used - w - 30 - (part ? 2 : 0), line.height), title, part ? S.Small : S.NameBold);
            S.Tip(r, title + "\n" + numbers + "\n\n" + tip);
        }
    }
}
