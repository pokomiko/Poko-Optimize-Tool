using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace PokoOptimizedTool
{
    // Second part: decides what goes where and how large the sheets become. Nothing is changed yet.
    internal sealed partial class PokoSheets
    {
        /// <summary>How the content of one material is painted into one sheet.</summary>
        sealed class Recipe
        {
            public Texture2D Tex;                                   // null: one plain value
            public Vector4 Const = Vector4.one;                     // as the shader reads it
            public bool Normal;
            public Vector4 Hsvg = Identity;
            public Vector4 Mul = Vector4.one;
            public float Scale = 1, Add;
            public static readonly Vector4 Identity = new Vector4(0, 1, 1, 1);

            public bool Plain => Tex && Hsvg == Identity && Mul == Vector4.one && Scale == 1 && Add == 0;
            /// <summary>True when the average of several finished colors is not the finished color of their average.</summary>
            public bool Bends => Hsvg != Identity || Scale != 1 || Add != 0;
            public string Key => (Tex ? Tex.GetInstanceID().ToString() : Final(Const).ToString("F4")) + (Plain || !Tex ? "" : "|" + Hsvg.ToString("F5") + Mul.ToString("F5") + Scale.ToString("R") + "," + Add.ToString("R")) + (Normal ? "n" : "");

            /// <summary>The value of the original as the shader would see it after color correction, tint and factors.</summary>
            public Vector4 Final(Vector4 v)
            {
                if (Normal)
                {
                    float x = (v.x * 2 - 1) * Mul.x, y = (v.y * 2 - 1) * Mul.x;
                    return new Vector4(x * .5f + .5f, y * .5f + .5f, Mathf.Sqrt(Mathf.Clamp01(1 - x * x - y * y)) * .5f + .5f, 1);
                }
                if (Hsvg != Identity) PokoPixels.ToneCorrection(ref v.x, ref v.y, ref v.z, Hsvg);
                if (Scale != 1 || Add != 0) v.x = Mathf.Clamp01(v.x * Scale + Add);
                return Vector4.Scale(v, Mul);
            }
        }

        /// <summary>One finished material: its members, what is painted for each of them and the values it gets.</summary>
        sealed class Blend
        {
            public List<Item> Members;
            public readonly Dictionary<string, Dictionary<Item, Recipe>> Content = new Dictionary<string, Dictionary<Item, Recipe>>();
            public readonly Dictionary<string, object> Values = new Dictionary<string, object>();
        }

        /// <summary>Materials of one page whose content is the same where they overlap, so they can share the space.</summary>
        sealed class Unit
        {
            public Item Page; public int W, H;
            public readonly List<Item> Items = new List<Item>();
            public readonly Dictionary<string, Recipe> Content = new Dictionary<string, Recipe>();
            public List<Cluster> Clusters;
            /// <summary>Smallest and largest visible value of every texture in every small cell.</summary>
            public readonly Dictionary<Texture2D, (Color32[] least, Color32[] most)> Limits = new Dictionary<Texture2D, (Color32[], Color32[])>();
            public Texture2D[] Textures => Content.Values.Select(r => r.Tex).Where(t => t).Distinct().ToArray();
            public int CellCount => Clusters.Where(c => c.SameAs == null).Sum(c => c.Shape != null ? c.Shape.Count : c.Flat ? 1 : c.Cells.Count);
        }

        /// <summary>A connected area of a texture that moves as one piece.</summary>
        sealed class Cluster
        {
            public Unit Unit;
            public List<Vector2Int> Cells = new List<Vector2Int>();                 // small cells of the page
            public readonly HashSet<Vector2Int> Edge = new HashSet<Vector2Int>();   // cells outside of the page that hold nothing but padding
            public bool Tight;                                                      // has no padding at the border of the page
            public bool CrossU, CrossV;                                             // goes on behind the border, where the texture repeats
            public bool Flat; public Cluster SameAs;                // one color everywhere: a single cell is enough
            public Dictionary<Texture2D, Color32> Colors;
            public Vector2 UvMin = Vector2.one * float.MaxValue, UvMax = Vector2.one * float.MinValue;
            /// <summary>Width and height it gets compared with the page (see <see cref="PokoStep"/>), because nothing more can be seen.</summary>
            public Vector2Int Step;
            public Shape Shape; public Vector2Int Place;
            public readonly Dictionary<(Vector2Int, int), Shape> Shapes = new Dictionary<(Vector2Int, int), Shape>();
            public readonly Dictionary<Texture2D, int[]> Tiles = new Dictionary<Texture2D, int[]>();
            public readonly Dictionary<(Texture2D, TextureFormat, bool), Fit> Fits = new Dictionary<(Texture2D, TextureFormat, bool), Fit>();
        }

        /// <summary>The sizes on a sheet in which a part of a texture still looks the same. What nobody asked for is not measured.</summary>
        sealed class Fit
        {
            const int Ways = PokoStep.Count * 2;
            public static readonly Fit Any = new Fit(null);
            readonly Func<int, int, bool, bool?> _ask;
            readonly sbyte[] _known;

            /// <param name="ask">Null when the texture would have to be measured first and that is not wanted (the last value is false).</param>
            public Fit(Func<int, int, bool, bool?> ask) { _ask = ask; _known = ask == null ? null : new sbyte[Ways * Ways]; }

            /// <summary>The step of a part and that of its sheet as one number. Two uneven steps make it a little larger than their sum.</summary>
            public static int Way(int part, int sheet) => (part + sheet) * 2 + (part & sheet & 1);
            public static float Of(int way) => PokoStep.Of(way >> 1) * ((way & 1) == 0 ? 1 : 1.125f);

            public bool At(int x, int y) => Know(x, y, true) > 0;

            /// <summary>One when it looks the same, minus one when it does not, and zero when nobody has measured it yet.</summary>
            public int Know(int x, int y, bool measure)
            {
                if (_known == null) return 1;
                if (x >= Ways || y >= Ways) return -1;
                var k = _known[x * Ways + y];
                if (k == 0 && _ask(x, y, measure) is bool fits) _known[x * Ways + y] = k = (sbyte)(fits ? 1 : -1);
                return k;
            }
        }

        /// <summary>The cells a cluster takes on the sheets, as rows of bits.</summary>
        sealed class Shape
        {
            public readonly Vector2Int Min, Size; public readonly int Words; public readonly ulong[] Bits;
            public int Count;
            Vector2Int[] _cells;

            public Shape(Vector2Int min, Vector2Int size) { Min = min; Size = size; Words = (size.x + 63) / 64; Bits = new ulong[size.y * Words]; }

            public void Add(int x, int y)
            {
                x -= Min.x; y -= Min.y;
                var bit = 1UL << (x & 63);
                if ((Bits[y * Words + (x >> 6)] & bit) != 0) return;
                Bits[y * Words + (x >> 6)] |= bit;
                Count++;
            }

            public Vector2Int[] Cells
            {
                get
                {
                    if (_cells != null) return _cells;
                    var l = new List<Vector2Int>(Count);
                    for (var y = 0; y < Size.y; y++) for (var x = 0; x < Size.x; x++) if ((Bits[y * Words + (x >> 6)] >> (x & 63) & 1) != 0) l.Add(new Vector2Int(x + Min.x, y + Min.y));
                    return _cells = l.ToArray();
                }
            }
        }

        /// <summary>A format for a sheet. A plain one has no colors, only values.</summary>
        sealed class Kind { public TextureFormat Format; public float Bits; public bool Plain; }

        sealed class Sheet
        {
            /// <summary>Formats that are possible. The first ones can take over blocks as they are, the later ones are better for everything that is compressed again.</summary>
            public readonly List<Kind> Kinds = new List<Kind>();
            public Kind Kind;
            /// <summary>The content is in colors, not in plain values.</summary>
            public bool Colors;
            public readonly List<string> Props = new List<string>();
            public readonly Dictionary<Unit, Recipe> Content = new Dictionary<Unit, Recipe>();
            /// <summary>Width and height compared with the layout (see <see cref="PokoStep"/>).</summary>
            public Vector2Int Step;
            public bool Normal, Alpha, OnlyRed = true, Tiled = true;
            /// <summary>The shader lets it repeat, whatever is set.</summary>
            public bool Repeats;
            public bool Srgb => Colors && !Kind.Plain;
            public TextureFormat Format => Kind.Format;
            public float Bits => Kind.Bits;
            public Recipe Neutral;
            public HashSet<Unit> Needs = new HashSet<Unit>();
            public int Rows;                                        // used height in cells, less than the layout when the rest is neutral
            public Texture2D Result;
        }

        sealed class Plan
        {
            public string Name;
            public List<Item> Pages;
            public List<Blend> Blends = new List<Blend>();
            public List<Unit> Units = new List<Unit>();
            public List<Sheet> Sheets = new List<Sheet>();
            public int W, H, Cell = Fine;                           // size of the layout in cells, size of a cell in pixels
            public long Before, After;
            /// <summary>What the same textures needed before anything was changed.</summary>
            public long Original;
            public int Saved;
            public bool Accepted;
            /// <summary>The main sheet has to repeat for the sake of textures beside it (see <see cref="Item.Repeats"/>).</summary>
            public bool Repeats => Units.Any(u => u.Items.Any(i => i.Repeats));
            public Dictionary<Item, long> Freed = new Dictionary<Item, long>();
            /// <summary>Textures that nothing uses any more afterwards.</summary>
            public readonly List<Texture2D> FreedTextures = new List<Texture2D>();
            public bool Painted => Blends.Any(b => b.Members.Count > 1);
            public IEnumerable<Cluster> Parts => Units.SelectMany(u => u.Clusters).Where(c => c.SameAs == null);

            /// <summary>Bytes a page adds, compared with what it frees.</summary>
            public double Cost(Item page)
            {
                var cells = Units.Where(u => u.Page == page).Sum(u => u.CellCount);
                return After * (double)cells / Math.Max(1, Units.Sum(u => u.CellCount)) - (Freed.TryGetValue(page, out var f) ? f : 0);
            }

            /// <summary>Why the parts did not fit, or null.</summary>
            public string Problem;
            /// <summary>Pages that would look different next to the others in every size.</summary>
            public readonly HashSet<Item> Misfits = new HashSet<Item>();

            /// <summary>Size of a cell in pixels on a sheet.</summary>
            public Vector2Int On(Sheet s) => new Vector2Int(PokoStep.Size(Cell, s.Step.x), PokoStep.Size(Cell, s.Step.y));

            public string Describe() => $"{Pages.Count} pages, {Blends.Count} materials, " + (Problem ?? $"{W * Cell}x{H * Cell} in cells of {Cell}, {Before / 1048576f:0.0} -> {After / 1048576f:0.0} MB, saves {Saved} slots") +
                "\n      parts: " + string.Join(", ", Parts.GroupBy(c => c.Flat ? "one color" : c.Step == Vector2Int.zero ? "full size" : $"{PokoStep.Name(c.Step.x)} x {PokoStep.Name(c.Step.y)}").OrderByDescending(g => g.Sum(c => c.Shape?.Count ?? 0)).Select(g => $"{g.Count()} {g.Key} ({g.Sum(c => c.Shape?.Count ?? 0)} cells)")) +
                string.Concat(Sheets.Select(s => $"\n      {string.Join("+", s.Props)}: {W * On(s).x}x{s.Rows * On(s).y}, rows {s.Rows}/{H}, {s.Format}"));
        }

        static Vector4 Read(Color32 c, bool srgb, bool normal)
        {
            var v = srgb ? new Vector4(PokoPixels.ToLinear(c.r), PokoPixels.ToLinear(c.g), PokoPixels.ToLinear(c.b), c.a / 255f) : new Vector4(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
            if (normal) v.x *= v.w;                                 // DXT5nm keeps X in alpha
            return v;
        }

        // ---------------------------------------------------------------- materials

        static bool On(Item i, string toggle) => i.M.GetFloat(toggle) != 0;
        static bool Active(Item i, string property) => i.M.HasProperty(property) && !i.S.HasNoEffect(i.M, property, i.Animated);

        static Vector4 Default(Material m, string property)
        {
            switch (m.shader.GetPropertyTextureDefaultName(m.shader.FindPropertyIndex(property)))
            {
                case "black": return Vector4.zero;
                case "gray": case "grey": return new Vector4(.2140f, .2140f, .2140f, .5f);
                case "bump": return new Vector4(.5f, .5f, 1, 1);
                default: return Vector4.one;
            }
        }

        static Vector4 Linear(Color c) { var l = c.linear; return new Vector4(l.r, l.g, l.b, c.a); }

        static Blend Mix(List<Item> members)
        {
            var b = new Blend { Members = members };
            var s = members[0].S;
            var common = members[0].Sheets.Keys.Where(k => members.All(m => m.Sheets.ContainsKey(k))).ToArray();
            var paint = new Dictionary<string, List<PokoShader.Factor>>();
            foreach (var f in s.Factors)
            {
                if (members.Count < 2 || !common.Contains(f.Sheet) || !members[0].M.HasProperty(f.Value)) continue;
                var active = members.Where(m => Active(m, f.Value)).ToArray();
                if (active.Length < 2 || active.All(m => SameValue(m.M, active[0].M, f.Value))) continue;
                if (!paint.TryGetValue(f.Sheet, out var l)) paint[f.Sheet] = l = new List<PokoShader.Factor>();
                l.Add(f);
            }
            // the tint is applied after the color correction, and scale and offset of a mask belong together: paint both or none
            foreach (var kv in paint)
                foreach (var f in s.Factors.Where(f => f.Sheet == kv.Key && !kv.Value.Contains(f) && members[0].M.HasProperty(f.Value)).ToArray())
                    if (f.Channels == "tone" && kv.Value.Any(x => x.Channels == "rgba") || (f.Channels == "scale" || f.Channels == "add") && kv.Value.Any(x => x.Channels == "scale" || x.Channels == "add")) kv.Value.Add(f);

            var hidden = s.Features.Where(f => members[0].M.HasProperty(f.Toggle) && members.Select(m => On(m, f.Toggle)).Distinct().Count() > 1).ToArray();
            foreach (var f in hidden) b.Values[f.Toggle] = 1f;

            foreach (var name in common)
            {
                paint.TryGetValue(name, out var factors);
                var off = hidden.Where(f => f.Off.Any(o => o.sheet == name)).ToArray();
                if (factors == null && off.Length == 0 && !members.Any(m => m.Tex.ContainsKey(name))) continue;
                var normal = members[0].Sheets[name].Normal;
                var content = new Dictionary<Item, Recipe>();
                foreach (var m in members)
                {
                    if (off.Any(f => !On(m, f.Toggle))) { content[m] = new Recipe { Normal = normal, Const = normal ? new Vector4(.5f, .5f, 1, 1) : Vector4.zero }; continue; }
                    if (!Active(m, name) && factors == null) continue;
                    var r = new Recipe { Normal = normal, Tex = m.Tex.TryGetValue(name, out var t) ? t : null, Const = Default(m.M, name) };
                    foreach (var f in factors ?? new List<PokoShader.Factor>()) if (Active(m, f.Value)) Factor(b, members, m, f, r);
                    content[m] = r;
                }
                b.Content[name] = content;
            }
            return b;
        }

        static bool SameValue(Material a, Material b, string n)
        {
            var i = a.shader.FindPropertyIndex(n);
            switch (a.shader.GetPropertyType(i))
            {
                case UnityEngine.Rendering.ShaderPropertyType.Color: return a.GetColor(n) == b.GetColor(n);
                case UnityEngine.Rendering.ShaderPropertyType.Vector: return a.GetVector(n) == b.GetVector(n);
                default: return a.GetFloat(n) == b.GetFloat(n);
            }
        }

        /// <summary>Splits a value into one that all members share (the largest) and a factor that is painted.</summary>
        static void Factor(Blend b, List<Item> members, Item m, PokoShader.Factor f, Recipe r)
        {
            var active = members.Where(x => Active(x, f.Value)).ToArray();
            if (f.Channels == "tone") { r.Hsvg = m.M.GetVector(f.Value); b.Values[f.Value] = Recipe.Identity; return; }
            if (f.Channels == "scale") { r.Scale = m.M.GetFloat(f.Value); b.Values[f.Value] = 1f; return; }
            if (f.Channels == "add") { r.Add = m.M.GetFloat(f.Value); b.Values[f.Value] = 0f; return; }
            if (f.Channels == "rgba")
            {
                var max = active.Select(x => x.M.GetColor(f.Value)).Aggregate((x, y) => new Color(Mathf.Max(x.r, y.r), Mathf.Max(x.g, y.g), Mathf.Max(x.b, y.b), Mathf.Max(x.a, y.a)));
                if (f.Value == "_Color") max = new Color(Mathf.Max(1, max.r), Mathf.Max(1, max.g), Mathf.Max(1, max.b), Mathf.Max(1, max.a));
                b.Values[f.Value] = max;
                Vector4 own = Linear(m.M.GetColor(f.Value)), all = Linear(max);
                for (var c = 0; c < 4; c++) r.Mul[c] = all[c] == 0 ? 1 : own[c] / all[c];
                return;
            }
            var most = active.Max(x => Mathf.Abs(x.M.GetFloat(f.Value)));
            b.Values[f.Value] = most;
            var ratio = most == 0 ? 1 : m.M.GetFloat(f.Value) / most;
            if (f.Channels == "n") { r.Mul.x = ratio; return; }
            for (var c = 0; c < 4; c++) if (f.Channels.IndexOf("rgba"[c]) >= 0) r.Mul[c] *= ratio;
        }

        // ---------------------------------------------------------------- plan

        Plan Make(List<Item> pages)
        {
            var plan = new Plan { Pages = pages };
            var inside = new HashSet<Item>(pages);
            var items = _items.Where(i => i.Why == null && inside.Contains(i.Page)).ToList();
            foreach (var g in items.GroupBy(i => i.Class)) plan.Blends.Add(Mix(g.ToList()));
            plan.Saved = plan.Blends.Sum(b => b.Members.Count - 1);
            var alone = plan.Saved == 0;
            // nothing to join: only worth it when a sheet with the used parts needs much less memory
            if (alone && pages.Count > 1) { foreach (var p in pages.Skip(1).ToArray()) pages.Remove(p); return Make(pages); }
            if (alone && !_o.Options.PackTextures) return null;
            plan.Name = items[0].Uses[0].R.name;

            foreach (var page in pages)
            {
                var own = items.Where(i => i.Page == page).ToArray();
                int w = own.Max(i => i.W), h = own.Max(i => i.H);
                var units = new List<Unit>();
                foreach (var i in own)
                {
                    var blend = plan.Blends.First(b => b.Members.Contains(i));
                    var content = blend.Content.Where(c => c.Value.ContainsKey(i)).ToDictionary(c => c.Key, c => c.Value[i]);
                    var unit = units.FirstOrDefault(u => content.All(c => !u.Content.TryGetValue(c.Key, out var r) || r.Key == c.Value.Key));
                    if (unit == null) units.Add(unit = new Unit { Page = page, W = w, H = h });
                    unit.Items.Add(i); i.Unit = unit;
                    foreach (var c in content) unit.Content[c.Key] = c.Value;
                }
                plan.Units.AddRange(units);
            }
            Measure(plan, items);
            if (alone && plan.Before < 1 << 19) return null;
            using (_o.Report.Time("areas"))
            {
                Parallel.ForEach(plan.Units, Rasterize);
                foreach (var u in plan.Units) FindFlat(u);
            }
            Sheets(plan);
            // a sheet is smoothed as a whole, so pixel art can not share one with textures that are smooth
            foreach (var s in plan.Sheets)
            {
                var pixels = s.Content.Where(c => c.Value.Tex && c.Value.Tex.filterMode == FilterMode.Point).ToArray();
                if (pixels.Length < s.Content.Count(c => c.Value.Tex)) foreach (var c in pixels) plan.Misfits.Add(c.Key.Page);
            }
            if (plan.Misfits.Count > 0)
            {
                plan.Problem = "textures with and without smoothing: " + string.Join(", ", plan.Misfits.Select(i => i.M.name));
                plan.After = long.MaxValue / 4;
                return plan;
            }
            if (!Try(plan, alone) && !alone && Trim(plan)) Try(plan, false);
            return plan;
        }

        bool Try(Plan plan, bool alone)
        {
            // small cells waste less space, large ones allow smaller sheets for the textures without detail
            var best = long.MaxValue; Action take = null;
            for (var grid = 0; grid < 2; grid++)
            {
                if (grid > 0 && best < long.MaxValue) take = Keep(plan);
                bool ok;
                using (_o.Report.Time("sizes")) ok = Choose(plan, grid);
                if (ok) using (_o.Report.Time("layout")) if (Layout(plan) && plan.After < best) { best = plan.After; take = null; }
            }
            if (best == long.MaxValue) { plan.After = long.MaxValue / 4; return false; }
            take?.Invoke();
            plan.Misfits.Clear();
            foreach (var s in plan.Sheets) Refine(s);
            return plan.Accepted = alone ? plan.After <= plan.Before * .8 && plan.Before - plan.After >= 1 << 18 : IsWorthIt(plan.Before, plan.Original, plan.Saved, plan.After);
        }

        /// <summary>
        /// A material slot less is worth a little of the memory that was saved, but never more than there was at the start.
        /// Materials with nothing but plain colors start with no memory at all, so a small sheet is always allowed.
        /// </summary>
        internal static bool IsWorthIt(long before, long original, int saved, long after) => after <= Math.Min(before * 1.03 + saved * SlotWorth, Math.Max(original, 1 << 16));

        /// <summary>Remembers the sizes and places of this moment. The result brings them back.</summary>
        static Action Keep(Plan plan)
        {
            var sheets = plan.Sheets.Select(s => (s, s.Step, s.Kind, s.Rows)).ToArray();
            var parts = plan.Parts.Select(c => (c, c.Step, c.Shape, c.Place)).ToArray();
            int cell = plan.Cell, w = plan.W, h = plan.H; var after = plan.After;
            return () =>
            {
                foreach (var (s, step, kind, rows) in sheets) { s.Step = step; s.Kind = kind; s.Rows = rows; }
                foreach (var (c, step, shape, place) in parts) { c.Step = step; c.Shape = shape; c.Place = place; }
                plan.Cell = cell; plan.W = w; plan.H = h; plan.After = after; plan.Problem = null;
            };
        }

        /// <summary>
        /// A page that is used up to its border gets a ring of padding around it, and two of those would not fit next to each other.
        /// When space is short the ring is left out, and the UVs stay a little away from the border instead (see <see cref="Transform"/>).
        /// </summary>
        static bool Trim(Plan plan)
        {
            var any = false;
            if (plan.Repeats) return false;
            foreach (var c in plan.Units.SelectMany(u => u.Clusters).Where(c => c.Edge.Count > 0 && !c.Flat))
            {
                // a part that goes on behind the border needs its ring
                int nx = Cells(c.Unit.W), ny = Cells(c.Unit.H);
                if (c.Cells.Any(p => (p.x < 0 || p.y < 0 || p.x >= nx || p.y >= ny) && !c.Edge.Contains(p))) continue;
                c.Cells.RemoveAll(c.Edge.Contains);
                c.Edge.Clear();
                c.Tight = true;
                c.Shapes.Clear();
                any = true;
            }
            return any;
        }

        /// <summary>Pixels between the UVs and the border of an area without padding. A sheet that repeats shows its other side within half a pixel of its own.</summary>
        static Vector2 Margin(Plan plan)
        {
            var m = new Vector2(2, 2);
            foreach (var s in plan.Sheets.Where(s => s.Repeats)) m = Vector2.Max(m, new Vector2(plan.Cell * .5f / plan.On(s).x, plan.Cell * .5f / plan.On(s).y));
            return m;
        }
        static int Cells(int px) => (px + Fine - 1) / Fine;
        static int Wrap(int v, int n) => (v % n + n) % n;

        /// <summary>Memory that is free afterwards. A texture that something else still uses does not count.</summary>
        void Measure(Plan plan, List<Item> items)
        {
            var mine = items.ToDictionary(i => i.M);
            foreach (var t in items.SelectMany(i => i.Tex.Values).Distinct())
            {
                if (!_users[t].All(m => mine.TryGetValue(m, out var i) && m.GetTexturePropertyNames().All(n => !m.HasProperty(n) || m.GetTexture(n) != t || !Active(i, n) || i.Tex.ContainsKey(n)))) continue;
                var bytes = _o.Detail.Bytes(t);
                plan.Before += bytes;
                plan.Original += PokoPixels.Bytes(t);
                plan.FreedTextures.Add(t);
                var page = items.First(i => i.Tex.ContainsValue(t)).Page;
                plan.Freed[page] = (plan.Freed.TryGetValue(page, out var f) ? f : 0) + bytes;
            }
        }

        // ---------------------------------------------------------------- used areas

        static void Rasterize(Unit u)
        {
            int nx = Cells(u.W), ny = Cells(u.H), gw = nx * 2 + 4, gh = ny * 2 + 4;
            var owner = new int[gw * gh];
            for (var i = 0; i < owner.Length; i++) owner[i] = -1;
            var needed = new bool[gw * gh];
            var islands = new List<Island>();
            float pad = Padding(u);
            int Find(int i) { while (islands[i].Up != i) { islands[i].Up = islands[islands[i].Up].Up; i = islands[i].Up; } return i; }
            var size = new Vector2(u.W, u.H);
            foreach (var item in u.Items)
                foreach (var use in item.Uses)
                {
                    var from = islands.Count;
                    foreach (var i in use.Islands) { i.Up = islands.Count; islands.Add(i); }
                    // which cells a triangle touches is found on all cores, and then they are joined in the order of the triangles
                    const int pack = 3 * 2048;
                    var found = new List<(int g, int id, bool needed)>[(use.Triangles.Length + pack - 1) / pack];
                    Parallel.For(0, found.Length, n =>
                    {
                        var cells = found[n] = new List<(int, int, bool)>(4096);
                        for (int t = n * pack, end = Math.Min(use.Triangles.Length, t + pack); t < end; t += 3)
                        {
                            var id = from + use.Island[use.Triangles[t]];
                            var shift = islands[id].Shift;
                            Vector2 Point(int v) => Vector2.Scale(new Vector2(use.Uv[v].x * item.St.x + item.St.z, use.Uv[v].y * item.St.y + item.St.w) - shift, size);
                            Vector2 a = Point(use.Triangles[t]), b = Point(use.Triangles[t + 1]), c = Point(use.Triangles[t + 2]);
                            var min = Vector2.Min(a, Vector2.Min(b, c)) - Vector2.one * pad; var max = Vector2.Max(a, Vector2.Max(b, c)) + Vector2.one * pad;
                            int x0 = Mathf.Max(-1, Mathf.FloorToInt(min.x / Fine)), x1 = Mathf.Min(gw - 2, Mathf.FloorToInt(max.x / Fine)), y0 = Mathf.Max(-1, Mathf.FloorToInt(min.y / Fine)), y1 = Mathf.Min(gh - 2, Mathf.FloorToInt(max.y / Fine));
                            for (var y = y0; y <= y1; y++)
                                for (var x = x0; x <= x1; x++)
                                {
                                    var center = new Vector2((x + .5f) * Fine, (y + .5f) * Fine);
                                    if ((x0 != x1 || y0 != y1) && !PokoSurface.Touches(a, b, c, center, Fine * .5f + pad)) continue;
                                    cells.Add(((y + 1) * gw + x + 1, id, (x < 0 || y < 0 || x >= nx || y >= ny) && PokoSurface.Touches(a, b, c, center, Fine * .5f - .5f)));
                                }
                        }
                    });
                    foreach (var cells in found)
                        foreach (var (g, id, beside) in cells)
                        {
                            if (beside) needed[g] = true;
                            if (owner[g] < 0) owner[g] = id;
                            else if (owner[g] != id) { int p = Find(owner[g]), q = Find(id); if (p != q) islands[q].Up = p; }
                        }
                }
            u.Clusters = new List<Cluster>();
            var byRoot = new Dictionary<int, Cluster>();
            for (var g = 0; g < owner.Length; g++)
            {
                if (owner[g] < 0) continue;
                var root = Find(owner[g]);
                if (!byRoot.TryGetValue(root, out var c)) { byRoot[root] = c = new Cluster { Unit = u }; u.Clusters.Add(c); }
                var cell = new Vector2Int(g % gw - 1, g / gw - 1);
                c.Cells.Add(cell);
                bool besideU = cell.x < 0 || cell.x >= nx, besideV = cell.y < 0 || cell.y >= ny;
                if (!besideU && !besideV) continue;
                if (!needed[g]) c.Edge.Add(cell);
                else { c.CrossU |= besideU; c.CrossV |= besideV; }
            }
            for (var i = 0; i < islands.Count; i++)
            {
                if (!byRoot.TryGetValue(Find(i), out var c)) continue;
                islands[i].Cluster = c;
                c.UvMin = Vector2.Min(c.UvMin, islands[i].Min - islands[i].Shift); c.UvMax = Vector2.Max(c.UvMax, islands[i].Max - islands[i].Shift);
            }
        }

        /// <summary>Pixels of the page that are kept around every part.</summary>
        static int Padding(Unit u) => Mathf.Max(u.W, u.H) >= 1024 ? 8 : 4;

        /// <summary>The colors of the cells. A plan is made again for every page that is left out, and they stay the same.</summary>
        readonly Dictionary<(Texture2D, int, int), (Color32[] least, Color32[] most)> _limits = new Dictionary<(Texture2D, int, int), (Color32[], Color32[])>();

        /// <summary>Areas with a single color need only one cell, however large they are on the original texture.</summary>
        void FindFlat(Unit u)
        {
            int nx = Cells(u.W), ny = Cells(u.H);
            var textures = u.Textures;
            foreach (var t in textures)
            {
                if (!_limits.TryGetValue((t, u.W, u.H), out var known)) _limits[(t, u.W, u.H)] = known = _o.Detail.Limits(t, nx, ny, new Vector2((float)t.width / u.W, (float)t.height / u.H) * Fine);
                u.Limits[t] = known;
            }
            var same = new Dictionary<string, Cluster>();
            foreach (var c in u.Clusters)
            {
                var key = "";
                var colors = new Dictionary<Texture2D, Color32>();
                foreach (var t in textures)
                {
                    if (!OneColor(u.Limits[t], c, nx, ny, out var color)) { key = null; break; }
                    colors[t] = color;
                    key += $"{color.r / 3},{color.g / 3},{color.b / 3},{color.a / 3};";
                }
                if (key == null) continue;
                c.Flat = true; c.Colors = colors;
                if (same.TryGetValue(key, out var twin)) c.SameAs = twin;
                else same[key] = c;
            }
        }

        static bool OneColor((Color32[] least, Color32[] most) limits, Cluster c, int nx, int ny, out Color32 color)
        {
            Color32 lo = new Color32(255, 255, 255, 255), hi = new Color32(0, 0, 0, 0);
            foreach (var p in c.Cells)
            {
                var i = Wrap(p.y, ny) * nx + Wrap(p.x, nx);
                Color32 a = limits.least[i], b = limits.most[i];
                if (a.r > b.r || a.g > b.g || a.b > b.b || a.a > b.a) continue;     // nothing seen in this cell
                lo = new Color32(Math.Min(lo.r, a.r), Math.Min(lo.g, a.g), Math.Min(lo.b, a.b), Math.Min(lo.a, a.a));
                hi = new Color32(Math.Max(hi.r, b.r), Math.Max(hi.g, b.g), Math.Max(hi.b, b.b), Math.Max(hi.a, b.a));
                if (hi.r - lo.r > 2 || hi.g - lo.g > 2 || hi.b - lo.b > 2 || hi.a - lo.a > 2) { color = default; return false; }
            }
            if (lo.r > hi.r) { color = default; return false; }
            color = new Color32((byte)((lo.r + hi.r + 1) / 2), (byte)((lo.g + hi.g + 1) / 2), (byte)((lo.b + hi.b + 1) / 2), (byte)((lo.a + hi.a + 1) / 2));
            return true;
        }

        // ---------------------------------------------------------------- sheets

        void Sheets(Plan plan)
        {
            var info = new Dictionary<string, List<(PokoShader.Sheet sheet, Item item)>>();
            foreach (var b in plan.Blends)
                foreach (var c in b.Content)
                    foreach (var i in c.Value.Keys)
                    {
                        if (!info.TryGetValue(c.Key, out var l)) info[c.Key] = l = new List<(PokoShader.Sheet, Item)>();
                        l.Add((i.Sheets[c.Key], i));
                    }
            // a sheet can only be cut off at the top when the shader has a tiling for it and the main sheet sets the border mode
            var mainEverywhere = !plan.Repeats && plan.Blends.All(b => b.Content.ContainsKey(b.Members[0].S.MainTexture));
            foreach (var name in info.Keys.OrderBy(n => info[n][0].item.S.MainTexture == n ? 0 : 1))
            {
                var content = plan.Units.Where(u => u.Content.ContainsKey(name)).ToDictionary(u => u, u => u.Content[name]);
                var normal = info[name][0].sheet.Normal;
                var main = info[name][0].item.S.MainTexture == name;
                var tiled = !main && mainEverywhere && info[name].All(x => x.sheet.Uv != PokoShader.UvKind.Main)
                    // the outline reads the alpha mask with the tiling of its own texture on top
                    && !(name == "_OutlineTex" && info.TryGetValue("_AlphaMask", out var masks) && info[name].Any(x => masks.Any(y => y.item == x.item)));
                var sheet = plan.Sheets.FirstOrDefault(s => s.Normal == normal && s.Content.Keys.Any(content.ContainsKey) && content.All(c => !s.Content.TryGetValue(c.Key, out var r) || r.Key == c.Value.Key));
                if (sheet == null) plan.Sheets.Add(sheet = new Sheet { Normal = normal });
                foreach (var c in content) sheet.Content[c.Key] = c.Value;
                sheet.Props.Add(name);
                sheet.Repeats |= info[name].Any(x => x.item.S.SamplerOf(x.item.M, name) == null);
                sheet.Tiled &= tiled && !sheet.Repeats;
                sheet.OnlyRed &= info[name].All(x => x.sheet.Read == "r");
                sheet.Alpha |= info[name].Any(x => x.sheet.HasAlpha && x.item.S.UsesAlpha(x.item.M, name));
            }
            foreach (var s in plan.Sheets)
            {
                Format(s);
                // the plain value that covers most of the area does not need space of its own
                var plain = s.Content.Where(c => !c.Value.Tex).GroupBy(c => c.Value.Key).OrderByDescending(g => g.Sum(c => c.Key.CellCount)).FirstOrDefault();
                s.Neutral = plain?.First().Value ?? new Recipe { Normal = s.Normal, Const = s.Normal ? new Vector4(.5f, .5f, 1, 1) : Vector4.one };
                foreach (var c in s.Content) if (c.Value.Tex || c.Value.Key != s.Neutral.Key) s.Needs.Add(c.Key);
            }
        }

        void Format(Sheet s)
        {
            var used = s.Content.Values.Where(r => r.Tex).ToArray();
            s.Colors = !s.Normal && used.Length > 0 && used.Any(r => PokoPixels.IsSrgb(r.Tex));
            var blocks = used.Select(r => PokoPixels.BlockOf(r.Tex)).Distinct().ToArray();
            // what has to be compressed again looks better in the newer formats of the same size, and so does what can be made from its image file
            var painted = used.Any(r => !r.Plain) || used.Length > 0 && used.All(r => _o.Detail != null && _o.Detail.HasFile(r.Tex));
            bool dxt1 = blocks.Length == 1 && blocks[0] == PokoPixels.Block.Bc1 && !painted, dxt5 = blocks.Length == 1 && blocks[0] == PokoPixels.Block.Bc3 && !painted;
            if (s.Normal)
            {
                if (dxt5) Add(TextureFormat.DXT5, 8);
                Add(TextureFormat.BC5, 8);
            }
            else if (s.OnlyRed)
            {
                if (dxt1) Add(TextureFormat.DXT1, 4);
                Add(TextureFormat.BC4, 4, true);
            }
            else
            {
                s.Alpha = s.Alpha && (s.Content.Any(c => c.Value.Tex && (LowestAlpha(c.Key, c.Value.Tex) < 255 || c.Value.Mul.w < 1)) || s.Content.Values.Any(r => !r.Tex && r.Final(r.Const).w < 1));
                if (used.Length == 0) s.Colors = true;
                else if (!s.Alpha) Add(TextureFormat.DXT1, 4);
                // the older one keeps the alpha apart from the colors, which can be better where a limit makes an edge
                else if (s.Alpha && (dxt5 && s.Content.Values.All(r => r.Tex) || used.Any(r => _o.Detail.HasLimits(r.Tex)))) Add(TextureFormat.DXT5, 8);
                Add(TextureFormat.BC7, 8);
            }
            if (PokoPixels.Mobile)
            {
                var most = used.Length == 0 ? 8 : used.Max(r => PokoPixels.BitsPerPixel(r.Tex));
                var plain = s.Kinds.Any(k => k.Plain) && s.Kinds.Count == 1;
                s.Kinds.Clear();
                Add(most > 5.2f ? TextureFormat.ASTC_4x4 : most > 3.6f ? TextureFormat.ASTC_5x5 : TextureFormat.ASTC_6x6, most > 5.2f ? 8 : 128f / (most > 3.6f ? 25 : 36), plain);
            }
            s.Kind = s.Kinds[0];
            void Add(TextureFormat format, float bits, bool plain = false) => s.Kinds.Add(new Kind { Format = format, Bits = bits, Plain = plain });
        }

        /// <summary>The older formats are only better while most blocks can be taken over as they are. Everything that is compressed again looks better in the newer formats of the same size.</summary>
        void Refine(Sheet s)
        {
            var newer = s.Kinds.Skip(s.Kinds.IndexOf(s.Kind) + 1).FirstOrDefault(k => k.Bits == s.Bits);
            if (newer == null) return;
            long all = 0, exact = 0;
            foreach (var kv in s.Content)
                foreach (var c in kv.Key.Clusters.Where(c => c.SameAs == null && !c.Flat))
                {
                    all += c.Shape.Count;
                    if (!kv.Value.Tex) continue;
                    if (!FitOf(c, s, kv.Value, newer).At(Fit.Way(c.Step.x, s.Step.x), Fit.Way(c.Step.y, s.Step.y))) return;
                    if (SourceSize(s, c) == new Vector2Int(kv.Value.Tex.width, kv.Value.Tex.height)) exact += c.Shape.Count;
                }
            if (exact * 2 < all) s.Kind = newer;
        }

        /// <summary>Lowest alpha that can be seen of a texture.</summary>
        static int LowestAlpha(Unit u, Texture2D t)
        {
            if (PokoPixels.BlockOf(t) == PokoPixels.Block.Bc1) return 255;
            int nx = Cells(u.W), ny = Cells(u.H), a = 255;
            foreach (var c in u.Clusters) foreach (var p in c.Cells) a = Math.Min(a, u.Limits[t].least[Wrap(p.y, ny) * nx + Wrap(p.x, nx)].a);
            return a;
        }

        // ---------------------------------------------------------------- sizes


        /// <summary>Squares of 16 pixels of a texture that belong to a part.</summary>
        /// <param name="w">Size of the texture, which can not be asked for on another thread.</param>
        static int[] TilesOf(Cluster c, Texture2D t, int w, int h)
        {
            if (c.Tiles.TryGetValue(t, out var known)) return known;
            const int tile = PokoGraphics.Tile;
            int columns = (w + tile - 1) / tile, rows = (h + tile - 1) / tile;
            float sx = (float)w / c.Unit.W * Fine / tile, sy = (float)h / c.Unit.H * Fine / tile;
            var set = new HashSet<int>();
            foreach (var p in c.Cells)
            {
                if (c.Edge.Contains(p)) continue;
                int x0 = Mathf.FloorToInt(p.x * sx + 1e-4f), x1 = Mathf.Max(x0, Mathf.CeilToInt((p.x + 1) * sx - 1e-4f) - 1), y0 = Mathf.FloorToInt(p.y * sy + 1e-4f), y1 = Mathf.Max(y0, Mathf.CeilToInt((p.y + 1) * sy - 1e-4f) - 1);
                for (var y = y0; y <= y1; y++) for (var x = x0; x <= x1; x++) set.Add(Wrap(y, rows) * columns + Wrap(x, columns));
            }
            return c.Tiles[t] = set.ToArray();
        }

        /// <summary>The sizes in which a part of a texture still looks the same in this format, compared with the whole page.</summary>
        Fit FitOf(Cluster c, Sheet s, Recipe r, Kind kind)
        {
            var t = r.Tex;
            if (!t || c.Flat) return Fit.Any;
            var format = kind.Format;
            var again = !Exactly(s, r, kind);
            if (c.Fits.TryGetValue((t, format, again), out var known)) return known;
            const int n = PokoStep.Count;
            var unit = c.Unit;
            var parts = unit.Clusters.Where(p => p.SameAs == null && !p.Flat).ToArray();
            int columns = t.width, rows = t.height;
            var tiles = new int[parts.Length][];
            Parallel.For(0, parts.Length, p => tiles[p] = TilesOf(parts[p], t, columns, rows));
            var smaller = _o.Detail.Sizes(t, tiles, format, again);
            // a texture can be smaller than the page, then the first steps make it larger
            var larger = new Dictionary<(int, int), bool[]>();
            for (var p = 0; p < parts.Length; p++)
            {
                var part = p;
                parts[p].Fits[(t, format, again)] = new Fit((x, y, measure) =>
                {
                    float w = unit.W * Fit.Of(x), h = unit.H * Fit.Of(y);
                    int a = PokoStep.For(w / t.width), b = PokoStep.For(h / t.height);
                    if (a >= n || b >= n || !smaller[part][a * n + b]) return false;
                    var size = (Math.Max(t.width, Mathf.RoundToInt(w)), Math.Max(t.height, Mathf.RoundToInt(h)));
                    if (size == (t.width, t.height)) return true;
                    if (!larger.TryGetValue(size, out var ok)) if (!measure) return null; else larger[size] = ok = _o.Detail.Larger(t, tiles, size.Item1, size.Item2, format, again);
                    return ok[part];
                });
            }
            return c.Fits[(t, format, again)];
        }

        static readonly bool[] Every = Enumerable.Repeat(true, PokoStep.Count * PokoStep.Count).ToArray();

        /// <summary>The cells a part needs in this size.</summary>
        static Shape ShapeOf(Cluster c, Vector2Int step, int grid)
        {
            if (c.Flat) return Dot;
            return c.Shapes.TryGetValue((step, grid), out var shape) ? shape : c.Shapes[(step, grid)] = Cover(c, step, grid);
        }

        static Shape Cover(Cluster c, Vector2Int step, int grid)
        {
            float fx = PokoStep.Of(step.x) / (1 << grid), fy = PokoStep.Of(step.y) / (1 << grid);
            // the padding shrinks as well, so a very small version gets one cell more
            int gx = Padding(c.Unit) * PokoStep.Of(step.x) >= 3 ? 0 : 1, gy = Padding(c.Unit) * PokoStep.Of(step.y) >= 3 ? 0 : 1;
            int X0(int x) => Mathf.FloorToInt((x - gx) * fx + 1e-4f); int X1(int x) => Mathf.CeilToInt((x + 1 + gx) * fx - 1e-4f) - 1;
            int Y0(int y) => Mathf.FloorToInt((y - gy) * fy + 1e-4f); int Y1(int y) => Mathf.CeilToInt((y + 1 + gy) * fy - 1e-4f) - 1;
            Vector2Int min = c.Cells[0], max = min;
            foreach (var p in c.Cells) { min = Vector2Int.Min(min, p); max = Vector2Int.Max(max, p); }
            var from = new Vector2Int(X0(min.x), Y0(min.y));
            var shape = new Shape(from, new Vector2Int(X1(max.x), Y1(max.y)) - from + Vector2Int.one);
            foreach (var p in c.Cells)
                for (int y = Y0(p.y), y1 = Y1(p.y); y <= y1; y++)
                    for (int x = X0(p.x), x1 = X1(p.x); x <= x1; x++) shape.Add(x, y);
            return shape;
        }

        static readonly Shape Dot = MakeDot();
        static Shape MakeDot() { var s = new Shape(Vector2Int.zero, Vector2Int.one); s.Add(0, 0); return s; }

        static Vector2Int[] Pairs(IEnumerable<int> steps)
        {
            var all = steps.ToArray();
            return all.SelectMany(x => all.Where(y => PokoStep.Even(x, y)).Select(y => new Vector2Int(x, y))).ToArray();
        }

        /// <summary>
        /// Chooses the size and the format of every sheet together with the size of every part. All textures of a part move with the same UV, so a part is as
        /// large as its finest texture needs it. A sheet without fine detail gets smaller as a whole, and one with many colors can be smaller in a better format.
        /// </summary>
        /// <returns>False when a part does not look the same in any of the possible sizes. <see cref="Plan.Misfits"/> has the pages it comes from.</returns>
        bool Choose(Plan plan, int grid)
        {
            const int n = PokoStep.Count;
            plan.Cell = Fine << grid;
            var parts = plan.Parts.ToArray();
            var sheets = plan.Sheets;
            // a cell keeps whole blocks of four pixels on every sheet, so neighbours never share a block
            Vector2Int[] scales = Pairs(Enumerable.Range(0, 8)), ofSheet = Pairs(Enumerable.Range(0, 7).Where(k => PokoStep.Size(plan.Cell, k) is int px && px >= 4 && px % 4 == 0));
            var fits = sheets.Select(s => s.Kinds.Select(k => parts.Select(c => s.Content.TryGetValue(c.Unit, out var r) ? FitOf(c, s, r, k) : Fit.Any).ToArray()).ToArray()).ToArray();
            var sizes = fits.Select(f => f[0]).ToArray();
            void Pick(int s, Kind kind) { sheets[s].Kind = kind; sizes[s] = fits[s][sheets[s].Kinds.IndexOf(kind)]; }
            var counts = sheets.Select(s => parts.Select(c => !s.Tiled || s.Needs.Contains(c.Unit)).ToArray()).ToArray();
            // the page has to have a whole number of pixels in every size
            var whole = parts.SelectMany(c => new[] { c.Unit.W, c.Unit.H }).Distinct().ToDictionary(w => w, w => Enumerable.Range(0, n * n).Select(i => PokoStep.Size(PokoStep.Size(w, i / n), i % n) > 0).ToArray());
            bool[][] wholeU = parts.Select(c => c.Flat ? Every : whole[c.Unit.W]).ToArray(), wholeV = parts.Select(c => c.Flat ? Every : whole[c.Unit.H]).ToArray();
            // the shapes only depend on the part, so they can be made on all cores
            var todo = parts.Where(c => !c.Flat).SelectMany(c => scales.Where(k => !c.Shapes.ContainsKey((k, grid))).Select(k => (c, k))).ToArray();
            var shapes = new Shape[todo.Length];
            Parallel.For(0, todo.Length, i => shapes[i] = Cover(todo[i].c, todo[i].k, grid));
            for (var i = 0; i < todo.Length; i++) todo[i].c.Shapes[(todo[i].k, grid)] = shapes[i];
            // the smallest shape comes first, and of equal ones the finest
            var order = parts.Select(c => c.Flat ? new[] { (step: Vector2Int.zero, cells: 1) } : scales.Select(k => (step: k, cells: ShapeOf(c, k, grid).Count)).OrderBy(k => k.cells).ThenBy(k => k.step.x + k.step.y).ThenBy(k => Math.Abs(k.step.x - k.step.y)).ToArray()).ToArray();
            var guessed = false;
            // the smallest size in which every sheet looks right, or the one with the fewest that do not
            // to measure takes longer than everything else here, so it only happens when the answer still can change something
            int Best(int p, bool measure, out int wrong)
            {
                var best = -1; wrong = sheets.Count + 1;
                for (var k = 0; k < order[p].Length && wrong > 0; k++)
                {
                    var step = order[p][k].step;
                    int bad = 0, open = 0;
                    for (var s = 0; s < sheets.Count && bad < wrong; s++)
                    {
                        var at = sheets[s].Step;
                        if (!wholeU[p][step.x * n + at.x] || !wholeV[p][step.y * n + at.y]) { bad = int.MaxValue; break; }
                        var know = sizes[s][p].Know(Fit.Way(step.x, at.x), Fit.Way(step.y, at.y), false);
                        if (know < 0) bad++; else if (know == 0) open++;
                    }
                    if (open > 0 && bad < wrong)
                    {
                        guessed = true;
                        if (measure)
                        {
                            bad = 0;
                            for (var s = 0; s < sheets.Count && bad < wrong; s++) if (!sizes[s][p].At(Fit.Way(step.x, sheets[s].Step.x), Fit.Way(step.y, sheets[s].Step.y))) bad++;
                        }
                    }
                    if (bad < wrong) { wrong = bad; best = k; }
                }
                return best;
            }
            // everything that has not been measured counts as good first. When that already is no better than the limit nothing has to be measured
            double Cost(double limit)
            {
                guessed = false;
                var least = Sum(limit, false);
                return guessed && least < limit ? Sum(limit, true) : least;
            }
            double Sum(double limit, bool measure)
            {
                double sum = 0;
                for (var p = 0; p < parts.Length && sum < limit; p++)
                {
                    var k = Best(p, measure, out var wrong);
                    if (k < 0) return double.MaxValue;
                    double weight = 0;
                    for (var s = 0; s < sheets.Count; s++) if (counts[s][p]) weight += sheets[s].Bits * PokoStep.Of(sheets[s].Step.x) * PokoStep.Of(sheets[s].Step.y);
                    sum += order[p][k].cells * weight + wrong * 1e12;
                }
                return sum;
            }
            for (var s = 0; s < sheets.Count; s++) { sheets[s].Step = Vector2Int.zero; Pick(s, sheets[s].Kinds[0]); }
            var cost = Cost(double.MaxValue);
            for (var again = true; again;)
            {
                again = false;
                for (var s = 0; s < sheets.Count; s++)
                {
                    var best = (step: sheets[s].Step, kind: sheets[s].Kind);
                    foreach (var kind in sheets[s].Kinds)
                    {
                        Pick(s, kind);
                        foreach (var h in ofSheet)
                        {
                            sheets[s].Step = h;
                            var c = Cost(cost * .9999);
                            if (c < cost * .9999) { cost = c; best = (h, kind); again = true; }
                        }
                    }
                    sheets[s].Step = best.step;
                    Pick(s, best.kind);
                }
            }
            plan.Misfits.Clear();
            for (var p = 0; p < parts.Length; p++)
            {
                var k = Best(p, true, out var wrong);
                if (k < 0 || wrong > 0) { plan.Misfits.Add(parts[p].Unit.Page); continue; }
                parts[p].Step = order[p][k].step;
                parts[p].Shape = ShapeOf(parts[p], parts[p].Step, grid);
            }
            plan.Problem = plan.Misfits.Count == 0 ? null : "no size in which it still looks the same: " + string.Join(", ", plan.Misfits.Select(i => i.M.name));
            return plan.Misfits.Count == 0;
        }

        // ---------------------------------------------------------------- layout

        bool Layout(Plan plan)
        {
            // parts that need the most textures go to the bottom, so sheets for only some of them can be cut off above
            double Weight(Unit u) => plan.Sheets.Where(s => s.Tiled && s.Needs.Contains(u)).Sum(s => s.Bits * (double)PokoStep.Of(s.Step.x) * PokoStep.Of(s.Step.y));
            var order = plan.Units.OrderByDescending(Weight).SelectMany(u => u.Clusters.Where(c => c.SameAs == null).OrderByDescending(c => c.Shape.Size.y * c.Shape.Size.x)).ToArray();
            var total = order.Sum(c => c.Shape.Count);
            if (total == 0) return false;
            // equal materials without any texture
            if (plan.Sheets.Count == 0) { plan.Problem = "no textures"; return false; }
            int maxW = plan.Sheets.Min(s => MaxSize / plan.On(s).x), maxH = plan.Sheets.Min(s => MaxSize / plan.On(s).y), step = 64 / plan.Cell;
            var narrow = order.Max(c => c.Shape.Size.x);
            plan.Problem = $"no room: {order.Length} parts, widest {narrow * plan.Cell} px, together {100L * total / (maxW * maxH)} % of the largest texture";
            if (narrow > maxW || total > maxW * maxH) return false;
            var root = Mathf.Sqrt(total);
            var widths = Enumerable.Range(1, maxW / step).Select(i => i * step).Where(w => w >= narrow && w >= root * .7f && w <= Mathf.Max(root * 2.2f, narrow + step)).ToArray();
            if (widths.Length == 0) widths = new[] { Mathf.Min(maxW, (narrow + step - 1) / step * step) };
            if (widths.Length > 40) widths = widths.Where((w, i) => i % (widths.Length / 40 + 1) == 0).ToArray();
            var shapes = order.Select(c => c.Shape).ToArray();
            // collected once here, before several threads ask for them
            foreach (var s in shapes) _ = s.Cells;
            var results = new (Vector2Int[] places, int rows)[widths.Length];
            Parallel.For(0, widths.Length, i => results[i] = Pack(shapes, widths[i], maxH));
            long best = long.MaxValue; var pick = -1;
            for (var i = 0; i < widths.Length; i++)
            {
                if (results[i].rows <= 0) continue;
                var bytes = Size(plan, order, results[i].places, widths[i], (results[i].rows + step - 1) / step * step);
                if (bytes < best) { best = bytes; pick = i; }
            }
            if (pick < 0) return false;
            plan.Problem = null;
            for (var k = 0; k < order.Length; k++) order[k].Place = results[pick].places[k];
            plan.W = widths[pick]; plan.H = (results[pick].rows + step - 1) / step * step;
            plan.After = Size(plan, order, results[pick].places, plan.W, plan.H);
            return plan.Sheets.All(s => plan.W * plan.On(s).x <= MaxSize && s.Rows * plan.On(s).y <= MaxSize);
        }

        static long Size(Plan plan, Cluster[] order, Vector2Int[] places, int w, int h)
        {
            long bytes = 0;
            foreach (var s in plan.Sheets)
            {
                s.Rows = h;
                if (s.Tiled)
                {
                    var rows = 0;
                    for (var k = 0; k < order.Length; k++) if (s.Needs.Contains(order[k].Unit)) rows = Math.Max(rows, places[k].y + order[k].Shape.Size.y);
                    // some empty rows keep the border neutral in smaller mip levels
                    s.Rows = Math.Min(h, rows + Neutral / plan.Cell);
                }
                int pw = w * plan.On(s).x, ph = s.Rows * plan.On(s).y;
                bytes += PokoPixels.Bytes(pw, ph, PokoPixels.Mips(pw, ph), s.Bits);
            }
            return bytes;
        }

        /// <summary>Height in pixels of the empty border above a sheet that was cut off.</summary>
        const int Neutral = 64;

        /// <summary>Puts every shape at the lowest free place. Shapes keep their outline, so they can reach into each other.</summary>
        static (Vector2Int[], int) Pack(Shape[] order, int width, int maxRows)
        {
            var words = (width + 63) / 64;
            var used = new ulong[maxRows * words];
            if (width % 64 != 0) for (var y = 0; y < maxRows; y++) used[y * words + words - 1] = ulong.MaxValue << (width % 64);
            var places = new Vector2Int[order.Length];
            int rows = 0, full = 0;
            bool IsFull(int y) { for (var w = 0; w < words; w++) if (used[y * words + w] != ulong.MaxValue) return false; return true; }
            for (var k = 0; k < order.Length; k++)
            {
                var c = order[k];
                if (c.Size.x > width) return (null, -1);
                while (full < maxRows && IsFull(full)) full++;
                var done = false;
                for (var y = full; y + c.Size.y <= maxRows && !done; y++)
                {
                    var x = FirstFree(used, words, c, y, width - c.Size.x);
                    if (x < 0) continue;
                    Take(used, words, c, x, y);
                    places[k] = new Vector2Int(x, y);
                    rows = Math.Max(rows, y + c.Size.y);
                    done = true;
                }
                if (!done) return (null, -1);
            }
            return (places, rows);
        }

        /// <summary>The first place in this row where the shape does not cover anything, or -1. Looks at 64 places at once: every cell of the shape rules out some of them.</summary>
        static int FirstFree(ulong[] used, int words, Shape c, int y, int last)
        {
            var cells = c.Cells;
            for (var start = 0; start <= last; start += 64)
            {
                var free = last - start >= 63 ? ulong.MaxValue : ulong.MaxValue >> (63 - (last - start));
                for (var i = 0; i < cells.Length && free != 0; i++)
                {
                    int x = start + cells[i].x - c.Min.x, shift = x & 63, at = (y + cells[i].y - c.Min.y) * words, word = x >> 6;
                    // places behind the end are ruled out already, whatever stands there
                    if (word >= words) continue;
                    var taken = used[at + word] >> shift;
                    if (shift != 0 && word + 1 < words) taken |= used[at + word + 1] << (64 - shift);
                    free &= ~taken;
                }
                if (free == 0) continue;
                var first = start;
                while ((free & 1) == 0) { free >>= 1; first++; }
                return first;
            }
            return -1;
        }

        static void Take(ulong[] used, int words, Shape c, int x, int y)
        {
            int first = x >> 6, shift = x & 63;
            for (var r = 0; r < c.Size.y; r++)
                for (var w = 0; w < c.Words; w++)
                {
                    var bits = c.Bits[r * c.Words + w];
                    if (bits == 0) continue;
                    var i = (y + r) * words + first + w;
                    used[i] |= bits << shift;
                    if (shift != 0 && first + w + 1 < words) used[i + 1] |= bits >> (64 - shift);
                }
        }
    }
}
