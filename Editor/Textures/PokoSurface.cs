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

        /// <summary>
        /// The slots of one renderer. The size of every triangle is taken with its present blendshapes and without any; the larger one counts.
        /// Something that is hidden by a scale of zero counts with the size it has in its mesh.
        /// </summary>
        /// <param name="places">Where everything is on the avatar.</param>
        public static Slot[] SlotsOf(Renderer r, Places places)
        {
            var part = PokoMeshBuilder.Part.Of(r);
            var mesh = part.Mesh;
            var uv = mesh.uv;
            var own = mesh.vertices;
            var shapes = r is SkinnedMeshRenderer s ? Skinned(s, mesh, places) : new[] { Placed((Vector3[])own.Clone(), Places.Even(places.Of(r.transform))) };
            var slots = new Slot[mesh.subMeshCount];
            for (var i = 0; i < slots.Length; i++)
            {
                if (mesh.GetTopology(i) != MeshTopology.Triangles || uv.Length == 0) continue;
                var all = mesh.GetIndices(i);
                var count = all.Length / 3;
                float[] us = new float[count], vs = new float[count];
                Parallel.For(0, count, t =>
                {
                    int a = all[t * 3], b = all[t * 3 + 1], c = all[t * 3 + 2];
                    float u = -1, v = -1;
                    foreach (var p in shapes) Change(p, uv, a, b, c, ref u, ref v);
                    if (u < 0) Change(own, uv, a, b, c, ref u, ref v);
                    us[t] = u; vs[t] = v;
                });
                var seen = Enumerable.Range(0, count).Where(t => us[t] >= 0).ToArray();
                if (seen.Length == 0) continue;
                var slot = slots[i] = new Slot { Uv = uv, PerMetreU = seen.Select(t => us[t]).ToArray(), PerMetreV = seen.Select(t => vs[t]).ToArray(), Triangles = new int[seen.Length * 3] };
                for (var t = 0; t < seen.Length; t++) Array.Copy(all, seen[t] * 3, slot.Triangles, t * 3, 3);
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
            public Places(Transform root)
            {
                _root = root;
                // lossyScale depends on the place as well
                var scale = root.localScale;
                for (var t = root.parent; t; t = t.parent) scale.Scale(t.localScale);
                _known[root] = Matrix4x4.Scale(scale);
            }


            public Matrix4x4 Of(Transform t)
            {
                if (_known.TryGetValue(t, out var m)) return m;
                m = !t.IsChildOf(_root) ? _known[_root] * _root.worldToLocalMatrix * t.localToWorldMatrix : Of(t.parent) * Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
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

        static Vector3[] Placed(Vector3[] points, Matrix4x4 m)
        {
            Parallel.For(0, points.Length, i => points[i] = m.MultiplyPoint3x4(points[i]));
            return points;
        }

        /// <summary>The mesh in its present pose with all blendshapes at zero, and as it is shown now when that is different.</summary>
        static Vector3[][] Skinned(SkinnedMeshRenderer s, Mesh mesh, Places places)
        {
            var weights = mesh.boneWeights;
            var bones = s.bones;
            var poses = mesh.bindposes;
            var points = mesh.vertices;
            var own = Places.Even(places.Of(s.transform));
            // vertices of a missing bone stay where the mesh has them
            var moves = poses.Select((p, i) => i < bones.Length && bones[i] ? Places.Even(places.Of(bones[i]) * p) : own).ToArray();
            Matrix4x4 Move(int bone) => bone < moves.Length ? moves[bone] : own;
            var shown = Shown(s, mesh, points);
            Vector3[] Put(Vector3[] all)
            {
                if (weights.Length != all.Length) return Placed(all, own);
                Parallel.For(0, all.Length, i =>
                {
                    var w = weights[i]; var p = all[i];
                    var to = Vector3.zero;
                    if (w.weight0 > 0) to += Move(w.boneIndex0).MultiplyPoint3x4(p) * w.weight0;
                    if (w.weight1 > 0) to += Move(w.boneIndex1).MultiplyPoint3x4(p) * w.weight1;
                    if (w.weight2 > 0) to += Move(w.boneIndex2).MultiplyPoint3x4(p) * w.weight2;
                    if (w.weight3 > 0) to += Move(w.boneIndex3).MultiplyPoint3x4(p) * w.weight3;
                    all[i] = to;
                });
                return all;
            }
            return shown == null ? new[] { Put(points) } : new[] { Put(points), Put(shown) };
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
