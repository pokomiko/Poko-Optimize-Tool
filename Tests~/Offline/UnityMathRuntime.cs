// Minimal faithful math & data-holder runtime for executing pure C# logic in Poko's linked
// production sources outside Unity. Never fakes Unity scene/GPU/AssetDatabase behavior.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace PokoOptimizedTool
{
    // Minimal reference shims ONLY for constants/symbols cross-referenced by linked pure methods.
    // These do not reimplement any algorithm under test.
    internal static class PokoGraphics { public const int Tile = 16; }
    internal static class PokoUploadCount { public const int Most = 256; }
    internal static class PokoPreview
    {
        public static string Safe(string name) => throw new NotSupportedException();
    }
    internal sealed class PokoUsage
    {
        public static HashSet<UnityEngine.Transform> PointsAt(UnityEngine.Component c) => new HashSet<UnityEngine.Transform>();
        public static bool IsType(UnityEngine.Component c, string typeName) => c && c.GetType().Name == typeName;
        public HashSet<UnityEngine.Transform> WeightedBones(UnityEngine.GameObject root) => new HashSet<UnityEngine.Transform>();
        public bool IsScaled(UnityEngine.Transform t) => false;
    }
    internal static class PokoMaterials
    {
        public static UnityEngine.Material Copy(UnityEngine.Material m) => throw new NotSupportedException();
        public static void ReplaceInLists(UnityEngine.GameObject root, Dictionary<UnityEngine.Material, UnityEngine.Material> own) => throw new NotSupportedException();
    }
    internal sealed class PokoStore
    {
        public T Add<T>(T o, string name) where T : UnityEngine.Object => throw new NotSupportedException();
    }
}

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Class)] public sealed class AddComponentMenu : Attribute { public AddComponentMenu(string menuName) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HideInInspector : Attribute { }

    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }
    public enum TextureFormat { Alpha8 = 1, ARGB4444 = 2, RGB24 = 3, RGBA32 = 4, ARGB32 = 5, RGB565 = 7, R16 = 9, DXT1 = 10, DXT5 = 12, RFloat = 18, RGFloat = 19, RGBAFloat = 20, BC4 = 26, BC5 = 27, BC6H = 24, BC7 = 25, DXT1Crunched = 28, DXT5Crunched = 29, PVRTC_RGB2 = 30, PVRTC_RGBA2 = 31, PVRTC_RGB4 = 32, PVRTC_RGBA4 = 33, ETC_RGB4 = 34, ETC2_RGB = 45, ETC2_RGBA8 = 47, ASTC_4x4 = 48, ASTC_5x5 = 49, ASTC_6x6 = 50, ASTC_8x8 = 51, ASTC_10x10 = 52, ASTC_12x12 = 53, R8 = 63, ETC_RGB4Crunched = 64, ETC2_RGBA8Crunched = 65 }
    public enum RenderTextureFormat { ARGB32 = 0, Depth = 1, ARGBHalf = 2, ARGBFloat = 11, RGFloat = 12, RFloat = 14, R8 = 16 }
    public enum RenderTextureReadWrite { Default = 0, Linear = 1, sRGB = 2 }
    public enum TextureWrapMode { Repeat = 0, Clamp = 1, Mirror = 2, MirrorOnce = 3 }
    public enum FilterMode { Point = 0, Bilinear = 1, Trilinear = 2 }
    public enum MeshTopology { Triangles = 0, Quads = 2, Lines = 3, LineStrip = 4, Points = 5 }
    public enum SystemLanguage { English = 10, Japanese = 22, Korean = 23, Thai = 36, Chinese = 6, ChineseSimplified = 40, ChineseTraditional = 41 }
    public enum WeightedMode { None = 0, In = 1, Out = 2, Both = 3 }
    public enum TextAnchor { UpperLeft = 0, UpperCenter = 1, UpperRight = 2, MiddleLeft = 3, MiddleCenter = 4, MiddleRight = 5, LowerLeft = 6, LowerCenter = 7, LowerRight = 8 }
    public enum TextClipping { Overflow = 0, Clip = 1 }
    public enum FontStyle { Normal = 0, Bold = 1, Italic = 2, BoldAndItalic = 3 }
    public enum SkinQuality { Auto = 0, Bone1 = 1, Bone2 = 2, Bone4 = 4 }
    public enum WrapMode { Default = 0, Once = 1, Loop = 2, PingPong = 4, ClampForever = 8 }
    public enum MaterialGlobalIlluminationFlags { None = 0, RealtimeEmissive = 1, BakedEmissive = 2, AnyEmissive = 3, EmissiveIsBlack = 4 }
    public enum FindObjectsInactive { Exclude = 0, Include = 1 }
    public enum FindObjectsSortMode { None = 0, InstanceID = 1 }

    public class Object
    {
        public string name { get; set; } = "";
        public HideFlags hideFlags { get; set; }
        public int GetInstanceID() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        public static implicit operator bool(Object exists) => exists != null;
        public static bool operator ==(Object x, Object y) => ReferenceEquals(x, y);
        public static bool operator !=(Object x, Object y) => !ReferenceEquals(x, y);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        public static void DestroyImmediate(Object obj) { }
        public static T Instantiate<T>(T original) where T : Object => throw new NotSupportedException();
    }

    public class ScriptableObject : Object { }

    public class Component : Object
    {
        public Transform transform { get; internal set; }
        public GameObject gameObject { get; internal set; }
        public string tag { get; set; } = "Untagged";
        public bool CompareTag(string t) => string.Equals(tag, t, StringComparison.Ordinal);
        public T GetComponent<T>() => throw new NotSupportedException();
        public T[] GetComponents<T>() => Array.Empty<T>();
        public bool TryGetComponent<T>(out T component) { component = default; return false; }
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => Array.Empty<T>();
    }

    public class Behaviour : Component { public bool enabled { get; set; } = true; }
    public class MonoBehaviour : Behaviour { }

    public sealed class GameObject : Object
    {
        public Transform transform { get; }
        public int layer { get; set; }
        public string tag { get; set; } = "Untagged";
        public bool activeSelf { get; private set; } = true;
        public GameObject() : this("") { }
        public GameObject(string name) { this.name = name; transform = new Transform(this); }
        public void SetActive(bool value) => activeSelf = value;
        public bool CompareTag(string t) => string.Equals(tag, t, StringComparison.Ordinal);
        public T GetComponent<T>() => throw new NotSupportedException();
        public bool TryGetComponent<T>(out T component) { component = default; return false; }
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => Array.Empty<T>();
    }

    public class Transform : Component, IEnumerable
    {
        private readonly List<Transform> _children = new List<Transform>();
        private Transform _parent;
        public Vector3 localPosition { get; set; } = Vector3.zero;
        public Quaternion localRotation { get; set; } = Quaternion.identity;
        public Vector3 localScale { get; set; } = Vector3.one;
        public Matrix4x4 localToWorldMatrix
        {
            get
            {
                var own = Matrix4x4.TRS(localPosition, localRotation, localScale);
                return _parent ? _parent.localToWorldMatrix * own : own;
            }
        }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
        public int childCount => _children.Count;
        public Transform parent { get => _parent; set => SetParent(value, false); }

        internal Transform(GameObject owner) { gameObject = owner; transform = this; }

        public void SetParent(Transform p, bool worldPositionStays)
        {
            _parent?._children.Remove(this);
            _parent = p;
            if (p != null && !p._children.Contains(this)) p._children.Add(this);
        }

        public bool IsChildOf(Transform ancestor)
        {
            for (var t = this; t != null; t = t._parent)
                if (t == ancestor) return true;
            return false;
        }

        public IEnumerator GetEnumerator() => _children.GetEnumerator();
    }


    public class Texture : Object
    {
        public virtual int width { get; set; }
        public virtual int height { get; set; }
        public GraphicsFormat graphicsFormat { get; set; }
        public int mipmapCount { get; set; } = 1;
        public TextureWrapMode wrapModeU { get; set; }
        public TextureWrapMode wrapModeV { get; set; }
        public FilterMode filterMode { get; set; }
        public int anisoLevel { get; set; }
        public float mipMapBias { get; set; }
        public IntPtr GetNativeTexturePtr() => IntPtr.Zero;
    }

    public sealed class Texture2D : Texture
    {
        public TextureFormat format { get; set; } = TextureFormat.RGBA32;
        public bool streamingMipmaps { get; set; }
        public int requestedMipmapLevel { get; set; }
        public bool IsRequestedMipmapLevelLoaded() => true;
        public void ClearRequestedMipmapLevel() { }
        public Texture2D(int width, int height) { this.width = width; this.height = height; }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain) : this(width, height, format, mipChain, false) { }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain, bool linear)
        {
            this.width = width; this.height = height; this.format = format;
            mipmapCount = mipChain ? (1 + Mathf.FloorToInt(Mathf.Log(Mathf.Max(width, height), 2))) : 1;
            graphicsFormat = GraphicsFormatUtility.GetGraphicsFormat(format, !linear);
        }
        public Texture2D(int width, int height, GraphicsFormat format, TextureCreationFlags flags) { this.width = width; this.height = height; graphicsFormat = format; }
        public static Texture2D CreateExternalTexture(int w, int h, TextureFormat f, bool m, bool l, IntPtr p) => throw new NotSupportedException();
        public Unity.Collections.NativeArray<T> GetRawTextureData<T>() where T : struct => throw new NotSupportedException();
        public void ReadPixels(Rect s, int x, int y, bool r = true) => throw new NotSupportedException();
        public void SetPixels32(Color32[] colors, int miplevel = 0) => throw new NotSupportedException();
        public void Apply(bool updateMipmaps = true, bool makeNoLongerReadable = false) { }
    }

    public sealed class RenderTexture : Texture
    {
        public static RenderTexture active { get; set; }
        public RenderTexture(int w, int h, int d, RenderTextureFormat f) { width = w; height = h; }
        public RenderTexture(int w, int h, int d, GraphicsFormat f) { width = w; height = h; graphicsFormat = f; }
        public RenderTexture(int w, int h, int d, RenderTextureFormat f, RenderTextureReadWrite rw) { width = w; height = h; }
        public bool Create() => throw new NotSupportedException();
        public void Release() { }
    }
    public sealed class Texture2DArray : Texture { public int depth { get; set; } }
    public sealed class Texture3D : Texture { public int depth { get; set; } }
    public sealed class Cubemap : Texture { }

    public sealed class Shader : Object
    {
        public bool isSupported => false;
        public static Shader Find(string n) => null;
        public int GetPropertyCount() => 0;
        public int FindPropertyIndex(string name) => -1;
        public string GetPropertyName(int i) => "";
        public string GetPropertyDescription(int i) => "";
        public string[] GetPropertyAttributes(int i) => Array.Empty<string>();
        public string GetPropertyTextureDefaultName(int i) => "";
    }
    public sealed class Material : Object
    {
        public Shader shader { get; set; }
        public int renderQueue { get; set; } = 2000;
        public string[] GetTexturePropertyNames() => Array.Empty<string>();
        public bool HasProperty(string n) => false;
        public bool HasFloat(string n) => false;
        public bool HasInteger(string n) => false;
        public Texture GetTexture(string n) => null;
        public void SetTexture(string n, Texture v) { }
        public Vector2 GetTextureScale(string n) => Vector2.one;
        public Vector2 GetTextureOffset(string n) => Vector2.zero;
        public float GetFloat(string n) => 0;
        public Color GetColor(string n) => Color.white;
        public Vector4 GetVector(string n) => Vector4.zero;
        public int GetInt(string n) => 0;
        public int GetInteger(string n) => 0;
        public string GetTag(string t, bool s, string d = "") => d;
        public bool IsKeywordEnabled(string k) => false;
        public int passCount => 0;
    }

    public sealed class Mesh : Object
    {
        public sealed class TestBlendShape { public string Name; public float[] FrameWeights; }
        public List<TestBlendShape> TestShapes { get; } = new List<TestBlendShape>();
        public int vertexCount { get; set; }
        public int subMeshCount { get; set; }
        public int vertexBufferCount => 0;
        public IndexFormat indexFormat { get; set; }
        public Vector3[] vertices { get; set; } = Array.Empty<Vector3>();
        public Vector3[] normals { get; set; } = Array.Empty<Vector3>();
        public Vector4[] tangents { get; set; } = Array.Empty<Vector4>();
        public Vector2[] uv { get; set; } = Array.Empty<Vector2>();
        public Color[] colors { get; set; } = Array.Empty<Color>();
        public Color32[] colors32 { get; set; } = Array.Empty<Color32>();
        public Matrix4x4[] bindposes { get; set; } = Array.Empty<Matrix4x4>();
        public int bindposeCount => bindposes.Length;
        public BoneWeight[] boneWeights { get; set; } = Array.Empty<BoneWeight>();
        public int blendShapeCount => TestShapes.Count;
        public string GetBlendShapeName(int i) => TestShapes[i].Name;
        public int GetBlendShapeFrameCount(int i) => TestShapes[i].FrameWeights.Length;
        public float GetBlendShapeFrameWeight(int i, int f) => TestShapes[i].FrameWeights[f];
        public void GetBlendShapeFrameVertices(int s, int f, Vector3[] dv, Vector3[] dn, Vector3[] dt) { }
        public void AddBlendShapeFrame(string name, float weight, Vector3[] dv, Vector3[] dn, Vector3[] dt) { }
        public void GetUVs(int c, List<Vector4> uvs) { }
        public MeshTopology GetTopology(int s) => MeshTopology.Triangles;
        public int[] GetIndices(int s) => Array.Empty<int>();
        public uint GetIndexCount(int s) => 0;
        public int GetVertexBufferStride(int i) => 0;
        public bool HasVertexAttribute(VertexAttribute a) => false;
        public VertexAttributeFormat GetVertexAttributeFormat(VertexAttribute a) => VertexAttributeFormat.Float32;
        public int GetVertexAttributeDimension(VertexAttribute a) => 0;
        public Unity.Collections.NativeArray<byte> GetBonesPerVertex() => default;
        public Unity.Collections.NativeArray<BoneWeight1> GetAllBoneWeights() => default;
        public void SetVertices(List<Vector3> v) => vertices = v.ToArray();
        public void SetNormals(List<Vector3> v) => normals = v.ToArray();
        public void SetTangents(List<Vector4> v) => tangents = v.ToArray();
        public void SetColors(List<Color32> v) => colors32 = v.ToArray();
        public void SetColors(List<Color> v) => colors = v.ToArray();
        public void SetUVs(int c, List<Vector2> v) { }
        public void SetUVs(int c, List<Vector3> v) { }
        public void SetUVs(int c, List<Vector4> v) { }
        public void SetIndices(int[] indices, MeshTopology t, int s, bool calc = true, int baseVertex = 0) { }
        public void SetIndices(List<int> indices, MeshTopology t, int s, bool calc = true, int baseVertex = 0) { }
        public void SetBoneWeights(Unity.Collections.NativeArray<byte> a, Unity.Collections.NativeArray<BoneWeight1> b) { }
        public void RecalculateBounds() { }
        public void RecalculateUVDistributionMetrics() { }
    }

    public class Renderer : Component { public Material[] sharedMaterials { get; set; } = Array.Empty<Material>(); }
    public sealed class MeshRenderer : Renderer { }
    public sealed class MeshFilter : Component { public Mesh sharedMesh { get; set; } }
    public sealed class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh { get; set; }
        public Transform[] bones { get; set; } = Array.Empty<Transform>();
        public Transform rootBone { get; set; }
        public float GetBlendShapeWeight(int i) => 0;
    }

    public class Motion : Object { }
    public sealed class AnimationClip : Motion { }
    public class RuntimeAnimatorController : Object { public AnimationClip[] animationClips { get; set; } = Array.Empty<AnimationClip>(); }
    public struct HumanBone { public string boneName, humanName; }
    public struct HumanDescription { public HumanBone[] human; }
    public sealed class Avatar : Object { public bool isHuman { get; set; } public HumanDescription humanDescription { get; set; } }
    public sealed class Animator : Behaviour { public Avatar avatar { get; set; } public RuntimeAnimatorController runtimeAnimatorController { get; set; } }

    public static class Debug { public static void Log(object m) { } public static void LogWarning(object m) { } }
    public static class Application { public static bool isBatchMode => true; public static string unityVersion => "2022.3.22f1"; public static SystemLanguage systemLanguage { get; set; } = SystemLanguage.English; public static void OpenURL(string u) { } }
    public static class SystemInfo { public static int systemMemorySize => 16384; }
    public static class QualitySettings { public static int globalTextureMipmapLimit { get; set; } public static bool streamingMipmapsActive { get; set; } }
    public static class Resources { public static T Load<T>(string path) where T : Object => null; }
    public static class Graphics { public static void Blit(Texture s, RenderTexture d) { } public static void CopyTexture(Texture a, int b, int c, int d, int e, int f, int g, Texture h, int i, int j, int k, int l) { } }
    public static class GL { public static void Flush() { } }
    public static class JsonUtility { public static string ToJson(object o, bool p = false) => "{}"; public static T FromJson<T>(string j) => default; }
    public class GUIContent { public GUIContent(string text) { } }
    public class GUIStyle
    {
        public GUIStyle() { }
        public GUIStyle(GUIStyle o) { }
        public int fontSize { get; set; }
        public TextAnchor alignment { get; set; }
        public bool wordWrap { get; set; }
        public TextClipping clipping { get; set; }
        public float lineHeight => 14f;
        public Vector2 GetCursorPixelPosition(Rect r, GUIContent c, int i) => Vector2.zero;
        public void Draw(Rect r, GUIContent c, bool h, bool a, bool o, bool f) { }
    }
}

