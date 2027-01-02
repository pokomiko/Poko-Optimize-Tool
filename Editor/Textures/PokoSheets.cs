using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Moves the textures of materials onto shared sheets, so several materials can become one.
    /// Only the parts of a texture that a surface really uses are kept. Every part keeps the resolution it needs: it only gets smaller
    /// when the difference can not be seen on the avatar (see <see cref="PokoDetail"/>). A sheet is only accepted
    /// when it does not need more video memory than the textures it replaces (64 KB are always allowed, because that is little for a material less)
    /// and when the result looks the same.
    /// </summary>
    internal sealed partial class PokoSheets
    {
        const int MaxSize = 4096;
        /// <summary>Everything is placed on a grid of this many pixels or twice as many, so compressed blocks can be moved without being compressed again.</summary>
        const int Fine = 16;
        /// <summary>Bytes that a sheet may cost more for every material slot it saves.</summary>
        const long SlotWorth = 1 << 19;

        readonly PokoOptimizer _o;
        readonly PokoMaterials _materials;
        readonly Action<float> _progress;
        readonly List<Item> _items = new List<Item>();
        readonly Dictionary<Texture, HashSet<Material>> _users = new Dictionary<Texture, HashSet<Material>>();
        readonly Dictionary<(Item, Item), bool> _canJoin = new Dictionary<(Item, Item), bool>();
        readonly Dictionary<Material, Material> _replaced = new Dictionary<Material, Material>();

        public PokoSheets(PokoOptimizer o, PokoMaterials materials, Action<float> progress) { _o = o; _materials = materials; _progress = progress; }

        /// <summary>One material and what is known about it.</summary>
        sealed class Item
        {
            public Material M; public PokoShader S; public string Why;
            public readonly List<Use> Uses = new List<Use>();
            public readonly HashSet<string> Animated = new HashSet<string>();
            public readonly Dictionary<string, PokoShader.Sheet> Sheets = new Dictionary<string, PokoShader.Sheet>();
            public readonly Dictionary<string, Texture2D> Tex = new Dictionary<string, Texture2D>();
            public readonly List<PokoShader.Reroute> Reroutes = new List<PokoShader.Reroute>();
            public HashSet<int> Channels = new HashSet<int> { 1, 2, 3 };
            public Vector4 St = new Vector4(1, 1, 0, 0);
            /// <summary>A texture that stays outside of the sheets repeats with the settings of the main texture.</summary>
            public bool Repeats;
            public int W = Fine, H = Fine;
            public Item Up;                                         // union-find for pages
            public Class Class; public Unit Unit;
            public Item Page { get { var i = this; while (i.Up != null) i = i.Up; return i; } }
        }

        /// <summary>One material slot of one renderer, with its triangles grouped into connected UV islands.</summary>
        sealed class Use
        {
            public Renderer R; public int Slot; public Mesh Mesh; public Vector2[] Uv; public int[] Triangles;
            public int[] Island;                                    // of every vertex, -1 when not used by this slot
            public List<Island> Islands;
        }

        sealed class Island { public Vector2 Min = Vector2.one * float.MaxValue, Max = Vector2.one * float.MinValue; public Vector2 Shift; public Cluster Cluster; public int Up = -1; }

        /// <summary>Materials that become one.</summary>
        sealed class Class { public readonly List<Item> Members = new List<Item>(); }

        // ---------------------------------------------------------------- scan

        public void Run()
        {
            Scan();
            foreach (var i in _items.Where(i => !string.IsNullOrEmpty(i.Why))) _o.Report.Keep(PokoZone.Texture, i.M.name, i.Why);
            JoinPages();
            BuildClasses();
            var groups = Groups();
            _o.Detail.Expect(groups.SelectMany(g => _items.Where(i => i.Why == null && g.Contains(i.Page))).SelectMany(i => i.Tex.Values));
            for (var g = 0; g < groups.Count; g++)
            {
                _progress?.Invoke((float)g / groups.Count);
                Work(groups[g]);
                _limits.Clear();
                _o.Detail.ForgetDecided(_items.Where(i => i.Why == null && groups[g].Contains(i.Page)).SelectMany(i => i.Tex.Values).Distinct());
            }
            if (_replaced.Count > 0) PokoMaterials.ReplaceInLists(_o.Root, _replaced);
        }

        void Scan()
        {
            var byMaterial = new Dictionary<Material, Item>();
            foreach (var r in _o.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (PokoStats.EditorOnly(r.transform, _o.Root.transform)) continue;
                var fixedWhy = PokoMeshes.WhySlotsFixed(_o, r);
                var animated = PokoMeshes.AnimatedSettings(_o, r);
                var mats = r.sharedMaterials;
                for (var slot = 0; slot < mats.Length; slot++)
                {
                    if (!mats[slot]) continue;
                    if (!byMaterial.TryGetValue(mats[slot], out var item)) { byMaterial[mats[slot]] = item = new Item { M = mats[slot], S = PokoShader.Of(mats[slot]) }; _items.Add(item); }
                    item.Animated.UnionWith(animated);
                    item.Uses.Add(new Use { R = r, Slot = slot });
                    if (fixedWhy != null && item.Why == null) item.Why = fixedWhy;
                }
            }
            foreach (var m in _items.Select(i => i.M).Concat(_o.Usage.LockedMaterials.Where(m => m)).Distinct())
                foreach (var n in m.GetTexturePropertyNames())
                {
                    var t = m.HasProperty(n) ? m.GetTexture(n) : null;
                    if (!t) continue;
                    if (!_users.TryGetValue(t, out var set)) _users[t] = set = new HashSet<Material>();
                    set.Add(m);
                }
            foreach (var i in _items)
            {
                if (i.Why == null && _o.Usage.LockedMaterials.Contains(i.M)) i.Why = "why.animatedMaterial";
                if (i.Why != null) continue;
                i.Why = Check(i, out var where);
                if (i.Why != null) _o.Report.Debug($"[texture] {i.M.name}: {i.Why} {where}");
            }
            // every material has its own vertices afterwards, so a channel is free when the material itself does not read it
            foreach (var i in _items.Where(i => i.Why == null && i.Reroutes.Count > 0))
            {
                i.Channels.RemoveWhere(c => i.S.UsesChannel(i.M, c, i.Animated) || i.Reroutes.Any(x => c > x.Last));
                if (i.Channels.Count > 0) continue;
                i.Why = "why.uvEffect";
                _o.Report.Debug($"[texture] {i.M.name}: no free UV channel for {string.Join(", ", i.Reroutes.Select(x => x.Mode))}");
            }
        }

        static Vector4 St(Material m, string n) => PokoShader.St(m, n);

        /// <summary>Null when the textures of this material can be moved, otherwise the reason.</summary>
        string Check(Item i, out string where)
        {
            var m = i.M;
            where = "";
            var why = i.S.WhyNotPack(m, i.Animated);
            if (why != null || !i.S.Packs) return why ?? "why.shaderUnknown";
            foreach (var s in i.S.Sheets(m)) if (m.HasProperty(s.Name)) i.Sheets[s.Name] = s;
            var identity = new Vector4(1, 1, 0, 0);
            var main = i.S.MainTexture;
            if (i.S.MainHasTiling && m.HasProperty(main)) i.St = St(m, main);
            if (i.St.x == 0 || i.St.y == 0) return "why.tiling";
            i.Reroutes.AddRange(i.S.Reroutes(m, i.Animated));
            foreach (var n in m.GetTexturePropertyNames())
            {
                if (!m.HasProperty(n)) continue;
                where = n;
                i.Sheets.TryGetValue(n, out var sheet);
                var none = i.S.HasNoEffect(m, n, i.Animated);
                if (sheet?.Mode != null && m.HasProperty(sheet.Mode) && m.GetFloat(sheet.Mode) != 0) { i.Sheets.Remove(n); continue; }
                var t = m.GetTexture(n);
                // the other textures run along with the main one, also when there is no picture in it
                if (!t && n == main && (PokoShader.Scrolls(m, n, i.Animated) || i.Animated.Contains(n + "_ST"))) return "why.uvEffect";
                if (!t || none) continue;
                if (i.Animated.Contains(n + "_ST") || i.Animated.Contains(n + "_ScrollRotate")) return "why.animated";
                if (sheet == null)
                {
                    if (i.S.FollowsNoUv(m, n) || i.Reroutes.Any(r => r.Mode == n + "_UVMode")) continue;
                    if (m.HasProperty(n + "_UVMode") && m.GetFloat(n + "_UVMode") != 0) continue;
                    return "why.textureUnknown";
                }
                if (!(t is Texture2D t2) || !PokoPixels.IsPlainRange(t2)) return "why.textureUnknown";
                if (_o.Detail.IsKept(t2)) return "why.kept";
                if (i.S.NeedsSize(m, n, i.Animated)) return "why.uvEffect";
                // from further away it looks sharper than it would on an Atlas; a small one is never seen that much smaller
                if (t2.mipmapCount == 1 && Math.Max(t2.width, t2.height) > 512) return "why.noMipmaps";
                var moves = m.HasProperty(n + "_ScrollRotate") && m.GetVector(n + "_ScrollRotate") != Vector4.zero;
                var fits = sheet.Uv == PokoShader.UvKind.Main || St(m, n) == (sheet.Uv == PokoShader.UvKind.MainSt ? identity : i.St);
                if (moves || !fits)
                {
                    if (sheet.Mode == null || !m.HasProperty(sheet.Mode)) return moves ? "why.uvEffect" : "why.tiling";
                    i.Reroutes.Add(new PokoShader.Reroute { Mode = sheet.Mode, Last = sheet.Last });
                    i.Sheets.Remove(n);
                    continue;
                }
                var place = PokoShader.Place(sheet.Uv, i.St, St(m, n));
                if (i.S.Elsewhere(m, n).Any(x => x != place)) return "why.tiling";
                i.Tex[n] = t2;
            }
            if (i.Tex.Count > 0)
            {
                i.W = Math.Max(Fine, i.Tex.Values.Max(t => t.width)); i.H = Math.Max(Fine, i.Tex.Values.Max(t => t.height));
                if (i.W % 4 != 0 || i.H % 4 != 0) return "why.textureSize";
            }
            // what follows is about the mesh, not about one of the textures
            where = "";
            bool Repeating(Texture t) => !t || t.wrapModeU == TextureWrapMode.Repeat && t.wrapModeV == TextureWrapMode.Repeat;
            i.Repeats = m.HasProperty(main) && Repeating(m.GetTexture(main)) && m.GetTexturePropertyNames().Any(n => n != main && m.HasProperty(n) && m.GetTexture(n) && !i.Tex.ContainsKey(n) && i.S.SamplerOf(m, n) == main && !i.S.HasNoEffect(m, n, i.Animated));
            foreach (var use in i.Uses) { why = Islands(i, use); if (why != null) return why; }
            return null;
        }

        /// <summary>Finds the connected UV islands of one slot and moves each onto the first copy of the texture.</summary>
        static string Islands(Item item, Use use)
        {
            use.Mesh = PokoMeshBuilder.Part.Of(use.R).Mesh;
            use.Uv = use.Mesh.uv;
            use.Triangles = use.Mesh.GetIndices(use.Slot);
            if (use.Uv.Length == 0) return "why.format";
            var up = new int[use.Uv.Length];
            for (var v = 0; v < up.Length; v++) up[v] = -1;
            int Find(int v) { while (up[v] != v) { up[v] = up[up[v]]; v = up[v]; } return v; }
            foreach (var v in use.Triangles) up[v] = v;
            for (var t = 0; t < use.Triangles.Length; t += 3)
            {
                var a = Find(use.Triangles[t]);
                up[Find(use.Triangles[t + 1])] = a;
                up[Find(use.Triangles[t + 2])] = Find(a);
            }
            use.Island = new int[use.Uv.Length];
            use.Islands = new List<Island>();
            var index = new Dictionary<int, int>();
            for (var v = 0; v < up.Length; v++)
            {
                if (up[v] < 0) { use.Island[v] = -1; continue; }
                var root = Find(v);
                if (!index.TryGetValue(root, out var n)) { index[root] = n = use.Islands.Count; use.Islands.Add(new Island()); }
                use.Island[v] = n;
                var uv = new Vector2(use.Uv[v].x * item.St.x + item.St.z, use.Uv[v].y * item.St.y + item.St.w);
                if (float.IsNaN(uv.x) || float.IsNaN(uv.y) || Mathf.Abs(uv.x) > 1000 || Mathf.Abs(uv.y) > 1000) return "why.tiling";
                use.Islands[n].Min = Vector2.Min(use.Islands[n].Min, uv); use.Islands[n].Max = Vector2.Max(use.Islands[n].Max, uv);
            }
            var clamp = item.Tex.Values.Any(t => t.wrapModeU != TextureWrapMode.Repeat || t.wrapModeV != TextureWrapMode.Repeat);
            const float e = 1e-4f;
            foreach (var i in use.Islands)
            {
                i.Shift = new Vector2(Mathf.Floor(i.Min.x + e), Mathf.Floor(i.Min.y + e));
                var end = i.Max - i.Shift;
                if (end.x > 2 || end.y > 2) return "why.tiling";
                if (clamp && (i.Shift != Vector2.zero || end.x > 1 + e || end.y > 1 + e)) return "why.tiling";
            }
            return null;
        }

        // ---------------------------------------------------------------- which materials belong together

        /// <summary>Materials that read the same texture have to move together, otherwise the texture would be stored twice.</summary>
        void JoinPages()
        {
            var first = new Dictionary<Texture2D, Item>();
            foreach (var i in _items.Where(i => i.Why == null))
                foreach (var t in i.Tex.Values.Distinct())
                {
                    if (!first.TryGetValue(t, out var o)) { first[t] = i; continue; }
                    Item a = o.Page, b = i.Page;
                    if (a != b) b.Up = a;
                }
        }

        void BuildClasses()
        {
            foreach (var i in _items.Where(i => i.Why == null)) { i.Class = new Class(); i.Class.Members.Add(i); }
            var byMaterial = _items.ToDictionary(i => i.M);
            foreach (var r in _items.Where(i => i.Why == null).SelectMany(i => i.Uses).Select(u => u.R).Distinct().ToArray())
            {
                var slots = r.sharedMaterials.Select(m => m ? byMaterial[m] : null).ToArray();
                for (var j = 1; j < slots.Length; j++)
                    for (var i = j - 1; i >= 0; i--)
                    {
                        Item a = slots[i], b = slots[j];
                        if (a == null || b == null || a == b || a.Why != null || b.Why != null || a.Class == b.Class) continue;
                        // a see-through slot can not jump over another one of the same render queue
                        if (PokoShader.OrderMatters(b.M) && Enumerable.Range(i + 1, j - i - 1).Any(k => slots[k] != null && slots[k].M.renderQueue == b.M.renderQueue && slots[k].Class != a.Class)) continue;
                        if (!a.Class.Members.All(x => b.Class.Members.All(y => CanJoin(x, y)))) continue;
                        var gone = b.Class;
                        foreach (var m in gone.Members) { m.Class = a.Class; a.Class.Members.Add(m); }
                    }
            }
        }

        bool CanJoin(Item a, Item b)
        {
            if (_canJoin.TryGetValue((a, b), out var known)) return known;
            var ok = Test(a, b, out var why);
            if (!ok && why != null) _o.Report.Debug($"[material] {a.M.name} / {b.M.name}: not joined because of {why}");
            _canJoin[(a, b)] = _canJoin[(b, a)] = ok;
            return ok;
        }

        bool Test(Item a, Item b, out string why)
        {
            why = null;
            if (a.M.shader != b.M.shader || _o.Usage.KeepsToItself(a.M) || _o.Usage.KeepsToItself(b.M)) return false;
            var animated = new HashSet<string>(a.Animated); animated.UnionWith(b.Animated);
            var differences = PokoMaterials.Differences(a.M, b.M, animated);
            if (differences == null) return false;
            if (a.Reroutes.Count + b.Reroutes.Count > 0 && !a.Channels.Overlaps(b.Channels)) return false;
            var hard = new List<string>();
            foreach (var n in differences)
            {
                if (animated.Contains(n)) { hard.Add(n + " (animated)"); continue; }
                if (a.Sheets.ContainsKey(n) && b.Sheets.ContainsKey(n))
                {
                    if (a.Tex.TryGetValue(n, out var x) && b.Tex.TryGetValue(n, out var y) && (x.filterMode == FilterMode.Point) != (y.filterMode == FilterMode.Point)) hard.Add(n + " (filter)");
                    continue;
                }
                if (_o.Options.MergeMaterials && (CanPaint(a, b, n) || CanSwitch(a, b, n))) continue;
                hard.Add(n);
            }
            // the same picture, but only one of them can move it to a sheet: the other one reads it with another UV
            hard.AddRange(a.Tex.Keys.Where(n => !b.Sheets.ContainsKey(n)).Concat(b.Tex.Keys.Where(n => !a.Sheets.ContainsKey(n))).Except(hard).Select(n => n + " (UV)"));
            why = hard.Count == 0 ? null : string.Join(", ", hard.Take(12)) + (hard.Count > 12 ? " and " + (hard.Count - 12) + " more" : "");
            return hard.Count == 0;
        }

        static bool IsHdr(Material m, string n) { var i = m.shader.FindPropertyIndex(n); return i >= 0 && (m.shader.GetPropertyFlags(i) & ShaderPropertyFlags.HDR) != 0; }

        /// <summary>True when a different value can be painted into the sheet.</summary>
        static bool CanPaint(Item a, Item b, string n)
        {
            var f = a.S.Factors.FirstOrDefault(x => x.Value == n);
            if (f == null || !a.Sheets.ContainsKey(f.Sheet) || !b.Sheets.ContainsKey(f.Sheet) || IsHdr(a.M, n)) return false;
            foreach (var i in new[] { a, b })
            {
                // the color is applied after the color correction, so both would have to be painted
                if (f.Sheet == i.S.MainTexture && (i.M.HasProperty("_MainGradationStrength") && i.M.GetFloat("_MainGradationStrength") != 0 || i.Tex.ContainsKey("_MainColorAdjustMask"))) return false;
                // where light falls on the outline another color takes the place of this one, but the texture stays
                if (n == "_OutlineColor" && Lit("_OutlineLitApplyTex", m => m.GetFloat("_OutlineLitApplyTex")) && Lit("_OutlineLitColor", m => m.GetColor("_OutlineLitColor").a)) return false;
                bool Lit(string p, Func<Material, float> value) => i.M.HasProperty(p) && (value(i.M) != 0 || i.Animated.Contains(p));
                if (i.M.HasProperty("_ColorThemeIndex") && i.M.GetFloat("_ColorThemeIndex") != 0) return false;
                // the alpha of the texture is replaced before the color is multiplied
                if (f.Sheet == i.S.MainTexture && i.M.HasProperty("_MainIgnoreTexAlpha") && i.M.GetFloat("_MainIgnoreTexAlpha") != 0 && i.M.GetColor(n).a != 1) return false;
                if (f.Channels == "rgba" && Negative(i.M.GetColor(n)) || f.Channels != "rgba" && f.Channels != "tone" && f.Channels != "n" && f.Channels != "add" && i.M.GetFloat(n) < 0) return false;
                foreach (var other in i.S.Factors.Where(x => x.Sheet == f.Sheet)) if (i.Animated.Contains(other.Value)) return false;
            }
            return true;
        }

        static bool Negative(Color c) => c.r < 0 || c.g < 0 || c.b < 0 || c.a < 0;

        /// <summary>True when a feature that only one of them uses can be hidden on the other by painting zero.</summary>
        static bool CanSwitch(Item a, Item b, string n)
        {
            var f = a.S.Features.FirstOrDefault(x => x.Toggle == n);
            if (f == null || f.Off.Any(o => !a.Sheets.ContainsKey(o.sheet) || !b.Sheets.ContainsKey(o.sheet))) return false;
            var on = a.M.GetFloat(n) != 0 ? a : b;
            return f.Unless == null || !on.M.HasProperty(f.Unless) || on.M.GetFloat(f.Unless) == 0;
        }

        /// <summary>Pages that have to share a layout because materials of both become one. Large pages alone are cropped when that saves much.</summary>
        List<List<Item>> Groups()
        {
            var roots = _items.Where(i => i.Why == null).Select(i => i.Page).Distinct().ToList();
            var group = roots.ToDictionary(p => p, p => new HashSet<Item> { p });
            foreach (var c in _items.Where(i => i.Why == null).Select(i => i.Class).Distinct().Where(c => c.Members.Count > 1))
            {
                var all = c.Members.Select(m => group[m.Page]).Distinct().ToArray();
                foreach (var g in all.Skip(1)) { all[0].UnionWith(g); foreach (var p in g) group[p] = all[0]; }
            }
            return group.Values.Distinct().Select(g => g.OrderBy(p => roots.IndexOf(p)).ToList()).ToList();
        }

        void Work(List<Item> pages)
        {
            var left = pages;
            // pages that were a plan of their own, or looked different
            var tried = new HashSet<Item>();
            for (int round = 0, again = 0; round < 3 && left.Count > 0; round++)
            {
                var set = left.ToList();
                Plan plan = null;
                while (set.Count > 0)
                {
                    plan = Make(set);
                    if (set.Count == 1) tried.Add(set[0]);
                    if (plan == null || plan.Accepted) break;
                    // leave out the texture that costs the most compared with what it frees
                    var worst = (plan.Misfits.Count > 0 ? set.Where(plan.Misfits.Contains) : set).OrderByDescending(p => plan.Cost(p)).First();
                    _o.Report.Debug($"[sheet] {plan.Name}: {plan.Describe()} -> without {worst.M.name}");
                    set.Remove(worst);
                    plan = null;
                }
                if (plan == null || !plan.Accepted) break;
                if (Apply(plan, out var odd) || odd == null || ++again > 3) { left = left.Except(set).ToList(); continue; }
                // once more without the one that looks different, so the others do not lose their sheet
                left = left.Where(p => p != odd.Page).ToList();
                round--;
            }
            // what could not be joined with others can still be worth a sheet of its own
            foreach (var page in left.Where(p => !tried.Contains(p)).ToArray())
            {
                var plan = Make(new List<Item> { page });
                if (plan != null && plan.Accepted) Apply(plan, out _);
            }
        }
    }
}
