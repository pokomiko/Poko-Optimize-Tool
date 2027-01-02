using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using S = PokoOptimizedTool.PokoStyle;

namespace PokoOptimizedTool
{
    internal sealed partial class PokoPanel
    {
        /// <summary>What is on the avatar right now. Counted once and again when the avatar changes, because large avatars take a moment.</summary>
        sealed class Scan
        {
            /// <summary>See <see cref="MarkOf"/>.</summary>
            public int Mark;
            public GameObject Avatar; public PokoStats Stats; public List<Family> Families = new List<Family>();
            /// <summary>The avatar is made for Quest.</summary>
            public bool Quest;
            /// <summary>VRCFury is on it.</summary>
            public bool Fury;
            PokoParts _parts;
            public PokoParts Parts => _parts ?? (_parts = new PokoParts(Avatar));
            long _estimate = -1, _packed = -1;
            /// <summary>The size of the file before there was a build, see <see cref="PokoSize"/>.</summary>
            public long Estimate => _estimate >= 0 ? _estimate : _estimate = Parts.FileBytes;
            /// <summary>The same for the download.</summary>
            public long Packed => _packed >= 0 ? _packed : _packed = Parts.PackedBytes;
            HashSet<Texture2D> _textures;

            /// <summary>True when anything on the avatar uses this texture, also particles and materials that only an animation puts on.</summary>
            public bool Uses(Texture2D t)
            {
                if (_textures == null) _textures = new HashSet<Texture2D>(EditorUtility.CollectDependencies(new UnityEngine.Object[] { Avatar }).OfType<Texture2D>());
                return _textures.Contains(t);
            }

            Texture2D[] _pictures;
            /// <summary>The textures of all materials of the avatar. Icons of menus and scripts are not among them, they are never changed.</summary>
            public Texture2D[] Pictures()
            {
                return _pictures ?? (_pictures = EditorUtility.CollectDependencies(new UnityEngine.Object[] { Avatar }).OfType<Material>()
                    .SelectMany(m => m.GetTexturePropertyNames().Select(m.GetTexture)).OfType<Texture2D>().Where(t => AssetDatabase.GetAssetPath(t).Contains("/"))
                    .Distinct().OrderBy(t => t.name, StringComparer.OrdinalIgnoreCase).ToArray());
            }
        }

        /// <summary>Materials with the same kind of shader.</summary>
        sealed class Family { public string Name, State; public List<(Material m, int slots)> Materials = new List<(Material, int)>(); }

        // the last run of this session, also when it failed and left no files behind
        static readonly Dictionary<int, PokoReport> Last = new Dictionary<int, PokoReport>();
        readonly Dictionary<string, PokoReport> _reports = new Dictionary<string, PokoReport>();
        Scan _scan;
        double _markTime;
        PokoOptimizedAvatar[] _clones = new PokoOptimizedAvatar[0];
        PokoReport _upload;
        PokoUploadCount.Plan _plan;
        /// <summary>The numbers of the forecast are from before the last change. Read before the layout, so that one frame always shows the same.</summary>
        bool _planWaits;
        List<PokoFury.Issue> _issues = new List<PokoFury.Issue>();
        List<PokoOthers.Found> _allOthers = new List<PokoOthers.Found>();
        /// <summary>The other optimizers that keep their work.</summary>
        List<PokoOthers.Found> _others => _allOthers.Where(o => !PokoOthers.Replaces(Settings, o.Kind)).ToList();
        string Replaced => string.Join(", ", _allOthers.Where(o => PokoOthers.Replaces(Settings, o.Kind)).Select(o => o.Name).Distinct());
        List<PokoHint> _hints = new List<PokoHint>(), _questHints = new List<PokoHint>();
        /// <summary>The clone has textures for the other platform.</summary>
        bool _adapts;
        double _hintsTime, _hintsPause;
        GameObject _hintsOf;
        GameObject _issuesOf;
        double _issuesTime;
        // these are about the whole project, and there is a new panel whenever the avatar is selected
        static string[] _unused = new string[0];
        static string _unusedOf;
        static long _unusedSize;
        string _slowOf, _planProblem;
        double _slowTime, _planTime;
        /// <summary>It is time for what looks at files or searches through the scene.</summary>
        bool _slow;
        string _uploadOf = "";
        bool _fromUpload;
        Vector2 _debugScroll;
        string[] _debugLines;
        string _debugOf;

