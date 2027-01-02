// Small avatars for the functional tests, and a picture of them that needs no graphics card.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>
    /// An avatar with hips and a chest. Everything that is put on it counts as a file of the project, and <see cref="Outfit"/> and <see cref="Baked"/>
    /// fail the test when such a file changes, or when the avatar looks different afterwards.
    /// </summary>
    internal sealed class TestAvatar
    {
        public readonly GameObject Root = new GameObject("Avatar");
        public readonly VRCAvatarDescriptor Descriptor;
        public readonly Transform Hips, Chest;
        public readonly PokoSettings Settings = new PokoSettings { Preset = PokoPreset.Custom, Options = new PokoOptions(), CheckLook = false };
        public readonly AnimatorController Fx = new AnimatorController { name = "FX" };
        public PokoReport Report;
        /// <summary>Values of the animator parameters for which the avatar has to look the same before and after.</summary>
        public readonly List<Dictionary<string, float>> Looks = new List<Dictionary<string, float>> { new Dictionary<string, float>() };

        public static readonly Shader Unlit = new Shader { name = "Unlit/Texture" }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one);
        public static readonly Shader LilToon = new Shader { name = "lilToon" }.With("_MainTex", ShaderPropertyType.Texture).With("_Color", ShaderPropertyType.Color, 0, Vector4.one)
            .With("_UseMatCap", ShaderPropertyType.Int).With("_MatCapTex", ShaderPropertyType.Texture).With("_MatCapColor", ShaderPropertyType.Color, 0, Vector4.one);

        public TestAvatar()
        {
            GraphicsCard.On = false;
            UnityEngine.SceneManagement.SceneManager.Roots.Clear();
            UnityEngine.SceneManagement.SceneManager.Roots.Add(Root);
            Descriptor = Root.AddComponent<VRCAvatarDescriptor>();
            Descriptor.baseAnimationLayers = new[] { new VRCAvatarDescriptor.CustomAnimLayer { type = VRCAvatarDescriptor.AnimLayerType.FX, animatorController = Fx } };
            Hips = Bone("Hips", Root.transform, 0, 1, 0);
            Chest = Bone("Chest", Hips, 0, .3f, 0);
            AddLayer("Base");
        }

        // ---------------------------------------------------------------- objects

        public static Transform Bone(string name, Transform parent, float x = 0, float y = -.1f, float z = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, z);
            return t;
        }

        /// <summary>A chain of bones, each below the one before.</summary>
        public static Transform[] Chain(string name, Transform parent, int count, float x = 0)
        {
            var bones = new Transform[count];
            for (var i = 0; i < count; i++) bones[i] = Bone(name + (i == 0 ? "" : "_" + i), i == 0 ? parent : bones[i - 1], i == 0 ? x : 0);
            return bones;
        }

        public static Texture2D Texture(string name) => new Texture2D(64, 64) { name = name };
        public static Material Material(string name, Texture texture = null, Shader shader = null)
        {
            var m = new Material(shader ?? Unlit) { name = name };
            if (texture) m.SetTexture("_MainTex", texture);
            return m;
        }

        /// <summary>One material slot for each material, with one triangle for each bone at the place of that bone.</summary>
        static Mesh Mesh(string name, Transform at, Transform[] bones, int slots)
        {
            var mesh = new Mesh { name = name };
            var vertices = new List<Vector3>(); var uvs = new List<Vector2>();
            for (var slot = 0; slot < slots; slot++)
                foreach (var b in bones)
                    for (var corner = 0; corner < 3; corner++)
                    {
                        vertices.Add(at.InverseTransformPoint(b.position + new Vector3(corner == 1 ? .25f : 0, corner == 2 ? .25f : 0, slot * .5f)));
                        uvs.Add(new Vector2(corner == 1 ? 1 : 0, corner == 2 ? 1 : 0));
                    }
            mesh.SetVertices(vertices);
            mesh.normals = vertices.Select(_ => Vector3.forward).ToArray();
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = slots;
            for (var slot = 0; slot < slots; slot++) mesh.SetTriangles(Enumerable.Range(slot * bones.Length * 3, bones.Length * 3).ToArray(), slot);
            return mesh;
        }

        public SkinnedMeshRenderer Skinned(string name, Transform parent, Transform[] bones, params Material[] materials)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            var mesh = Mesh(name, g.transform, bones, materials.Length);
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * g.transform.localToWorldMatrix).ToArray();
            using (var counts = new Unity.Collections.NativeArray<byte>(Enumerable.Repeat((byte)1, mesh.vertexCount).ToArray(), Unity.Collections.Allocator.Temp))
            using (var weights = new Unity.Collections.NativeArray<BoneWeight1>(Enumerable.Range(0, mesh.vertexCount).Select(v => new BoneWeight1 { boneIndex = v / 3 % bones.Length, weight = 1 }).ToArray(), Unity.Collections.Allocator.Temp))
                mesh.SetBoneWeights(counts, weights);
            var r = g.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh;
            r.bones = bones;
            r.rootBone = Hips;
            r.localBounds = mesh.bounds;
            r.sharedMaterials = materials;
            return r;
        }
        public SkinnedMeshRenderer Skinned(string name, params Material[] materials) => Skinned(name, Root.transform, new[] { Hips, Chest }, materials);

        public static MeshRenderer Static(string name, Transform parent, Material material)
        {
            var t = Bone(name, parent, .5f);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = Mesh(name, t, new[] { t }, 1);
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            return r;
        }

        /// <summary>A blendshape that moves every vertex by <paramref name="by"/>.</summary>
        public static void Shape(SkinnedMeshRenderer r, string name, Vector3 by, float weight = 0)
        {
            var mesh = r.sharedMesh;
            mesh.AddBlendShapeFrame(name, 100, Enumerable.Repeat(by, mesh.vertexCount).ToArray(), null, null);
            r.SetBlendShapeWeight(mesh.blendShapeCount - 1, weight);
        }

        public static VRCPhysBone PhysBone(Transform root, bool grab = false)
        {
            var p = root.gameObject.AddComponent<VRCPhysBone>();
            p.allowGrabbing = grab ? VRCPhysBoneBase.AdvancedBool.True : VRCPhysBoneBase.AdvancedBool.False;
            return p;
        }

        // ---------------------------------------------------------------- animator

        public static AnimationClip Clip(string name, params (string path, Type type, string property, float value)[] curves)
        {
            var clip = new AnimationClip { name = name };
            foreach (var c in curves) AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(c.path, c.type, c.property), new AnimationCurve(new Keyframe(0, c.value, 0, 0)));
            return clip;
        }

        public AnimatorStateMachine AddLayer(string name, params AnimatorState[] states)
        {
            var machine = new AnimatorStateMachine { name = name, states = states.Select(s => new ChildAnimatorState { state = s }).ToArray(), defaultState = states.FirstOrDefault() };
            Fx.layers = Fx.layers.Append(new AnimatorControllerLayer { name = name, stateMachine = machine, defaultWeight = 1 }).ToArray();
            return machine;
        }

        public void AddParameter(string name, AnimatorControllerParameterType type = AnimatorControllerParameterType.Bool, float value = 0) => Fx.parameters = Fx.parameters.Append(new AnimatorControllerParameter { name = name, type = type, defaultFloat = value }).ToArray();

        /// <summary>A layer that switches between two clips, and the looks to check for it.</summary>
        public void Toggle(string parameter, AnimationClip off, AnimationClip on)
        {
            AddParameter(parameter);
            AnimatorState a = new AnimatorState { name = "Off", motion = off }, b = new AnimatorState { name = "On", motion = on };
            a.transitions = new[] { new AnimatorStateTransition { destinationState = b, conditions = new[] { new AnimatorCondition { mode = AnimatorConditionMode.If, parameter = parameter } } } };
            b.transitions = new[] { new AnimatorStateTransition { destinationState = a, conditions = new[] { new AnimatorCondition { mode = AnimatorConditionMode.IfNot, parameter = parameter } } } };
            AddLayer(parameter, a, b);
            foreach (var look in Looks.ToArray()) Looks.Add(new Dictionary<string, float>(look) { [parameter] = 1 });
        }
        /// <summary>A toggle that moves shapes between 0 and 100, given as mesh and shape in turns.</summary>
        public void ToggleShapes(string parameter, params string[] shapes)
        {
            (string, Type, string, float)[] At(float v) => Enumerable.Range(0, shapes.Length / 2).Select(i => (shapes[i * 2], typeof(SkinnedMeshRenderer), "blendShape." + shapes[i * 2 + 1], v)).ToArray();
            Toggle(parameter, Clip(parameter + " off", At(0)), Clip(parameter + " on", At(100)));
        }
        public void ToggleObject(string parameter, params string[] paths) =>
            Toggle(parameter, Clip(parameter + " off", paths.Select(p => (p, typeof(GameObject), "m_IsActive", 0f)).ToArray()), Clip(parameter + " on", paths.Select(p => (p, typeof(GameObject), "m_IsActive", 1f)).ToArray()));

        /// <summary>The FX controller that the avatar uses now.</summary>
        public AnimatorController NowFx => (AnimatorController)Descriptor.baseAnimationLayers[0].animatorController;
        public string[] LayerNames => NowFx.layers.Select(l => l.name).ToArray();

        // ---------------------------------------------------------------- running

        public void Outfit(params string[] options) => Run(o => o.Outfit(), options);
        public void Baked(params string[] options) => Run(o => o.Baked(), options);

        public void Run(Action<PokoOptimizer> work, params string[] options)
        {
            foreach (var name in options) typeof(PokoOptions).GetField(name).SetValue(Settings.Options, true);
            var files = EditorUtility.CollectDependencies(new Object[] { Root }).Where(o => !(o is GameObject || o is Component)).ToDictionary(o => o, PokoFields.Text);
            foreach (var f in files.Keys) f.Stored = true;
            var before = Looks.Select(Picture).ToArray();
            Report = new PokoReport();
            var store = PokoStore.InBuild(_ => { }, null);
            work(new PokoOptimizer(Root, Settings, Report, store));
            store.Finish(Root);
            foreach (var f in files) Assert.IsTrue(f.Key && PokoFields.Text(f.Key) == f.Value, "the project file stays as it was: " + f.Key);
            for (var i = 0; i < before.Length; i++) Assert.SequenceEqual(before[i], Picture(Looks[i]), "the avatar looks the same with " + string.Join(", ", Looks[i].Where(p => p.Value != 0).Select(p => p.Key).DefaultIfEmpty("no toggle")));
        }

        public int Count<T>() where T : Component => Root.GetComponentsInChildren<T>(true).Length;
        public Transform Find(string name) => Root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        public Renderer Only => Root.GetComponentsInChildren<Renderer>(true).Single();

        /// <summary>The numbers of a report line, or null when it is not in the report.</summary>
        public string Said(string key) => Report.Lines.Where(l => l.Key == key).Select(l => string.Join(" ", l.Args)).FirstOrDefault();
        public void Expect(string key, string args) => Assert.AreEqual(args, Said(key), "report line " + key);

        // ---------------------------------------------------------------- the picture

        /// <summary>
        /// Every triangle that can be seen, with the place, normal and UV of its corners, the side it can be seen from and the look of its material. The body is posed, so wrong bones
        /// and bind poses show up, and the FX animator is played with the given parameters.
        /// </summary>
        internal string[] Picture(Dictionary<string, float> parameters)
        {
            var copy = Object.Instantiate(Root);
            try
            {
                // VRChat never gets these
                foreach (var t in copy.GetComponentsInChildren<Transform>(true)) if (t && t != copy.transform && t.CompareTag("EditorOnly")) Object.DestroyImmediate(t.gameObject);
                Play(copy, parameters);
                foreach (var t in copy.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Hips" || t.name == "Chest" || t.name.StartsWith("Move")))
                {
                    t.localPosition += new Vector3(t.name.Length, 2, 1);
                    t.localRotation *= new Quaternion(0, 0, .6f, .8f);
                }
                return copy.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled).SelectMany(Triangles).OrderBy(t => t, StringComparer.Ordinal).ToArray();
            }
            finally { Object.DestroyImmediate(copy); }
        }

        static IEnumerable<string> Triangles(Renderer r)
        {
            var s = r as SkinnedMeshRenderer;
            var mesh = s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            var uvs = mesh.uv;
            for (var i = 0; s && i < mesh.blendShapeCount; i++)
            {
                var delta = new Vector3[vertices.Length];
                mesh.GetBlendShapeFrameVertices(i, 0, delta, null, null);
                for (var v = 0; v < delta.Length; v++) vertices[v] += delta[v] * (s.GetBlendShapeWeight(i) / mesh.GetBlendShapeFrameWeight(i, 0));
            }
            var place = Enumerable.Repeat(r.transform.localToWorldMatrix, vertices.Length).ToArray();
            if (s)
            {
                var counts = mesh.GetBonesPerVertex(); var weights = mesh.GetAllBoneWeights(); var at = 0;
                for (var v = 0; v < vertices.Length; v++)
                {
                    Assert.AreEqual((byte)1, counts[v], "test meshes have one bone for each vertex");
                    var b = weights[at++].boneIndex;
                    place[v] = s.bones[b].localToWorldMatrix * mesh.bindposes[b];
                }
            }
            string T(float x) => (Math.Round(x, 2) + 0.0).ToString("0.00", CultureInfo.InvariantCulture);
            string Corner(int v) { Vector3 p = place[v].MultiplyPoint3x4(vertices[v]), n = place[v].MultiplyVector(normals[v]); return string.Join(",", new[] { p.x, p.y, p.z, n.x, n.y, n.z, uvs[v].x, uvs[v].y }.Select(T)); }
            // Unity turns the triangles of a mirrored object around
            var mirrored = (s && s.rootBone ? s.rootBone : r.transform).localToWorldMatrix.determinant < 0;
            for (var slot = 0; slot < mesh.subMeshCount; slot++)
            {
                var m = r.sharedMaterials[slot];
                var look = m.shader.name + " " + m.GetVector("_Color") + " " + (m.GetTexture("_MainTex") is Texture t ? t.name : "-");
                var indices = mesh.GetIndices(slot);
                for (var i = 0; i < indices.Length; i += 3) 
                {
                    Vector3 P(int corner) { var v = indices[i + corner]; return place[v].MultiplyPoint3x4(vertices[v]); }
                    var front = Vector3.Cross(P(1) - P(0), P(2) - P(0)).normalized * (mirrored ? -1 : 1);
                    yield return look + " | " + T(front.x) + "," + T(front.y) + "," + T(front.z) + " | " + string.Join(" ", indices.Skip(i).Take(3).Select(Corner).OrderBy(c => c, StringComparer.Ordinal));
                }
            }
        }

        /// <summary>Lets every FX layer settle and writes what its motion says. All states of these avatars write defaults.</summary>
        static void Play(GameObject avatar, Dictionary<string, float> parameters)
        {
            var fx = (AnimatorController)avatar.GetComponent<VRCAvatarDescriptor>().baseAnimationLayers[0].animatorController;
            float Value(string name)
            {
                if (parameters.TryGetValue(name, out var v)) return v;
                var p = fx.parameters.Single(x => x.name == name);
                return p.type == AnimatorControllerParameterType.Float ? p.defaultFloat : p.type == AnimatorControllerParameterType.Int ? p.defaultInt : p.defaultBool ? 1 : 0;
            }
            bool Holds(AnimatorCondition c)
            {
                var v = Value(c.parameter);
                // the animator only knows these two for whole numbers
                if (c.mode == AnimatorConditionMode.Equals || c.mode == AnimatorConditionMode.NotEqual) Assert.AreEqual(AnimatorControllerParameterType.Int, fx.parameters.Single(x => x.name == c.parameter).type, c.mode + " with " + c.parameter);
                return c.mode == AnimatorConditionMode.If ? v != 0 : c.mode == AnimatorConditionMode.IfNot ? v == 0 : c.mode == AnimatorConditionMode.Greater ? v > c.threshold : c.mode == AnimatorConditionMode.Less ? v < c.threshold
                    : c.mode == AnimatorConditionMode.Equals ? v == c.threshold : v != c.threshold;
            }
            // what a motion writes
            Dictionary<EditorCurveBinding, float> Read(Motion motion)
            {
                var all = new Dictionary<EditorCurveBinding, float>();
                if (motion is AnimationClip clip) foreach (var b in AnimationUtility.GetCurveBindings(clip)) all[b] = AnimationUtility.GetEditorCurve(clip, b).Evaluate(0);
                if (!(motion is BlendTree tree) || tree.children.Length == 0) return all;
                if (tree.blendType == BlendTreeType.Direct)
                    foreach (var c in tree.children)
                    {
                        Assert.AreEqual(1f, Value(c.directBlendParameter), "a toggle always counts in full");
                        foreach (var x in Read(c.motion)) all[x.Key] = (all.TryGetValue(x.Key, out var sum) ? sum : 0) + x.Value;
                    }
                else if (tree.blendType == BlendTreeType.Simple1D)
                {
                    // beyond its ends a tree stays at the first or the last motion, and in between it blends the two beside the value
                    var v = Value(tree.blendParameter);
                    int from = Array.FindLastIndex(tree.children, c => c.threshold <= v), to = Array.FindIndex(tree.children, c => c.threshold >= v);
                    if (from < 0) from = to;
                    if (to < 0) to = from;
                    ChildMotion low = tree.children[from], high = tree.children[to];
                    var one = Read(low.motion);
                    if (from == to) return one;
                    var two = Read(high.motion);
                    Assert.IsTrue(one.Count == two.Count && one.Keys.All(two.ContainsKey), "blends with something that is missing");
                    foreach (var x in one) all[x.Key] = x.Value + (two[x.Key] - x.Value) * (v - low.threshold) / (high.threshold - low.threshold);
                }
                else throw new NotSupportedException();
                return all;
            }
            foreach (var layer in fx.layers)
            {
                var machine = layer.stateMachine;
                var state = machine.defaultState;
                for (var i = 0; i < 9 && state; i++)
                    state = machine.anyStateTransitions.Where(t => t.destinationState != state).Concat(state.transitions).FirstOrDefault(t => t.conditions.All(Holds))?.destinationState ?? state;
                if (!state || layer.defaultWeight <= 0) continue;
                foreach (var x in Read(state.motion))
                {
                    var o = AnimationUtility.GetAnimatedObject(avatar, x.Key);
                    var name = x.Key.propertyName; var v = x.Value;
                    if (name == "m_IsActive" || name == "m_Enabled") Assert.IsTrue(v == 0 || v == 1, x.Key.path + " is half on");
                    if (o is GameObject g) g.SetActive(v != 0);
                    else if (o is SkinnedMeshRenderer r && name.StartsWith("blendShape.")) { var i = r.sharedMesh.GetBlendShapeIndex(name.Substring(11)); if (i >= 0) r.SetBlendShapeWeight(i, v); }
                    else if (o is Behaviour c && name == "m_Enabled") c.enabled = v != 0;
                }
            }
        }
    }
}
