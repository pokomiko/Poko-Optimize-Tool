// A graphics card in memory: textures with real pixels, the block formats, and the passes of Editor/Textures/PokoTexture.shader written in C#.
// It is off unless a test switches it on (GraphicsCard.On). Without it everything that needs one throws NotSupportedException, like on a computer without a graphics card.
//
// The passes follow the shader line by line. When the shader changes, change them here as well: GraphicsTests.KnowsTheShader fails until that is done.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;
using V4 = System.Numerics.Vector4;

namespace UnityEngine
{
    internal static class GraphicsCard
    {
        /// <summary>Whether there is one. <see cref="TestAvatar"/> goes back to none for every new avatar.</summary>
        internal static bool On;
        /// <summary>Has no memory left for another image.</summary>
        internal static bool Full;
        internal const string Tool = "Hidden/PokoOptimizedTool/Texture";
        internal static readonly Shader Work = new Shader { name = Tool }, Plain = new Shader { name = "Unlit/Color" }.With("_Color", ShaderPropertyType.Color, 0, Vector4.one);
        internal static void Need() { if (!On) throw new NotSupportedException("There is no graphics card in this test."); }

        // ---------------------------------------------------------------- color

        static readonly float[] Linear = Enumerable.Range(0, 256).Select(i => Exact(i / 255f)).ToArray();
        const int Fine = 1 << 14;
        static readonly float[] Encoded = Enumerable.Range(0, Fine + 2).Select(i => { var c = i / (double)Fine; return (float)(c <= .0031308 ? c * 12.92 : 1.055 * Math.Pow(c, 1 / 2.4) - .055); }).ToArray(), Decoded = Enumerable.Range(0, Fine + 2).Select(i => Exact(i / (float)Fine)).ToArray();
        static float Exact(float c) => c <= .04045f ? c / 12.92f : (float)Math.Pow((c + .055) / 1.055, 2.4);
        static float Look(float[] table, float v) { if (!(v > 0)) return 0; if (v >= 1) return 1; var at = v * Fine; var i = (int)at; return table[i] + (table[i + 1] - table[i]) * (at - i); }
        internal static float ToLinear(byte v) => Linear[v];
        internal static float ToLinear(float v) => Look(Decoded, v);
        internal static float ToSrgb(float v) => Look(Encoded, v);
        internal static byte ToByte(float v) => (byte)(!(v > 0) ? 0 : v >= 1 ? 255 : (int)(v * 255 + .5f));

        // ---------------------------------------------------------------- reading

        internal static (V4[] px, int w, int h) Level(Texture t, int level)
        {
            if (t is RenderTexture r) return (r.Data ?? throw new InvalidOperationException("reads an image that was never written"), r.width, r.height);
            var s = (Texture2D)t;
            level = Math.Min(level, s.mipmapCount - 1);
            return (s.Texels(level), Math.Max(1, s.width >> level), Math.Max(1, s.height >> level));
        }

        internal static int Around(int v, int n) { if ((uint)v < (uint)n) return v; v %= n; return v < 0 ? v + n : v; }
        internal static V4 Bilinear(V4[] px, int w, int h, float u, float v, bool clampU = false, bool clampV = false)
        {
            float x = u * w - .5f, y = v * h - .5f; int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y); float fx = x - x0, fy = y - y0;
            static int At(int i, int n, bool clamp) => clamp ? Math.Clamp(i, 0, n - 1) : Around(i, n);
            int a = At(x0, w, clampU), b = At(x0 + 1, w, clampU), c = At(y0, h, clampV) * w, d = At(y0 + 1, h, clampV) * w;
            return V4.Lerp(V4.Lerp(px[c + a], px[c + b], fx), V4.Lerp(px[d + a], px[d + b], fx), fy);
        }

        /// <summary>A texture the way a material shows it, in linear light.</summary>
        /// <param name="smooth">Mixes two levels also where the texture is set to jump from one to the next.</param>
        internal static V4 Sample(Texture2D t, float u, float v, float level, bool smooth = false)
        {
            level = Math.Clamp(level, 0, t.mipmapCount - 1);
            V4 At(int l)
            {
                var (px, w, h) = Level(t, l); bool cu = t.wrapModeU != TextureWrapMode.Repeat, cv = t.wrapModeV != TextureWrapMode.Repeat;
                if (t.filterMode != FilterMode.Point) return Bilinear(px, w, h, u, v, cu, cv);
                int x = (int)MathF.Floor(u * w), y = (int)MathF.Floor(v * h);
                return px[(cv ? Math.Clamp(y, 0, h - 1) : Around(y, h)) * w + (cu ? Math.Clamp(x, 0, w - 1) : Around(x, w))];
            }
            if (t.filterMode != FilterMode.Trilinear && !(smooth && t.filterMode == FilterMode.Bilinear)) return At((int)MathF.Round(level));
            var low = (int)level;
            return low == level ? At(low) : V4.Lerp(At(low), At(low + 1), level - low);
        }

        // ---------------------------------------------------------------- drawing into the active image

        static Material _pass;
        internal static bool Use(Material m, int pass) { Need(); if (m.shader.name != Tool || pass != 7) throw new NotSupportedException(m.shader.name + " " + pass); _pass = m; return true; }

