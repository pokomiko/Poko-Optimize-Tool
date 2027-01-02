using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Reads textures through the GPU, so the import settings of the originals stay untouched and textures without Read/Write work as well.
    /// Compressed blocks can be read as they are, which allows moving a part of a texture without any loss.
    /// </summary>
    internal static class PokoPixels
    {
        public static bool IsSrgb(Texture t) => GraphicsFormatUtility.IsSRGBFormat(t.graphicsFormat);
        public static bool IsNormalMap(Texture t) => t.graphicsFormat == GraphicsFormat.RG_BC5_UNorm || AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) is TextureImporter i && i.textureType == TextureImporterType.NormalMap;

        public static float BitsPerPixel(Texture t)
        {
            var f = t.graphicsFormat;
            return GraphicsFormatUtility.GetBlockSize(f) * 8f / (GraphicsFormatUtility.GetBlockWidth(f) * GraphicsFormatUtility.GetBlockHeight(f));
        }

        /// <summary>Video memory in bytes, with mipmaps.</summary>
        public static long Bytes(Texture t)
        {
            var layers = t is Cubemap ? 6 : t is Texture2DArray a ? a.depth : t is Texture3D v ? v.depth : 1;
            return Bytes(t.width, t.height, t.mipmapCount, BitsPerPixel(t)) * layers;
        }

        public static long Bytes(int w, int h, int mips, float bits)
        {
            long total = 0;
            for (var m = 0; m < mips; m++) { total += (long)(Mathf.Max(w, 4) * (long)Mathf.Max(h, 4) * bits / 8); w = Math.Max(1, w / 2); h = Math.Max(1, h / 2); }
            return total;
        }

        /// <summary>Number of mip levels down to a single pixel.</summary>
        public static int Mips(int w, int h) => 1 + Mathf.FloorToInt(Mathf.Log(Mathf.Max(w, h), 2) + 1e-4f);

        /// <summary>Android and iOS use other formats than the PC.</summary>
        public static bool Mobile => Pretend ?? PokoGauge.Mobile;
        /// <summary>For testing: works as if this was the platform, without importing the whole project again.</summary>
        internal static bool? Pretend;

        public enum Block { None, Bc1, Bc3, Bc4, Bc5, Bc7 }

        /// <summary>True when blocks of the one kind can be written into a texture of this format without a loss.</summary>
        public static bool TakesOver(TextureFormat format, Block b)
        {
            switch (format)
            {
                case TextureFormat.DXT1: return b == Block.Bc1 || b == Block.Bc3;
                case TextureFormat.DXT5: return b == Block.Bc3;
                case TextureFormat.BC7: return b == Block.Bc7;
                case TextureFormat.BC5: return b == Block.Bc5;
                case TextureFormat.BC4: return b == Block.Bc4;
                default: return false;
            }
        }

        public static Block BlockOf(Texture t)
        {
            switch (t.graphicsFormat)
            {
                case GraphicsFormat.RGBA_DXT1_SRGB: case GraphicsFormat.RGBA_DXT1_UNorm: return Block.Bc1;
                case GraphicsFormat.RGBA_DXT5_SRGB: case GraphicsFormat.RGBA_DXT5_UNorm: return Block.Bc3;
                case GraphicsFormat.R_BC4_UNorm: return Block.Bc4;
                case GraphicsFormat.RG_BC5_UNorm: return Block.Bc5;
                case GraphicsFormat.RGBA_BC7_SRGB: case GraphicsFormat.RGBA_BC7_UNorm: return Block.Bc7;
                default: return Block.None;
            }
        }

        /// <summary>The format of the texture without crunch compression, null when it is not one that can be written here.</summary>
        public static TextureFormat? Plain(Texture2D t)
        {
            switch (BlockOf(t))
            {
                case Block.Bc1: return TextureFormat.DXT1;
                case Block.Bc3: return TextureFormat.DXT5;
                case Block.Bc4: return TextureFormat.BC4;
                case Block.Bc5: return TextureFormat.BC5;
                case Block.Bc7: return TextureFormat.BC7;
                default: return t.format == TextureFormat.RGBA32 ? TextureFormat.RGBA32 : (TextureFormat?)null;
            }
        }

        /// <summary>True for every format that stores blocks of pixels, on the PC as well as on Android and iOS.</summary>
        public static bool IsCompressed(Texture t) => GraphicsFormatUtility.IsCompressedFormat(t.graphicsFormat);

        /// <summary>True when all values lie between zero and one. BC6H and other formats for very bright colors would be cut off by the formats this tool writes.</summary>
        public static bool IsPlainRange(Texture t) => GraphicsFormatUtility.IsUNormFormat(t.graphicsFormat) || GraphicsFormatUtility.IsSRGBFormat(t.graphicsFormat);

        public static bool IsCrunched(Texture2D t) => t.format != WithoutCrunch(t.format);

        public static TextureFormat WithoutCrunch(TextureFormat f) =>
            f == TextureFormat.DXT1Crunched ? TextureFormat.DXT1 : f == TextureFormat.DXT5Crunched ? TextureFormat.DXT5 : f == TextureFormat.ETC_RGB4Crunched ? TextureFormat.ETC_RGB4 : f == TextureFormat.ETC2_RGBA8Crunched ? TextureFormat.ETC2_RGBA8 : f;

        /// <summary>
        /// Switches off the texture limit of the quality settings until the result is disposed. Unity loads every texture again each time the limit changes,
        /// and without this <see cref="Loaded"/> would change it twice for every single measurement.
        /// </summary>
        public static IDisposable FullSize() => new Limit();
        sealed class Limit : IDisposable
        {
            readonly int _was = QualitySettings.globalTextureMipmapLimit;
            public Limit() { if (_was != 0) QualitySettings.globalTextureMipmapLimit = 0; }
            public void Dispose() { if (_was != 0) QualitySettings.globalTextureMipmapLimit = _was; }
        }

        /// <summary>Makes sure the full resolution is on the GPU while <paramref name="action"/> runs.</summary>
        public static T Loaded<T>(Texture2D t, Func<T> action)
        {
            var limit = QualitySettings.globalTextureMipmapLimit;
            var streaming = t.streamingMipmaps && QualitySettings.streamingMipmapsActive;
            try
            {
                if (limit != 0) QualitySettings.globalTextureMipmapLimit = 0;
                if (streaming)
                {
                    t.requestedMipmapLevel = 0;
                    var end = DateTime.Now.AddSeconds(5);
                    while (!t.IsRequestedMipmapLevelLoaded()) if (DateTime.Now > end) throw new Exception("Texture did not load: " + t.name);
                }
                return action();
            }
            finally
            {
                if (streaming) t.ClearRequestedMipmapLevel();
                if (limit != 0) QualitySettings.globalTextureMipmapLimit = limit;
            }
        }

        /// <summary>
        /// Destroys an image that is not needed any more. The graphics driver only gives its memory back when it gets to work off its list,
        /// which it otherwise does at the next frame of the editor. The whole optimization is one single frame, so without this the memory
        /// of every image that was ever used would add up until the computer has none left.
        /// </summary>
        public static void Drop(Texture t)
        {
            if (!t) return;
            if (t is RenderTexture r) { if (RenderTexture.active == r) RenderTexture.active = null; r.Release(); }
            Object.DestroyImmediate(t);
            GL.Flush();
        }

        /// <summary>
        /// The content of an image on the graphics card, from the lowest row to the highest. AsyncGPUReadback returns the same, but keeps every result
        /// until the next frame of the editor, see <see cref="Drop"/>.
        /// </summary>
        public static T[] Read<T>(RenderTexture from) where T : struct
        {
            var active = RenderTexture.active;
            var t = new Texture2D(from.width, from.height, from.graphicsFormat, TextureCreationFlags.DontUploadUponCreate) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                RenderTexture.active = from;
                t.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0, false);
                return t.GetRawTextureData<T>().ToArray();
            }
            finally
            {
                RenderTexture.active = active;
                Drop(t);
            }
        }

        /// <summary>
        /// An image on the graphics card, compressed on the way back. The pixels never go through a list of our own, which would be the largest part of the work.
        /// </summary>
        /// <param name="from">Eight bits per channel, and only whole blocks.</param>
        /// <param name="change">Changes the pixels before they are compressed, or null.</param>
        public static Texture2D Compress(RenderTexture from, TextureFormat format, bool linear, Action<NativeArray<Color32>> change)
        {
            var active = RenderTexture.active;
            var t = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false, linear) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                RenderTexture.active = from;
                t.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0, false);
                change?.Invoke(t.GetRawTextureData<Color32>());
                EditorUtility.CompressTexture(t, format, format == TextureFormat.BC7 ? TextureCompressionQuality.Best : TextureCompressionQuality.Normal);
                if (t.format != format) throw new NotSupportedException("Unity could not compress a texture as " + format + ".");
                // without this the graphics card would show whatever was in its memory before
                t.Apply(false, true);
                return t;
            }
            catch { Drop(t); throw; }
            finally { RenderTexture.active = active; }
        }

        /// <summary>The compressed blocks of one mip level exactly as they are, or null when this graphics API can not do it.</summary>
        public static byte[] Blocks(Texture2D t, int mip)
        {
            var block = BlockOf(t);
            int w = Math.Max(1, t.width >> mip), h = Math.Max(1, t.height >> mip);
            if (block == Block.None || mip >= t.mipmapCount || w % 4 != 0 || h % 4 != 0) return null;
            var small = block == Block.Bc1 || block == Block.Bc4;
            var format = small ? GraphicsFormat.R32G32_SFloat : GraphicsFormat.R32G32B32A32_SFloat;
            return Loaded(t, () =>
            {
                RenderTexture rt = null;
                Texture2D same = null;
                try
                {
                    rt = new RenderTexture(w / 4, h / 4, 0, format);
                    if (!rt.Create()) return null;
                    // on the graphics card a crunched texture is a normal one, but Unity 2022 writes an error for every copy of it. A second name for it has no crunch
                    if (IsCrunched(t)) same = Texture2D.CreateExternalTexture(t.width, t.height, WithoutCrunch(t.format), t.mipmapCount > 1, !IsSrgb(t), t.GetNativeTexturePtr());
                    Graphics.CopyTexture(same ? same : t, 0, mip, 0, 0, w, h, rt, 0, 0, 0, 0);
                    var data = Read<byte>(rt);
                    return data.Length == w / 4 * (h / 4) * (small ? 8 : 16) ? data : null;
                }
                catch (Exception) { return null; }
                finally { Drop(rt); if (same) Object.DestroyImmediate(same); }
            });
        }

        /// <summary>One mip level as plain pixels in the encoding of the texture (sRGB textures stay sRGB encoded).</summary>
        public static Color32[] Decode(Texture2D t, int mip)
        {
            int w = Math.Max(1, t.width >> mip), h = Math.Max(1, t.height >> mip);
            var srgb = IsSrgb(t);
            return Loaded(t, () =>
            {
                var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear) { hideFlags = HideFlags.HideAndDontSave };
                var active = RenderTexture.active;
                var bias = t.mipMapBias;
                try
                {
                    // the target has the size of the mip level, so the hardware picks exactly that level
                    if (bias != 0) t.mipMapBias = 0;
                    Graphics.Blit(t, rt);
                    return Read<Color32>(rt);
                }
                finally
                {
                    if (bias != 0) t.mipMapBias = bias;
                    RenderTexture.active = active;
                    Drop(rt);
                }
            });
        }

        // ---------------------------------------------------------------- color math, the same as in the shaders

        static readonly float[] ToLinearTable = MakeLinearTable();
        static readonly byte[] ToSrgbTable = MakeSrgbTable();

        static float[] MakeLinearTable() { var t = new float[256]; for (var i = 0; i < 256; i++) t[i] = Mathf.GammaToLinearSpace(i / 255f); return t; }
        static byte[] MakeSrgbTable() { var t = new byte[65536]; for (var i = 0; i < t.Length; i++) t[i] = (byte)(Mathf.LinearToGammaSpace(i / 65535f) * 255f + .5f); return t; }

        public static float ToLinear(byte v) => ToLinearTable[v];
        public static byte ToSrgb(float v) => ToSrgbTable[v <= 0 ? 0 : v >= 1 ? 65535 : (int)(v * 65535f + .5f)];
        public static byte ToByte(float v) => (byte)(v <= 0 ? 0 : v >= 1 ? 255 : (int)(v * 255f + .5f));

        /// <summary>lilToneCorrection of lilToon: gamma, then hue, saturation and value.</summary>
        public static void ToneCorrection(ref float r, ref float g, ref float b, Vector4 hsvg)
        {
            r = Mathf.Pow(Mathf.Abs(r), hsvg.w); g = Mathf.Pow(Mathf.Abs(g), hsvg.w); b = Mathf.Pow(Mathf.Abs(b), hsvg.w);
            float px, py, pz, pw;
            if (b > g) { px = b; py = g; pz = -1f; pw = 2f / 3f; } else { px = g; py = b; pz = 0f; pw = -1f / 3f; }
            float qx, qy, qz, qw;
            if (px > r) { qx = px; qy = py; qz = pw; qw = r; } else { qx = r; qy = py; qz = pz; qw = px; }
            var d = qx - Mathf.Min(qw, qy);
            const float e = 1e-10f;
            var h = Mathf.Abs(qz + (qw - qy) / (6f * d + e)) + hsvg.x;
            var s = Mathf.Clamp01(d / (qx + e) * hsvg.y);
            var v = Mathf.Clamp01(qx * hsvg.z);
            float Channel(float shift) { var f = h + shift; f -= Mathf.Floor(f); return v - v * s + v * s * Mathf.Clamp01(Mathf.Abs(f * 6f - 3f) - 1f); }
            r = Channel(1f); g = Channel(2f / 3f); b = Channel(1f / 3f);
        }

        // ---------------------------------------------------------------- mip levels

        /// <summary>
        /// Halves an image. Colors are averaged in linear light and only over pixels that belong to a surface,
        /// so nothing from an unused area bleeds in from far away.
        /// </summary>
        public static Color32[] Half(Color32[] src, byte[] cover, int w, int h, bool srgb, bool normal, out byte[] halfCover)
        {
            int nw = Math.Max(1, w / 2), nh = Math.Max(1, h / 2);
            var dst = new Color32[nw * nh];
            var outCover = new byte[nw * nh];
            Parallel.For(0, nh, y =>
            {
                for (var x = 0; x < nw; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (var k = 0; k < 4; k++)
                    {
                        var i = Math.Min(h - 1, y * 2 + (k >> 1)) * w + Math.Min(w - 1, x * 2 + (k & 1));
                        if (cover[i] == 0) continue;
                        var p = src[i];
                        if (srgb) { r += ToLinearTable[p.r]; g += ToLinearTable[p.g]; b += ToLinearTable[p.b]; } else { r += p.r; g += p.g; b += p.b; }
                        a += p.a; n++;
                    }
                    if (n == 0) continue;
                    var o = y * nw + x;
                    outCover[o] = 1;
                    if (normal)
                    {
                        float nx = r / n / 127.5f - 1, ny = g / n / 127.5f - 1, nz = b / n / 127.5f - 1;
                        var len = Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
                        if (len < 1e-4f) { nx = ny = 0; nz = len = 1; }
                        dst[o] = new Color32(ToByte((nx / len + 1) / 2), ToByte((ny / len + 1) / 2), ToByte((nz / len + 1) / 2), 255);
                    }
                    else if (srgb) dst[o] = new Color32(ToSrgb(r / n), ToSrgb(g / n), ToSrgb(b / n), (byte)(a / n + .5f));
                    else dst[o] = new Color32((byte)(r / n + .5f), (byte)(g / n + .5f), (byte)(b / n + .5f), (byte)(a / n + .5f));
                }
            });
            halfCover = outCover;
            return dst;
        }

        /// <summary>
        /// A smaller image, colors averaged in linear light. Normal maps come out with X in red, Y in green and Z in blue, however they were stored.
        /// </summary>
        public static Color32[] Average(Color32[] src, int w, int h, int nw, int nh, bool srgb, bool normal)
        {
            if (w == nw && h == nh && !normal) return src;
            float fx = (float)w / nw, fy = (float)h / nh;
            var dst = new Color32[nw * nh];
            Parallel.For(0, nh, y =>
            {
                float y0 = y * fy, y1 = y0 + fy;
                int ya = Mathf.FloorToInt(y0 + 1e-3f), yb = Math.Min(h, Math.Max(ya + 1, Mathf.CeilToInt(y1 - 1e-3f)));
                for (var x = 0; x < nw; x++)
                {
                    float x0 = x * fx, x1 = x0 + fx, r = 0, g = 0, b = 0, a = 0, n = 0;
                    int xa = Mathf.FloorToInt(x0 + 1e-3f), xb = Math.Min(w, Math.Max(xa + 1, Mathf.CeilToInt(x1 - 1e-3f)));
                    for (var j = ya; j < yb; j++)
                        for (var i = xa; i < xb; i++)
                        {
                            // pixels at the border only count with the part that lies inside
                            var k = (Mathf.Min(i + 1, x1) - Mathf.Max(i, x0)) * (Mathf.Min(j + 1, y1) - Mathf.Max(j, y0));
                            var p = src[j * w + i];
                            if (normal)
                            {
                                float nx = p.r * p.a / 32512.5f - 1, ny = p.g / 127.5f - 1;
                                r += nx * k; g += ny * k; b += Mathf.Sqrt(Mathf.Max(0, 1 - nx * nx - ny * ny)) * k;
                            }
                            else if (srgb) { r += ToLinearTable[p.r] * k; g += ToLinearTable[p.g] * k; b += ToLinearTable[p.b] * k; }
                            else { r += p.r * k; g += p.g * k; b += p.b * k; }
                            a += p.a * k; n += k;
                        }
                    if (normal)
                    {
                        var length = Mathf.Max(1e-4f, Mathf.Sqrt(r * r + g * g + b * b));
                        dst[y * nw + x] = new Color32(ToByte((r / length + 1) / 2), ToByte((g / length + 1) / 2), ToByte((b / length + 1) / 2), 255);
                    }
                    else if (srgb) dst[y * nw + x] = new Color32(ToSrgb(r / n), ToSrgb(g / n), ToSrgb(b / n), (byte)(a / n + .5f));
                    else dst[y * nw + x] = new Color32((byte)(r / n + .5f), (byte)(g / n + .5f), (byte)(b / n + .5f), (byte)(a / n + .5f));
                }
            });
            return dst;
        }

        /// <summary>Fills pixels that no surface uses with the nearest used ones (a few rings are enough for filtering).</summary>
        public static void Spread(Color32[] px, byte[] cover, int w, int h, int rings)
        {
            var done = (byte[])cover.Clone();
            var next = new List<int>();
            for (var ring = 0; ring < rings; ring++)
            {
                next.Clear();
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        var i = y * w + x;
                        if (done[i] != 0) continue;
                        var from = x > 0 && done[i - 1] != 0 ? i - 1 : x + 1 < w && done[i + 1] != 0 ? i + 1 : y > 0 && done[i - w] != 0 ? i - w : y + 1 < h && done[i + w] != 0 ? i + w : -1;
                        if (from < 0) continue;
                        px[i] = px[from];
                        next.Add(i);
                    }
                if (next.Count == 0) break;
                foreach (var i in next) done[i] = 1;
            }
        }


        /// <summary>
        /// The color half of a DXT5 block as a DXT1 block. DXT5 always blends four colors; DXT1 does that only when the first color is the larger one,
        /// so the two are swapped when needed. The colors stay exactly the same.
        /// </summary>
        public static void ColorBlock(byte[] from, int a, byte[] to, int b)
        {
            int c0 = from[a] | from[a + 1] << 8, c1 = from[a + 2] | from[a + 3] << 8;
            uint bits = (uint)(from[a + 4] | from[a + 5] << 8 | from[a + 6] << 16) | (uint)from[a + 7] << 24;
            if (c0 < c1) { var t = c0; c0 = c1; c1 = t; bits ^= 0x55555555u; }
            else if (c0 == c1) bits = 0;
            to[b] = (byte)c0; to[b + 1] = (byte)(c0 >> 8); to[b + 2] = (byte)c1; to[b + 3] = (byte)(c1 >> 8);
            to[b + 4] = (byte)bits; to[b + 5] = (byte)(bits >> 8); to[b + 6] = (byte)(bits >> 16); to[b + 7] = (byte)(bits >> 24);
        }

        /// <summary>
        /// A new texture whose mip levels are compressed one by one. The encoder of Unity returns wrong colors for levels that do not consist of
        /// whole blocks, so their last pixels are repeated up to the end of the block.
        /// </summary>
        /// <param name="level">Gives the pixels of a mip level, called from the largest to the smallest.</param>
        /// <returns>The texture before it is sent to the graphics card, that takes an Apply().</returns>
        public static Texture2D Compress(int w, int h, TextureFormat format, bool mips, bool linear, Func<int, Color32[]> level)
        {
            var t = new Texture2D(w, h, format, mips, linear);
            if (format == TextureFormat.RGBA32) { for (var m = 0; m < t.mipmapCount; m++) t.SetPixels32(level(m), m); return t; }
            int bw = (int)GraphicsFormatUtility.GetBlockWidth(t.graphicsFormat), bh = (int)GraphicsFormatUtility.GetBlockHeight(t.graphicsFormat), start = 0;
            var data = t.GetRawTextureData<byte>();
            for (var m = 0; m < t.mipmapCount; m++)
            {
                var px = level(m);
                int mw = Math.Max(1, w >> m), mh = Math.Max(1, h >> m), pw = (mw + bw - 1) / bw * bw, ph = (mh + bh - 1) / bh * bh;
                if (pw != mw || ph != mh)
                {
                    var all = new Color32[pw * ph];
                    for (var i = 0; i < all.Length; i++) all[i] = px[Math.Min(mh - 1, i / pw) * mw + Math.Min(mw - 1, i % pw)];
                    px = all;
                }
                var one = new Texture2D(pw, ph, TextureFormat.RGBA32, false, linear);
                try
                {
                    one.SetPixels32(px);
                    // for BC7 the best quality only takes a moment longer and halves the loss; for the others it makes no difference
                    EditorUtility.CompressTexture(one, format, format == TextureFormat.BC7 ? TextureCompressionQuality.Best : TextureCompressionQuality.Normal);
                    if (one.format != format) throw new NotSupportedException("Unity could not compress a texture as " + format + ".");
                    var blocks = one.GetRawTextureData<byte>();
                    NativeArray<byte>.Copy(blocks, 0, data, start, blocks.Length);
                    start += blocks.Length;
                }
                finally { Drop(one); }
            }
            return t;
        }

        /// <summary>Every pixel several times, for textures that show their pixels as squares.</summary>
        public static Color32[] Repeat(Color32[] src, int sw, int sh, int timesX, int timesY)
        {
            int w = sw * timesX, h = sh * timesY;
            var dst = new Color32[w * h];
            Parallel.For(0, h, y => { for (int x = 0, row = y / timesY * sw; x < w; x++) dst[y * w + x] = src[row + x / timesX]; });
            return dst;
        }

        public static void SetFlag(Texture2D t, bool streaming, bool readable)
        {
            using (var so = new SerializedObject(t))
            {
                var s = so.FindProperty("m_StreamingMipmaps"); if (s != null) s.boolValue = streaming;
                var r = so.FindProperty("m_IsReadable"); if (r != null) r.boolValue = readable;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
