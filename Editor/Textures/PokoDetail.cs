using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Decides how small a texture, or one part of it, can become. A smaller version is really made and compared with the original:
    /// only where a surface shows the texture, and with the size it has on the avatar. It is only used when the difference can not be seen.
    /// </summary>
    internal sealed class PokoDetail : IDisposable
    {
        /// <summary>Everything that is known about one texture of the avatar.</summary>
        sealed class Entry
        {
            public Texture2D Tex;
            public readonly List<(PokoShader.Sheet sheet, bool alpha, bool blend)> Reads = new List<(PokoShader.Sheet, bool, bool)>();
            public readonly List<(PokoSurface.Slot slot, Vector4 st)> Uses = new List<(PokoSurface.Slot, Vector4)>();
            /// <summary>Used by a setting or a shader this tool does not know well enough to choose another format.</summary>
            public bool Unsure;
            /// <summary>Where it lies on the surface is not known, so every pixel counts.</summary>
            public bool Unplaced;
            /// <summary>Has to stay as it is: used by a material that can not be changed, or in a way that is not understood.</summary>
            public bool Locked;
            /// <summary>In another size it would look different.</summary>
            public bool Sized;
            /// <summary>The user wants to keep it.</summary>
            public bool Kept;
            /// <summary>Only used as a picture of the surroundings (matcap).</summary>
            public bool Matcap;
            /// <summary>How strongly a difference in the texture shows on the surface.</summary>
            public float Weight;
            /// <summary>How much larger than on the mesh it is seen somewhere.</summary>
            public float Stretch = 1;
            /// <summary>For a normal map: how much the color of a matcap changes when the direction is a little wrong, and where that matcap shows.</summary>
            public readonly List<(float strength, Texture2D mask)> Mirrors = new List<(float, Texture2D)>();
            /// <summary><see cref="Weight"/> of every tile, or null when it is the same everywhere.</summary>
            public float[] Weights;
            /// <summary>For a normal map: every light that shows it. <see cref="Weight"/> only stands for the rest then.</summary>
            public readonly List<PokoRelief> Reliefs = new List<PokoRelief>();
            /// <summary>How well every tile of a mask lets its light through.</summary>
            public readonly Dictionary<Texture2D, float[]> Open = new Dictionary<Texture2D, float[]>();
            /// <summary>On a shared sheet every part gets padding, so there it ends at its border when no surface goes on behind it.</summary>
            public PokoReading Reading;
            /// <summary>For a texture that stays on its own. Whether it ends at its border depends on the texture that lends it its sampler then.</summary>
            public PokoReading Alone;
            /// <summary>The textures whose settings say whether this one repeats, and whether it repeats somewhere whatever they say.</summary>
            public readonly HashSet<Texture2D> Samplers = new HashSet<Texture2D>(); public bool Repeats;
            /// <summary>Every surface with a texture that repeats by the settings of this one, and whether there are others at an unknown place.</summary>
            public readonly List<(PokoSurface.Slot slot, Vector4 st, int w, int h)> Lent = new List<(PokoSurface.Slot, Vector4, int, int)>(); public bool LentElsewhere;
            /// <summary>It can stop at its border instead of repeating, because nothing that is read with its settings goes on behind it.</summary>
            public bool StopsU, StopsV;
            /// <summary>The alpha limits of the materials, and whether alpha or red also has another meaning somewhere.</summary>
            public readonly HashSet<(float at, bool red)> Limits = new HashSet<(float, bool)>();
            public bool SoftAlpha, SoftRed;
            public Texture2D Spread;
            /// <summary>A normal map with one pixel for every tile.</summary>
            public RenderTexture Mean;
            public PokoSurface Surface;
            public RenderTexture Mask; public bool Everywhere;
            /// <summary>What is lost in every size, on its own and together with what gets lost when that size is stored in a format.</summary>
            public readonly Dictionary<(int, int, TextureFormat?, bool), Tile[]> Loss = new Dictionary<(int, int, TextureFormat?, bool), Tile[]>();
            public Vector2Int? Whole; public bool? Opaque;
            /// <summary>Stands for everything that has an influence on how this texture is judged.</summary>
            public Hash128? Id;
            /// <summary>The format for the size of <see cref="Whole"/>.</summary>
            public TextureFormat Format;
            /// <summary>What <see cref="Compact"/> found.</summary>
            public TextureFormat? Compact; public bool Judged;
        }

        /// <summary>Loss of one tile, in 1/1024 of what can just be seen. <see cref="Eye"/> allows more where the texture is busy, <see cref="Plain"/> does not.</summary>
        struct Tile { public ushort Eye, Plain; public const ushort Unused = ushort.MaxValue; }

        /// <summary>Share of the correction for smaller versions. All of it is closest to the original when enlarged, none of it when seen from further away.</summary>
        const float Sharp = .75f;
        const int MaxMasks = 8;
        /// <summary>Textures below this size in bytes are not worth the work, and no smaller version is tried for less than this.</summary>
        const long Smallest = 1 << 14, Worth = 1 << 12;
        /// <summary>A texture that stays on its own is only replaced when that saves at least this much.</summary>
        const long WorthWhole = 1 << 15;
        readonly PokoOptimizer _o;
        readonly PokoGraphics _graphics = new PokoGraphics();
        readonly PokoImages _images;
        readonly PokoMemory _memory = new PokoMemory();
        /// <summary>Textures that were finished before.</summary>
        public readonly PokoVault Vault = new PokoVault();
        readonly Dictionary<Texture2D, Entry> _entries = new Dictionary<Texture2D, Entry>();
        readonly List<PokoSurface.Slot> _slots = new List<PokoSurface.Slot>();
        readonly List<Entry> _masks = new List<Entry>();
        int _measured;
        /// <summary>Strength of a difference (of 255) that can just be seen up close.</summary>
        readonly float _visible;
        /// <summary>Pixels per metre from which on a finer texture can not be told apart any more.</summary>
        readonly float _finest;
        /// <summary>The same two values for eyes that look for the difference: 4300 pixels per metre are one pixel of a good headset at 30 cm.</summary>
        internal static float Seen = 4, Finest = 4300;

        bool Shrinks => _o.Options.FitTextures || _o.Options.ShrinkTextures;

        /// <summary>When given, only the textures of these materials matter.</summary>
        readonly PokoSwaps _swaps;

        public PokoDetail(PokoOptimizer o, PokoSwaps swaps = null)
        {
            _o = o; _swaps = swaps;
            _images = new PokoImages(_graphics, o.Report);
            // 3000 pixels per metre are one pixel at 45 cm
            _visible = o.Options.ShrinkTextures ? 6.5f : o.Options.FitTextures ? Seen : .8f;
            _finest = o.Options.ShrinkTextures ? 3000 : o.Options.FitTextures ? Finest : 1e9f;
            try { Scan(); }
            catch { Dispose(); throw; }
        }

        public void Dispose()
        {
            if (_measured + _memory.Used > 0) _o.Report.Debug($"[measure] {_measured} sizes of {_entries.Values.Count(e => e.Loss.Count > 0 || e.Whole.HasValue)} textures compared, {_memory.Used} answers known from before");
            if (Vault.Used > 0) _o.Report.Debug($"[measure] {Vault.Used} textures were finished before");
            _memory.Save();
            Vault.Tidy();
            Release();
            foreach (var e in _masks) if (e.Mask) _graphics.Free(e.Mask);
            foreach (var e in _entries.Values) { PokoPixels.Drop(e.Spread); if (e.Mean) _graphics.Free(e.Mean); }
            foreach (var s in _slots) s.Dispose();
            _masks.Clear(); _slots.Clear();
            _images.Dispose();
            _graphics.Dispose();
        }

        // ---------------------------------------------------------------- where every texture is used

        static Vector4 St(Material m, string n) => PokoShader.St(m, n);

        void Scan()
        {
            var kept = new HashSet<Texture>(_o.Settings.KeptTextures.Where(t => t));
            var places = new PokoSurface.Places(_o.Root.transform, _o.Usage.LargestScale);
            var locked = new HashSet<Material>(_o.Usage.LockedMaterials);
            _swaps?.Lock(locked);
            bool Matters(Material m) => m && (_swaps == null || _swaps.IsNear(m));
            foreach (var r in _o.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (PokoStats.EditorOnly(r.transform, _o.Root.transform)) continue;
                var swapped = _swaps?.On(r).Where(p => Matters(p.m)).ToArray() ?? new (Material m, int slot)[0];
                if (_swaps != null && swapped.Length == 0 && !r.sharedMaterials.Any(Matters)) continue;
                var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                var slots = mesh ? PokoSurface.SlotsOf(r, places) : null;
                if (slots != null) _slots.AddRange(slots.Where(x => x != null));
                var animated = PokoMeshes.AnimatedSettings(_o, r);
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                    if (Matters(mats[i])) Read(mats[i], animated, At(i), _o.IsExcluded(r.transform) || locked.Contains(mats[i]));
                foreach (var (m, slot) in swapped) Read(m, animated, slot < mats.Length ? At(slot) : null, locked.Contains(m));
                PokoSurface.Slot At(int i) => slots == null || slots.Length == 0 ? null : slots[Math.Min(i, slots.Length - 1)];
            }
            // an animation can put these on any object
            foreach (var m in locked) if (Matters(m)) Read(m, new HashSet<string>(), null, true);
            foreach (var e in _entries.Values)
            {
                // only seen through its settings
                if (e.Reads.Count == 0) e.Locked = e.Unplaced = true;
                bool Behind(bool inU, bool inV) => e.LentElsewhere || e.Lent.Count == 0 || e.Lent.Any(x => PokoGraphics.Leaves(x.slot, x.st, x.w, x.h, inU, inV));
                e.StopsU = e.Tex.wrapModeU != TextureWrapMode.Repeat || !e.Locked && !Behind(true, false);
                e.StopsV = e.Tex.wrapModeV != TextureWrapMode.Repeat || !e.Locked && !Behind(false, true);
            }
            foreach (var e in _entries.Values)
            {
                e.Kept = kept.Contains(e.Tex);
                var normal = e.Reads.Count > 0 ? e.Reads.All(x => x.sheet.Normal) : PokoPixels.IsNormalMap(e.Tex);
                var channels = Vector4.zero;
                foreach (var (sheet, alpha, _) in e.Reads)
                {
                    if (sheet.Read.IndexOf('r') >= 0) channels.x = 1;
                    if (sheet.Read.IndexOf('g') >= 0) channels.y = 1;
                    if (sheet.Read.IndexOf('b') >= 0) channels.z = 1;
                    if (alpha) channels.w = 1;
                }
                if (normal || e.Reads.Count == 0 || e.Reads.Any(x => x.sheet.Normal)) channels = Vector4.one;
                bool u = e.Tex.wrapModeU != TextureWrapMode.Repeat, v = e.Tex.wrapModeV != TextureWrapMode.Repeat;
                bool Leaves(bool inU, bool inV) => e.Unplaced || e.Uses.Any(x => PokoGraphics.Leaves(x.slot, x.st, e.Tex.width, e.Tex.height, inU, inV));
                e.Reading = new PokoReading
                {
                    Normal = normal, Channels = channels, Blend = !normal && channels.w > 0 && e.Reads.All(x => x.blend),
                    Limits = normal ? new (float, bool)[0] : e.Limits.Where(x => x.red || channels.w > 0).OrderBy(x => x.at).Take(4).ToArray(),
                    OnlyAlpha = !normal && channels.w > 0 && !e.SoftAlpha && e.Limits.Any(x => !x.red), OnlyRed = !normal && channels == new Vector4(1, 0, 0, 0) && !e.SoftRed && e.Limits.Count > 0,
                    Stretched = (u || v) && !e.Matcap && Leaves(u, v), EndsU = u || !e.Matcap && !Leaves(true, false), EndsV = v || !e.Matcap && !Leaves(false, true)
                };
                // the settings of another texture stay as they are, those of this one can change together with its size
                bool endsU = e.Samplers.Count > 0 && !e.Repeats && e.Samplers.All(s => s == e.Tex ? e.StopsU : s.wrapModeU != TextureWrapMode.Repeat), endsV = e.Samplers.Count > 0 && !e.Repeats && e.Samplers.All(s => s == e.Tex ? e.StopsV : s.wrapModeV != TextureWrapMode.Repeat);
                e.Alone = endsU == e.Reading.EndsU && endsV == e.Reading.EndsV ? e.Reading : e.Reading.With(endsU, endsV);
                // a wrong normal only shows as a part of the shading, and an outline is a thin line in one color
                if (normal) { e.Weight *= .35f; e.Mirrors.RemoveAll(x => x.strength <= e.Weight); }
                else if (e.Reads.Count > 0 && e.Reads.All(x => x.sheet.Name == "_OutlineTex")) e.Weight *= .4f;
            }
        }

        /// <summary>Notes which texture says whether this one repeats, and for that texture where it does.</summary>
        void Borrow(PokoShader s, Material m, string n, Entry e, PokoSurface.Slot slot, Vector4? st)
        {
            var from = s.SamplerOf(m, n);
            var lender = from == n ? e.Tex : from != null && m.HasProperty(from) ? m.GetTexture(from) as Texture2D : null;
            if (!lender) { e.Repeats = true; return; }
            e.Samplers.Add(lender);
            if (!_entries.TryGetValue(lender, out var l)) _entries[lender] = l = new Entry { Tex = lender };
            if (st.HasValue && slot != null) l.Lent.Add((slot, st.Value, e.Tex.width, e.Tex.height)); else l.LentElsewhere = true;
        }

        /// <param name="slot">Where the material lies on the mesh, or null when that is not known.</param>
        void Read(Material m, ISet<string> animated, PokoSurface.Slot slot, bool locked)
        {
            var s = PokoShader.Of(m);
            var sheets = s.Sheets(m).ToDictionary(x => x.Name);
            var main = s.MainTexture;
            var mst = s.MainHasTiling && m.HasProperty(main) ? St(m, main) : new Vector4(1, 1, 0, 0);
            var moves = slot == null || s.MovesUv(m, animated) || animated.Contains(main + "_ST");
            var names = m.GetTexturePropertyNames().Where(n => m.HasProperty(n) && m.GetTexture(n) is Texture2D t && t && !s.Aliases.Contains(n) && !s.HasNoEffect(m, n, animated)).ToArray();
            var mirrors = names.Where(n => IsMatcap(s, m, n)).Select(n => (n, sharp: Contrast((Texture2D)m.GetTexture(n)) / 2)).ToArray();
            foreach (var n in names)
            {
                var t = (Texture2D)m.GetTexture(n);
                if (!_entries.TryGetValue(t, out var e)) _entries[t] = e = new Entry { Tex = t };
                e.Sized |= s.NeedsSize(m, n, animated);
                e.Stretch = Mathf.Max(e.Stretch, s.Stretch(m, n));
                e.Locked |= locked || e.Sized;
                // a menu can turn a weak normal map up
                var scale = sheets.TryGetValue(n, out var kind) && kind.Normal ? s.NormalScale(m, n) : 1;
                var changes = animated.Any(a => a.EndsWith("Scale", StringComparison.Ordinal) && (a.IndexOf("Bump", StringComparison.Ordinal) >= 0 || a.IndexOf("Normal", StringComparison.Ordinal) >= 0));
                var grows = scale < 1 && changes;
                var rest = 0f;
                var reliefs = kind != null && kind.Normal && !changes ? s.Reliefs(m, n, animated, out rest) : null;
                if (reliefs != null) foreach (var r in reliefs) Light(e, r);
                e.Weight = Mathf.Max(e.Weight, reliefs != null ? rest : grows ? s.Strength(m, n) / scale : s.Strength(m, n));
                foreach (var (name, sharp) in mirrors)
                {
                    if (reliefs != null) break;
                    var strength = sharp * s.MatcapStrength(m, name, n);
                    var mask = s.MatcapMask(name);
                    var known = mask != null && m.HasProperty(mask) && !animated.Contains(mask) && St(m, mask) == St(m, n) ? m.GetTexture(mask) as Texture2D : null;
                    e.Mirrors.Add((Mathf.Min(4, strength * (grows ? 1 : scale)), known));
                }
                if (!sheets.TryGetValue(n, out var sheet))
                {
                    var normal = PokoPixels.IsNormalMap(t);
                    e.Unsure = true;
                    // a shader that is not known may unpack a normal map in its own way
                    if (!s.Packs) e.Locked |= normal;
                    var place = moves ? null : s.PlaceOf(m, n, animated);
                    if (IsMatcap(s, m, n)) e.Matcap = true; else if (place.HasValue) e.Uses.Add((slot, place.Value)); else e.Unplaced = true;
                    e.Reads.Add((new PokoShader.Sheet { Name = n, Read = normal ? "n" : "rgba" }, true, false));
                    e.SoftAlpha = e.SoftRed = true;
                    Borrow(s, m, n, e, slot, place);
                    continue;
                }
                var alpha = sheet.HasAlpha && s.UsesAlpha(m, n);
                var limit = s.Cutoff(m, n, animated);
                // an edge that an animation moves can be anywhere, but most of the time it is where the material has it
                var now = limit >= 0 ? limit : s.Cutoff(m, n, null);
                if (now >= 0) e.Limits.Add((now, sheet.Read == "r"));
                var soft = limit < 0 || s.Fades(m, n);
                e.SoftAlpha |= alpha && soft;
                e.SoftRed |= soft || sheet.Read != "r";
                e.Reads.Add((sheet, alpha, alpha && n == main && (PokoShader.OrderMatters(m) || m.renderQueue >= 2450)));
                var own = St(m, n);
                if (moves || s.IsElsewhere(m, sheet, animated))
                {
                    e.Unplaced = true;
                    Borrow(s, m, n, e, slot, null);
                    continue;
                }
                foreach (var st in s.Elsewhere(m, n).Prepend(PokoShader.Place(sheet.Uv, mst, own)).Distinct())
                {
                    e.Uses.Add((slot, st));
                    Borrow(s, m, n, e, slot, st);
                }
            }
        }

        /// <summary>Of lights that only differ in their strength the strongest one is enough.</summary>
        static void Light(Entry e, PokoRelief r)
        {
            // nobody sees less than three steps of 255
            if (Mathf.Abs(r.Amount) < .012f || r.Scale <= 0) return;
            var i = e.Reliefs.FindIndex(x => x.Key.Equals(r.Key));
            if (i < 0) e.Reliefs.Add(r);
            else if (Mathf.Abs(r.Amount) > Mathf.Abs(e.Reliefs[i].Amount)) e.Reliefs[i] = r;
        }

        static bool IsMatcap(PokoShader s, Material m, string n) => n.IndexOf("matcap", StringComparison.OrdinalIgnoreCase) >= 0 && s.FollowsNoUv(m, n);

        readonly Dictionary<Texture2D, float> _contrasts = new Dictionary<Texture2D, float>();

        /// <summary>How often a picture changes from black to white on the way from one side to the other. The sharp border of a shine counts more than the soft areas around it.</summary>
        float Contrast(Texture2D t)
        {
            if (_contrasts.TryGetValue(t, out var c)) return c;
            var level = 0;
            while (level + 1 < t.mipmapCount && Math.Min(t.width, t.height) >> level > 128) level++;
            int w = Math.Max(1, t.width >> level), h = Math.Max(1, t.height >> level);
            if (w < 8 || h < 8 || (long)w * h > 1 << 20) return _contrasts[t] = 2;
            var px = PokoPixels.Decode(t, level);
            var steps = new float[(w - 1) * (h - 1)];
            int Step(Color32 a, Color32 b) => Math.Max(Math.Abs(a.r - b.r), Math.Max(Math.Abs(a.g - b.g), Math.Abs(a.b - b.b)));
            for (var y = 0; y + 1 < h; y++)
                for (var x = 0; x + 1 < w; x++)
                {
                    float a = Step(px[y * w + x], px[y * w + x + 1]) / 255f * w, b = Step(px[y * w + x], px[(y + 1) * w + x]) / 255f * h;
                    steps[y * (w - 1) + x] = Math.Max(a, b) * Math.Max(a, b);
                }
            // a small shine on a dark picture is what the eye looks at, so only the quarter that changes the most counts
            Array.Sort(steps);
            double sum = 0; var from = steps.Length * 3 / 4;
            for (var i = from; i < steps.Length; i++) sum += steps[i];
            return _contrasts[t] = (float)Math.Sqrt(sum / (steps.Length - from));
        }

        Entry Of(Texture2D t)
        {
            if (!_entries.TryGetValue(t, out var e)) { _entries[t] = e = new Entry { Tex = t, Locked = true, Unplaced = true, Weight = 1, Reading = new PokoReading { Normal = PokoPixels.IsNormalMap(t) } }; e.Alone = e.Reading; }
            return e;
        }

        /// <summary>Whether the texture ends at its border: see <see cref="PokoReading.EndsU"/>.</summary>
        static bool EndsU(Entry e) => e.Reading.EndsU ?? e.Tex.wrapModeU != TextureWrapMode.Repeat;
        static bool EndsV(Entry e) => e.Reading.EndsV ?? e.Tex.wrapModeV != TextureWrapMode.Repeat;
        /// <summary>True when the texture does not have to repeat any more, neither for itself nor for the textures that are read with its settings.</summary>
        public bool StopsU(Texture2D t) => Of(t).StopsU;
        public bool StopsV(Texture2D t) => Of(t).StopsV;
        /// <summary>True when the pixels of the texture are drawn as squares, by its own setting or by that of the texture that lends it its sampler.</summary>
        static bool IsPoint(Entry e) => e.Tex.filterMode == FilterMode.Point || e.Samplers.Any(s => s.filterMode == FilterMode.Point);
        static PokoReading How(Entry e, bool alone) => alone ? e.Alone : e.Reading;
        /// <summary>True when only the pixels count that are known to lie on a surface.</summary>
        static bool Placed(Entry e) => !e.Unplaced && !e.Matcap;

        PokoSurface SurfaceOf(Entry e)
        {
            if (!Placed(e)) return null;
            if (e.Surface != null) return e.Surface;
            // color, mask and normal map of a material mostly lie on the same surface in the same size
            var id = new Hash128();
            id.Append(new[] { e.Tex.width, e.Tex.height, EndsU(e) ? 1 : 0, EndsV(e) ? 1 : 0 });
            foreach (var (slot, st) in e.Uses) { id.Append(slot.Id.ToString()); id.Append(new[] { st.x, st.y, st.z, st.w }); }
            if (!_surfaces.TryGetValue(id, out var known)) _surfaces[id] = known = PokoSurface.Of(e.Tex.width, e.Tex.height, EndsU(e), EndsV(e), e.Uses);
            return e.Surface = known;
        }

        readonly Dictionary<Hash128, PokoSurface> _surfaces = new Dictionary<Hash128, PokoSurface>();

        /// <summary>The pixels that are seen. Null when all of them count.</summary>
        RenderTexture MaskOf(Entry e)
        {
            if (!Placed(e) || e.Everywhere) return null;
            if (_masks.Remove(e)) { _masks.Add(e); return e.Mask; }
            e.Mask = _graphics.Mask(e.Tex.width, e.Tex.height, EndsU(e), EndsV(e), e.Uses);
            if (!e.Mask) { e.Everywhere = true; return null; }
            _masks.Add(e);
            if (_masks.Count > MaxMasks) { _graphics.Free(_masks[0].Mask); _masks[0].Mask = null; _masks.RemoveAt(0); }
            return e.Mask;
        }

        // ---------------------------------------------------------------- what is lost

        /// <summary>A normal map has to be more exact where a surface shines.</summary>
        void Weigh(Entry e)
        {
            if (e.Weights != null || !e.Reading.Normal || e.Mirrors.Count == 0) return;
            var weights = Enumerable.Repeat(e.Weight, Columns(e.Tex) * Rows(e.Tex)).ToArray();
            foreach (var g in e.Mirrors.GroupBy(x => x.mask))
            {
                var strength = g.Max(x => x.strength);
                var open = g.Key ? OpenOf(e, g.Key) : null;
                for (var i = 0; i < weights.Length; i++) weights[i] = Mathf.Max(weights[i], open == null ? strength : strength * open[i]);
            }
            e.Weights = weights;
        }

        static int Columns(Texture2D t) => (t.width + PokoGraphics.Tile - 1) / PokoGraphics.Tile;
        static int Rows(Texture2D t) => (t.height + PokoGraphics.Tile - 1) / PokoGraphics.Tile;

        /// <summary>The brightest pixel of a mask in every tile of a texture that lies on the same place.</summary>
        float[] OpenOf(Entry e, Texture2D mask)
        {
            if (e.Open.TryGetValue(mask, out var open)) return open;
            var t = e.Tex;
            var most = _graphics.Range(mask, Columns(t), Rows(t), new Vector2((float)PokoGraphics.Tile * mask.width / t.width, (float)PokoGraphics.Tile * mask.height / t.height), new PokoReading(), null).most;
            var srgb = PokoPixels.IsSrgb(mask);
            return e.Open[mask] = most.Select(p => { var c = Math.Max(p.r, Math.Max(p.g, p.b)); return srgb ? PokoPixels.ToLinear(c) : c / 255f; }).ToArray();
        }

        /// <summary>The texture in another size, as it will be painted. The caller releases the result.</summary>
        /// <param name="from">The texture itself, or a better version of it in the same size.</param>
        /// <param name="alone">Not for a shared sheet.</param>
        RenderTexture Version(Entry e, Texture2D from, int w, int h, bool alone)
        {
            var t = e.Tex;
            int sw = Math.Min(w, t.width), sh = Math.Min(h, t.height);
            // in its own size the texture is painted as it is, also beside the used areas. Filled there it would be easier to compress than what is really stored
            var small = _graphics.Small(from, sw, sh, How(e, alone), w == t.width && h == t.height ? null : MaskOf(e), Keen(e, sw, sh));
            if (sw == w && sh == h) return small;
            try { return _graphics.Large(small, w, h, How(e, alone), PokoPixels.IsSrgb(t)); }
            finally { _graphics.Free(small); }
        }

        /// <summary>
        /// The last version that was made to be measured. After a size its format gets measured as well, and that begins with the same version.
        /// It belongs to this object.
        /// </summary>
        RenderTexture Measured(Entry e, int w, int h, bool alone)
        {
            if (_made && _madeOf == (e, w, h, alone)) return _made;
            Release();
            _made = Version(e, e.Tex, w, h, alone);
            _madeOf = (e, w, h, alone);
            return _made;
        }

        RenderTexture _made;
        (Entry e, int w, int h, bool alone) _madeOf;

        void Release()
        {
            if (_made) _graphics.Free(_made);
            _made = null; _madeOf = default;
        }

        /// <summary>
        /// True when it is worth a look what the format itself loses. Blocks that can be taken over lose nothing. The older formats have four colors for
        /// sixteen pixels, so the smaller the texture, the larger the blocks that can be seen. The newer ones only fail where many colors meet in a small texture.
        /// </summary>
        /// <param name="again">The blocks can not be taken over, for example because a color gets painted into the texture.</param>
        bool Lossy(Texture2D t, int w, int h, TextureFormat format, bool again)
        {
            if (!again && w == t.width && h == t.height && PokoPixels.TakesOver(format, PokoPixels.BlockOf(t))) return false;
            switch (format)
            {
                case TextureFormat.DXT1: case TextureFormat.DXT5: return true;
                // an edge that is made by a limit moves with the smallest difference
                case TextureFormat.BC4: case TextureFormat.BC5: case TextureFormat.BC7: return (long)w * h <= 1 << 18 || Of(t).Reading.Limits.Length > 0;
                default: return false;
            }
        }

        /// <summary>What a format makes of this version. The caller destroys the result.</summary>
        Texture2D Stored(Entry e, RenderTexture made, TextureFormat format)
        {
            // a format with one channel has no color space of its own
            var srgb = PokoPixels.IsSrgb(e.Tex) && format != TextureFormat.BC4 && format != TextureFormat.BC5;
            var turns = e.Reading.Normal && format == TextureFormat.DXT5;
            var opaque = e.Reading.Channels.w == 0;
            // the graphics card does this on the way, one core needs longer for it than for the compression. Only X that is stored as a color has to be moved afterwards
            if (!turns || !srgb) return _graphics.Stored(made, format, srgb, null, turns ? PokoGraphics.Packing.Turned : opaque ? PokoGraphics.Packing.Opaque : PokoGraphics.Packing.Plain);
            return _graphics.Stored(made, format, srgb, px => { for (var i = 0; i < px.Length; i++) { var p = px[i]; px[i] = new Color32(255, p.g, 255, p.r); } });
        }

        /// <summary>What is lost in every tile when the texture gets this size in pixels. Null when it can not have that size.</summary>
        /// <param name="format">Also counts what this format loses.</param>
        Tile[] Loss(Entry e, int w, int h, TextureFormat? format, bool alone)
        {
            alone &= e.Alone != e.Reading;
            if (e.Loss.TryGetValue((w, h, format, alone), out var tiles)) return tiles;
            var t = e.Tex;
            if (w < 4 || h < 4 || format != null && (w % 4 != 0 || h % 4 != 0)) return e.Loss[(w, h, format, alone)] = null;
            var surface = SurfaceOf(e);
            var reading = How(e, alone);
            PokoGraphics.Difference[] found = null;
            PokoGraphics.Difference[][] shown = null;
            float[] moved = null;
            var fines = Fines(e, surface, w, h, format != null);
            using (_o.Report.Time("measure"))
            {
                var made = Measured(e, w, h, alone);
                Texture2D stored = null;
                try
                {
                    if (format != null) stored = Stored(e, made, format.Value);
                    var hides = Hiding(surface, fines);
                    if (e.Reading.Normal && e.Reliefs.Count > 0) shown = _graphics.Compare(t, stored ? (Texture)stored : made, reading, MaskOf(e), hides, e.Mean ? e.Mean : e.Mean = _graphics.Small(t, Columns(t), Rows(t), e.Reading, MaskOf(e), new float[1]), e.Reliefs);
                    if (shown == null || e.Weight > 0 || e.Mirrors.Count > 0) found = _graphics.Compare(t, stored ? (Texture)stored : made, 0, reading, MaskOf(e), hides);
                    if (reading.Limits.Length > 0) moved = _graphics.Moved(t, stored ? (Texture)stored : made, reading, MaskOf(e), SpreadOf(e));
                }
                finally
                {
                    PokoPixels.Drop(stored);
                    // a large one takes more memory than it saves time
                    if ((long)w * h > 1 << 20) Release();
                    if ((long)w * h > 1 << 21) _graphics.Trim();
                }
            }
            _measured++;
            Weigh(e);
            // small as they are, matcaps make the whole shine of a material; and to become larger is never a wish, only the price for a shared sheet
            var visible = e.Matcap ? Mathf.Min(_visible, Seen) : w > t.width || h > t.height ? Mathf.Max(_visible, Seen) : _visible;
            var rated = new Tile[Columns(t) * Rows(t)];
            var old = format == TextureFormat.DXT1 || format == TextureFormat.DXT5;
            for (var k = 0; k < (shown?.Length ?? 0) + (found != null ? 1 : 0); k++)
            {
            var relief = shown != null && k < shown.Length ? e.Reliefs[k] : null;
            var values = relief != null ? shown[k] : found;
            // nothing of Unity may be asked for on the other threads, so what they need is collected here
            float[] open = relief != null && relief.Mask ? OpenOf(e, relief.Mask) : null, under = relief != null && relief.Under ? OpenOf(e, relief.Under) : null;
            Each(rated.Length, i =>
            {
                if (surface != null && surface.U[i] == 0) { rated[i].Eye = Tile.Unused; return; }
                var v = values[i];
                var fine = fines[i];
                // the blocks of the old formats are four pixels wide, so they can be seen longer than single pixels
                if (old) fine *= .5f;
                var line = e.Matcap ? 0 : v.Line;
                var edge = moved == null ? 0 : moved[i] / Shift;
                if (fine >= 1 && line == 0) { rated[i].Eye = Math.Max(rated[i].Eye, Pack(edge)); return; }
                float soft = v.Soft, raw = (v.Soft + v.Raw) * .5f;
                var lost = Mathf.Clamp01(soft / Mathf.Max(v.Contrast, .01f));
                var weight = (relief != null ? Shows(open, under, i) : e.Weights != null ? e.Weights[i] : e.Weight) * (old ? Blocks : 1);
                var seen = weight / visible * Mathf.Lerp(1, Coarse(fine), lost) * (fine >= .5f ? soft * Mathf.Max(0, 1 - fine) * 2 : Mathf.Lerp(soft, raw, (.5f - fine) * 4));
                rated[i].Plain = Math.Max(rated[i].Plain, Pack(seen));
                // on a flat surface a shine covers a lot of space with little around it that could hide a difference
                if (e.Matcap) { rated[i].Eye = rated[i].Plain; return; }
                // where the texture is coarse one pixel is a spot that can be seen on its own, and only what lies right beside it can hide it
                var spot = weight / visible * Mathf.Max(line, v.Spot * Mathf.Clamp01((.75f - fine) * 2));
                // a mask behind a sharp border is mostly black or white on the avatar, so its own contrast hides little
                var around = v.Contrast * (e.Reading.Normal || weight <= 1 ? Mathf.Min(1, weight) : 1 / weight) * (surface == null ? 1 : Hiding(fine));
                var eye = Mathf.Max(seen / (1 + around / 25), spot);
                // one tile of a coarse texture is a large spot already, so there are no exceptions for it. But no light shows many places at a time
                if (eye > 1 && surface != null && fine < Large && relief == null) eye = 1 + (eye - 1) * 10;
                rated[i].Eye = Math.Max(rated[i].Eye, Pack(Mathf.Max(edge, eye)));
            });
            }
            return e.Loss[(w, h, format, alone)] = rated;
        }

        /// <summary>Does the same for every tile, on several threads when there are many of them.</summary>
        static void Each(int count, Action<int> work)
        {
            const int pack = 1024;
            if (count <= pack * 2) { for (var i = 0; i < count; i++) work(i); return; }
            Parallel.For(0, (count + pack - 1) / pack, p => { for (int i = p * pack, end = Math.Min(count, i + pack); i < end; i++) work(i); });
        }

        /// <summary>How much of a light can be seen in a tile. It was placed where it shows the most, and on an avatar only a small part of a surface is in such a place at a time.</summary>
        static float Shows(float[] open, float[] under, int tile) => Lit * (open != null ? open[tile] : 1) * (under != null ? Mathf.Pow(under[tile], .42f) : 1);

        internal static float Lit = .6f;

        /// <summary>Below this <see cref="Fine"/> the pixels of a texture are at least four pixels wide on the screen up close.</summary>
        const float Large = .25f;

        /// <summary>How well a strong contrast hides what is wrong beside it. For the eye that only works within a few pixels on the screen, and the pixels of a coarse texture are larger than that.</summary>
        static float Hiding(float fine) => Mathf.Clamp01(fine / Large);

        /// <summary>The same for a whole texture: what is right for the middle one of its tiles.</summary>
        static float Hiding(PokoSurface surface, float[] fines)
        {
            if (surface == null) return 1;
            int seen = 0, low = 0;
            for (var i = 0; i < fines.Length; i++) if (surface.U[i] > 0) { seen++; if (fines[i] < Large) low++; }
            // the middle one lies above the limit, so its exact value does not matter
            if (seen == 0 || low <= seen / 2) return 1;
            var below = new float[low];
            for (int i = 0, n = 0; i < fines.Length; i++) if (surface.U[i] > 0 && fines[i] < Large) below[n++] = fines[i];
            Array.Sort(below);
            return Hiding(below[seen / 2]);
        }

        /// <summary>The old formats give a whole block the wrong tint, and on a smooth surface that is easier to see than the same error in single pixels.</summary>
        internal static float Blocks = 1.3f;

        /// <summary>A hard edge may move by this many pixels on the screen up close.</summary>
        const float Shift = 1;

        /// <summary>Pixels on the screen up close for one pixel of the texture, for every tile.</summary>
        Texture2D SpreadOf(Entry e)
        {
            if (e.Spread) return e.Spread;
            int columns = (e.Tex.width + PokoGraphics.Tile - 1) / PokoGraphics.Tile, rows = (e.Tex.height + PokoGraphics.Tile - 1) / PokoGraphics.Tile;
            var surface = SurfaceOf(e);
            // without a known place the pixels could be large
            float Spread(float density) => density > 0 ? Mathf.Min(_finest, Finest * 4) / density : 1;
            e.Spread = new Texture2D(columns, rows, TextureFormat.RGFloat, false, true) { hideFlags = HideFlags.HideAndDontSave };
            e.Spread.SetPixelData(Enumerable.Range(0, columns * rows).Select(i => surface == null ? new Vector2(8, 8) : new Vector2(Spread(surface.U[i]), Spread(surface.V[i]))).ToArray(), 0);
            e.Spread.Apply(false);
            return e.Spread;
        }

        /// <summary>Faint lines that are some millimetres wide can still be seen from a distance. A size in which such lines disappear counts up to three times.</summary>
        float Coarse(float fine) => !Shrinks || fine <= 0 ? 1 : Mathf.Clamp(Mathf.Sqrt(.25f / fine), 1, 3);
        /// <summary>A matcap is spread over a round shape, on flat areas a small part of it covers a lot. The size stands for a ball of half a metre.</summary>
        const float Round = 2;

        /// <summary>How fine a tile is on the surface in this size. From one on nothing finer can be seen, and 0.5 is enlarged two times up close.</summary>
        /// <param name="all">Also when both sides stay as they are, because a format loses something in any size.</param>
        float[] Fines(Entry e, PokoSurface surface, int w, int h, bool all = false)
        {
            int tw = e.Tex.width, th = e.Tex.height;
            var fines = new float[Columns(e.Tex) * Rows(e.Tex)];
            var round = e.Matcap && !e.Unplaced ? Round : 0;
            float stretch = e.Stretch, shareU = Mathf.Min(1, (float)w / tw), shareV = Mathf.Min(1, (float)h / th);
            bool sameU = w == tw && !all, sameV = h == th && !all;
            // a larger version only changes what lies between the old pixels
            var finest = w > tw || h > th ? Mathf.Min(_finest, Finest) : _finest;
            Each(fines.Length, i =>
            {
                float perU = (surface != null ? surface.U[i] : tw * round) / stretch, perV = (surface != null ? surface.V[i] : th * round) / stretch;
                fines[i] = Mathf.Min(sameU ? float.MaxValue : perU * shareU, sameV ? float.MaxValue : perV * shareV) / finest;
            });
            return fines;
        }

        /// <summary>How much of the correction every tile gets in this size: less where the surface is never seen enlarged.</summary>
        float[] Keen(Entry e, int w, int h)
        {
            var t = e.Tex;
            int columns = (t.width + PokoGraphics.Tile - 1) / PokoGraphics.Tile, rows = (t.height + PokoGraphics.Tile - 1) / PokoGraphics.Tile;
            var surface = SurfaceOf(e);
            var keen = Fines(e, surface, w, h);
            Each(keen.Length, i => keen[i] = surface != null && surface.U[i] == 0 ? -1 : Sharp * Mathf.Clamp01((1 - keen[i]) * 2));
            if (surface == null) return keen;
            // the filter also looks at the tiles beside a used one
            var all = (float[])keen.Clone();
            Each(keen.Length, i =>
            {
                if (keen[i] >= 0) return;
                float sum = 0; var n = 0;
                for (var b = Math.Max(0, i / columns - 1); b <= Math.Min(rows - 1, i / columns + 1); b++)
                    for (var a = Math.Max(0, i % columns - 1); a <= Math.Min(columns - 1, i % columns + 1); a++)
                        if (keen[b * columns + a] >= 0) { sum += keen[b * columns + a]; n++; }
                all[i] = n > 0 ? sum / n : 0;
            });
            return all;
        }

        static ushort Pack(float v) => (ushort)Mathf.Min(ushort.MaxValue - 1, v * 1024);

        const int Few = 8;

        static bool Unseen(Entry e, Tile[] loss, int[] tiles)
        {
            if (loss == null) return false;
            // no light shows all of a surface at once, so a few more places can be a little off there
            var light = e.Reliefs.Count > 0 && e.Weight == 0;
            var exceptions = e.Matcap ? 0 : light ? .02f : .005f;
            int n = 0, over = 0; double sum = 0;
            foreach (var i in tiles)
            {
                var q = loss[i];
                if (q.Eye == Tile.Unused) continue;
                n++;
                if (q.Eye > 1024) { over++; if (q.Eye > 2560) return false; }
                sum += (double)q.Plain * q.Plain;
            }
            // a thin line only covers a small share of a large texture, and it must not get lost as a whole
            return n == 0 || over <= (light ? n * exceptions : Math.Min(n * exceptions, Few)) && Math.Sqrt(sum / n) / 1024 <= .6;
        }

        /// <summary>
        /// All sizes in which each of these parts still looks the same (see <see cref="PokoStep"/>): step of the width times <see cref="PokoStep.Count"/>
        /// plus step of the height. A part is a list of tiles, squares of 16 pixels.
        /// </summary>
        /// <param name="format">Only sizes that also look the same in this format.</param>
        /// <param name="again">Every size gets compressed again, also the one it has now.</param>
        /// <param name="alone">Not for a shared sheet.</param>
        public bool[][] Sizes(Texture2D t, IReadOnlyList<int[]> parts, TextureFormat format, bool again, bool alone = false)
        {
            const int n = PokoStep.Count * PokoStep.Count;
            var all = _memory.Of(Key(Of(t), parts, 1, (int)format, again ? 1 : 0, alone ? 1 : 0), parts.Count * n, () => Fits(t, parts, format, again, alone).SelectMany(f => f).ToArray());
            return parts.Select((_, p) => all.Skip(p * n).Take(n).ToArray()).ToArray();
        }

        bool[][] Fits(Texture2D t, IReadOnlyList<int[]> parts, TextureFormat format, bool again, bool alone)
        {
            const int n = PokoStep.Count;
            var fits = parts.Select(_ => new bool[n * n]).ToArray();
            for (var p = 0; p < fits.Length; p++) fits[p][0] = Keeps(t, parts[p], format, again, alone);
            var e = Of(t);
            if (IsPoint(e)) return fits;
            var weight = PokoPixels.BitsPerPixel(t) / 8 * PokoGraphics.Tile * PokoGraphics.Tile;
            List<int> Ask(List<int> which, int x, int y)
            {
                var none = new List<int>();
                if (which.Count == 0 || x >= n || y >= n) return none;
                int w = PokoStep.Size(t.width, x), h = PokoStep.Size(t.height, y);
                // a size is only measured when there is still something to win
                if (w == 0 || h == 0 || !e.Loss.ContainsKey((w, h, null, alone && e.Alone != e.Reading)) && which.Sum(p => (float)parts[p].Length) * weight * PokoStep.Of(x) * PokoStep.Of(y) < Worth) return none;
                var found = which.Where(p => Unseen(e, Loss(e, w, h, null, alone), parts[p])).ToList();
                if (found.Count > 0 && Lossy(t, w, h, format, again)) found = found.Where(p => Unseen(e, Loss(e, w, h, format, alone), parts[p])).ToList();
                // what is still good enough in this size also is in every larger one
                foreach (var p in found) for (var a = 0; a <= x; a++) for (var b = 0; b <= y; b++) if (PokoStep.Even(a, b)) fits[p][a * n + b] = true;
                return found;
            }
            var left = Enumerable.Range(0, parts.Count).ToList();
            for (var k = 0; left.Count > 0; k++)
            {
                var next = Ask(left, k + 1, k + 1);
                var rest = left.Except(next).ToList();
                // one direction can often become smaller than the other
                foreach (var turn in new[] { false, true })
                {
                    List<int> Turn(List<int> which, int x, int y) => turn ? Ask(which, y, x) : Ask(which, x, y);
                    var more = Turn(rest, k + 1, k);
                    Turn(more, k + 2, k);
                    if (k > 0) Turn(rest.Except(more).ToList(), k + 1, k - 1);
                }
                left = next;
            }
            return fits;
        }

        /// <summary>
        /// For which of these parts the texture still looks the same when it becomes larger. On a shared sheet that can be necessary,
        /// and when the new pixels do not lie on the old ones fine lines get softer.
        /// </summary>
        public bool[] Larger(Texture2D t, IReadOnlyList<int[]> parts, int w, int h, TextureFormat format, bool again)
        {
            var e = Of(t);
            if (IsPoint(e)) return parts.Select(_ => w % t.width == 0 && h % t.height == 0).ToArray();
            var exact = Even(w, t.width) && Even(h, t.height);
            // what is this smooth is stored well by every format, but where three colors meet the old ones make a line gray
            var lossy = (long)w * h <= 1 << 22 && Lossy(t, w, h, format, again);
            if (exact && !lossy) return parts.Select(_ => true).ToArray();
            return _memory.Of(Key(e, parts, 2, (int)format, again ? 1 : 0, w, h), parts.Count,
                () => parts.Select(p => (exact || Unseen(e, Loss(e, w, h, null, false), p)) && (!lossy || Unseen(e, Loss(e, w, h, format, false), p))).ToArray());
        }

        /// <summary>Stands for one question about parts of a texture. Not valid when the texture could not be recognized again.</summary>
        Hash128 Key(Entry e, IReadOnlyList<int[]> parts, params int[] question)
        {
            var key = Id(e);
            if (!key.isValid) return key;
            key.Append(question);
            foreach (var p in parts) { key.Append(p.Length); key.Append(p); }
            return key;
        }

        Hash128 Id(Entry e) => e.Id ?? (e.Id = Identify(e)).Value;
        /// <summary>Stands for everything that has an influence on <see cref="Pixels"/> and <see cref="Level"/>. Not valid when the texture could not be recognized again.</summary>
        public Hash128 Id(Texture2D t) => Id(Of(t));

        /// <summary>Adds what stands for this picture. False when it could not be recognized again.</summary>
        bool Append(ref Hash128 id, Texture2D t)
        {
            if (!t) { id.Append(0); return true; }
            var path = AssetDatabase.GetAssetPath(t);
            // something that only exists in memory can be another picture the next time, so there the pixels themselves count
            if (path.Length == 0 || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(t, out string guid, out long local))
            {
                var content = Content(t);
                if (!content.isValid) return false;
                id.Append(content.ToString());
            }
            else { id.Append(guid); id.Append(local.ToString()); id.Append(AssetDatabase.GetAssetDependencyHash(path).ToString()); id.Append(t.imageContentsHash.ToString()); }
            id.Append(new float[] { t.width, t.height, (int)t.format, t.mipmapCount, (int)t.wrapModeU, (int)t.wrapModeV, (int)t.filterMode });
            return true;
        }

        Hash128 Identify(Entry e)
        {
            var id = new Hash128();
            var known = true;
            void Number(params float[] v) => id.Append(v);
            void Flags(params bool[] v) => id.Append(v.Select(x => x ? 1 : 0).ToArray());
            void Picture(Texture2D t) => known &= Append(ref id, t);
            void Way(PokoReading r)
            {
                Flags(r.Normal, r.Blend, r.OnlyAlpha, r.OnlyRed, r.Stretched, r.EndsU ?? false, r.EndsU.HasValue, r.EndsV ?? false, r.EndsV.HasValue);
                Number(r.Channels.x, r.Channels.y, r.Channels.z, r.Channels.w);
                foreach (var (at, red) in r.Limits) { Number(at); Flags(red); }
            }
            Picture(e.Tex);
            Number(_visible, _finest, e.Weight, e.Stretch);
            Flags(Shrinks, e.Unsure, e.Unplaced, e.Locked, e.Sized, e.Matcap, e.SoftAlpha, e.SoftRed, IsPoint(e));
            Way(e.Reading); Way(e.Alone);
            foreach (var (strength, mask) in e.Mirrors) { Number(strength); Picture(mask); }
            foreach (var r in e.Reliefs)
            {
                Number((int)r.Kind, r.Scale, r.Low, r.High, r.Power, r.Dark, r.Amount, r.Level, r.Place.x, r.Place.y, r.Place.z, r.Place.w);
                id.Append(r.Looks);
                Picture(r.Picture); Picture(r.Mask); Picture(r.Under);
            }
            foreach (var (slot, st) in e.Uses) { Number(st.x, st.y, st.z, st.w); id.Append(slot.Id.ToString()); }
            return known ? id : default;
        }

        readonly Dictionary<Texture2D, Hash128> _content = new Dictionary<Texture2D, Hash128>();

        /// <summary>Equal for equal pictures. Not valid when the values are finer than what can be read here.</summary>
        Hash128 Content(Texture2D t)
        {
            if (_content.TryGetValue(t, out var id)) return id;
            if (PokoBlur.Readable(t))
            {
                id.Append(PokoPixels.IsSrgb(t) ? 2 : 1);
                for (var m = 0; m < t.mipmapCount; m++)
                {
                    var blocks = PokoPixels.Blocks(t, m);
                    if (blocks != null) id.Append(blocks); else id.Append(PokoPixels.Decode(t, m));
                }
            }
            return _content[t] = id;
        }

        /// <summary>True when a part looks the same in this format without another size.</summary>
        bool Keeps(Texture2D t, int[] part, TextureFormat format, bool again, bool alone) => !Lossy(t, t.width, t.height, format, again) || Unseen(Of(t), Loss(Of(t), t.width, t.height, format, alone), part);

        /// <summary>True when nothing gets lost: a new pixel lies exactly on every old one. Between the pixels of a doubled one there is none, so the tip of a line gets cut.</summary>
        static bool Even(int now, int was) => now % was == 0 && (now / was & 1) == 1;

        /// <summary>The steps for width and height that the whole texture can take.</summary>
        public Vector2Int Whole(Texture2D t)
        {
            var e = Of(t);
            if (e.Whole.HasValue) return e.Whole.Value;
            var at = Vector2Int.zero;
            var plain = PlainFormat(t);
            e.Format = plain;
            if (Shrinks && Free(t))
            {
                const int n = PokoStep.Count;
                var own = Bits(t, plain);
                var least = ((long)t.width * t.height - (long)(WorthWhole / (own / 8 * 4 / 3))) * own;
                // smooth colors would show blocks as DXT1, so a smaller size in the better format can be less than a larger one in the old format;
                // and what is compressed again looks better in the newer formats of the same size
                var newer = PokoPixels.Mobile ? plain : e.Reading.Normal && plain != TextureFormat.DXT1 ? TextureFormat.BC5 : plain == TextureFormat.DXT5 ? TextureFormat.BC7 : plain;
                // when only red is read a format for one channel is as small as the oldest one and nearly as good as the best
                var single = !e.Unsure && e.Reads.Count > 0 && e.Reads.All(r => r.sheet.Read == "r");
                var formats = PokoPixels.Mobile ? new[] { plain } : newer == TextureFormat.DXT1 ? new[] { TextureFormat.DXT1, single ? TextureFormat.BC4 : TextureFormat.BC7 }
                    // the older one keeps the alpha apart from the colors, which can be better where a limit makes an edge
                    : newer == TextureFormat.BC7 && e.Reading.Limits.Length > 0 ? new[] { TextureFormat.BC7, TextureFormat.DXT5 } : new[] { newer };
                foreach (var format in formats)
                {
                    var bits = Bits(t, format);
                    var fits = Sizes(t, new[] { All(t) }, format, false, true)[0];
                    for (var x = 0; x < n; x++)
                        for (var y = 0; y < n; y++)
                        {
                            int w = PokoStep.Size(t.width, x), h = PokoStep.Size(t.height, y);
                            if (x + y == 0 || !fits[x * n + y] || w < 32 || h < 32 || w % 4 != 0 || h % 4 != 0 || (long)w * h * bits >= least) continue;
                            least = (long)(w * (double)h * bits);
                            at = new Vector2Int(x, y);
                            e.Format = format;
                        }
                }
            }
            e.Whole = at;
            return at;
        }

        static int[] All(Texture2D t) => Enumerable.Range(0, (t.width + PokoGraphics.Tile - 1) / PokoGraphics.Tile * ((t.height + PokoGraphics.Tile - 1) / PokoGraphics.Tile)).ToArray();

        /// <summary>Bits for one pixel of the texture in this format.</summary>
        static float Bits(Texture2D t, TextureFormat format) =>
            format == TextureFormat.DXT1 || format == TextureFormat.BC4 ? 4 : PokoPixels.Mobile || format == PokoPixels.Plain(t) || format == PokoPixels.WithoutCrunch(t.format) ? PokoPixels.BitsPerPixel(t) : 8;

        /// <summary>The format of the texture while it keeps its size.</summary>
        TextureFormat PlainFormat(Texture2D t) => Compact(t) ?? PokoPixels.Plain(t) ?? PokoPixels.WithoutCrunch(t.format);

        /// <summary>True when the texture can be replaced by another version everywhere it is used.</summary>
        public bool Free(Texture2D t)
        {
            var e = Of(t);
            if (e.Locked || e.Kept || _o.Store.Made(t) && !_o.Blur.IsDraft(t) || IsPoint(e) || t.width < 64 || t.height < 64 || t.width % 4 != 0 || t.height % 4 != 0 || PokoPixels.Bytes(t) < Smallest) return false;
            // an uncompressed format in an unknown place was probably chosen on purpose
            return PokoPixels.IsPlainRange(t) && (PokoPixels.IsCompressed(t) || !e.Unsure && !PokoPixels.Mobile && PokoPixels.BitsPerPixel(t) <= 32);
        }

        /// <summary>False when no shader of the avatar looks at the alpha.</summary>
        public bool ReadsAlpha(Texture2D t) => Of(t).Reading.Channels.w > 0;

        public bool IsKept(Texture2D t) => Of(t).Kept;

        /// <summary>True when some of its pixels are not drawn because a value lies below a limit.</summary>
        public bool HasLimits(Texture2D t) => Of(t).Reading.Limits.Length > 0;

        /// <summary>Textures whose size was decided here, also those that need the size they have.</summary>
        public IEnumerable<Texture2D> Judged() => _entries.Values.Where(e => e.Kept || e.Sized || Shrinks && Free(e.Tex)).Select(e => e.Tex);

        /// <summary>The losses of these textures are not asked for again.</summary>
        public void Forget(IEnumerable<Texture2D> textures)
        {
            foreach (var t in textures) if (_entries.TryGetValue(t, out var e)) Clear(e);
        }

        /// <summary>The same for textures that are done as soon as it is known what they need on their own. For a large one the list takes many megabytes.</summary>
        public void ForgetDecided(IEnumerable<Texture2D> textures)
        {
            foreach (var t in textures) if (_entries.TryGetValue(t, out var e) && e.Whole.HasValue) Clear(e);
        }

        static void Clear(Entry e) { e.Loss.Clear(); }

        // ---------------------------------------------------------------- formats

        /// <summary>A format that needs less memory without a visible loss, or null.</summary>
        TextureFormat? Compact(Texture2D t)
        {
            var e = Of(t);
            if (e.Judged) return e.Compact;
            e.Judged = true;
            foreach (var format in Smaller(e))
                if (_memory.Of(Key(e, new[] { All(t) }, 3, (int)format), 1, () => new[] { Keeps(t, All(t), format, false, true) })[0]) return e.Compact = format;
            return e.Compact = null;
        }

        /// <summary>Formats to try, the smallest first.</summary>
        IEnumerable<TextureFormat> Smaller(Entry e)
        {
            var t = e.Tex;
            if (!_o.Options.CompactFormats || PokoPixels.Mobile || !Free(t)) yield break;
            var bits = PokoPixels.BitsPerPixel(t);
            if (e.Reads.Any(r => r.sheet.Normal)) { if (bits > 8 && e.Reads.All(r => r.sheet.Normal)) yield return TextureFormat.BC5; yield break; }
            if (PokoPixels.BlockOf(t) == PokoPixels.Block.Bc3 && (!e.Unsure && e.Reads.All(r => !r.alpha) || IsOpaque(e))) { yield return TextureFormat.DXT1; yield break; }
            if (e.Unsure) yield break;
            if (bits >= 8 && e.Reads.All(r => r.sheet.Read == "r")) { yield return TextureFormat.BC4; yield break; }
            // half of BC7. Smooth colors will not look the same, but that is measured
            if (bits >= 8 && PokoPixels.BlockOf(t) != PokoPixels.Block.Bc3 && (e.Reads.All(r => !r.alpha) || IsOpaque(e))) yield return TextureFormat.DXT1;
            if (bits > 8) yield return TextureFormat.BC7;
        }

        /// <summary>The format of the version in the size of <see cref="Whole"/>.</summary>
        public TextureFormat FormatFor(Texture2D t) { Whole(t); return Of(t).Format; }

        /// <summary>True when no visible pixel has an alpha below one.</summary>
        bool IsOpaque(Entry e)
        {
            if (e.Opaque.HasValue) return e.Opaque.Value;
            var (least, _) = Limits(e.Tex, (e.Tex.width + 15) / 16, (e.Tex.height + 15) / 16, new Vector2(16, 16));
            e.Opaque = !e.Reading.Normal && least.All(c => c.a == 255);
            return e.Opaque.Value;
        }

        /// <summary>Memory of the texture when it stays on its own.</summary>
        public long Bytes(Texture2D t)
        {
            var at = Whole(t);
            int w = PokoStep.Size(t.width, at.x), h = PokoStep.Size(t.height, at.y);
            return PokoPixels.Bytes(w, h, t.mipmapCount > 1 ? PokoPixels.Mips(w, h) : 1, Bits(t, FormatFor(t)));
        }

        // ---------------------------------------------------------------- pixels

        /// <summary>The smallest and the largest visible value in every cell.</summary>
        public (Color32[] least, Color32[] most) Limits(Texture2D t, int columns, int rows, Vector2 cell)
        {
            var e = Of(t);
            return _graphics.Range(t, columns, rows, cell, e.Reading, MaskOf(e));
        }

        /// <summary>The texture without the loss of its compression, taken from the image file. Null when that is not possible.</summary>
        Texture2D Better(Texture2D t)
        {
            if (!HasFile(t)) return null;
            using (_o.Report.Time("files"))
            {
                var better = _images.Of(t, Of(t).Reading, out var failed);
                // what is made without the file must not stay for the next time
                if (failed) Vault.Closed = true;
                else _memory.Of(FileKey(t), 1, () => new[] { (bool)better });
                return better;
            }
        }

        /// <summary>The order in which the files of these textures will be needed.</summary>
        public void Expect(IEnumerable<Texture2D> textures) { if (!PokoPixels.Mobile) _images.Expect(textures.Distinct()); }

        /// <summary>True when compressing this texture again can be better than keeping its blocks.</summary>
        public bool HasFile(Texture2D t) => !PokoPixels.Mobile && _images.Has(t) && FileFits(t);

        /// <summary>False when the file is known to show something else, so it does not have to be read to find that out again.</summary>
        bool FileFits(Texture2D t)
        {
            if (_fits.TryGetValue(t, out var fits)) return fits;
            // the same answer the first time as every other time, because sizes and formats are chosen with it
            if (!_memory.Knows(FileKey(t), out var found)) { _fits[t] = true; found = Better(t); }
            return _fits[t] = found;
        }

        Hash128 FileKey(Texture2D t)
        {
            var id = new Hash128();
            id.Append("file"); id.Append(Of(t).Reading.Normal ? 1 : 0);
            return Append(ref id, t) ? id : default;
        }

        readonly Dictionary<Texture2D, bool> _fits = new Dictionary<Texture2D, bool>();

        /// <summary>True when <see cref="Pixels"/> really comes from the image file.</summary>
        public bool ReadsFile(Texture2D t) => HasFile(t);

        /// <summary>True when Unity changed the smaller levels on purpose: cut-out hair keeps its width from further away, or a detail fades out. An average of the file would undo that.</summary>
        internal static bool HasOwnLevels(Texture2D t) => AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) is TextureImporter i && (i.mipMapsPreserveCoverage || i.fadeout);

        /// <summary>A smaller mip level made from the image file, or null when the levels of the texture have to be used.</summary>
        public Color32[] Level(Texture2D t, int w, int h)
        {
            Release();
            // one pixel of a very small level would stand for too many pixels at once
            if (w * 16 < t.width || h * 16 < t.height || HasOwnLevels(t)) return null;
            var from = Better(t);
            if (!from) return null;
            var e = Of(t);
            var small = _graphics.Small(from, w, h, e.Alone, MaskOf(e), new float[1]);
            try { return _graphics.Pixels(small, PokoPixels.IsSrgb(t)); }
            finally { _graphics.Free(small); }
        }

        /// <summary>The texture in another size, with the values it would have on its own (X and Y of a normal map in red and green).</summary>
        /// <param name="alone">Not for a shared sheet.</param>
        public Color32[] Pixels(Texture2D t, int w, int h, bool alone)
        {
            Release();
            var from = Better(t) ?? t;
            if (w == t.width && h == t.height) return PokoPixels.Decode(from, 0);
            if (IsPoint(Of(t)) && w % t.width == 0 && h % t.height == 0) return PokoPixels.Repeat(PokoPixels.Decode(from, 0), t.width, t.height, w / t.width, h / t.height);
            var made = Version(Of(t), from, w, h, alone);
            try { return _graphics.Pixels(made, PokoPixels.IsSrgb(t)); }
            finally { _graphics.Free(made); }
        }
    }
}
