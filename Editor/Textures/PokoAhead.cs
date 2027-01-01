using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Reads image files on the other cores before they are needed. Unity reads them one after the other while everything else waits.
    /// Only the usual kind of PNG is read here, and it gives exactly the same pixels. For everything else Unity is asked as before.
    /// </summary>
    internal sealed class PokoAhead : IDisposable
    {
        /// <summary>RGBA, the lowest row first. The one who gets it disposes the pixels.</summary>
        internal sealed class Picture { public int W, H; public NativeArray<byte> Pixels; }

        /// <summary>Bytes of finished pictures that wait to be used, at most.</summary>
        static readonly long Most = Math.Max(128L, Math.Min(768L, SystemInfo.systemMemorySize / 32)) << 20;
        readonly Dictionary<string, (Task<Picture> work, long bytes)> _open = new Dictionary<string, (Task<Picture>, long)>();
        readonly Dictionary<string, int> _place = new Dictionary<string, int>();
        List<(string path, long bytes)> _order = new List<(string, long)>();
        /// <summary>How many files are read in advance. When most is known from before only one or two are needed at all, so this begins small.</summary>
        int _far = 8;

        /// <summary>The files in the order in which they will probably be needed.</summary>
        /// <param name="bytes">Size of the picture in memory.</param>
        public void Expect(IEnumerable<(string path, long bytes)> files)
        {
            // what was read for the last list and never needed only takes memory
            Dispose();
            _order = files.ToList();
            _place.Clear();
            for (var i = 0; i < _order.Count; i++) if (!_place.ContainsKey(_order[i].path)) _place[_order[i].path] = i;
        }

        /// <summary>The picture of a file, or null when Unity has to read it.</summary>
        public Picture Take(string path)
        {
            if (!_place.TryGetValue(path, out var at)) return null;
            Start(at, at);
            _far = Math.Min(64, _far * 2);
            for (int i = at + 1, left = _far; i < _order.Count && left > 0 && Start(i, at); i++, left--) { }
            if (!_open.TryGetValue(path, out var mine)) return null;
            _open.Remove(path);
            return mine.work.Result;
        }

        /// <summary>False when there is no room for it. Then the ones behind it have to wait as well, or small files would take the room of a large one until everything waits for it.</summary>
        /// <param name="now">The file that is needed at the moment.</param>
        bool Start(int i, int now)
        {
            var (path, bytes) = _order[i];
            if (_place[path] != i || _open.ContainsKey(path)) return true;
            var full = _open.Values.Sum(o => o.bytes) + bytes - Most;
            if (full > 0)
            {
                // the ones before the present file were probably never needed, and they would hold on to their room until the end
                var past = new List<string>();
                foreach (var p in _open.Keys.Where(p => _place[p] < now).OrderBy(p => _place[p])) { if (full <= 0) break; past.Add(p); full -= _open[p].bytes; }
                if (full > 0) return false;
                foreach (var p in past) { Drop(_open[p].work); _open.Remove(p); }
            }
            _open[path] = (Task.Run(() => Read(path)), bytes);
            return true;
        }

        public void Dispose()
        {
            foreach (var o in _open.Values) Drop(o.work);
            _open.Clear();
        }

        static void Drop(Task<Picture> work) => work.ContinueWith(w => { if (w.Result != null) w.Result.Pixels.Dispose(); });

        /// <summary>Null when it is another kind of file or something is wrong with it.</summary>
        internal static Picture Read(string path)
        {
            var made = default(NativeArray<byte>);
            try
            {
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return null;
                var file = File.ReadAllBytes(path);
                int Number(int i) => file[i] << 24 | file[i + 1] << 16 | file[i + 2] << 8 | file[i + 3];
                bool Is(int i, string name) => file[i] == name[0] && file[i + 1] == name[1] && file[i + 2] == name[2] && file[i + 3] == name[3];
                if (file.Length < 57 || Number(0) != unchecked((int)0x89504E47) || !Is(12, "IHDR")) return null;
                int w = Number(16), h = Number(20), size = file[25] == 6 ? 4 : 3;
                // 8 bits, colors with or without alpha, not interlaced
                if (w <= 0 || h <= 0 || (long)w * h > 1 << 26 || file[24] != 8 || file[25] != 6 && file[25] != 2 || file[28] != 0) return null;
                // the parts of the data are moved together, right where they are
                var packed = 0;
                for (int i = 8, length; i + 12 <= file.Length && !Is(i + 4, "IEND"); i += length + 12)
                {
                    length = Number(i);
                    if (length < 0 || length > file.Length - i - 12) return null;
                    // one color stands for nothing at all
                    if (Is(i + 4, "tRNS")) return null;
                    if (!Is(i + 4, "IDAT")) continue;
                    Buffer.BlockCopy(file, i + 8, file, packed, length);
                    packed += length;
                }
                if (packed < 6 || (file[0] & 15) != 8 || (file[1] & 32) != 0) return null;
                made = new NativeArray<byte>(w * h * 4, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                int row = w * size;
                byte[] now = new byte[row + 1], last = new byte[row + 1], all = size == 4 ? null : new byte[w * 4];
                using (var data = new DeflateStream(new MemoryStream(file, 2, packed - 2), CompressionMode.Decompress))
                    for (var y = 0; y < h; y++)
                    {
                        for (int got = 0, n; got <= row; got += n) if ((n = data.Read(now, got, row + 1 - got)) <= 0) { made.Dispose(); return null; }
                        if (!Restore(now, last, size)) { made.Dispose(); return null; }
                        if (size == 4) NativeArray<byte>.Copy(now, 1, made, (h - 1 - y) * w * 4, w * 4);
                        else
                        {
                            for (int x = 0, from = 1; x < all.Length; x += 4, from += 3) { all[x] = now[from]; all[x + 1] = now[from + 1]; all[x + 2] = now[from + 2]; all[x + 3] = 255; }
                            NativeArray<byte>.Copy(all, 0, made, (h - 1 - y) * w * 4, w * 4);
                        }
                        (now, last) = (last, now);
                    }
                return new Picture { W = w, H = h, Pixels = made };
            }
            // then Unity reads it, and says what is wrong
            catch (Exception) { if (made.IsCreated) made.Dispose(); return null; }
        }

        /// <summary>Every row is stored as the difference to the pixels beside and above it. The first byte says which.</summary>
        static bool Restore(byte[] now, byte[] above, int size)
        {
            switch (now[0])
            {
                case 0: return true;
                case 1: for (var i = size + 1; i < now.Length; i++) now[i] += now[i - size]; return true;
                case 2: for (var i = 1; i < now.Length; i++) now[i] += above[i]; return true;
                case 3:
                    for (var i = 1; i <= size; i++) now[i] += (byte)(above[i] >> 1);
                    for (var i = size + 1; i < now.Length; i++) now[i] += (byte)(now[i - size] + above[i] >> 1);
                    return true;
                case 4:
                    for (var i = 1; i <= size; i++) now[i] += above[i];
                    for (var i = size + 1; i < now.Length; i++)
                    {
                        int a = now[i - size], b = above[i], c = above[i - size], p = b - c, q = a - c, r = p + q;
                        if (p < 0) p = -p; if (q < 0) q = -q; if (r < 0) r = -r;
                        now[i] += (byte)(p <= q && p <= r ? a : q <= r ? b : c);
                    }
                    return true;
                default: return false;
            }
        }
    }
}
