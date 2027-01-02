using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>Builds one new mesh out of one or more meshes. The source meshes are only read.</summary>
    internal sealed class PokoMeshBuilder
    {
        internal sealed class Part
        {
            public Mesh Mesh;
            public Transform[] Bones = new Transform[0];
            public float[] Weights = new float[0];                  // current value of every blendshape
            /// <summary>A mesh without bones follows this object. Null for skinned meshes.</summary>
            public Transform Rigid;
            public int[] OutSlot;                                   // new material slot of every source submesh
            public List<int> Bake = new List<int>();                // blendshapes that become part of the mesh
            /// <summary>Optional: for every submesh the move (index into <see cref="Moves"/>) of every vertex.</summary>
            public int[][] Move;
            public List<Vector4> Moves;                             // scale (xy) and offset (zw) for UV0
            /// <summary>For every move the UV channel that receives a copy of the old UV0, for effects that must not move with the texture sheet. Zero for none.</summary>
            public List<int> Keeps;
            /// <summary>The new mesh is drawn from the other side than this one was, see <see cref="Mirrored"/>.</summary>
            public bool Flip;
            /// <summary>Submeshes with a shader that uses the number of a vertex, like fur does for the direction of its strands.</summary>
            public bool[] Numbered;
            /// <summary>Leaves out the skin that a baked shape has shrunk away below the clothes, see <see cref="Shrunk"/>.</summary>
            public bool DropShrunk;
            /// <summary>How many triangles were left out.</summary>
            public int Dropped;

            public static Part Of(Renderer r)
            {
                var skinned = r as SkinnedMeshRenderer;
                var mesh = skinned ? skinned.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
                var materials = r.sharedMaterials;
                var part = new Part { Mesh = mesh, OutSlot = Enumerable.Range(0, mesh.subMeshCount).ToArray() };
                part.Numbered = part.OutSlot.Select(i => i < materials.Length && materials[i] && PokoShader.UsesVertexNumbers(materials[i])).ToArray();
                if (skinned) { part.Bones = skinned.bones; part.Weights = Enumerable.Range(0, mesh.blendShapeCount).Select(i => Shown(mesh, i, skinned.GetBlendShapeWeight(i))).ToArray(); }
                return part;
            }
        }

        /// <summary>VRChat never moves a blendshape further than its last frame, whatever its number says.</summary>
        internal static float Shown(Mesh mesh, int shape, float weight) =>
            Mathf.Clamp(weight, Mathf.Min(0, mesh.GetBlendShapeFrameWeight(shape, 0)), Mathf.Max(0, mesh.GetBlendShapeFrameWeight(shape, mesh.GetBlendShapeFrameCount(shape) - 1)));

        internal sealed class Shape
        {
            public string Name;
            public float Weight;
            public List<(int part, int index)> Sources = new List<(int, int)>();
            /// <summary>Optional: how strong every source is. Empty when all of them count fully.</summary>
            public List<float> Scales = new List<float>();
        }

        public Mesh Mesh;
        public Transform[] Bones;

        /// <summary>
        /// Unity turns the triangles around when the object they are drawn from is mirrored, which means that it has a negative scale.
        /// For skinned meshes that is the root bone, and the object itself when there is none. The other bones do not count.
        /// </summary>
        public static bool Mirrored(Renderer r) => (r is SkinnedMeshRenderer s && s.rootBone ? s.rootBone : r.transform).localToWorldMatrix.determinant < 0;

        public static PokoMeshBuilder Build(PokoUsage usage, string name, List<Part> parts, int slots, List<Shape> shapes)
        {
            var map = new List<(int part, int vertex, int move)>();
            var indices = Enumerable.Range(0, slots).Select(_ => new List<int>()).ToArray();
            for (var p = 0; p < parts.Count; p++)
            {
                var mesh = parts[p].Mesh;
                var seen = new Dictionary<long, int>();
                var gone = parts[p].DropShrunk ? Shrunk(parts[p], p, shapes) : null;
                for (var s = 0; s < mesh.subMeshCount; s++)
                {
                    var move = parts[p].Move?[s];
                    var target = indices[parts[p].OutSlot[s]];
                    var corners = mesh.GetIndices(s);
                    if (gone != null) { var all = corners.Length; corners = Visible(corners, gone); parts[p].Dropped += (all - corners.Length) / 3; }
                    if (parts[p].Flip) for (var i = 0; i + 2 < corners.Length; i += 3) (corners[i + 1], corners[i + 2]) = (corners[i + 2], corners[i + 1]);
                    foreach (var v in corners)
                    {
                        var m = move == null ? -1 : move[v];
                        var key = ((long)m << 32) | (uint)v;
                        if (!seen.TryGetValue(key, out var n)) { seen[key] = n = map.Count; map.Add((p, v, m)); }
                        target.Add(n);
                    }
                }
            }
            KeepNumbers(parts, ref map, indices);

            var result = new Mesh { name = name, indexFormat = map.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            var meshes = parts.Select(p => p.Mesh).ToArray();
            var pos = meshes.Select(m => m.vertices).ToArray();
            var nor = meshes.Select(m => m.normals).ToArray();
            var tan = meshes.Select(m => m.tangents).ToArray();
            for (var p = 0; p < parts.Count; p++)
            {
                BakeShapes(parts[p], pos[p], nor[p], tan[p]);
                if (parts[p].Rigid) Straighten(nor[p], parts[p].Rigid.localToWorldMatrix);
                if (parts[p].Flip) for (var v = 0; v < tan[p].Length; v++) tan[p][v].w = -tan[p][v].w;
            }

            result.SetVertices(map.Select(m => pos[m.part][m.vertex]).ToList());
            if (nor.All(n => n.Length > 0)) result.SetNormals(map.Select(m => nor[m.part][m.vertex]).ToList());
            if (tan.All(t => t.Length > 0)) result.SetTangents(map.Select(m => tan[m.part][m.vertex]).ToList());
            CopyColors(meshes, map, result);
            CopyUvs(parts, meshes, map, result);

            result.subMeshCount = slots;
            for (var s = 0; s < slots; s++) result.SetIndices(indices[s], MeshTopology.Triangles, s, false);
            result.RecalculateBounds();

            var builder = new PokoMeshBuilder { Mesh = result };
            if (parts.Any(p => p.Rigid || p.Bones.Length > 0)) builder.CopyWeights(usage, parts, meshes, map);
            CopyShapes(meshes, map, shapes, result);
            // tells mipmap streaming how large the textures are on this mesh
            result.RecalculateUVDistributionMetrics();
            return builder;
        }

        /// <summary>
        /// The mesh of this part with other slots and UVs, when its vertices can stay as they are. That leaves out the blendshapes, which take most of the time.
        /// Null when a vertex needs two places. Only for a mesh that was built here, because in others there can be vertices and bones that nothing uses.
        /// </summary>
        public static Mesh Repaint(Part part, int slots)
        {
            var mesh = part.Mesh;
            var moves = new int[mesh.vertexCount];
            for (var v = 0; v < moves.Length; v++) moves[v] = -2;
            var indices = Enumerable.Range(0, slots).Select(_ => new List<int>()).ToArray();
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                var move = part.Move?[s];
                var corners = mesh.GetIndices(s);
                foreach (var v in corners)
                {
                    var m = move == null ? -1 : move[v];
                    if (moves[v] == -2) moves[v] = m; else if (moves[v] != m) return null;
                }
                indices[part.OutSlot[s]].AddRange(corners);
            }
            var result = Object.Instantiate(mesh);
            if (moves.Any(m => m >= 0)) CopyUvs(new List<Part> { part }, new[] { mesh }, moves.Select((m, v) => (0, v, m)).ToList(), result);
            result.subMeshCount = slots;
            for (var s = 0; s < slots; s++) result.SetIndices(indices[s], MeshTopology.Triangles, s, false);
            result.RecalculateBounds();
            // tells mipmap streaming how large the textures are on this mesh
            result.RecalculateUVDistributionMetrics();
            return result;
        }

        /// <summary>Puts the vertices of fur back at the places they had in their mesh, so every strand keeps its direction. The others fill the gaps.</summary>
        static void KeepNumbers(List<Part> parts, ref List<(int part, int vertex, int move)> map, List<int>[] indices)
        {
            var wish = new List<(int part, int sub)>();
            for (var p = 0; p < parts.Count; p++)
                for (var s = 0; s < parts[p].Mesh.subMeshCount; s++)
                    if (parts[p].Numbered != null && parts[p].Numbered[s]) wish.Add((p, s));
            if (wish.Count == 0) return;
            var place = Enumerable.Repeat(-1, map.Count).ToArray();
            var who = Enumerable.Repeat(-1, map.Count).ToArray();
            foreach (var (p, s) in wish.OrderByDescending(w => parts[w.part].Mesh.GetIndexCount(w.sub)))
                foreach (var n in indices[parts[p].OutSlot[s]])
                    if (map[n].part == p && place[n] < 0 && map[n].vertex < who.Length && who[map[n].vertex] < 0) { place[n] = map[n].vertex; who[place[n]] = n; }
            var free = 0;
            for (var n = 0; n < place.Length; n++)
            {
                if (place[n] >= 0) continue;
                while (who[free] >= 0) free++;
                place[n] = free; who[free] = n;
            }
            var old = map;
            map = who.Select(n => old[n]).ToList();
            foreach (var list in indices) for (var i = 0; i < list.Count; i++) list[i] = place[list[i]];
        }

        /// <summary>Shaders turn the normals of a stretched object upright again, but bones do not. So that is done here once.</summary>
        static void Straighten(Vector3[] normals, Matrix4x4 at)
        {
            at.SetColumn(3, new Vector4(0, 0, 0, 1));               // directions have no place
            if (Mathf.Abs(at.determinant) < 1e-20f) return;
            var back = at.inverse;
            var turn = back * back.transpose;
            float most = Mathf.Max(turn.m00, Mathf.Max(turn.m11, turn.m22)), least = Mathf.Min(turn.m00, Mathf.Min(turn.m11, turn.m22));
            if (most - least + Mathf.Abs(turn.m01) + Mathf.Abs(turn.m02) + Mathf.Abs(turn.m12) < most * .002f) return;
            for (var i = 0; i < normals.Length; i++) normals[i] = turn.MultiplyVector(normals[i]).normalized;
        }

        /// <summary>
        /// Tells which triangles a baked shape has shrunk away. Bodies have shapes like "Shrink_Arm" that pull the skin together below a sleeve. The name alone
        /// is not enough, because it can also be a slider for a slimmer waist, so the triangle must have lost nearly all of its area as well. Other shapes count too:
        /// one that is baked or still moves can pull the same place apart again, and what was made thin by another one was not shrunk away. Null when nothing was shrunk away.
        /// </summary>
        /// <param name="p">The number of this part in the sources of the shapes that stay.</param>
        static System.Func<int, int, int, bool> Shrunk(Part part, int p, List<Shape> stay)
        {
            var mesh = part.Mesh;
            var shapes = part.Bake.Where(i => IsShrink(mesh.GetBlendShapeName(i))).ToArray();
            // fur needs all of its vertices, see KeepNumbers
            if (shapes.Length == 0 || part.Numbered != null && part.Numbered.Any(n => n)) return null;
            var was = mesh.vertices; var now = mesh.vertices; var other = mesh.vertices; // without shapes, with all baked ones, and with those that do not shrink
            var moved = new bool[was.Length];
            var dv = new Vector3[was.Length];
            foreach (var i in part.Bake)
            {
                mesh.GetBlendShapeFrameVertices(i, 0, dv, null, null);
                var w = part.Weights[i] / mesh.GetBlendShapeFrameWeight(i, 0);
                var shrinks = System.Array.IndexOf(shapes, i) >= 0;
                for (var v = 0; v < dv.Length; v++) { now[v] += dv[v] * w; if (shrinks) moved[v] |= dv[v] != Vector3.zero; else other[v] += dv[v] * w; }
            }
            float Area(Vector3[] at, int a, int b, int c) => Vector3.Cross(at[b] - at[a], at[c] - at[a]).magnitude;
            // a triangle that is only smaller all around can still be seen, so it must be pressed together to less than a tenth in one direction as well
            bool Flat(int a, int b, int c)
            {
                Vector3 x = was[b] - was[a], y = was[c] - was[a], nx = now[b] - now[a], ny = now[c] - now[a];
                float along = x.magnitude; if (along == 0) return false;
                float side = Vector3.Dot(y, x) / along, up = (y - x / along * side).magnitude; if (up == 0) return false;
                Vector3 u = nx / along, v = (ny - u * side) / up;
                float p0 = u.sqrMagnitude, q0 = v.sqrMagnitude, r0 = Vector3.Dot(u, v);
                return (p0 + q0 - Mathf.Sqrt((p0 - q0) * (p0 - q0) + 4 * r0 * r0)) / 2 < .01f;
            }
            var small = new Dictionary<(int, int, int), (float b, float c)>();
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                var corners = mesh.GetIndices(s);
                for (var i = 0; i + 2 < corners.Length; i += 3)
                {
                    int a = corners[i], b = corners[i + 1], c = corners[i + 2];
                    if (moved[a] && moved[b] && moved[c] && Area(now, a, b, c) < Mathf.Min(Area(was, a, b, c), Area(other, a, b, c)) * .1f && Flat(a, b, c)) small[(a, b, c)] = default;
                }
            }
            if (small.Count == 0) return null;
            // how far the shapes that stay can pull two sides of each triangle apart, all of them together
            var all = small.Keys.ToArray();
            foreach (var shape in stay)
            {
                var own = Enumerable.Range(0, shape.Sources.Count).Where(i => shape.Sources[i].part == p).ToArray();
                if (own.Length == 0) continue;
                var most = new (float b, float c)[all.Length];
                for (var f = 0; f < mesh.GetBlendShapeFrameCount(shape.Sources[own[0]].index); f++)
                {
                    var sum = new Vector3[dv.Length];
                    foreach (var i in own)
                    {
                        mesh.GetBlendShapeFrameVertices(shape.Sources[i].index, f, dv, null, null);
                        var scale = i < shape.Scales.Count ? shape.Scales[i] : 1;
                        for (var v = 0; v < dv.Length; v++) sum[v] += dv[v] * scale;
                    }
                    for (var i = 0; i < all.Length; i++)
                    {
                        var (a, b, c) = all[i];
                        most[i] = (Mathf.Max(most[i].b, (sum[b] - sum[a]).magnitude), Mathf.Max(most[i].c, (sum[c] - sum[a]).magnitude));
                    }
                }
                for (var i = 0; i < all.Length; i++) { var (b, c) = small[all[i]]; small[all[i]] = (b + most[i].b, c + most[i].c); }
            }
            foreach (var t in all)
            {
                var (a, b, c) = t; var open = small[t];
                var more = (now[b] - now[a]).magnitude * open.c + (now[c] - now[a]).magnitude * open.b + open.b * open.c;
                if (more >= Area(was, a, b, c) * .02f) small.Remove(t);
            }
            return (a, b, c) => small.ContainsKey((a, b, c));
        }

        internal static bool IsShrink(string shape) => shape.IndexOf("shrink", System.StringComparison.OrdinalIgnoreCase) >= 0 || shape.Contains("シュリンク");

        // ponytail: a material slot is never emptied, because other steps expect something in each. Remove the whole slot if that turns out to matter.
        static int[] Visible(int[] corners, System.Func<int, int, int, bool> gone)
        {
            var left = new List<int>(corners.Length);
            for (var i = 0; i + 2 < corners.Length; i += 3)
                if (!gone(corners[i], corners[i + 1], corners[i + 2])) { left.Add(corners[i]); left.Add(corners[i + 1]); left.Add(corners[i + 2]); }
            return left.Count > 0 ? left.ToArray() : corners;
        }

        static void BakeShapes(Part part, Vector3[] pos, Vector3[] nor, Vector4[] tan)
        {
            if (part.Bake.Count == 0) return;
            var mesh = part.Mesh;
            var dv = new Vector3[mesh.vertexCount]; var dn = new Vector3[mesh.vertexCount]; var dt = new Vector3[mesh.vertexCount];
            foreach (var i in part.Bake)
            {
                var w = part.Weights[i] / mesh.GetBlendShapeFrameWeight(i, 0);
                mesh.GetBlendShapeFrameVertices(i, 0, dv, dn, dt);
                for (var v = 0; v < pos.Length; v++)
                {
                    pos[v] += dv[v] * w;
                    if (nor.Length > 0) nor[v] += dn[v] * w;
                    if (tan.Length > 0) { var t = dt[v] * w; tan[v] += new Vector4(t.x, t.y, t.z, 0); }
                }
            }
        }

        static void CopyColors(Mesh[] meshes, List<(int part, int vertex, int move)> map, Mesh result)
        {
            if (!meshes.Any(m => m.HasVertexAttribute(VertexAttribute.Color))) return;
            if (meshes.All(m => !m.HasVertexAttribute(VertexAttribute.Color) || m.GetVertexAttributeFormat(VertexAttribute.Color) == VertexAttributeFormat.UNorm8))
            {
                var col = meshes.Select(m => m.colors32).ToArray();
                var white = new Color32(255, 255, 255, 255);
                result.SetColors(map.Select(m => col[m.part].Length > 0 ? col[m.part][m.vertex] : white).ToList());
            }
            else
            {
                var col = meshes.Select(m => m.colors).ToArray();
                result.SetColors(map.Select(m => col[m.part].Length > 0 ? col[m.part][m.vertex] : Color.white).ToList());
            }
        }

        static void CopyUvs(List<Part> parts, Mesh[] meshes, List<(int part, int vertex, int move)> map, Mesh result)
        {
            for (var channel = 0; channel < 8; channel++)
            {
                var attribute = (VertexAttribute)((int)VertexAttribute.TexCoord0 + channel);
                var keep = channel > 0 && parts.Any(p => p.Keeps != null && p.Keeps.Contains(channel));
                if (!keep && !meshes.Any(m => m.HasVertexAttribute(attribute))) continue;
                var dimension = Mathf.Max(keep ? 2 : 0, meshes.Max(m => m.HasVertexAttribute(attribute) ? m.GetVertexAttributeDimension(attribute) : 0));
                var source = new List<Vector4>[meshes.Length]; var main = new List<Vector4>[meshes.Length];
                for (var i = 0; i < meshes.Length; i++)
                {
                    source[i] = new List<Vector4>(); main[i] = new List<Vector4>();
                    if (keep) meshes[i].GetUVs(0, main[i]);
                    // a mesh without this channel shows its last existing one, so copy that
                    for (var c = channel; c >= 0 && source[i].Count == 0; c--) meshes[i].GetUVs(c, source[i]);
                }
                var values = new List<Vector4>(map.Count);
                foreach (var m in map)
                {
                    // some vertices that move keep a copy of their old position here; what the others have in this channel stays
                    var from = keep && m.move >= 0 && parts[m.part].Keeps?[m.move] == channel ? main[m.part] : source[m.part];
                    var v = from.Count > 0 ? from[m.vertex] : Vector4.zero;
                    if (channel == 0 && m.move >= 0) { var t = parts[m.part].Moves[m.move]; v.x = v.x * t.x + t.z; v.y = v.y * t.y + t.w; }
                    values.Add(v);
                }
                if (dimension <= 2) result.SetUVs(channel, values.Select(v => new Vector2(v.x, v.y)).ToList());
                else if (dimension == 3) result.SetUVs(channel, values.Select(v => new Vector3(v.x, v.y, v.z)).ToList());
                else result.SetUVs(channel, values);
            }
        }

        void CopyWeights(PokoUsage usage, List<Part> parts, Mesh[] meshes, List<(int part, int vertex, int move)> map)
        {
            var bones = new List<Transform>();
            var bind = new List<Matrix4x4>();
            var index = new Dictionary<(Transform, Matrix4x4), int>();
            int Bone(Transform t, Matrix4x4 m)
            {
                if (index.TryGetValue((t, m), out var b)) return b;
                index[(t, m)] = b = bones.Count; bones.Add(t); bind.Add(m);
                return b;
            }
            var data = new List<(byte[] per, BoneWeight1[] all, int[] start, Matrix4x4[] bind)>();
            // the new place of every bone of a part, so that it is only looked up once and not for every weight
            var places = parts.Select(p => Enumerable.Repeat(-1, p.Rigid ? 1 : p.Bones.Length).ToArray()).ToArray();
            for (var p = 0; p < parts.Count; p++)
            {
                if (parts[p].Rigid) { data.Add(default); continue; }
                var per = meshes[p].GetBonesPerVertex().ToArray();
                var start = new int[per.Length];
                for (int v = 0, n = 0; v < per.Length; v++) { start[v] = n; n += per[v]; }
                data.Add((per, meshes[p].GetAllBoneWeights().ToArray(), start, meshes[p].bindposes));
            }
            var outPer = new byte[map.Count];
            var outAll = new List<BoneWeight1>(map.Count * 4);
            for (var i = 0; i < map.Count; i++)
            {
                var part = parts[map[i].part];
                var place = places[map[i].part];
                if (part.Rigid)
                {
                    if (place[0] < 0) place[0] = Bone(part.Rigid, Matrix4x4.identity);
                    outAll.Add(new BoneWeight1 { boneIndex = place[0], weight = 1 }); outPer[i] = 1; continue;
                }
                var d = data[map[i].part];
                byte kept = 0;
                for (var k = 0; k < d.per[map[i].vertex]; k++)
                {
                    var w = d.all[d.start[map[i].vertex] + k];
                    if (w.weight <= 0 && k > 0) continue;
                    if (place[w.boneIndex] < 0) place[w.boneIndex] = Bone(part.Bones[w.boneIndex], d.bind[w.boneIndex]);
                    outAll.Add(new BoneWeight1 { boneIndex = place[w.boneIndex], weight = w.weight });
                    kept++;
                }
                outPer[i] = kept;
            }
            // Unity gives every vertex with few bones the first bone of the list as well, with no weight. That is harmless, unless the scale of this bone
            // is animated to "not a number": Modular Avatar hides parts of a mesh that way, and then these vertices would vanish too
            if (bones.Count > 0 && Bad(bones[0]))
            {
                var safe = bones.FindIndex(b => !Bad(b));
                for (var p = 0; p < parts.Count && safe < 0; p++)
                    for (var b = 0; b < parts[p].Bones.Length && b < meshes[p].bindposeCount && safe < 0; b++)
                        if (!Bad(parts[p].Bones[b])) safe = Bone(parts[p].Bones[b], data[p].bind[b]);
                if (safe > 0)
                {
                    (bones[0], bones[safe]) = (bones[safe], bones[0]); (bind[0], bind[safe]) = (bind[safe], bind[0]);
                    for (var i = 0; i < outAll.Count; i++) { var w = outAll[i]; if (w.boneIndex != 0 && w.boneIndex != safe) continue; w.boneIndex = safe - w.boneIndex; outAll[i] = w; }
                }
            }
            bool Bad(Transform t) => !t || usage.IsScaled(t);
            Mesh.bindposes = bind.ToArray();
            using (var a = new NativeArray<byte>(outPer, Allocator.Temp))
            using (var b = new NativeArray<BoneWeight1>(outAll.ToArray(), Allocator.Temp))
                Mesh.SetBoneWeights(a, b);
            Bones = bones.ToArray();
        }

        static void CopyShapes(Mesh[] meshes, List<(int part, int vertex, int move)> map, List<Shape> shapes, Mesh result)
        {
            if (shapes.Count == 0) return;
            var dv = meshes.Select(m => new Vector3[m.vertexCount]).ToArray();
            var dn = meshes.Select(m => new Vector3[m.vertexCount]).ToArray();
            var dt = meshes.Select(m => new Vector3[m.vertexCount]).ToArray();
            var parts = map.Select(m => m.part).ToArray(); var vertices = map.Select(m => m.vertex).ToArray();
            var ov = new Vector3[map.Count]; var on = new Vector3[map.Count]; var ot = new Vector3[map.Count];
            foreach (var shape in shapes)
            {
                var first = shape.Sources[0];
                var bySource = shape.Sources.Select((s, i) => (s.part, s.index, scale: i < shape.Scales.Count ? shape.Scales[i] : 1f)).GroupBy(s => s.part).ToDictionary(g => g.Key, g => g.Select(s => (s.index, s.scale)).ToArray());
                for (var f = 0; f < meshes[first.part].GetBlendShapeFrameCount(first.index); f++)
                {
                    System.Array.Clear(ov, 0, ov.Length); System.Array.Clear(on, 0, on.Length); System.Array.Clear(ot, 0, ot.Length);
                    foreach (var s in bySource)
                        foreach (var (shapeIndex, scale) in s.Value)
                        {
                            meshes[s.Key].GetBlendShapeFrameVertices(shapeIndex, f, dv[s.Key], dn[s.Key], dt[s.Key]);
                            Vector3[] fv = dv[s.Key], fn = dn[s.Key], ft = dt[s.Key];
                            const int pack = 4096;
                            Parallel.For(0, (parts.Length + pack - 1) / pack, n =>
                            {
                                for (int i = n * pack, end = System.Math.Min(parts.Length, i + pack); i < end; i++)
                                {
                                    if (parts[i] != s.Key) continue;
                                    var v = vertices[i];
                                    ov[i] += fv[v] * scale; on[i] += fn[v] * scale; ot[i] += ft[v] * scale;
                                }
                            });
                        }
                    result.AddBlendShapeFrame(shape.Name, meshes[first.part].GetBlendShapeFrameWeight(first.index, f), ov, on, ot);
                }
            }
        }
    }
}
