using System;
using System.IO;
using Unity.Collections;

namespace PokoOptimizedTool.OfflineTests
{
    [TestGroup("Binary")]
    public static class BinaryAndPngTests
    {
        private static byte[] MakeTestPixels(int w, int h, int bpp)
        {
            var px = new byte[w * h * bpp];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var i = (y * w + x) * bpp;
                    px[i] = (byte)((x * 53 + y * 17) & 255);
                    px[i + 1] = (byte)((x * 13 + y * 97) & 255);
                    px[i + 2] = (byte)((x * 29 + y * 41 + 11) & 255);
                    if (bpp == 4) px[i + 3] = (byte)(100 + ((x + y) * 19) % 156);
                }
            return px;
        }

        [Test("PokoAhead.Read decodes all 5 PNG filters for RGB and RGBA and flips rows bottom-up")]
        public static void AheadDecodesAllFivePngFilters()
        {
            var dir = Path.Combine(Path.GetTempPath(), "poko-png-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                const int w = 5, h = 4;
                foreach (var colorType in new byte[] { 2, 6 })
                {
                    var bpp = colorType == 6 ? 4 : 3;
                    var topDown = MakeTestPixels(w, h, bpp);
                    for (byte filter = 0; filter <= 4; filter++)
                    {
                        NativeArrayTracker.Reset();
                        var path = Path.Combine(dir, $"ct{colorType}_f{filter}.png");
                        File.WriteAllBytes(path, FixtureBuilder.BuildPng(w, h, topDown, colorType: colorType, filterType: filter, splitIdat: filter == 4));
                        var pic = PokoAhead.Read(path);
                        Assert.IsNotNull(pic, $"decoded colorType={colorType} filter={filter}");
                        try
                        {
                            Assert.AreEqual(w, pic.W, "width");
                            Assert.AreEqual(h, pic.H, "height");
                            for (var y = 0; y < h; y++)
                            {
                                var srcRow = (h - 1 - y) * w * bpp; // bottom-up flip
                                var dstRow = y * w * 4;
                                for (var x = 0; x < w; x++)
                                {
                                    var s = srcRow + x * bpp;
                                    var d = dstRow + x * 4;
                                    Assert.AreEqual(topDown[s], pic.Pixels[d], $"R ct={colorType} f={filter} ({x},{y})");
                                    Assert.AreEqual(topDown[s + 1], pic.Pixels[d + 1], $"G ct={colorType} f={filter} ({x},{y})");
                                    Assert.AreEqual(topDown[s + 2], pic.Pixels[d + 2], $"B ct={colorType} f={filter} ({x},{y})");
                                    var expA = bpp == 4 ? topDown[s + 3] : (byte)255;
                                    Assert.AreEqual(expA, pic.Pixels[d + 3], $"A ct={colorType} f={filter} ({x},{y})");
                                }
                            }
                        }
                        finally { pic.Pixels.Dispose(); }
                        Assert.AreEqual(0, NativeArrayTracker.LiveAllocations, "no leaked NativeArray");
                    }
                }
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test("PokoAhead.Read safely rejects unsupported or corrupt PNGs without leaking NativeArrays")]
        public static void AheadRejectsInvalidPngWithoutLeaks()
        {
            var dir = Path.Combine(Path.GetTempPath(), "poko-png-bad-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var px = MakeTestPixels(2, 2, 4);
                var cases = new[]
                {
                    ("wrong.jpg", FixtureBuilder.BuildPng(2, 2, px)),
                    ("badsig.png", new byte[64]),
                    ("trns.png", FixtureBuilder.BuildPng(2, 2, px, includeTrns: true)),
                    ("interlaced.png", FixtureBuilder.BuildPng(2, 2, px, interlace: 1)),
                    ("bit16.png", FixtureBuilder.BuildPng(2, 2, px, bitDepth: 16)),
                    ("badfilter.png", FixtureBuilder.BuildPng(2, 2, px, filterType: 9)),
                };
                foreach (var (name, bytes) in cases)
                {
                    NativeArrayTracker.Reset();
                    var path = Path.Combine(dir, name);
                    File.WriteAllBytes(path, bytes);
                    Assert.IsNull(PokoAhead.Read(path), "rejected " + name);
                    Assert.AreEqual(0, NativeArrayTracker.LiveAllocations, "no leaked NativeArray on " + name);
                }

                // Truncated valid PNG
                var good = FixtureBuilder.BuildPng(4, 4, MakeTestPixels(4, 4, 4));
                var truncated = new byte[good.Length / 2];
                Buffer.BlockCopy(good, 0, truncated, 0, truncated.Length);
                var truncPath = Path.Combine(dir, "trunc.png");
                File.WriteAllBytes(truncPath, truncated);
                NativeArrayTracker.Reset();
                Assert.IsNull(PokoAhead.Read(truncPath), "rejected truncated PNG");
                Assert.AreEqual(0, NativeArrayTracker.LiveAllocations, "no leak on truncated PNG");
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test("PokoBundle.Unpacked reads uncompressed, LZ4 literal, LZ4 RLE match, EOF-positioned, and v7-aligned UnityFS")]
        public static void UnityFsUnpackedParsing()
        {
            var dir = Path.Combine(Path.GetTempPath(), "poko-fs-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var p1 = Path.Combine(dir, "plain.bundle");
                File.WriteAllBytes(p1, FixtureBuilder.BuildUnityFs(7, 0x00, new uint[] { 1000, 2500, 500 }));
                Assert.AreEqual(4000L, PokoBundle.Unpacked(p1), "uncompressed v7 sum");

                var p2 = Path.Combine(dir, "lz4_eof.bundle");
                File.WriteAllBytes(p2, FixtureBuilder.BuildUnityFs(8, 0x82, new uint[] { 4096, 8192, 2048 }, lz4Compress: true));
                Assert.AreEqual(14336L, PokoBundle.Unpacked(p2), "LZ4 at EOF sum");

                // Exercise overlapping RLE back-reference copy inside LZ4 block info (16 zero hash bytes + 4-byte count + 10-byte entry).
                var trailing = new byte[] { 0, 0, 0, 1, 0x00, 0x01, 0x00, 0x00, 0, 0, 0, 0, 0, 0 }; // 1 block of 65536 bytes
                var rleInfo = FixtureBuilder.Lz4CompressWithRleMatch(new byte[] { 0xAA }, 0x00, 15, trailing);
                var p3 = Path.Combine(dir, "lz4_rle.bundle");
                File.WriteAllBytes(p3, FixtureBuilder.BuildUnityFs(7, 0x03, new uint[] { 65536 }, lz4Compress: true, customCompressedBlockInfo: rleInfo));
                Assert.AreEqual(65536L, PokoBundle.Unpacked(p3), "LZ4 RLE back-reference");

                // Legacy v6 (without 16-byte header alignment)
                var p4 = Path.Combine(dir, "v6.bundle");
                File.WriteAllBytes(p4, FixtureBuilder.BuildUnityFs(6, 0x00, new uint[] { 777 }));
                Assert.AreEqual(777L, PokoBundle.Unpacked(p4), "legacy v6 uncompressed");
            }
            finally { Directory.Delete(dir, true); }
        }

        [Test("PokoBundle.Unpacked returns 0 safely for missing, wrong-magic, unsupported-kind, and truncated files")]
        public static void UnityFsRejectsInvalidInputs()
        {
            var dir = Path.Combine(Path.GetTempPath(), "poko-fs-bad-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                Assert.AreEqual(0L, PokoBundle.Unpacked(Path.Combine(dir, "missing.bundle")), "missing file");

                var magic = Path.Combine(dir, "badmagic.bundle");
                File.WriteAllBytes(magic, new byte[] { (byte)'N', (byte)'o', (byte)'p', (byte)'e', 0, 0, 0, 0 });
                Assert.AreEqual(0L, PokoBundle.Unpacked(magic), "wrong magic");

                var lzma = Path.Combine(dir, "lzma.bundle");
                File.WriteAllBytes(lzma, FixtureBuilder.BuildUnityFs(7, 0x01, new uint[] { 100 }));
                Assert.AreEqual(0L, PokoBundle.Unpacked(lzma), "unsupported compression kind 1 (LZMA)");

                var trunc = Path.Combine(dir, "trunc.bundle");
                File.WriteAllBytes(trunc, new byte[] { (byte)'U', (byte)'n', (byte)'i', (byte)'t', (byte)'y', (byte)'F', (byte)'S', 0, 0, 0 });
                Assert.AreEqual(0L, PokoBundle.Unpacked(trunc), "truncated stream");
            }
            finally { Directory.Delete(dir, true); }
        }
    }
}
