using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;

namespace PokoOptimizedTool
{
    /// <summary>
    /// The Performance Ranks of VRChat for an avatar. The installed VRChat SDK counts and judges, so this always shows the same as its Build panel,
    /// also when VRChat adds a category or changes a limit.
    /// </summary>
    internal sealed class PokoRanks
    {
        /// <summary>One category, for example "Polygons".</summary>
        internal sealed class Entry
        {
            public AvatarPerformanceCategory Category; public string Name; public PerformanceRating Rating;
            /// <summary>The number of the avatar and the most for the rank Poor. Empty when the SDK does not tell them.</summary>
            public string Value = "", Most = "";
            /// <summary>The most for every rank from Excellent to Poor.</summary>
            public readonly List<(PerformanceRating rating, string most)> Steps = new List<(PerformanceRating, string)>();
        }

        /// <summary>From the best to the worst.</summary>
        public static readonly PerformanceRating[] All = { PerformanceRating.Excellent, PerformanceRating.Good, PerformanceRating.Medium, PerformanceRating.Poor, PerformanceRating.VeryPoor };

        public PerformanceRating Overall; public bool Mobile;
        /// <summary>The worst first. Categories that can only be judged after a build, like the download size, are left out.</summary>
        public Entry[] Entries = new Entry[0];

        public Entry Of(AvatarPerformanceCategory c) => Entries.FirstOrDefault(e => e.Category == c);

        public Entry[] With(PerformanceRating r) => Entries.Where(e => e.Rating == r).ToArray();

        public static string NameOf(PerformanceRating r) => r == PerformanceRating.VeryPoor ? "Very Poor" : r.ToString();

        static readonly Dictionary<PerformanceRating, Texture2D> Icons = new Dictionary<PerformanceRating, Texture2D>();

        /// <summary>The symbol that VRChat shows for a rank. It comes from the SDK.</summary>
        public static Texture2D IconOf(PerformanceRating r)
        {
            if (Icons.TryGetValue(r, out var icon) && icon) return icon;
            var name = r == PerformanceRating.Excellent ? "Great" : r == PerformanceRating.VeryPoor ? "Horrible" : r.ToString();
            return Icons[r] = Resources.Load<Texture2D>("PerformanceIcons/Perf_" + name + "_32");
        }

        /// <summary>Null when the SDK can not judge the avatar.</summary>
        public static PokoRanks Measure(GameObject avatar, bool mobile)
        {
            try
            {
                var stats = new AvatarPerformanceStats(mobile);
                AvatarPerformance.CalculatePerformanceStats(avatar.name, avatar, stats, mobile);
                var result = new PokoRanks { Mobile = mobile, Overall = stats.GetPerformanceRatingForCategory(AvatarPerformanceCategory.Overall) };
                var levels = All.Take(4).Select(r => (rating: r, level: AvatarPerformanceStats.GetStatLevelForRating(r, mobile))).Where(x => x.level).ToArray();
                var list = new List<Entry>();
                foreach (AvatarPerformanceCategory c in Enum.GetValues(typeof(AvatarPerformanceCategory)))
                {
                    if (c == AvatarPerformanceCategory.None || c == AvatarPerformanceCategory.Overall || c == AvatarPerformanceCategory.AvatarPerformanceCategoryCount) continue;
                    var rating = stats.GetPerformanceRatingForCategory(c);
                    if (rating == PerformanceRating.None) continue;
                    var e = new Entry { Category = c, Rating = rating, Name = Title(c), Value = Text(c, Read(stats, c)) };
                    foreach (var l in levels) { var most = Text(c, Read(l.level, c)); if (most.Length > 0) e.Steps.Add((l.rating, most)); }
                    if (e.Steps.Count > 0) e.Most = e.Steps[e.Steps.Count - 1].most;
                    list.Add(e);
                }
                result.Entries = list.OrderByDescending(e => (int)e.Rating).ThenBy(e => (int)e.Category).ToArray();
                return result;
            }
            catch (Exception e)
            {
                // another version of the SDK, or something on the avatar that it can not count
                Debug.LogWarning($"[{PokoInfo.Title}] The VRChat SDK could not tell the Performance Rank: {e.Message}");
                return null;
            }
        }

        static string Title(AvatarPerformanceCategory c)
        {
            try { return AvatarPerformanceStats.GetPerformanceCategoryDisplayName(c); }
            catch (KeyNotFoundException) { return c.ToString(); }
        }

        /// <summary>The numbers of the avatar and the limits have the same names, and nearly the names of the categories.</summary>
        static object Read(object from, AvatarPerformanceCategory c)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public;
            var name = c.ToString();
            if (name.StartsWith("PhysBone", StringComparison.Ordinal))
            {
                from = from.GetType().GetField("physBone", any)?.GetValue(from);
                name = name.Substring(8);
            }
            if (from == null) return null;
            name = name == "AABB" ? "aabb" : char.ToLowerInvariant(name[0]) + name.Substring(1);
            return from.GetType().GetField(name, any)?.GetValue(from);
        }

        static string Text(AvatarPerformanceCategory c, object value)
        {
            switch (value)
            {
                case int i: return i.ToString("N0", CultureInfo.InvariantCulture);
                case float f: return f.ToString("0.#", CultureInfo.InvariantCulture) + (c == AvatarPerformanceCategory.TextureMegabytes ? " MB" : "");
                case bool b: return b ? "On" : "Off";
                case Bounds b: return string.Join(" × ", new[] { b.size.x, b.size.y, b.size.z }.Select(x => x.ToString("0.#", CultureInfo.InvariantCulture))) + " m";
                default: return "";
            }
        }
    }
}
