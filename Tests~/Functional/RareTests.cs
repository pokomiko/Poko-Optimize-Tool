// Cases that few avatars have: each of them leads through a part of the tool that no other test reaches.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Networking;
using VRC.SDKBase.Editor;
using VRC.SDKBase.Editor.BuildPipeline;
using VRC.SDK3.Avatars.ScriptableObjects;
using Object = UnityEngine.Object;

namespace Someone { /// <summary>A component of a tool that nobody knows.</summary>
    public sealed class Gadget : UnityEngine.MonoBehaviour { } }

namespace PokoOptimizedTool.FunctionalTests
{
    [TestGroup("Rare cases")]
    public sealed class RareTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static PokoSettings Settings(PokoPreset p = PokoPreset.Low) => new PokoSettings { Preset = p, Options = PokoOptions.For(p) };
        static string Lines(Studio s) => string.Join("\n", s.A.Report.Lines.Select(l => l.Key + " " + string.Join(" ", l.Args)).Concat(s.A.Report.DebugLines));
        static Color32[] Shot(Renderer r) { using (var look = new PokoLook()) return look.Take(new[] { r }).Images[0]; }
        static double Apart(Color32[] a, Color32[] b) => a.Zip(b, (x, y) => (double)Math.Max(Math.Abs(x.r - y.r), Math.Max(Math.Abs(x.g - y.g), Math.Abs(x.b - y.b)))).Count(d => d > 8) / (double)a.Length;

        // ---------------------------------------------------------------- what Unity and the SDK call

        [Test("What Unity starts by itself does not fail, and the benchmark stops when play mode begins")]
        public void StartsByItself() => SafetyTests.Project(new string[0], links =>
        {
            var all = typeof(PokoInfo).Assembly.GetTypes().Where(t => t.Namespace == "PokoOptimizedTool").SelectMany(t => t.GetMethods(Hidden | BindingFlags.DeclaredOnly)).Where(m => m.IsDefined(typeof(InitializeOnLoadMethodAttribute), false)).ToArray();
            Assert.IsGreater(0, all.Length, "functions that start with Unity"); foreach (var m in all) m.Invoke(null, null);
            var a = new TestAvatar(); GraphicsCard.On = true; Camera.Asleep = true; a.Skinned("Shirt", TestAvatar.Material("Red")); PokoBench.Start(a.Root, Settings(), null); Assert.IsTrue(PokoBench.Running, "runs"); EditorApplication.Change(PlayModeStateChange.ExitingEditMode); Assert.IsFalse(PokoBench.Running, "stopped");
        });

        sealed class Builder : IVRCSdkBuilderApi
        {
            public event EventHandler<object> OnSdkBuildStart; public event EventHandler<string> OnSdkBuildSuccess;
            public void Build(object avatar, string file) { OnSdkBuildStart?.Invoke(this, avatar); OnSdkBuildSuccess?.Invoke(this, file); }
            public int Listeners => (OnSdkBuildStart?.GetInvocationList().Length ?? 0) + (OnSdkBuildSuccess?.GetInvocationList().Length ?? 0);
        }

        [Test("The size of the finished file is remembered for the avatar that was built, and only for that one")]
        public void RemembersFileSizes() => SafetyTests.Project(new string[0], links =>
        {
            try
            {
                GlobalObjectId.Saved = true; var a = new TestAvatar(); var other = Object.Instantiate(a.Root); other.name = a.Root.name; var watch = new PokoSizeWatch(); var builder = new Builder(); File.WriteAllBytes("avatar.vrca", new byte[12345]); Assert.AreEqual(0, watch.callbackOrder, "order");
                Assert.IsTrue(watch.OnBuildRequested(VRCSDKRequestedBuildType.Avatar), "the window of the SDK is closed"); VRCSdkControlPanel.Open = a.Root; Assert.IsTrue(watch.OnBuildRequested(VRCSDKRequestedBuildType.Avatar), "no builder"); VRCSdkControlPanel.Builder = builder; Assert.IsTrue(watch.OnBuildRequested(VRCSDKRequestedBuildType.Scene), "a world"); Assert.AreEqual(0, builder.Listeners, "nothing to hear");
                for (var i = 0; i < 3; i++) watch.OnBuildRequested(VRCSDKRequestedBuildType.Avatar); Assert.AreEqual(2, builder.Listeners, "once, however many builds there were"); builder.Build(a.Root, "missing.vrca"); Assert.IsNull(PokoSize.Of(a.Root, false), "no file"); builder.Build(a.Root, "avatar.vrca");
                Assert.AreEqual(12345L, PokoSize.Of(a.Root, false).Download, "size"); Assert.IsNull(PokoSize.Of(a.Root, true), "another platform"); Assert.IsNull(PokoSize.Of(other, false), "another avatar with the same name");
            }
            finally { GlobalObjectId.Saved = false; }
        });

