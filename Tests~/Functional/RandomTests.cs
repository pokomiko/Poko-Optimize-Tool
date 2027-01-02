// Avatars that nobody has thought of. The same seed always makes the same avatar.
using System;
using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool.FunctionalTests
{
    using When = ValueTuple<string, AnimatorConditionMode, float>;

    /// <summary>
    /// Every avatar has to look the same before and after, no file of the project may change and no step may fail. POKO_SEEDS says how many times as many avatars are made as usual,
    /// and POKO_SEED with which number they begin. A failure names its seed: POKO_SEED=that number with POKO_SEEDS=0 makes only that one.
    /// </summary>
    [TestGroup("Random avatars")]
    public sealed class RandomTests
    {
        const AnimatorConditionMode Is = AnimatorConditionMode.Equals, Not = AnimatorConditionMode.NotEqual, More = AnimatorConditionMode.Greater, Less = AnimatorConditionMode.Less;
        static int Number(string name, int otherwise) => int.TryParse(Environment.GetEnvironmentVariable(name), out var n) ? n : otherwise;

        /// <summary>Goes on after a failure, so that one run shows how often it happens.</summary>
        static void Seeds(int usual, int part, Action<int, System.Random> test)
        {
            int times = Number("POKO_SEEDS", 1), first = Number("POKO_SEED", 0), count = times == 0 ? 1 : usual * times; var bad = new List<string>(); string name = new System.Diagnostics.StackTrace().GetFrame(1).GetMethod().Name;
            for (var i = 0; i < count; i++)
            {
                // parts of one test take turns
                var seed = times == 0 ? first : first + i * 4 + part;
                try { Studio.Reset(); test(seed, new System.Random(seed * 7919 + 17)); }
                catch (Exception e) when (!(e is NotSupportedException)) { var text = (e as AssertionException ?? e.InnerException ?? e).ToString(); bad.Add($"seed {seed}: " + text.Substring(0, Math.Min(900, text.Length))); }
            }
            Assert.IsTrue(bad.Count == 0, $"{bad.Count} of {count} avatars. Run one again with POKO_SEED=<seed> POKO_SEEDS=0 and --filter RandomTests.{name}\n" + string.Join("\n", bad.Take(5)));
        }
        static bool P(System.Random r, double share) => r.NextDouble() < share;
        static T One<T>(System.Random r, params T[] all) => all[r.Next(all.Length)];
        static void NothingFailed(TestAvatar a) { var l = a.Report.Lines.FirstOrDefault(x => x.Key == "log.skipped"); Assert.IsTrue(l == null, "a step failed: " + (l == null ? "" : string.Join(" ", l.Args)) + "\n" + string.Join("\n", a.Report.DebugLines)); }

        // ---------------------------------------------------------------- numbers

        [Test("Toggles that compare a number in any way show the same clothes for every number, also for those between two values of the menu")]
        public void DressesByNumbers() => Seeds(60, 0, (seed, r) =>
        {
            var menu = new SortedSet<float> { 0 }; for (var i = r.Next(1, 6); i > 0; i--) menu.Add(r.Next(1, P(r, .2) ? 256 : 12)); var every = Enumerable.Range(0, (int)Math.Min(255, menu.Max + 3) + 1).Select(v => (float)v).Append(255).Distinct().ToArray();
            var a = Wave4RigTests.Wardrobe(every, ("Number", P(r, .9) ? menu.ToArray() : new float[0])); var dresses = r.Next(2, 6); float At() => P(r, .8) ? One(r, menu.ToArray()) : r.Next(0, 14); When N(AnimatorConditionMode m, float than) => ("Number", m, than);
            for (var i = 0; i < dresses; i++)
            {
                float v = At(), w = v + r.Next(1, 4);
                var (on, off) = One(r, (new[] { N(Is, v) }, new[] { N(Not, v) }), (new[] { N(Not, v) }, new[] { N(Is, v) }), (new[] { N(More, v) }, new[] { N(Less, v + 1) }), (new[] { N(Less, v + 1) }, new[] { N(More, v) }), (new[] { N(More, v - 1), N(Less, w + 1) }, new[] { N(Less, v), N(More, w) }), (new[] { N(More, v), N(Not, w) }, new[] { N(Less, v + 1), N(Is, w) }), (new[] { N(Is, v) }, P(r, .5) ? new[] { N(Less, v) } : new When[0]));
                Wave4RigTests.Dress(a, "Dress" + i, on, off);
            }
            a.Settings.KeepMmd = P(r, .2); a.Baked(P(r, .5) ? new[] { "MergeToggleLayers" } : new[] { "MergeToggleLayers", "RemoveUselessLayers" }); NothingFailed(a);
        });

        /// <summary>One or two numbers, with normal values that the menu may not have, as whole numbers or as the ones with decimals that Modular Avatar makes of them.</summary>
        static void DressesByTypes(int seed, System.Random r)
        {
            bool real = P(r, .6); var names = P(r, .5) ? new[] { "A" } : new[] { "A", "B" }; var every = names.Length == 1 ? Enumerable.Range(0, 20).Select(v => (float)v).Append(255).ToArray() : Enumerable.Range(0, 9).Select(v => (float)v).ToArray();
            var a = Wave4RigTests.Wardrobe(every, names.Select(n => (n, Enumerable.Range(0, r.Next(1, 5)).Select(_ => (float)r.Next(8)).Append(0).Distinct().ToArray())).ToArray());
            var normal = names.Select(_ => P(r, .5) ? 0 : r.Next(12)).ToArray(); for (var i = 0; i < names.Length; i++) a.Descriptor.expressionParameters.parameters[i].defaultValue = normal[i];
            a.Fx.parameters = names.Select((n, i) => new AnimatorControllerParameter { name = n, type = real ? AnimatorControllerParameterType.Float : AnimatorControllerParameterType.Int, defaultInt = normal[i], defaultFloat = normal[i] }).ToArray();
            for (var d = r.Next(2, 5); d > 0; d--)
            {
                List<When> on = new List<When>(), off = new List<When>();
                foreach (var n in names.Where(_ => P(r, .7)).DefaultIfEmpty(names[0]))
                {
                    float v = r.Next(9), low = real ? v - .5f : v - 1, high = real ? v + .5f : v + 1, next = real ? high : v;
                    var (yes, no) = One(r, (new[] { (n, More, low), (n, Less, high) }, new[] { (n, Less, real ? low : v), (n, More, real ? high : v) }), (new[] { (n, More, next) }, new[] { (n, Less, high) }), (new[] { (n, Less, high) }, new[] { (n, More, next) }), real ? (new[] { (n, More, low) }, new[] { (n, Less, low) }) : (new[] { (n, Is, v) }, new[] { (n, Not, v) }));
                    on.AddRange(yes); off.AddRange(no);
                }
                Wave4RigTests.Dress(a, "Dress" + d, on.ToArray(), off.ToArray());
            }
            a.Baked("MergeToggleLayers"); NothingFailed(a);
        }
        [Test("Toggles by one or two numbers of any type and any normal value show the same clothes for every number")]
        public void DressesByTypedNumbers() => Seeds(60, 0, DressesByTypes);

        [Test("One layer with an outfit for every number of the menu: a number that is not in the menu still shows one whole outfit")]
        public void OutfitsByNumbers() => Seeds(40, 0, (seed, r) =>
        {
            var menu = new SortedSet<float> { 0 }; for (var i = r.Next(1, 6); i > 0; i--) menu.Add(menu.Max + r.Next(1, 5)); var a = Wave4RigTests.Wardrobe(menu.ToArray(), ("Number", menu.ToArray())); var names = Enumerable.Range(0, 6).Select(i => "Item" + i).ToArray(); foreach (var n in names) a.Skinned(n, TestAvatar.Material(n));
            void Layer(string name, string[] worn)
            {
                var states = menu.Select((v, i) => new AnimatorState { name = name + v, motion = TestAvatar.Clip(name + v, worn.Select((n, k) => (n, typeof(GameObject), "m_IsActive", k == i % worn.Length || P(r, .2) ? 1f : 0f)).ToArray()) }).ToArray(); var machine = a.AddLayer(name, states);
                machine.anyStateTransitions = menu.Select((v, i) => new AnimatorStateTransition { destinationState = states[i], canTransitionToSelf = false, duration = 0, hasExitTime = false, conditions = new[] { new AnimatorCondition { parameter = "Number", mode = Is, threshold = v } } }).ToArray();
            }
            Layer("Dress", names.Take(4).ToArray()); Layer("Shoes", names.Skip(4).ToArray()); var whole = new HashSet<string>(menu.Select(v => string.Join("\n", a.Picture(new Dictionary<string, float> { ["Number"] = v }))));
            a.Baked("MergeToggleLayers"); NothingFailed(a); foreach (var v in Enumerable.Range(0, (int)menu.Max + 4).Append(255)) Assert.IsTrue(whole.Contains(string.Join("\n", a.Picture(new Dictionary<string, float> { ["Number"] = v }))), $"the number {v} with a menu of {string.Join(",", menu)}");
        });

        // ---------------------------------------------------------------- whole avatars

        static TestAvatar Dressed(System.Random r)
        {
            var a = new TestAvatar(); var root = a.Root.transform; var bones = new List<Transform> { a.Hips, a.Chest }; for (var i = r.Next(3); i > 0; i--) bones.Add(TestAvatar.Bone("Move" + i, One(r, bones.ToArray()), .1f * i)); var outfits = Enumerable.Range(0, r.Next(1, 4)).Select(i => TestAvatar.Bone(P(r, .15) ? "Outfit" : "Outfit" + i, root, 0, 0)).ToArray();
            var textures = Enumerable.Range(0, 3).Select(i => TestAvatar.Texture("t" + i)).ToArray(); var materials = Enumerable.Range(0, 5).Select(i => { var m = TestAvatar.Material("M" + i, P(r, .8) ? One(r, textures) : null, P(r, .5) ? TestAvatar.LilToon : TestAvatar.Unlit); if (P(r, .4)) m.SetVector("_Color", new Vector4(r.Next(2), .5f, 1, 1)); if (P(r, .15)) m.renderQueue = 3000; return m; }).ToArray();
            var meshes = new List<Renderer>();
            for (var i = r.Next(3, 9); i > 0; i--)
            {
                var parent = P(r, .5) ? root : One(r, outfits); var name = P(r, .1) ? "Mesh" : "Mesh" + i; var use = Enumerable.Range(0, r.Next(1, 4)).Select(_ => One(r, materials)).ToArray();
                if (P(r, .25)) { meshes.Add(TestAvatar.Static(name, P(r, .5) ? One(r, bones.ToArray()) : parent, use[0])); continue; }
                var chain = P(r, .4) ? TestAvatar.Chain("Chain" + i, One(r, bones.ToArray()), r.Next(2, 5), .05f * i) : new Transform[0]; var mine = bones.Where(_ => P(r, .6)).Concat(chain).DefaultIfEmpty(a.Hips).ToArray(); var s = a.Skinned(name, parent, mine, use); meshes.Add(s);
                if (chain.Length > 0 && P(r, .8)) { var p = TestAvatar.PhysBone(chain[0], P(r, .2)); p.pull = One(r, .2f, .5f); p.immobile = One(r, 0, 0, .3f); if (P(r, .1)) p.parameter = "Pull" + i; if (P(r, .1)) p.enabled = false; }
                foreach (var shape in new[] { "Smile", "Blink", "Shrink_Arm", "Slim" + i }.Where(_ => P(r, .25))) TestAvatar.Shape(s, shape, new Vector3(0, .1f * shape.Length, .05f), One(r, 0, 0, 100, 40));
                if (P(r, .1)) s.gameObject.tag = "EditorOnly"; if (P(r, .12)) s.gameObject.SetActive(false); if (P(r, .06)) s.enabled = false;
            }
            foreach (var n in Enumerable.Range(0, r.Next(4)))
            {
                var what = P(r, .3) ? One(r, outfits).gameObject : One(r, meshes.ToArray()).gameObject; var path = AnimationUtility.CalculateTransformPath(what.transform, root); var skin = what.GetComponent<SkinnedMeshRenderer>();
                if (skin && skin.sharedMesh.blendShapeCount > 0 && P(r, .5)) { var shape = "blendShape." + skin.sharedMesh.GetBlendShapeName(0); a.Toggle("Shape" + n, TestAvatar.Clip("no" + n, (path, typeof(SkinnedMeshRenderer), shape, 0)), TestAvatar.Clip("yes" + n, (path, typeof(SkinnedMeshRenderer), shape, 100))); }
                else if (P(r, .15)) { var other = AnimationUtility.CalculateTransformPath(One(r, meshes.ToArray()).transform, root); a.ToggleObject("Two" + n, other == path ? new[] { path } : new[] { path, other }); }
                else a.ToggleObject("Show" + n, path);
            }
            if (P(r, .2)) a.Settings.Excluded.Add(One(r, meshes.ToArray()).gameObject); a.Settings.KeepMmd = P(r, .5); if (P(r, .2)) TestAvatar.Bone("Spare", a.Chest); return a;
        }

        static void WholeAvatar(int seed, System.Random r)
        {
            var a = Dressed(r); var fields = typeof(PokoOptions).GetFields().Where(f => f.FieldType == typeof(bool)).Select(f => f.Name).ToArray();
            var on = P(r, .5) ? fields.Where(f => (bool)typeof(PokoOptions).GetField(f).GetValue(PokoOptions.For(One(r, PokoPreset.Low, PokoPreset.Medium, PokoPreset.High)))).ToArray() : fields.Where(_ => P(r, .6)).ToArray();
            a.Outfit(on); NothingFailed(a); var once = a.Count<Renderer>(); a.Baked(on); NothingFailed(a); Assert.IsTrue(a.Count<Renderer>() <= once, "the last stage adds no meshes");
            // a second time there is nothing left that would change the look
            a.Outfit(on); a.Baked(on); NothingFailed(a);
        }
        [Test("Avatars with random clothes, shapes, PhysBones and toggles look the same with every preset and with random options, also after a second run (1 of 4)")] public void Avatars1() => Seeds(60, 0, WholeAvatar);
        [Test("Avatars with random clothes, shapes, PhysBones and toggles (2 of 4)")] public void Avatars2() => Seeds(60, 1, WholeAvatar);
        [Test("Avatars with random clothes, shapes, PhysBones and toggles (3 of 4)")] public void Avatars3() => Seeds(60, 2, WholeAvatar);
        [Test("Avatars with random clothes, shapes, PhysBones and toggles (4 of 4)")] public void Avatars4() => Seeds(60, 3, WholeAvatar);

        // ---------------------------------------------------------------- pictures

        static void PaintedAvatar(int seed, System.Random r)
        {
            var s = new Studio(); var x = 0f; var kind = r.Next(5); var pictures = new List<Texture2D>();
            Texture2D Picture(bool alpha)
            {
                if (pictures.Count > 0 && P(r, .2)) return One(r, pictures.ToArray()); int size = One(r, 64, 128, 128, 256), red = r.Next(60, 200), green = r.Next(60, 200), blue = r.Next(60, 200); var soft = Studio.Soft(size, red, green, blue); var cell = One(r, 4, 16, 32); var check = Studio.Checker(cell, Studio.C(red, green, blue), Studio.C(blue, red, green)); var draw = P(r, .6) ? soft : check;
                var t = Studio.Picture("p" + pictures.Count, size, alpha ? (u, v) => { var c = draw(u, v); c.a = (byte)((u - size / 2) * (u - size / 2) + (v - size / 2) * (v - size / 2) < size * size / 5 ? 255 : 0); return c; } : draw, alpha ? One(r, TextureFormat.DXT5, TextureFormat.BC7) : One(r, TextureFormat.DXT1, TextureFormat.DXT5, TextureFormat.BC7, TextureFormat.RGBA32)); if (P(r, .2)) t.filterMode = FilterMode.Point; pictures.Add(t); return t;
            }
            Material Make(int i)
            {
                var t = P(r, .9) ? Picture(kind == 1) : null; var m = kind == 0 ? Studio.Lil("M" + i, t) : kind == 1 ? Studio.Lil("M" + i, t, "Cutout") : kind == 2 ? Studio.Poi("M" + i, t) : kind == 3 ? Studio.Standard("M" + i, t) : Studio.Plain("M" + i, t); if (P(r, .4)) m.SetVector("_Color", new Vector4(.4f + .6f * (float)r.NextDouble(), 1, .7f, 1)); if (P(r, .15)) m.SetTextureScale("_MainTex", new Vector2(2, 1));
                if (kind == 0 && P(r, .3)) { m.SetFloat("_UseEmission", 1); m.SetTexture("_EmissionMap", Picture(false)); m.SetVector("_EmissionColor", new Vector4(.5f, .4f, .3f, 1)); } if (kind == 2 && P(r, .3)) { m.SetFloat("_EnableEmission", 1); m.SetTexture("_EmissionMap", Picture(false)); } return m;
            }
            var all = Enumerable.Range(0, r.Next(2, 5)).Select(Make).ToArray();
            for (var i = r.Next(1, 4); i > 0; i--) { var size = One(r, .03f, .1f, .25f); s.Cloth("Cloth" + i, x, size, Enumerable.Range(0, r.Next(1, 4)).Select(_ => { float u = (float)r.NextDouble() * .5f, v = (float)r.NextDouble() * .5f; return (One(r, all), P(r, .5) ? Studio.All : new Rect(u, v, .1f + .35f * (float)r.NextDouble(), .1f + .35f * (float)r.NextDouble())); }).ToArray()); x += size * 1.2f; }
            // like for every user: without it a part that reaches the border of a sheet is moved up to two pixels inside, which shows on very coarse pixels
            s.A.Settings.CheckLook = true; s.Run(false, new[] { "PackTextures", "CompactFormats", "FitTextures", "MergeSlots", "MergeMaterials", "RemoveUnusedTextures" }.Concat(P(r, .3) ? new[] { "ShrinkTextures", "MergeMeshes" } : new string[0]).ToArray(), Loose);
        }
        /// <summary>The limit of the tool is for the blocks of its own picture. Here the places are others, and on hard squares more can be found there. A wrong place on a sheet gives 30 and more.</summary>
        const float Loose = 16;
        [Test("Random pictures on random pieces of clothes have the same colors on smaller and shared textures (1 of 4)")] public void Pictures1() => Seeds(4, 0, PaintedAvatar);
        [Test("Random pictures on random pieces of clothes (2 of 4)")] public void Pictures2() => Seeds(4, 1, PaintedAvatar);
        [Test("Random pictures on random pieces of clothes (3 of 4)")] public void Pictures3() => Seeds(4, 2, PaintedAvatar);
        [Test("Random pictures on random pieces of clothes (4 of 4)")] public void Pictures4() => Seeds(4, 3, PaintedAvatar);
    }
}
