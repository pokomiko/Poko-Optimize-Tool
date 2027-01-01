using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEngine;

namespace PokoOptimizedTool.FunctionalTests
{
    [TestGroup("Materials and textures")]
    public sealed class MaterialTests
    {
        [Test("MergeSlots: slots with the same material become one")]
        public void MergeSlots()
        {
            var a = new TestAvatar();
            Material red = TestAvatar.Material("Red", TestAvatar.Texture("red")), blue = TestAvatar.Material("Blue");
            a.Skinned("Shirt", red, blue, red);
            a.Outfit("MergeSlots");
            Assert.SequenceEqual(new[] { red, blue }, a.Only.sharedMaterials, "materials");
            a.Expect("log.slots", "Shirt 3 2");
        }

        [Test("MergeSlots: a see-through slot does not jump over another one of the same queue")]
        public void KeepsDrawOrder()
        {
            var a = new TestAvatar();
            Material red = TestAvatar.Material("Red"), blue = TestAvatar.Material("Blue");
            blue.color = Color.black;
            red.renderQueue = blue.renderQueue = 3000;
            a.Skinned("Veil", red, blue, red);
            a.Outfit("MergeSlots");
            Assert.AreEqual(3, a.Only.sharedMaterials.Length, "slots");
        }

        [Test("MergeMaterials: equal materials become one, others stay")]
        public void MergeMaterials()
        {
            var a = new TestAvatar();
            var t = TestAvatar.Texture("red");
            Material first = TestAvatar.Material("First", t), same = TestAvatar.Material("Same", t), other = TestAvatar.Material("Other", t);
            other.color = Color.black;
            Renderer shirt = a.Skinned("Shirt", first), shoes = a.Skinned("Shoes", same), hat = a.Skinned("Hat", other);
            a.Outfit("MergeMaterials");
            Assert.AreEqual(first, shirt.sharedMaterial, "the first one stays");
            Assert.AreEqual(first, shoes.sharedMaterial, "its twin is replaced");
            Assert.AreEqual(other, hat.sharedMaterial, "another color is another material");
            a.Expect("log.sameMaterials", "1");
        }

        static TestAvatar WithMatCap(int on)
        {
            var a = new TestAvatar();
            var m = TestAvatar.Material("Skin", TestAvatar.Texture("skin"), TestAvatar.LilToon);
            m.SetTexture("_MatCapTex", TestAvatar.Texture("matcap"));
            m.SetInteger("_UseMatCap", on);
            a.Skinned("Shirt", m);
            return a;
        }

        [Test("RemoveUnusedTextures: the texture of an effect that is switched off goes")]
        public void RemoveUnusedTextures()
        {
            var a = WithMatCap(0);
            a.Outfit("RemoveUnusedTextures");
            Assert.IsNull(a.Only.sharedMaterial.GetTexture("_MatCapTex"), "matcap");
            Assert.AreEqual("skin", a.Only.sharedMaterial.GetTexture("_MainTex").name, "main texture");
            a.Expect("log.unusedTextures", "1");
        }

        [Test("RemoveUnusedTextures: the texture of an effect that is on stays")]
        public void KeepsUsedTextures()
        {
            var a = WithMatCap(1);
            a.Outfit("RemoveUnusedTextures");
            Assert.AreEqual("matcap", a.Only.sharedMaterial.GetTexture("_MatCapTex").name, "matcap");
        }

        // These four measure and repaint pixels, and that needs a graphics card. Without one they have to step back and leave the rest of the work alone.
        static void StepsBack(string option)
        {
            var a = WithMatCap(0);
            var material = a.Only.sharedMaterial;
            a.Outfit(option);
            Assert.AreEqual("", a.Said("log.noGraphics"), "the report says why");
            Assert.AreEqual(material, a.Only.sharedMaterial, "the material is not replaced");

            a = WithMatCap(0);
            a.Outfit(option, "RemoveUnusedTextures");
            a.Expect("log.unusedTextures", "1");
        }
        [Test("PackTextures: steps back without a graphics card")] public void PackTextures() => StepsBack("PackTextures");
        [Test("CompactFormats: steps back without a graphics card")] public void CompactFormats() => StepsBack("CompactFormats");
        [Test("FitTextures: steps back without a graphics card")] public void FitTextures() => StepsBack("FitTextures");
        [Test("ShrinkTextures: steps back without a graphics card")] public void ShrinkTextures() => StepsBack("ShrinkTextures");
    }
}
