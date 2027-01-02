// A camera that draws without a graphics card, for the before/after pictures of PokoLook. Every material is its plain _Color and can be seen from both
// sides. That is enough to see whether something is missing and what is in front.
using System;
using System.Linq;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public sealed class RenderTexture : Texture
    {
        internal Color32[] Pixels;
        public RenderTexture(int width, int height, int depth) { m_Width = width; m_Height = height; }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format) : this(width, height, depth) { }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format, RenderTextureReadWrite readWrite) : this(width, height, depth) { }
        public RenderTexture(int width, int height, int depth, GraphicsFormat format) : this(width, height, depth) { }
        public RenderTextureFormat format => throw new NotSupportedException();
        public bool sRGB => throw new NotSupportedException();
        public bool useMipMap { get; set; }
        public int antiAliasing { get; set; }
        public static RenderTexture active { get; set; }
        public bool Create() => throw new NotSupportedException();
        public void Release() => Pixels = null;
    }

    public sealed class Camera : Behaviour
    {
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public float fieldOfView { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public bool allowHDR { get; set; }
        public bool allowMSAA { get; set; }
        public CameraType cameraType { get; set; }
        public RenderingPath renderingPath { get; set; }
        public Scene scene { get; set; }
        public RenderTexture targetTexture { get; set; }
        public int cullingMask { get; set; }
        public static Camera main => throw new NotSupportedException();

        /// <summary>Like Unity: solid materials first, and they hide what is behind them. Then the see-through ones by queue and from far to near, measured to the middle of their meshes.</summary>
        public void Render()
        {
            if (!orthographic) throw new NotSupportedException();
            int w = targetTexture.width, h = targetTexture.height;
            var pixels = targetTexture.Pixels = Enumerable.Repeat((Color32)backgroundColor, w * h).ToArray();
            var depth = Enumerable.Repeat(farClipPlane, w * h).ToArray();
            var view = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse;
            var draws = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(false)).Where(r => r.enabled).SelectMany(r =>
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var at = view * r.transform.localToWorldMatrix;
                var far = at.MultiplyPoint3x4(mesh.bounds.center).z;
                return r.sharedMaterials.Select((m, slot) => (m, mesh, slot, at, solid: m.renderQueue < 2500, far));
            });
            foreach (var d in draws.OrderBy(d => d.m.renderQueue).ThenBy(d => d.solid ? 0 : -d.far))
            {
                var color = (Color32)d.m.color;
                var points = d.mesh.vertices.Select(d.at.MultiplyPoint3x4).Select(p => new Vector3((p.x / orthographicSize + 1) * w / 2, (p.y / orthographicSize + 1) * h / 2, p.z)).ToArray();
                var n = d.mesh.GetIndices(d.slot);
                for (var i = 0; i + 2 < n.Length; i += 3)
                {
                    Vector3 a = points[n[i]], b = points[n[i + 1]], c = points[n[i + 2]];
                    var all = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (all == 0) continue;
                    int left = Math.Max(0, (int)Math.Min(a.x, Math.Min(b.x, c.x))), right = Math.Min(w - 1, (int)Math.Max(a.x, Math.Max(b.x, c.x)));
                    int low = Math.Max(0, (int)Math.Min(a.y, Math.Min(b.y, c.y))), high = Math.Min(h - 1, (int)Math.Max(a.y, Math.Max(b.y, c.y)));
                    for (var y = low; y <= high; y++)
                        for (var x = left; x <= right; x++)
                        {
                            float px = x + .5f, py = y + .5f;
                            var ofB = ((px - a.x) * (c.y - a.y) - (py - a.y) * (c.x - a.x)) / all;
                            var ofC = ((b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x)) / all;
                            if (ofB < 0 || ofC < 0 || ofB + ofC > 1) continue;
                            var z = a.z + (b.z - a.z) * ofB + (c.z - a.z) * ofC;
                            if (z < nearClipPlane || z >= depth[y * w + x]) continue;
                            pixels[y * w + x] = color;
                            if (d.solid) depth[y * w + x] = z;
                        }
                }
            }
        }
    }
}
