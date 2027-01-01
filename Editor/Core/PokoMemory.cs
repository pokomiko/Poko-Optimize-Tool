using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Keeps in the Library folder of the project what was found out about textures, so the next upload of an avatar does not have to compare all of them again.
    /// The key stands for everything a decision depends on. When something changes the key is another one, and the work is done again.
    /// </summary>
    internal sealed class PokoMemory
    {
        const int Days = 60, Most = 100000;
        /// <summary>The version that last changed how textures are judged or made. What an older one has found is not used then.</summary>
        internal const string Rules = "1.2.2b";
        /// <summary>Null when nothing is kept.</summary>
        internal static string Place = PokoInfo.Library + "/textures.bin";

        readonly Dictionary<string, (byte[] found, int day)> _known = new Dictionary<string, (byte[], int)>();
        readonly int _today = (int)(DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay);
        bool _changed;
        public int Used { get; private set; }

        public PokoMemory()
        {
            if (Place == null || !File.Exists(Place)) return;
            try
            {
                using (var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Place))))
                {
                    if (r.ReadString() != Rules) return;
                    for (var n = r.ReadInt32(); n > 0; n--) { var key = r.ReadString(); var day = r.ReadInt32(); _known[key] = (r.ReadBytes(r.ReadInt32()), day); }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is FormatException || e is ArgumentException) { _known.Clear(); }
        }

        /// <summary>What was found for this key before, or what the work finds now.</summary>
        /// <param name="key">Not valid when the same thing could not be recognized again.</param>
        public bool[] Of(Hash128 key, int count, Func<bool[]> work)
        {
            if (Place == null || !key.isValid) return work();
            var name = key.ToString();
            if (_known.TryGetValue(name, out var old) && old.found.Length == (count + 7) / 8)
            {
                Used++;
                if (old.day != _today) { _known[name] = (old.found, _today); _changed = true; }
                return Enumerable.Range(0, count).Select(i => (old.found[i / 8] >> i % 8 & 1) != 0).ToArray();
            }
            var now = work();
            var bits = new byte[(count + 7) / 8];
            for (var i = 0; i < count; i++) if (now[i]) bits[i / 8] |= (byte)(1 << i % 8);
            _known[name] = (bits, _today);
            _changed = true;
            return now;
        }

        /// <summary>True when this was asked before and had a single answer.</summary>
        public bool Knows(Hash128 key, out bool found)
        {
            found = false;
            if (Place == null || !key.isValid || !_known.TryGetValue(key.ToString(), out var old) || old.found.Length != 1) return false;
            found = (old.found[0] & 1) != 0;
            return true;
        }

        public void Save()
        {
            if (Place == null || !_changed) return;
            _changed = false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Place));
                var kept = _known.Where(k => _today - k.Value.day <= Days).OrderByDescending(k => k.Value.day).Take(Most).ToArray();
                using (var all = new MemoryStream())
                using (var w = new BinaryWriter(all))
                {
                    w.Write(Rules);
                    w.Write(kept.Length);
                    foreach (var k in kept) { w.Write(k.Key); w.Write(k.Value.day); w.Write(k.Value.found.Length); w.Write(k.Value.found); }
                    w.Flush();
                    File.WriteAllBytes(Place, all.ToArray());
                }
            }
            // then the next time takes as long as this one
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }
}
