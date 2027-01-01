using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace PokoOptimizedTool.OfflineTests
{
    /// <summary>Deterministic synthetic binary fixtures (PNG with all 5 filters, UnityFS with LZ4).</summary>
    public static class FixtureBuilder
    {
        public static byte[] BuildPng(
            int width,
            int height,
            byte[] topDownPixels,
            byte colorType = 6,
            byte bitDepth = 8,
            byte filterType = 0,
            byte interlace = 0,
            bool splitIdat = false,
            bool includeTrns = false)
        {
            var bpp = colorType == 6 ? 4 : 3;
            var stride = width * bpp;
            var raw = new List<byte>((stride + 1) * height);
            var prev = new byte[stride];

            for (var y = 0; y < height; y++)
            {
                var row = new byte[stride];
                Buffer.BlockCopy(topDownPixels, y * stride, row, 0, stride);
                raw.Add(filterType);
                for (var i = 0; i < stride; i++)
                {
                    var cur = row[i];
                    var a = i >= bpp ? row[i - bpp] : (byte)0;
                    var b = prev[i];
                    var c = i >= bpp ? prev[i - bpp] : (byte)0;
                    byte encoded;
                    switch (filterType)
                    {
                        case 0: encoded = cur; break;
                        case 1: encoded = unchecked((byte)(cur - a)); break;
                        case 2: encoded = unchecked((byte)(cur - b)); break;
                        case 3: encoded = unchecked((byte)(cur - ((a + b) >> 1))); break;
                        case 4: encoded = unchecked((byte)(cur - PaethPredictor(a, b, c))); break;
                        default: encoded = cur; break; // allows generating deliberately invalid filter bytes
                    }
                    raw.Add(encoded);
                }
                prev = row;
            }

            var idat = ZlibCompress(raw.ToArray());
            using (var ms = new MemoryStream())
            {
                ms.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, 0, 8);
                var ihdr = new byte[13];
                WriteBigUInt32(ihdr, 0, (uint)width);
                WriteBigUInt32(ihdr, 4, (uint)height);
                ihdr[8] = bitDepth;
                ihdr[9] = colorType;
                ihdr[10] = 0;
                ihdr[11] = 0;
                ihdr[12] = interlace;
                WriteChunk(ms, "IHDR", ihdr);
                if (includeTrns) WriteChunk(ms, "tRNS", new byte[] { 0, 0, 0, 0, 0, 0 });

                if (splitIdat && idat.Length > 8)
                {
                    var mid = idat.Length / 2;
                    var part1 = new byte[mid];
                    var part2 = new byte[idat.Length - mid];
                    Buffer.BlockCopy(idat, 0, part1, 0, mid);
                    Buffer.BlockCopy(idat, mid, part2, 0, part2.Length);
                    WriteChunk(ms, "IDAT", part1);
                    WriteChunk(ms, "IDAT", part2);
                }
                else
                {
                    WriteChunk(ms, "IDAT", idat);
                }

                WriteChunk(ms, "IEND", Array.Empty<byte>());
                return ms.ToArray();
            }
        }

        public static byte[] BuildUnityFs(
            uint version,
            uint flags,
            uint[] blockUncompressedSizes,
            bool lz4Compress = false,
            byte[] customCompressedBlockInfo = null)
        {
            // Block info format: 16-byte hash + 4-byte block count + N*(4 uSize + 4 cSize + 2 flags)
            var blockInfo = new byte[16 + 4 + blockUncompressedSizes.Length * 10];
            WriteBigUInt32(blockInfo, 16, (uint)blockUncompressedSizes.Length);
            for (var i = 0; i < blockUncompressedSizes.Length; i++)
                WriteBigUInt32(blockInfo, 20 + i * 10, blockUncompressedSizes[i]);

            byte[] storedInfo;
            if (customCompressedBlockInfo != null)
            {
                storedInfo = customCompressedBlockInfo;
            }
            else if (lz4Compress)
            {
                storedInfo = Lz4CompressLiteralsWithExtendedRun(blockInfo);
            }
            else
            {
                storedInfo = blockInfo;
            }

            var compressionKind = flags & 63u;
            if (compressionKind == 0 && lz4Compress) flags = (flags & ~63u) | 2u;

            var atEnd = (flags & 0x80u) != 0;
            using (var ms = new MemoryStream())
            {
                WriteNullTerm(ms, "UnityFS");
                WriteBigUInt32(ms, version);
                WriteNullTerm(ms, "5.x.x");
                WriteNullTerm(ms, "2022.3.22f1");
                var sizeOffset = ms.Position;
                WriteBigUInt64(ms, 0);
                WriteBigUInt32(ms, (uint)storedInfo.Length);
                WriteBigUInt32(ms, (uint)blockInfo.Length);
                WriteBigUInt32(ms, flags);

                if (!atEnd)
                {
                    if (version >= 7)
                    {
                        while (ms.Position % 16 != 0) ms.WriteByte(0);
                    }
                    ms.Write(storedInfo, 0, storedInfo.Length);
                    // Dummy payload bytes after block info.
                    ms.Write(new byte[16], 0, 16);
                }
                else
                {
                    ms.Write(new byte[16], 0, 16);
                    ms.Write(storedInfo, 0, storedInfo.Length);
                }

                var bytes = ms.ToArray();
                WriteBigUInt64(bytes, (int)sizeOffset, (ulong)bytes.Length);
                return bytes;
            }
        }

        /// <summary>Encodes a raw LZ4 block with a literal sequence (and exercises extended >=15 length encoding).</summary>
        public static byte[] Lz4CompressLiteralsWithExtendedRun(byte[] data)
        {
            using (var ms = new MemoryStream())
            {
                var litLen = data.Length;
                var token = litLen >= 15 ? 0xF0 : (litLen << 4);
                ms.WriteByte((byte)token);
                if (litLen >= 15)
                {
                    var rem = litLen - 15;
                    while (rem >= 255) { ms.WriteByte(255); rem -= 255; }
                    ms.WriteByte((byte)rem);
                }
                ms.Write(data, 0, data.Length);
                return ms.ToArray();
            }
        }

        /// <summary>Encodes an LZ4 block exercising literal copy + overlapping match back-reference (RLE).</summary>
        public static byte[] Lz4CompressWithRleMatch(byte[] headerBytes, byte repeatedByte, int repeatCount, byte[] trailingBytes)
        {
            if (headerBytes.Length == 0 || repeatCount < 4) throw new ArgumentException("invalid RLE match parameters");
            var prefix = new byte[headerBytes.Length + 1];
            Buffer.BlockCopy(headerBytes, 0, prefix, 0, headerBytes.Length);
            prefix[prefix.Length - 1] = repeatedByte;

            using (var ms = new MemoryStream())
            {
                var matchLen = repeatCount - 1; // one copy is in prefix
                var litToken = prefix.Length >= 15 ? 15 : prefix.Length;
                var mToken = (matchLen - 4) >= 15 ? 15 : (matchLen - 4);
                ms.WriteByte((byte)((litToken << 4) | mToken));
                if (prefix.Length >= 15)
                {
                    var rem = prefix.Length - 15;
                    while (rem >= 255) { ms.WriteByte(255); rem -= 255; }
                    ms.WriteByte((byte)rem);
                }
                ms.Write(prefix, 0, prefix.Length);
                // Back offset = 1 (little endian) copies repeatedByte repeatedly!
                ms.WriteByte(1);
                ms.WriteByte(0);
                if (matchLen - 4 >= 15)
                {
                    var rem = matchLen - 4 - 15;
                    while (rem >= 255) { ms.WriteByte(255); rem -= 255; }
                    ms.WriteByte((byte)rem);
                }
                if (trailingBytes != null && trailingBytes.Length > 0)
                {
                    var tTok = trailingBytes.Length >= 15 ? 15 : trailingBytes.Length;
                    ms.WriteByte((byte)(tTok << 4));
                    if (trailingBytes.Length >= 15)
                    {
                        var rem = trailingBytes.Length - 15;
                        while (rem >= 255) { ms.WriteByte(255); rem -= 255; }
                        ms.WriteByte((byte)rem);
                    }
                    ms.Write(trailingBytes, 0, trailingBytes.Length);
                }
                return ms.ToArray();
            }
        }

        private static byte PaethPredictor(byte a, byte b, byte c)
        {
            var p = a + b - c;
            var pa = Math.Abs(p - a);
            var pb = Math.Abs(p - b);
            var pc = Math.Abs(p - c);
            if (pa <= pb && pa <= pc) return a;
            return pb <= pc ? b : c;
        }

        private static byte[] ZlibCompress(byte[] data)
        {
            using (var ms = new MemoryStream())
            {
                ms.WriteByte(0x78); // CM=8 (deflate), CINFO=7 (32K window)
                ms.WriteByte(0x9C); // default compression, check bits valid
                using (var deflate = new DeflateStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                    deflate.Write(data, 0, data.Length);
                var adler = Adler32(data);
                var trailer = new byte[4];
                WriteBigUInt32(trailer, 0, adler);
                ms.Write(trailer, 0, 4);
                return ms.ToArray();
            }
        }

        private static uint Adler32(byte[] data)
        {
            const uint mod = 65521;
            uint s1 = 1, s2 = 0;
            foreach (var b in data)
            {
                s1 = (s1 + b) % mod;
                s2 = (s2 + s1) % mod;
            }
            return (s2 << 16) | s1;
        }

        private static void WriteChunk(Stream s, string type, byte[] data)
        {
            var lenBytes = new byte[4];
            WriteBigUInt32(lenBytes, 0, (uint)data.Length);
            s.Write(lenBytes, 0, 4);
            var typeBytes = Encoding.ASCII.GetBytes(type);
            s.Write(typeBytes, 0, 4);
            if (data.Length > 0) s.Write(data, 0, data.Length);
            var crcBytes = new byte[4];
            WriteBigUInt32(crcBytes, 0, Crc32(typeBytes, data));
            s.Write(crcBytes, 0, 4);
        }

        private static uint Crc32(byte[] a, byte[] b)
        {
            uint crc = 0xFFFFFFFFu;
            foreach (var v in a) crc = UpdateCrc(crc, v);
            foreach (var v in b) crc = UpdateCrc(crc, v);
            return crc ^ 0xFFFFFFFFu;
        }

        private static uint UpdateCrc(uint crc, byte v)
        {
            crc ^= v;
            for (var k = 0; k < 8; k++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : (crc >> 1);
            return crc;
        }

        private static void WriteNullTerm(Stream s, string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            s.Write(bytes, 0, bytes.Length);
            s.WriteByte(0);
        }

        private static void WriteBigUInt32(Stream s, uint value)
        {
            var buf = new byte[4];
            WriteBigUInt32(buf, 0, value);
            s.Write(buf, 0, 4);
        }

        private static void WriteBigUInt32(byte[] buf, int offset, uint value)
        {
            buf[offset] = (byte)(value >> 24);
            buf[offset + 1] = (byte)(value >> 16);
            buf[offset + 2] = (byte)(value >> 8);
            buf[offset + 3] = (byte)value;
        }

        private static void WriteBigUInt64(Stream s, ulong value)
        {
            var buf = new byte[8];
            WriteBigUInt64(buf, 0, value);
            s.Write(buf, 0, 8);
        }

        private static void WriteBigUInt64(byte[] buf, int offset, ulong value)
        {
            for (var i = 0; i < 8; i++)
                buf[offset + i] = (byte)(value >> (56 - i * 8));
        }
    }
}
