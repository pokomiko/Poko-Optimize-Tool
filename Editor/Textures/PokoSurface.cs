using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Where a texture lies on the avatar. For every tile of the texture: how many pixels fall on one metre of the surface.
    /// Tiles that no surface uses do not have to keep their detail.
    /// </summary>
    internal sealed class PokoSurface
    {
        public readonly int Columns, Rows;
        /// <summary>Pixels per metre along U and V where the surface has the fewest; zero where nothing is seen.</summary>
        public readonly float[] U, V;

        PokoSurface(int columns, int rows) { Columns = columns; Rows = rows; U = new float[columns * rows]; V = new float[columns * rows]; }

        /// <summary>One material slot that shows the texture, with the change of UV per metre of every triangle. Triangles without a size are left out.</summary>
        internal sealed class Slot : IDisposable
        {
            public Vector2[] Uv; public int[] Triangles; public float[] PerMetreU, PerMetreV;
            /// <summary>The triangles as they lie on the texture. Null when there are none.</summary>
            public Mesh Shape;
            Hash128 _id;
            /// <summary>Equal for equal surfaces.</summary>
            public Hash128 Id
            {
                get
                {
                    if (!_id.isValid) { _id.Append(Uv); _id.Append(Triangles); _id.Append(PerMetreU); _id.Append(PerMetreV); }
                    return _id;
                }
            }
            public void Dispose() { if (Shape) Object.DestroyImmediate(Shape); }

            /// <summary>
            /// The graphics card only draws a triangle where it covers the middle of a pixel. All corners of a button can lie on the same point of a
            /// palette, and that one would not be drawn at all. So the triangles that may be missed come as rectangles around them, already on the texture.
            /// They have all pixels in them that the filter mixes there.
            /// Null when there are none. The caller destroys the result.
            /// </summary>
            public Mesh Thin(Vector4 st, int w, int h, bool clampU, bool clampV)
            {
                // from the middle of a pixel to its corner: a circle of this size always has the middle of a pixel in it
                const float reach = .7072f;
                Vector2 At(int i)
                {
                    var p = new Vector2((Uv[Triangles[i]].x * st.x + st.z) * w, (Uv[Triangles[i]].y * st.y + st.w) * h);
                    if (clampU) p.x = Mathf.Clamp(p.x, 0, w);
                    if (clampV) p.y = Mathf.Clamp(p.y, 0, h);
                    return p;
                }
                var thin = new bool[Triangles.Length / 3];
                Parallel.For(0, thin.Length, t =>
                {
                    Vector2 a = At(t * 3), ab = At(t * 3 + 1) - a, ac = At(t * 3 + 2) - a;
                    // what is no number is not thin
                    thin[t] = Mathf.Abs(ab.x * ac.y - ab.y * ac.x) <= reach * (ab.magnitude + ac.magnitude + (ac - ab).magnitude);
                });
                var points = new List<Vector3>(); var index = new List<int>();
                for (var t = 0; t < thin.Length; t++)
                {
                    if (!thin[t]) continue;
                    Vector2 a = At(t * 3), b = At(t * 3 + 1), c = At(t * 3 + 2), along = b - a;
                    if ((c - b).sqrMagnitude > along.sqrMagnitude) along = c - b;
                    if ((a - c).sqrMagnitude > along.sqrMagnitude) along = a - c;
                    along = along.sqrMagnitude > 1e-12f ? along.normalized : Vector2.right;
                    var up = new Vector2(-along.y, along.x);
                    // the filter mixes pixels that are up to one pixel away in each direction
                    float Around(Vector2 d) => Mathf.Abs(d.x) + Mathf.Abs(d.y);
                    float Min(Vector2 d) => Mathf.Min(Vector2.Dot(a, d), Mathf.Min(Vector2.Dot(b, d), Vector2.Dot(c, d))) - Around(d);
                    float Max(Vector2 d) => Mathf.Max(Vector2.Dot(a, d), Mathf.Max(Vector2.Dot(b, d), Vector2.Dot(c, d))) + Around(d);
                    float x0 = Min(along), x1 = Max(along), y0 = Min(up), y1 = Max(up);
                    // a texture that repeats shows the triangle on every tile it touches
                    int u0 = clampU ? 0 : Mathf.FloorToInt(Min(Vector2.right) / w), u1 = clampU ? 0 : Mathf.FloorToInt(Max(Vector2.right) / w);
                    int v0 = clampV ? 0 : Mathf.FloorToInt(Min(Vector2.up) / h), v1 = clampV ? 0 : Mathf.FloorToInt(Max(Vector2.up) / h);
                    for (var v = v0; v <= v1; v++)
                        for (var u = u0; u <= u1; u++)
                        {
                            var n = points.Count;
                            void Corner(float x, float y) { var p = along * x + up * y; points.Add(new Vector3(p.x / w - u, p.y / h - v)); }
                            Corner(x0, y0); Corner(x1, y0); Corner(x1, y1); Corner(x0, y1);
                            index.Add(n); index.Add(n + 1); index.Add(n + 2); index.Add(n); index.Add(n + 2); index.Add(n + 3);
                        }
                }
                if (points.Count == 0) return null;
                var m = new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(points);
                m.SetIndices(index, MeshTopology.Triangles, 0, true);
                return m;
            }
        }

        /// <param name="uses">Every place the texture is used, with the tiling that applies there.</param>
        public static PokoSurface Of(int w, int h, bool clampU, bool clampV, IEnumerable<(Slot slot, Vector4 st)> uses)
        {
            const int tile = PokoGraphics.Tile;
            var s = new PokoSurface((w + tile - 1) / tile, (h + tile - 1) / tile);
            foreach (var (slot, st) in uses)
            {
                const int pack = 3 * 8192;
                if (slot.Triangles.Length <= pack) { s.Add(slot, st, 0, slot.Triangles.Length, w, h, clampU, clampV); continue; }
                // only the smallest value of every tile counts, so the order does not matter
                Parallel.For(0, (slot.Triangles.Length + pack - 1) / pack, () => new PokoSurface(s.Columns, s.Rows), (p, _, own) =>
                {
                    own.Add(slot, st, p * pack, Math.Min(slot.Triangles.Length, (p + 1) * pack), w, h, clampU, clampV);
                    return own;
                }, own => { lock (s) s.Add(own); });
            }
            return s;
        }

        void Add(PokoSurface o)
        {
            for (var n = 0; n < U.Length; n++)
            {
                if (o.U[n] != 0 && (U[n] == 0 || o.U[n] < U[n])) U[n] = o.U[n];
                if (o.V[n] != 0 && (V[n] == 0 || o.V[n] < V[n])) V[n] = o.V[n];
            }
        }

        void Add(Slot slot, Vector4 st, int first, int end, int w, int h, bool clampU, bool clampV)
        {
            const int tile = PokoGraphics.Tile;
            var s = this;
            for (var i = first; i < end; i += 3)
            {
                float du = Mathf.Max(1e-3f, slot.PerMetreU[i / 3] * Mathf.Abs(st.x) * w), dv = Mathf.Max(1e-3f, slot.PerMetreV[i / 3] * Mathf.Abs(st.y) * h);
                Vector2 At(int v) => new Vector2((slot.Uv[v].x * st.x + st.z) * w / tile, (slot.Uv[v].y * st.y + st.w) * h / tile);
                Vector2 a = At(slot.Triangles[i]), b = At(slot.Triangles[i + 1]), c = At(slot.Triangles[i + 2]);
                // two pixels around the triangle are mixed in by the filter
                const float pad = 2f / tile;
                var min = Vector2.Min(a, Vector2.Min(b, c)) - Vector2.one * pad; var max = Vector2.Max(a, Vector2.Max(b, c)) + Vector2.one * pad;
                int x0 = Mathf.FloorToInt(min.x), x1 = Mathf.FloorToInt(max.x), y0 = Mathf.FloorToInt(min.y), y1 = Mathf.FloorToInt(max.y);
                // a triangle that repeats the whole texture shows every tile
                if (x1 - x0 >= s.Columns && !clampU) { x0 = 0; x1 = s.Columns - 1; }
                if (y1 - y0 >= s.Rows && !clampV) { y0 = 0; y1 = s.Rows - 1; }
                var single = x0 == x1 && y0 == y1;
                for (var y = y0; y <= y1; y++)
                {
                    var ty = clampV ? Mathf.Clamp(y, 0, s.Rows - 1) : (y % s.Rows + s.Rows) % s.Rows;
                    for (var x = x0; x <= x1; x++)
                    {
                        if (!single && !Touches(a, b, c, new Vector2(x + .5f, y + .5f), .5f + pad)) continue;
                        var n = ty * s.Columns + (clampU ? Mathf.Clamp(x, 0, s.Columns - 1) : (x % s.Columns + s.Columns) % s.Columns);
                        if (s.U[n] == 0 || du < s.U[n]) s.U[n] = du;
                        if (s.V[n] == 0 || dv < s.V[n]) s.V[n] = dv;
                    }
                }
            }
        }

        /// <summary>Separating axis test between a triangle and a square.</summary>
        internal static bool Touches(Vector2 a, Vector2 b, Vector2 c, Vector2 center, float half)
        {
            a -= center; b -= center; c -= center;
            if (Mathf.Min(a.x, Mathf.Min(b.x, c.x)) > half || Mathf.Max(a.x, Mathf.Max(b.x, c.x)) < -half || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > half || Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < -half) return false;
            return !Apart(a, b, c, half) && !Apart(b, c, a, half) && !Apart(c, a, b, half);
        }

        static bool Apart(Vector2 a, Vector2 b, Vector2 c, float half)
        {
            var n = new Vector2(a.y - b.y, b.x - a.x);
            float r = half * (Mathf.Abs(n.x) + Mathf.Abs(n.y)), p = Vector2.Dot(n, a), q = Vector2.Dot(n, c);
            return Mathf.Min(p, q) > r || Mathf.Max(p, q) < -r;
        }

        // ---------------------------------------------------------------- size on the avatar

        /// <summary>What an animation can make larger only counts from here on: less than this share of the pixels for one metre that are there now.</summary>
        const float Grown = .67f;

        /// <summary>
        /// The slots of one renderer. The size of every triangle is taken with its present blendshapes and without any; the larger one counts.
        /// Something that is small now and that a blendshape or an animated scale makes much larger counts with that size.
        /// Something that is hidden by a scale of zero counts with the size it has in its mesh.
        /// </summary>
        /// <param name="places">Where everything is on the avatar.</param>
        public static Slot[] SlotsOf(Renderer r, Places places)
        {
            var part = PokoMeshBuilder.Part.Of(r);
            var mesh = part.Mesh;
            var uv = mesh.uv;
            var own = mesh.vertices;
            var slots = new Slot[mesh.subMeshCount];
            var all = Enumerable.Range(0, slots.Length).Select(i => mesh.GetTopology(i) != MeshTopology.Triangles || uv.Length == 0 ? new int[0] : mesh.GetIndices(i)).ToArray();
            float[][] New(float value) => all.Select(x => Enumerable.Repeat(value, x.Length / 3).ToArray()).ToArray();
            float[][] us = New(-1), vs = New(-1), largeU = null, largeV = null;

            void Measure(Vector3[] p, float[][] toU, float[][] toV, bool[] moved)
            {
                for (var i = 0; i < all.Length; i++)
                {
                    int[] of = all[i]; float[] u = toU[i], v = toV[i];
                    Parallel.For(0, u.Length, t =>
                    {
                        int a = of[t * 3], b = of[t * 3 + 1], c = of[t * 3 + 2];
                        if (moved == null || moved[a] || moved[b] || moved[c]) Change(p, uv, a, b, c, ref u[t], ref v[t]);
                    });
                }
            }
            void MeasureLarge(Vector3[] p, bool[] moved) { if (largeU == null) { largeU = New(-1); largeV = New(-1); } Measure(p, largeU, largeV, moved); }

            var skin = r as SkinnedMeshRenderer;
            var pose = new Pose(r, mesh, places);
            var placed = pose.Put(own);
            Measure(placed, us, vs, null);
            var shown = skin ? Shown(skin, mesh, own) : null;
            if (shown != null) Measure(pose.Put(shown), us, vs, null);
            if (places.Large != null && pose.Objects.Any(places.Large.Grows)) MeasureLarge(new Pose(r, mesh, places.Large).Put(shown ?? own), null);
            if (skin && mesh.blendShapeCount > 0 && uv.Length > 0)
            {
                var delta = new Vector3[own.Length]; var moved = new bool[own.Length]; var now = (Vector3[])placed.Clone();
                for (var i = 0; i < mesh.blendShapeCount; i++)
                {
                    mesh.GetBlendShapeFrameVertices(i, mesh.GetBlendShapeFrameCount(i) - 1, delta, null, null);
                    Parallel.For(0, own.Length, v => { moved[v] = delta[v].sqrMagnitude > 1e-12f; now[v] = moved[v] ? pose.Put(v, own[v] + delta[v]) : placed[v]; });
                    MeasureLarge(now, moved);
                }
            }

            for (var i = 0; i < slots.Length; i++)
            {
                int[] of = all[i]; float[] u = us[i], v = vs[i];
                Parallel.For(0, u.Length, t =>
                {
                    if (largeU != null && largeU[i][t] >= 0)
                    {
                        if (u[t] < 0 || largeU[i][t] < u[t] * Grown) u[t] = largeU[i][t];
                        if (v[t] < 0 || largeV[i][t] < v[t] * Grown) v[t] = largeV[i][t];
                    }
                    if (u[t] < 0) Change(own, uv, of[t * 3], of[t * 3 + 1], of[t * 3 + 2], ref u[t], ref v[t]);
                });
                var seen = Enumerable.Range(0, u.Length).Where(t => u[t] >= 0).ToArray();
                if (seen.Length == 0) continue;
                var slot = slots[i] = new Slot { Uv = uv, PerMetreU = seen.Select(t => u[t]).ToArray(), PerMetreV = seen.Select(t => v[t]).ToArray(), Triangles = new int[seen.Length * 3] };
                for (var t = 0; t < seen.Length; t++) Array.Copy(of, seen[t] * 3, slot.Triangles, t * 3, 3);
                slot.Shape = Flatten(slot);
            }
            return slots;
        }

        /// <summary>How fast the UV changes along one triangle.</summary>
        static void Change(Vector3[] p, Vector2[] uv, int a, int b, int c, ref float u, ref float v)
        {
            Vector3 ab = p[b] - p[a], ac = p[c] - p[a];
            var length = ab.magnitude;
            if (length < 1e-6f) return;
            var along = Vector3.Dot(ac, ab) / length;
            var up = Mathf.Sqrt(Mathf.Max(0, ac.sqrMagnitude - along * along));
            if (up * length < 1e-9f) return;                        // less than a thousandth of a square millimetre
            Vector2 x = (uv[b] - uv[a]) / length, y = (uv[c] - uv[a] - x * along) / up;
            float nu = Mathf.Sqrt(x.x * x.x + y.x * y.x), nv = Mathf.Sqrt(x.y * x.y + y.y * y.y);
            if (float.IsNaN(nu) || float.IsNaN(nv)) return;
            if (u < 0 || nu < u) u = nu;
            if (v < 0 || nv < v) v = nv;
        }

        static Mesh Flatten(Slot slot)
        {
            var index = new Dictionary<int, int>();
            var points = new List<Vector3>();
            var triangles = new int[slot.Triangles.Length];
            for (var i = 0; i < triangles.Length; i++)
            {
                var v = slot.Triangles[i];
                if (!index.TryGetValue(v, out var n)) { index[v] = n = points.Count; points.Add(slot.Uv[v]); }
                triangles[i] = n;
            }
            var m = new Mesh { hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(points);
            m.SetIndices(triangles, MeshTopology.Triangles, 0, true);
            return m;
        }

        /// <summary>
        /// Where the objects are on the avatar, no matter where the avatar stands in the scene. Numbers taken from the scene change a little
        /// whenever the avatar is moved, and then nothing that was measured before would be found again.
        /// </summary>
        internal sealed class Places
        {
            readonly Transform _root;
            readonly Dictionary<Transform, Matrix4x4> _known = new Dictionary<Transform, Matrix4x4>();
            readonly Dictionary<Transform, bool> _grows = new Dictionary<Transform, bool>();
            /// <summary>The largest scale that an animation gives an object. Null when the present one counts.</summary>
            readonly Func<Transform, Vector3> _most;
            /// <summary>The same with everything as large as the animations can make it.</summary>
            public readonly Places Large;

            public Places(Transform root, Func<Transform, Vector3> most) : this(root) { Large = new Places(root, most, true); }
            Places(Transform root, Func<Transform, Vector3> most, bool large) : this(root) { _most = most; }

            public Places(Transform root)
            {
                _root = root;
                // lossyScale depends on the place as well
                var scale = root.localScale;
                for (var t = root.parent; t; t = t.parent) scale.Scale(t.localScale);
                _known[root] = Matrix4x4.Scale(scale);
            }

            static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

            /// <summary>True when an animation makes this object, or one above it, much larger than it is now.</summary>
            public bool Grows(Transform t)
            {
                if (!t || t == _root || !t.IsChildOf(_root)) return false;
                if (_grows.TryGetValue(t, out var known)) return known;
                Vector3 now = Abs(t.localScale) / Grown, most = _most(t);
                return _grows[t] = most.x > now.x || most.y > now.y || most.z > now.z || Grows(t.parent);
            }

            Vector3 Scale(Transform t)
            {
                var now = t.localScale;
                if (_most == null) return now;
                var most = Vector3.Max(Abs(now), _most(t));
                return new Vector3(now.x < 0 ? -most.x : most.x, now.y < 0 ? -most.y : most.y, now.z < 0 ? -most.z : most.z);
            }

            public Matrix4x4 Of(Transform t)
            {
                if (_known.TryGetValue(t, out var m)) return m;
                m = !t.IsChildOf(_root) ? _known[_root] * _root.worldToLocalMatrix * t.localToWorldMatrix : Of(t.parent) * Matrix4x4.TRS(t.localPosition, t.localRotation, Scale(t));
                return _known[t] = m;
            }

            /// <summary>Without the last digits. A constraint never gives exactly the same numbers twice.</summary>
            public static Matrix4x4 Even(Matrix4x4 m)
            {
                var most = 0f;
                for (var c = 0; c < 3; c++) for (var r = 0; r < 3; r++) most = Mathf.Max(most, Mathf.Abs(m[r, c]));
                // not at 1, .5 or .25, which are usual scales
                var step = most > 0 ? Mathf.Pow(2, Mathf.Ceil(Mathf.Log(most * 1.3f, 2)) - 17) : 1;
                for (var c = 0; c < 3; c++) for (var r = 0; r < 3; r++) m[r, c] = Mathf.Round(m[r, c] / step) * step;
                for (var r = 0; r < 3; r++) m[r, 3] = Mathf.Round(m[r, 3] * 131072) / 131072;
                return m;
            }
        }

        /// <summary>Puts the vertices of a mesh where its bones have them.</summary>
        sealed class Pose
        {
            readonly Matrix4x4 _own;
            readonly Matrix4x4[] _moves;
            readonly BoneWeight[] _weights;
            /// <summary>Everything that has an influence on the places.</summary>
            public readonly Transform[] Objects;

            public Pose(Renderer r, Mesh mesh, Places places)
            {
                _own = Places.Even(places.Of(r.transform));
                Objects = new[] { r.transform };
                if (!(r is SkinnedMeshRenderer s)) return;
                _weights = mesh.boneWeights;
                if (_weights.Length != mesh.vertexCount) { _weights = null; return; }
                var bones = s.bones;
                // vertices of a missing bone stay where the mesh has them
                _moves = mesh.bindposes.Select((p, i) => i < bones.Length && bones[i] ? Places.Even(places.Of(bones[i]) * p) : _own).ToArray();
                Objects = bones.Where(b => b).ToArray();
            }

            public Vector3 Put(int i, Vector3 p)
            {
                if (_weights == null) return _own.MultiplyPoint3x4(p);
                Matrix4x4 Move(int bone) => bone < _moves.Length ? _moves[bone] : _own;
                var w = _weights[i];
                var to = Vector3.zero;
                if (w.weight0 > 0) to += Move(w.boneIndex0).MultiplyPoint3x4(p) * w.weight0;
                if (w.weight1 > 0) to += Move(w.boneIndex1).MultiplyPoint3x4(p) * w.weight1;
                if (w.weight2 > 0) to += Move(w.boneIndex2).MultiplyPoint3x4(p) * w.weight2;
                if (w.weight3 > 0) to += Move(w.boneIndex3).MultiplyPoint3x4(p) * w.weight3;
                return to;
            }

            public Vector3[] Put(Vector3[] points)
            {
                var all = new Vector3[points.Length];
                Parallel.For(0, all.Length, i => all[i] = Put(i, points[i]));
                return all;
            }
        }

        /// <summary>The vertices with the present blendshapes, or null when there are none.</summary>
        static Vector3[] Shown(SkinnedMeshRenderer s, Mesh mesh, Vector3[] points)
        {
            Vector3[] all = null, delta = null;
            for (var i = 0; i < mesh.blendShapeCount; i++)
            {
                var weight = PokoMeshBuilder.Shown(mesh, i, s.GetBlendShapeWeight(i));
                if (weight == 0) continue;
                if (all == null) { all = (Vector3[])points.Clone(); delta = new Vector3[points.Length]; }
                void Add(int frame, float share)
                {
                    if (share == 0) return;
                    mesh.GetBlendShapeFrameVertices(i, frame, delta, null, null);
                    for (var v = 0; v < all.Length; v++) all[v] += delta[v] * share;
                }
                var next = 0;
                while (next < mesh.GetBlendShapeFrameCount(i) - 1 && mesh.GetBlendShapeFrameWeight(i, next) < weight) next++;
                var to = mesh.GetBlendShapeFrameWeight(i, next);
                if (next == 0) { if (to != 0) Add(0, weight / to); continue; }
                var from = mesh.GetBlendShapeFrameWeight(i, next - 1);
                var part = to > from ? Mathf.Clamp01((weight - from) / (to - from)) : 1;
                Add(next - 1, 1 - part); Add(next, part);
            }
            return all;
        }
    }
}
