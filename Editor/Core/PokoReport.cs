using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PokoOptimizedTool
{
    internal enum PokoZone { Mesh, Material, Texture, Bone, PhysBone, Animator, Avatar }

    internal enum PokoLineKind { Done, Kept, Note }

    /// <summary>One entry of the report. Stored as a text key with arguments, so it can be shown in every language.</summary>
    [Serializable]
    internal sealed class PokoLine
    {
        public PokoZone Zone;
        public PokoLineKind Kind;
        public string Key;
        public string[] Args;
        public string Text => PokoText.Format(Key, Args);
    }

    /// <summary>Materials that became one, as asset paths (or plain names when there is no asset).</summary>
    [Serializable]
    internal sealed class PokoMerged
    {
        public string Owner, Result;
        public string[] Sources;
    }

    /// <summary>One texture as it was or as it is now.</summary>
    [Serializable]
    internal sealed class PokoImage
    {
        public string Path, Name, Format;
        public int Width, Height;
        public long Bytes;

        public PokoImage() { }
        public PokoImage(Texture2D t)
        {
            Path = UnityEditor.AssetDatabase.GetAssetPath(t); Name = t.name; Format = t.format.ToString().Replace("Crunched", "");
            Width = t.width; Height = t.height; Bytes = PokoPixels.Bytes(t);
        }
    }

    /// <summary>Textures that were replaced: one by a smaller version, or several by shared sheets.</summary>
    [Serializable]
    internal sealed class PokoTextureLine
    {
        public string Owner;
        public List<PokoImage> From, To;
        public long Before => From.Sum(i => i.Bytes);
        public long After => To.Sum(i => i.Bytes);

        public PokoTextureLine() { }
        public PokoTextureLine(string owner, IEnumerable<Texture2D> from, IEnumerable<Texture2D> to)
        {
            Owner = owner; From = from.Select(t => new PokoImage(t)).ToList(); To = to.Select(t => new PokoImage(t)).ToList();
        }
    }

    /// <summary>What was done to one avatar. Written next to the generated files, so it can still be read after a restart.</summary>
    [Serializable]
    internal sealed class PokoReport
    {
        public string Version = PokoInfo.Version;
        public string Avatar, Date;
        /// <summary>The avatar in its scene, because two can have the same name. Empty when it could not be told for sure.</summary>
        public string Id = "";
        public PokoMode Mode;
        public PokoPreset Preset;
        public PokoStats Before, After;
        public List<PokoLine> Lines = new List<PokoLine>();
        public List<PokoMerged> Merged = new List<PokoMerged>();
        public List<PokoTextureLine> Textures = new List<PokoTextureLine>();
        public List<string> DebugLines = new List<string>();
        public float Seconds;
        public int LooksChecked, LooksUndone;
        public string Error = "";

        [NonSerialized] readonly Stopwatch _step = new Stopwatch();
        [NonSerialized] string _stepName;
        [NonSerialized] Dictionary<string, Stopwatch> _parts = new Dictionary<string, Stopwatch>();

        public void Done(PokoZone zone, string key, params object[] args) => Add(zone, PokoLineKind.Done, key, args);
        public void Note(PokoZone zone, string key, params object[] args) => Add(zone, PokoLineKind.Note, key, args);

        /// <summary>Something that was left as it was, and why. The same reason for the same thing is only listed once.</summary>
        public void Keep(PokoZone zone, string what, string why)
        {
            var args = new object[] { what, "@" + why };
            if (Lines.Any(l => l.Kind == PokoLineKind.Kept && l.Zone == zone && l.Args[0] == what && l.Args[1] == "@" + why)) return;
            Add(zone, PokoLineKind.Kept, "log.keep", args);
        }

        void Add(PokoZone zone, PokoLineKind kind, string key, object[] args) => Lines.Add(new PokoLine
        {
            Zone = zone, Kind = kind, Key = key, Args = args.Select(a => a is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : a?.ToString() ?? "").ToArray()
        });

        public void Debug(string text) => DebugLines.Add(text);

        /// <summary>How much was written so far, for <see cref="BackTo"/>.</summary>
        public int[] Mark() => new[] { Lines.Count, Merged.Count, Textures.Count, DebugLines.Count, LooksChecked, LooksUndone };

        /// <summary>Forgets everything that was written after the mark, because it was taken back.</summary>
        public void BackTo(int[] mark)
        {
            Lines.RemoveRange(mark[0], Lines.Count - mark[0]); Merged.RemoveRange(mark[1], Merged.Count - mark[1]);
            Textures.RemoveRange(mark[2], Textures.Count - mark[2]); DebugLines.RemoveRange(mark[3], DebugLines.Count - mark[3]);
            LooksChecked = mark[4]; LooksUndone = mark[5];
            _stepName = null;
        }

        /// <summary>The steps that failed and were left out.</summary>
        public IEnumerable<PokoLine> Skipped => Lines.Where(l => l.Key == "log.skipped");

        public void Step(string name)
        {
            if (_stepName != null) Debug($"[time] {_stepName}: {_step.ElapsedMilliseconds} ms{string.Concat((_parts ?? new Dictionary<string, Stopwatch>()).OrderByDescending(p => p.Value.ElapsedMilliseconds).Select(p => $", {p.Key} {p.Value.ElapsedMilliseconds}"))}");
            _parts = new Dictionary<string, Stopwatch>();
            _stepName = name;
            _step.Restart();
        }

        /// <summary>Measures one part of a step for the debug view.</summary>
        public Clock Time(string part)
        {
            _parts ??= new Dictionary<string, Stopwatch>();
            if (!_parts.TryGetValue(part, out var w)) _parts[part] = w = new Stopwatch();
            return new Clock(w);
        }

        internal readonly struct Clock : IDisposable
        {
            readonly Stopwatch _watch;
            public Clock(Stopwatch watch) { _watch = watch; watch.Start(); }
            public void Dispose() => _watch.Stop();
        }

        public void Save(string file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, JsonUtility.ToJson(this, true), new UTF8Encoding(false));
        }

        public static PokoReport Load(string file)
        {
            try { return File.Exists(file) ? JsonUtility.FromJson<PokoReport>(File.ReadAllText(file)) : null; }
            catch (Exception) { return null; }
        }

        /// <summary>Everything as plain text, for the debug view and for asking for help.</summary>
        public string ToText()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{PokoInfo.Title} v{Version}  |  {Avatar}  |  {Date}  |  {Mode}, {Preset}  |  {Seconds:0.0} s");
            if (!string.IsNullOrEmpty(Error)) sb.AppendLine("ERROR: " + Error);
            if (Before != null && After != null)
            {
                foreach (var row in PokoStats.Rows) sb.AppendLine($"  {row.Name}: {row.Get(Before):0.##} -> {row.Get(After):0.##}");
                if (After.Parameters >= 0) sb.AppendLine($"  synced parameters: {After.Parameters} of {PokoParameters.Most} bits");
            }
            foreach (var zone in Lines.GroupBy(l => l.Zone))
            {
                sb.AppendLine().AppendLine("== " + zone.Key);
                foreach (var l in zone) sb.AppendLine($"  [{l.Kind}] {l.Text}");
            }
            sb.AppendLine().AppendLine("== Textures");
            foreach (var t in Textures.OrderByDescending(t => t.Before - t.After))
                sb.AppendLine($"  {t.Before / 1048576f:0.00} -> {t.After / 1048576f:0.00} MB  {(t.Owner.Length > 0 ? t.Owner + ": " : "")}{string.Join(" + ", t.From.Select(Describe))} -> {string.Join(" + ", t.To.Select(Describe))}");
            sb.AppendLine().AppendLine("== Merged materials");
            foreach (var m in Merged) sb.AppendLine($"  {m.Owner}: {string.Join(" + ", m.Sources.Select(Short))} -> {Short(m.Result)}");
            sb.AppendLine().AppendLine($"== Debug (pictures compared: {LooksChecked}, taken back: {LooksUndone})");
            foreach (var d in DebugLines) sb.AppendLine("  " + d);
            return sb.ToString();
        }

        static string Describe(PokoImage i) => $"{i.Name} {i.Width}x{i.Height} {i.Format}";
        static string Short(string path) => string.IsNullOrEmpty(path) ? "-" : Path.GetFileNameWithoutExtension(path);
    }
}
