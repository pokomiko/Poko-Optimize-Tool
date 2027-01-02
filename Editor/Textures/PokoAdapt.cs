using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// A PC and a Quest read different texture formats. Unity makes the right one from every image file, but the textures of a clone are finished:
    /// they have the format of the platform that was active when it was made. When the clone is uploaded for the other one, they are converted.
    /// </summary>
    internal static class PokoAdapt
    {
        /// <summary>True when this platform can read the format without unpacking it, which would take many times the memory.</summary>
        public static bool Suits(TextureFormat format, bool mobile)
        {
            var name = format.ToString();
            var phone = name.StartsWith("ASTC", StringComparison.Ordinal) || name.StartsWith("ETC", StringComparison.Ordinal) || name.StartsWith("EAC", StringComparison.Ordinal) || name.StartsWith("PVRTC", StringComparison.Ordinal);
            var pc = name.StartsWith("DXT", StringComparison.Ordinal) || name.StartsWith("BC", StringComparison.Ordinal);
            return mobile ? !pc : !phone;
        }

        /// <summary>The textures made by this tool that are in a format for the other platform.</summary>
        public static HashSet<Texture2D> Wrong(GameObject root, bool mobile) => new HashSet<Texture2D>(Materials(root).SelectMany(Of).Where(t => !Suits(t.format, mobile)));

        static IEnumerable<Material> Materials(GameObject root) => root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct();

        static IEnumerable<Texture2D> Of(Material m) => m.GetTexturePropertyNames().Where(m.HasProperty).Select(m.GetTexture).OfType<Texture2D>()
            .Where(t => t && PokoInfo.PlaceOf(AssetDatabase.GetAssetPath(t)) != null);

        /// <summary>Gives the avatar converted copies. Returns the new texture for every old one.</summary>
        public static Dictionary<Texture2D, Texture2D> Run(GameObject root, PokoStore store, bool mobile)
        {
            var made = new Dictionary<Texture2D, Texture2D>();
            var wrong = Wrong(root, mobile);
            if (wrong.Count == 0) return made;
            var own = new Dictionary<Material, Material>();
            using (PokoPixels.FullSize())
            foreach (var m in Materials(root).ToArray())
            {
                if (!Of(m).Any(wrong.Contains)) continue;
                var copy = own[m] = store.Add(PokoMaterials.Copy(m), m.name);
                var normals = new HashSet<string>(PokoShader.Of(m).Sheets(m).Where(s => s.Normal).Select(s => s.Name));
                foreach (var n in m.GetTexturePropertyNames())
                {
                    if (!m.HasProperty(n) || !(m.GetTexture(n) is Texture2D t) || !wrong.Contains(t)) continue;
                    if (!made.TryGetValue(t, out var now)) made[t] = now = store.Add(Convert(t, mobile, IsNormal(normals, n, t)), t.name);
                    copy.SetTexture(n, now);
                }
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                if (mats.Any(m => m && own.ContainsKey(m))) r.sharedMaterials = mats.Select(m => m && own.TryGetValue(m, out var n) ? n : m).ToArray();
            }
            PokoMaterials.ReplaceInLists(root, own);
            return made;
        }

        /// <summary>A detail normal map is not among the sheets, and in the format of its own only X and Y are left. As a color it would reach the phone without Z.</summary>
        internal static bool IsNormal(ISet<string> normals, string property, Texture2D t) => normals.Contains(property) || PokoPixels.IsNormalMap(t);

        /// <param name="opaque">Only asked when the answer matters, because it has to read the texture.</param>
        internal static TextureFormat Format(float bits, bool mobile, bool normal, Func<bool> opaque)
        {
            if (mobile) return bits > 5.2f ? TextureFormat.ASTC_4x4 : TextureFormat.ASTC_5x5;
            // a texture that got few bits for the phone does not need the larger format on the PC either
            return normal ? TextureFormat.BC5 : bits <= 5.2f && opaque() ? TextureFormat.DXT1 : TextureFormat.BC7;
        }

        internal static Texture2D Convert(Texture2D t, bool mobile, bool normal)
        {
            var format = Format(PokoPixels.BitsPerPixel(t), mobile, normal, () => Array.TrueForAll(PokoPixels.Decode(t, 0), p => p.a == 255));
            var now = PokoPixels.Compress(t.width, t.height, format, t.mipmapCount > 1, !PokoPixels.IsSrgb(t), m =>
            {
                var px = PokoPixels.Decode(t, Math.Min(m, t.mipmapCount - 1));
                // on the PC only X and Y are stored, in red and green or in alpha and green. Phones read all three
                if (normal) for (var i = 0; i < px.Length; i++)
                {
                    float x = px[i].r * px[i].a / 255f / 127.5f - 1, y = px[i].g / 127.5f - 1;
                    px[i] = new Color32((byte)(px[i].r * px[i].a / 255), px[i].g, (byte)Mathf.RoundToInt((Mathf.Sqrt(Mathf.Max(0, 1 - x * x - y * y)) + 1) * 127.5f), 255);
                }
                return px;
            });
            now.Apply(false, false);
            now.wrapModeU = t.wrapModeU; now.wrapModeV = t.wrapModeV; now.filterMode = t.filterMode; now.anisoLevel = t.anisoLevel; now.mipMapBias = t.mipMapBias;
            PokoPixels.SetFlag(now, t.mipmapCount > 1, false);
            return now;
        }
    }
}
