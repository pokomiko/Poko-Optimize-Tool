using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace PokoOptimizedTool.OfflineTests
{
    [TestGroup("TextureMath")]
    public static class TextureMathTests
    {
        [Test("PokoStep ratios, names, and exact integer sizes match documented sequence")]
        public static void StepRatiosSizesAndNames()
        {
            var expectedRatios = new[] { 1f, 0.75f, 0.5f, 0.375f, 0.25f, 0.1875f, 0.125f };
            var expectedNames = new[] { "1", "3/4", "1/2", "3/8", "1/4", "3/16", "1/8" };

            for (var i = 0; i < expectedRatios.Length; i++)
            {
                Assert.AreClose(expectedRatios[i], PokoStep.Of(i), 1e-6, "Of(" + i + ")");
                Assert.AreEqual(expectedNames[i], PokoStep.Name(i), "Name(" + i + ")");
            }

            Assert.AreEqual(2048, PokoStep.Size(2048, 0), "step 0 keeps 2048");
            Assert.AreEqual(1536, PokoStep.Size(2048, 1), "step 1 = 3/4 * 2048");
            Assert.AreEqual(1024, PokoStep.Size(2048, 2), "step 2 = 1/2 * 2048");
            Assert.AreEqual(768, PokoStep.Size(2048, 3), "step 3 = 3/8 * 2048");
            Assert.AreEqual(512, PokoStep.Size(2048, 4), "step 4 = 1/4 * 2048");
            Assert.AreEqual(0, PokoStep.Size(1025, 1), "non-divisible 3/4 returns 0");
            Assert.AreEqual(0, PokoStep.Size(1025, 2), "odd half returns 0");
            Assert.AreEqual(0, PokoStep.Size(6, 3), "6 not divisible by 8 returns 0");
        }

        [Test("PokoStep.For picks the first step not larger than the target ratio and enforces Even")]
        public static void StepForAndAspectConstraint()
        {
            Assert.AreEqual(0, PokoStep.For(1.0f), "1.0 -> step 0");
            Assert.AreEqual(1, PokoStep.For(0.75f), "0.75 -> step 1");
            Assert.AreEqual(2, PokoStep.For(0.74f), "0.74 -> step 2 (0.5)");
            Assert.AreEqual(2, PokoStep.For(0.5f), "0.5 -> step 2");
            Assert.AreEqual(PokoStep.Count, PokoStep.For(0.0001f), "tiny fraction clamps to Count");

            Assert.IsTrue(PokoStep.Even(0, 0), "0,0 even");
            Assert.IsTrue(PokoStep.Even(0, 2), "0,2 even (exact half)");
            Assert.IsTrue(PokoStep.Even(5, 3), "5,3 even");
            Assert.IsFalse(PokoStep.Even(0, 3), "0,3 uneven");
            Assert.IsFalse(PokoStep.Even(4, 1), "4,1 uneven");
        }

        [Test("PokoPixels.Mips and Bytes compute exact mip chains including 4x4 block minimum and large sizes")]
        public static void MipsAndBytesCalculations()
        {
            Assert.AreEqual(1, PokoPixels.Mips(1, 1), "1x1 -> 1 mip");
            Assert.AreEqual(2, PokoPixels.Mips(2, 1), "2x1 -> 2 mips");
            Assert.AreEqual(11, PokoPixels.Mips(1024, 512), "1024x512 -> 11 mips");
            Assert.AreEqual(13, PokoPixels.Mips(4096, 4096), "4096x4096 -> 13 mips");

            // DXT1 4 bpp: 1024x1024 base = 524,288 bytes. With 4x4 block floor:
            // levels 1024..4 = 524288+131072+32768+8192+2048+512+128+32+8 = 699,048 bytes
            // levels 2x2 and 1x1 clamp to 4x4 = 8 + 8 = 16 bytes -> total = 699,064 bytes.
            Assert.AreEqual(699064L, PokoPixels.Bytes(1024, 1024, 11, 4f), "1024 DXT1 full mip chain");
            Assert.AreEqual(8L, PokoPixels.Bytes(2, 2, 1, 4f), "2x2 DXT1 clamps to 4x4 block (8 bytes)");
            Assert.AreEqual(16L, PokoPixels.Bytes(2, 2, 1, 8f), "2x2 BC7 clamps to 4x4 block (16 bytes)");
            Assert.AreEqual(4194304L, PokoPixels.Bytes(1024, 1024, 1, 32f), "1024 RGBA32 single mip");
            // Overflow guard: 8192x8192 RGBA32 = 268,435,456 (> int.MaxValue? no, 16384x16384 = 1GB; 4096x4096x13 mips must use long)
            Assert.AreEqual(67108864L, PokoPixels.Bytes(4096, 4096, 1, 32f), "4096 RGBA32 base");
            Assert.AreEqual(2147483648L, PokoPixels.Bytes(16384, 16384, 1, 64f), "large texture uses 64-bit math without overflow");
        }

        [Test("PokoPixels format compatibility helpers match BC/DXT/Crunch rules")]
        public static void BlockTakeoverAndCrunchStripping()
        {
            Assert.IsTrue(PokoPixels.TakesOver(TextureFormat.DXT1, PokoPixels.Block.Bc1), "DXT1 <- BC1");
            Assert.IsTrue(PokoPixels.TakesOver(TextureFormat.DXT1, PokoPixels.Block.Bc3), "DXT1 <- BC3 colors");
            Assert.IsFalse(PokoPixels.TakesOver(TextureFormat.DXT5, PokoPixels.Block.Bc1), "DXT5 != BC1");
            Assert.IsTrue(PokoPixels.TakesOver(TextureFormat.DXT5, PokoPixels.Block.Bc3), "DXT5 <- BC3");
            Assert.IsTrue(PokoPixels.TakesOver(TextureFormat.BC7, PokoPixels.Block.Bc7), "BC7 <- BC7");
            Assert.IsFalse(PokoPixels.TakesOver(TextureFormat.RGBA32, PokoPixels.Block.Bc7), "RGBA32 cannot take blocks");

            Assert.AreEqual(TextureFormat.DXT1, PokoPixels.WithoutCrunch(TextureFormat.DXT1Crunched), "DXT1Crunched");
            Assert.AreEqual(TextureFormat.DXT5, PokoPixels.WithoutCrunch(TextureFormat.DXT5Crunched), "DXT5Crunched");
            Assert.AreEqual(TextureFormat.ETC_RGB4, PokoPixels.WithoutCrunch(TextureFormat.ETC_RGB4Crunched), "ETC_RGB4Crunched");
            Assert.AreEqual(TextureFormat.ETC2_RGBA8, PokoPixels.WithoutCrunch(TextureFormat.ETC2_RGBA8Crunched), "ETC2_RGBA8Crunched");
            Assert.AreEqual(TextureFormat.BC7, PokoPixels.WithoutCrunch(TextureFormat.BC7), "BC7 unchanged");
        }

        [Test("sRGB/linear tables roundtrip and ToneCorrection preserves identity and clamps saturation/value")]
        public static void ColorSpaceAndToneCorrection()
        {
            Assert.AreEqual(0f, PokoPixels.ToLinear(0), "linear(0)");
            Assert.AreClose(1f, PokoPixels.ToLinear(255), 1e-5, "linear(255)");
            // 128/255 = 0.5019608 -> ((0.5019608 + 0.055) / 1.055)^2.4 = 0.2158605
            Assert.AreClose(0.2158605f, PokoPixels.ToLinear(128), 1e-4, "sRGB 128/255 in linear light");
            for (var b = 0; b <= 255; b++)
                Assert.AreEqual(b, PokoPixels.ToSrgb(PokoPixels.ToLinear((byte)b)), "roundtrip byte " + b);

            Assert.AreEqual(0, PokoPixels.ToByte(-0.5f), "ToByte clamps negative");
            Assert.AreEqual(255, PokoPixels.ToByte(1.5f), "ToByte clamps > 1");

            float r = 0.2f, g = 0.5f, bl = 0.8f;
            PokoPixels.ToneCorrection(ref r, ref g, ref bl, new Vector4(0, 1, 1, 1));
            Assert.AreClose(0.2f, r, 1e-5, "identity R");
            Assert.AreClose(0.5f, g, 1e-5, "identity G");
            Assert.AreClose(0.8f, bl, 1e-5, "identity B");

            // Saturation 0 turns any color into grayscale equal to max channel (HSV value).
            float sr = 0.2f, sg = 0.6f, sb = 0.4f;
            PokoPixels.ToneCorrection(ref sr, ref sg, ref sb, new Vector4(0, 0, 1, 1));
            Assert.AreClose(0.6f, sr, 1e-5, "desaturated R");
            Assert.AreClose(0.6f, sg, 1e-5, "desaturated G");
            Assert.AreClose(0.6f, sb, 1e-5, "desaturated B");
        }

        [Test("PokoPixels.Half excludes uncovered pixels and averages sRGB in linear light")]
        public static void HalfRespectsCoverageMaskAndLinearLight()
        {
            // One covered white pixel + three uncovered bright red pixels -> half must be pure white (no red bleed).
            var src = new[]
            {
                new Color32(255, 255, 255, 255), new Color32(255, 0, 0, 0),
                new Color32(255, 0, 0, 0), new Color32(255, 0, 0, 0)
            };
            var cover = new byte[] { 1, 0, 0, 0 };
            var dst = PokoPixels.Half(src, cover, 2, 2, true, false, out var outCover);
            Assert.AreEqual(1, dst.Length, "half size 1x1");
            Assert.AreEqual(1, outCover[0], "output pixel covered");
            Assert.AreEqual(255, dst[0].r, "no bleed R");
            Assert.AreEqual(255, dst[0].g, "no bleed G");
            Assert.AreEqual(255, dst[0].b, "no bleed B");

            // Black (0) and White (255) in sRGB: linear avg = 0.5 -> sRGB ~188 (NOT naive 128).
            var bw = new[]
            {
                new Color32(0, 0, 0, 255), new Color32(255, 255, 255, 255),
                new Color32(0, 0, 0, 255), new Color32(255, 255, 255, 255)
            };
            var bwOut = PokoPixels.Half(bw, new byte[] { 1, 1, 1, 1 }, 2, 2, true, false, out _);
            Assert.IsTrue(bwOut[0].r >= 186 && bwOut[0].r <= 189, "linear avg sRGB expected ~188, got " + bwOut[0].r);
        }

        [Test("PokoPixels.Average preserves uniform color on 3/4 fractional downsample and Spread fills only padding")]
        public static void AverageFractionalAndSpreadPadding()
        {
            var src = new Color32[16];
            for (var i = 0; i < src.Length; i++) src[i] = new Color32(40, 120, 200, 255);
            var down = PokoPixels.Average(src, 4, 4, 3, 3, true, false);
            Assert.AreEqual(9, down.Length, "4x4 -> 3x3 length");
            for (var i = 0; i < down.Length; i++)
            {
                Assert.AreEqual(40, down[i].r, "uniform R at " + i);
                Assert.AreEqual(120, down[i].g, "uniform G at " + i);
                Assert.AreEqual(200, down[i].b, "uniform B at " + i);
            }

            // Spread: 3x3 with only center (4) covered. 1 ring fills orthogonal neighbors only.
            var pad = new Color32[9];
            pad[4] = new Color32(10, 20, 30, 255);
            var mask = new byte[9];
            mask[4] = 1;
            PokoPixels.Spread(pad, mask, 3, 3, 1);
            Assert.AreEqual(10, pad[1].r, "north neighbor filled");
            Assert.AreEqual(10, pad[3].r, "west neighbor filled");
            Assert.AreEqual(10, pad[5].r, "east neighbor filled");
            Assert.AreEqual(10, pad[7].r, "south neighbor filled");
            Assert.AreEqual(0, pad[0].r, "diagonal untouched after 1 ring");

            var rep = PokoPixels.Repeat(new[] { new Color32(1, 2, 3, 4), new Color32(5, 6, 7, 8) }, 2, 1, 2, 3);
            Assert.AreEqual(12, rep.Length, "2x1 repeated 2x3 = 4x3 = 12 pixels");
            Assert.AreEqual(1, rep[0].r, "row 0 col 0");
            Assert.AreEqual(1, rep[1].r, "row 0 col 1");
            Assert.AreEqual(5, rep[2].r, "row 0 col 2");
            Assert.AreEqual(5, rep[3].r, "row 0 col 3");
            Assert.AreEqual(5, rep[11].r, "row 2 col 3");
        }

        [Test("PokoPixels.ColorBlock swaps DXT5 endpoints when c0 < c1 and zeroes indices when c0 == c1")]
        public static void ColorBlockEndpointSwapAndEquality()
        {
            // c0 = 0x1000, c1 = 0x2000 (c0 < c1 -> swap + XOR 0x55555555)
            var src = new byte[] { 0x00, 0x10, 0x00, 0x20, 0x00, 0x01, 0x02, 0x03 };
            var dst = new byte[8];
            PokoPixels.ColorBlock(src, 0, dst, 0);
            Assert.AreEqual(0x00, dst[0], "swapped c0 lo");
            Assert.AreEqual(0x20, dst[1], "swapped c0 hi");
            Assert.AreEqual(0x00, dst[2], "swapped c1 lo");
            Assert.AreEqual(0x10, dst[3], "swapped c1 hi");
            Assert.AreEqual(0x55, dst[4], "xor 0x55555555 byte 0");
            Assert.AreEqual(0x54, dst[5], "xor 0x55555555 byte 1");

            // c0 == c1 -> indices cleared to 0
            var eqSrc = new byte[] { 0x34, 0x12, 0x34, 0x12, 0xFF, 0xAA, 0x55, 0xCC };
            var eqDst = new byte[8];
            PokoPixels.ColorBlock(eqSrc, 0, eqDst, 0);
            Assert.AreEqual(0, eqDst[4], "equal endpoints clear idx 0");
            Assert.AreEqual(0, eqDst[5], "equal endpoints clear idx 1");
            Assert.AreEqual(0, eqDst[6], "equal endpoints clear idx 2");
            Assert.AreEqual(0, eqDst[7], "equal endpoints clear idx 3");
        }

        [Test("PokoAdapt.Suits separates PC (DXT/BC) and Mobile (ASTC/ETC/EAC/PVRTC) formats")]
        public static void AdaptFormatPlatformSuitability()
        {
            Assert.IsTrue(PokoAdapt.Suits(TextureFormat.BC7, false), "BC7 suits PC");
            Assert.IsTrue(PokoAdapt.Suits(TextureFormat.DXT1, false), "DXT1 suits PC");
            Assert.IsFalse(PokoAdapt.Suits(TextureFormat.ASTC_4x4, false), "ASTC does not suit PC");
            Assert.IsFalse(PokoAdapt.Suits(TextureFormat.ETC2_RGBA8, false), "ETC2 does not suit PC");

            Assert.IsTrue(PokoAdapt.Suits(TextureFormat.ASTC_4x4, true), "ASTC_4x4 suits Mobile");
            Assert.IsTrue(PokoAdapt.Suits(TextureFormat.ETC2_RGBA8, true), "ETC2 suits Mobile");
            Assert.IsTrue(PokoAdapt.Suits(TextureFormat.PVRTC_RGBA4, true), "PVRTC suits Mobile");
            Assert.IsFalse(PokoAdapt.Suits(TextureFormat.BC7, true), "BC7 does not suit Mobile");
            Assert.IsFalse(PokoAdapt.Suits(TextureFormat.DXT5, true), "DXT5 does not suit Mobile");
            Assert.IsTrue(PokoAdapt.Suits(TextureFormat.RGBA32, false), "RGBA32 suits PC");
            Assert.IsTrue(PokoAdapt.Suits(TextureFormat.RGBA32, true), "RGBA32 suits Mobile");
        }

        [Test("PokoSurface.Touches implements exact SAT triangle-vs-square collision")]
        public static void SurfaceTriangleSquareSat()
        {
            // Inside square centered at (0.5, 0.5), half 0.5 -> [0,1]x[0,1]
            Assert.IsTrue(PokoSurface.Touches(new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.2f), new Vector2(0.5f, 0.8f), new Vector2(0.5f, 0.5f), 0.5f), "interior triangle");
            // AABBs overlap, but diagonal edge separates triangle from square near origin.
            Assert.IsFalse(PokoSurface.Touches(new Vector2(0.0f, 1.5f), new Vector2(1.5f, 0.0f), new Vector2(1.5f, 1.5f), new Vector2(0.2f, 0.2f), 0.25f), "diagonal separation");
            // Degenerate single-point UV triangle inside tile still touches (v1.2.2 palette case).
            Assert.IsTrue(PokoSurface.Touches(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0.5f), "point triangle inside");
            Assert.IsFalse(PokoSurface.Touches(new Vector2(2.0f, 2.0f), new Vector2(2.0f, 2.0f), new Vector2(2.0f, 2.0f), new Vector2(0.5f, 0.5f), 0.5f), "point triangle outside");
        }

        [Test("PokoRelief lights produce unit-length directions, minimum border width, and scale-equivalent keys")]
        public static void ReliefLightInvariants()
        {
            var shade = PokoRelief.Shade(1f, 0.5f, 0f, 1f, 0.5f);
            Assert.IsGreater(shade.Low, shade.High, "minimum border width enforced");
            Assert.AreEqual(4, shade.Looks.Length, "4 look directions");
            foreach (var l in shade.Looks)
            {
                var len = Math.Sqrt(l.x * l.x + l.y * l.y + l.z * l.z);
                Assert.AreClose(1.0, len, 1e-4, "unit direction vector");
            }

            var rim = PokoRelief.Rim(1f, 0.5f, 0.1f, 2f, 0.2f, 0.8f);
            Assert.AreEqual(PokoRelief.Light.Rim, rim.Kind, "rim kind");
            var soft = PokoRelief.SoftShine(1f, 0.0f, 0.5f);
            Assert.AreClose(0.03f, soft.Power, 1e-5, "roughness clamped to >= 0.03");
        }

        [Test("PokoShader.Place composes Main, Own, and MainSt UV transforms accurately")]
        public static void ShaderUvPlacement()
        {
            var main = new Vector4(2f, 3f, 0.25f, 0.5f);
            var own = new Vector4(4f, 5f, 0.1f, 0.2f);
            Assert.AreEqual(main, PokoShader.Place(PokoShader.UvKind.Main, main, own), "Main keeps main ST");
            Assert.AreEqual(own, PokoShader.Place(PokoShader.UvKind.Own, main, own), "Own keeps own ST");
            var both = PokoShader.Place(PokoShader.UvKind.MainSt, main, own);
            Assert.AreClose(8f, both.x, 1e-5, "MainSt scale X");
            Assert.AreClose(15f, both.y, 1e-5, "MainSt scale Y");
            Assert.AreClose(1.1f, both.z, 1e-5, "MainSt offset X = 0.25*4 + 0.1");
            Assert.AreClose(2.7f, both.w, 1e-5, "MainSt offset Y = 0.5*5 + 0.2");
        }
    }
}
