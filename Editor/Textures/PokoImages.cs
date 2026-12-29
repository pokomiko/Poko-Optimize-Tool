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
        const int Held = 3;
        const long MostPixels = 1L << 25;
        readonly PokoGraphics _graphics;
        readonly PokoReport _report;
        readonly Dictionary<Texture2D, bool> _known = new Dictionary<Texture2D, bool>();
        readonly List<(Texture2D of, Texture2D image)> _held = new List<(Texture2D, Texture2D)>();
        int _used, _refused;

        public PokoImages(PokoGraphics graphics, PokoReport report) { _graphics = graphics; _report = report; }

        public void Dispose()
        {
            if (_used + _refused > 0) _report.Debug($"[files] {_used} image files read, {_refused} did not match their texture");
            foreach (var h in _held) PokoPixels.Drop(h.image);
            _held.Clear();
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
        public Texture2D Of(Texture2D t, PokoReading reading)
        {
            if (!Has(t)) return null;
            var at = _held.FindIndex(h => h.of == t);
            if (at >= 0) return _held[at].image;
            Texture2D image = null;
            try { image = Load(t, reading); }
            catch (Exception e) when (!(e is OperationCanceledException)) { _report.Debug($"[files] {t.name}: {e.Message}"); }
            if (!image) { _known[t] = false; _refused++; return null; }
            _used++;
            _held.Add((t, image));
            if (_held.Count > Held) { PokoPixels.Drop(_held[0].image); _held.RemoveAt(0); }
            return image;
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
                if (!file.LoadImage(File.ReadAllBytes(path), true)) return null;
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
