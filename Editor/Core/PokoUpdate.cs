using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Finds out whether there is a newer version. Reads the public list of versions that VCC uses too, at most once a day and only while
    /// the tool is open. Nothing about the user, the project or the avatar is sent. Without internet simply nothing is shown.
    /// </summary>
    internal static class PokoUpdate
    {
        const string List = "https://pokomiko.github.io/Poko-Optimize-Tool/index.json";
        const string Release = "https://github.com/pokomiko/Poko-Optimize-Tool/releases/tag/v";
        const string LatestPref = "PokoOptimizedTool.Latest", NextPref = "PokoOptimizedTool.NextCheck", HiddenPref = "PokoOptimizedTool.HiddenVersion";

        static UnityWebRequest _request;
        static string _newer;
        static bool _known;

        /// <summary>The number of a newer version, or null when there is none or the user does not want to hear about it.</summary>
        public static string Newer
        {
            get
            {
                if (_known) return _newer;
                _known = true;
                var latest = EditorPrefs.GetString(LatestPref, "");
                return _newer = IsNewer(latest, PokoInfo.Version) && latest != EditorPrefs.GetString(HiddenPref, "") ? latest : null;
            }
        }

        /// <summary>True when VCC or the Package Manager installed the tool, false for a .unitypackage.</summary>
        public static bool FromVcc => UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(PokoUpdate).Assembly) != null;

        public static void Open() { if (Newer != null) Application.OpenURL(Release + Newer); }

        /// <summary>Not shown again until there is a version that is newer still.</summary>
        public static void Hide() { if (Newer != null) EditorPrefs.SetString(HiddenPref, Newer); _known = false; }

        /// <summary>Can be called often, it only does something when it is time to look again.</summary>
        public static void Check()
        {
            if (_request != null || Application.isBatchMode) return;
            var now = DateTime.UtcNow;
            // a time far ahead comes from a clock that was wrong
            if (long.TryParse(EditorPrefs.GetString(NextPref, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out var next) && now.Ticks < next && next < now.AddDays(2).Ticks) return;
            _request = UnityWebRequest.Get(List);
            _request.timeout = 15;
            _request.SendWebRequest().completed += _ => Done();
        }

        static void Done()
        {
            var request = _request;
            var latest = request.result == UnityWebRequest.Result.Success ? Latest(request.downloadHandler.text) : null;
            EditorPrefs.SetString(NextPref, DateTime.UtcNow.AddHours(latest != null ? 24 : 1).Ticks.ToString(CultureInfo.InvariantCulture));
            _request = null;
            request.Dispose();
            if (latest == null) return;
            EditorPrefs.SetString(LatestPref, latest);
            _known = false;
            if (Newer != null) UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        /// <summary>The highest number in the list. Versions for testing, such as 1.2.0-beta, are left out.</summary>
        internal static string Latest(string list) =>
            Regex.Matches(list ?? "", "\"(\\d{1,5}\\.\\d{1,5}\\.\\d{1,5})\"\\s*:\\s*\\{").Cast<Match>().Select(m => m.Groups[1].Value).OrderByDescending(v => new Version(v)).FirstOrDefault();

        internal static bool IsNewer(string version, string than) => Version.TryParse(version, out var a) && Version.TryParse(than, out var b) && a > b;
    }
}
