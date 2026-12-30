using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Unity.Collections;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Finished textures, kept in the Library folder of the project beside what <see cref="PokoMemory"/> knows. Reading an image file and compressing it
    /// takes longer than everything else, and as long as nothing changed the result is the same every time.
    /// </summary>
    internal sealed class PokoVault
    {
        const int Days = 30, Check = 16;
        const long Most = 512L << 20;

        /// <summary>Null when nothing is kept.</summary>
        static string Folder => PokoMemory.Place == null ? null : Path.ChangeExtension(PokoMemory.Place, null);
        bool _changed;
        public int Used { get; private set; }
        /// <summary>From now on nothing is added, because something did not work as it should.</summary>
        public bool Closed;

        /// <summary>The finished texture for this key, or what the work makes now. Both are not sent to the graphics card yet.</summary>
        /// <param name="key">Not valid when the same thing could not be recognized again.</param>
        public Texture2D Of(Hash128 key, int w, int h, TextureFormat format, bool mips, bool linear, Func<Texture2D> work)
        {
            if (Folder == null || !key.isValid) return work();
            var path = Folder + "/" + key + ".tex";
            var made = Load(path, w, h, format, mips, linear);
            if (made) { Used++; return made; }
            made = work();
            // the work may end up with another number of levels, then it is not one that can be made again from these values
            if (!Closed && made && made.width == w && made.height == h && made.format == format && made.mipmapCount > 1 == mips) Keep(path, made);
            return made;
        }

        static Texture2D Load(string path, int w, int h, TextureFormat format, bool mips, bool linear)
        {
            Texture2D t = null;
            try
            {
                if (!File.Exists(path)) return null;
                var all = File.ReadAllBytes(path);
                t = new Texture2D(w, h, format, mips, linear);
                var data = t.GetRawTextureData<byte>();
                // a file that was only written in part, or changed on the disk, does not fit its check sum
                if (all.Length == data.Length + Check && Sum(all, Check).SequenceEqual(all.Take(Check)))
                {
                    NativeArray<byte>.Copy(all, Check, data, 0, data.Length);
                    // the date says when it was last needed, and a file that can not be changed still is a good one
                    try { File.SetLastWriteTimeUtc(path, DateTime.UtcNow); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                    return t;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            PokoPixels.Drop(t);
            return null;
        }

        void Keep(string path, Texture2D t)
        {
            try
            {
                var data = t.GetRawTextureData<byte>();
                var all = new byte[data.Length + Check];
                NativeArray<byte>.Copy(data, 0, all, Check, data.Length);
                Buffer.BlockCopy(Sum(all, Check), 0, all, 0, Check);
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(path, all);
                _changed = true;
            }
            // then the next time takes as long as this one
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        static byte[] Sum(byte[] all, int from) { using (var m = MD5.Create()) return m.ComputeHash(all, from, all.Length - from); }

        /// <summary>Takes out what was not needed for a long time, and the oldest ones when there are too many.</summary>
        public void Tidy()
        {
            if (!_changed || Folder == null) return;
            _changed = false;
            try
            {
                long sum = 0;
                foreach (var f in new DirectoryInfo(Folder).GetFiles("*.tex").OrderByDescending(f => f.LastWriteTimeUtc))
                    if ((sum += f.Length) > Most || DateTime.UtcNow - f.LastWriteTimeUtc > TimeSpan.FromDays(Days)) f.Delete();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }
}
