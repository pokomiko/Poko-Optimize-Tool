using System.Collections.Generic;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>Skin below clothes, joining with a look, and vertex numbers of materials that a menu puts on.</summary>
    [TestGroup("Wave 4 meshes")]
    public sealed class Wave4MeshTests
    {
        static readonly string[] Hidden = { "RemoveBlendShapes", "RemoveHiddenPolygons" };

        /// <summary>A shape that only moves the triangle of the hips, around a point between its corners.</summary>
        static void Scale(SkinnedMeshRenderer r, string name, float x, float y, float weight, Vector3 by = default)
        {
            var at = r.sharedMesh.vertices;
            r.sharedMesh.AddBlendShapeFrame(name, 100, at.Select((v, i) => i < 3 ? new Vector3((v.x - at[0].x - .1f) * (x - 1), (v.y - at[0].y - .1f) * (y - 1), 0) + by : Vector3.zero).ToArray(), null, null);
            r.SetBlendShapeWeight(r.sharedMesh.blendShapeCount - 1, weight);
        }

        static Material Colored(string name, float red, bool clear = false)
        {
            var m = TestAvatar.Material(name);
            m.color = new Color(red, 1 - red, 0, 1);
            if (clear) m.renderQueue = 3000;
            return m;
        }

        static TestAvatar Skin(out SkinnedMeshRenderer skin, bool clear = false)
        {
            var a = new TestAvatar();
            skin = a.Skinned("Skin", Colored("Skin", 1, clear));
            return a;
        }

        static int Triangles(Renderer r) => ((SkinnedMeshRenderer)r).sharedMesh.GetIndices(0).Length / 3;

        static void Slider(TestAvatar a, string shape) =>
            a.Toggle(shape, TestAvatar.Clip(shape + " off", ("Skin", typeof(SkinnedMeshRenderer), "blendShape." + shape, 0)), TestAvatar.Clip(shape + " on", ("Skin", typeof(SkinnedMeshRenderer), "blendShape." + shape, 100)));

        [Test("RemoveHiddenPolygons: what is left of the hidden skin does not keep meshes apart")]
        public void HiddenSkinDoesNotKeepMeshesApart()
        {
            foreach (var last in new[] { false, true })
            {
                // see-through ones, because others are joined without a look before the upload
                var a = Skin(out var skin, !last);
                // 5 % of the width is left, which still is several pixels
                Scale(skin, "Shrink_Arm", .05f, 1, 100);
                if (last) { Scale(skin, "Smile", 1, 1, 0, Vector3.up); Slider(a, "Smile"); }
                a.Skinned("Hair", a.Root.transform, new[] { TestAvatar.Bone("Head", a.Chest, .6f) }, Colored("Hair", 0, !last));
                a.Looks.Clear();
                a.Settings.CheckLook = true;
                var options = Hidden.Append("MergeMeshes").ToArray();
                if (last) a.Baked(options); else a.Outfit(options);
                Assert.AreEqual(1, a.Count<SkinnedMeshRenderer>(), "meshes");
                Assert.AreEqual(1, Triangles(a.Only), "triangles of the skin");
                Assert.AreEqual(1, a.Report.LooksChecked, "looks");
                a.Expect("log.hiddenPolygons", (last ? "Skin" : "Avatar_Merged") + " 1");
                Assert.AreEqual(last ? "Skin" : "Avatar_Merged", ((SkinnedMeshRenderer)a.Only).sharedMesh.name, "name of the mesh");
                Assert.AreEqual(last ? 1 : 0, ((SkinnedMeshRenderer)a.Only).sharedMesh.blendShapeCount, "shapes");
            }
        }

        [Test("RemoveHiddenPolygons: hidden skin also goes from a join that was looked at when no shape is at zero")]
        public void HiddenSkinGoesWithoutOtherShapes()
        {
            var a = Skin(out var skin);
            Scale(skin, "Shrink_Arm", .05f, 1, 100);
            a.Skinned("Hair", a.Root.transform, new[] { TestAvatar.Bone("Head", a.Chest, .6f) }, Colored("Hair", 0));
            a.Looks.Clear();
            a.Settings.CheckLook = true;
            a.Baked(Hidden.Append("MergeMeshes").ToArray());
            Assert.AreEqual(1, a.Count<SkinnedMeshRenderer>(), "meshes");
            Assert.AreEqual(1, a.Report.LooksChecked, "looks");
            Assert.AreEqual(1, Triangles(a.Only), "triangles of the skin");
        }

        [Test("MergeMeshes: a join that is looked at keeps the shapes that are at zero")]
        public void JoinWithALookKeepsShapes()
        {
            var a = Skin(out var skin);
            Scale(skin, "Smile", 1, 1, 0, Vector3.up);
            Slider(a, "Smile");
            a.Skinned("Hair", a.Root.transform, new[] { TestAvatar.Bone("Head", a.Chest, .6f) }, Colored("Hair", 0));
            a.Settings.CheckLook = true;
            a.Baked("MergeMeshes", "RemoveBlendShapes");
            Assert.AreEqual(1, a.Count<SkinnedMeshRenderer>(), "meshes");
            Assert.AreEqual(1, ((SkinnedMeshRenderer)a.Only).sharedMesh.blendShapeCount, "shapes");
        }

        [Test("MergeMeshes: a join that looks different has not copied the blendshapes")]
        public void RefusedJoinIsCheap()
        {
            // two see-through meshes, one behind the other. As one mesh they are drawn in the order of their slots from every side
            var a = Skin(out var skin, true);
            skin.transform.localPosition = Vector3.forward * .5f;
            var mesh = skin.sharedMesh;
            mesh.vertices = mesh.vertices.Select(v => v + Vector3.forward * .5f).ToArray();
            mesh.RecalculateBounds(); skin.localBounds = new Bounds(new Vector3(0, 0, .5f), Vector3.one);
            Scale(skin, "Smile", 1, 1, 0, Vector3.up);
            Slider(a, "Smile");
            var hair = a.Skinned("Hair", Colored("Hair", 0, true));
            hair.localBounds = new Bounds(Vector3.zero, Vector3.one);
            a.Settings.CheckLook = true;
            var before = Mesh.FramesWritten;
            a.Baked("MergeMeshes", "RemoveBlendShapes");
            Assert.AreEqual(2, a.Count<SkinnedMeshRenderer>(), "meshes");
            Assert.IsTrue(a.Report.LooksUndone > 0, "the join was tried");
            Assert.AreEqual(0, Mesh.FramesWritten - before, "frames of blendshapes");
        }

        [Test("RemoveHiddenPolygons: without a Shrink shape, a join that was looked at is not built a second time")]
        public void JoinWithoutHiddenSkinIsBuiltOnce()
        {
            var frames = new[] { new[] { "MergeMeshes" }, new[] { "MergeMeshes", "RemoveHiddenPolygons" } }.Select(options =>
            {
                var a = Skin(out var skin, true);
                Scale(skin, "Smile", 1, 1, 0, Vector3.up);
                a.Skinned("Hair", a.Root.transform, new[] { TestAvatar.Bone("Head", a.Chest, .6f) }, Colored("Hair", 0, true));
                a.Settings.CheckLook = true;
                var before = Mesh.FramesWritten;
                a.Outfit(options);
                Assert.AreEqual(1, a.Count<SkinnedMeshRenderer>(), "meshes");
                Assert.AreEqual(1, a.Report.LooksChecked, "looks");
                return Mesh.FramesWritten - before;
            }).ToArray();
            Assert.AreEqual(frames[0], frames[1], "frames of blendshapes");
        }

        [Test("MergeMeshes: a join at the end of a build that was looked at is not built a second time when the picture had every shape")]
        public void JoinAtTheEndIsBuiltOnce()
        {
            var frames = new[] { false, true }.Select(look =>
            {
                var a = new TestAvatar(); foreach (var n in new[] { "Shirt", "Hair" }) TestAvatar.Shape(a.Skinned(n, Colored(n, 0)), "Smile" + n, Vector3.up, 50); a.Settings.CheckLook = look;
                a.ToggleShapes("Smile", "Shirt", "SmileShirt", "Hair", "SmileHair"); var before = Mesh.FramesWritten; a.Baked("MergeMeshes");
                Assert.AreEqual(1, a.Count<SkinnedMeshRenderer>(), "meshes"); Assert.AreEqual(look ? 1 : 0, a.Report.LooksChecked, "looks"); return Mesh.FramesWritten - before;
            }).ToArray();
            Assert.AreEqual(frames[0], frames[1], "frames of blendshapes with and without a look");
        }

        [Test("RemoveHiddenPolygons: skin that another shape pulls apart again stays")]
        public void OtherShapesCountForHiddenSkin()
        {
            foreach (var moving in new[] { false, true })
            {
                var a = Skin(out var skin);
                Scale(skin, "Shrink_Arm", 0, 0, 100);
                Scale(skin, "Big", 1.6f, 1.6f, moving ? 0 : 100);
                if (moving) Slider(a, "Big");
                a.Baked(Hidden);
                Assert.AreEqual(2, Triangles(a.Only), (moving ? "moving" : "fixed") + ": triangles");
            }
            // one that is small because of another shape was not shrunk away
            var slim = Skin(out var thin);
            Scale(thin, "Shrink_Arm", .9f, .9f, 100);
            Scale(thin, "Thin", .15f, 1, 100);
            slim.Baked(Hidden);
            Assert.AreEqual(2, Triangles(slim.Only), "thin: triangles");
        }

        [Test("RemoveHiddenPolygons: shapes that only move the hidden skin, or that are never used, do not keep it")]
        public void HarmlessShapesKeepNoHiddenSkin()
        {
            foreach (var moving in new[] { false, true })
            {
                var a = Skin(out var skin);
                Scale(skin, "Shrink_Arm", .001f, .001f, 100);
                Scale(skin, "Other", moving ? 1 : 2, 1, 0, moving ? Vector3.up : default);
                if (moving) Slider(a, "Other");
                a.Looks.Clear();
                a.Baked(Hidden);
                Assert.AreEqual(1, Triangles(a.Only), (moving ? "moving" : "unused") + ": triangles");
            }
        }

        [Test("RemoveHiddenPolygons: what is only made small stays, and skin that is pulled to a stick goes")]
        public void SmallIsNotGone()
        {
            foreach (var (x, y, left) in new[] { (.3f, .3f, 2), (.05f, 1f, 1) })
            {
                var a = Skin(out var skin);
                Scale(skin, "Shrink_Horn", x, y, 100);
                if (left == 1) a.Looks.Clear();
                a.Outfit(Hidden);
                Assert.AreEqual(left, Triangles(a.Only), x + " x " + y + ": triangles");
            }
        }

        [Test("RemoveUnusedPhysBones: one that only moved hidden skin goes as well")]
        public void PhysBoneOfHiddenSkin()
        {
            foreach (var on in new[] { true, false })
            {
                var a = new TestAvatar();
                var tail = TestAvatar.Bone("Tail", a.Hips);
                var skin = a.Skinned("Skin", a.Root.transform, new[] { tail, a.Chest }, Colored("Skin", 1));
                Scale(skin, "Shrink_Tail", 0, 0, 100);
                TestAvatar.PhysBone(tail);
                a.Looks.Clear();
                a.Baked(on ? Hidden.Append("RemoveUnusedPhysBones").ToArray() : new[] { "RemoveBlendShapes", "RemoveUnusedPhysBones" });
                Assert.AreEqual(on ? 0 : 1, a.Count<VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone>(), "PhysBones");
                a.Expect("log.pbUnused", on ? "1" : null);
            }
        }

        [Test("A material that a menu puts on keeps the vertex numbers that it needs")]
        public void SwappedMaterialsKeepVertexNumbers()
        {
            var fur = new Shader { name = "Hidden/lilToonFur" }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one);
            var toy = new Shader { name = "Some/Toon" }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one).With("_SPS_Bake", ShaderPropertyType.Texture);
            foreach (var puts in new[] { "plain", "fur", "sps" })
            {
                var a = Skin(out var skin);
                var old = skin.sharedMesh;
                old.SetTriangles(old.GetIndices(0).Reverse().ToArray(), 0);
                Scale(skin, "Unused", 2, 2, 0);
                if (puts == "fur") Scale(skin, "Shrink_Arm", 0, 0, 100);
                var other = TestAvatar.Material("Other", null, puts == "fur" ? fur : puts == "sps" ? toy : null);
                if (puts == "sps") other.SetTexture("_SPS_Bake", TestAvatar.Texture("bake"));
                var clip = new AnimationClip { name = "puts on" };
                AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding { path = "Skin", type = typeof(SkinnedMeshRenderer), propertyName = "m_Materials.Array.data[0]", isPPtrCurve = true }, new[] { new ObjectReferenceKeyframe { value = other } });
                a.Toggle("Other", TestAvatar.Clip("nothing"), clip);
                var places = skin.sharedMesh.vertices;
                a.Baked(Hidden);
                var now = ((SkinnedMeshRenderer)a.Only).sharedMesh;
                if (puts == "sps") { Assert.AreEqual(old, now, "a mesh that is known by its vertices stays"); continue; }
                Assert.AreEqual(0, now.blendShapeCount, puts + ": shapes");
                // those of the chest, which no shape moves
                Assert.AreEqual(puts == "fur", now.vertices.Skip(3).SequenceEqual(places.Skip(3)), puts + ": every vertex has its old number");
                Assert.AreEqual(2, Triangles(a.Only), puts + ": triangles");
            }
        }
    }
}
