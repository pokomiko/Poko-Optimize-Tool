using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>What the shaders take from a texture.</summary>
    internal sealed class PokoReading
    {
        public bool Normal;
        /// <summary>Alpha makes the surface see-through, so the color of invisible pixels does not matter.</summary>
        public bool Blend;
        /// <summary>One for every channel that has an effect.</summary>
        public Vector4 Channels = Vector4.one;
        /// <summary>Limits for the alpha, or for red in a mask: what lies below them is not drawn.</summary>
        public (float at, bool red)[] Limits = new (float, bool)[0];
        /// <summary>Alpha or red is only compared with such a limit. Then nothing counts but where the edge is.</summary>
        public bool OnlyAlpha, OnlyRed;
        /// <summary>The pixels at the border cover everything beside the texture, so they have to be exact.</summary>
        public bool Stretched;
        /// <summary>
        /// The texture ends at its border: it does not repeat, or no surface goes on behind it. A texture that repeats always shows a little of its
        /// other side there, and the larger its pixels are the wider that line is. Null: as the texture is set.
        /// </summary>
        public bool? EndsU, EndsV;

        /// <summary>The same with other borders.</summary>
        public PokoReading With(bool endsU, bool endsV)
        {
            var r = (PokoReading)MemberwiseClone();
            r.EndsU = endsU; r.EndsV = endsV;
            return r;
        }
    }

    /// <summary>
    /// Makes smaller versions of textures on the graphics card and measures what is lost. Nothing is written to the originals.
    /// With a mask only the pixels count that a surface shows. The background of a texture is not mixed into the borders then,
    /// which is where a plain reduction loses the most.
    /// </summary>
    internal sealed class PokoGraphics : IDisposable
    {
        /// <summary>Losses are measured for squares of this many pixels.</summary>
        public const int Tile = 16;
        const int Average = 0, Fill = 1, Sharpen = 2, Soften = 3, Subtract = 4, Rate = 5, Write = 6, Draw = 7, Grow = 8, Limits = 9, Fit = 10, Stretch = 11, Edges = 12, Haze = 13, Ground = 14;
        const int Rounds = 3, Rings = 6;
        readonly Material _work;

        /// <summary>Throws an exception when this graphics card can not do the work.</summary>
        public PokoGraphics()
        {
            var shader = Shader.Find("Hidden/PokoOptimizedTool/Texture");
            if (!shader || !shader.isSupported) throw new NotSupportedException("The texture shader of the tool is missing or does not work on this graphics card.");
            _work = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        public void Dispose()
        {
            foreach (var g in _grounds) PokoPixels.Drop(g.made);
            _grounds.Clear();
            Trim();
            Object.DestroyImmediate(_work);
        }

        const int Spares = 8;
        const long SpareBytes = 256L << 20;
        /// <summary>
        /// Images that are not needed at the moment. The pool of Unity keeps every size until the editor draws again,
        /// which would fill the memory of the graphics card while hundreds of textures are measured.
        /// </summary>
        readonly List<RenderTexture> _spare = new List<RenderTexture>();

        RenderTexture Target(int w, int h, RenderTextureFormat format = RenderTextureFormat.ARGBHalf, bool srgb = false)
        {
            var i = _spare.FindLastIndex(t => t.width == w && t.height == h && t.format == format && t.sRGB == srgb);
            if (i >= 0) { var t = _spare[i]; _spare.RemoveAt(i); return t; }
            var made = new RenderTexture(w, h, 0, format, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear) { hideFlags = HideFlags.HideAndDontSave, useMipMap = false, wrapMode = TextureWrapMode.Clamp };
            if (!made.Create()) { Object.DestroyImmediate(made); throw new InvalidOperationException("The graphics card has no memory left."); }
            return made;
        }

        /// <summary>Gives back an image that came from here.</summary>
        public void Free(RenderTexture t)
        {
            if (!t) return;
            if (RenderTexture.active == t) RenderTexture.active = null;
            _spare.Add(t);
            while (_spare.Count > Spares || _spare.Count > 1 && _spare.Sum(BytesOf) > SpareBytes)
            {
                PokoPixels.Drop(_spare[0]);
                _spare.RemoveAt(0);
            }
        }

        /// <summary>Gives the memory of all images back that nobody uses at the moment.</summary>
        public void Trim()
        {
            foreach (var t in _spare) PokoPixels.Drop(t);
            _spare.Clear();
        }

        static long BytesOf(RenderTexture t) => (long)t.width * t.height * (t.format == RenderTextureFormat.ARGBFloat ? 16 : t.format == RenderTextureFormat.ARGBHalf || t.format == RenderTextureFormat.RGFloat ? 8 : t.format == RenderTextureFormat.R8 ? 1 : 4);

        void Use(Texture t, PokoReading reading, Texture mask, bool srgb)
        {
            _work.SetTexture("_Source", t);
            _work.SetTexture("_Mask", mask);
            _work.SetInteger("_Masked", mask ? 1 : 0);
            _work.SetVector("_Size", new Vector4(t.width, t.height, 1f / t.width, 1f / t.height));
            _work.SetInteger("_Kind", reading.Normal ? 2 : srgb ? 1 : 0);
            _work.SetInteger("_Blend", reading.Blend ? 1 : 0);
            _work.SetInteger("_Opaque", 0);
            _work.SetVector("_Channels", reading.Channels);
            _work.SetFloat("_Cutoff", reading.OnlyAlpha ? reading.Limits.First(x => !x.red).at : -1);
            _work.SetInteger("_OnlyRed", reading.OnlyRed ? 1 : 0);
            _work.SetInteger("_Stretched", reading.Stretched ? 1 : 0);
            SetClamp(reading.EndsU ?? t.wrapModeU != TextureWrapMode.Repeat, reading.EndsV ?? t.wrapModeV != TextureWrapMode.Repeat);
        }

        void SetClamp(bool u, bool v) => _work.SetVector("_Clamp", new Vector4(u ? 1 : 0, v ? 1 : 0));

        void SetSmall(Texture small, int level, int w, int h)
        {
            _work.SetTexture("_Small", small);
            _work.SetInteger("_SmallLevel", level);
            _work.SetVector("_SmallSize", new Vector4(w, h, 1f / w, 1f / h));
        }

        /// <summary>
        /// A smaller version, corrected until it looks as close as possible to the original when the graphics card enlarges it.
        /// That keeps lines sharper than a plain average. Any size up to that of the texture is possible. The caller releases the result.
        /// </summary>
        /// <param name="keen">How much of that correction every tile gets, from 0 to 1. Too much of it makes lines bolder than they were when they are seen from further away.</param>
        public RenderTexture Small(Texture2D t, int w, int h, PokoReading reading, Texture mask, float[] keen) => PokoPixels.Loaded(t, () =>
        {
            Use(t, reading, mask, PokoPixels.IsSrgb(t));
            SetSmall(null, 0, w, h);
            var small = Target(w, h);
            Graphics.Blit(null, small, _work, Average);
            if (mask)
                for (var i = 0; i <= Rings; i++)
                {
                    _work.SetInteger("_Last", i == Rings ? 1 : 0);
                    var last = small;
                    small = Next(last, Fill);
                    Free(last);
                }
            if (keen.All(k => k <= 0)) return small;
            int columns = (t.width + Tile - 1) / Tile, rows = (t.height + Tile - 1) / Tile;
            return Correct(small, keen, columns, rows, new Vector4((float)t.width / (columns * Tile), (float)t.height / (rows * Tile)));
        });

        /// <summary>
        /// A larger version. The graphics card draws straight lines between the pixels, and pixels in other places cut off the top of every fine line.
        /// Half of that is given back, so the line and the space beside it are equally close to the original. The caller releases the result.
        /// </summary>
        public RenderTexture Large(RenderTexture t, int w, int h, PokoReading reading, bool srgb)
        {
            Use(t, reading, null, srgb);
            SetSmall(null, 0, w, h);
            var large = Target(w, h);
            Graphics.Blit(null, large, _work, Stretch);
            return Correct(large, new[] { .5f }, 1, 1, Vector4.one);
        }

        RenderTexture Next(RenderTexture from, int pass)
        {
            var next = Target(from.width, from.height);
            _work.SetTexture("_Small", from);
            Graphics.Blit(null, next, _work, pass);
            return next;
        }

        /// <summary>Brings a version closer to its source, by the given share for every square of the source. Releases the version it gets.</summary>
        RenderTexture Correct(RenderTexture plain, float[] keen, int columns, int rows, Vector4 scale)
        {
            _work.SetFloat("_Strength", 1.5f);
            var made = plain;
            void Go(int pass)
            {
                var last = made;
                made = Next(last, pass);
                if (last != plain) Free(last);
            }
            for (var i = 0; i < Rounds; i++) Go(Sharpen);
            var share = new Texture2D(columns, rows, TextureFormat.RFloat, false, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            try
            {
                share.SetPixelData(keen, 0);
                share.Apply(false);
                _work.SetTexture("_Keen", share);
                _work.SetTexture("_Plain", plain);
                _work.SetVector("_KeenScale", scale);
                Go(Soften);
            }
            finally
            {
                _work.SetTexture("_Keen", null);
                _work.SetTexture("_Plain", null);
                PokoPixels.Drop(share);
                Free(plain);
            }
            return made;
        }

        /// <summary>The picture of an image file in the size and with the settings of the texture that was imported from it. The caller destroys the result.</summary>
        /// <param name="opaque">The alpha of the file is not used.</param>
        /// <param name="fills">Unity gave the invisible pixels another color when it imported the file.</param>
        public Texture2D Fitted(Texture2D file, Texture2D t, bool normal, bool opaque, bool fills) => PokoPixels.Loaded(t, () =>
        {
            var srgb = PokoPixels.IsSrgb(t);
            var target = Target(t.width, t.height, RenderTextureFormat.ARGB32, srgb);
            try
            {
                Use(file, new PokoReading { Normal = normal, Blend = fills && !normal }, null, PokoPixels.IsSrgb(file));
                _work.SetInteger("_Opaque", opaque ? 1 : 0);
                SetSmall(t, 0, t.width, t.height);
                Graphics.Blit(null, target, _work, Fit);
                var image = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false, !srgb) { name = t.name, hideFlags = HideFlags.HideAndDontSave, wrapModeU = t.wrapModeU, wrapModeV = t.wrapModeV, filterMode = t.filterMode };
                // the picture is only used on the graphics card, so it needs no second copy in the memory of the computer
                image.Apply(false, true);
                Graphics.CopyTexture(target, 0, 0, image, 0, 0);
                return image;
            }
            finally { Free(target); }
        });

        /// <summary>
        /// How bright a texture is and how much that changes around every pixel. A texture gets compared with many smaller versions of itself,
        /// and this was the largest part of the work each time although it always stays the same.
        /// </summary>
        readonly List<(Texture2D of, PokoReading reading, PokoRelief light, RenderTexture made)> _grounds = new List<(Texture2D, PokoReading, PokoRelief, RenderTexture)>();
        static long GroundBytes => Math.Max(64L << 20, Math.Min(512L << 20, ((long)SystemInfo.graphicsMemorySize << 20) / 16));

        /// <summary>For the source and the light that are set at the moment. When there is no room for it the shader does that work for every comparison.</summary>
        void SetGround(Texture2D t, PokoReading reading, PokoRelief light)
        {
            var made = GroundOf(t, reading, light);
            _work.SetTexture("_Ground", made);
            _work.SetInteger("_Grounded", made ? 1 : 0);
        }

        RenderTexture GroundOf(Texture2D t, PokoReading reading, PokoRelief light)
        {
            var at = _grounds.FindIndex(g => g.of == t && g.reading == reading && g.light == light);
            if (at >= 0) { var known = _grounds[at]; _grounds.RemoveAt(at); _grounds.Add(known); return known.made; }
            if (!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGFloat)) return null;
            long bytes = (long)t.width * t.height * 8, most = GroundBytes;
            // the other lights of this texture are needed again right after this one
            if (_grounds.Where(g => g.of == t).Sum(g => BytesOf(g.made)) + bytes > most) return null;
            while (_grounds.Sum(g => BytesOf(g.made)) + bytes > most) { var old = _grounds.FindIndex(g => g.of != t); Free(_grounds[old].made); _grounds.RemoveAt(old); }
            RenderTexture made;
            try { made = Target(t.width, t.height, RenderTextureFormat.RGFloat); }
            catch (InvalidOperationException) { return null; }
            Graphics.Blit(null, made, _work, Ground);
            _grounds.Add((t, reading, light, made));
            return made;
        }

        /// <summary>What another version of a texture loses in one square, all of 255.</summary>
        public struct Difference
        {
            /// <summary>Strength as seen up close, and that of single pixels.</summary>
            public float Soft, Raw;
            /// <summary>The strongest difference that is not hidden by what lies beside it, and that of a pixel at the border that is drawn out to a stripe.</summary>
            public float Spot, Line;
            /// <summary>Contrast of the original.</summary>
            public float Contrast;
        }

        /// <summary>Compares another version with the original, square by square.</summary>
        /// <param name="hides">How well the contrast around a pixel hides a wrong color: one for a fine texture, less when its pixels are large on the screen.</param>
        public Difference[] Compare(Texture2D t, Texture small, int smallLevel, PokoReading reading, Texture mask, float hides) => PokoPixels.Loaded(t, () =>
        {
            Use(t, reading, mask, PokoPixels.IsSrgb(t));
            _work.SetFloat("_Hides", hides);
            SetSmall(small, smallLevel, Math.Max(1, small.width >> smallLevel), Math.Max(1, small.height >> smallLevel));
            RenderTexture difference = null, tiles = null;
            try
            {
                difference = Target(t.width, t.height);
                Graphics.Blit(null, difference, _work, Subtract);
                tiles = Target((t.width + Tile - 1) / Tile, (t.height + Tile - 1) / Tile, RenderTextureFormat.ARGBFloat);
                SetGround(t, reading, null);
                _work.SetTexture("_Difference", difference);
                Graphics.Blit(null, tiles, _work, Rate);
                var read = PokoPixels.Read<Vector4>(tiles);
                var found = new Difference[read.Length];
                for (var i = 0; i < found.Length; i++) found[i] = Of(read[i]);
                return found;
            }
            finally
            {
                foreach (var n in new[] { "_Difference", "_Ground" }) _work.SetTexture(n, null);
                if (difference) Free(difference);
                if (tiles) Free(tiles);
            }
        });

        /// <summary>Compares two versions of a normal map by what light makes of them, square by square and one result for every kind of light.</summary>
        /// <param name="mean">The same normal map with one pixel for every square.</param>
        public Difference[][] Compare(Texture2D t, Texture small, PokoReading reading, Texture mask, float hides, Texture mean, IReadOnlyList<PokoRelief> reliefs) => PokoPixels.Loaded(t, () =>
        {
            int columns = (t.width + Tile - 1) / Tile, rows = (t.height + Tile - 1) / Tile;
            Use(t, reading, mask, false);
            _work.SetInteger("_Kind", 3);
            _work.SetTexture("_Mean", mean);
            _work.SetVector("_Channels", Vector4.one);
            _work.SetFloat("_Hides", hides);
            SetSmall(small, 0, small.width, small.height);
            RenderTexture difference = null, tiles = null, all = null;
            try
            {
                difference = Target(t.width, t.height);
                tiles = Target(columns, rows, RenderTextureFormat.ARGBFloat);
                // read back all at once, waiting for the graphics card takes longer than its work
                all = Target(columns, rows * reliefs.Count, RenderTextureFormat.ARGBFloat);
                for (var i = 0; i < reliefs.Count; i++)
                {
                    var r = reliefs[i];
                    _work.SetInteger("_Effect", (int)r.Kind);
                    _work.SetVectorArray("_Looks", r.Looks);
                    _work.SetVector("_Step", new Vector4(r.Low, r.High, r.Power, r.Scale));
                    _work.SetVector("_Tone", new Vector4(r.Dark, r.Amount, r.Level, 0));
                    _work.SetVector("_Place", r.Place);
                    _work.SetTexture("_Picture", r.Picture);
                    _work.SetTexture("_Difference", null);
                    Graphics.Blit(null, difference, _work, Subtract);
                    SetGround(t, reading, r);
                    _work.SetTexture("_Difference", difference);
                    Graphics.Blit(null, tiles, _work, Rate);
                    Graphics.CopyTexture(tiles, 0, 0, 0, 0, columns, rows, all, 0, 0, 0, rows * i);
                }
                var read = PokoPixels.Read<Vector4>(all);
                return Enumerable.Range(0, reliefs.Count).Select(i => Enumerable.Range(i * columns * rows, columns * rows).Select(k => Of(read[k])).ToArray()).ToArray();
            }
            finally
            {
                foreach (var n in new[] { "_Difference", "_Picture", "_Mean", "_Ground" }) _work.SetTexture(n, null);
                if (difference) Free(difference);
                if (tiles) Free(tiles);
                if (all) Free(all);
            }
        });

        static Difference Of(Vector4 v) => new Difference { Soft = v.x, Spot = Math.Max(0, v.y), Line = Math.Max(0, -v.y), Contrast = v.z, Raw = v.w };

        /// <summary>How far the edges move that come from the limits for the alpha: for every square the longest way, in pixels on the screen.</summary>
        /// <param name="spread">Pixels on the screen for one pixel of the texture in every square, across and up.</param>
        public float[] Moved(Texture2D t, Texture small, PokoReading reading, Texture mask, Texture spread) => PokoPixels.Loaded(t, () =>
        {
            Use(t, reading, mask, PokoPixels.IsSrgb(t));
            SetSmall(small, 0, small.width, small.height);
            _work.SetTexture("_Spread", spread);
            var tiles = Target((t.width + Tile - 1) / Tile, (t.height + Tile - 1) / Tile, RenderTextureFormat.RFloat);
            try
            {
                float[] most = null;
                foreach (var (at, red) in reading.Limits)
                {
                    _work.SetFloat("_Limit", at);
                    _work.SetInteger("_Red", red ? 1 : 0);
                    Graphics.Blit(null, tiles, _work, Edges);
                    var one = PokoPixels.Read<float>(tiles);
                    if (most == null) { most = one; continue; }
                    for (var i = 0; i < one.Length; i++) most[i] = Math.Max(most[i], one[i]);
                }
                return most;
            }
            finally { Free(tiles); }
        });

        /// <summary>The smallest and the largest value in every cell, as they are stored in an 8 bit texture (X and Y of a normal map in red and green).</summary>
        public (Color32[] least, Color32[] most) Range(Texture2D t, int columns, int rows, Vector2 cell, PokoReading reading, Texture mask) => PokoPixels.Loaded(t, () =>
        {
            Use(t, reading, mask, PokoPixels.IsSrgb(t));
            _work.SetVector("_Cell", cell);
            var target = Target(columns, rows, RenderTextureFormat.ARGB32);
            try
            {
                _work.SetInteger("_Most", 0);
                Graphics.Blit(null, target, _work, Limits);
                var least = PokoPixels.Read<Color32>(target);
                _work.SetInteger("_Most", 1);
                Graphics.Blit(null, target, _work, Limits);
                return (least, PokoPixels.Read<Color32>(target));
            }
            finally { Free(target); }
        });

        /// <summary>The pixels of a small version with 8 bits per channel.</summary>
        public Color32[] Pixels(RenderTexture small, bool srgb)
        {
            var target = Target(small.width, small.height, RenderTextureFormat.ARGB32, srgb);
            try
            {
                SetSmall(small, 0, small.width, small.height);
                Graphics.Blit(null, target, _work, Write);
                return PokoPixels.Read<Color32>(target);
            }
            finally { Free(target); }
        }

        /// <summary>How the values of a small version are put into a compressed format: as they are, without alpha, or as a normal map in DXT5.</summary>
        public enum Packing { Plain, Opaque, Turned }

        /// <summary>A small version as it is stored in a compressed format. The caller destroys the result.</summary>
        public Texture2D Stored(RenderTexture small, TextureFormat format, bool srgb, Action<NativeArray<Color32>> change, Packing packing = Packing.Plain)
        {
            var target = Target(small.width, small.height, RenderTextureFormat.ARGB32, srgb);
            try
            {
                SetSmall(small, 0, small.width, small.height);
                _work.SetInteger("_Packs", (int)packing);
                Graphics.Blit(null, target, _work, Write);
                _work.SetInteger("_Packs", 0);
                return PokoPixels.Compress(target, format, !srgb, change);
            }
            finally { Free(target); }
        }

        /// <summary>True when a surface goes on beside a texture that does not repeat. It shows the pixels at the border there.</summary>
        public static bool Leaves(PokoSurface.Slot slot, Vector4 st, int w, int h, bool clampU, bool clampV)
        {
            if (!slot.Shape || !clampU && !clampV) return false;
            var box = slot.Shape.bounds;
            float ua = box.min.x * st.x + st.z, ub = box.max.x * st.x + st.z, va = box.min.y * st.y + st.w, vb = box.max.y * st.y + st.w;
            return clampU && (Mathf.Min(ua, ub) < -1f / w || Mathf.Max(ua, ub) > 1 + 1f / w) || clampV && (Mathf.Min(va, vb) < -1f / h || Mathf.Max(va, vb) > 1 + 1f / h);
        }

        /// <summary>
        /// Marks every pixel that the given places show, with one pixel more around them, also of triangles that are too thin to be drawn. Null when a place shows the texture so often that everything counts.
        /// The caller releases the result.
        /// </summary>
        public RenderTexture Mask(int w, int h, bool clampU, bool clampV, IEnumerable<(PokoSurface.Slot slot, Vector4 st)> uses)
        {
            var draws = new List<(Mesh shape, Vector4 move)>();
            var placed = new List<(PokoSurface.Slot slot, Vector4 st)>();
            foreach (var (slot, st) in uses)
            {
                if (!slot.Shape) continue;
                placed.Add((slot, st));
                var box = slot.Shape.bounds;
                float ua = box.min.x * st.x + st.z, ub = box.max.x * st.x + st.z, va = box.min.y * st.y + st.w, vb = box.max.y * st.y + st.w;
                float u0 = Mathf.Min(ua, ub), u1 = Mathf.Max(ua, ub), v0 = Mathf.Min(va, vb), v1 = Mathf.Max(va, vb);
                if (Leaves(slot, st, w, h, clampU, clampV)) return null;
                int x0 = Mathf.FloorToInt(u0 + 1e-4f), x1 = Mathf.Max(x0, Mathf.FloorToInt(u1 - 1e-4f)), y0 = Mathf.FloorToInt(v0 + 1e-4f), y1 = Mathf.Max(y0, Mathf.FloorToInt(v1 - 1e-4f));
                if ((x1 - x0 + 1L) * (y1 - y0 + 1L) > 36) return null;
                for (var y = y0; y <= y1; y++) for (var x = x0; x <= x1; x++) draws.Add((slot.Shape, new Vector4(st.x, st.y, st.z - x, st.w - y)));
            }
            var active = RenderTexture.active;
            RenderTexture first = Target(w, h, RenderTextureFormat.R8), grown = Target(w, h, RenderTextureFormat.R8);
            try
            {
                Graphics.SetRenderTarget(first);
                GL.Clear(false, true, Color.clear);
                foreach (var (shape, move) in draws)
                {
                    _work.SetVector("_Move", move);
                    _work.SetPass(Draw);
                    Graphics.DrawMeshNow(shape, Matrix4x4.identity);
                }
                _work.SetTexture("_Mask", first);
                _work.SetVector("_Size", new Vector4(w, h, 1f / w, 1f / h));
                SetClamp(clampU, clampV);
                Graphics.Blit(null, grown, _work, Grow);
                // these already have the pixel around them
                Graphics.SetRenderTarget(grown);
                foreach (var (slot, st) in placed)
                {
                    var thin = slot.Thin(st, w, h, clampU, clampV);
                    if (!thin) continue;
                    _work.SetVector("_Move", new Vector4(1, 1, 0, 0));
                    _work.SetPass(Draw);
                    Graphics.DrawMeshNow(thin, Matrix4x4.identity);
                    Object.DestroyImmediate(thin);
                }
                return grown;
            }
            finally
            {
                _work.SetTexture("_Mask", null);
                RenderTexture.active = active;
                Free(first);
            }
        }

        /// <summary>The pixels of a texture the way it looks with the blur that is set in a material, in any size.</summary>
        /// <param name="wide">The blur is a width in units of the UV, otherwise it is the number of the mip level.</param>
        /// <param name="own">The shader uses the filter of the texture. Otherwise it always mixes two levels and repeats.</param>
        public Color32[] Blurred(Texture2D t, int w, int h, float blur, bool wide, bool own) => PokoPixels.Loaded(t, () =>
        {
            var target = Target(w, h, RenderTextureFormat.ARGB32, PokoPixels.IsSrgb(t));
            try
            {
                _work.SetTexture("_Source", t);
                SetSmall(null, 0, w, h);
                _work.SetFloat("_Blur", blur);
                _work.SetInteger("_Wide", wide ? 1 : 0);
                _work.SetInteger("_Own", own ? 1 : 0);
                Graphics.Blit(null, target, _work, Haze);
                return PokoPixels.Read<Color32>(target);
            }
            finally { Free(target); }
        });

    }
}