        /// <summary>Looks for clones and for the last upload. Only before the layout, so that one frame always shows the same things.</summary>
        void Refresh()
        {
            _clones = Avatar ? PokoPreview.Clones(Avatar).OrderByDescending(c => c.Folder, StringComparer.Ordinal).ToArray() : new PokoOptimizedAvatar[0];
            Settings.Renew();
            RefreshScan();
            var now = EditorApplication.timeSinceStartup;
            var what = (Avatar ? Avatar.GetInstanceID() : 0) + "|" + (Outfit ? Outfit.GetInstanceID() : 0) + "|" + _simple + "|" + string.Join(",", _clones.Select(c => c.GetInstanceID() + c.Folder));
            _slow = what != _slowOf || now - _slowTime >= 1;
            if (_slow) { _slowOf = what; _slowTime = now; }
            if (_window) RefreshOutfit();
            // the simple view does not show them
            if (_slow && !_simple) RefreshLeftovers();
            if (_slow) RefreshPictures();
            RefreshPlan(now);
            _planWaits = _plan != null && _plan.Waits;
            RefreshIssues();
            if (!_slow) return;
            // the avatar itself or its clone, whichever was uploaded last
            var built = new[] { Avatar, _clones.Length > 0 ? _clones[0].gameObject : null }.Where(g => g).Select(g => (avatar: g, file: PokoUpload.ReportPath(g.name)))
                .Where(x => File.Exists(x.file)).Select(x => (x.avatar, time: File.GetLastWriteTimeUtc(x.file))).OrderByDescending(x => x.time).ToArray();
            var of = string.Join("|", built.Select(x => x.avatar.GetInstanceID() + ":" + x.avatar.name + ":" + x.time.Ticks));
            if (of == _uploadOf) return;
            _uploadOf = of;
            _upload = built.Select(x => PokoUpload.LastOf(x.avatar)).FirstOrDefault(r => r != null);
        }

        /// <summary>The SDK can fail to count an avatar. The rest of the panel has to work anyway, so then it is asked again after a while.</summary>
        void RefreshPlan(double now)
        {
            if (!PokoOptimizer.IsAvatar(Avatar)) { _plan = null; return; }
            if (now < _planTime) return;
            try { _plan = PokoUploadCount.Of(Avatar, true); _planProblem = null; }
            catch (Exception e)
            {
                _plan = null; _planTime = now + 5;
                if (_planProblem == e.Message) return;
                _planProblem = e.Message;
                Debug.LogWarning($"[{PokoInfo.Title}] The PhysBones could not be counted in advance: {e}");
            }
        }