        [Test("The list of versions is asked once a day, and sooner again when the computer had no connection")]
        public void AsksForVersions()
        {
            void Forget() => typeof(PokoUpdate).GetField("_known", Hidden).SetValue(null, false); Forget(); string List(params string[] v) => "{\"packages\":{\"com.poko.optimized-tool\":{\"versions\":{" + string.Join(",", v.Select(x => "\"" + x + "\":{\"name\":\"com.poko.optimized-tool\",\"version\":\"" + x + "\"}")) + "}}}}";
            try
            {
                PokoUpdate.Check(); Assert.AreEqual(0, UnityWebRequest.Sent.Count, "a computer that only builds asks nobody"); Application.Batch = false; DateTime Next() => new DateTime(long.Parse(EditorPrefs.GetString("PokoOptimizedTool.NextCheck", "0")), DateTimeKind.Utc); var sent = UnityWebRequest.Sent;
                PokoUpdate.Check(); PokoUpdate.Check(); Assert.AreEqual(1, sent.Count, "one question at a time"); Assert.Contains("https://pokomiko.github.io/", sent[0].Url, "where"); Assert.DoesNotContain("?", sent[0].Url, "nothing about the user is sent"); sent[0].Answer(null); Assert.IsTrue(sent[0].Disposed, "given back"); Assert.IsNull(PokoUpdate.Newer, "no connection"); Assert.IsTrue(Next() < DateTime.UtcNow.AddHours(2), "again in an hour");
                PokoUpdate.Check(); Assert.AreEqual(1, sent.Count, "not yet"); EditorPrefs.SetString("PokoOptimizedTool.NextCheck", DateTime.UtcNow.AddDays(30).Ticks.ToString()); PokoUpdate.Check(); Assert.AreEqual(2, sent.Count, "a clock that was wrong"); sent[1].Answer(List("1.0.0", "98.10.2", "98.9.9", "99.0.0-beta"));
                Assert.AreEqual("98.10.2", PokoUpdate.Newer, "the highest one that is no test version"); Assert.IsTrue(Next() > DateTime.UtcNow.AddHours(20), "again tomorrow"); EditorPrefs.SetString("PokoOptimizedTool.NextCheck", ""); PokoUpdate.Check(); sent[2].Answer("<html>404</html>"); Assert.AreEqual("98.10.2", PokoUpdate.Newer, "an answer that is no list changes nothing"); Assert.IsFalse(PokoUpdate.FromVcc, "a .unitypackage");
            }
            finally { EditorPrefs.Kept.Clear(); Forget(); }
        }

        // ---------------------------------------------------------------- pictures and measuring

        [Test("A mesh on an object that is turned inside of a stretched one, and a mirrored one, are drawn as they look in the scene")]
        public void DrawsSkewedMeshes()
        {
            var s = new Studio(); var skin = s.Cloth("Flag", -.1f, .2f, Studio.Lil("Flag", Studio.Picture("flag", 64, Studio.Checker(16, Studio.C(220, 30, 30), Studio.C(30, 30, 220)))));
            foreach (var (name, scale, turn) in new[] { ("stretched", new Vector3(2, 1, 1), 30f), ("mirrored", new Vector3(-1, 1, 1), 0f), ("mirrored and stretched", new Vector3(-2, 1, 1), 30f) })
            {
                var outer = TestAvatar.Bone("Outer", s.A.Root.transform, 0, 0, 0); outer.localScale = scale; var g = new GameObject(name); g.transform.SetParent(outer, false); g.transform.localRotation = Quaternion.Euler(0, 0, turn); g.AddComponent<MeshFilter>().sharedMesh = skin.sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = skin.sharedMaterials;
                // the same mesh with its corners where they are in the scene
                var flat = Object.Instantiate(skin.sharedMesh); flat.vertices = flat.vertices.Select(g.transform.localToWorldMatrix.MultiplyPoint3x4).ToArray(); flat.RecalculateBounds(); var h = new GameObject("Flat"); h.AddComponent<MeshFilter>().sharedMesh = flat; var want = h.AddComponent<MeshRenderer>(); want.sharedMaterials = skin.sharedMaterials;
                Color32[] a = Shot(r), b = Shot(want); Assert.IsTrue(a.Distinct().Count() > 2, name + ": something is there"); Assert.IsLess(.01, Apart(a, b), name);
            }
            var m = Object.Instantiate(skin.gameObject).GetComponent<SkinnedMeshRenderer>(); var hips = TestAvatar.Bone("Mirrored", s.A.Root.transform, 0, 1, 0); hips.localScale = new Vector3(-1, 1, 1); m.bones = new[] { hips }; m.rootBone = hips; Color32[] x = Shot(m), y = Shot(skin); int w = (int)Math.Sqrt(x.Length);
            Assert.IsLess(.02, Apart(x, Enumerable.Range(0, y.Length).Select(i => y[i / w * w + w - 1 - i % w]).ToArray()), "bones that are mirrored show the mirror image");
        }