namespace UnityEngine.Profiling
{
    public static class Profiler
    {
        public static long MockAllocatedBytes;
        public static long GetTotalAllocatedMemoryLong() => MockAllocatedBytes;
    }
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16 = 0, UInt32 = 1 }
    public enum ShadowCastingMode { Off = 0, On = 1, TwoSided = 2, ShadowsOnly = 3 }
    public enum VertexAttribute { Position = 0, Normal = 1, Tangent = 2, Color = 3, TexCoord0 = 4, TexCoord1 = 5, TexCoord2 = 6, TexCoord3 = 7, TexCoord4 = 8, TexCoord5 = 9, TexCoord6 = 10, TexCoord7 = 11 }
    public enum VertexAttributeFormat { Float32 = 0, Float16 = 1, UNorm8 = 2 }
}

namespace UnityEngine.Experimental.Rendering
{
    [Flags] public enum TextureCreationFlags { None = 0, MipChain = 1, DontUploadUponCreate = 64 }
}

namespace UnityEngine.Networking
{
    public sealed class DownloadHandler { public string text => ""; }
    public sealed class UnityWebRequestAsyncOperation { public event Action<UnityWebRequestAsyncOperation> completed; }
    public sealed class UnityWebRequest : IDisposable
    {
        public enum Result { InProgress = 0, Success = 1, ConnectionError = 2, ProtocolError = 3, DataProcessingError = 4 }
        public int timeout { get; set; }
        public Result result => Result.ConnectionError;
        public DownloadHandler downloadHandler => new DownloadHandler();
        public static UnityWebRequest Get(string uri) => new UnityWebRequest();
        public UnityWebRequestAsyncOperation SendWebRequest() => new UnityWebRequestAsyncOperation();
        public void Dispose() { }
    }
}