        /// <summary>Pass 7: the UV triangles of a mesh. A pixel counts when its middle lies inside.</summary>
        internal static void Draw(Mesh mesh)
        {
            Need();
            var to = RenderTexture.active; var move = _pass.GetVector("_Move"); int w = to.width, h = to.height;
            var at = mesh.vertices.Select(v => new V2((v.x * move.x + move.z) * w, (v.y * move.y + move.w) * h)).ToArray();
            for (var slot = 0; slot < mesh.subMeshCount; slot++)
            {
                var n = mesh.GetIndices(slot);
                for (var i = 0; i + 2 < n.Length; i += 3)
                {
                    V2 a = at[n[i]], b = at[n[i + 1]], c = at[n[i + 2]];
                    var all = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                    if (all == 0) continue;
                    for (var y = Math.Max(0, (int)MathF.Floor(Math.Min(a.Y, Math.Min(b.Y, c.Y)))); y <= Math.Min(h - 1, (int)MathF.Ceiling(Math.Max(a.Y, Math.Max(b.Y, c.Y)))); y++)
                        for (var x = Math.Max(0, (int)MathF.Floor(Math.Min(a.X, Math.Min(b.X, c.X)))); x <= Math.Min(w - 1, (int)MathF.Ceiling(Math.Max(a.X, Math.Max(b.X, c.X)))); x++)
                        {
                            float px = x + .5f - a.X, py = y + .5f - a.Y, ofB = (px * (c.Y - a.Y) - py * (c.X - a.X)) / all, ofC = ((b.X - a.X) * py - (b.Y - a.Y) * px) / all;
                            if (ofB >= 0 && ofC >= 0 && ofB + ofC <= 1) to.Data[y * w + x] = V4.One;
                        }
                }
            }
        }
    }

    public sealed class RenderTexture : Texture
    {
        /// <summary>What was drawn, in linear light and already as exact as the format is.</summary>
        internal V4[] Data;
        /// <summary>Bytes that were copied without looking at them.</summary>
        internal byte[] Bits;
        /// <summary>What a <see cref="Camera"/> has drawn.</summary>
        internal Color32[] Pixels;
        readonly RenderTextureFormat _format;
        readonly bool _srgb;

        public RenderTexture(int width, int height, int depth) : this(width, height, depth, RenderTextureFormat.ARGB32) { }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format) : this(width, height, depth, format, RenderTextureReadWrite.Default) { }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format, RenderTextureReadWrite readWrite)
        {
            m_Width = width; m_Height = height; _format = format; _srgb = readWrite == RenderTextureReadWrite.sRGB;
            m_Format = format == RenderTextureFormat.ARGB32 ? _srgb ? GraphicsFormat.R8G8B8A8_SRGB : GraphicsFormat.R8G8B8A8_UNorm : format == RenderTextureFormat.ARGBFloat ? GraphicsFormat.R32G32B32A32_SFloat
                : format == RenderTextureFormat.RGFloat ? GraphicsFormat.R32G32_SFloat : format == RenderTextureFormat.RFloat ? GraphicsFormat.R32_SFloat : format == RenderTextureFormat.R8 ? GraphicsFormat.R8_UNorm : GraphicsFormat.R16G16B16A16_SFloat;
            m_WrapU = m_WrapV = TextureWrapMode.Clamp;
        }
        public RenderTexture(int width, int height, int depth, GraphicsFormat format) { m_Width = width; m_Height = height; m_Format = format; _format = RenderTextureFormat.ARGBFloat; }

        public RenderTextureFormat format => _format;
        public bool sRGB => _srgb;
        public bool useMipMap { get; set; }
        public int antiAliasing { get; set; }
        public static RenderTexture active { get; set; }
        public bool Create() { GraphicsCard.Need(); return !GraphicsCard.Full; }
        public void Release() { Data = null; Bits = null; Pixels = null; }

        internal void Fill(Func<int, int, V4> pixel)
        {
            var to = new V4[width * height];
            Parallel.For(0, height, y => { for (var x = 0; x < width; x++) to[y * width + x] = Rounded(pixel(x, y)); });
            Data = to; Bits = null; Pixels = null;
        }

        V4 Rounded(V4 v)
        {
            float Byte(float c) => GraphicsCard.ToByte(c) / 255f;
            float Color(float c) => _srgb ? GraphicsCard.ToLinear(GraphicsCard.ToByte(GraphicsCard.ToSrgb(c))) : Byte(c);
            switch (_format)
            {
                case RenderTextureFormat.ARGB32: return new V4(Color(v.X), Color(v.Y), Color(v.Z), Byte(v.W));
                case RenderTextureFormat.R8: return new V4(Byte(v.X), 0, 0, 1);
                case RenderTextureFormat.RFloat: return new V4(v.X, 0, 0, 1);
                case RenderTextureFormat.RGFloat: return new V4(v.X, v.Y, 0, 1);
                default: return v;
            }
        }

        /// <summary>The bytes as they lie in its memory.</summary>
        internal byte[] Bytes()
        {
            if (Bits != null) return Bits;
            if (Pixels != null) return MemoryMarshal.AsBytes(Pixels.AsSpan()).ToArray();
            if (Data == null) throw new InvalidOperationException("reads an image that was never written");
            switch (_format)
            {
                case RenderTextureFormat.ARGB32: return MemoryMarshal.AsBytes(Data.Select(v => { byte C(float c) => GraphicsCard.ToByte(_srgb ? GraphicsCard.ToSrgb(c) : c); return new Color32(C(v.X), C(v.Y), C(v.Z), GraphicsCard.ToByte(v.W)); }).ToArray().AsSpan()).ToArray();
                case RenderTextureFormat.ARGBFloat: return MemoryMarshal.AsBytes(Data.AsSpan()).ToArray();
                case RenderTextureFormat.R8: return Data.Select(v => GraphicsCard.ToByte(v.X)).ToArray();
                case RenderTextureFormat.RFloat: return MemoryMarshal.AsBytes(Data.Select(v => v.X).ToArray().AsSpan()).ToArray();
                default: throw new NotSupportedException("reads " + _format);
            }
        }
    }

    /// <summary>Without a graphics card it is only a size and a format, and what a <see cref="Camera"/> has drawn.</summary>
    public sealed class Texture2D : Texture
    {
        internal TextureFormat m_TextureFormat;
        byte[] _raw;
        Action _flush;
        V4[][] _seen;

        public Texture2D(int width, int height) : this(width, height, TextureFormat.RGBA32, true) { }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain) : this(width, height, format, mipChain, false) { }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain, bool linear)
        {
            m_Width = width; m_Height = height; m_TextureFormat = format;
            m_MipCount = mipChain ? 1 + (int)Math.Log2(Math.Max(width, height)) : 1;
            m_Format = GraphicsFormatUtility.GetGraphicsFormat(format, !linear);
        }
        public Texture2D(int width, int height, GraphicsFormat format, TextureCreationFlags flags)
        {
            GraphicsCard.Need();
            m_Width = width; m_Height = height; m_Format = format;
            m_TextureFormat = format == GraphicsFormat.R8_UNorm ? TextureFormat.R8 : format == GraphicsFormat.R32_SFloat ? TextureFormat.RFloat : format == GraphicsFormat.R32G32_SFloat ? TextureFormat.RGFloat : format == GraphicsFormat.R32G32B32A32_SFloat ? TextureFormat.RGBAFloat : TextureFormat.RGBA32;
        }

        public TextureFormat format => m_TextureFormat;
        public bool streamingMipmaps => false;
        public int requestedMipmapLevel { get; set; }
        public bool IsRequestedMipmapLevelLoaded() => true;
        public void ClearRequestedMipmapLevel() { }
        public static Texture2D whiteTexture => throw new NotSupportedException();

        static readonly Dictionary<int, Texture2D> Shared = new Dictionary<int, Texture2D>();
        internal static IntPtr Share(Texture2D t) { Shared[t.GetInstanceID()] = t; return (IntPtr)t.GetInstanceID(); }
        public static Texture2D CreateExternalTexture(int width, int height, TextureFormat format, bool mipChain, bool linear, IntPtr nativeTex)
        {
            GraphicsCard.Need();
            return new Texture2D(width, height, format, mipChain, linear) { _raw = Shared[(int)nativeTex].Raw };
        }

        // ---------------------------------------------------------------- bytes

        internal static int BlockSize(TextureFormat f) => f == TextureFormat.R8 ? 1 : f == TextureFormat.RGB24 ? 3 : f == TextureFormat.RFloat || f == TextureFormat.RGBA32 ? 4 : f == TextureFormat.RGFloat ? 8 : f == TextureFormat.RGBAFloat ? 16 : (int)GraphicsFormatUtility.GetBlockSize(GraphicsFormatUtility.GetGraphicsFormat(f, false));
        int BlockWidth => (int)GraphicsFormatUtility.GetBlockWidth(m_Format);
        int SizeOf(int level) { int b = BlockWidth, w = Math.Max(1, width >> level), h = Math.Max(1, height >> level); return (w + b - 1) / b * ((h + b - 1) / b) * BlockSize(m_TextureFormat); }
        int StartOf(int level) => Enumerable.Range(0, level).Sum(SizeOf);

        internal bool HasPixels => _raw != null;
        /// <summary>All levels, one after the other. They may be changed by who asked for them before, like in Unity.</summary>
        internal byte[] Raw { get { GraphicsCard.Need(); if (_raw == null) _raw = new byte[StartOf(mipmapCount)]; _flush?.Invoke(); return _raw; } }
        void Changed() { _flush = null; _seen = null; }

        public NativeArray<T> GetRawTextureData<T>() where T : struct
        {
            var raw = Raw; _seen = null;
            if (typeof(T) == typeof(byte)) return new NativeArray<T> { _data = (T[])(object)raw };
            var view = MemoryMarshal.Cast<byte, T>(raw).ToArray();
            _flush = () => { MemoryMarshal.AsBytes(view.AsSpan()).CopyTo(_raw); _seen = null; };
            return new NativeArray<T> { _data = view };
        }

        public void ReadPixels(Rect source, int destX, int destY, bool recalculateMipMaps = true)
        {
            var from = RenderTexture.active ?? throw new InvalidOperationException("nothing to read from");
            if (from.width != width || from.height != height) throw new NotSupportedException("only whole images");
            var bytes = from.Bytes();
            if (m_TextureFormat == TextureFormat.RGB24) bytes = bytes.Where((_, i) => i % 4 != 3).ToArray();
            if (bytes.Length != SizeOf(0)) throw new NotSupportedException("reads " + from.graphicsFormat + " as " + m_TextureFormat);
            _raw = bytes; Changed();
        }

        public void SetPixels32(Color32[] colors, int miplevel = 0)
        {
            if (m_TextureFormat != TextureFormat.RGBA32 || colors.Length * 4 != SizeOf(miplevel)) throw new NotSupportedException(colors.Length + " pixels for level " + miplevel + " of " + m_TextureFormat);
            MemoryMarshal.AsBytes(colors.AsSpan()).CopyTo(Raw.AsSpan(StartOf(miplevel))); Changed();
        }
        public Color32[] GetPixels32(int miplevel = 0)
        {
            if (_raw == null) throw new NotSupportedException();
            _flush?.Invoke();
            return Decoded(miplevel);
        }
        public void SetPixelData<T>(NativeArray<T> data, int mipLevel, int sourceDataStartIndex = 0) where T : struct => Put(MemoryMarshal.AsBytes(data._data.AsSpan(sourceDataStartIndex)), mipLevel);
        public void SetPixelData<T>(T[] data, int mipLevel, int sourceDataStartIndex = 0) where T : struct => Put(MemoryMarshal.AsBytes(data.AsSpan(sourceDataStartIndex)), mipLevel);
        void Put(ReadOnlySpan<byte> bytes, int level) { bytes.Slice(0, SizeOf(level)).CopyTo(Raw.AsSpan(StartOf(level))); Changed(); }
        public bool Reinitialize(int width, int height) { m_Width = width; m_Height = height; _raw = null; Changed(); return true; }

        public void Apply(bool updateMipmaps = true, bool makeNoLongerReadable = false)
        {
            var raw = Raw;
            if (!updateMipmaps || m_TextureFormat != TextureFormat.RGBA32) return;
            for (var level = 1; level < mipmapCount; level++)
            {
                int w = Math.Max(1, width >> level), h = Math.Max(1, height >> level), fw = Math.Max(1, width >> level - 1), fh = Math.Max(1, height >> level - 1);
                var from = Texels(level - 1); var srgb = GraphicsFormatUtility.IsSRGBFormat(m_Format);
                var to = new Color32[w * h];
                for (var i = 0; i < to.Length; i++)
                {
                    int x = i % w * 2, y = i / w * 2;
                    var v = (from[Math.Min(fh - 1, y) * fw + Math.Min(fw - 1, x)] + from[Math.Min(fh - 1, y) * fw + Math.Min(fw - 1, x + 1)] + from[Math.Min(fh - 1, y + 1) * fw + Math.Min(fw - 1, x)] + from[Math.Min(fh - 1, y + 1) * fw + Math.Min(fw - 1, x + 1)]) / 4;
                    byte C(float c) => GraphicsCard.ToByte(srgb ? GraphicsCard.ToSrgb(c) : c);
                    to[i] = new Color32(C(v.X), C(v.Y), C(v.Z), GraphicsCard.ToByte(v.W));
                }
                MemoryMarshal.AsBytes(to.AsSpan()).CopyTo(raw.AsSpan(StartOf(level))); Changed();
            }
        }

        // ---------------------------------------------------------------- pixels

        /// <summary>The stored values of a level, from the lowest row to the highest.</summary>
        Color32[] Decoded(int level)
        {
            int w = Math.Max(1, width >> level), h = Math.Max(1, height >> level), start = StartOf(level), b = BlockWidth, size = BlockSize(m_TextureFormat), columns = (w + b - 1) / b;
            var to = new Color32[w * h];
            if (m_TextureFormat == TextureFormat.RGBA32) { MemoryMarshal.Cast<byte, Color32>(_raw.AsSpan(start, w * h * 4)).CopyTo(to); return to; }
            if (m_TextureFormat == TextureFormat.RGB24) { for (var i = 0; i < to.Length; i++) to[i] = new Color32(_raw[start + i * 3], _raw[start + i * 3 + 1], _raw[start + i * 3 + 2], 255); return to; }
            if (b == 1) throw new NotSupportedException("bytes of " + m_TextureFormat);
            Parallel.For(0, (h + b - 1) / b, by =>
            {
                var px = new Color32[b * b];
                for (var bx = 0; bx < columns; bx++)
                {
                    PokoBlocks.Read(m_TextureFormat, _raw, start + (by * columns + bx) * size, px, b);
                    for (var y = 0; y < b && by * b + y < h; y++) for (var x = 0; x < b && bx * b + x < w; x++) to[(by * b + y) * w + bx * b + x] = px[y * b + x];
                }
            });
            return to;
        }

        /// <summary>A level the way a shader gets it: numbers in linear light.</summary>
        internal V4[] Texels(int level)
        {
            // asked for every pixel of a picture, by several threads
            var seen = _seen; if (_flush == null && seen != null && System.Threading.Volatile.Read(ref seen[level]) is V4[] known) { GraphicsCard.Need(); return known; }
            var raw = Raw;
            lock (this)
            {
                if (_seen == null) _seen = new V4[mipmapCount][];
                if (_seen[level] != null) return _seen[level];
                int count = Math.Max(1, width >> level) * Math.Max(1, height >> level), start = StartOf(level);
                if (m_TextureFormat == TextureFormat.RFloat) return _seen[level] = MemoryMarshal.Cast<byte, float>(raw.AsSpan(start, count * 4)).ToArray().Select(v => new V4(v, 0, 0, 1)).ToArray();
                if (m_TextureFormat == TextureFormat.RGFloat) return _seen[level] = MemoryMarshal.Cast<byte, V2>(raw.AsSpan(start, count * 8)).ToArray().Select(v => new V4(v.X, v.Y, 0, 1)).ToArray();
                var srgb = GraphicsFormatUtility.IsSRGBFormat(m_Format);
                float C(byte c) => srgb ? GraphicsCard.ToLinear(c) : c / 255f;
                return _seen[level] = Decoded(level).Select(p => new V4(C(p.r), C(p.g), C(p.b), p.a / 255f)).ToArray();
            }
        }

        /// <summary>What <see cref="UnityEditor.EditorUtility.CompressTexture"/> does.</summary>
        internal void Compress(TextureFormat to)
        {
            if (m_TextureFormat != TextureFormat.RGBA32) throw new NotSupportedException("compresses " + m_TextureFormat);
            _flush?.Invoke();
            var levels = Enumerable.Range(0, mipmapCount).Select(Decoded).ToArray();
            var srgb = GraphicsFormatUtility.IsSRGBFormat(m_Format);
            m_TextureFormat = to; m_Format = GraphicsFormatUtility.GetGraphicsFormat(to, srgb); _raw = null; Changed();
            int b = BlockWidth, size = BlockSize(to);
            var raw = Raw;
            for (var level = 0; level < levels.Length; level++)
            {
                int w = Math.Max(1, width >> level), h = Math.Max(1, height >> level), start = StartOf(level), columns = (w + b - 1) / b; var from = levels[level];
                Parallel.For(0, (h + b - 1) / b, by =>
                {
                    var px = new Color32[b * b];
                    for (var bx = 0; bx < columns; bx++)
                    {
                        for (var i = 0; i < px.Length; i++) px[i] = from[Math.Min(h - 1, by * b + i / b) * w + Math.Min(w - 1, bx * b + i % b)];
                        PokoBlocks.Write(to, px, raw, start + (by * columns + bx) * size, b);
                    }
                });
            }
        }

        /// <summary>A texture of the project with these pixels, in any format and with all of its smaller levels.</summary>
        internal static Texture2D Of(string name, int w, int h, TextureFormat format, bool linear, Func<int, int, Color32> pixel)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = name };
            t.SetPixels32(Enumerable.Range(0, w * h).Select(i => pixel(i % w, i / w)).ToArray());
            t.Apply();
            if (format != TextureFormat.RGBA32) t.Compress(format);
            return t;
        }
    }

    public static class Graphics
    {
        static bool Ours(Material m) => m.shader.name == GraphicsCard.Tool;
        public static void Blit(Texture source, RenderTexture dest)
        {
            GraphicsCard.Need();
            // the size of the target tells the graphics card which level it has to take
            var level = Math.Max(0, (int)Math.Round(Math.Log2(Math.Max((double)source.width / dest.width, (double)source.height / dest.height))));
            var (px, w, h) = GraphicsCard.Level(source, level);
            dest.Fill((x, y) => w == dest.width && h == dest.height ? px[y * w + x] : GraphicsCard.Bilinear(px, w, h, (x + .5f) / dest.width, (y + .5f) / dest.height));
        }
        public static void Blit(Texture source, RenderTexture dest, Material mat, int pass = -1)
        {
            GraphicsCard.Need();
            if (source || !Ours(mat)) throw new NotSupportedException();
            dest.Fill(new PokoPasses(mat).Of(pass));
        }
        public static void CopyTexture(Texture src, int srcElement, int srcMip, Texture dst, int dstElement, int dstMip) => CopyTexture(src, srcElement, srcMip, 0, 0, src.width, src.height, dst, dstElement, dstMip, 0, 0);
        public static void CopyTexture(Texture src, int srcElement, int srcMip, int srcX, int srcY, int srcWidth, int srcHeight, Texture dst, int dstElement, int dstMip, int dstX, int dstY)
        {
            GraphicsCard.Need();
            if (src is RenderTexture from && dst is RenderTexture to)
            {
                if (to.Data == null) to.Data = new V4[to.width * to.height];
                for (var y = 0; y < srcHeight; y++) Array.Copy(from.Data, (srcY + y) * from.width + srcX, to.Data, (dstY + y) * to.width + dstX, srcWidth);
            }
            else if (src is RenderTexture image && dst is Texture2D t && t.format == TextureFormat.RGBA32 && image.width == t.width && image.height == t.height) t.SetPixelData(image.Bytes(), dstMip);
            else if (src is Texture2D blocks && dst is RenderTexture bits && GraphicsFormatUtility.IsCompressedFormat(blocks.graphicsFormat))
            {
                // Unity refuses this for a crunched one and writes an error every time
                if (GraphicsFormatUtility.IsCrunchFormat(blocks.format)) throw new NotSupportedException("Crunch compressed textures");
                int size = Texture2D.BlockSize(blocks.format), start = Enumerable.Range(0, srcMip).Sum(m => (Math.Max(1, blocks.width >> m) + 3) / 4 * ((Math.Max(1, blocks.height >> m) + 3) / 4)) * size;
                bits.Bits = blocks.Raw.AsSpan(start, srcWidth / 4 * (srcHeight / 4) * size).ToArray();
            }
            else throw new NotSupportedException();
        }
        public static void ExecuteCommandBuffer(CommandBuffer buffer) => GraphicsCard.Need();
        public static void SetRenderTarget(RenderTexture rt) => RenderTexture.active = rt;
        public static void DrawMeshNow(Mesh mesh, Matrix4x4 matrix) => GraphicsCard.Draw(mesh);
    }

    public static class GL
    {
        public static void Flush() { }
        public static void Clear(bool clearDepth, bool clearColor, Color backgroundColor) { GraphicsCard.Need(); RenderTexture.active.Fill((x, y) => new V4(backgroundColor.r, backgroundColor.g, backgroundColor.b, backgroundColor.a)); }
    }

    /// <summary>PNG files, as far as the tests write them: 8 bits with or without alpha.</summary>
    public static class ImageConversion
    {
        public static byte[] EncodeToPNG(this Texture2D tex)
        {
            var px = tex.GetPixels32(); int w = tex.width, h = tex.height;
            var rows = new MemoryStream();
            using (var z = new ZLibStream(rows, CompressionLevel.Fastest, true)) for (var y = h - 1; y >= 0; y--) { z.WriteByte(0); z.Write(MemoryMarshal.AsBytes(px.AsSpan(y * w, w))); }
            var all = new MemoryStream(); all.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            byte[] Number(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
            void Chunk(string name, byte[] data) { all.Write(Number(data.Length)); var body = System.Text.Encoding.ASCII.GetBytes(name).Concat(data).ToArray(); all.Write(body); all.Write(Number((int)Check(body))); }
            Chunk("IHDR", Number(w).Concat(Number(h)).Concat(new byte[] { 8, 6, 0, 0, 0 }).ToArray()); Chunk("IDAT", rows.ToArray()); Chunk("IEND", new byte[0]);
            return all.ToArray();
        }

        static uint Check(byte[] data)
        {
            var c = uint.MaxValue;
            foreach (var b in data) { c ^= b; for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; }
            return ~c;
        }

        public static bool LoadImage(this Texture2D tex, byte[] data, bool markNonReadable = false)
        {
            GraphicsCard.Need();
            int At(int i) => data[i] << 24 | data[i + 1] << 16 | data[i + 2] << 8 | data[i + 3];
            if (data.Length < 33 || data[1] != 'P' || data[24] != 8 || data[25] != 6 && data[25] != 2 || data[28] != 0) return false;
            int w = At(16), h = At(20), n = data[25] == 6 ? 4 : 3;
            var packed = new MemoryStream();
            for (var i = 8; i + 8 < data.Length; i += At(i) + 12) if (data[i + 4] == 'I' && data[i + 5] == 'D') packed.Write(data, i + 8, At(i));
            packed.Position = 0;
            var rows = new MemoryStream(); using (var z = new ZLibStream(packed, CompressionMode.Decompress)) z.CopyTo(rows);
            var all = rows.ToArray(); var px = new Color32[w * h]; var stride = w * n;
            for (var y = 0; y < h; y++)
                for (var i = 0; i < stride; i++)
                {
                    int o = y * (stride + 1) + 1 + i, a = i >= n ? all[o - n] : 0, b = y > 0 ? all[o - stride - 1] : 0, c = i >= n && y > 0 ? all[o - stride - 1 - n] : 0, p = a + b - c;
                    int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                    all[o] += (byte)(all[y * (stride + 1)] switch { 1 => a, 2 => b, 3 => (a + b) / 2, 4 => pa <= pb && pa <= pc ? a : pb <= pc ? b : c, _ => 0 });
                }
            for (var i = 0; i < px.Length; i++) { var o = (h - 1 - i / w) * (stride + 1) + 1 + i % w * n; px[i] = new Color32(all[o], all[o + 1], all[o + 2], n == 4 ? all[o + 3] : (byte)255); }
            // a picture with alpha gets a format with alpha, whatever the texture had before
            tex.m_Format = GraphicsFormatUtility.GetGraphicsFormat(TextureFormat.RGBA32, GraphicsFormatUtility.IsSRGBFormat(tex.graphicsFormat)); tex.m_TextureFormat = TextureFormat.RGBA32;
            tex.Reinitialize(w, h); tex.SetPixels32(px);
            return true;
        }
    }

    // ---------------------------------------------------------------- block formats

    /// <summary>
    /// DXT1, DXT5, BC4 and BC5 as every graphics card reads them, because the tool takes their blocks apart. Of BC7, ASTC and ETC2 only whole blocks are moved,
    /// so those only have the same size and about the same quality here.
    /// </summary>
    internal static class PokoBlocks
    {
        static V4 Vec(Color32 c) => new V4(c.r, c.g, c.b, c.a);
        static Color32 Col(V4 v) => new Color32(B(v.X), B(v.Y), B(v.Z), B(v.W));
        static byte B(float v) => (byte)Math.Clamp((int)MathF.Round(v), 0, 255);

        /// <summary>The ends of the line that lies closest to these colors.</summary>
        static (V4 a, V4 b) Line(V4[] px)
        {
            var mean = px.Aggregate(V4.Zero, (s, p) => s + p) / px.Length;
            V4 x = V4.Zero, y = V4.Zero, z = V4.Zero, w = V4.Zero;
            foreach (var p in px) { var d = p - mean; x += d * d.X; y += d * d.Y; z += d * d.Z; w += d * d.W; }
            var axis = new[] { x, y, z, w }.OrderByDescending(v => v.LengthSquared()).First();
            if (axis.LengthSquared() < 1e-6f) return (mean, mean);
            for (var i = 0; i < 6; i++) { axis = new V4(V4.Dot(x, axis), V4.Dot(y, axis), V4.Dot(z, axis), V4.Dot(w, axis)); axis /= axis.Length(); }
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var p in px) { var t = V4.Dot(p - mean, axis); lo = Math.Min(lo, t); hi = Math.Max(hi, t); }
            return (mean + axis * hi, mean + axis * lo);
        }

        static int Nearest(V4[] palette, V4 p) { var best = 0; for (var i = 1; i < palette.Length; i++) if (V4.DistanceSquared(palette[i], p) < V4.DistanceSquared(palette[best], p)) best = i; return best; }
        static float Error(V4[] palette, V4[] px) => px.Sum(p => V4.DistanceSquared(palette[Nearest(palette, p)], p));

        /// <summary>Moves the ends so that the colors fit best to the steps they have now.</summary>
        static (V4 a, V4 b) Better(V4[] px, V4[] palette, float[] share)
        {
            float aa = 0, ab = 0, bb = 0; V4 pa = V4.Zero, pb = V4.Zero;
            foreach (var p in px) { float s = share[Nearest(palette, p)], t = 1 - s; aa += s * s; ab += s * t; bb += t * t; pa += p * s; pb += p * t; }
            var det = aa * bb - ab * ab;
            return Math.Abs(det) < 1e-4f ? (palette[0], palette[1]) : (V4.Clamp((pa * bb - pb * ab) / det, V4.Zero, new V4(255)), V4.Clamp((pb * aa - pa * ab) / det, V4.Zero, new V4(255)));
        }

        // ---------------------------------------------------------------- DXT

        static int Small(V4 v) => (int)MathF.Round(Math.Clamp(v.X, 0, 255) / 255 * 31) << 11 | (int)MathF.Round(Math.Clamp(v.Y, 0, 255) / 255 * 63) << 5 | (int)MathF.Round(Math.Clamp(v.Z, 0, 255) / 255 * 31);
        static V4 Large(int c) { int r = c >> 11 & 31, g = c >> 5 & 63, b = c & 31; return new V4(r << 3 | r >> 2, g << 2 | g >> 4, b << 3 | b >> 2, 255); }
        static V4[] Colors(int c0, int c1, bool four)
        {
            V4 a = Large(c0), b = Large(c1);
            return four || c0 > c1 ? new[] { a, b, (a * 2 + b) / 3, (a + b * 2) / 3 } : new[] { a, b, (a + b) / 2, V4.Zero };
        }
        static readonly float[] Thirds = { 1, 0, 2 / 3f, 1 / 3f };

        static void WriteColor(Color32[] px, byte[] to, int at)
        {
            var all = px.Select(p => new V4(p.r, p.g, p.b, 255)).ToArray();
            var (a, b) = Line(all); int c0 = Small(a), c1 = Small(b);
            for (var i = 0; i < 2; i++)
            {
                var (x, y) = Better(all, Colors(Math.Max(c0, c1), Math.Min(c0, c1), true), Thirds); int n0 = Small(x), n1 = Small(y);
                if (Error(Colors(n0, n1, true), all) < Error(Colors(c0, c1, true), all)) { c0 = n0; c1 = n1; }
            }
            if (c0 < c1) (c0, c1) = (c1, c0);
            var palette = Colors(c0, c1, true); uint bits = 0;
            if (c0 != c1) for (var i = 0; i < 16; i++) bits |= (uint)Nearest(palette, all[i]) << i * 2;
            to[at] = (byte)c0; to[at + 1] = (byte)(c0 >> 8); to[at + 2] = (byte)c1; to[at + 3] = (byte)(c1 >> 8); BitConverter.TryWriteBytes(to.AsSpan(at + 4), bits);
        }
        static void ReadColor(byte[] from, int at, Color32[] px, bool four)
        {
            var palette = Colors(from[at] | from[at + 1] << 8, from[at + 2] | from[at + 3] << 8, four); var bits = BitConverter.ToUInt32(from, at + 4);
            for (var i = 0; i < 16; i++) px[i] = Col(palette[bits >> i * 2 & 3]);
        }

        static float[] Steps(int a, int b) => a > b ? new float[] { a, b, (6 * a + b) / 7f, (5 * a + 2 * b) / 7f, (4 * a + 3 * b) / 7f, (3 * a + 4 * b) / 7f, (2 * a + 5 * b) / 7f, (a + 6 * b) / 7f }
            : new float[] { a, b, (4 * a + b) / 5f, (3 * a + 2 * b) / 5f, (2 * a + 3 * b) / 5f, (a + 4 * b) / 5f, 0, 255 };
        static void WriteOne(Color32[] px, Func<Color32, byte> channel, byte[] to, int at)
        {
            int hi = px.Max(channel), lo = px.Min(channel); var steps = Steps(hi, lo); ulong bits = 0;
            if (hi != lo) for (var i = 0; i < 16; i++) { var v = channel(px[i]); var best = 0; for (var k = 1; k < 8; k++) if (Math.Abs(steps[k] - v) < Math.Abs(steps[best] - v)) best = k; bits |= (ulong)best << i * 3; }
            to[at] = (byte)hi; to[at + 1] = (byte)lo; for (var i = 0; i < 6; i++) to[at + 2 + i] = (byte)(bits >> i * 8);
        }
        static byte[] ReadOne(byte[] from, int at)
        {
            var steps = Steps(from[at], from[at + 1]); ulong bits = 0; for (var i = 0; i < 6; i++) bits |= (ulong)from[at + 2 + i] << i * 8;
            return Enumerable.Range(0, 16).Select(i => B(steps[bits >> i * 3 & 7])).ToArray();
        }

        // ---------------------------------------------------------------- the larger ones

        sealed class Bits
        {
            readonly byte[] _in; readonly int _at; int _pos;
            public Bits(byte[] data, int at) { _in = data; _at = at; }
            public void Put(int v, int count) { for (var i = 0; i < count; i++, _pos++) if ((v >> i & 1) != 0) _in[_at + _pos / 8] |= (byte)(1 << _pos % 8); }
            public int Take(int count) { var v = 0; for (var i = 0; i < count; i++, _pos++) v |= (_in[_at + _pos / 8] >> _pos % 8 & 1) << i; return v; }
        }

        static V4[] Ramp(V4 a, V4 b, int steps) => Enumerable.Range(0, steps).Select(i => V4.Lerp(a, b, i / (steps - 1f))).ToArray();

        /// <summary>Two ways like in BC7: one line through all four channels with sixteen steps, or the alpha apart from the colors with four steps each.</summary>
        static void WriteFine(Color32[] px, byte[] to, int at)
        {
            Array.Clear(to, at, 16);
            var all = px.Select(Vec).ToArray(); var (a, b) = Line(all);
            V4 Seven(V4 v, out int p) { var opaque = v.W >= 254.5f; p = opaque ? 1 : 0; float Q(float c) => Math.Clamp(MathF.Round((c - (opaque ? 1 : 0)) / 2), 0, 127) * 2 + (opaque ? 1 : 0); return new V4(Q(v.X), Q(v.Y), Q(v.Z), Q(v.W)); }
            V4 a7 = Seven(a, out var pa), b7 = Seven(b, out var pb); var together = Ramp(a7, b7, 16);
            var colors = px.Select(p => new V4(p.r, p.g, p.b, 0)).ToArray(); var (c, d) = Line(colors);
            V4 Full(V4 v) { float Q(float x) { var q = Math.Clamp((int)MathF.Round(x / 255 * 127), 0, 127); return q << 1 | q >> 6; } return new V4(Q(v.X), Q(v.Y), Q(v.Z), 0); }
            V4 c7 = Full(c), d7 = Full(d); int hi = px.Max(p => p.a), lo = px.Min(p => p.a); V4[] apart = Ramp(c7, d7, 4), alphas = Ramp(new V4(hi), new V4(lo), 4);
            var bits = new Bits(to, at);
            if (Error(together, all) <= Error(apart, colors) + px.Sum(p => { var e = alphas[Nearest(alphas, new V4(p.a))].X - p.a; return e * e; }))
            {
                bits.Put(0, 1);
                foreach (var (v, p) in new[] { (a7, pa), (b7, pb) }) { bits.Put(p, 1); foreach (var x in new[] { v.X, v.Y, v.Z, v.W }) bits.Put((int)x >> 1, 7); }
                foreach (var p in all) bits.Put(Nearest(together, p), 4);
                return;
            }
            bits.Put(1, 1);
            foreach (var v in new[] { c7, d7 }) foreach (var x in new[] { v.X, v.Y, v.Z }) bits.Put((int)x >> 1, 7);
            bits.Put(hi, 8); bits.Put(lo, 8);
            for (var i = 0; i < 16; i++) { bits.Put(Nearest(apart, colors[i]), 2); bits.Put(Nearest(alphas, new V4(px[i].a)), 2); }
        }
        static void ReadFine(byte[] from, int at, Color32[] px)
        {
            var bits = new Bits(from, at);
            if (bits.Take(1) == 0)
            {
                V4 End() { var p = bits.Take(1); float X() => bits.Take(7) << 1 | p; return new V4(X(), X(), X(), X()); }
                V4 a = End(), b = End(); var ramp = Ramp(a, b, 16);
                for (var i = 0; i < 16; i++) px[i] = Col(ramp[bits.Take(4)]);
                return;
            }
            V4 Color() { float X() { var q = bits.Take(7); return q << 1 | q >> 6; } return new V4(X(), X(), X(), 0); }
            V4 c = Color(), d = Color(); int hi = bits.Take(8), lo = bits.Take(8); V4[] colors = Ramp(c, d, 4), alphas = Ramp(new V4(hi), new V4(lo), 4);
            for (var i = 0; i < 16; i++) { var v = colors[bits.Take(2)]; v.W = alphas[bits.Take(2)].X; px[i] = Col(v); }
        }

        /// <summary>Like ASTC: two colors and a grid of 4 x 4 weights for a block of any size.</summary>
        static void WriteGrid(Color32[] px, byte[] to, int at, int b)
        {
            var all = px.Select(Vec).ToArray(); var (x, y) = Line(all); x = Vec(Col(x)); y = Vec(Col(y)); var way = y - x; var length = way.LengthSquared();
            float[] sum = new float[16], n = new float[16];
            for (var i = 0; i < all.Length; i++) foreach (var (cell, k) in Cells(i % b, i / b, b)) { sum[cell] += k * k * (length == 0 ? 0 : Math.Clamp(V4.Dot(all[i] - x, way) / length, 0, 1)); n[cell] += k * k; }
            foreach (var v in new[] { x, y }) { var c = Col(v); to[at++] = c.r; to[at++] = c.g; to[at++] = c.b; to[at++] = c.a; }
            for (var i = 0; i < 16; i += 2) to[at++] = (byte)((int)MathF.Round(n[i] == 0 ? 0 : sum[i] / n[i] * 15) | (int)MathF.Round(n[i + 1] == 0 ? 0 : sum[i + 1] / n[i + 1] * 15) << 4);
        }
        static IEnumerable<(int cell, float share)> Cells(int px, int py, int b)
        {
            float x = px * 3f / (b - 1), y = py * 3f / (b - 1); int x0 = Math.Min(2, (int)x), y0 = Math.Min(2, (int)y);
            for (var k = 0; k < 4; k++) { var s = ((k & 1) == 0 ? 1 - (x - x0) : x - x0) * (k < 2 ? 1 - (y - y0) : y - y0); if (s > 1e-5f) yield return ((y0 + k / 2) * 4 + x0 + (k & 1), s); }
        }
        static void ReadGrid(byte[] from, int at, Color32[] px, int b)
        {
            V4 x = new V4(from[at], from[at + 1], from[at + 2], from[at + 3]), y = new V4(from[at + 4], from[at + 5], from[at + 6], from[at + 7]);
            for (var i = 0; i < px.Length; i++) px[i] = Col(V4.Lerp(x, y, Cells(i % b, i / b, b).Sum(c => c.share * (from[at + 8 + c.cell / 2] >> c.cell % 2 * 4 & 15) / 15f)));
        }

        // ---------------------------------------------------------------- all of them

        internal static void Write(TextureFormat f, Color32[] px, byte[] to, int at, int b)
        {
            switch (f)
            {
                case TextureFormat.DXT1: case TextureFormat.DXT1Crunched: case TextureFormat.ETC_RGB4: case TextureFormat.ETC2_RGB: WriteColor(px, to, at); break;
                case TextureFormat.DXT5: case TextureFormat.DXT5Crunched: WriteOne(px, p => p.a, to, at); WriteColor(px, to, at + 8); break;
                case TextureFormat.BC4: WriteOne(px, p => p.r, to, at); break;
                case TextureFormat.BC5: WriteOne(px, p => p.r, to, at); WriteOne(px, p => p.g, to, at + 8); break;
                case TextureFormat.BC7: WriteFine(px, to, at); break;
                default: WriteGrid(px, to, at, b); break;
            }
        }
        internal static void Read(TextureFormat f, byte[] from, int at, Color32[] px, int b)
        {
            byte[] one, two;
            switch (f)
            {
                case TextureFormat.DXT1: case TextureFormat.DXT1Crunched: case TextureFormat.ETC_RGB4: case TextureFormat.ETC2_RGB: ReadColor(from, at, px, false); break;
                case TextureFormat.DXT5: case TextureFormat.DXT5Crunched: ReadColor(from, at + 8, px, true); one = ReadOne(from, at); for (var i = 0; i < 16; i++) px[i].a = one[i]; break;
                case TextureFormat.BC4: one = ReadOne(from, at); for (var i = 0; i < 16; i++) px[i] = new Color32(one[i], 0, 0, 255); break;
                case TextureFormat.BC5: one = ReadOne(from, at); two = ReadOne(from, at + 8); for (var i = 0; i < 16; i++) px[i] = new Color32(one[i], two[i], 0, 255); break;
                case TextureFormat.BC7: ReadFine(from, at, px); break;
                default: ReadGrid(from, at, px, b); break;
            }
        }
    }

    // ---------------------------------------------------------------- the shader of the tool

    /// <summary>One image of Hidden/PokoOptimizedTool/Texture, with the settings that the material has at that moment. The names are those of the shader.</summary>
    internal sealed class PokoPasses
    {
        const int Tile = 16;
        readonly Material _m;
        readonly V4[] _source, _small, _difference, _plain, _keen, _mask, _mean, _ground, _spread;
        readonly int _w, _h, _sw, _sh, _kind, _effect, _dw, _dh, _kw, _kh, _meanW;
        readonly float _tx, _ty, _stx, _sty, _cutoff, _strength;
        readonly bool _blend, _masked, _opaque, _last, _most, _onlyRed, _stretched, _clampU, _clampV, _hasGround;
        readonly V4 _channels, _step, _tone, _place;
        readonly V3[] _looks = new V3[4];
        readonly Texture2D _picture;

        static V4 N(Vector4 v) => new V4(v.x, v.y, v.z, v.w);
        int I(string n) => _m.GetInteger(n);
        float F(string n) => _m.GetFloat(n);

        public PokoPasses(Material m)
        {
            _m = m;
            V4[] Px(string n, int level, out int w, out int h) { w = h = 0; var t = m.GetTexture(n); if (!t) return null; var (px, a, b) = GraphicsCard.Level(t, level); w = a; h = b; return px; }
            V4[] P(string n) => Px(n, 0, out _, out _);
            Vector4 size = m.GetVector("_Size"), small = m.GetVector("_SmallSize"), clamp = m.GetVector("_Clamp");
            _w = (int)size.x; _h = (int)size.y; _tx = size.z; _ty = size.w; _sw = (int)small.x; _sh = (int)small.y; _stx = small.z; _sty = small.w;
            _source = P("_Source"); _small = Px("_Small", I("_SmallLevel"), out _, out _); _difference = Px("_Difference", 0, out _dw, out _dh); _plain = P("_Plain"); _keen = Px("_Keen", 0, out _kw, out _kh); _mask = P("_Mask"); _mean = Px("_Mean", 0, out _meanW, out _); _ground = P("_Ground"); _spread = P("_Spread");
            _kind = I("_Kind"); _effect = I("_Effect"); _blend = I("_Blend") != 0; _masked = I("_Masked") != 0; _opaque = I("_Opaque") != 0; _last = I("_Last") != 0; _most = I("_Most") != 0; _onlyRed = I("_OnlyRed") != 0; _stretched = I("_Stretched") != 0; _hasGround = I("_Grounded") != 0 && _ground != null;
            _clampU = clamp.x != 0; _clampV = clamp.y != 0; _cutoff = F("_Cutoff"); _strength = F("_Strength");
            _channels = N(m.GetVector("_Channels")); _step = N(m.GetVector("_Step")); _tone = N(m.GetVector("_Tone")); _place = N(m.GetVector("_Place")); _picture = m.GetTexture("_Picture") as Texture2D;
            var looks = m.Arrays.TryGetValue("_Looks", out var l) ? l : new Vector4[4]; for (var i = 0; i < 4; i++) _looks[i] = new V3(looks[i].x, looks[i].y, looks[i].z);
        }

        static float Sat(float v) => !(v > 0) ? 0 : v > 1 ? 1 : v;
        static V4 Sat(V4 v) => V4.Clamp(v, V4.Zero, V4.One);
        static V4 Srgb(V4 c) => new V4(GraphicsCard.ToSrgb(c.X), GraphicsCard.ToSrgb(c.Y), GraphicsCard.ToSrgb(c.Z), c.W);
        static V4 Linear(V4 c) => new V4(GraphicsCard.ToLinear(c.X), GraphicsCard.ToLinear(c.Y), GraphicsCard.ToLinear(c.Z), c.W);

        float Light(V3 n, V3 d)
        {
            var c = V3.Dot(n, d);
            if (_effect == 1)
            {
                V3 side = V3.Normalize(new V3(d.Z, 0, -d.X)), up = V3.Cross(d, side), at = n.X * side + n.Y * up + n.Z * d;
                var p = _picture ? GraphicsCard.Sample(_picture, (at.X * .5f + .5f) * _place.X + _place.Z, (at.Y * .5f + .5f) * _place.Y + _place.W, _tone.Z) : V4.One;
                return p.X * .3f + p.Y * .5f + p.Z * .2f;
            }
            if (_effect == 4) { float r = _step.Z * _step.Z, q = Sat(c) * Sat(c) * (r - 1) + 1; return r / (q * q); }
            var v = _effect == 0 ? c * .5f + .5f : MathF.Pow(MathF.Max(1e-5f, _effect == 2 ? 1 - MathF.Abs(c) : c), _step.Z);
            return Sat((v - _step.X) / (_step.Y - _step.X));
        }

        V3 Direction(float x, float y) { x *= _step.W; y *= _step.W; return V3.Normalize(new V3(x, y, MathF.Sqrt(1 - Sat(x * x + y * y)))); }
        V3 Face(int tx, int ty) { if (_kind != 3) return V3.UnitZ; var c = _mean[ty * _meanW + tx]; return Direction(c.X * 2 - 1, c.Y * 2 - 1); }

        V4 Lit(float x, float y, V3 facing)
        {
            V3 n = Direction(x, y), both = facing + V3.UnitZ;
            n += new V3(0, 0, 2 * V3.Dot(n, facing)) - both * V3.Dot(n, both) / (1 + facing.Z);
            var s = Sat(new V4(_tone.X) + _tone.Y * new V4(Light(n, _looks[0]), Light(n, _looks[1]), Light(n, _looks[2]), Light(n, _looks[3])));
            return new V4(GraphicsCard.ToSrgb(s.X), GraphicsCard.ToSrgb(s.Y), GraphicsCard.ToSrgb(s.Z), GraphicsCard.ToSrgb(s.W));
        }

        V4 Shown(V4 c, V3 facing = default)
        {
            float x = c.X * c.W * 2 - 1, y = c.Y * 2 - 1;
            return _kind == 3 ? Lit(x, y, facing) : _kind == 2 ? new V4(x, y, 0, 0) : _kind == 1 ? Srgb(c) : c;
        }
        V4 Stored(V4 s) => _kind == 2 ? new V4(s.X * .5f + .5f, s.Y * .5f + .5f, MathF.Sqrt(Sat(1 - s.X * s.X - s.Y * s.Y)) * .5f + .5f, 1) : _kind == 1 ? Linear(s) : s;

        int Inside(int x, int y, int w, int h) => (_clampV ? Math.Clamp(y, 0, h - 1) : GraphicsCard.Around(y, h)) * w + (_clampU ? Math.Clamp(x, 0, w - 1) : GraphicsCard.Around(x, w));
        V4 Judged(V4 c)
        {
            if (_cutoff >= 0) c.W = c.W >= _cutoff ? 1 : 0;
            if (_blend) c = new V4(c.X * c.W, c.Y * c.W, c.Z * c.W, c.W);
            return c * _channels;
        }
        V4 Source(int x, int y) { var c = _source[Inside(x, y, _w, _h)]; if (_opaque) c.W = 1; return c; }
        bool Seen(int x, int y) => !_masked || _mask[Inside(x, y, _w, _h)].X > 0;
        static float Held(float v, float texel, bool clamp) => clamp ? Math.Clamp(v, texel * .5f, 1 - texel * .5f) : v;
        V4 Enlarged(float u, float v) => GraphicsCard.Bilinear(_small, _sw, _sh, Held(u, _stx, _clampU), Held(v, _sty, _clampV));
        V4 Between(float u, float v) { var c = GraphicsCard.Bilinear(_source, _w, _h, Held(u, _tx, _clampU), Held(v, _ty, _clampV)); if (_opaque) c.W = 1; return c; }

        V4 Area(int ax, int ay, bool all)
        {
            float fx = _w * _stx, fy = _h * _sty, lx = ax * fx, ly = ay * fy, hx = lx + fx, hy = ly + fy;
            V4 sum = V4.Zero; float weight = 0, alpha = 0, n = 0;
            for (var y = (int)MathF.Floor(ly + .001f); y < (int)MathF.Ceiling(hy - .001f); y++)
                for (var x = (int)MathF.Floor(lx + .001f); x < (int)MathF.Ceiling(hx - .001f); x++)
                {
                    if (!all && !Seen(x, y)) continue;
                    var c = Source(x, y); var k = (MathF.Min(x + 1, hx) - MathF.Max(x, lx)) * (MathF.Min(y + 1, hy) - MathF.Max(y, ly));
                    n += k;
                    if (_kind == 2) { var v = Shown(c); sum += new V4(v.X, v.Y, MathF.Sqrt(Sat(1 - v.X * v.X - v.Y * v.Y)), 0) * k; continue; }
                    var w = _blend ? MathF.Max(c.W, 1f / 512) * k : k;
                    sum += c * w; weight += w; alpha += c.W * k;
                }
            if (n == 0) return new V4(-1, 0, 0, 0);
            if (_kind == 2) { var d = V3.Normalize(new V3(sum.X, sum.Y, sum.Z + 1e-5f)); return Stored(new V4(d.X, d.Y, 0, 0)); }
            sum /= weight; sum.W = alpha / n; return sum;
        }

        float Bright(int x, int y, V3 facing) { var a = Judged(Shown(Source(x, y), facing)); return _kind == 2 ? a.X + a.Y : _kind == 3 ? (a.X + a.Y) * .7f : a.X * .299f + a.Y * .587f + a.Z * .114f + a.W * .3f; }
        static readonly (int x, int y)[] Beside = { (2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (-1, 1), (1, -1), (-1, -1) };
        V2 Ground(int x, int y, V3 facing)
        {
            float l = Bright(x, y, facing), lo = l, hi = l;
            foreach (var b in Beside) { var s = Bright(x + b.x, y + b.y, facing); lo = MathF.Min(lo, s); hi = MathF.Max(hi, s); }
            return new V2(l, hi - lo);
        }

        public Func<int, int, V4> Of(int pass)
        {
            switch (pass)
            {
                case 0: return (x, y) => Area(x, y, false);
                case 1: return Fill;
                case 2: Compare(); return Sharpen;
                case 3: return Soften;
                case 4: return Subtract;
                case 5: return Rate;
                case 6: { var packs = I("_Packs"); return (x, y) => { var c = _small[y * _sw + x]; return packs == 2 ? new V4(1, c.Y, 1, c.X) : packs == 1 ? new V4(c.X, c.Y, c.Z, 1) : c; }; }
                case 8: return (x, y) => { float m = 0; for (var b = -1; b <= 1; b++) for (var a = -1; a <= 1; a++) m = MathF.Max(m, _mask[Inside(x + a, y + b, _w, _h)].X); return new V4(m); };
                case 9: return Limits;
                case 10: return (x, y) => { var c = Area(x, y, true); if (_blend && c.W < 2f / 255) { var s = _small[y * _sw + x]; c = new V4(s.X, s.Y, s.Z, c.W); } return c; };
                case 11: return (x, y) => GraphicsCard.Bilinear(_source, _w, _h, Held((x + .5f) * _stx, _tx, _clampU), Held((y + .5f) * _sty, _ty, _clampV));
                case 12: return Edges;
                case 13: return Haze();
                case 14: return (x, y) => { if (!Seen(x, y)) return V4.Zero; var g = Ground(x, y, Face(x / Tile, y / Tile)); return new V4(g.X, g.Y, 0, 0); };
                default: throw new NotSupportedException("pass " + pass);
            }
        }

        V4 Fill(int ax, int ay)
        {
            var c = _small[ay * _sw + ax];
            if (c.X >= 0) return c;
            if (_last) return Area(ax, ay, true);
            V4 sum = V4.Zero; float n = 0;
            for (var y = -1; y <= 1; y++) for (var x = -1; x <= 1; x++) { var q = _small[Inside(ax + x, ay + y, _sw, _sh)]; if (q.X >= 0) { sum += q; n++; } }
            return n > 0 ? sum / n : c;
        }

        /// <summary>For every pixel of the source what is shown there, and how much of it the small image has lost. Sharpen needs each of them about four times.</summary>
        V4[] _now, _lost;
        void Compare()
        {
            _now = new V4[_w * _h]; _lost = new V4[_w * _h];
            Parallel.For(0, _h, y => { for (var x = 0; x < _w; x++) if (Seen(x, y)) _lost[y * _w + x] = Lost(x, y, _now[y * _w + x] = Shown(Source(x, y))); });
        }
        V4 Lost(int x, int y, V4 now) => now - Shown(Enlarged((x + .5f) * _tx, (y + .5f) * _ty));

        V4 Sharpen(int ax, int ay)
        {
            float fx = _w * _stx, fy = _h * _sty, cx = (ax + .5f) * fx, cy = (ay + .5f) * fy; fx = MathF.Max(fx, 1); fy = MathF.Max(fy, 1);
            V4 sum = V4.Zero, lo = new V4(1e9f), hi = new V4(-1e9f), kept = _small[ay * _sw + ax]; float all = 0, seen = 0, alpha = 0;
            for (var y = (int)MathF.Floor(cy - fy + .001f); y < (int)MathF.Ceiling(cy + fy - .001f); y++)
                for (var x = (int)MathF.Floor(cx - fx + .001f); x < (int)MathF.Ceiling(cx + fx - .001f); x++)
                {
                    if (!Seen(x, y)) continue;
                    var w = Sat(1 - MathF.Abs((x + .5f - cx) / fx)) * Sat(1 - MathF.Abs((y + .5f - cy) / fy));
                    if (w <= 0) continue;
                    var inside = (uint)x < (uint)_w && (uint)y < (uint)_h; V4 a = inside ? _now[y * _w + x] : Shown(Source(x, y)), d = inside ? _lost[y * _w + x] : Lost(x, y, a); var k = _blend ? w * MathF.Max(a.W, 1f / 512) : w;
                    sum += d * k; alpha += d.W * w; all += w; seen += k; lo = V4.Min(lo, a); hi = V4.Max(hi, a);
                }
            if (all == 0) return kept;
            var add = sum / seen; add.W = alpha / all;
            var now = V4.Clamp(Shown(kept) + _strength * add, lo, hi);
            if (_kind == 2) { var l = MathF.Sqrt(now.X * now.X + now.Y * now.Y); if (l > 1) { now.X /= l; now.Y /= l; } }
            return Stored(now);
        }

        V4 Soften(int ax, int ay)
        {
            var scale = _m.GetVector("_KeenScale");
            var keen = GraphicsCard.Bilinear(_keen, _kw, _kh, (ax + .5f) * _stx * scale.x, (ay + .5f) * _sty * scale.y, true, true).X;
            float fx = _w * _stx, fy = _h * _sty;
            if (_masked)
                for (var y = (int)MathF.Floor(ay * fy + .001f); y < (int)MathF.Ceiling((ay + 1) * fy - .001f); y++)
                    for (var x = (int)MathF.Floor(ax * fx + .001f); x < (int)MathF.Ceiling((ax + 1) * fx - .001f); x++) if (!Seen(x, y)) keen = 1;
            return Stored(V4.Lerp(Shown(_plain[ay * _sw + ax]), Shown(_small[ay * _sw + ax]), keen));
        }

        V4 Subtract(int px, int py)
        {
            if (!Seen(px, py) || _onlyRed) return V4.Zero;
            var facing = Face(px / Tile, py / Tile);
            V4 Lost(float u, float v, V4 was) { var now = Shown(Enlarged(u, v), facing); if (_cutoff >= 0) now.W = was.W; return Judged(now) - Judged(was); }
            var center = Lost((px + .5f) * _tx, (py + .5f) * _ty, Shown(Source(px, py), facing));
            if (_sw <= _w && _sh <= _h) return center;
            V4 most = center; float top = 0, sum = 0, n = 0;
            for (var y = 0; y < 4; y++)
                for (var x = 0; x < 4; x++)
                {
                    int sx = x < 2 ? -1 : 1, sy = y < 2 ? -1 : 1;
                    if (!Seen(px + sx, py) || !Seen(px, py + sy) || !Seen(px + sx, py + sy)) continue;
                    float u = (px + .5f + (x - 1.5f) / 4) * _tx, v = (py + .5f + (y - 1.5f) / 4) * _ty;
                    var d = Lost(u, v, Shown(Between(u, v), facing)); var a = V4.Abs(d); var s = MathF.Max(MathF.Max(a.X, a.Y), MathF.Max(a.Z, a.W));
                    sum += s * s; n++;
                    if (s > top) { top = s; most = d; }
                }
            return top > 0 ? most * MathF.Sqrt(sum / n) / top : center;
        }

        static float Visible(V4 d) { d = V4.Abs(d); return MathF.Max(MathF.Max(MathF.Max(d.X, d.Y), d.Z), d.W); }
        V4 Rate(int tx, int ty)
        {
            float hides = F("_Hides"), soft = 0, raw = 0, most = 0, side = 0, mean = 0, square = 0, n = 0; var facing = Face(tx, ty);
            V4 D(float x, float y) => GraphicsCard.Bilinear(_difference, _dw, _dh, x * _tx, y * _ty, true, true);
            for (var y = ty * Tile; y < Math.Min(ty * Tile + Tile, _h); y++)
                for (var x = tx * Tile; x < Math.Min(tx * Tile + Tile, _w); x++)
                {
                    if (!Seen(x, y)) continue;
                    float cx = x + .5f, cy = y + .5f, v = Visible((D(cx - .5f, cy - .5f) + D(cx + .5f, cy - .5f) + D(cx - .5f, cy + .5f) + D(cx + .5f, cy + .5f)) * .25f), q = Visible(_difference[y * _dw + x]);
                    soft += v * v; raw += q * q;
                    V2 g; if (_hasGround) { var s = _ground[y * _w + x]; g = new V2(s.X, s.Y); } else g = Ground(x, y, facing);
                    most = MathF.Max(most, v / (1 + g.Y * 10 * hides)); mean += g.X; square += g.X * g.X; n++;
                    if (_stretched && ((x == 0 || x == _w - 1) && _clampU || (y == 0 || y == _h - 1) && _clampV)) side = MathF.Max(side, q * 2);
                }
            return n == 0 ? V4.Zero : new V4(MathF.Sqrt(soft / n), side > 0 ? -MathF.Max(most, side) : most, MathF.Sqrt(MathF.Max(0, square / n - mean * mean / (n * n))), MathF.Sqrt(raw / n)) * 255;
        }

        V4 Limits(int ax, int ay)
        {
            var cell = _m.GetVector("_Cell"); int x0 = (int)MathF.Floor(ax * cell.x), y0 = (int)MathF.Floor(ay * cell.y);
            var r = _most ? V4.Zero : V4.One;
            for (var y = y0; y < Math.Max(y0 + 1, (int)MathF.Ceiling((ay + 1) * cell.y)); y++)
                for (var x = x0; x < Math.Max(x0 + 1, (int)MathF.Ceiling((ax + 1) * cell.x)); x++)
                {
                    if (!Seen(x, y)) continue;
                    var v = Shown(Source(x, y)); if (_kind == 2) v = new V4(v.X * .5f + .5f, v.Y * .5f + .5f, 0, 1);
                    r = _most ? V4.Max(r, v) : V4.Min(r, v);
                }
            return r;
        }

        V4 Edges(int tx, int ty)
        {
            var limit = F("_Limit"); var red = I("_Red") != 0; var spread = _spread[ty * ((_w + Tile - 1) / Tile) + tx]; float most = 0;
            float Over(V4 c) => (red ? c.X : c.W) - limit;
            float Old(int x, int y) => Over(Source(x, y));
            float New(int x, int y) => Over(Enlarged((x + .5f) * _tx, (y + .5f) * _ty));
            float Mix(float a, float b, float t) => a + (b - a) * t;
            for (var y = ty * Tile; y < Math.Min(ty * Tile + Tile, _h); y++)
                for (var x = tx * Tile; x < Math.Min(tx * Tile + Tile, _w); x++)
                {
                    if (!Seen(x, y)) continue;
                    float a = Old(x, y), a2 = New(x, y);
                    for (var k = 0; k < 2; k++)
                    {
                        int nx = x + (k == 0 ? 1 : 0), ny = y + k, sx = k, sy = 1 - k;
                        if (!Seen(nx, ny)) continue;
                        float b = Old(nx, ny), b2 = New(nx, ny);
                        void Way(Func<int, int, float> f, float p, float q, float p2, float q2)
                        {
                            float t = p / (p - q), across = Mix(f(x + sx, y + sy) - f(x - sx, y - sy), f(nx + sx, ny + sy) - f(nx - sx, ny - sy), t) * .5f; var slope = k != 0 ? new V2(across, q - p) : new V2(q - p, across);
                            most = MathF.Max(most, MathF.Abs(Mix(p2, q2, t)) / MathF.Max((slope / new V2(spread.X, spread.Y)).Length(), 1e-5f));
                        }
                        if (a < 0 != b < 0) Way(Old, a, b, a2, b2); else if (a2 < 0 != b2 < 0) Way(New, a2, b2, a, b);
                    }
                }
            return new V4(MathF.Min(most, 1000));
        }

        Func<int, int, V4> Haze()
        {
            var t = (Texture2D)_m.GetTexture("_Source"); var blur = F("_Blur"); bool wide = I("_Wide") != 0, own = I("_Own") != 0;
            // the same width in both directions. Graphics cards add them up instead of taking the diagonal
            var level = wide ? MathF.Log2(MathF.Max(1, blur * 2 * Math.Max(t.width, t.height))) : blur;
            if (own && !wide) return (x, y) => GraphicsCard.Sample(t, (x + .5f) * _stx, (y + .5f) * _sty, level);
            level = Math.Clamp(level, 0, t.mipmapCount - 1); var low = (int)level; var (p, w, h) = GraphicsCard.Level(t, low); var (q, w2, h2) = GraphicsCard.Level(t, low + 1);
            return (x, y) => { float u = (x + .5f) * _stx, v = (y + .5f) * _sty; return V4.Lerp(GraphicsCard.Bilinear(p, w, h, u, v), GraphicsCard.Bilinear(q, w2, h2, u, v), level - low); };
        }
    }
}

namespace UnityEngine.Rendering
{
    public sealed class CommandBuffer : IDisposable
    {
        public string name { get; set; }
        public void Clear() { }
        public void BeginSample(UnityEngine.Profiling.CustomSampler sampler) { }
        public void EndSample(UnityEngine.Profiling.CustomSampler sampler) { }
        public void Dispose() { }
    }
}

namespace UnityEngine.Profiling
{
    public sealed class CustomSampler { readonly Recorder _r = new Recorder(); public static CustomSampler Create(string name, bool collectGpuData = false) { var s = new CustomSampler(); s._r.Empty = name.Contains("Empty"); return s; } public void Begin() { } public void End() { } public Recorder GetRecorder() => _r; }
    /// <summary>An empty picture takes one millisecond, and one with an avatar two.</summary>
    public sealed class Recorder { public static Recorder Get(string samplerName) => new Recorder(); internal bool Empty; public bool enabled { get; set; } public long elapsedNanoseconds => 1000000; public long gpuElapsedNanoseconds => Empty ? 3000000 : 6000000; public bool isValid => true; public int sampleBlockCount => 1; }
}
