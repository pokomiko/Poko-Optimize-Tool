using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using S = PokoOptimizedTool.PokoStyle;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Everything the user sees, from the preset to the result. The window and the inspector of the component both draw this panel.
    /// Settings come from the component when the avatar has one, otherwise from the window.
    /// </summary>
    internal sealed partial class PokoPanel
    {
        /// <summary>The preset that is marked as the best choice.</summary>
        internal const PokoPreset Best = PokoPreset.Medium;
        const string FoldPref = "PokoOptimizedTool.Fold.";

        static readonly (PokoZone zone, string[] options)[] Zones =
        {
            (PokoZone.Mesh, new[] { nameof(PokoOptions.MergeMeshes), nameof(PokoOptions.MergeStaticMeshes), nameof(PokoOptions.RemoveBlendShapes), nameof(PokoOptions.MergeSameShapes), nameof(PokoOptions.RemoveHiddenPolygons) }),
            (PokoZone.Material, new[] { nameof(PokoOptions.MergeSlots), nameof(PokoOptions.MergeMaterials) }),
            (PokoZone.Texture, new[] { nameof(PokoOptions.PackTextures), nameof(PokoOptions.FitTextures), nameof(PokoOptions.ShrinkTextures), nameof(PokoOptions.CompactFormats), nameof(PokoOptions.RemoveUnusedTextures) }),
            (PokoZone.Bone, new[] { nameof(PokoOptions.RemoveBones), nameof(PokoOptions.RemoveEndBones) }),
            (PokoZone.PhysBone, new[] { nameof(PokoOptions.RemoveUnusedPhysBones), nameof(PokoOptions.MergePhysBones), nameof(PokoOptions.MergeGrabbable), nameof(PokoOptions.StopHiddenPhysBones) }),
            (PokoZone.Animator, new[] { nameof(PokoOptions.MergeToggleLayers), nameof(PokoOptions.RemoveUselessLayers) }),
            (PokoZone.Avatar, new[] { nameof(PokoOptions.RemoveUnusedObjects) })
        };

        static readonly Dictionary<string, FieldInfo> Fields = typeof(PokoOptions).GetFields().ToDictionary(f => f.Name);

        readonly bool _window;
        readonly Action _repaint;
        /// <summary>Used while the avatar has no component.</summary>
        readonly PokoSettings _own;
        readonly Action _saveOwn;
        float _width = 400, _measured = 400;

        public GameObject Avatar;
        /// <summary>Pictures of materials are made in the background. While this is true the panel should be drawn again soon.</summary>
        public bool Loading { get; private set; }

        PokoOptimizedAvatar Component => Avatar && Avatar.TryGetComponent<PokoOptimizedAvatar>(out var c) ? c : null;
        PokoSettings Settings { get { var c = Component; return c ? c.Settings : _own; } }

        public PokoPanel(bool window, Action repaint, PokoSettings own = null, Action saveOwn = null)
        {
            _window = window; _repaint = repaint; _own = own ?? new PokoSettings(); _saveOwn = saveOwn;
            // with the default of 50 the pictures of a large avatar push each other out and never finish loading
            AssetPreview.SetPreviewTextureCacheSize(512);
        }

        static string T(string key) => PokoText.Get(key);

        // ---------------------------------------------------------------- frame

        public void Draw()
        {
            // a forecast that waits for the avatar to stay the same has to be asked for again as well
            if (Event.current.type == EventType.Repaint) Loading = _plan != null && _plan.Waits;
            // the width only changes before a layout, otherwise layout and drawing could disagree about the number of columns
            if (Event.current.type == EventType.Layout) { _width = _measured; _simple = IsSimple(); Refresh(); PokoUpdate.Check(); }
            Content();
            PokoTip.Draw(_width);
        }

        void Content()
        {
            var probe = GUILayoutUtility.GetRect(0, 0, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint && Mathf.Abs(probe.width - _width) > .5f) { _measured = probe.width; _repaint(); }

            Hero();
            GUILayout.Space(8);
            ViewSwitch();
            NewVersion();
            if (_window) AvatarCard();
            var component = Component;
            if (component && component.IsClone) { if (_window) OutfitCard(); CloneView(component); return; }
            if (!_window && Problem() is string p) { Padded(() => S.Message(T(p), S.Yellow, "console.warnicon.sml")); GUILayout.Space(6); }
            // first everything about the whole avatar with its buttons, then the single outfit
            PresetCard();
            if (_simple)
            {
                ExcludedCard();
                Actions();
                if (_window) OutfitCard();
                if (_clones.Length > 0 || _upload != null) ResultCard(null);
                Footer();
                return;
            }
            ModeCard();
            Actions();
            if (_window) OutfitCard();
            BenchCard(null);
            ResultCard(null);
            ExcludedCard();
            Section(T("ui.options"), T(AllOpen ? "ui.closeAll" : "ui.openAll"), T("tip.openAll"), () => { var open = !AllOpen; foreach (var z in Zones) SetOpen("zone." + z.zone, open); });
            foreach (var z in Zones) ZoneCard(z.zone, z.options);
            MaterialCard();
            SafetyCard();
            DebugCard(null);
            Footer();
        }

        /// <summary>The optimized copy has nothing to set up: only what was done, and the way back.</summary>
        void CloneView(PokoOptimizedAvatar clone)
        {
            Padded(() => S.Message(clone.Source ? PokoText.Format("ui.isClone", clone.Source.name) : T("ui.isLostClone"), S.Blue, "console.infoicon.sml"));
            GUILayout.Space(6);
            Padded(() =>
            {
                Issues();
                Hints();
                Others();
                var r = Columns(_simple ? 2 : 3, 30);
                using (new EditorGUI.DisabledScope(!clone.Source))
                    if (S.Button(r[0], T("ui.toOriginal"), S.Look.Primary, T("tip.toOriginal"))) { var s = clone.Source; Later(() => Select(s)); }
                var stays = Stays(clone);
                using (new EditorGUI.DisabledScope(stays != null))
                    if (S.Button(r[1], T("ui.revert"), S.Look.Remove, T(stays ?? "tip.revert"), S.Find("TreeEditor.Trash"))) Later(() => RevertClones(new[] { clone }, clone.Source, null));
                if (_simple) return;
                DebugButton(r[2]);
                Leftovers();
            });
            GUILayout.Space(8);
            if (!_simple) BenchCard(clone);
            ResultCard(clone);
            if (!_simple) DebugCard(clone);
            Footer();
        }

        /// <summary>Why this clone can not be taken away, as a text key. Null when it can. Unity does not destroy a file, and Prefab Mode needs its root.</summary>
        static string Stays(Component clone) => EditorApplication.isPlayingOrWillChangePlaymode ? "ui.playMode" : EditorUtility.IsPersistent(clone) ? "ui.prefabFile" : PokoFiles.IsPrefabRoot(clone.gameObject) ? "ui.revertMode" : null;

        string Problem()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "ui.playMode";
            if (PokoOptimizer.IsAvatar(Avatar) && Avatar.scene.IsValid() && !EditorUtility.IsPersistent(Avatar)) return null;
            return _window ? "ui.noAvatar" : EditorUtility.IsPersistent(Avatar) && PokoOptimizer.IsAvatar(Avatar) ? "ui.prefabFile" : "ui.notRoot";
        }

        /// <summary>Dialogs and long work must not run in the middle of drawing.</summary>
        void Later(Action work) => EditorApplication.delayCall += () => { try { work(); } finally { _slowOf = null; _planTime = 0; } _repaint(); };

        void Change(Action<PokoSettings> edit)
        {
            var c = Component;
            if (!c) { edit(_own); _saveOwn?.Invoke(); _repaint(); return; }
            Undo.RecordObject(c, PokoInfo.Title);
            edit(c.Settings);
            EditorUtility.SetDirty(c);
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            _repaint();
        }

        // ---------------------------------------------------------------- layout helpers

        float Inner => Mathf.Max(120, _width - 36);

        static Rect[] Columns(int count, float height, float gap = 6)
        {
            var r = GUILayoutUtility.GetRect(0, height, GUILayout.ExpandWidth(true));
            var w = (r.width - gap * (count - 1)) / count;
            return Enumerable.Range(0, count).Select(i => new Rect(Mathf.Round(r.x + i * (w + gap)), r.y, Mathf.Round(w), height)).ToArray();
        }

        /// <summary>Places for large buttons: beside each other, or below each other where the panel is too narrow for that.</summary>
        Rect[] Choices(int count, Func<float, bool> fits, Func<float, float> height)
        {
            var w = (Inner - 6 * (count - 1)) / count;
            if (fits(w)) return Columns(count, height(w));
            return Enumerable.Range(0, count).Select(i =>
            {
                if (i > 0) GUILayout.Space(6);
                return Columns(1, height(Inner))[0];
            }).ToArray();
        }

        static void Padded(Action content)
        {
            EditorGUILayout.BeginVertical(S.Card);
            content();
            EditorGUILayout.EndVertical();
        }

        static bool IsOpen(string id, bool usual) => EditorPrefs.GetBool(FoldPref + id, usual);
        static void SetOpen(string id, bool open) => EditorPrefs.SetBool(FoldPref + id, open);
        /// <summary>A closed card shows its choice in the header.</summary>
        static bool Closed(string id) => !IsOpen(id, true);
        static bool AllOpen => Zones.All(z => IsOpen("zone." + z.zone, false));

        /// <summary>A box with a colored edge, an icon and a title. <paramref name="right"/> draws at the right end of the header and returns the width it used.</summary>
        void Card(string id, string title, string sub, Texture icon, Color accent, string tip, bool usuallyOpen, Func<Rect, float> right, Action content)
        {
            PokoTip.Accent = accent;
            var box = EditorGUILayout.BeginVertical(S.Card);
            S.Box(box, S.CardBack, 6);
            S.Frame(box, S.CardEdge, 6);
            S.Box(new Rect(box.x + 1, box.y + 4, 3, box.height - 8), accent, 1.5f);
            var open = IsOpen(id, usuallyOpen);
            var h = GUILayoutUtility.GetRect(0, 36, GUILayout.ExpandWidth(true));
            S.RowHover(new Rect(h.x + 1, h.y + 1, h.width - 2, h.height - 2));
            S.Badge(new Rect(h.x + 8, h.y + 6, 24, 24), icon, accent);
            var end = h.xMax - 8;
            if (Event.current.type == EventType.Repaint) EditorStyles.foldout.Draw(new Rect(end - 13, h.y + 11, 14, 14), GUIContent.none, false, false, open, false);
            end -= 18;
            if (right != null) { var used = right(new Rect(h.x + 40, h.y, end - h.x - 40, h.height)); if (used > 0) end -= used + 8; }
            var x = h.x + 40;
            var both = !string.IsNullOrEmpty(sub);
            S.Text(new Rect(x, h.y + (both ? 3 : 0), end - x, both ? 17 : h.height), title, S.Title);
            if (both) S.Text(new Rect(x, h.y + 18, end - x, 15), sub, S.Small);
            var area = new Rect(h.x, h.y, end - h.x, h.height);
            if (S.Click(area, tip) || S.Click(new Rect(h.xMax - 26, h.y, 26, h.height), tip)) { SetOpen(id, open = !open); GUIUtility.ExitGUI(); }
            if (open)
            {
                S.Divider();
                EditorGUILayout.BeginVertical(S.Body);
                content();
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>A line of text between cards, with a small button at the end.</summary>
        void Section(string title, string button, string tip, Action click)
        {
            Padded(() =>
            {
                var r = GUILayoutUtility.GetRect(0, 24, GUILayout.ExpandWidth(true));
                var w = Mathf.Min(r.width * .5f, S.PillWidth(button) + 14);
                S.Text(new Rect(r.x + 4, r.y, r.width - w - 10, r.height), title, S.Title);
                if (S.Button(new Rect(r.xMax - w, r.y + 2, w, 20), button, S.Look.Quiet, tip)) click();
            });
        }

        /// <summary>A smaller fold inside a card.</summary>
        void Fold(string id, string title, string tip, bool usuallyOpen, Action content)
        {
            var open = IsOpen(id, usuallyOpen);
            var r = GUILayoutUtility.GetRect(0, 24, GUILayout.ExpandWidth(true));
            S.RowHover(r);
            if (Event.current.type == EventType.Repaint) EditorStyles.foldout.Draw(new Rect(r.x + 2, r.y + 5, 14, 14), GUIContent.none, false, false, open, false);
            S.Text(new Rect(r.x + 19, r.y, r.width - 20, r.height), title, S.NameBold);
            if (S.Click(r, tip)) { SetOpen(id, !open); GUIUtility.ExitGUI(); }
            if (!open) return;
            EditorGUILayout.BeginVertical(S.Fold);
            content();
            EditorGUILayout.EndVertical();
        }

        // ---------------------------------------------------------------- top

        void Hero()
        {
            var r = GUILayoutUtility.GetRect(0, 56, GUILayout.ExpandWidth(true));
            var all = new Rect(r.x, r.y, r.width, r.height + 30);
            S.Box(all, S.HeroBack);
            S.Icon(new Rect(r.x + 10, r.y + 9, 40, 40), S.Logo);
            var version = "v" + PokoInfo.Version;
            var used = S.Pill(new Rect(r.x, r.y + 11, r.width - 10, 20), version, S.Pink, true, T("tip.version"));
            S.Text(new Rect(r.x + 59, r.y + 8, r.width - 59 - used - 16, 26), PokoInfo.Title, S.Hero);
            S.Text(new Rect(r.x + 59, r.y + 33, r.width - 65, 16), T("ui.tagline"), S.HeroSub);
            S.Tip(new Rect(r.x + 59, r.y + 8, r.width - 59 - used - 16, 42), T("ui.tagline"));

            var row = GUILayoutUtility.GetRect(0, 30, GUILayout.ExpandWidth(true));
            var count = PokoText.LanguageNames.Length;
            var w = (row.width - 20) / count;
            for (var i = 0; i < count; i++)
            {
                var b = new Rect(row.x + 10 + w * i + 1, row.y + 2, w - 2, 20);
                var chosen = (int)PokoText.Language == i;
                S.Box(b, chosen ? S.Pastel : S.Inset, 10);
                S.Text(b, PokoText.LanguageNames[i], S.SmallCenter, chosen ? S.OnPastel : S.TextColor);
                if (S.Click(b, T("tip.language"))) { PokoText.Language = (PokoLanguage)i; GUIUtility.keyboardControl = 0; _repaint(); }
            }
            // one color for every zone
            for (var i = 0; i < Zones.Length; i++) S.Box(new Rect(row.x + row.width * i / Zones.Length, row.yMax - 3, row.width / Zones.Length + 1, 3), S.ColorOf(Zones[i].zone));
        }

        /// <summary>Tells about a newer version, until it is installed or the user hides it.</summary>
        void NewVersion()
        {
            var newer = PokoUpdate.Newer;
            if (newer == null) return;
            Padded(() => S.Message(PokoText.Format("ui.update", newer, PokoInfo.Version) + "\n" + T(PokoUpdate.FromVcc ? "ui.update.vcc" : "ui.update.package"), S.Blue, "console.infoicon.sml", () =>
            {
                GUILayout.Space(6);
                var r = GUILayoutUtility.GetRect(0, 22, GUILayout.ExpandWidth(true));
                string open = T("ui.update.open"), hide = T("ui.update.hide");
                var half = (r.width - 6) / 2;
                float a = Mathf.Min(half, S.PillWidth(open) + 26), b = Mathf.Min(half, S.PillWidth(hide) + 26);
                if (S.Button(new Rect(r.x, r.y, a, r.height), open, S.Look.Primary, T("tip.update.open"))) Later(PokoUpdate.Open);
                if (S.Button(new Rect(r.x + a + 6, r.y, b, r.height), hide, S.Look.Quiet, T("tip.update.hide"))) { PokoUpdate.Hide(); GUIUtility.ExitGUI(); }
            }));
            GUILayout.Space(6);
        }

        /// <summary>A child of an avatar is fine too.</summary>
        static GameObject AvatarOf(GameObject g)
        {
            var d = g && !PokoOptimizer.IsAvatar(g) ? g.GetComponentInParent<VRC.SDK3.Avatars.Components.VRCAvatarDescriptor>(true) : null;
            return d ? d.gameObject : g;
        }

        void AvatarCard()
        {
            var problem = Problem();
            Card("avatar", Step(1, T("ui.avatar")), Closed("avatar") && Avatar ? Avatar.name : null, S.Of(typeof(Avatar)), S.Teal, T("tip.avatar"), true, r =>
            {
                var c = Component;
                if (problem != null) return S.Pill(r, T("ui.state.none"), S.Grey);
                var used = c && c.IsClone ? 0 : c && c.Settings.Mode == PokoMode.ApplyOnUpload ? S.Pill(r, T("ui.state.upload"), S.Green) : _clones.Length > 0 ? S.Pill(r, T("ui.state.clone"), S.Blue) : S.Pill(r, T("ui.state.ready"), S.Green);
                if (used > 0) used += 4;
                return used + Platform(new Rect(r.x, r.y, r.width - used, r.height), true);
            }, () =>
            {
                var r = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
                var now = (GameObject)EditorGUI.ObjectField(r, Avatar, typeof(GameObject), true);
                S.Tip(r, T("tip.avatar"));
                if (now != Avatar)
                {
                    Avatar = now = AvatarOf(now);
                    _own.Excluded.RemoveAll(g => !g || !now || !g.transform.IsChildOf(now.transform));
                    if (Outfit && !EditorUtility.IsPersistent(Outfit) && PokoOutfits.AvatarOf(Outfit) != now) Outfit = null;
                    _saveOwn?.Invoke();
                    GUIUtility.ExitGUI();
                }
                if (problem != null) { GUILayout.Space(4); S.Message(T(problem), S.Blue, "console.infoicon.sml"); return; }
                GUILayout.Space(8);
                if (Look().Quest) { S.Message(T("ui.quest") + (PokoPixels.Mobile ? "" : "\n" + T("ui.quest.platform")), S.Purple, "console.infoicon.sml"); GUILayout.Space(5); }
                Rank();
                if (!_simple) Numbers();
                // the SDK counts what the upload leaves, and the rank beside it does as well
                Limits(Look().Stats, T("ui.limits"), Ranks(), _plan?.After);
                PhysBoneLimit();
                if (!_simple || TooLarge()) FileSize();
                if (!_simple) HeavyParts();
            });
        }

        /// <summary>The VRChat SDK counts before the upload is optimized. This says which number it will see.</summary>
        void PhysBoneLimit()
        {
            const int most = PokoUploadCount.Most;
            var stats = Look().Stats;
            var old = _planWaits ? "\n" + T("ui.pbWaits") : "";
            if (_plan == null)
            {
                if (stats.PhysBones > most || stats.Colliders > most) S.Message(PokoText.Format("ui.pbOver", stats.PhysBones, stats.Colliders, most), S.Orange, "console.warnicon.sml");
            }
            else if (!_plan.Fits) S.Message(PokoText.Format("ui.tooManyPb", _plan.After, _plan.CollidersAfter, most) + old, S.Red, "console.erroricon.sml");
            else if (_plan.After < _plan.Before && (!_simple || _plan.Before > most)) S.Message(PokoText.Format("ui.sdkCount", _plan.Before, _plan.After, most) + old, S.Green, "console.infoicon.sml");
        }

        /// <summary>The avatar as it is now, in six small fields.</summary>
        void Numbers()
        {
            var stats = Look().Stats;
            var rows = PokoStats.Rows.Where(x => x.Main).ToArray();
            var per = Inner > 780 ? 6 : Inner > 350 ? 3 : 2;
            for (var i = 0; i < rows.Length; i += per)
            {
                var cells = Columns(per, 34, 5);
                for (var k = 0; k < per && i + k < rows.Length; k++)
                {
                    var row = rows[i + k]; var c = cells[k];
                    S.Box(c, S.Inset, 5);
                    S.Icon(new Rect(c.x + 6, c.y + 8, 18, 18), S.Of(row.Zone));
                    var rank = RankOf(Ranks(), row.Name);
                    if (rank != null) S.Icon(new Rect(c.xMax - 20, c.y + 4, 14, 14), PokoRanks.IconOf(rank.Rating));
                    S.Text(new Rect(c.x + 30, c.y + 2, c.width - (rank != null ? 52 : 32), 17), Show(row, row.Get(stats)), S.NameBold);
                    S.Text(new Rect(c.x + 30, c.y + 17, c.width - 32, 14), T("stat." + row.Name), S.Tiny);
                    S.Tip(c, T("stat." + row.Name) + "\n\n" + T("tip.stat." + row.Name) + (rank != null ? "\n\n" + RankTip(rank) : ""));
                }
                GUILayout.Space(5);
            }
        }

        static string Show(PokoStats.Row row, double value) => value.ToString(row.Name == "textures" ? "N1" : "N0");

        // ---------------------------------------------------------------- choices

        void ModeCard()
        {
            var settings = Settings; var component = Component;
            Card("mode", T("ui.mode"), Closed("mode") ? T("mode." + (component ? settings.Mode : PokoMode.CreateClone)) : null, S.Find("Settings") ?? S.Of(typeof(GameObject)), S.Blue, null, true, null, () =>
            {
                var modes = new[] { PokoMode.CreateClone, PokoMode.ApplyOnUpload };
                var cells = Choices(2, w => modes.All(m => S.TileFits(w, T("mode." + m), true)), w => modes.Max(m => S.TileHeight(w, T("mode." + m + ".sub"), true, false)));
                for (var i = 0; i < 2; i++)
                {
                    var mode = modes[i];
                    // without the component nothing happens on upload
                    var chosen = mode == PokoMode.ApplyOnUpload ? component && settings.Mode == mode : !component || settings.Mode == mode;
                    if (S.Tile(cells[i], T("mode." + mode), T("mode." + mode + ".sub"), chosen, i == 0 ? S.Blue : S.Green, T("tip.mode." + mode), i == 0 ? S.Of(typeof(GameObject)) : S.Find("CloudConnect") ?? S.Of(typeof(GameObject))) && !chosen) Choose(mode);
                }
            });
        }

        void Choose(PokoMode mode)
        {
            if (mode == PokoMode.ApplyOnUpload && !Component)
            {
                if (Problem() != null) { _repaint(); return; }
                var c = Undo.AddComponent<PokoOptimizedAvatar>(Avatar);
                c.Settings = _own.Copy();
            }
            Change(s => s.Mode = mode);
            GUIUtility.ExitGUI();
        }

        void PresetCard()
        {
            var settings = Settings;
            Card("preset", Step(2, T("ui.preset")), _window ? T("ui.preset.avatar") : null, S.Find("Favorite") ?? S.Of(typeof(GameObject)), S.Yellow, null, true, r => settings.Preset == PokoPreset.Custom ? S.Pill(r, T("preset.Custom"), S.Purple, true, T("tip.preset.Custom")) : Closed("preset") ? S.Pill(r, T("preset." + settings.Preset), PresetColor(settings.Preset)) : 0, () =>
            {
                PresetTiles(settings.Preset, p => Change(s => { s.Preset = p; s.Options = PokoOptions.For(p); }));
            });
        }

        static Color PresetColor(PokoPreset p) => p == PokoPreset.Low ? S.Teal : p == PokoPreset.High ? S.Orange : S.Green;

        /// <summary>The three presets side by side, for the avatar and for a single outfit.</summary>
        void PresetTiles(PokoPreset current, Action<PokoPreset> choose)
        {
            var presets = new[] { PokoPreset.Low, PokoPreset.Medium, PokoPreset.High };
            var cells = Choices(3, w => presets.All(p => S.TileFits(w, T("preset." + p), false, p == Best ? PokoText.Recommend : null)), w => presets.Max(p => S.TileHeight(w, T("preset." + p + ".sub"), false, p == Best)));
            for (var i = 0; i < 3; i++)
            {
                var p = presets[i];
                if (S.Tile(cells[i], T("preset." + p), T("preset." + p + ".sub"), current == p, PresetColor(p), T("preset." + p) + "\n\n" + T("tip.preset." + p), null, p == Best ? PokoText.Recommend : null, T("tip.recommend")))
                    choose(p);
            }
        }

        static bool Get(PokoOptions o, string name) => (bool)Fields[name].GetValue(o);

        void Set(IEnumerable<string> names, Func<string, bool> value) => Change(s =>
        {
            foreach (var n in names) Fields[n].SetValue(s.Options, value(n));
            var now = JsonUtility.ToJson(s.Options);
            s.Preset = new[] { PokoPreset.Low, PokoPreset.Medium, PokoPreset.High }.Where(p => JsonUtility.ToJson(PokoOptions.For(p)) == now).DefaultIfEmpty(PokoPreset.Custom).First();
        });

        /// <summary>False when this setting can not do anything because the one it builds on is off.</summary>
        static bool Works(PokoOptions o, string name)
        {
            switch (name)
            {
                case nameof(PokoOptions.MergeStaticMeshes): return o.MergeMeshes;
                case nameof(PokoOptions.MergeSameShapes): return o.MergeMeshes || o.RemoveBlendShapes;
                case nameof(PokoOptions.RemoveHiddenPolygons): return o.RemoveBlendShapes;
                case nameof(PokoOptions.MergeGrabbable): return o.MergePhysBones;
                default: return true;
            }
        }

        void ZoneCard(PokoZone zone, string[] options)
        {
            var o = Settings.Options; var accent = S.ColorOf(zone);
            var on = options.Count(n => Get(o, n));
            Card("zone." + zone, T("zone." + zone), T("zone." + zone + ".sub"), S.Of(zone), accent, T("zone." + zone) + "\n\n" + string.Join("\n", options.Select(n => "• " + T("opt." + n))), false, r =>
            {
                var s = new Rect(r.xMax - 32, r.y, 32, r.height);
                S.Switch(s, on > 0, accent);
                if (S.Click(s, T("zone." + zone)))
                {
                    var usual = PokoOptions.For(Best);
                    Set(options, n => on == 0 && (Get(usual, n) || !options.Any(x => Get(usual, x))));
                }
                return 40 + S.Pill(new Rect(r.x, r.y, r.width - 40, r.height), PokoText.Format("ui.on", on, options.Length), on > 0 ? accent : S.Grey);
            }, () => { foreach (var n in options) OptionRow(n, Get(o, n), Works(o, n), accent, v => Set(new[] { n }, _ => v)); });
        }

        void OptionRow(string name, bool on, bool works, Color accent, Action<bool> set)
        {
            var text = PokoText.FirstLine("tip." + name);
            var left = 44f;
            var width = Inner - left - 4;
            var title = S.NameBoldWrap.CalcHeight(new GUIContent(T("opt." + name)), width);
            var height = title + S.SmallWrap.CalcHeight(new GUIContent(text), width) + 13;
            var r = GUILayoutUtility.GetRect(0, height, GUILayout.ExpandWidth(true));
            using (new EditorGUI.DisabledScope(!works))
            {
                S.RowHover(r);
                S.Switch(new Rect(r.x + 4, r.y + 5, 32, 18), on, accent);
                S.Text(new Rect(r.x + left, r.y + 5, r.width - left - 4, title), T("opt." + name), S.NameBoldWrap);
                S.Text(new Rect(r.x + left, r.y + 6 + title, r.width - left - 4, height - title - 8), text, S.SmallWrap);
                if (S.Click(r, T("opt." + name) + "\n\n" + T("tip." + name))) set(!on);
            }
        }

        void SafetyCard()
        {
            var s = Settings;
            Card("safety", T("ui.safety"), null, S.Find("TestPassed"), S.Green, T("tip.safety"), true, null, () =>
            {
                OptionRow("CheckLook", s.CheckLook, true, S.Green, v => Change(x => x.CheckLook = v));
                OptionRow("KeepMmd", s.KeepMmd, true, S.Green, v => Change(x => x.KeepMmd = v));
                OptionRow("InPlayMode", s.InPlayMode, Component && s.Mode == PokoMode.ApplyOnUpload, S.Green, v => Change(x => x.InPlayMode = v));
                OptionRow("ReplaceOthers", s.ReplaceOthers, s.Options.MergeMeshes && s.Options.MergeToggleLayers || s.Options.FitTextures || s.Options.ShrinkTextures, S.Green, v => Change(x => x.ReplaceOthers = v));
                OptionRow("KeepAvatarId", s.KeepAvatarId, !Component || s.Mode == PokoMode.CreateClone, S.Green, v => Change(x => x.KeepAvatarId = v));
            });
        }

        void ExcludedCard()
        {
            var count = Settings.Excluded.Count + Settings.KeptTextures.Count;
            var id = Folded("excluded");
            Card(id, T("ui.excluded"), IsOpen(id, !_simple) ? null : T("ui.excluded.sub"), S.Find("SceneViewVisibility") ?? S.Of(typeof(GameObject)), S.Red, T("tip.excluded"), !_simple, r => count > 0 ? S.Pill(r, count.ToString(), S.Red) : 0, () =>
            {
                Collect(s => s.Excluded, o => o is GameObject g ? g : o is Component c ? c.gameObject : null, CanExclude, g => Avatar && g.transform.IsChildOf(Avatar.transform), () => Avatar.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject), Way, "ui.drop", "tip.excluded", "tip.removeExcluded");
                GUILayout.Space(10);
                var head = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
                S.Icon(new Rect(head.x + 2, head.y + 2, 15, 15), S.Of(PokoZone.Texture));
                S.Text(new Rect(head.x + 22, head.y, head.width - 22, head.height), T("ui.keptTextures"), S.NameBold);
                S.Tip(head, T("tip.keptTextures"));
                GUILayout.Space(3);
                Collect(s => s.KeptTextures, o => o as Texture2D, t => t && !Settings.KeptTextures.Contains(t), t => Problem() != null || Look().Uses(t), () => Look().Pictures(), t => t.name + "\n" + t.width + " × " + t.height + " " + t.format + "\n" + AssetDatabase.GetAssetPath(t), "ui.dropTexture", "tip.keptTextures", "tip.removeKept");
            });
        }

        /// <summary>A list that takes things by drag and drop, from a picker, from the selection of the editor or from a search by name.</summary>
        /// <param name="all">Everything on the avatar that the search can find.</param>
        void Collect<TItem>(Func<PokoSettings, List<TItem>> of, Func<UnityEngine.Object, TItem> read, Func<TItem, bool> allowed, Func<TItem, bool> onAvatar, Func<IEnumerable<TItem>> all, Func<TItem, string> way, string drop, string tip, string tipRemove) where TItem : UnityEngine.Object
        {
            var list = of(Settings);
            for (var i = 0; i < list.Count; i++)
            {
                var item = list[i]; var at = i;
                var r = GUILayoutUtility.GetRect(0, 24, GUILayout.ExpandWidth(true));
                S.RowHover(r);
                S.Icon(new Rect(r.x + 4, r.y + 4, 16, 16), item is Texture2D t ? t : S.Of(typeof(TItem)));
                var end = r.xMax - 26;
                if (S.Button(new Rect(r.xMax - 22, r.y + 3, 20, 18), "×", S.Look.Remove, T(tipRemove))) { Change(s => of(s).RemoveAt(at)); GUIUtility.ExitGUI(); }
                if (!item || !onAvatar(item)) end -= S.Pill(new Rect(r.x, r.y, end - r.x, r.height), T("ui.notOnAvatar"), S.Yellow) + 6;
                S.Text(new Rect(r.x + 25, r.y, end - r.x - 25, r.height), item ? item.name : "-", S.Name);
                if (item && S.Click(new Rect(r.x, r.y, end - r.x, r.height), way(item))) EditorGUIUtility.PingObject(item);
            }
            if (list.Count > 0) GUILayout.Space(4);
            var area = GUILayoutUtility.GetRect(0, 34, GUILayout.ExpandWidth(true));
            var over = area.Contains(Event.current.mousePosition);
            var dragged = DragAndDrop.objectReferences.Select(read).Where(allowed).Distinct().ToArray();
            S.Box(area, over && dragged.Length > 0 ? S.A(S.Red, .20f) : S.Inset, 5);
            S.Frame(area, over && dragged.Length > 0 ? S.Red : S.CardEdge, 5);
            S.Text(new Rect(area.x + 8, area.y, area.width * .5f - 10, area.height), T(drop), S.SmallWrapMiddle);
            S.Tip(new Rect(area.x, area.y, area.width * .5f, area.height), T(tip));
            const float button = 24;
            var ready = Problem() == null;
            var searching = ready && _searchIn == drop;
            var find = new Rect(area.xMax - button * 2 - 12, area.y + 7, button, 20);
            var plus = new Rect(area.xMax - button - 8, area.y + 7, button, 20);
            using (new EditorGUI.DisabledScope(!ready))
            {
                if (S.Button(find, "", searching ? S.Look.Primary : S.Look.Quiet, T("tip.search"), S.Find("Search Icon"))) { Search(searching ? null : drop); GUIUtility.ExitGUI(); }
                if (S.Button(plus, "", S.Look.Quiet, T("tip.addSelected"), S.Find("Toolbar Plus")))
                {
                    var selected = Selection.objects.Select(read).Where(allowed).Distinct().ToArray();
                    if (selected.Length > 0) Change(s => of(s).AddRange(selected)); else Search(drop);
                    GUIUtility.ExitGUI();
                }
            }
            var picked = (TItem)EditorGUI.ObjectField(new Rect(area.x + area.width * .5f, area.y + 8, find.x - area.x - area.width * .5f - 6, 18), null, typeof(TItem), typeof(TItem) == typeof(GameObject));
            if (allowed(picked)) { Change(s => of(s).Add(picked)); GUIUtility.ExitGUI(); }
            if (searching) Found(all, allowed, way, item => Change(s => of(s).Add(item)));
            if (!over || dragged.Length == 0) return;
            if (Event.current.type == EventType.DragUpdated) { DragAndDrop.visualMode = DragAndDropVisualMode.Link; Event.current.Use(); }
            else if (Event.current.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                Event.current.Use();
                Change(s => of(s).AddRange(dragged));
                GUIUtility.ExitGUI();
            }
        }

        bool CanExclude(GameObject g) => g && Avatar && g != Avatar && g.transform.IsChildOf(Avatar.transform) && !Settings.Excluded.Contains(g);
        string Way(GameObject g) => Avatar && g.transform.IsChildOf(Avatar.transform) ? AnimationUtility.CalculateTransformPath(g.transform, Avatar.transform) : g.name;

        // ---------------------------------------------------------------- actions

        void Actions()
        {
            var problem = Problem(); var component = Component; var settings = Settings;
            var clones = _clones;
            var upload = component && settings.Mode == PokoMode.ApplyOnUpload;
            Padded(() =>
            {
                var root = PokoFiles.IsPrefabRoot(Avatar);
                if (root) { S.Message(T("ui.prefabMode"), S.Yellow, "console.warnicon.sml"); GUILayout.Space(6); }
                Issues();
                Hints();
                Others();
                using (new EditorGUI.DisabledScope(problem != null || root))
                {
                    var name = (Avatar ? Avatar.name : "Avatar") + PokoInfo.CloneSuffix;
                    var text = T(upload ? clones.Length > 0 ? "ui.previewAgain" : "ui.preview" : clones.Length > 0 ? "ui.again" : "ui.create");
                    if (S.Button(Columns(1, 40)[0], text, S.Look.Primary, PokoText.Format(upload ? "tip.preview" : "tip.create", name), S.Find("PlayButton"), true)) Later(Create);
                }
                // a button that does nothing only confuses
                if (_simple && clones.Length == 0 && !component) return;
                GUILayout.Space(6);
                var r = Columns(_simple ? 1 : 2, 28);
                using (new EditorGUI.DisabledScope(problem != null || clones.Length == 0 && !component))
                    if (S.Button(r[0], T("ui.revert"), S.Look.Remove, T(clones.Length == 0 && !component ? "tip.revertNothing" : "tip.revert"), S.Find("TreeEditor.Trash"))) { var a = Avatar; Later(() => RevertClones(clones, a, component)); }
                if (_simple) return;
                DebugButton(r[1]);
                Leftovers();
            });
        }

        /// <summary>One box for everything that can stop the upload, with and without this tool. Every object has its own line.</summary>
        void Issues()
        {
            if (_issues.Count > 0) Listed(PokoText.Format("ui.issues", _issues.Count), S.Red, "console.erroricon.sml", _issues, i => (i.Object, i.Name, i.Text, i.Tip));
        }

        /// <summary>What does not work on Quest, and mistakes in the avatar that this tool leaves as they are.</summary>
        void Hints()
        {
            if (_questHints.Count > 0) Listed(PokoText.Format("ui.quest.issues", _questHints.Count), S.Orange, "console.warnicon.sml", _questHints, h => (h.Object, h.Name, h.Text, h.Tip));
            if (_simple) { Notes(); return; }
            if (_hints.Count > 0) Listed(PokoText.Format("ui.hints", _hints.Count), S.Yellow, "console.warnicon.sml", _hints, h => (h.Object, h.Name, h.Text, h.Tip));
        }

        /// <summary>Other optimizers get some steps for themselves, and what they do is missing in the numbers of this panel.</summary>
        void Others()
        {
            if (!_simple && Replaced.Length > 0) { S.Message(PokoText.Format("ui.others.replaced", Replaced), S.Blue, "console.infoicon.sml"); GUILayout.Space(6); }
            // an object can be deleted a moment before the list is made again
            if (!_simple && _others.Count > 0) Listed(T("ui.others"), S.Yellow, "console.warnicon.sml", _others, o => (o.Object, o.Name, T("other." + o.Kind), o.Name + (o.Object ? "  ·  " + o.Object.name : "") + "\n\n" + T("tip.other." + o.Kind)));
            // the textures that are shrunk here are on the exception list of Avatar Compressor, see PokoUpload.ExcludeFromCompressor
            var options = Settings.Options;
            if (!options.FitTextures && !options.ShrinkTextures || _others.All(x => x.Kind != "lac")) return;
            // how to change it is only of use where the options are
            S.Message(_simple ? T("ui.lacSize").Split('\n')[0] : T("ui.lacSize"), S.Yellow, "console.warnicon.sml");
            GUILayout.Space(6);
        }

        /// <summary>A message with a line for every object, which selects it.</summary>
        void Listed<TItem>(string text, Color color, string icon, List<TItem> items, Func<TItem, (UnityEngine.Object target, string name, string line, string tip)> of)
        {
            const int most = 8;
            S.Message(text, color, icon, () =>
            {
                GUILayout.Space(4);
                foreach (var item in items.Take(most))
                {
                    var r = GUILayoutUtility.GetRect(0, 34, GUILayout.ExpandWidth(true));
                    var (target, name, line, tip) = of(item);
                    S.RowHover(r);
                    S.Icon(new Rect(r.x + 2, r.y + 9, 16, 16), S.Of(target && !(target is GameObject) ? target.GetType() : typeof(GameObject)));
                    S.Text(new Rect(r.x + 24, r.y + 1, r.width - 26, 17), name, S.NameBold);
                    S.Text(new Rect(r.x + 24, r.y + 17, r.width - 26, 15), line, S.Small);
                    if (S.Click(r, tip)) Later(() => ShowObjects(new[] { target }));
                }
                if (items.Count > most) S.Paragraph("+" + (items.Count - most), S.Small);
            });
            GUILayout.Space(6);
        }

        static void ShowObjects(IEnumerable<UnityEngine.Object> found)
        {
            var objects = found.Where(g => g).Distinct().ToArray();
            if (objects.Length == 0) return;
            Selection.objects = objects;
            EditorGUIUtility.PingObject(objects[0]);
        }

        static bool ShowDebug { get => SessionState.GetBool("PokoOptimizedTool.Debug", false); set => SessionState.SetBool("PokoOptimizedTool.Debug", value); }

        void DebugButton(Rect r)
        {
            if (S.Button(r, T("ui.debug"), ShowDebug ? S.Look.Normal : S.Look.Quiet, T("tip.debug"), S.Find("UnityEditor.ConsoleWindow"))) { ShowDebug = !ShowDebug; if (ShowDebug) SetOpen("debug", true); GUIUtility.ExitGUI(); }
        }

        void Create()
        {
            if (Problem() != null || PokoFiles.IsPrefabRoot(Avatar)) return;
            var issues = PokoFury.Find(Avatar);
            if (issues.Any(i => i.Certain))
            {
                var choice = EditorUtility.DisplayDialogComplex(PokoInfo.Title, PokoText.Format("ui.issues.ask", PokoFury.List(issues)), T("ui.issues.show"), T("ui.cancel"), T("ui.issues.anyway"));
                if (choice == 0) ShowObjects(issues.Select(i => i.Object));
                if (choice != 2) return;
            }
            var old = PokoPreview.Clones(Avatar);
            if (old.Length > 0)
            {
                var choice = EditorUtility.DisplayDialogComplex(PokoInfo.Title, PokoText.Format("ui.askReplace", string.Join(", ", old.Select(c => c.name))), T("ui.replace"), T("ui.cancel"), T("ui.keepBoth"));
                if (choice == 1) return;
                if (choice == 2) old = new PokoOptimizedAvatar[0];
            }
            PokoBench.Stop();
            var settings = Settings.Copy();
            if (!Component) settings.Mode = PokoMode.CreateClone;
            var clone = PokoPreview.Create(Avatar, settings, out var report);
            Last[Avatar.GetInstanceID()] = report;
            _reports.Clear();
            _scan = null;
            _fromUpload = false;
            if (!clone) { EditorUtility.DisplayDialog(PokoInfo.Title, PokoText.Format("ui.failed", report.Error), T("ui.ok")); return; }
            // the old one is only given up when there is a new one
            PokoPreview.Replace(old, clone);
            // the benchmark offers the new clone
            ForgetPair();
            TakePictures(Avatar, clone);
            EditorGUIUtility.PingObject(clone.gameObject);
        }

        /// <summary>Takes the clone away, and the component as well when the user wants that.</summary>
        void RevertClones(PokoOptimizedAvatar[] clones, GameObject source, PokoOptimizedAvatar component)
        {
            var names = string.Join(", ", clones.Where(c => c).Select(c => c.name));
            var removeClones = true; var removeComponent = false;
            if (names.Length > 0 && component)
            {
                var choice = EditorUtility.DisplayDialogComplex(PokoInfo.Title, PokoText.Format("ui.askRevert", names) + "\n\n" + T("ui.askRevertAll"), T("ui.revertClone"), T("ui.cancel"), T("ui.revertAll"));
                if (choice == 1) return;
                removeComponent = choice == 2;
            }
            else if (component)
            {
                if (!EditorUtility.DisplayDialog(PokoInfo.Title, T("ui.askRevertAll"), T("ui.revertComponent"), T("ui.cancel"))) return;
                removeClones = false; removeComponent = true;
            }
            else if (!EditorUtility.DisplayDialog(PokoInfo.Title, PokoText.Format("ui.askRevert", names), T("ui.revert"), T("ui.cancel"))) return;
            // it may still be showing the files of the clone
            PokoBench.Stop();
            if (removeClones) foreach (var c in clones) if (c) PokoPreview.Remove(c);
            PokoPreview.Show(source, true);
            if (removeComponent && component)
            {
                // the window goes on with the same settings
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(component.Settings), _own);
                _own.Mode = PokoMode.CreateClone;
                _saveOwn?.Invoke();
                Undo.DestroyObjectImmediate(component);
            }
            if (source) Last.Remove(source.GetInstanceID());
            _reports.Clear();
            _scan = null;
        }

        /// <summary>Folders of copies that were deleted by hand or taken back with Undo.</summary>
        void Leftovers()
        {
            if (_unused.Length == 0 || EditorApplication.isPlayingOrWillChangePlaymode) return;
            GUILayout.Space(6);
            var r = GUILayoutUtility.GetRect(0, 24, GUILayout.ExpandWidth(true));
            var text = T("ui.leftover.clean");
            var w = Mathf.Min(r.width * .4f, S.PillWidth(text) + 18);
            var line = new Rect(r.x + 4, r.y, r.width - w - 10, r.height);
            S.Text(line, PokoText.Format("ui.leftover", _unused.Length, Mb(_unusedSize)), S.Small);
            S.Tip(line, T("tip.leftover"));
            if (S.Button(new Rect(r.xMax - w, r.y + 2, w, 20), text, S.Look.Quiet, T("tip.leftover"))) Later(CleanLeftovers);
        }

        const string FoundUnused = "PokoOptimizedTool.Unused";
        static string _savedOf;
        static readonly HashSet<string> _savedIn = new HashSet<string>();

        /// <summary>Until the scene is saved, its file still uses the folder of a copy that was deleted in it. One more search after that is enough, for every scene that is open.</summary>
        [InitializeOnLoadMethod]
        static void WatchSaves() => UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += s => EditorApplication.delayCall += () =>
        {
            if (string.IsNullOrEmpty(_unusedOf)) return;
            if (_savedOf != _unusedOf) { _savedOf = _unusedOf; _savedIn.Clear(); }
            if (!_savedIn.Add(s.path)) return;
            _unusedOf = null;
            SessionState.SetString(FoundUnused, "");
        };

        /// <summary>The exact search looks through files, so it only runs when folders or copies have changed. The result outlives a reload of the scripts.</summary>
        static void RefreshLeftovers()
        {
            var of = string.Join("|", PokoFiles.WithoutCopy());
            if (of == _unusedOf) return;
            var found = SessionState.GetString(FoundUnused, "").Split('\n');
            if (_unusedOf == null && found.Length == 3 && found[0] == of && long.TryParse(found[2], out _unusedSize))
            {
                _unusedOf = of;
                _unused = found[1].Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
                return;
            }
            _unusedOf = of;
            _unused = of.Length == 0 ? new string[0] : PokoFiles.Unused();
            _unusedSize = _unused.Sum(PokoFiles.Size);
            SessionState.SetString(FoundUnused, of + "\n" + string.Join("|", _unused) + "\n" + _unusedSize);
        }

        void CleanLeftovers()
        {
            var now = PokoFiles.Unused();
            _unusedOf = null;
            SessionState.SetString(FoundUnused, "");
            if (now.Length == 0) return;
            const int most = 12;
            var names = string.Join("\n", now.Take(most).Select(f => f.Substring(f.LastIndexOf('/') + 1))) + (now.Length > most ? "\n+" + (now.Length - most) : "");
            if (EditorUtility.DisplayDialog(PokoInfo.Title, PokoText.Format("ui.leftover.ask", names), T("ui.leftover.clean"), T("ui.cancel"))) PokoFiles.Clean(now);
        }

        static void Select(GameObject g)
        {
            if (!g) return;
            Selection.activeGameObject = g;
            EditorGUIUtility.PingObject(g);
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
        }

        void Footer()
        {
            S.Paragraph(T("ui.footer") + "\n" + PokoInfo.Title + " v" + PokoInfo.Version, S.SmallCenter);
            GUILayout.Space(10);
        }
    }
}