namespace UnityEditor
{
    public enum BuildTarget { StandaloneWindows64 = 19, Android = 13, iOS = 9 }
    public enum TextureCompressionQuality { Fast = 0, Normal = 50, Best = 100 }
    public enum TextureImporterType { Default = 0, NormalMap = 1 }
    public enum SerializedPropertyType { Generic = 0, Integer = 1, Boolean = 2, Float = 3, String = 4, ObjectReference = 6, ManagedReference = 25 }

    public static class EditorUserBuildSettings { public static BuildTarget activeBuildTarget { get; set; } = BuildTarget.StandaloneWindows64; }

    public static class EditorPrefs
    {
        public static readonly Dictionary<string, object> Store = new Dictionary<string, object>();
        public static bool HasKey(string key) => Store.ContainsKey(key);
        public static int GetInt(string key, int d = 0) => Store.TryGetValue(key, out var v) ? (int)v : d;
        public static void SetInt(string key, int v) => Store[key] = v;
        public static string GetString(string key, string d = "") => Store.TryGetValue(key, out var v) ? (string)v : d;
        public static void SetString(string key, string v) => Store[key] = v;
    }

    public struct EditorCurveBinding
    {
        public string path;
        public Type type;
        public string propertyName;
        public bool isPPtrCurve;
        public static EditorCurveBinding FloatCurve(string path, Type type, string prop) => new EditorCurveBinding { path = path, type = type, propertyName = prop };
    }
    public struct ObjectReferenceKeyframe { public float time; public UnityEngine.Object value; }

