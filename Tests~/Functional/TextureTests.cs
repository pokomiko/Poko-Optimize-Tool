using System.Collections.Generic;
using System.Runtime.CompilerServices;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>What is decided about textures without a graphics card.</summary>
    [TestGroup("Textures")]
    public sealed class TextureTests
    {
        static Color32 Stored(Color32 p, TextureFormat format, bool srgb, bool alpha) => PokoFormats.Stored(new[] { p }, format, srgb, alpha)[0];

        [Test("A detail normal map of a PC clone gets its Z back for phones, although no sheet names it")]
        public void DetailNormalMapsStayNormalMaps()
        {
            var none = new HashSet<string>();
            var two = new Texture2D(64, 64, TextureFormat.BC5, true, true);
            var color = new Texture2D(64, 64, TextureFormat.BC7, true, false);
            Assert.IsTrue(PokoAdapt.IsNormal(none, "_DetailNormalMap", two), "only X and Y are stored");
            Assert.IsTrue(PokoAdapt.IsNormal(new HashSet<string> { "_BumpMap" }, "_BumpMap", color), "named by the shader");
            Assert.IsFalse(PokoAdapt.IsNormal(none, "_DetailAlbedoMap", color), "a color stays one");
        }

        [Test("A normal map that was imported as a color keeps its directions in a linear format")]
        public void ColorNormalMapsKeepTheirDirections()
        {
            var p = Stored(new Color32(128, 188, 255, 255), TextureFormat.BC5, true, true);
            Assert.AreEqual("55 128", p.r + " " + p.g, "what the shader got from the sRGB texture");
            p = Stored(new Color32(255, 188, 255, 128), TextureFormat.BC5, true, true);
            Assert.AreEqual("128 128", p.r + " " + p.g, "X in alpha is never encoded");
            p = Stored(new Color32(128, 188, 255, 255), TextureFormat.BC5, false, true);
            Assert.AreEqual("128 188", p.r + " " + p.g, "a linear one stays as it is");
        }

        [Test("Alpha that no shader reads is stored the way it was measured")]
        public void UnreadAlphaIsNotStored()
        {
            var p = new Color32(10, 20, 30, 40);
            Assert.AreEqual((byte)255, Stored(p, TextureFormat.BC7, true, false).a, "nobody reads it");
            Assert.AreEqual((byte)40, Stored(p, TextureFormat.BC7, true, true).a, "somebody reads it");
            Assert.AreEqual((byte)10, Stored(p, TextureFormat.BC7, true, false).r, "the colors stay");
        }

        [Test("Mip levels that Unity changed on purpose are not made again from the image file")]
        public void KeepsLevelsWithCoverage()
        {
            foreach (var how in new[] { "plain", "coverage", "fade" })
            {
                var t = TestAvatar.Texture("hair");
                t.Stored = true;
                var path = AssetDatabase.GetAssetPath(t);
                AssetImporter.Written[path] = new TextureImporter { mipMapsPreserveCoverage = how == "coverage", fadeout = how == "fade" };
                try
                {
                    Assert.AreEqual(how != "plain", PokoDetail.HasOwnLevels(t), how);
                    if (how == "plain") continue;
                    // it has neither a graphics card nor files, so it can only answer when it does not ask for them
                    var detail = (PokoDetail)RuntimeHelpers.GetUninitializedObject(typeof(PokoDetail));
                    Assert.IsNull(detail.Level(t, t.width, t.height), "levels of the texture, " + how);
                }
                finally { AssetImporter.Written.Remove(path); }
            }
        }
    }
}