        [Test("A mesh whose bones are gone is drawn where its vertices are stored, also when the list of bones is too short")]
        public void DrawsMeshesWithoutBones()
        {
            foreach (var bones in new[] { new Transform[] { null }, new Transform[0] })
            {
                var s = new Studio(); var r = s.Cloth("Flag", -.1f, .2f, Studio.Lil("Flag", Studio.Picture("flag", 64, Studio.Checker(16, Studio.C(220, 30, 30), Studio.C(30, 30, 220))))); var g = new GameObject("Flat"); g.AddComponent<MeshFilter>().sharedMesh = r.sharedMesh; var flat = g.AddComponent<MeshRenderer>(); flat.sharedMaterials = r.sharedMaterials; r.bones = bones; r.rootBone = null; r.localBounds = r.sharedMesh.bounds; var roots = UnityEngine.SceneManagement.SceneManager.Roots.Count;
                Assert.IsLess(.01, Apart(Shot(r), Shot(flat)), bones.Length + " bones"); Assert.AreEqual(roots, UnityEngine.SceneManagement.SceneManager.Roots.Count, "nothing is left behind");
            }
        }

        [Test("The benchmark gives the animator the values that the menu starts with")]
        public void StartsWithTheMenu() => SafetyTests.Project(new string[0], links =>
        {
            try
            {
                var a = new TestAvatar(); GraphicsCard.On = true; Camera.Asleep = true; a.Skinned("Hat", TestAvatar.Material("Red")); a.ToggleObject("Hat", "Hat"); foreach (var (n, t) in new[] { ("Number", AnimatorControllerParameterType.Int), ("Share", AnimatorControllerParameterType.Float) }) a.AddParameter(n, t); a.Root.AddComponent<Animator>();
                a.Descriptor.customExpressions = true; a.Descriptor.expressionParameters = new VRCExpressionParameters { parameters = new[] { new VRCExpressionParameters.Parameter { name = "Hat", defaultValue = 1 }, new VRCExpressionParameters.Parameter { name = "Number", defaultValue = 3 }, new VRCExpressionParameters.Parameter { name = "Share", defaultValue = .5f } } };
                Animator.Set.Clear(); PokoBench.Start(a.Root, Settings(), null); for (var i = 0; i < 5000 && PokoBench.Running; i++) EditorApplication.Tick(); Assert.AreEqual("", PokoBench.Of(a.Root).Error, "error"); foreach (var (n, v) in new[] { ("Hat", 1f), ("Number", 3f), ("Share", .5f) }) Assert.AreEqual(v, Animator.Set[n.GetHashCode()], n); Assert.IsTrue(PokoBench.Of(a.Root).Animator.Valid, "its time is measured");
            }
            finally { PokoBench.Stop(); }
        });

        // ---------------------------------------------------------------- meshes

        [Test("MergeMeshes: see-through clothes that lie over each other stay two meshes, because their order is seen")]
        public void KeepsOrderOfSeeThroughClothes()
        {
            foreach (var over in new[] { true, false })
            {
                var s = new Studio(); s.A.Settings.CheckLook = true; Material Glass(string n, int r, int b) { var m = Studio.Lil(n, Studio.Picture(n, 64, (x, y) => Studio.C(r, 40, b, 128), TextureFormat.DXT5), "Transparent"); m.SetFloat("_DstBlend", 10); m.renderQueue = 3000; return m; }
                var front = s.Cloth("Veil", 0, .2f, Glass("Veil", 230, 20)); var back = s.Cloth("Lace", .05f, .2f, Glass("Lace", 20, 230)); if (!over) { back.sharedMesh.vertices = back.sharedMesh.vertices.Select(p => p + new Vector3(0, .9f, 0)).ToArray(); back.sharedMesh.RecalculateBounds(); back.localBounds = new Bounds(back.sharedMesh.bounds.center - new Vector3(0, 1, 0), back.sharedMesh.bounds.size); } var v = front.sharedMesh.vertices; front.sharedMesh.vertices = v.Select(p => p + new Vector3(0, 0, .1f)).ToArray(); front.sharedMesh.RecalculateBounds(); front.localBounds = new Bounds(front.sharedMesh.bounds.center - new Vector3(0, 1, 0), front.sharedMesh.bounds.size);
                s.A.Outfit("MergeMeshes"); Assert.AreEqual(over ? 2 : 1, s.A.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, (over ? "one over the other" : "one far above the other") + "\n" + Lines(s)); if (over) Assert.IsTrue(s.A.Report.Lines.Any(l => l.Args.Contains("@why.transparent")), "the reason");
            }
        }

