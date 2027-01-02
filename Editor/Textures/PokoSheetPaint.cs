using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    // Third part: paints the sheets, makes the materials and moves the UVs. Everything can be taken back.
    internal sealed partial class PokoSheets
    {
        sealed class Undo { public Renderer R; public Mesh Mesh; public Transform[] Bones; public Material[] Materials; public Bounds Bounds; public float[] Weights; }

        /// <summary>Returns false when the result looks different and was taken back.</summary>
        /// <param name="odd">The material that looks different, when it could be found.</param>
        bool Apply(Plan plan, out Item odd)
        {
            odd = null;
            using (_o.Report.Time("paint")) foreach (var s in plan.Sheets) s.Result = Paint(plan, s);
            var materials = plan.Blends.ToDictionary(b => b, b => MakeMaterial(plan, b));
            var next = new Dictionary<Material, Material>();
            foreach (var kv in materials) foreach (var m in kv.Key.Members) next[m.M] = kv.Value;

            var renderers = plan.Blends.SelectMany(b => b.Members).SelectMany(i => i.Uses).Select(u => u.R).Distinct().ToList();
            PokoLook.Shots shots = null;
            using (_o.Report.Time("compare")) if (_o.Look != null) shots = _o.Look.Take(renderers);
            var undo = renderers.Select(Remember).ToArray();
            var saved = 0;
            _joined.Clear();
            using (_o.Report.Time("mesh")) foreach (var r in renderers) saved += Move(plan, r, next);
            var same = true;
            var place = default(Vector3Int);
            using (_o.Report.Time("compare"))
                if (shots != null)
                {
                    var difference = _o.Look.Compare(shots, _o.Look.Take(renderers, shots), out place);
                    same = _o.Look.Judge(_o.Report, plan.Name + " (textures)", difference);
                }
            if (!same)
            {
                foreach (var u in undo) Restore(u);
                foreach (var m in materials.Values) _o.Store.Drop(m);
                foreach (var s in plan.Sheets) _o.Store.Drop(s.Result);
                using (_o.Report.Time("compare"))
                {
                    var front = _o.Look.InFront(renderers, shots, place, next.Keys.ToList());
                    odd = front ? _items.First(i => i.M == front) : null;
                }
                _o.Report.Keep(PokoZone.Texture, odd != null ? odd.M.name : plan.Name, "why.look");
                return false;
            }
            foreach (var j in _joined) _o.Report.Done(PokoZone.Material, "log.slots", j.r.name, j.before, j.after);
            foreach (var kv in next) _replaced[kv.Key] = kv.Value;
            foreach (var kv in materials)
            {
                if (kv.Key.Members.Count < 2) continue;
                _o.Report.Merged.Add(new PokoMerged { Owner = kv.Key.Members[0].Uses[0].R.name, Result = kv.Value.name, Sources = kv.Key.Members.Select(m => AssetDatabase.GetAssetPath(m.M) is string p && p.Length > 0 ? p : m.M.name).ToArray() });
            }
            var size = plan.W * plan.Cell + "x" + plan.H * plan.Cell;
            float before = plan.Before / 1048576f, after = plan.After / 1048576f;
            if (plan.Painted) _o.Report.Done(PokoZone.Texture, "log.sheet", plan.Name, plan.Blends.Sum(b => b.Members.Count), plan.Blends.Count, size, before.ToString("0.0"), after.ToString("0.0"));
            else _o.Report.Done(PokoZone.Texture, "log.crop", plan.Blends[0].Members[0].M.name, before.ToString("0.0"), after.ToString("0.0"));
            _o.Report.Debug($"[sheet] {plan.Name}: {plan.Describe()}");
            var textures = plan.Units.SelectMany(u => u.Textures).Distinct().ToArray();
            _o.Report.Textures.Add(new PokoTextureLine(plan.Name, plan.FreedTextures.Select(_o.Blur.Original).Where(t => t).Distinct(), plan.Sheets.Select(s => s.Result)));
            _o.Detail.Forget(textures);
            foreach (var i in plan.Blends.SelectMany(b => b.Members)) i.Why = "";
            foreach (var r in renderers) Rescan(r);
            return true;
        }

        /// <summary>The slots and vertices of a renderer that was rebuilt have new numbers.</summary>
        void Rescan(Renderer r)
        {
            var mats = r.sharedMaterials;
            foreach (var i in _items)
            {
                if (i.Why != null || i.Uses.RemoveAll(u => u.R == r) == 0) continue;
                for (var slot = 0; slot < mats.Length; slot++)
                {
                    if (mats[slot] != i.M) continue;
                    var use = new Use { R = r, Slot = slot };
                    if (Islands(i, use) != null) i.Why = "";
                    i.Uses.Add(use);
                }
            }
        }

        static Undo Remember(Renderer r)
        {
            var part = PokoMeshBuilder.Part.Of(r);
            return new Undo { R = r, Mesh = part.Mesh, Bones = part.Bones, Materials = r.sharedMaterials, Bounds = r.localBounds, Weights = part.Weights };
        }

        void Restore(Undo u)
        {
            var made = PokoMeshBuilder.Part.Of(u.R).Mesh;
            if (u.R is SkinnedMeshRenderer s)
            {
                s.sharedMesh = u.Mesh; s.bones = u.Bones; s.localBounds = u.Bounds;
                for (var i = 0; i < u.Weights.Length; i++) s.SetBlendShapeWeight(i, u.Weights[i]);
            }
            else u.R.GetComponent<MeshFilter>().sharedMesh = u.Mesh;
            u.R.sharedMaterials = u.Materials;
            if (made != u.Mesh) _o.Store.Drop(made);
        }

        // ---------------------------------------------------------------- mesh

        /// <summary>Points the UVs of one renderer at the sheets and joins its slots. Returns how many slots are gone.</summary>
        int Move(Plan plan, Renderer r, Dictionary<Material, Material> next)
        {
            var old = r.sharedMaterials;
            var mesh = PokoMeshBuilder.Part.Of(r).Mesh;
            var moves = new List<Vector4>();
            var keeps = new List<int>();
            var index = new Dictionary<(Vector4, int), int>();
            var move = new int[old.Length][];
            for (var slot = 0; slot < old.Length; slot++)
            {
                move[slot] = null;
                if (!old[slot] || !next.ContainsKey(old[slot])) continue;
                var item = _items.First(i => i.M == old[slot]);
                var use = item.Uses.First(u => u.R == r && u.Slot == slot);
                // only the surface that needs its old UV gets a copy of it, everything else keeps what it has in that channel
                var keep = item.Reroutes.Count > 0 ? Channel(plan.Blends.First(b => b.Members.Contains(item))) : 0;
                var ofIsland = use.Islands.Select(i =>
                {
                    var m = Transform(plan, item, i);
                    if (index.TryGetValue((m, keep), out var n)) return n;
                    index[(m, keep)] = n = moves.Count;
                    moves.Add(m); keeps.Add(keep);
                    return n;
                }).ToArray();
                move[slot] = use.Island.Select(i => i < 0 ? -1 : ofIsland[i]).ToArray();
            }
            var mats = old.Select(m => m && next.TryGetValue(m, out var n) ? n : m).ToArray();
            List<Material> slots = null;
            var target = _o.Options.MergeSlots ? PokoMeshes.MergedSlots(mats, (a, b) => a == b, out slots) : null;
            if (target == null) { slots = mats.ToList(); target = Enumerable.Range(0, mats.Length).ToArray(); }
            PokoMeshes.Rebuild(_o, r, target, slots.ToArray(), move, moves, keeps);
            // a mesh that was made by an earlier step is not needed any more
            if (_o.Store.Made(mesh)) _spare.Add(mesh);
            if (slots.Count < old.Length) _joined.Add((r, old.Length, slots.Count));
            return old.Length - slots.Count;
        }

        /// <summary>Slots that became fewer, written to the report as soon as the result is accepted.</summary>
        readonly List<(Renderer r, int before, int after)> _joined = new List<(Renderer, int, int)>();

        readonly List<Mesh> _spare = new List<Mesh>();

        static int Channel(Blend b)
        {
            var c = new HashSet<int>(b.Members.First(m => m.Reroutes.Count > 0).Channels);
            foreach (var m in b.Members.Where(m => m.Reroutes.Count > 0)) c.IntersectWith(m.Channels);
            return c.Min();
        }

        /// <summary>Scale and offset that bring the UV of an island to its place on the sheet.</summary>
        static Vector4 Transform(Plan plan, Item item, Island island)
        {
            var c = island.Cluster; var u = c.Unit;
            float w = plan.W * plan.Cell, h = plan.H * plan.Cell;
            // size of the whole page at the scale of this part
            float uw = u.W * PokoStep.Of(c.Step.x), uh = u.H * PokoStep.Of(c.Step.y);
            var place = (c.SameAs ?? c).Place;
            if (c.Flat)
            {
                // everything lands in the middle half of one cell
                float sx = Mathf.Min(1, plan.Cell * .4f / Mathf.Max(1e-6f, (c.UvMax.x - c.UvMin.x) * uw)) * uw / w, sy = Mathf.Min(1, plan.Cell * .4f / Mathf.Max(1e-6f, (c.UvMax.y - c.UvMin.y) * uh)) * uh / h;
                var center = (c.UvMin + c.UvMax) / 2;
                return new Vector4(item.St.x * sx, item.St.y * sy, (item.St.z - island.Shift.x - center.x) * sx + (place.x + .5f) * plan.Cell / w, (item.St.w - island.Shift.y - center.y) * sy + (place.y + .5f) * plan.Cell / h);
            }
            // scale and offset in pixels, first on the page and then on the sheet
            Vector2 sheet = new Vector2(place.x - c.Shape.Min.x, place.y - c.Shape.Min.y) * plan.Cell, scale = Vector2.one;
            if (c.Tight)
            {
                var margin = Margin(plan);
                Inset(c.UvMin.x * uw, c.UvMax.x * uw, c.Shape.Min.x * plan.Cell, (c.Shape.Min.x + c.Shape.Size.x) * plan.Cell, margin.x, ref scale.x, ref sheet.x);
                Inset(c.UvMin.y * uh, c.UvMax.y * uh, c.Shape.Min.y * plan.Cell, (c.Shape.Min.y + c.Shape.Size.y) * plan.Cell, margin.y, ref scale.y, ref sheet.y);
            }
            return new Vector4(item.St.x * uw * scale.x / w, item.St.y * uh * scale.y / h, ((item.St.z - island.Shift.x) * uw * scale.x + sheet.x) / w, ((item.St.w - island.Shift.y) * uh * scale.y + sheet.y) / h);
        }

        /// <summary>Moves what reaches the border of an area without padding a few pixels inside, so the neighbour never shines through.</summary>
        static void Inset(float from, float to, float low, float high, float margin, ref float scale, ref float offset)
        {
            float a = Mathf.Max(from, low + margin), b = Mathf.Min(to, high - margin);
            if (a == from && b == to || to - from < margin * 8) return;
            scale = (b - a) / (to - from);
            offset += a - from * scale;
        }

        // ---------------------------------------------------------------- material

        Material MakeMaterial(Plan plan, Blend b)
        {
            // values of a feature come from a member that uses it
            var ordered = b.Members.OrderByDescending(m => m.S.Features.Count(f => m.M.HasProperty(f.Toggle) && On(m, f.Toggle))).ToArray();
            var lead = ordered[0];
            var result = PokoMaterials.Copy(lead.M);
            var s = lead.M.shader;
            for (var i = 0; i < s.GetPropertyCount(); i++)
            {
                var n = s.GetPropertyName(i);
                if (Active(lead, n)) continue;
                var from = ordered.FirstOrDefault(m => Active(m, n));
                if (from == null || from == lead) continue;
                switch (s.GetPropertyType(i))
                {
                    case ShaderPropertyType.Texture: result.SetTexture(n, from.M.GetTexture(n)); result.SetTextureScale(n, from.M.GetTextureScale(n)); result.SetTextureOffset(n, from.M.GetTextureOffset(n)); break;
                    case ShaderPropertyType.Color: result.SetColor(n, from.M.GetColor(n)); break;
                    case ShaderPropertyType.Vector: result.SetVector(n, from.M.GetVector(n)); break;
                    case ShaderPropertyType.Int: result.SetInteger(n, from.M.GetInteger(n)); break;
                    default: result.SetFloat(n, from.M.GetFloat(n)); break;
                }
            }
            foreach (var v in b.Values)
                if (v.Value is float f) result.SetFloat(v.Key, f);
                else if (v.Value is Color c) result.SetColor(v.Key, c);
                else result.SetVector(v.Key, (Vector4)v.Value);
            foreach (var n in lead.Sheets.Keys)
            {
                var sheet = b.Content.ContainsKey(n) ? plan.Sheets.First(x => x.Props.Contains(n)) : null;
                // another member reads it with a UV of its own, so it stays beside the sheets and was taken over above
                if (sheet == null && b.Members.Any(m => !m.Sheets.ContainsKey(n) && Active(m, n))) continue;
                result.SetTexture(n, sheet?.Result);
                result.SetTextureScale(n, sheet == null ? Vector2.one : new Vector2(1, (float)plan.H / sheet.Rows));
                result.SetTextureOffset(n, Vector2.zero);
            }
            var main = lead.S.MainTexture;
            foreach (var alias in lead.S.Aliases)
                if (result.HasProperty(alias) && result.HasProperty(main)) result.SetTexture(alias, result.GetTexture(main));
            var moved = b.Members.SelectMany(m => m.Reroutes).Select(r => r.Mode).Distinct().ToArray();
            if (moved.Length > 0) { var c = Channel(b); foreach (var n in moved) result.SetFloat(n, c); }
            if (_o.Options.RemoveUnusedTextures) PokoFormats.DropUnused(result, new HashSet<string>(b.Members.SelectMany(m => m.Animated)));
            return _o.Store.Add(result, lead.M.name + (b.Members.Count > 1 ? "_Merged" : "_Sheet"));
        }

        // ---------------------------------------------------------------- texture

        /// <summary>Size of the whole texture at the scale a part has on this sheet.</summary>
        static Vector2Int SourceSize(Sheet s, Cluster c) => new Vector2Int(PokoStep.Size(PokoStep.Size(c.Unit.W, c.Step.x), s.Step.x), PokoStep.Size(PokoStep.Size(c.Unit.H, c.Step.y), s.Step.y));

        static int Inside(int v, int n, bool clamp) => clamp ? v < 0 ? 0 : v >= n ? n - 1 : v : Wrap(v, n);

        /// <summary>A part whose compressed blocks can be taken over, starting at a mip level of the original.</summary>
        sealed class Exact { public Cluster Part; public Texture2D Tex; public int Level; }

        /// <summary>Stands for everything that has an influence on <see cref="Draw"/>. Not valid when one of the textures could not be recognized again.</summary>
        Hash128 KeyOf(Plan plan, Sheet s)
        {
            var id = new Hash128();
            void Number(params float[] v) => id.Append(v);
            void Flags(params bool[] v) => id.Append(v.Select(x => x ? 1 : 0).ToArray());
            id.Append("sheet"); id.Append(Application.unityVersion); id.Append(PokoMemory.Rules);
            var neutral = s.Neutral.Final(s.Neutral.Const);
            Number(plan.W, plan.H, plan.Cell, plan.On(s).x, plan.On(s).y, s.Rows, s.Step.x, s.Step.y, (int)s.Format, neutral.x, neutral.y, neutral.z, neutral.w);
            Flags(s.Colors, s.Kind.Plain, s.Normal, s.Alpha);
            foreach (var kv in s.Content)
            {
                var r = kv.Value;
                if (r.Tex)
                {
                    var tex = _o.Detail.Id(r.Tex);
                    if (!tex.isValid) return default;
                    id.Append(tex.ToString());
                }
                foreach (var v in new[] { r.Const, r.Hsvg, r.Mul }) Number(v.x, v.y, v.z, v.w);
                Number(r.Scale, r.Add);
                Flags(r.Tex, r.Normal);
                foreach (var c in kv.Key.Clusters)
                {
                    if (c.SameAs != null) continue;
                    var size = SourceSize(s, c);
                    Number(c.Shape.Min.x, c.Shape.Min.y, c.Shape.Size.x, c.Shape.Size.y, c.Place.x, c.Place.y, size.x, size.y);
                    Flags(c.Flat, c.CrossU, c.CrossV);
                    if (c.Flat && r.Tex) { var f = c.Colors[r.Tex]; Number(f.r, f.g, f.b, f.a); }
                    id.Append(c.Shape.Bits);
                }
            }
            return id;
        }

        Texture2D Paint(Plan plan, Sheet s)
        {
            var on = plan.On(s);
            var t = _o.Detail.Vault.Of(KeyOf(plan, s), plan.W * on.x, s.Rows * on.y, s.Format, true, !s.Srgb, () => Draw(plan, s));
            t.Apply(false, false);
            var used = s.Content.Values.Where(r => r.Tex).Select(r => r.Tex).ToArray();
            t.wrapMode = plan.Repeats && s.Props.Contains(plan.Blends[0].Members[0].S.MainTexture) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.filterMode = used.Length == 0 ? FilterMode.Bilinear : used.Max(x => x.filterMode);
            t.anisoLevel = used.Length == 0 ? 1 : used.Max(x => x.anisoLevel);
            t.mipMapBias = used.Length == 0 ? 0 : used.Min(x => x.mipMapBias);
            PokoPixels.SetFlag(t, true, false);
            return _o.Store.Add(t, plan.Name + s.Props[0]);
        }

        Texture2D Draw(Plan plan, Sheet s)
        {
            int cw = plan.On(s).x, ch = plan.On(s).y, w = plan.W * cw, h = s.Rows * ch;
            var px = new Color32[w * h];
            var cover = new byte[w * h];
            var neutral = Encode(s, s.Neutral.Final(s.Neutral.Const));
            for (var i = 0; i < px.Length; i++) px[i] = neutral;
            if (s.Rows < plan.H) for (var i = Math.Max(0, s.Rows - Neutral / plan.Cell) * ch * w; i < cover.Length; i++) cover[i] = 1;
            var exact = new List<Exact>();
            // a color correction changes the average of several colors. The shader averages first, so the smaller levels are made from the colors before it.
            var later = new List<(Recipe recipe, Vector2Int cell)>();
            Color32[] raw = null; byte[] rawCover = null;
            foreach (var kv in s.Content)
            {
                var r = kv.Value;
                var parts = kv.Key.Clusters.Where(c => c.SameAs == null).ToArray();
                var srgb = r.Tex && PokoPixels.IsSrgb(r.Tex);
                var bends = r.Tex && r.Bends && !s.Normal;
                if (bends && raw == null) { raw = new Color32[w * h]; rawCover = new byte[w * h]; }
                foreach (var c in parts.Where(c => c.Flat || !r.Tex))
                {
                    var fill = r.Tex ? Encode(s, r.Final(Read(c.Colors[r.Tex], srgb, s.Normal))) : Encode(s, r.Final(r.Const));
                    foreach (var p in c.Shape.Cells)
                    {
                        var to = p - c.Shape.Min + c.Place;
                        if (to.y >= s.Rows) continue;
                        for (var y = 0; y < ch; y++) for (int i = (to.y * ch + y) * w + to.x * cw, end = i + cw; i < end; i++) { px[i] = fill; cover[i] = 1; }
                    }
                }
                if (!r.Tex) continue;
                var copy = r.Plain && srgb == s.Srgb && !s.Normal;
                var blocks = Exactly(s, r, s.Kind);
                bool clampU = r.Tex.wrapModeU != TextureWrapMode.Repeat, clampV = r.Tex.wrapModeV != TextureWrapMode.Repeat;
                // one size at a time, so a large texture is only held once
                foreach (var g in parts.Where(c => !c.Flat).GroupBy(c => SourceSize(s, c)))
                {
                    int sw = g.Key.x, sh = g.Key.y;
                    for (var level = 0; blocks && level < r.Tex.mipmapCount; level++)
                        if (sw << level == r.Tex.width && sh << level == r.Tex.height) { exact.AddRange(g.Select(c => new Exact { Part = c, Tex = r.Tex, Level = level })); break; }
                    Color32[] source;
                    using (_o.Report.Time("pixels")) source = _o.Detail.Pixels(r.Tex, sw, sh, false);
                    Parallel.ForEach(g, c =>
                    {
                        // the padding only repeats the texture where the surface does, otherwise the other side would shine through
                        bool endsU = clampU || !c.CrossU, endsV = clampV || !c.CrossV;
                        foreach (var p in c.Shape.Cells)
                        {
                            var to = p - c.Shape.Min + c.Place;
                            if (to.y >= s.Rows) continue;
                            for (var y = 0; y < ch; y++)
                            {
                                int row = (to.y * ch + y) * w + to.x * cw, from = Inside(p.y * ch + y, sh, endsV) * sw;
                                for (var x = 0; x < cw; x++)
                                {
                                    var q = source[from + Inside(p.x * cw + x, sw, endsU)];
                                    if (bends) { raw[row + x] = srgb == s.Srgb ? q : Encode(s, Read(q, srgb, false)); rawCover[row + x] = 1; }
                                    if (!copy) q = Encode(s, r.Final(Read(q, srgb, s.Normal)));
                                    else if (!s.Alpha) q.a = 255;
                                    px[row + x] = q; cover[row + x] = 1;
                                }
                            }
                        }
                    });
                }
                if (bends) later.AddRange(parts.Where(c => !c.Flat).SelectMany(c => c.Shape.Cells.Select(p => p - c.Shape.Min + c.Place)).Where(to => to.y < s.Rows).Select(to => (r, to)));
            }

            int mw = w, mh = h;
            Texture2D t;
            using (_o.Report.Time("compress")) t = PokoPixels.Compress(w, h, s.Format, true, !s.Srgb, m =>
            {
                if (m > 0)
                {
                    px = PokoPixels.Half(px, cover, mw, mh, s.Srgb, s.Normal, out cover);
                    if (later.Count > 0 && (cw >> m) << m == cw && (ch >> m) << m == ch)
                    {
                        raw = PokoPixels.Half(raw, rawCover, mw, mh, s.Srgb, false, out rawCover);
                        int nx = cw >> m, ny = ch >> m, nw = Math.Max(1, mw / 2);
                        var now = px;
                        Parallel.ForEach(later, l =>
                        {
                            for (var y = 0; y < ny; y++)
                                for (int i = (l.cell.y * ny + y) * nw + l.cell.x * nx, end = i + nx; i < end; i++) now[i] = Encode(s, l.recipe.Final(Read(raw[i], s.Srgb, false)));
                        });
                    }
                    mw = Math.Max(1, mw / 2); mh = Math.Max(1, mh / 2);
                    for (var i = 0; i < px.Length; i++) if (cover[i] == 0) px[i] = neutral;
                    if (mw > 2 && mh > 2) PokoPixels.Spread(px, cover, mw, mh, 2);
                }
                return s.Normal && s.Format == TextureFormat.DXT5 ? px.Select(p => new Color32(255, p.g, 255, p.r)).ToArray() : px;
            });
            if (exact.Count > 0) CopyBlocks(s, t, exact, cw, ch);
            return t;
        }

        /// <summary>True when the compressed blocks of a texture can be taken over: nothing gets painted into it, and it is stored in the same way.</summary>
        bool Exactly(Sheet s, Recipe r, Kind kind) => r.Plain && PokoPixels.IsSrgb(r.Tex) == (s.Colors && !kind.Plain) && PokoPixels.TakesOver(kind.Format, PokoPixels.BlockOf(r.Tex))
            // crunch compression loses more than the format itself, so the image file is better than those blocks
            && !(PokoPixels.IsCrunched(r.Tex) && _o.Detail.ReadsFile(r.Tex));

        static Color32 Encode(Sheet s, Vector4 v)
        {
            var a = s.Alpha || s.Normal ? PokoPixels.ToByte(v.w) : (byte)255;
            return s.Srgb ? new Color32(PokoPixels.ToSrgb(v.x), PokoPixels.ToSrgb(v.y), PokoPixels.ToSrgb(v.z), a) : new Color32(PokoPixels.ToByte(v.x), PokoPixels.ToByte(v.y), PokoPixels.ToByte(v.z), a);
        }

        /// <summary>
        /// Areas that are only moved keep their compressed blocks bit by bit, so they do not lose anything. An area at a half or a quarter
        /// of the size takes everything but its first level from the smaller levels of the original, so it looks the same from further away.
        /// </summary>
        static void CopyBlocks(Sheet s, Texture2D t, List<Exact> exact, int cw, int ch)
        {
            var size = s.Format == TextureFormat.DXT1 || s.Format == TextureFormat.BC4 ? 8 : 16;
            var data = t.GetRawTextureData<byte>();
            var raw = data.ToArray();
            var changed = false;
            foreach (var g in exact.GroupBy(e => (e.Tex, e.Level)))
            {
                var tex = g.Key.Tex;
                bool clampU = tex.wrapModeU != TextureWrapMode.Repeat, clampV = tex.wrapModeV != TextureWrapMode.Repeat;
                var start = 0;
                for (var m = 0; m < t.mipmapCount; m++)
                {
                    int mw = Math.Max(1, t.width >> m), mh = Math.Max(1, t.height >> m), bw = (mw + 3) / 4, bh = (mh + 3) / 4, nx = (cw >> m) / 4, ny = (ch >> m) / 4;
                    if ((cw >> m) % 4 != 0 || (ch >> m) % 4 != 0 || nx == 0 || ny == 0 || mw % 4 != 0 || mh % 4 != 0) break;
                    var blocks = m == 0 && g.Key.Level > 0 ? null : PokoPixels.Blocks(tex, g.Key.Level + m);
                    if (blocks == null && !(m == 0 && g.Key.Level > 0)) break;
                    if (blocks != null)
                    {
                        int sw = Math.Max(1, tex.width >> g.Key.Level + m) / 4, sh = Math.Max(1, tex.height >> g.Key.Level + m) / 4;
                        var fromSize = blocks.Length / (sw * sh);
                        foreach (var e in g)
                        {
                            bool endsU = clampU || !e.Part.CrossU, endsV = clampV || !e.Part.CrossV;
                            foreach (var p in e.Part.Shape.Cells)
                            {
                                var to = p - e.Part.Shape.Min + e.Part.Place;
                                if (to.y >= s.Rows) continue;
                                for (var y = 0; y < ny; y++)
                                    for (var x = 0; x < nx; x++)
                                    {
                                        int fx = p.x * nx + x, fy = p.y * ny + y;
                                        // what lies outside of a texture that does not repeat is only padding
                                        if (endsU && (fx < 0 || fx >= sw) || endsV && (fy < 0 || fy >= sh)) continue;
                                        int a = (Wrap(fy, sh) * sw + Wrap(fx, sw)) * fromSize, b = start + ((to.y * ny + y) * bw + to.x * nx + x) * size;
                                        if (fromSize == size) Buffer.BlockCopy(blocks, a, raw, b, size);
                                        else PokoPixels.ColorBlock(blocks, a + 8, raw, b);
                                    }
                            }
                        }
                        changed = true;
                    }
                    start += bw * bh * size;
                }
            }
            if (changed) data.CopyFrom(raw);
        }
    }
}