    public static class AnimationUtility
    {
        public static readonly Dictionary<UnityEngine.AnimationClip, List<(EditorCurveBinding binding, UnityEngine.AnimationCurve curve)>> MockCurves =
            new Dictionary<UnityEngine.AnimationClip, List<(EditorCurveBinding, UnityEngine.AnimationCurve)>>();
        public static readonly Dictionary<UnityEngine.AnimationClip, List<(EditorCurveBinding binding, ObjectReferenceKeyframe[] keys)>> MockObjectCurves =
            new Dictionary<UnityEngine.AnimationClip, List<(EditorCurveBinding, ObjectReferenceKeyframe[])>>();

        public static EditorCurveBinding[] GetCurveBindings(UnityEngine.AnimationClip clip) =>
            MockCurves.TryGetValue(clip, out var l) ? l.ConvertAll(x => x.binding).ToArray() : Array.Empty<EditorCurveBinding>();
        public static UnityEngine.AnimationCurve GetEditorCurve(UnityEngine.AnimationClip clip, EditorCurveBinding b) =>
            MockCurves.TryGetValue(clip, out var l) ? l.Find(x => x.binding.path == b.path && x.binding.propertyName == b.propertyName).curve : null;
        public static EditorCurveBinding[] GetObjectReferenceCurveBindings(UnityEngine.AnimationClip clip) =>
            MockObjectCurves.TryGetValue(clip, out var l) ? l.ConvertAll(x => x.binding).ToArray() : Array.Empty<EditorCurveBinding>();
        public static ObjectReferenceKeyframe[] GetObjectReferenceCurve(UnityEngine.AnimationClip clip, EditorCurveBinding b) =>
            MockObjectCurves.TryGetValue(clip, out var l) ? l.Find(x => x.binding.path == b.path && x.binding.propertyName == b.propertyName).keys : Array.Empty<ObjectReferenceKeyframe>();
        public static string CalculateTransformPath(UnityEngine.Transform t, UnityEngine.Transform root)
        {
            var parts = new List<string>();
            for (var c = t; c != null && c != root; c = c.parent) parts.Add(c.gameObject.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }

    public class Editor : UnityEngine.ScriptableObject { }

    public static class AssetDatabase
    {
        public static string GetAssetPath(UnityEngine.Object o) => "";
        public static string GUIDToAssetPath(string guid) => "";
        public static UnityEngine.Object LoadMainAssetAtPath(string path) => null;
    }
    public class AssetImporter : UnityEngine.Object { public static AssetImporter GetAtPath(string p) => null; }
    public sealed class TextureImporter : AssetImporter { public TextureImporterType textureType { get; set; } }
    public sealed class SerializedProperty : IDisposable
    {
        public bool boolValue { get; set; }
        public float floatValue { get; set; }
        public string stringValue { get; set; } = "";
        public SerializedPropertyType propertyType { get; set; }
        public string managedReferenceFullTypename { get; set; } = "";
        public bool isArray { get; set; }
        public int arraySize { get; set; }
        public UnityEngine.Object objectReferenceValue { get; set; }
        public bool Next(bool enterChildren) => false;
        public SerializedProperty FindPropertyRelative(string p) => null;
        public SerializedProperty GetArrayElementAtIndex(int i) => null;
        public void Dispose() { }
    }
    public sealed class SerializedObject : IDisposable
    {
        public SerializedObject(UnityEngine.Object o) { }
        public SerializedProperty GetIterator() => null;
        public SerializedProperty FindProperty(string p) => null;
        public void ApplyModifiedPropertiesWithoutUndo() { }
        public void Dispose() { }
    }
    public static class EditorUtility
    {
        public static void CompressTexture(UnityEngine.Texture2D t, UnityEngine.TextureFormat f, TextureCompressionQuality q) { }
        public static UnityEngine.Object[] CollectDependencies(UnityEngine.Object[] roots) => Array.Empty<UnityEngine.Object>();
        public static int GetDirtyCount(UnityEngine.Object target) => 0;
    }
    public struct GlobalObjectId
    {
        public ulong targetObjectId => 0;
        public static GlobalObjectId GetGlobalObjectIdSlow(UnityEngine.Object o) => default;
        public static bool TryParse(string s, out GlobalObjectId id) { id = default; return false; }
        public override string ToString() => "0";
    }
}

namespace UnityEditor.Compilation
{
    public static class CompilationPipeline
    {
        public static string MockAsmdefPath;
        public static string GetAssemblyDefinitionFilePathFromAssemblyName(string assemblyName) => MockAsmdefPath;
    }
}

namespace UnityEditor.Animations
{
    public sealed class AnimatorControllerLayer { }
    public sealed class AnimatorController : UnityEngine.RuntimeAnimatorController { public AnimatorControllerLayer[] layers { get; set; } = Array.Empty<AnimatorControllerLayer>(); }
}

namespace UnityEditor.PackageManager
{
    public sealed class PackageInfo
    {
        public string version { get; set; } = "";
        public static PackageInfo FindForAssetPath(string p) => null;
        public static PackageInfo FindForAssembly(System.Reflection.Assembly a) => null;
    }
}

namespace UnityEditorInternal
{
    public static class InternalEditorUtility { public static void RepaintAllViews() { } }
}

namespace VRC
{
    public enum ContentType { Avatar = 0, World = 1 }
    public static class ValidationHelpers
    {
        public static bool SimulateMissing;
        public static long GetAssetBundleSizeLimit(ContentType contentType, bool isMobile, bool isCompressed)
        {
            if (SimulateMissing) throw new MissingMethodException("simulated older VRCSDK");
            return (isMobile ? isCompressed ? 10L : 40L : isCompressed ? 200L : 500L) << 20;
        }
    }
}

namespace VRC.SDKBase
{
    public interface IEditorOnly { }
}

namespace VRC.Dynamics
{
    public class VRCPhysBoneColliderBase : UnityEngine.MonoBehaviour { }
    public class VRCPhysBoneBase : UnityEngine.MonoBehaviour
    {
        public struct Bone { public UnityEngine.Transform transform; public int parentIndex, childCount, boneChainIndex; }
        public List<UnityEngine.Transform> ignoreTransforms = new List<UnityEngine.Transform>();
        public List<Bone> bones = new List<Bone>();
        public void InitTransforms(bool reset = false) { }
    }
}

namespace VRC.SDK3.Avatars.ScriptableObjects
{
    public sealed class VRCExpressionParameters : UnityEngine.ScriptableObject
    {
        public const int MAX_PARAMETER_COST = 256;
        public sealed class Parameter { }
        public Parameter[] parameters;
        public int CalcTotalCost() => 0;
    }
}

namespace VRC.SDK3.Avatars.Components
{
    public sealed class VRCAvatarDescriptor : UnityEngine.MonoBehaviour
    {
        public enum AnimLayerType { Base = 0, Additive = 2, Gesture = 3, Action = 4, FX = 5 }
        public struct CustomAnimLayer { public bool isDefault; public AnimLayerType type; public UnityEngine.RuntimeAnimatorController animatorController; }
        public CustomAnimLayer[] baseAnimationLayers;
        public CustomAnimLayer[] specialAnimationLayers;
        public bool customExpressions;
        public VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters expressionParameters;
    }
}

namespace VRC.SDKBase.Validation.Performance
{
    public enum PerformanceRating { None = 0, Excellent = 1, Good = 2, Medium = 3, Poor = 4, VeryPoor = 5 }
    public enum AvatarPerformanceCategory { None = 0, Overall = 1, PolyCount = 2, AABB = 3, TextureMegabytes = 25, PhysBoneComponentCount = 26, AvatarPerformanceCategoryCount = 31 }
    public static class AvatarPerformance
    {
        public static void CalculatePerformanceStats(string n, UnityEngine.GameObject g, VRC.SDKBase.Validation.Performance.Stats.AvatarPerformanceStats s, bool m) { }
    }
}

namespace VRC.SDKBase.Validation.Performance.Stats
{
    public class AvatarPerformanceStatsLevelPhysBone { public int componentCount; }
    public class AvatarPerformanceStatsLevel : UnityEngine.ScriptableObject
    {
        public int polyCount;
        public float textureMegabytes;
        public AvatarPerformanceStatsLevelPhysBone physBone = new AvatarPerformanceStatsLevelPhysBone();
    }
    public class AvatarPerformanceStats
    {
        public AvatarPerformanceStats(bool isMobile) { }
        public VRC.SDKBase.Validation.Performance.PerformanceRating GetPerformanceRatingForCategory(VRC.SDKBase.Validation.Performance.AvatarPerformanceCategory c) => VRC.SDKBase.Validation.Performance.PerformanceRating.None;
        public static AvatarPerformanceStatsLevel GetStatLevelForRating(VRC.SDKBase.Validation.Performance.PerformanceRating r, bool mobile) => null;
        public static string GetPerformanceCategoryDisplayName(VRC.SDKBase.Validation.Performance.AvatarPerformanceCategory c) => c.ToString();
    }
}

namespace VRC.SDKBase.Editor
{
    public interface IVRCSdkBuilderApi
    {
        event EventHandler<object> OnSdkBuildStart;
        event EventHandler<string> OnSdkBuildSuccess;
    }
    public class VRCSdkControlPanel
    {
        public static UnityEngine.Object window => null;
        public static bool TryGetBuilder<T>(out T builder) where T : class { builder = null; return false; }
    }
}

namespace VRC.SDKBase.Editor.BuildPipeline
{
    public enum VRCSDKRequestedBuildType { Scene = 0, Avatar = 1 }
    public interface IVRCSDKBuildRequestedCallback { int callbackOrder { get; } bool OnBuildRequested(VRCSDKRequestedBuildType t); }
}