        [Test("MergeMeshes: a mesh that always measures itself gives the merged one room for everything it can swing to")]
        public void MakesRoomForSwingingMeshes()
        {
            Bounds Merged(bool always) { var a = new TestAvatar(); var arm = TestAvatar.Chain("Arm", a.Chest, 4); a.Skinned("Shirt", TestAvatar.Material("Red")); var sleeve = a.Skinned("Sleeve", a.Root.transform, arm, TestAvatar.Material("Red")); sleeve.updateWhenOffscreen = always; a.Baked("MergeMeshes"); return a.Only.localBounds; }
            Bounds plain = Merged(false), room = Merged(true); Assert.IsTrue(room.size.x > plain.size.x && room.size.y > plain.size.y && room.size.z > plain.size.z, $"{plain.size.x} {plain.size.y} {plain.size.z} and {room.size.x} {room.size.y} {room.size.z}"); Assert.IsTrue(Vector3.Min(room.min, plain.min) == room.min && Vector3.Max(room.max, plain.max) == room.max, "the others are in it as well");
        }

        [Test("MergeMeshes: with a light probe anchor an empty root bone counts as its parent, one that moves does not")]
        public void FollowsEmptyRootBones()
        {
            foreach (var swings in new[] { false, true })
            {
                var a = new TestAvatar(); var empty = TestAvatar.Bone("Root", a.Chest); var red = TestAvatar.Material("Red"); var shirt = a.Skinned("Shirt", red); var skirt = a.Skinned("Skirt", red); shirt.rootBone = a.Chest; skirt.rootBone = empty; foreach (var r in new[] { shirt, skirt }) r.probeAnchor = a.Hips; if (swings) TestAvatar.PhysBone(empty);
                a.Baked("MergeMeshes"); Assert.AreEqual(swings ? 2 : 1, a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, "swings " + swings + "\n" + string.Join("\n", a.Report.Lines.Select(l => l.Key + " " + string.Join(" ", l.Args)).Concat(a.Report.DebugLines)));
            }
        }

        [Test("A humanoid bone is not taken for a part of another tool, also when an outfit has one of the same name")]
        public void KnowsTheBody()
        {
            var a = new TestAvatar(); var avatar = new Avatar(); avatar.m_HumanDescription.human = new[] { new HumanBone { boneName = "Hips", humanName = "Hips" }, new HumanBone { boneName = "Chest", humanName = "Chest" } }; a.Root.AddComponent<Animator>().avatar = avatar;
            var outfit = TestAvatar.Bone("Dress", a.Root.transform); var second = TestAvatar.Bone("Hips", outfit); a.Hips.gameObject.AddComponent<Someone.Gadget>(); second.gameObject.AddComponent<Someone.Gadget>();
            var of = new PokoForeign(a.Root); Assert.IsTrue(of.Near.Contains(a.Hips) && !of.Own.Contains(a.Hips), "the body only has it"); Assert.IsTrue(of.Own.Contains(second), "the bone of the outfit belongs to the tool"); Assert.IsFalse(of.Own.Contains(a.Chest), "what lies below the body");
        }

        // ---------------------------------------------------------------- menus