        /// <summary>Counts again when something was added, taken away or exchanged in the scene, otherwise the numbers would be those of the avatar as it was.</summary>
        void RefreshScan()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_scan == null || !Avatar || _scan.Avatar != Avatar || now - _markTime < 1) return;
            _markTime = now;
            if (_scan.Mark == MarkOf(Avatar)) return;
            _scan = null; _outfitStats = null;
        }

        /// <summary>Another number when the avatar consists of something else. Much faster than counting.</summary>
        static int MarkOf(GameObject avatar)
        {
            unchecked
            {
                var mark = avatar.GetComponentsInChildren<Component>(true).Length;
                var materials = new HashSet<Material>();
                void Add(UnityEngine.Object o) => mark = mark * 31 + (o ? o.GetInstanceID() : 0);
                foreach (var r in avatar.GetComponentsInChildren<Renderer>(true))
                {
                    if (PokoStats.EditorOnly(r.transform, avatar.transform)) continue;
                    Add(r);
                    Add(r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null);
                    foreach (var m in r.sharedMaterials) { Add(m); if (m) materials.Add(m); }
                }
                // the same materials can get another shader or other textures, and the same texture another size
                foreach (var m in materials)
                {
                    Add(m.shader);
                    foreach (var n in m.GetTexturePropertyNameIDs())
                    {
                        if (!m.HasProperty(n) || !(m.GetTexture(n) is Texture t) || !t) continue;
                        Add(t);
                        mark = ((mark * 31 + t.width) * 31 + t.height) * 31 + (int)t.graphicsFormat;
                    }
                }
                if (!avatar.TryGetComponent<VRCAvatarDescriptor>(out var d)) return mark;
                void Changed(UnityEngine.Object o) { Add(o); mark = mark * 31 + (o ? EditorUtility.GetDirtyCount(o) : 0); }
                if (d.customExpressions) Changed(d.expressionParameters);
                if (d.baseAnimationLayers != null) foreach (var l in d.baseAnimationLayers) Changed(l.animatorController);
                return mark;
            }
        }

        /// <summary>Looks again after a moment, so that an object leaves the list when it is repaired.</summary>
        void RefreshIssues()
        {
            var now = EditorApplication.timeSinceStartup;
            if (_issuesOf == Avatar && now - _issuesTime < 1) return;
            _issuesOf = Avatar; _issuesTime = now;
            var avatar = PokoOptimizer.IsAvatar(Avatar) ? Avatar : null;
            _issues = PokoFury.Find(avatar);
            _allOthers = PokoOthers.Find(avatar);
            RefreshHints(avatar, now);
        }

        /// <summary>This takes longer on a large avatar, so there it is not done as often.</summary>
        void RefreshHints(GameObject avatar, double now)
        {
            if (_hintsOf == Avatar && now - _hintsTime < _hintsPause) return;
            _hintsOf = Avatar;
            var own = Component;
            var clone = own && own.IsClone ? own : _clones.FirstOrDefault();
            _hints = avatar ? PokoHints.Find(avatar) : new List<PokoHint>();
            // an avatar for the PC that is about to be uploaded for Quest has the same problems there
            _questHints = avatar && (Mobile || PokoPixels.Mobile) ? PokoQuest.Find(avatar, Problem() != null ? null : Mobile ? Ranks() : Measure(true)) : new List<PokoHint>();
            _adapts = clone && PokoAdapt.Wrong(clone.gameObject, PokoPixels.Mobile).Count > 0;
            _hintsTime = EditorApplication.timeSinceStartup;
            _hintsPause = Math.Max(2, (_hintsTime - now) * 40);
        }

        /// <summary>The avatar decides which limits are shown, not the platform Unity is set to: those of Quest and phones for an avatar made for Quest, those of the PC for every other one.</summary>
        bool Mobile => Avatar && Look().Quest;

        /// <summary>Says what the avatar is made for, and so by which limits the numbers beside it are judged.</summary>
        float Platform(Rect right, bool strong = false) => S.Pill(right, Mobile ? "Quest" : "PC", Mobile ? S.Purple : S.Blue, strong, T(Mobile ? "tip.quest" : "tip.pc"));

        PokoReport ReportOf(PokoOptimizedAvatar clone)
        {
            if (!clone) return null;
            if (!_reports.TryGetValue(clone.Folder ?? "", out var r)) _reports[clone.Folder ?? ""] = r = PokoPreview.Report(clone);
            return r;
        }

        // ---------------------------------------------------------------- materials

        Scan Look()
        {
            if (_scan != null && _scan.Avatar == Avatar) return _scan;
            _scan = new Scan { Avatar = Avatar, Mark = Avatar ? MarkOf(Avatar) : 0, Stats = PokoStats.Measure(Avatar), Quest = PokoQuest.Is(Avatar), Fury = PokoParameters.HasFury(Avatar) };
            var slots = new Dictionary<Material, int>();
            foreach (var r in Avatar.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is SkinnedMeshRenderer || r is MeshRenderer) || PokoStats.EditorOnly(r.transform, Avatar.transform)) continue;
                foreach (var m in r.sharedMaterials) if (m) slots[m] = slots.TryGetValue(m, out var n) ? n + 1 : 1;
            }
            var families = new Dictionary<string, Family>();
            foreach (var kv in slots)
            {
                var shader = PokoShader.Of(kv.Key);
                var locked = shader.WhyNotPack(kv.Key, new HashSet<string>()) == "why.locked";
                var name = !shader.Packs ? kv.Key.shader.name : locked ? shader.Family + " (Locked)" : shader.Family;
                if (!families.TryGetValue(name, out var f)) families[name] = f = new Family { Name = name, State = locked ? "locked" : shader.Packs ? "packs" : "same" };
                f.Materials.Add((kv.Key, kv.Value));
            }
            foreach (var f in families.Values) f.Materials = f.Materials.OrderByDescending(x => x.slots).ThenBy(x => x.m.name, StringComparer.Ordinal).ToList();
            _scan.Families = families.Values.OrderBy(f => f.State == "packs" ? 0 : f.State == "locked" ? 1 : 2).ThenByDescending(f => f.Materials.Count).ToList();
            return _scan;
        }

        void MaterialCard()
        {
            if (Problem() != null) return;
            var scan = Look();
            Card("materials", T("ui.materials"), PokoText.Format("ui.materialCount", scan.Families.Sum(f => f.Materials.Count), scan.Families.Sum(f => f.Materials.Sum(m => m.slots))), S.Of(typeof(Material)), S.Pink, T("tip.materials"), false, null, () =>
            {
                foreach (var f in scan.Families)
                {
                    var head = GUILayoutUtility.GetRect(0, 22, GUILayout.ExpandWidth(true));
                    var used = S.Pill(head, T("ui.family." + f.State), f.State == "packs" ? S.Green : f.State == "locked" ? S.Yellow : S.Grey, false, T("tip.family." + f.State));
                    S.Icon(new Rect(head.x, head.y + 3, 16, 16), S.Of(typeof(Shader)));
                    S.Text(new Rect(head.x + 21, head.y, head.width - used - 27, head.height), f.Name, S.NameBold);
                    S.Tip(new Rect(head.x, head.y, head.width - used - 6, head.height), f.Name + "\n" + PokoText.Format("ui.materialCount", f.Materials.Count, f.Materials.Sum(m => m.slots)));
                    var all = IsOpen("family." + f.Name, false);
                    const float size = 42, gap = 5;
                    var per = Mathf.Max(1, Mathf.FloorToInt((Inner + gap) / (size + gap)));
                    var most = all ? f.Materials.Count : Mathf.Min(f.Materials.Count, per * 2);
                    var rest = f.Materials.Count - most;
                    if (rest > 0) { most--; rest++; }
                    var cells = most + (rest > 0 || all && f.Materials.Count > per * 2 ? 1 : 0);
                    var area = GUILayoutUtility.GetRect(0, Mathf.CeilToInt((float)cells / per) * (size + gap), GUILayout.ExpandWidth(true));
                    for (var i = 0; i < cells; i++)
                    {
                        var r = new Rect(area.x + i % per * (size + gap), area.y + i / per * (size + gap), size, size);
                        if (i >= most)
                        {
                            S.Box(r, S.Inset, 5);
                            S.Text(r, rest > 0 ? "+" + rest : "−", S.NameCenter);
                            if (S.Click(r, rest > 0 ? PokoText.Format("ui.more", rest) : T("ui.closeAll"))) { SetOpen("family." + f.Name, !all); GUIUtility.ExitGUI(); }
                            continue;
                        }
                        var (m, slots) = f.Materials[i];
                        Thumb(r, m, slots > 1 ? "×" + slots : null, m ? m.name + "\n" + m.shader.name + "\n" + T("stat.slots") + ": " + slots : null);
                    }
                    GUILayout.Space(5);
                }
                var b = GUILayoutUtility.GetRect(0, 22, GUILayout.ExpandWidth(true));
                if (S.Button(new Rect(b.x, b.y, Mathf.Min(160, b.width), 22), T("ui.rescan"), S.Look.Quiet, T("tip.rescan"), S.Find("Refresh"))) { _scan = null; _outfitStats = null; GUIUtility.ExitGUI(); }
            });
        }

        /// <summary>A small picture of a material. A click shows it in the project.</summary>
        void Thumb(Rect r, Material m, string mark, string tip)
        {
            S.Box(r, S.Inset, 5);
            if (m && Event.current.type == EventType.Repaint)
            {
                Texture t = AssetPreview.GetAssetPreview(m);
                if (!t) { t = AssetPreview.GetMiniThumbnail(m); if (AssetPreview.IsLoadingAssetPreview(m.GetInstanceID())) Loading = true; }
                S.Icon(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), t);
            }
            else if (!m) S.Icon(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), S.Of(typeof(Material)), .4f);
            S.Frame(r, S.CardEdge, 5);
            if (mark != null)
            {
                var w = S.Tiny.CalcSize(new GUIContent(mark)).x + 6;
                var c = new Rect(r.xMax - w - 1, r.yMax - 14, w, 13);
                S.Box(c, new Color(0, 0, 0, .68f), 4);
                S.Text(c, mark, S.TinyCenter, Color.white);
            }
            if (S.Click(r, tip) && m) EditorGUIUtility.PingObject(m);
        }

        // ---------------------------------------------------------------- result

        static string Percent(double before, double after, out Color color)
        {
            var change = before <= 0 ? 0 : (after - before) / before * 100;
            color = change <= -.5 ? S.Green : change >= .5 ? S.Red : S.Grey;
            return Math.Abs(change) < .5 ? T("ui.same") : (change < 0 ? "−" : "+") + Math.Abs(change).ToString("0") + "%";
        }

        void ResultCard(PokoOptimizedAvatar only)
        {
            var clone = only ? only : _clones.FirstOrDefault();
            var own = ReportOf(clone);
            var upload = _upload;
            var showUpload = upload != null && (own == null || _fromUpload);
            var report = showUpload ? upload : own;
            Card("result", T("ui.result"), report == null ? null : report.Date + "  ·  " + report.Preset + "  ·  " + report.Seconds.ToString("0.0") + " s", S.Find("Profiler.CPU") ?? S.Of(typeof(GameObject)), S.Purple, T("tip.result"), true, r =>
            {
                if (own == null || upload == null) return report == null ? 0 : S.Pill(r, T(showUpload ? "ui.fromUpload" : "ui.fromClone"), showUpload ? S.Green : S.Blue, false, T(showUpload ? "tip.fromUpload" : "tip.fromClone"));
                string a = T("ui.fromClone"), b = T("ui.fromUpload");
                float wa = S.PillWidth(a) + 6, wb = S.PillWidth(b) + 6;
                var ra = new Rect(r.xMax - wa - wb - 4, r.y + 8, wa, 20); var rb = new Rect(r.xMax - wb, r.y + 8, wb, 20);
                if (S.Button(ra, a, showUpload ? S.Look.Quiet : S.Look.Primary, T("tip.fromClone"))) { _fromUpload = false; GUIUtility.ExitGUI(); }
                if (S.Button(rb, b, showUpload ? S.Look.Primary : S.Look.Quiet, T("tip.fromUpload"))) { _fromUpload = true; GUIUtility.ExitGUI(); }
                return wa + wb + 4;
            }, () =>
            {
                if (report == null)
                {
                    GUILayout.Space(4);
                    S.Paragraph(T("ui.noResult"), S.SmallCenter);
                    GUILayout.Space(4);
                    return;
                }
                if (!string.IsNullOrEmpty(report.Error)) { S.Message(report.Error, S.Red, "console.erroricon.sml"); return; }
                string Skipped(PokoReport of) { var all = string.Join(", ", of.Skipped.Select(l => T(l.Args[0].Substring(1))).Distinct()); return all.Length > 0 ? PokoText.Format("ui.skipped", all) : ""; }
                var skipped = Skipped(report);
                if (skipped.Length > 0) S.Message(skipped, S.Orange, "console.warnicon.sml");
                // what went wrong while uploading must not wait until somebody looks for it
                if (!showUpload && IsLater(upload, report))
                {
                    var failed = !string.IsNullOrEmpty(upload.Error) ? upload.Error : Skipped(upload);
                    if (failed.Length > 0) S.Message(T("ui.fromUpload") + ": " + failed, string.IsNullOrEmpty(upload.Error) ? S.Orange : S.Red, string.IsNullOrEmpty(upload.Error) ? "console.warnicon.sml" : "console.erroricon.sml");
                }
                if (!showUpload && _adapts) S.Message(T("ui.otherPlatform"), S.Yellow, "console.warnicon.sml");
                if (!only && !showUpload && clone && !SameChoices(clone.Settings, Settings, !Component || Settings.Mode == PokoMode.CreateClone)) S.Message(T("ui.changed"), S.Yellow, "console.warnicon.sml");
                if (_others.Count > 0 && report.After != null) S.Message(PokoText.Format("ui.others.result", string.Join(", ", _others.Select(o => o.Name).Distinct())), S.Yellow, "console.warnicon.sml");
                if (!showUpload && clone) Pictures(clone);
                Tiles(report, showUpload);
                if (report.After != null && !_simple) { GUILayout.Space(4); Limits(report.After, T("ui.limits") + " · " + T("ui.after")); }
                GUILayout.Space(2);
                if (!showUpload && clone) CloneTools(clone, only);
                if (_simple) return;
                GUILayout.Space(2);
                Lists(report, showUpload ? null : clone.Folder);
            });
        }

        /// <param name="id">Only a clone can keep the avatar ID or lose it. An upload always has the one of the avatar.</param>
        static bool SameChoices(PokoSettings a, PokoSettings b, bool id) => PokoPreview.Choices(a) == PokoPreview.Choices(b) && (!id || a.KeepAvatarId == b.KeepAvatarId);

        /// <summary>The dates have no seconds, so within the same minute the upload counts as the later one.</summary>
        static bool IsLater(PokoReport upload, PokoReport own) => upload != null && string.CompareOrdinal(upload.Date, own.Date) >= 0;

        /// <summary>The report for the debug view: what went wrong comes first.</summary>
        static PokoReport ForDebug(PokoReport last, PokoReport upload, PokoReport own, bool fromUpload)
        {
            if (!string.IsNullOrEmpty(last?.Error)) return last;
            return own == null || upload != null && (fromUpload || !string.IsNullOrEmpty(upload.Error) && IsLater(upload, own)) ? upload : own;
        }

        void Tiles(PokoReport report, bool uploaded)
        {
            if (report.Before == null || report.After == null) return;
            var rows = PokoStats.Rows.Where(r => r.Main).ToArray();
            var per = Inner > 540 ? 3 : 2;
            for (var i = 0; i < rows.Length; i += per)
            {
                var cells = Columns(per, 64);
                for (var k = 0; k < per && i + k < rows.Length; k++)
                {
                    var row = rows[i + k]; var r = cells[k]; var accent = S.ColorOf(row.Zone);
                    double before = row.Get(report.Before), after = row.Get(report.After);
                    // the menus of Modular Avatar only become layers during the upload
                    var later = !uploaded && row.Zone == PokoZone.Animator;
                    var change = Percent(before, after, out var color);
                    if (later) { change = T("ui.onUpload"); color = S.Purple; }
                    S.Box(r, S.Inset, 6);
                    S.Icon(new Rect(r.x + 8, r.y + 6, 16, 16), S.Of(row.Zone));
                    var used = S.Pill(new Rect(r.x, r.y + 5, r.width - 7, 18), change, color, !later && color == S.Green);
                    S.Text(new Rect(r.x + 28, r.y + 5, r.width - used - 34, 18), T("stat." + row.Name), S.Small);
                    var old = Show(row, before);
                    var small = S.Small.CalcSize(new GUIContent(old + "  →  ")).x;
                    S.Text(new Rect(r.x + 9, r.y + 27, small, 20), old + "  →  ", S.Small);
                    S.Text(new Rect(r.x + 9 + small, r.y + 26, r.width - small - 14, 20), later ? "…" : Show(row, after), S.Number);
                    S.Bar(new Rect(r.x + 9, r.y + 53, r.width - 18, 5), before <= 0 || later ? 1 : (float)(after / before), later ? S.Grey : accent);
                    S.Tip(r, T("stat." + row.Name) + "\n" + T("ui.before") + ": " + old + "\n" + T("ui.after") + ": " + (later ? T("ui.onUpload") : Show(row, after)) + "\n\n" + T("tip.stat." + row.Name));
                }
                GUILayout.Space(6);
            }
            if (_simple) return;
            Fold("numbers", T("ui.moreNumbers"), T("tip.result"), false, () =>
            {
                foreach (var row in PokoStats.Rows.Where(x => !x.Main))
                {
                    double before = row.Get(report.Before), after = row.Get(report.After);
                    var r = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
                    var used = S.Pill(r, Percent(before, after, out var color), color);
                    S.Icon(new Rect(r.x, r.y + 3, 14, 14), S.Of(row.Zone));
                    var numbers = Show(row, before) + "  →  " + Show(row, after);
                    var w = S.NumberRight.CalcSize(new GUIContent(numbers)).x + 4;
                    S.Text(new Rect(r.xMax - Mathf.Max(used, 62) - w - 6, r.y, w, r.height), numbers, S.NumberRight);
                    S.Text(new Rect(r.x + 20, r.y, r.width - Mathf.Max(used, 62) - w - 30, r.height), T("stat." + row.Name), S.Name);
                    S.Tip(r, T("stat." + row.Name) + "\n\n" + T("tip.stat." + row.Name));
                }
            });
        }

        void CloneTools(PokoOptimizedAvatar clone, PokoOptimizedAvatar only)
        {
            var source = clone.Source;
            var cells = Columns(only ? 2 : 3, 26);
            var i = 0;
            if (!only && S.Button(cells[i++], T("ui.select"), S.Look.Normal, T("tip.select"))) Later(() => Select(clone ? clone.gameObject : null));
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(clone.Folder)))
                if (S.Button(cells[i++], T("ui.files"), S.Look.Normal, T("tip.files"))) EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(clone.Folder));
            using (new EditorGUI.DisabledScope(!source))
            {
                var shown = !source || PokoPreview.IsShown(source);
                if (S.Button(cells[i], T(shown ? "ui.hideOriginal" : "ui.showOriginal"), S.Look.Normal, T("tip.hideOriginal"))) PokoPreview.Show(source, !shown);
            }
            GUILayout.Space(5);
            var auto = !only && Component && Settings.Mode == PokoMode.ApplyOnUpload;
            var advice = auto ? "ui.uploadAuto" : HasId(clone.gameObject) ? "ui.uploadSame" : "ui.uploadNew";
            S.Message(T(advice) + "\n" + T("ui.tryFirst"), S.Blue, "console.infoicon.sml");
        }

        static bool HasId(GameObject g)
        {
            var c = g.GetComponents<Component>().FirstOrDefault(x => PokoUsage.IsType(x, "PipelineManager"));
            if (!c) return false;
            using (var so = new SerializedObject(c)) return !string.IsNullOrEmpty(so.FindProperty("blueprintId")?.stringValue);
        }

        void Lists(PokoReport report, string folder)
        {
            var done = report.Lines.Where(l => l.Kind != PokoLineKind.Kept).ToArray();
            var kept = report.Lines.Where(l => l.Kind == PokoLineKind.Kept).ToArray();
            Fold("done", PokoText.Format("ui.done", done.Length), null, true, () =>
            {
                if (done.Length == 0) S.Paragraph(T("ui.nothing"), S.SmallWrap);
                foreach (var zone in done.GroupBy(l => l.Zone).OrderBy(g => g.Key))
                {
                    var many = zone.Count() > 6;
                    var id = "done." + zone.Key;
                    var all = !many || IsOpen(id, false);
                    ZoneLine(zone.Key, zone.Count());
                    foreach (var l in all ? zone : zone.Take(5)) LineOf(l.Text, S.ColorOf(zone.Key), l.Kind == PokoLineKind.Note);
                    if (many) More(id, all, zone.Count() - 5);
                    GUILayout.Space(5);
                }
                if (report.LooksChecked > 0) LineOf(PokoText.Format("ui.looks", report.LooksChecked, report.LooksUndone), S.Green, false);
            });
            if (report.Textures.Count > 0) Fold("textures", PokoText.Format("ui.textures", report.Textures.Count), T("tip.textures"), false, () =>
            {
                const int few = 8;
                var all = IsOpen("textures.all", false);
                var sorted = report.Textures.OrderByDescending(t => t.Before - t.After).ToArray();
                foreach (var t in all ? sorted : sorted.Take(few)) TextureRow(t);
                if (sorted.Length > few) More("textures.all", all, sorted.Length - few);
            });
            if (report.Merged.Count > 0) Fold("merged", PokoText.Format("ui.merged", report.Merged.Count), T("tip.merged"), false, () => { foreach (var m in report.Merged) MergedRow(m, folder); });
            if (kept.Length > 0) Fold("kept", PokoText.Format("ui.kept", kept.Length), T("tip.kept"), false, () =>
            {
                foreach (var zone in kept.GroupBy(l => l.Zone).OrderBy(g => g.Key))
                {
                    ZoneLine(zone.Key, zone.Count());
                    // one line per reason is easier to read than one line per mesh
                    foreach (var why in zone.GroupBy(l => l.Args.Length > 1 ? l.Args[1] : "").OrderByDescending(g => g.Count()))
                        LineOf(T(why.Key.TrimStart('@')) + ": " + string.Join(", ", why.Select(l => l.Args[0])), S.Grey, false);
                    GUILayout.Space(5);
                }
            });
        }

        static void ZoneLine(PokoZone zone, int count)
        {
            var r = GUILayoutUtility.GetRect(0, 21, GUILayout.ExpandWidth(true));
            S.Badge(new Rect(r.x, r.y + 2, 17, 17), S.Of(zone), S.ColorOf(zone));
            var name = T("zone." + zone);
            S.Text(new Rect(r.x + 23, r.y, r.width - 60, r.height), name, S.NameBold);
            S.Text(new Rect(r.x + 23 + S.NameBold.CalcSize(new GUIContent(name)).x + 6, r.y, 40, r.height), count.ToString(), S.Small);
        }

        void LineOf(string text, Color accent, bool note)
        {
            var width = Inner - 24;
            var height = S.SmallWrap.CalcHeight(new GUIContent(text), width) + 4;
            var r = GUILayoutUtility.GetRect(0, height, GUILayout.ExpandWidth(true));
            if (note) S.Icon(new Rect(r.x + 2, r.y + 2, 13, 13), S.Find("console.infoicon.sml"));
            else S.Box(new Rect(r.x + 6, r.y + 7, 5, 5), accent, 2.5f);
            S.Text(new Rect(r.x + 18, r.y + 1, r.width - 18, height), text, S.SmallWrap, S.TextColor);
        }

        void More(string id, bool all, int rest)
        {
            var r = GUILayoutUtility.GetRect(0, 18, GUILayout.ExpandWidth(true));
            var b = new Rect(r.x + 18, r.y, 110, 16);
            S.Text(b, all ? T("ui.closeAll") : PokoText.Format("ui.more", rest), S.Small, S.Ink(S.Blue));
            if (S.Click(b)) { SetOpen(id, !all); GUIUtility.ExitGUI(); }
        }

        void MergedRow(PokoMerged m, string folder)
        {
            const float size = 30, gap = 3;
            var r = GUILayoutUtility.GetRect(0, size + 20, GUILayout.ExpandWidth(true));
            S.Text(new Rect(r.x, r.y, r.width, 15), m.Owner + "  (" + m.Sources.Length + " → 1)", S.Small);
            var most = Mathf.Max(1, Mathf.FloorToInt((Inner - 80 - size * 2) / (size + gap)));
            var shown = Mathf.Min(m.Sources.Length, most);
            var x = r.x;
            for (var i = 0; i < shown; i++, x += size + gap) Thumb(new Rect(x, r.y + 16, size, size), Load(m.Sources[i]), null, Path.GetFileNameWithoutExtension(m.Sources[i]));
            if (shown < m.Sources.Length) { S.Text(new Rect(x, r.y + 16, 26, size), "+" + (m.Sources.Length - shown), S.Small); x += 26; }
            S.Text(new Rect(x + 4, r.y + 16, 20, size), "→", S.NumberPlain);
            Thumb(new Rect(x + 28, r.y + 16, size, size), folder == null ? null : Load(folder + "/" + m.Result + ".mat"), null, m.Result);
        }

        static string Mb(long bytes) => (bytes / 1048576f).ToString(bytes < 1 << 20 ? "0.00" : "0.0");

        /// <summary>Textures on the left became smaller, or share an Atlas now.</summary>
        void TextureRow(PokoTextureLine t)
        {
            const float size = 30, gap = 3; const int most = 3;
            var one = t.From.Count == 1 && t.To.Count == 1;
            var r = GUILayoutUtility.GetRect(0, size + 7, GUILayout.ExpandWidth(true));
            S.RowHover(r);
            var used = S.Pill(new Rect(r.x, r.y + 8, r.width - 2, 20), Percent(t.Before, t.After, out var color), color);
            var x = r.x + 2;
            for (var i = 0; i < Math.Min(most, t.From.Count); i++, x += size + gap)
            {
                var image = t.From[i]; var b = new Rect(x, r.y + 3, size, size);
                S.Box(b, S.Inset, 4);
                S.Icon(new Rect(b.x + 1, b.y + 1, size - 2, size - 2), string.IsNullOrEmpty(image.Path) ? S.Of(PokoZone.Texture) : AssetDatabase.GetCachedIcon(image.Path) ?? S.Of(PokoZone.Texture));
                S.Frame(b, S.CardEdge, 4);
                if (S.Click(b, Line(image)) && !string.IsNullOrEmpty(image.Path)) EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(image.Path));
            }
            if (t.From.Count > most) { S.Text(new Rect(x, r.y + 3, 24, size), "+" + (t.From.Count - most), S.Small); x += 24; }
            var rest = new Rect(x + 4, r.y + 3, r.xMax - x - used - 12, size);
            var numbers = Mb(t.Before) + " → " + Mb(t.After) + " MB";
            S.Text(new Rect(rest.x, rest.y, rest.width, 16), one ? t.From[0].Name : t.Owner, S.Name);
            var sizes = one ? Size(t.From[0]) + " → " + Size(t.To[0]) : t.From.Count + " → " + t.To.Count;
            // the formats are in the tip as well
            if (one && S.Small.CalcSize(new GUIContent(sizes + "   " + numbers)).x > rest.width) sizes = Pixels(t.From[0]) + " → " + Pixels(t.To[0]);
            S.Text(new Rect(rest.x, rest.y + 15, rest.width, 15), sizes + "   " + numbers, S.Small);
            const int lines = 12;
            string All(List<PokoImage> images) => string.Join("\n", images.OrderByDescending(i => i.Bytes).Take(lines).Select(Line)) + (images.Count > lines ? "\n" + PokoText.Format("ui.more", images.Count - lines) : "");
            S.Tip(rest, (one ? t.From[0].Name : t.Owner) + "\n\n" + All(t.From) + "\n\n→\n\n" + All(t.To));
        }

        static string Pixels(PokoImage i) => i.Width + "×" + i.Height;
        static string Size(PokoImage i) => Pixels(i) + " " + i.Format;
        static string Line(PokoImage i) => i.Name + "   " + Size(i) + "   " + Mb(i.Bytes) + " MB";

        readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

        Material Load(string path)
        {
            if (_materials.TryGetValue(path, out var m) && m) return m;
            return _materials[path] = path.StartsWith("Assets/", StringComparison.Ordinal) || path.StartsWith("Packages/", StringComparison.Ordinal) ? AssetDatabase.LoadAssetAtPath<Material>(path) : null;
        }

        // ---------------------------------------------------------------- debug

        void DebugCard(PokoOptimizedAvatar only)
        {
            if (!ShowDebug) return;
            var clone = only ? only : _clones.FirstOrDefault();
            PokoReport last = null;
            if (Avatar) Last.TryGetValue(Avatar.GetInstanceID(), out last);
            var report = ForDebug(last, _upload, ReportOf(clone), _fromUpload);
            var bench = BenchForDebug();
            var of = PokoText.Language + "|" + (Avatar ? Avatar.GetInstanceID() : 0) + "|" + PokoPreview.Choices(Settings) + Settings.Mode + "|" + report?.Date + report?.Mode + report?.Seconds + "|" + bench?.Date + bench?.Seconds + "|" + _scan?.Mark;
            if (_debugLines == null || _debugOf != of) { _debugOf = of; _debugLines = DebugText(report).Replace("\r", "").Split('\n'); _debugScroll = Vector2.zero; }
            Card("debug", T("ui.debug"), null, S.Find("UnityEditor.ConsoleWindow"), S.Grey, T("tip.debug"), true, r =>
            {
                var b = new Rect(r.xMax - 76, r.y + 7, 76, 22);
                if (S.Button(b, T("ui.copy"), S.Look.Primary, T("tip.copy"))) EditorGUIUtility.systemCopyBuffer = string.Join("\n", _debugLines);
                return 76;
            }, () =>
            {
                // only the visible lines are drawn: one text field can not hold a report of this length
                const float line = 15;
                var view = GUILayoutUtility.GetRect(0, 280, GUILayout.ExpandWidth(true));
                S.Box(view, S.Inset, 4);
                view = new Rect(view.x + 4, view.y + 4, view.width - 6, view.height - 6);
                var wide = Mathf.Min(4000, _debugLines.Max(l => l.Length) * 7.4f + 20);
                _debugScroll = GUI.BeginScrollView(view, _debugScroll, new Rect(0, 0, Mathf.Max(wide, view.width - 16), _debugLines.Length * line));
                var from = Mathf.Max(0, Mathf.FloorToInt(_debugScroll.y / line));
                for (var i = from; i < Mathf.Min(_debugLines.Length, from + Mathf.CeilToInt(view.height / line) + 1); i++)
                {
                    var t = _debugLines[i];
                    var color = t.StartsWith("==", StringComparison.Ordinal) ? S.Ink(S.Blue) : t.StartsWith("ERROR", StringComparison.Ordinal) ? S.Ink(S.Red) : S.TextColor;
                    S.Text(new Rect(2, i * line, 4000, line), t, S.Mono, color);
                }
                GUI.EndScrollView();
            });
        }

        PokoBenchResult BenchForDebug() => PokoBench.Of(Pair(Component && Component.IsClone ? Component : null).first);

        /// <summary>Everything needed to find out why something did not work: versions, settings, numbers and the whole report.</summary>
        string DebugText(PokoReport report)
        {
            var sb = new StringBuilder();
            var s = Settings;
            sb.AppendLine("== " + PokoInfo.Title + " v" + PokoInfo.Version);
            sb.AppendLine("  Unity " + Application.unityVersion + ", " + EditorUserBuildSettings.activeBuildTarget + ", " + PokoText.Language);
            foreach (var p in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Where(p => Known.Any(k => p.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)).OrderBy(p => p.name)) sb.AppendLine("  " + p.name + " " + p.version);
            sb.AppendLine("  upload runs inside NDMF: " + PokoUpload.HandledByNdmf);
            sb.AppendLine().AppendLine("== Settings");
            sb.AppendLine("  " + (Component ? "component on the avatar" : "window only") + ", " + s.Mode + ", " + s.Preset + ", CheckLook " + s.CheckLook + ", KeepMmd " + s.KeepMmd + ", KeepAvatarId " + s.KeepAvatarId);
            sb.AppendLine("  ON:  " + string.Join(", ", Fields.Keys.Where(n => Get(s.Options, n))));
            sb.AppendLine("  OFF: " + string.Join(", ", Fields.Keys.Where(n => !Get(s.Options, n))));
            sb.AppendLine("  excluded: " + (s.Excluded.Count == 0 ? "-" : string.Join(", ", s.Excluded.Select(g => g ? Way(g) : "(missing)"))));
            sb.AppendLine("  textures left as they are: " + (s.KeptTextures.Count == 0 ? "-" : string.Join(", ", s.KeptTextures.Select(t => t ? t.name : "(missing)"))));
            sb.AppendLine("  graphics: " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsDeviceType + ", " + PlayerSettings.colorSpace);
            if (Problem() == null || Avatar && PokoOptimizer.IsAvatar(Avatar))
            {
                var scan = Look();
                sb.AppendLine().AppendLine("== Avatar now: " + Avatar.name);
                sb.AppendLine("  " + string.Join(", ", PokoStats.Rows.Select(r => r.Name + " " + r.Get(scan.Stats).ToString("0.#"))));
                foreach (var f in scan.Families) sb.AppendLine("  " + f.Name + ": " + f.Materials.Count + " materials, " + f.Materials.Sum(m => m.slots) + " slots (" + f.State + ")");
            }
            var bench = BenchForDebug();
            if (bench != null) sb.AppendLine().AppendLine("== Benchmark").AppendLine(bench.ToText());
            sb.AppendLine().AppendLine("== Report");
            sb.AppendLine(report == null ? "  none yet" : report.ToText());
            return sb.ToString();
        }

        static readonly string[] Known = { "vrchat", "vrcfury", "modular-avatar", "ndmf", "avatar-optimizer", "d4rk", "avatar-compressor", "texslim", "liltoon", "nontoon", "poiyomi", "thry", "pcss", "light-limit" };
    }
}
