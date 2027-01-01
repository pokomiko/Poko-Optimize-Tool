using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Compares how a few meshes look before and after a change. Only the meshes that changed are drawn, in a private scene that is never shown,
    /// and the pictures are thrown away right after the comparison. <see cref="Portraits"/> makes those that the user sees.
    /// </summary>
    internal sealed class PokoLook : IDisposable
    {
        const int Size = 512, Block = 8;
        /// <summary>Largest allowed difference of an 8x8 pixel block, of 255. Below this nothing can be seen.</summary>
        const float Limit = 6f;
        /// <summary>The same when differences in both directions do not cancel each other out. Higher, because edges that move by less than a pixel count here.</summary>
        const float LimitOfAll = 8f;
        static readonly Vector3[] Views = { new Vector3(0, 0, 1), new Vector3(.9f, .25f, .5f), new Vector3(-.3f, -.1f, -1), new Vector3(-1, .1f, .2f) };

        internal sealed class Shots { public Bounds Frame; public readonly List<Color32[]> Images = new List<Color32[]>(); }

        readonly Scene _scene;
        readonly Camera _camera;
        readonly Light _light;
        readonly RenderTexture _target;
        readonly Texture2D _read;
        readonly bool _async;

        public PokoLook() : this(Size, 1, TextureFormat.RGBA32) { }

        /// <param name="smooth">Samples for every pixel, 1 for hard edges.</param>
        PokoLook(int size, int smooth, TextureFormat format)
        {
            _async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            _scene = EditorSceneManager.NewPreviewScene();
            _camera = Make("Camera").AddComponent<Camera>();
            _camera.enabled = false; _camera.scene = _scene; _camera.cameraType = CameraType.Preview;
            _camera.clearFlags = CameraClearFlags.SolidColor; _camera.backgroundColor = new Color(.35f, .4f, .45f, 1);
            _camera.orthographic = true; _camera.allowHDR = false; _camera.allowMSAA = smooth > 1; _camera.renderingPath = RenderingPath.Forward;
            _light = Make("Light").AddComponent<Light>();
            _light.type = LightType.Directional; _light.shadows = LightShadows.None;
            _target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = smooth, hideFlags = HideFlags.HideAndDontSave };
            _camera.targetTexture = _target;
            _read = new Texture2D(size, size, format, false) { hideFlags = HideFlags.HideAndDontSave };
        }

        GameObject Make(string name)
        {
            var g = new GameObject("Poko " + name) { hideFlags = HideFlags.HideAndDontSave };
            SceneManager.MoveGameObjectToScene(g, _scene);
            return g;
        }

        public void Dispose()
        {
            ShaderUtil.allowAsyncCompilation = _async;
            if (_camera) _camera.targetTexture = null;
            PokoPixels.Drop(_target); PokoPixels.Drop(_read);
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
        }

        /// <summary>Pictures of these meshes from several sides in two kinds of light.</summary>
        /// <param name="like">Uses the same camera positions as an earlier set, so both can be compared.</param>
        /// <param name="instead">Material to draw with instead of another one, or null to leave it out.</param>
        public Shots Take(IEnumerable<Renderer> renderers, Shots like = null, Func<Material, Material> instead = null)
        {
            var shots = new Shots();
            var objects = new List<GameObject>();
            var meshes = new List<Mesh>();
            try
            {
                var frame = Put(renderers, instead, objects, meshes);
                shots.Frame = like?.Frame ?? frame;
                var radius = Mathf.Max(.01f, shots.Frame.extents.magnitude);
                _camera.orthographicSize = radius; _camera.nearClipPlane = .01f; _camera.farClipPlane = radius * 6 + 1;
                foreach (var bright in new[] { true, false })
                {
                    _light.intensity = bright ? 1f : .35f;
                    _light.transform.rotation = Quaternion.Euler(bright ? 40 : 10, bright ? 160 : -60, 0);
                    foreach (var v in Views)
                    {
                        var direction = v.normalized;
                        _camera.transform.position = shots.Frame.center + direction * (radius * 3 + .1f);
                        _camera.transform.rotation = Quaternion.LookRotation(-direction, Vector3.up);
                        _camera.Render();
                        Read();
                        shots.Images.Add(_read.GetPixels32());
                    }
                }
            }
            finally
            {
                foreach (var g in objects) Object.DestroyImmediate(g);
                foreach (var m in meshes) Object.DestroyImmediate(m);
            }
            return shots;
        }

        /// <summary>Puts the meshes as they look right now into the private scene, at the place they have in their own scene. Returns the space they take.</summary>
        /// <param name="objects">Gets what was made, also when something fails, and has to be destroyed by the caller. The same for the meshes.</param>
        Bounds Put(IEnumerable<Renderer> renderers, Func<Material, Material> instead, List<GameObject> objects, List<Mesh> meshes)
        {
            var frame = new Bounds();
            foreach (var r in renderers)
            {
                var g = Make(r.name);
                objects.Add(g);
                Mesh mesh;
                g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                if (r is SkinnedMeshRenderer s)
                {
                    mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                    meshes.Add(mesh);
                    // bones place the vertices and turn the normals, the scale of the object itself has no part in that
                    Bake(s, mesh, false);
                    // the draw order of see-through meshes depends on the center of their bounds
                    var from = s.rootBone ? s.rootBone : s.transform;
                    mesh.bounds = Move(g.transform.worldToLocalMatrix * from.localToWorldMatrix, s.localBounds);
                    if (PokoMeshBuilder.Mirrored(s)) Turn(mesh);
                }
                else { mesh = r.GetComponent<MeshFilter>().sharedMesh; g.transform.localScale = r.transform.lossyScale; }
                var materials = r.sharedMaterials;
                if (instead != null)
                {
                    if (!meshes.Contains(mesh)) { mesh = Object.Instantiate(mesh); mesh.hideFlags = HideFlags.HideAndDontSave; meshes.Add(mesh); }
                    materials = materials.Select(instead).ToArray();
                    for (var i = 0; i < mesh.subMeshCount; i++)
                    {
                        // seen from both sides
                        var t = i < materials.Length && materials[i] ? mesh.GetTriangles(i) : Array.Empty<int>();
                        mesh.SetTriangles(t.Concat(t.Reverse()).ToArray(), i, false);
                    }
                }
                // an object that is turned inside of a stretched one is skewed, which one position, rotation and scale can not show
                var rest = g.transform.localToWorldMatrix.inverse * r.transform.localToWorldMatrix;
                if (!(r is SkinnedMeshRenderer) && mesh.isReadable && Skewed(rest))
                {
                    if (!meshes.Contains(mesh)) { mesh = Object.Instantiate(mesh); mesh.hideFlags = HideFlags.HideAndDontSave; meshes.Add(mesh); }
                    var bounds = Move(rest, mesh.bounds); var upright = rest.inverse.transpose;
                    mesh.vertices = mesh.vertices.Select(rest.MultiplyPoint3x4).ToArray();
                    mesh.normals = mesh.normals.Select(n => upright.MultiplyVector(n).normalized).ToArray();
                    mesh.tangents = mesh.tangents.Select(t => { var d = rest.MultiplyVector(t).normalized; return new Vector4(d.x, d.y, d.z, t.w); }).ToArray();
                    if (rest.determinant < 0) Turn(mesh);
                    mesh.bounds = bounds;
                }
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var m = g.AddComponent<MeshRenderer>();
                m.sharedMaterials = materials; m.sortingOrder = r.sortingOrder; m.sortingLayerID = r.sortingLayerID;
                var real = mesh.vertexCount > 0 ? RealBounds(mesh, g.transform.localToWorldMatrix) : new Bounds(g.transform.position, Vector3.zero);
                if (objects.Count == 1) frame = real; else frame.Encapsulate(real);
            }
            return frame;
        }

        /// <summary>Pictures for the user, as PNG files. Every camera looks at a point from a distance and has its light behind it.</summary>
        /// <param name="avatar">Stands upright in the middle of the pictures, because some shaders have light from a fixed side. The views are seen from it.</param>
        public static byte[][] Portraits(Transform avatar, IEnumerable<Renderer> renderers, int size, params (Vector3 at, Quaternion look, float distance)[] views)
        {
            const float angle = 20;
            using (var look = new PokoLook(size, 4, TextureFormat.RGB24))
            {
                var objects = new List<GameObject>(); var meshes = new List<Mesh>();
                try
                {
                    look.Put(renderers, null, objects, meshes);
                    var stand = look.Make("Stand").transform;
                    stand.SetPositionAndRotation(avatar.position, avatar.rotation);
                    foreach (var g in objects) g.transform.SetParent(stand, true);
                    objects.Add(stand.gameObject);
                    stand.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var camera = look._camera;
                    camera.orthographic = false; camera.fieldOfView = angle; camera.backgroundColor = new Color(.56f, .66f, .76f, 1);
                    // together with the light from all around this is as bright as a white picture can be
                    look._light.intensity = .75f;
                    return views.Select(v =>
                    {
                        camera.nearClipPlane = v.distance * .05f; camera.farClipPlane = v.distance * 20;
                        camera.transform.SetPositionAndRotation(v.at - v.look * Vector3.forward * v.distance, v.look);
                        look._light.transform.rotation = v.look * Quaternion.Euler(35, -20, 0);
                        camera.Render();
                        look.Read();
                        return look._read.EncodeToPNG();
                    }).ToArray();
                }
                finally
                {
                    foreach (var g in objects) Object.DestroyImmediate(g);
                    foreach (var m in meshes) Object.DestroyImmediate(m);
                }
            }
        }

        /// <summary>How far away a camera of <see cref="Portraits"/> has to be to see this much above and below its middle.</summary>
        public static float DistanceFor(float half) => half / Mathf.Tan(10 * Mathf.Deg2Rad);

        void Read()
        {
            var active = RenderTexture.active;
            RenderTexture.active = _target;
            _read.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0, false);
            RenderTexture.active = active;
        }

        /// <summary>BakeMesh that also works when bones are missing. Unity puts the vertices of a missing bone at random places, here they stay where the mesh has them.</summary>
        /// <param name="scaled">True for the space of the object with its scale, false for its position and rotation only.</param>
        internal static void Bake(SkinnedMeshRenderer s, Mesh into, bool scaled = true)
        {
            var mesh = s.sharedMesh; var bones = s.bones;
            var binds = mesh ? mesh.bindposes : Array.Empty<Matrix4x4>();
            if (bones.Length >= binds.Length && bones.All(b => b)) { s.BakeMesh(into, scaled); return; }
            // the list can also be shorter than the mesh needs
            if (bones.Length < binds.Length) Array.Resize(ref bones, binds.Length);
            var top = EditorUtility.CreateGameObjectWithHideFlags("Poko Bones", HideFlags.HideAndDontSave, typeof(SkinnedMeshRenderer));
            try
            {
                Place(top.transform, s.transform.localToWorldMatrix);
                for (var i = 0; i < bones.Length; i++)
                {
                    if (bones[i]) continue;
                    var bone = EditorUtility.CreateGameObjectWithHideFlags("Poko Bone", HideFlags.HideAndDontSave).transform;
                    bone.SetParent(top.transform, false);
                    if (i < binds.Length) Place(bone, s.transform.localToWorldMatrix * binds[i].inverse);
                    bones[i] = bone;
                }
                var copy = top.GetComponent<SkinnedMeshRenderer>();
                copy.sharedMesh = mesh; copy.bones = bones; copy.rootBone = s.rootBone; copy.quality = s.quality;
                for (var i = 0; i < mesh.blendShapeCount; i++) copy.SetBlendShapeWeight(i, s.GetBlendShapeWeight(i));
                copy.BakeMesh(into, scaled);
            }
            finally { Object.DestroyImmediate(top); }
        }

        static void Place(Transform t, Matrix4x4 m)
        {
            t.SetPositionAndRotation(m.GetColumn(3), m.rotation);
            var outer = t.parent ? t.parent.lossyScale : Vector3.one; var want = m.lossyScale;
            t.localScale = new Vector3(outer.x == 0 ? 0 : want.x / outer.x, outer.y == 0 ? 0 : want.y / outer.y, outer.z == 0 ? 0 : want.z / outer.z);
        }

        static bool Skewed(Matrix4x4 rest)
        {
            for (var i = 0; i < 16; i++) if (!(Mathf.Abs(rest[i] - (i % 5 == 0 ? 1 : 0)) < 100)) return false;
            for (var i = 0; i < 16; i++) if (Mathf.Abs(rest[i] - (i % 5 == 0 ? 1 : 0)) > .001f) return true;
            return false;
        }

        /// <summary>Lets the triangles face the other way.</summary>
        static void Turn(Mesh mesh)
        {
            for (var i = 0; i < mesh.subMeshCount; i++)
            {
                if (mesh.GetTopology(i) != MeshTopology.Triangles) continue;
                var t = mesh.GetIndices(i);
                for (var k = 0; k + 2 < t.Length; k += 3) (t[k + 1], t[k + 2]) = (t[k + 2], t[k + 1]);
                mesh.SetIndices(t, MeshTopology.Triangles, i, false);
            }
            mesh.tangents = mesh.tangents.Select(t => new Vector4(t.x, t.y, t.z, -t.w)).ToArray();
        }

        static Bounds Move(Matrix4x4 m, Bounds b)
        {
            var r = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
            for (var i = 0; i < 8; i++) r.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1))));
            return r;
        }

        static Bounds RealBounds(Mesh mesh, Matrix4x4 m)
        {
            if (!mesh.isReadable) return Move(m, mesh.bounds);
            var points = mesh.vertices;
            var b = new Bounds(m.MultiplyPoint3x4(points[0]), Vector3.zero);
            for (var i = 1; i < points.Length; i++) b.Encapsulate(m.MultiplyPoint3x4(points[i]));
            return b;
        }

        /// <summary>
        /// The largest difference between two sets, averaged over small blocks. Once with the sign, so that only a real change of the color is left, and once without it,
        /// because a block with the same pixels at other places has the same color. The second one is scaled, so both can be compared with <see cref="Limit"/>.
        /// </summary>
        public float Compare(Shots a, Shots b) => Compare(a, b, out _);

        /// <param name="place">The block with this difference: number of the picture, left and lower border.</param>
        public float Compare(Shots a, Shots b, out Vector3Int place)
        {
            var worst = 0f;
            place = default;
            for (var i = 0; i < a.Images.Count; i++)
            {
                var x = a.Images[i]; var y = b.Images[i];
                for (var by = 0; by < Size; by += Block)
                    for (var bx = 0; bx < Size; bx += Block)
                    {
                        int r = 0, g = 0, l = 0, all = 0;
                        for (var py = 0; py < Block; py++)
                            for (var px = 0; px < Block; px++)
                            {
                                var p = (by + py) * Size + bx + px;
                                int dr = x[p].r - y[p].r, dg = x[p].g - y[p].g, dl = x[p].b - y[p].b;
                                r += dr; g += dg; l += dl;
                                all += Math.Max(Math.Abs(dr), Math.Max(Math.Abs(dg), Math.Abs(dl)));
                            }
                        var d = Mathf.Max(Mathf.Max(Mathf.Abs(r), Mathf.Max(Mathf.Abs(g), Mathf.Abs(l))), all * (Limit / LimitOfAll)) / (Block * Block);
                        if (d > worst) { worst = d; place = new Vector3Int(i, bx, by); }
                    }
            }
            return worst;
        }

        /// <summary>Which of these materials is in front at a place, or null.</summary>
        public Material InFront(IEnumerable<Renderer> renderers, Shots like, Vector3Int place, List<Material> materials)
        {
            // every material gets its own plain color
            Color32 Code(int i) => new Color32((byte)((i + 1) % 6 * 51), (byte)((i + 1) / 6 % 6 * 51), (byte)((i + 1) / 36 % 6 * 51), 255);
            var plain = materials.Take(214).Select((m, i) => new Material(Shader.Find("Unlit/Color")) { color = Code(i), hideFlags = HideFlags.HideAndDontSave }).ToArray();
            var back = _camera.backgroundColor;
            try
            {
                _camera.backgroundColor = Color.black;
                var picture = Take(renderers, like, m => { var i = materials.IndexOf(m); return i < 0 || i >= plain.Length ? null : plain[i]; }).Images[place.x];
                var votes = new int[216];
                for (var y = 0; y < Block; y++)
                    for (var x = 0; x < Block; x++)
                    {
                        var c = picture[(place.z + y) * Size + place.y + x];
                        votes[Mathf.RoundToInt(c.r / 51f) + Mathf.RoundToInt(c.g / 51f) * 6 + Mathf.RoundToInt(c.b / 51f) * 36]++;
                    }
                var best = 0;
                for (var i = 1; i <= plain.Length; i++) if (votes[i] > (best == 0 ? 0 : votes[best])) best = i;
                return best == 0 ? null : materials[best - 1];
            }
            finally
            {
                _camera.backgroundColor = back;
                foreach (var m in plain) Object.DestroyImmediate(m);
            }
        }

        /// <summary>Writes the comparison to the report. False means the change has to be taken back.</summary>
        public bool Judge(PokoReport report, string what, float difference)
        {
            report.LooksChecked++;
            var ok = difference <= Limit;
            if (!ok) report.LooksUndone++;
            report.Debug($"[look] {what}: largest difference {difference:0.0} of 255 -> {(ok ? "kept" : "taken back")}");
            return ok;
        }
    }
}
