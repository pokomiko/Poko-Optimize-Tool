using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEngine;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>The graphics card in memory is only worth something when it says the same as a real one.</summary>
    [TestGroup("Graphics card")]
    public sealed class GraphicsTests
    {
        static string Fixture(string name)
        {
            for (var at = new DirectoryInfo(AppContext.BaseDirectory); at != null; at = at.Parent) { var file = Path.Combine(at.FullName, "Tests~", "Functional", "Fixtures", name); if (File.Exists(file)) return File.ReadAllText(file); }
            throw new FileNotFoundException(name);
        }

        [Test("The shader of the tool is the one that PokoPasses imitates")]
        public void KnowsTheShader()
        {
            var text = System.IO.File.ReadAllText(System.IO.Path.Combine(RepoLayout.Root, "Editor", "Textures", "PokoTexture.shader")).Replace("\r\n", "\n"); string now; using (var sha = System.Security.Cryptography.SHA256.Create()) now = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
            Assert.AreEqual("bd772ad1d53febe0f33c40eb6fe493c40aee80669ad3f74f6ea571f29262088b", now, "PokoTexture.shader has changed. Change PokoPasses in GraphicsRuntime.cs in the same way, let Unity write Fixtures/graphics-card.txt again with GraphicsCases, and then put the new number here");
        }

        [Test("It says what the real graphics card of Unity 2022.3 said about the same textures")]
        public void SaysTheSameAsARealOne()
        {
            GraphicsCard.On = true;
            var real = Fixture("graphics-card.txt").Split('\n').Where(l => l.Length > 0).Select(l => l.Trim().Split(';')).ToDictionary(l => l[0], l => l[1].Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray());
            var here = GraphicsCases.Run().ToDictionary(c => c.name, c => c.values);
            Assert.SequenceEqual(real.Keys.ToArray(), here.Keys.ToArray(), "cases");
            var bad = new List<string>();
            foreach (var kv in real)
            {
                // Unity writes blocks in a way of its own, only what they mean is the same
                if (kv.Key.StartsWith("blocks") || kv.Key.StartsWith("colors")) continue;
                var mine = here[kv.Key];
                Assert.AreEqual(kv.Value.Length, mine.Length, kv.Key);
                var off = Enumerable.Range(0, mine.Length).Select(i => Math.Abs(mine[i] - kv.Value[i])).ToArray();
                if (Environment.GetEnvironmentVariable("POKO_SHOW") != null) Console.WriteLine($"{kv.Key}: most {off.Max():0.00}, mean {off.Average():0.000} of {kv.Value.Average():0.0}");
                // the very wide blur of a card depends on its maker, so there the imitation may be a little further away. A pixel at the rim of a triangle can count or not
                if (off.Count(o => o > (kv.Key.StartsWith("blurred") ? 7 : 2)) > Math.Max(2, off.Length * .05) || off.Average() > Math.Max(.7, kv.Value.Average() * .015)) bad.Add($"{kv.Key}: most {off.Max():0.00}, mean {off.Average():0.00}");
            }
            Assert.AreEqual("", string.Join("\n", bad), "different from the real one");
        }

        [Test("It reads the DXT1, DXT5, BC4 and BC5 blocks of Unity like the real graphics card")]
        public void ReadsTheBlocksOfUnity()
        {
            GraphicsCard.On = true;
            var real = Fixture("graphics-card.txt").Split('\n').Where(l => l.StartsWith("blocks") || l.StartsWith("colors")).Select(l => l.Trim().Split(';')).ToDictionary(l => l[0], l => l[1].Split(',').Select(v => (int)float.Parse(v, CultureInfo.InvariantCulture)).ToArray());
            foreach (var f in new[] { TextureFormat.DXT1, TextureFormat.DXT5, TextureFormat.BC4, TextureFormat.BC5 })
            {
                var t = new Texture2D(16, 16, f, false, true); t.SetPixelData(real["blocks " + f].Select(b => (byte)b).ToArray(), 0);
                var mine = PokoPixels.Decode(t, 0).SelectMany(p => new int[] { p.r, p.g, p.b, p.a }).ToArray(); var most = mine.Zip(real["colors " + f], (a, b) => Math.Abs(a - b)).Max();
                Assert.IsTrue(most <= 2, f + " differs by " + most);
            }
        }
    }
}