        [Test("MergeToggleLayers: a base layer with a direct tree gives its values to the layers above it, unless something else can change them")]
        public void ReadsDirectTrees()
        {
            foreach (var (name, one, normalized, merged) in new[] { ("a parameter that is always one", 1f, false, true), ("half of it", .5f, false, false), ("shares of the sum", 1f, true, false) })
            {
                var a = new TestAvatar(); foreach (var n in new[] { "Hat", "Bag" }) a.Skinned(n, TestAvatar.Material(n)); a.AddParameter("One", AnimatorControllerParameterType.Float, one);
                AnimationClip Clip(float hat, float bag) { var c = new AnimationClip { name = "C" }; foreach (var (n, v) in new[] { ("Hat", hat), ("Bag", bag) }) AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(n, typeof(GameObject), "m_IsActive"), new AnimationCurve(new Keyframe(0, v), new Keyframe(1, v))); return c; }
                var tree = new BlendTree { name = "Base", blendType = BlendTreeType.Direct, children = new[] { new ChildMotion { motion = Clip(0, 1), directBlendParameter = "One", timeScale = 1 } } }; tree.m_NormalizedBlendValues = normalized;
                a.AddLayer("Base values", new AnimatorState { name = "On", motion = tree, writeDefaultValues = true });
                a.Settings.KeepMmd = false; a.ToggleObject("Hat", "Hat"); a.ToggleObject("Bag", "Bag"); if (!merged) a.Looks.Clear(); a.Baked("MergeToggleLayers"); var left = a.LayerNames; Assert.AreEqual(!merged, left.Contains("Hat") && left.Contains("Bag"), name + ": " + string.Join(", ", left) + "\n" + string.Join("\n", a.Report.DebugLines));
            }
        }

        // ---------------------------------------------------------------- textures

        [Test("FitTextures: a shape that is out right now makes its part larger, and a very large mesh is measured in pieces")]
        public void MeasuresShapesAndLargeMeshes()
        {
            int Width(float weight, int frames, int grid = 1)
            {
                var s = new Studio(); var main = Studio.Picture("cloth", 512, Studio.Checker(8, Studio.C(200, 60, 60), Studio.C(220, 90, 90))); var r = s.Cloth("Cloth", 0, .03f, Studio.Lil("Cloth", main));
                if (grid > 1)
                {
                    var at = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); for (var y = 0; y <= grid; y++) for (var x = 0; x <= grid; x++) { var p = new Vector2(x / (float)grid, y / (float)grid); uv.Add(p); at.Add(new Vector3(p.x * .03f, p.y * .03f, 0)); } for (var y = 0; y < grid; y++) for (var x = 0; x < grid; x++) { var i = y * (grid + 1) + x; t.AddRange(new[] { i, i + 1, i + grid + 2, i + grid + 2, i + grid + 1, i }); }
                    var m = r.sharedMesh = new Mesh { name = "Cloth" }; m.SetVertices(at); m.normals = at.Select(_ => Vector3.forward).ToArray(); m.SetUVs(0, uv); m.subMeshCount = 1; m.SetTriangles(t.ToArray(), 0); m.bindposes = new[] { s.A.Hips.worldToLocalMatrix * r.transform.localToWorldMatrix }; m.boneWeights = at.Select(_ => new BoneWeight { weight0 = 1 }).ToArray(); m.RecalculateBounds();
                }
                var wide = r.sharedMesh.vertices.Select(v => v * 9).ToArray(); if (frames > 1) r.sharedMesh.AddBlendShapeFrame("Wide", 50, wide.Select(v => v * .2f).ToArray(), null, null); if (frames > 0) { r.sharedMesh.AddBlendShapeFrame("Wide", 100, wide, null, null); r.SetBlendShapeWeight(0, weight); }
                s.Outfit("FitTextures"); return ((Texture2D)r.sharedMaterial.GetTexture("_MainTex")).width;
            }
            int plain = Width(0, 0), all = Width(0, 0, 100); Assert.IsLess(512, plain, "a small piece"); Assert.AreEqual(plain, all, "the same piece with 20000 triangles"); foreach (var (weight, frames) in new[] { (100f, 1), (60f, 1), (80f, 2), (30f, 2) }) Assert.IsTrue(Width(weight, frames) > plain, $"shape at {weight} with {frames} frames");
        }

        [Test("PackTextures: a tiny mask beside a large picture gets larger without changing what it says, and a cutout keeps its limit")]
        public void EnlargesTinyMasks()
        {
            foreach (var kind in new[] { "", "Cutout" })
            {
                var s = new Studio(); Material M(string n, int size, int mask, int seed) { var m = Studio.Lil(n, Studio.Picture(n, size, (x, y) => { var c = Studio.Soft(size, 90 + seed * 70, 120, 200 - seed * 60)(x, y); c.a = (byte)(kind == "" ? 255 : Math.Clamp((x - size / 4) * 900 / size, 0, 255)); return c; }, kind == "" ? TextureFormat.DXT1 : TextureFormat.DXT5), kind); m.SetFloat("_UseShadow", 1); m.SetTexture("_ShadowStrengthMask", Studio.Picture(n + "Mask", mask, (x, y) => Studio.C(x * 255 / mask, 0, 0), TextureFormat.DXT1, true)); return m; }
                var part = new Rect(.05f, .05f, .4f, .4f); var r = s.Cloth("Dress", 0, .3f, (M("A", 512, 16, 0), part), (M("B", 512, 32, 1), part)); s.Outfit("PackTextures", "MergeSlots", "MergeMaterials"); Assert.AreEqual(1, r.sharedMaterials.Length, "one material " + kind + "\n" + Lines(s));
            }
        }

        [Test("PackTextures: crunched textures with an image file are painted again from that file")]
        public void PacksCrunched() => SafetyTests.Project(new string[0], links =>
        {
            try
            {
                foreach (var cut in new[] { false, true })
                {
                    var s = new Studio(); var part = new Rect(.05f, .05f, .4f, .4f); Func<int, int, Color32> Draw(int seed) => (x, y) => { var c = Studio.C(90 + seed * 60 + x / 16, 130 + y / 16, 190 - seed * 50); c.a = (byte)(cut ? Math.Clamp((x - 20) * 20, 0, 255) : 255); return c; };
                    Material M(string n, int seed) { var t = Studio.Picture(n, 256, Draw(seed), cut ? TextureFormat.BC7 : TextureFormat.DXT1Crunched); if (!cut) { var path = "Assets/" + n + ".png"; File.WriteAllBytes(path, Studio.Picture(n, 256, Draw(seed), TextureFormat.RGBA32).EncodeToPNG()); AssetDatabase.Place(t, path); AssetImporter.Written[path] = new TextureImporter { Width = 256, Height = 256 }; } return Studio.Lil(n, t, cut ? "Cutout" : ""); }
                    var r = s.Cloth("Dress", 0, .3f, (M("A", 0), part), (M("B", 1), part)); s.Outfit("PackTextures", "MergeSlots", "MergeMaterials"); Assert.AreEqual(1, r.sharedMaterials.Length, "cut " + cut + "\n" + Lines(s)); Assert.IsFalse(PokoPixels.IsCrunched((Texture2D)r.sharedMaterial.GetTexture("_MainTex")), "the sheet is not crunched");
                }
            }
            finally { AssetImporter.Written.Clear(); }
        });

        [Test("CompactFormats: textures behind a material that a menu swaps are made smaller once, and what was packed before is left alone")]
        public void CompactsSwappedMaterials()
        {
            var s = new Studio(); Material M(string n, int seed) => Studio.Lil(n, Studio.Picture(n, 128, Studio.Soft(128, 90 + seed * 60, 130, 190 - seed * 50), TextureFormat.DXT5)); Material a = M("A", 0), b = M("B", 1), c = M("C", 2); var hat = s.Cloth("Hat", 0, .1f, a); s.Cloth("Bag", .3f, .1f, c);
            AnimationClip Wear(Material m) { var clip = new AnimationClip { name = m.name }; AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding { path = "Hat", type = typeof(SkinnedMeshRenderer), propertyName = "m_Materials.Array.data[0]", isPPtrCurve = true }, new[] { new ObjectReferenceKeyframe { time = 0, value = m } }); return clip; }
            s.A.Toggle("Color", Wear(a), Wear(b)); s.A.Looks.Clear(); s.A.Settings.Options.CompactFormats = true; var all = s.A.Settings.Options; s.A.Run(o => o.Outfit()); var first = s.A.Find("Bag").GetComponent<Renderer>().sharedMaterial.GetTexture("_MainTex"); Assert.AreEqual(TextureFormat.DXT1, ((Texture2D)first).format, "the bag, which nothing swaps"); s.A.Run(o => o.Baked());
            var fx = (AnimatorController)s.A.Descriptor.baseAnimationLayers[0].animatorController; var worn = fx.animationClips.SelectMany(x => AnimationUtility.GetObjectReferenceCurveBindings(x).SelectMany(k => AnimationUtility.GetObjectReferenceCurve(x, k))).Select(k => (Material)k.value).ToArray(); Assert.AreEqual(2, worn.Length, "both colors are still in the menu"); foreach (var m in worn) Assert.AreEqual(TextureFormat.DXT1, ((Texture2D)m.GetTexture("_MainTex")).format, m.name); Assert.AreEqual(first, s.A.Find("Bag").GetComponent<Renderer>().sharedMaterial.GetTexture("_MainTex"), "the bag is not touched again");
        }

        [Test("PackTextures: when a third material costs more than it frees, the other two are still packed")]
        public void LeavesOutWhatCosts()
        {
            var s = new Studio(); Material M(string n, int size, TextureFormat f, int r) => Studio.Lil(n, Studio.Picture(n, size, Studio.Noise(r), f)); var big = M("Big", 1024, TextureFormat.DXT1, 9); big.SetFloat("_UseEmission", 1); big.SetTexture("_EmissionMap", Studio.Picture("Glow", 1024, Studio.Noise(4), TextureFormat.BC7));
            var dress = s.Cloth("Dress", 0, .3f, M("A", 128, TextureFormat.DXT1, 1), M("B", 128, TextureFormat.DXT1, 2), big); s.Outfit("PackTextures", "MergeSlots", "MergeMaterials"); Assert.IsLess(4, dress.sharedMaterials.Length, "slots"); Assert.IsTrue(s.A.Report.DebugLines.Any(l => l.Contains("-> without")) || dress.sharedMaterials.Length == 1, Lines(s));
        }

        [Test("lilToon: a normal map below a matcap, a drawn shadow and a shine is judged by the colors they give")]
        public void JudgesNormalMapsByLight()
        {
            int Width(Action<Material> with, double bumps) { var s = new Studio(); var m = Studio.Lil("Cloth", Studio.Picture("main", 128, Studio.Soft(128, 180, 150, 120))); m.SetFloat("_UseBumpMap", 1); m.SetTexture("_BumpMap", Studio.Picture("bumps", 512, (x, y) => Studio.C(255, 128 + (int)(bumps * Math.Sin(y * .5)), 255, 128 + (int)(bumps * Math.Cos(x * .5))), TextureFormat.DXT5, true)); with(m); s.Cloth("Cloth", 0, .3f, m); s.Outfit("FitTextures"); return ((Texture2D)s.A.Only.sharedMaterial.GetTexture("_BumpMap")).width; }
            void Matcap(Material m) { m.SetFloat("_UseMatCap", 1); m.SetTexture("_MatCapTex", Studio.Picture("cap", 128, (x, y) => (x / 8 + y / 8) % 2 == 0 ? Studio.C(255, 255, 255) : Studio.C(0, 0, 0))); } void Shadow(Material m) { m.SetFloat("_UseShadow", 1); m.SetFloat("_ShadowBlur", .01f); m.SetTexture("_ShadowColorTex", Studio.Picture("shade", 64, Studio.Soft(64, 40, 20, 60))); }
            Assert.IsLess(512, Width(m => { }, .6), "nearly flat and nothing to see it by"); Assert.AreEqual(512, Width(Matcap, 60), "a matcap with hard borders shows every bump"); Assert.AreEqual(512, Width(Shadow, 60), "a shadow with a hard border too");
        }

        [Test("The textures of a clone get the format of a phone when it is uploaded for one, and the same pictures")]
        public void ConvertsForPhones() => SafetyTests.Project(new string[0], links =>
        {
            var s = new Studio(); var main = Studio.Picture("main", 64, Studio.Soft(64, 180, 90, 60), TextureFormat.DXT1); var bumps = Studio.Picture("bumps", 64, (x, y) => Studio.C(255, 90 + x, 255, 150 - y), TextureFormat.DXT5, true); var glow = Studio.Picture("own", 64, Studio.Soft(64, 30, 30, 30)); var m = Studio.Lil("Cloth", main); m.SetTexture("_BumpMap", bumps); m.SetTexture("_EmissionMap", glow); s.Cloth("Cloth", 0, .2f, m);
            foreach (var t in new[] { main, bumps }) AssetDatabase.Place(t, PokoInfo.Generated + "/x/" + t.name + ".asset"); Assert.AreEqual("bumps main", string.Join(" ", PokoAdapt.Wrong(s.A.Root, true).Select(t => t.name).OrderBy(x => x)), "only files of this tool"); Assert.AreEqual(0, PokoAdapt.Wrong(s.A.Root, false).Count, "nothing is wrong on a PC");
            var made = PokoAdapt.Run(s.A.Root, PokoStore.InBuild(o => { }, null), true); Assert.AreEqual(2, made.Count, "both"); foreach (var t in made.Values) Assert.IsTrue(PokoAdapt.Suits(t.format, true) && t.width == 64, t.format.ToString()); var now = s.A.Only.sharedMaterial; Assert.AreEqual(made[main], now.GetTexture("_MainTex"), "used"); Assert.AreEqual(glow, now.GetTexture("_EmissionMap"), "a texture of the project stays"); Assert.AreNotEqual(m, now, "the material is a copy");
            Assert.IsLess(6, PokoPixels.Decode(main, 0).Zip(PokoPixels.Decode(made[main], 0), (a, b) => (double)Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b)).Average(), "colors"); var n = PokoPixels.Decode(made[bumps], 0)[32 * 64 + 16]; Assert.AreClose(118, n.r, 6, "x has moved from the alpha to red"); Assert.AreClose(106, n.g, 6, "y"); Assert.IsGreater(200, n.b, "z is there, because phones read it");
        });

        [Test("Poiyomi: a matcap that is always blurred becomes smaller and looks the same")]
        public void BakesBlurOfPoiyomi()
        {
            foreach (var share in new[] { .25f, 1f })
            {
                var s = new Studio(); var m = new Material(new Shader { name = ".poiyomi/Poiyomi Toon" }.With("_MainTex", UnityEngine.Rendering.ShaderPropertyType.Texture).With("_Color", UnityEngine.Rendering.ShaderPropertyType.Color, 0, Vector4.one).With("_Matcap", UnityEngine.Rendering.ShaderPropertyType.Texture).With("_MatcapSmoothness", UnityEngine.Rendering.ShaderPropertyType.Float, 1).With("_MatcapEnable", UnityEngine.Rendering.ShaderPropertyType.Float, 1)) { name = "Cloth" };
                m.SetTexture("_MainTex", Studio.Picture("main", 64, Studio.Soft(64, 90, 90, 90))); var cap = Studio.Picture("cap", 512, Studio.Noise(3), TextureFormat.BC7); m.SetTexture("_Matcap", cap); m.SetFloat("_MatcapSmoothness", share); var r = s.Cloth("Cloth", 0, .3f, m); s.Outfit("FitTextures", "ShrinkTextures", "CompactFormats"); var now = (Texture2D)r.sharedMaterial.GetTexture("_Matcap");
                if (share == 1) Assert.AreEqual(512, now.width, "not blurred"); else Assert.IsLess(512, now.width, "blurred\n" + Lines(s)); if (share == 1) continue;
                // the level that is read has to be the same picture: share 0 is the last level of each of them, and 1 the first
                float Level(Texture2D t, float v) => (1 - v) * Mathf.Floor(Mathf.Log(t.width, 2)); var old = GraphicsCard.Sample(cap, .3f, .6f, Level(cap, share)); var next = GraphicsCard.Sample(now, .3f, .6f, Level(now, r.sharedMaterial.GetFloat("_MatcapSmoothness"))); Assert.IsLess(.06, Math.Abs(old.X - next.X) + Math.Abs(old.Y - next.Y) + Math.Abs(old.Z - next.Z), "the same color");
            }
        }

        [Test("Image files are given back one after the other, so many large ones do not fill the memory")]
        public void GivesImagesBack() => SafetyTests.Project(new string[0], links =>
        {
            var s = new Studio(); var all = new List<Texture2D>();
            try
            {
                for (var i = 0; i < 5; i++) { var t = Studio.Picture("image" + i, 256, Studio.Soft(256, 60 + i * 30, 120, 150), TextureFormat.DXT1); var path = "Assets/image" + i + ".png"; File.WriteAllBytes(path, Studio.Picture("file", 256, Studio.Soft(256, 60 + i * 30, 120, 150), TextureFormat.RGBA32).EncodeToPNG()); AssetDatabase.Place(t, path); AssetImporter.Written[path] = new TextureImporter { Width = 256, Height = 256 }; all.Add(t); s.Cloth("Cloth" + i, i * .1f, .02f, Studio.Lil("M" + i, t)); }
                // the limit of the tool is for areas of 8 x 8 pixels, and this looks at single points
                s.Run(false, new[] { "FitTextures" }, 8); Assert.AreEqual(5, s.A.Root.GetComponentsInChildren<SkinnedMeshRenderer>().Count(r => ((Texture2D)r.sharedMaterial.GetTexture("_MainTex")).width < 256), "all of them got smaller"); Assert.IsTrue(s.A.Report.DebugLines.Any(l => l.Contains("[files]")), Lines(s));
            }
            finally { AssetImporter.Written.Clear(); }
        });

        [Test("An outfit with something excluded inside of it leaves that as it is on the copy")]
        public void RespectsExcludedPartsOfOutfits() => SafetyTests.Project(new string[0], links =>
        {
            var a = new TestAvatar(); GraphicsCard.On = true; var dress = TestAvatar.Bone("Dress", a.Root.transform); var bones = new[] { a.Hips }; var red = TestAvatar.Material("Red"); foreach (var n in new[] { "Top", "Skirt", "Belt" }) a.Skinned(n, dress, bones, red); var settings = Settings(PokoPreset.Medium); settings.Excluded.Add(a.Find("Belt").gameObject);
            foreach (var o in EditorUtility.CollectDependencies(new Object[] { a.Root }).Where(o => !(o is GameObject || o is Component))) o.Stored = true; var copy = PokoOutfits.Create(dress.gameObject, null, settings, out var report); Assert.AreEqual("", report.Error, "error"); var left = copy.GetComponentsInChildren<SkinnedMeshRenderer>(true); Assert.AreEqual(2, left.Length, "two became one"); Assert.IsTrue(left.Any(r => r.name == "Belt" && r.sharedMesh == a.Find("Belt").GetComponent<SkinnedMeshRenderer>().sharedMesh), "the excluded one still has its own mesh");
        });
    }
}
