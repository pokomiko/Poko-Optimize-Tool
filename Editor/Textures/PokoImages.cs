using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// The image files that textures were imported from. A texture already lost something when Unity compressed it, and compressing it a second time
    /// would lose more. What has to be compressed again comes from the file instead, so it ends up at least as close to the picture of the artist as before.
    /// </summary>
    internal sealed class PokoImages : IDisposable
    {
        /// <summary>Reading a file takes longer than anything else that is done with it, so the last pictures stay on the graphics card for the next step: three, or more small ones.</summary>
        const int Held = 3;
        const long HeldBytes = 56L << 20;
        /// <summary>A graphics card with a lot of memory holds more of them: up to a sixteenth of it, but no more than this.</summary>
        const long MostHeld = 1L << 30;
        static long Room => Math.Max(HeldBytes, Math.Min(MostHeld, ((long)SystemInfo.graphicsMemorySize << 20) / 16));
        /// <summary>From this size on the images that are kept for the next measuring have to go first.</summary>
        const long Large = 16L << 20;
        /// <summary>Pictures of 4096 pixels and more do not count as small: when there is no room for them all others have to go.</summary>
        const long Huge = 64L << 20;
        const long MostPixels = 1L << 25;
        readonly PokoGraphics _graphics;
        readonly PokoReport _report;
        readonly Dictionary<Texture2D, bool> _known = new Dictionary<Texture2D, bool>();
        readonly List<(Texture2D of, Texture2D image)> _held = new List<(Texture2D, Texture2D)>();
        readonly PokoAhead _ahead = new PokoAhead();
        int _used, _refused;

        public PokoImages(PokoGraphics graphics, PokoReport report) { _graphics = graphics; _report = report; }

        public void Dispose()
        {
            if (_used + _refused > 0) _report.Debug($"[files] {_used} image files read, {_refused} did not match their texture");
            foreach (var h in _held) PokoPixels.Drop(h.image);
            _held.Clear();
            _ahead.Dispose();
        }

        /// <summary>These textures come next, in about this order. When one of their files is needed the following ones are read as well.</summary>
        public void Expect(IEnumerable<Texture2D> textures) => _ahead.Expect(textures.Where(Has).Select(t =>
        {
            var path = AssetDatabase.GetAssetPath(t);
            ((TextureImporter)AssetImporter.GetAtPath(path)).GetSourceTextureWidthAndHeight(out var w, out var h);
            return (path, (long)w * h * 4);
        }));

        static bool Fill(Texture2D file, PokoAhead.Picture picture)
        {
            using (picture.Pixels)
            {
                file.Reinitialize(picture.W, picture.H);
                file.SetPixelData(picture.Pixels, 0);
                file.Apply(false, true);
                return true;
            }
        }

        /// <summary>True when the file can be better than the texture. Only looks at the settings, the picture is compared later.</summary>
        public bool Has(Texture2D t)
        {
            if (!_known.TryGetValue(t, out var has)) _known[t] = has = CanUse(t);
            return has;
        }

        static bool CanUse(Texture2D t)
        {
            var block = PokoPixels.BlockOf(t);
            if (block != PokoPixels.Block.Bc1 && block != PokoPixels.Block.Bc3) return false;
            var path = AssetDatabase.GetAssetPath(t);
            var kind = Path.GetExtension(path).ToLowerInvariant();
            if (kind != ".png" && kind != ".jpg" && kind != ".jpeg" || !(AssetImporter.GetAtPath(path) is TextureImporter i) || !File.Exists(path)) return false;
            var normal = i.textureType == TextureImporterType.NormalMap;
            if (!normal && i.textureType != TextureImporterType.Default || normal && i.convertToNormalmap || i.alphaSource == TextureImporterAlphaSource.FromGrayScale) return false;
            using (var so = new SerializedObject(i))
            {
                // settings that swap or turn channels do not exist in every version of Unity
                if (so.FindProperty("m_FlipGreenChannel") is SerializedProperty flip && flip.propertyType == SerializedPropertyType.Integer && flip.intValue != 0) return false;
                if (so.FindProperty("m_Swizzle") is SerializedProperty swizzle && swizzle.propertyType == SerializedPropertyType.Integer && swizzle.intValue != 0x03020100) return false;
            }
            i.GetSourceTextureWidthAndHeight(out var w, out var h);
            // a very much larger file takes long to read, and next to nothing of it is left in the texture
            return w % t.width == 0 && h % t.height == 0 && w / t.width == h / t.height && w / t.width >= 1 && w / t.width <= 4 && (long)w * h <= MostPixels;
        }

        /// <summary>The picture of the file in the size of the texture and without compression, or null when it does not show the same. Belongs to this object.</summary>
        /// <param name="failed">The file could not be read this time. That says nothing about the next time.</param>
        public Texture2D Of(Texture2D t, PokoReading reading, out bool failed)
        {
            failed = false;
            if (!Has(t)) return null;
            var at = _held.FindIndex(h => h.of == t);
            if (at >= 0) { var h = _held[at]; _held.RemoveAt(at); _held.Add(h); return h.image; }
            // room for the next one, a large picture needs several times its size while it is read
            MakeRoom((long)t.width * t.height * 4);
            Texture2D image = null;
            try { image = Load(t, reading); }
            catch (Exception e) when (!(e is OperationCanceledException)) { failed = true; _report.Debug($"[files] {t.name}: {e.Message}"); }
            if (!image) { _known[t] = false; _refused++; return null; }
            _used++;
            _held.Add((t, image));
            return image;
        }

        void MakeRoom(long bytes)
        {
            while (_held.Count > (bytes >= Huge ? 0 : Held - 1) && _held.Sum(h => (long)h.image.width * h.image.height * 4) + bytes > Room) { PokoPixels.Drop(_held[0].image); _held.RemoveAt(0); }
            if (bytes >= Large) _graphics.Trim();
        }

        /// <summary>The average color of every 8 x 8 pixels.</summary>
        Color32[] Areas(Texture2D t, PokoReading reading)
        {
            var small = _graphics.Small(t, Math.Max(1, t.width / 8), Math.Max(1, t.height / 8), reading, null, new float[1]);
            try { return _graphics.Pixels(small, PokoPixels.IsSrgb(t)); }
            finally { _graphics.Free(small); }
        }

        Texture2D Load(Texture2D t, PokoReading reading)
        {
            var path = AssetDatabase.GetAssetPath(t);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var normal = importer.textureType == TextureImporterType.NormalMap;
            if (normal != reading.Normal) return null;
            var file = new Texture2D(2, 2, TextureFormat.RGBA32, false, !PokoPixels.IsSrgb(t)) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
            Texture2D image = null;
            try
            {
                var ahead = _ahead.Take(path);
                if (!(ahead != null ? Fill(file, ahead) : file.LoadImage(File.ReadAllBytes(path), true))) return null;
                image = _graphics.Fitted(file, t, normal, normal || importer.alphaSource == TextureImporterAlphaSource.None, importer.alphaIsTransparency);
                // compression changes single pixels, crunched textures even a lot of them, but the average of a small area stays the same
                var same = new PokoReading { Normal = normal, Blend = importer.alphaIsTransparency && !normal };
                Color32[] was = Areas(t, same), now = Areas(image, same);
                float sum = 0; var wrong = 0;
                for (var i = 0; i < was.Length; i++)
                {
                    int d = Math.Max(Math.Max(Math.Abs(was[i].r - now[i].r), Math.Abs(was[i].g - now[i].g)), normal ? 0 : Math.Max(Math.Abs(was[i].b - now[i].b), Math.Abs(was[i].a - now[i].a)));
                    sum += d;
                    if (d > 12) wrong++;
                }
                if (sum / was.Length <= 2.2f && wrong <= was.Length * .01f) return image;
                _report.Debug($"[files] {t.name} differs from its file: {sum / was.Length:0.0} on average, {(float)wrong / was.Length:P1} of the areas");
                PokoPixels.Drop(image);
                return null;
            }
            catch { PokoPixels.Drop(image); throw; }
            finally { PokoPixels.Drop(file); }
        }
    }
}
