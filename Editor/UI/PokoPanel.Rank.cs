using System.Linq;
using UnityEngine;
using VRC.SDKBase.Validation.Performance;
using S = PokoOptimizedTool.PokoStyle;

namespace PokoOptimizedTool
{
    /// <summary>The Performance Rank of the avatar with the symbols of VRChat.</summary>
    internal sealed partial class PokoPanel
    {
        internal static Color ColorOf(PerformanceRating r) =>
            r == PerformanceRating.VeryPoor ? S.Red : r == PerformanceRating.Poor ? S.Orange : r == PerformanceRating.Medium ? S.Yellow : S.Green;

        /// <summary>The category of the SDK for a number of this tool.</summary>
        static PokoRanks.Entry RankOf(PokoRanks ranks, string stat)
        {
            if (ranks == null) return null;
            switch (stat)
            {
                case "meshes":
                    // the SDK judges two kinds of meshes, the worse one counts
                    var skinned = ranks.Of(AvatarPerformanceCategory.SkinnedMeshCount); var plain = ranks.Of(AvatarPerformanceCategory.MeshCount);
                    return skinned == null || plain != null && plain.Rating > skinned.Rating ? plain : skinned;
                case "slots": return ranks.Of(AvatarPerformanceCategory.MaterialCount);
                case "textures": return ranks.Of(AvatarPerformanceCategory.TextureMegabytes);
                case "transforms": return ranks.Of(AvatarPerformanceCategory.BoneCount);
                case "physbones": return ranks.Of(AvatarPerformanceCategory.PhysBoneComponentCount);
                case "triangles": return ranks.Of(AvatarPerformanceCategory.PolyCount);
                default: return null;
            }
        }

        /// <summary>What the SDK counted and how much every rank allows.</summary>
        static string RankTip(PokoRanks.Entry e) =>
            e.Name + ": " + PokoRanks.NameOf(e.Rating) + (e.Value.Length > 0 ? " (" + e.Value + ")" : "")
            + (e.Steps.Count > 0 ? "\n\n" + T("ui.rank.steps") + "\n" + string.Join("\n", e.Steps.Select(s => PokoRanks.NameOf(s.rating) + ": " + s.most)) : "");

        PokoRanks _ranks; Scan _ranksOf; PokoUploadCount.Plan _ranksPlan;

        /// <summary>Counted once for every look at the avatar, and again when the SDK is told to leave out other PhysBones.</summary>
        PokoRanks Ranks()
        {
            var scan = Look();
            if (_ranksOf == scan && _ranksPlan == _plan) return _ranks;
            _ranks = Measure(Mobile);
            _ranksOf = scan; _ranksPlan = _plan;
            return _ranks;
        }

        /// <summary>With the forecast that the panel shows, so that counting does not make a new one.</summary>
        PokoRanks Measure(bool mobile)
        {
            PokoUploadCount.Calm = true;
            try { return PokoRanks.Measure(Avatar, mobile); }
            finally { PokoUploadCount.Calm = false; }
        }

        void Rank()
        {
            var ranks = Ranks();
            if (ranks == null) return;
            var tip = "Performance Rank\n\n" + T("tip.rank");
            var worst = ranks.With(ranks.Overall);

            var r = GUILayoutUtility.GetRect(0, 42, GUILayout.ExpandWidth(true));
            var color = ColorOf(ranks.Overall);
            S.Box(r, S.A(color, .13f), 6);
            S.Frame(r, S.A(color, .55f), 6);
            S.Icon(new Rect(r.x + 8, r.y + 7, 28, 28), PokoRanks.IconOf(ranks.Overall));
            var used = Platform(new Rect(r.x, r.y + 5, r.width - 8, 18));
            S.Text(new Rect(r.x + 44, r.y + 4, r.width - used - 58, 19), PokoRanks.NameOf(ranks.Overall), S.Title, S.Ink(color));
            S.Text(new Rect(r.x + 44, r.y + 22, r.width - 52, 15), "Performance Rank", S.Small);
            S.Tip(r, tip + (worst.Length > 0 ? "\n\n" + PokoRanks.NameOf(ranks.Overall) + ": " + string.Join(", ", worst.Select(e => e.Name)) : ""));
            GUILayout.Space(5);
            if (_simple) return;

            // all five symbols, and how many categories have each of them
            var cells = Columns(PokoRanks.All.Length, 40, 5);
            for (var i = 0; i < cells.Length; i++)
            {
                var rating = PokoRanks.All[i]; var c = cells[i]; var with = ranks.With(rating); var now = rating == ranks.Overall;
                S.Box(c, now ? S.A(ColorOf(rating), .17f) : S.Inset, 5);
                if (now) S.Frame(c, ColorOf(rating), 5);
                var number = with.Length.ToString(); var w = S.NameBold.CalcSize(new GUIContent(number)).x + 1; var x = c.x + (c.width - w - 20) / 2;
                S.Icon(new Rect(x, c.y + 5, 16, 16), PokoRanks.IconOf(rating), with.Length > 0 || now ? 1 : .4f);
                S.Text(new Rect(x + 20, c.y + 5, w + 2, 16), number, S.NameBold);
                S.Text(new Rect(c.x + 1, c.y + 23, c.width - 2, 14), PokoRanks.NameOf(rating), S.RankName);
                S.Tip(c, PokoRanks.NameOf(rating) + "\n\n" + (with.Length > 0 ? string.Join("\n", with.Select(e => e.Name + (e.Value.Length > 0 ? ": " + e.Value : ""))) : T("ui.rank.nothing")));
            }
            GUILayout.Space(5);

            Fold("ranks", PokoText.Format("ui.rank.all", ranks.Entries.Length), tip, false, () =>
            {
                var per = Inner > 620 ? 2 : 1;
                var rows = (ranks.Entries.Length + per - 1) / per;
                for (var y = 0; y < rows; y++)
                {
                    var line = Columns(per, 20, 12);
                    for (var k = 0; k < per; k++)
                    {
                        var index = y + k * rows;
                        if (index >= ranks.Entries.Length) continue;
                        var e = ranks.Entries[index]; var b = line[k];
                        S.RowHover(b);
                        S.Icon(new Rect(b.x + 2, b.y + 2, 16, 16), PokoRanks.IconOf(e.Rating));
                        var numbers = e.Value + (e.Value.Length > 0 && e.Most.Length > 0 ? " / " + e.Most : "");
                        var w = numbers.Length > 0 ? Mathf.Min(b.width * .55f, S.SmallRight.CalcSize(new GUIContent(numbers)).x + 4) : 0;
                        if (w > 0) S.Text(new Rect(b.xMax - w - 4, b.y, w, b.height), numbers, S.SmallRight, S.Ink(ColorOf(e.Rating)));
                        S.Text(new Rect(b.x + 24, b.y, b.width - w - 34, b.height), e.Name, S.Name);
                        S.Tip(b, RankTip(e));
                    }
                }
                GUILayout.Space(3);
                S.Paragraph(T("ui.rank.note"), S.SmallWrap);
            });
            GUILayout.Space(4);
        }
    }
}
