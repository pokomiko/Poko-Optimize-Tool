using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>The order is also the order of the texts in every table, and the number is stored in the settings of the editor.</summary>
    internal enum PokoLanguage { English, Japanese, Thai, Korean, Chinese, ChineseTraditional }

    /// <summary>All texts of the tool in six languages. The tables are in the other PokoText files.</summary>
    internal static partial class PokoText
    {
        const string Pref = "PokoOptimizedTool.Language";
        public static readonly string[] LanguageNames = { "English", "日本語", "ไทย", "한국어", "简体中文", "繁體中文" };
        /// <summary>Goes on the preset that suits most avatars. Stays the same in every language.</summary>
        public const string Recommend = "(Recommend)";

        static PokoLanguage? _language;
        static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>();

        static readonly Dictionary<string, string> Traditional = new Dictionary<string, string>();

        static PokoText()
        {
            AddTraditional();
            AddInterface();
            AddOptions();
            AddReport();
            AddBench();
            AddRank();
            AddOutfit();
            AddParts();
            AddSimple();
        }

        public static PokoLanguage Language
        {
            get
            {
                if (_language == null) _language = (PokoLanguage)Mathf.Clamp(EditorPrefs.GetInt(Pref, (int)OfSystem()), 0, LanguageNames.Length - 1);
                return _language.Value;
            }
            set { _language = value; EditorPrefs.SetInt(Pref, (int)value); }
        }

        /// <summary>The user has chosen a language before, in any project.</summary>
        internal static bool WasChosen => EditorPrefs.HasKey(Pref);

        static PokoLanguage OfSystem()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Japanese: return PokoLanguage.Japanese;
                case SystemLanguage.Thai: return PokoLanguage.Thai;
                case SystemLanguage.Korean: return PokoLanguage.Korean;
                case SystemLanguage.Chinese: case SystemLanguage.ChineseSimplified: return PokoLanguage.Chinese;
                case SystemLanguage.ChineseTraditional: return PokoLanguage.ChineseTraditional;
                default: return PokoLanguage.English;
            }
        }

        static void Add(string key, string english, string japanese, string thai, string korean, string chinese) =>
            Texts.Add(key, new[] { english, japanese, thai, korean, chinese, Traditional.TryGetValue(key, out var traditional) ? traditional : "" });

        /// <summary>For words that are the same in every language.</summary>
        static void Add(string key, string all) => Texts.Add(key, Enumerable.Repeat(all, LanguageNames.Length).ToArray());

        public static string Get(string key) => Texts.TryGetValue(key, out var t) ? t[(int)Language] : key;

        /// <summary>Hover texts start with one short line that can also stand below the name of a setting.</summary>
        public static string FirstLine(string key)
        {
            var t = Get(key);
            var end = t.IndexOf('\n');
            return end < 0 ? t : t.Substring(0, end);
        }

        public static string Format(string key, params object[] args) => Fill(Get(key), args);

        /// <summary>For reports: an argument that starts with @ is a text key itself, unless there is no such text: names can start with @ as well.</summary>
        public static string Format(string key, string[] args) => Fill(Get(key), (args ?? new string[0]).Select(a => a != null && a.Length > 1 && a[0] == '@' && Has(a.Substring(1)) ? (object)Get(a.Substring(1)) : a).ToArray());

        static string Fill(string text, object[] args)
        {
            try { return string.Format(text, args); }
            catch (FormatException) { return text + " " + string.Join(", ", args); }
        }

        /// <summary>Keys with a missing text or with different placeholders, for testing.</summary>
        public static IEnumerable<string> Problems()
        {
            string Places(string s) => string.Join("", Enumerable.Range(0, 9).Where(i => s.Contains("{" + i)));
            return Texts.Where(t => t.Value.Length != LanguageNames.Length || t.Value.Any(string.IsNullOrWhiteSpace) || t.Value.Select(Places).Distinct().Count() > 1).Select(t => t.Key).Concat(Traditional.Keys.Where(k => !Texts.ContainsKey(k)));
        }

        public static bool Has(string key) => Texts.ContainsKey(key);
    }
}
