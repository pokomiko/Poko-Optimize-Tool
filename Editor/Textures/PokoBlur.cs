using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Many matcaps and some shadow masks are blurred by a setting: the shader reads small mip levels then, however near the surface is.
    /// Which ones depends on the size of the texture, so a smaller version would look blurrier. Here the level that is read becomes the first one.
    /// Its blocks are taken over as they are and nothing changes on the surface; only the larger levels, which can never be seen, are gone.
    /// A mask that could move to a sheet gets its blur drawn in instead, because the setting would mean something else there.
    /// </summary>
    internal sealed class PokoBlur
    {
        /// <summary>One blurred texture of one material.</summary>
        sealed class Use
        {
            public Material M;
            public string Name;
            public PokoShader.Blur Blur;
            public Texture2D Tex;
            /// <summary>The first level of the new texture, or its size when the blur is drawn.</summary>
            public int Level;
            /// <summary>What the setting has to be then.</summary>
            public float Value;
            public bool Drawn;
            /// <summary>The number of the level, or the width.</summary>
            public float At;
            /// <summary>The level that is read from the original, with the share of the next one behind the point.</summary>
            public float Read;
            /// <summary>The setting of the original material.</summary>
            public float Was;
            public (Texture2D, int, float) Key => (Tex, Level, Drawn ? At : -1);
        }

        readonly PokoOptimizer _o;
        readonly Dictionary<(Texture2D t, int level, float at), Texture2D> _made = new Dictionary<(Texture2D, int, float), Texture2D>();
        /// <summary>What every new texture was made for, also for later versions of it.</summary>
        readonly Dictionary<Texture2D, Use> _from = new Dictionary<Texture2D, Use>();
        /// <summary>Textures that something reads from their first level on, so they stay.</summary>
        readonly HashSet<Texture2D> _whole = new HashSet<Texture2D>();
        readonly HashSet<Texture2D> _drafts = new HashSet<Texture2D>();
        public PokoBlur(PokoOptimizer o) { _o = o; }

        /// <summary>The texture of the avatar that has gone when this one has gone. Null when that one stays.</summary>
        public Texture2D Original(Texture2D t) => !_from.TryGetValue(t, out var u) ? t : _whole.Contains(u.Tex) ? null : u.Tex;
        public bool IsDraft(Texture2D t) => _drafts.Contains(t);
        /// <summary>Another version takes the place of a new texture.</summary>
        public void Follow(Texture2D old, Texture2D now) { if (_from.TryGetValue(old, out var u)) _from[now] = u; }

        /// <summary>Returns true when materials were replaced.</summary>
        public bool Run(PokoMaterials materials)
        {
            var kept = new HashSet<Texture>(_o.Settings.KeptTextures.Where(t => t));
            var animated = PokoFormats.Materials(_o, out var locked);
            // a drawn blur is stored without a format, so it needs the step that finds one
            var draw = _o.Options.PackTextures && _o.Options.CompactFormats && !PokoPixels.Mobile;
            var uses = new List<Use>();
            foreach (var m in animated.Keys.Concat(locked).Distinct())
            {
                var s = PokoShader.Of(m);
                if (!animated.TryGetValue(m, out var set)) set = new HashSet<string>();
                foreach (var n in m.GetTexturePropertyNames())
                {
                    if (!m.HasProperty(n) || !(m.GetTexture(n) is Texture2D t) || !t || s.HasNoEffect(m, n, set)) continue;
                    var b = s.BlurOf(m, n, set);
                    var stays = b == null || b.Varies(m) || set.Contains(b.Setting) || b.Unless != null && set.Contains(b.Unless);
                    if (stays || locked.Contains(m) || kept.Contains(t) || !Readable(t) || !s.CanChange(m)) _whole.Add(t);
                    else uses.Add(Read(new Use { M = m, Name = n, Blur = b, Tex = t }, draw && !s.FollowsNoUv(m, n)));
                }
            }
            _whole.UnionWith(uses.Where(u => u.Level == 0 && !u.Drawn).Select(u => u.Tex));
            Share(uses);
            // the full version stays when something else reads it, and then the first smaller level is not worth a texture of its own
            using (var graphics = new PokoGraphics())
                foreach (var u in uses.Where(u => u.Drawn ? !Make(u, graphics) : u.Level == 1 && _whole.Contains(u.Tex) || u.Level > 0 && !Make(u, graphics)).ToArray()) { _whole.Add(u.Tex); uses.Remove(u); }
            uses.RemoveAll(u => u.Level == 0 && !u.Drawn && u.Value == u.Was);
            if (uses.Count == 0) return false;
            var own = new Dictionary<Material, Material>();
            foreach (var u in uses)
            {
                if (!own.TryGetValue(u.M, out var m)) own[u.M] = m = _o.Store.Made(u.M) ? u.M : _o.Store.Add(PokoMaterials.Copy(u.M), u.M.name);
                if (_made.TryGetValue(u.Key, out var t)) { m.SetTexture(u.Name, t); _from[t] = u; }
                m.SetFloat(u.Blur.Setting, u.Value);
            }
            materials.Replace(own.Where(kv => kv.Key != kv.Value).ToDictionary(kv => kv.Key, kv => kv.Value));
            foreach (var g in _from.GroupBy(kv => kv.Value.Tex)) _o.Report.Debug("[blur] " + g.Key.name + " " + Size(g.Key) + (_whole.Contains(g.Key) ? " (also used without a blur)" : "") + " -> " + string.Join(", ", g.Select(kv => Size(kv.Key) + (IsDraft(kv.Key) ? " drawn" : ""))));
            return true;
        }

        static string Size(Texture2D t) => t.width + "x" + t.height + " " + t.format;

        /// <summary>
        /// A drawn blur can need more memory than the original when it stays on its own. Then the original and its setting come back.
        /// Those that moved to a sheet stand in the line of that sheet, the others are listed here.
        /// </summary>
        public void Finish()
        {
            if (_from.Count == 0) return;
            var left = new HashSet<Texture2D>();
            foreach (var m in _o.Root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct())
                foreach (var n in m.GetTexturePropertyNames())
                {
                    if (!m.HasProperty(n) || !(m.GetTexture(n) is Texture2D t) || !t || !_from.TryGetValue(t, out var u)) continue;
                    var b = u.Drawn && (_whole.Contains(u.Tex) || PokoPixels.Bytes(t) >= PokoPixels.Bytes(u.Tex)) ? PokoShader.Of(m).Blurs.FirstOrDefault(x => x.Texture == n) : null;
                    if (b == null) { left.Add(t); continue; }
                    m.SetTexture(n, u.Tex);
                    m.SetFloat(b.Setting, u.Was);
                }
            if (left.Count == 0) return;
            int count = 0; long saved = 0;
            foreach (var g in left.GroupBy(t => _from[t].Tex))
            {
                var stays = _whole.Contains(g.Key);
                count++;
                saved += (stays ? 0 : PokoPixels.Bytes(g.Key)) - g.Sum(PokoPixels.Bytes);
                _o.Report.Textures.Add(new PokoTextureLine("", new[] { g.Key }, stays ? g.Append(g.Key) : g));
            }
            _o.Report.Done(PokoZone.Texture, "log.blur", count, (saved / 1048576f).ToString("0.0"));
        }

        /// <summary>True when every pixel of a level can be taken over without a loss.</summary>
        public static bool Readable(Texture2D t) => PokoPixels.IsPlainRange(t) && (PokoPixels.IsCompressed(t) || PokoPixels.BitsPerPixel(t) <= 32 && !t.graphicsFormat.ToString().Contains("16") && !t.graphicsFormat.ToString().Contains("10"));

        /// <summary>
        /// Materials can blur the same texture more or less. One texture from the first level that any of them reads is smaller than one for each of them.
        /// Levels smaller than a compressed block can not be taken over as they are, so whoever reads those gets its own.
        /// </summary>
        void Share(List<Use> uses)
        {
            bool Exact(Use u) => Math.Min(u.Tex.width, u.Tex.height) >> Mathf.CeilToInt(u.Read - .004f) >= 4;
            foreach (var g in uses.Where(u => !u.Drawn && u.Level > (_whole.Contains(u.Tex) ? 1 : 0) && Exact(u)).GroupBy(u => u.Tex))
            {
                var level = g.Min(u => u.Level);
                foreach (var u in g.Where(u => u.Level > level)) { u.Level = level; u.Value = Left(u); }
            }
        }

        /// <summary>What the setting has to be so that a texture which starts with the level of this use looks the same.</summary>
        static float Left(Use u)
        {
            var rest = u.Read - u.Level > .004f ? u.Read - u.Level : 0;
            if (u.Blur.Kind == PokoShader.BlurKind.Width) return u.Was;
            return u.Blur.Kind != PokoShader.BlurKind.Share ? rest : rest == 0 ? 1 : 1 - rest / (Last(u.Tex) - u.Level);
        }

        static int Last(Texture2D t) => Mathf.FloorToInt(Mathf.Log(Mathf.Max(t.width, t.height), 2) + 1e-4f);

        /// <summary>Finds the first level that is read, and what the setting has to be when the texture starts with that one.</summary>
        static Use Read(Use u, bool draw)
        {
            var kind = u.Blur.Kind;
            float w = u.Tex.width, h = u.Tex.height, value = u.Was = u.Blur.Value(u.M);
            var wide = kind == PokoShader.BlurKind.Width;
            u.At = kind == PokoShader.BlurKind.Share ? (1 - value) * Last(u.Tex) : value;
            // graphics cards do not agree on the level for a width, this is the first one that any of them takes
            var level = u.Read = Mathf.Clamp(wide ? Mathf.Log(Mathf.Max(1e-9f, value * Mathf.Sqrt(w * w + h * h)), 2) : u.At, 0, u.Tex.mipmapCount - 1);
            u.Level = Mathf.FloorToInt(level + (wide ? 0 : .004f));
            var rest = level - u.Level > .004f ? level - u.Level : 0;
            u.Drawn = draw && (wide || rest > 0);
            // the mixture of two levels has more corners than either of them
            if (u.Drawn) u.Level = Mathf.Max(0, u.Level - 2);
            u.Value = u.Drawn ? u.Blur.None : Left(u);
            return u;
        }

        /// <summary>The new texture for a use, or null when it would not be smaller.</summary>
        Texture2D Make(Use u, PokoGraphics graphics)
        {
            if (_made.TryGetValue(u.Key, out var copy)) return copy;
            copy = New(u, graphics);
            if (u.Drawn) _drafts.Add(copy);
            else if (PokoPixels.Bytes(copy) >= PokoPixels.Bytes(u.Tex)) { _o.Store.Drop(copy); copy = null; }
            return _made[u.Key] = copy;
        }

        Texture2D New(Use u, PokoGraphics graphics)
        {
            var t = u.Tex;
            int w = Math.Max(1, t.width >> u.Level), h = Math.Max(1, t.height >> u.Level);
            var copy = !u.Drawn && PokoPixels.BlockOf(t) != PokoPixels.Block.None && w >= 4 && h >= 4 ? PokoFormats.Exact(t, u.Level, PokoPixels.WithoutCrunch(t.format), false, null) : null;
            if (!copy)
            {
                Color32[] px = null;
                int pw = 0, ph = 0;
                copy = PokoPixels.Compress(w, h, TextureFormat.RGBA32, true, !PokoPixels.IsSrgb(t), m =>
                {
                    int mw = Math.Max(1, w >> m), mh = Math.Max(1, h >> m);
                    // some textures end before the last level
                    px = u.Drawn && m == 0 ? graphics.Blurred(t, w, h, u.At, u.Blur.Kind == PokoShader.BlurKind.Width, u.Blur.Own) :
                        !u.Drawn && u.Level + m < t.mipmapCount ? PokoPixels.Decode(t, u.Level + m) : PokoPixels.Average(px, pw, ph, mw, mh, PokoPixels.IsSrgb(t), false);
                    pw = mw; ph = mh;
                    return px;
                });
            }
            copy.Apply(false, false);
            copy.wrapModeU = t.wrapModeU; copy.wrapModeV = t.wrapModeV;
            copy.filterMode = t.filterMode; copy.anisoLevel = t.anisoLevel; copy.mipMapBias = t.mipMapBias;
            PokoPixels.SetFlag(copy, copy.mipmapCount > 1, false);
            return _o.Store.Add(copy, t.name);
        }
    }
}
