// Minimal signature-only Unity 2022.3 LTS API stubs for offline compilation checks.
// Do NOT add members that do not exist in Unity 2022.3 LTS.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

#if !POKO_FUNCTIONAL
namespace Unity.Collections
{
    public enum Allocator { Invalid = 0, None = 1, Temp = 2, TempJob = 3, Persistent = 4 }
    public enum NativeArrayOptions { UninitializedMemory = 0, ClearMemory = 1 }
    public struct NativeArray<T> : IDisposable, IEnumerable<T> where T : struct
    {
        public NativeArray(int length, Allocator allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory) => throw new NotSupportedException();
        public NativeArray(T[] array, Allocator allocator) => throw new NotSupportedException();
        public int Length => throw new NotSupportedException();
        public bool IsCreated => throw new NotSupportedException();
        public T this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public void Dispose() => throw new NotSupportedException();
        public T[] ToArray() => throw new NotSupportedException();
        public void CopyFrom(T[] array) => throw new NotSupportedException();
        public static void Copy(T[] src, int srcIndex, NativeArray<T> dst, int dstIndex, int length) => throw new NotSupportedException();
        public static void Copy(NativeArray<T> src, int srcIndex, NativeArray<T> dst, int dstIndex, int length) => throw new NotSupportedException();
        public static void Copy(NativeArray<T> src, int srcIndex, T[] dst, int dstIndex, int length) => throw new NotSupportedException();
        public IEnumerator<T> GetEnumerator() => throw new NotSupportedException();
        IEnumerator IEnumerable.GetEnumerator() => throw new NotSupportedException();
    }
}
#endif

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class AddComponentMenu : Attribute { public AddComponentMenu(string menuName) { } }
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class RequireComponent : Attribute
    {
        public Type m_Type0, m_Type1, m_Type2;
        public RequireComponent(Type requiredComponent) { m_Type0 = requiredComponent; }
        public RequireComponent(Type requiredComponent, Type requiredComponent2) { m_Type0 = requiredComponent; m_Type1 = requiredComponent2; }
        public RequireComponent(Type requiredComponent, Type requiredComponent2, Type requiredComponent3) { m_Type0 = requiredComponent; m_Type1 = requiredComponent2; m_Type2 = requiredComponent3; }
    }
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class PreferBinarySerialization : Attribute { }

    [Flags]
    public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }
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
    public enum ScaleMode { StretchToFill = 0, ScaleAndCrop = 1, ScaleToFit = 2 }
    public enum EventType { MouseDown = 0, MouseUp = 1, MouseMove = 2, MouseDrag = 3, KeyDown = 4, KeyUp = 5, ScrollWheel = 6, Repaint = 7, Layout = 8, DragUpdated = 9, DragPerform = 10, Used = 12, ContextClick = 16, DragExited = 15, MouseEnterWindow = 20, MouseLeaveWindow = 21 }
    public enum KeyCode { None = 0, Escape = 27, Return = 13, KeypadEnter = 271, Space = 32, Delete = 127, Backspace = 8, UpArrow = 273, DownArrow = 274 }
    public enum HumanBodyBones { Hips = 0, LeftUpperLeg = 1, RightUpperLeg = 2, LeftLowerLeg = 3, RightLowerLeg = 4, LeftFoot = 5, RightFoot = 6, Spine = 7, Chest = 8, Neck = 9, Head = 10, LeftShoulder = 11, RightShoulder = 12, LeftUpperArm = 13, RightUpperArm = 14, LeftLowerArm = 15, RightLowerArm = 16, LeftHand = 17, RightHand = 18, UpperChest = 54, LastBone = 55 }
    public enum LightType { Spot = 0, Directional = 1, Point = 2, Area = 3 }
    public enum LightShadows { None = 0, Hard = 1, Soft = 2 }
    public enum RenderingPath { UsePlayerSettings = -1, VertexLit = 0, Forward = 1, DeferredLighting = 2, DeferredShading = 3 }
    public enum CameraType { Game = 1, SceneView = 2, Preview = 4, VR = 8, Reflection = 16 }
    public enum FocusType { Keyboard = 1, Passive = 2 }
    public enum SkinQuality { Auto = 0, Bone1 = 1, Bone2 = 2, Bone4 = 4 }
    public enum RuntimePlatform { WindowsEditor = 7, OSXEditor = 0, LinuxEditor = 16 }
    public enum CameraClearFlags { Skybox = 1, SolidColor = 2, Depth = 3, Nothing = 4 }
    public enum ColorWriteMask { Alpha = 1, Blue = 2, Green = 4, Red = 8, All = 15 }
    public enum WrapMode { Default = 0, Once = 1, Loop = 2, PingPong = 4, ClampForever = 8 }
    public enum AnimatorControllerParameterType { Float = 1, Int = 3, Bool = 4, Trigger = 9 }
    public enum AnimatorUpdateMode { Normal = 0, AnimatePhysics = 1, UnscaledTime = 2 }
    public enum AnimatorCullingMode { AlwaysAnimate = 0, CullUpdateTransforms = 1, CullCompletely = 2 }
    public enum ColorSpace { Uninitialized = -1, Gamma = 0, Linear = 1 }
    public enum FindObjectsInactive { Exclude = 0, Include = 1 }
    public enum FindObjectsSortMode { None = 0, InstanceID = 1 }
    public enum Space { World = 0, Self = 1 }

#if !POKO_FUNCTIONAL
    public class Object
    {
        public string name { get; set; }
        public HideFlags hideFlags { get; set; }
        public int GetInstanceID() => throw new NotSupportedException();
        public static implicit operator bool(Object exists) => exists != null;
        public static bool operator ==(Object x, Object y) => ReferenceEquals(x, y);
        public static bool operator !=(Object x, Object y) => !ReferenceEquals(x, y);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        public static T Instantiate<T>(T original) where T : Object => throw new NotSupportedException();
        public static T Instantiate<T>(T original, Transform parent) where T : Object => throw new NotSupportedException();
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object => throw new NotSupportedException();
        public static void DestroyImmediate(Object obj) => throw new NotSupportedException();
        public static void DestroyImmediate(Object obj, bool allowDestroyingAssets) => throw new NotSupportedException();
        public static T[] FindObjectsByType<T>(FindObjectsInactive findObjectsInactive, FindObjectsSortMode sortMode) where T : Object => throw new NotSupportedException();
        public static T[] FindObjectsOfType<T>(bool includeInactive) where T : Object => throw new NotSupportedException();
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => throw new NotSupportedException();
    }

    public class Component : Object
    {
        public Transform transform => throw new NotSupportedException();
        public GameObject gameObject => throw new NotSupportedException();
        public string tag { get; set; }
        public bool CompareTag(string tag) => throw new NotSupportedException();
        public T GetComponent<T>() => throw new NotSupportedException();
        public Component GetComponent(Type type) => throw new NotSupportedException();
        public bool TryGetComponent<T>(out T component) => throw new NotSupportedException();
        public bool TryGetComponent(Type type, out Component component) => throw new NotSupportedException();
        public T GetComponentInParent<T>(bool includeInactive = false) => throw new NotSupportedException();
        public T GetComponentInChildren<T>(bool includeInactive = false) => throw new NotSupportedException();
        public Component[] GetComponents(Type type) => throw new NotSupportedException();
        public T[] GetComponents<T>() => throw new NotSupportedException();
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => throw new NotSupportedException();
        public T[] GetComponentsInParent<T>(bool includeInactive = false) => throw new NotSupportedException();
    }

    public class Behaviour : Component { public bool enabled { get; set; } }
    public class MonoBehaviour : Behaviour { }

    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public Transform transform => throw new NotSupportedException();
        public int layer { get; set; }
        public string tag { get; set; }
        public bool activeSelf => throw new NotSupportedException();
        public bool activeInHierarchy => throw new NotSupportedException();
        public UnityEngine.SceneManagement.Scene scene => throw new NotSupportedException();
        public void SetActive(bool value) => throw new NotSupportedException();
        public bool CompareTag(string tag) => throw new NotSupportedException();
        public T AddComponent<T>() where T : Component => throw new NotSupportedException();
        public Component AddComponent(Type componentType) => throw new NotSupportedException();
        public T GetComponent<T>() => throw new NotSupportedException();
        public bool TryGetComponent<T>(out T component) => throw new NotSupportedException();
        public T GetComponentInParent<T>(bool includeInactive = false) => throw new NotSupportedException();
        public T GetComponentInChildren<T>(bool includeInactive = false) => throw new NotSupportedException();
        public T[] GetComponents<T>() => throw new NotSupportedException();
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => throw new NotSupportedException();
    }

    public class Transform : Component, IEnumerable
    {
        public Transform parent { get; set; }
        public Transform root => throw new NotSupportedException();
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 lossyScale => throw new NotSupportedException();
        public Vector3 forward { get; set; }
        public Vector3 right => throw new NotSupportedException();
        public Vector3 up => throw new NotSupportedException();
        public Matrix4x4 localToWorldMatrix => throw new NotSupportedException();
        public Matrix4x4 worldToLocalMatrix => throw new NotSupportedException();
        public int childCount => throw new NotSupportedException();
        public void SetParent(Transform p, bool worldPositionStays) => throw new NotSupportedException();
        public void SetPositionAndRotation(Vector3 position, Quaternion rotation) => throw new NotSupportedException();
        public Transform GetChild(int index) => throw new NotSupportedException();
        public int GetSiblingIndex() => throw new NotSupportedException();
        public void SetSiblingIndex(int index) => throw new NotSupportedException();
        public bool IsChildOf(Transform parent) => throw new NotSupportedException();
        public Vector3 InverseTransformPoint(Vector3 position) => throw new NotSupportedException();
        public Vector3 TransformPoint(Vector3 position) => throw new NotSupportedException();
        public Vector3 TransformVector(Vector3 vector) => throw new NotSupportedException();
        public void LookAt(Vector3 worldPosition) => throw new NotSupportedException();
        public IEnumerator GetEnumerator() => throw new NotSupportedException();
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => throw new NotSupportedException();
        public float sqrMagnitude => throw new NotSupportedException();
        public Vector2 normalized => throw new NotSupportedException();
        public static Vector2 zero => default;
        public static Vector2 one => default;
        public static Vector2 right => default;
        public static Vector2 up => default;
        public static float Dot(Vector2 lhs, Vector2 rhs) => throw new NotSupportedException();
        public static Vector2 Min(Vector2 lhs, Vector2 rhs) => throw new NotSupportedException();
        public static Vector2 Max(Vector2 lhs, Vector2 rhs) => throw new NotSupportedException();
        public static Vector2 Scale(Vector2 a, Vector2 b) => throw new NotSupportedException();
        public static Vector2 operator +(Vector2 a, Vector2 b) => throw new NotSupportedException();
        public static Vector2 operator -(Vector2 a, Vector2 b) => throw new NotSupportedException();
        public static Vector2 operator *(Vector2 a, float d) => throw new NotSupportedException();
        public static Vector2 operator /(Vector2 a, float d) => throw new NotSupportedException();
        public static bool operator ==(Vector2 lhs, Vector2 rhs) => throw new NotSupportedException();
        public static bool operator !=(Vector2 lhs, Vector2 rhs) => throw new NotSupportedException();
        public static implicit operator Vector3(Vector2 v) => throw new NotSupportedException();
        public static implicit operator Vector2(Vector3 v) => throw new NotSupportedException();
        public override bool Equals(object other) => throw new NotSupportedException();
        public override int GetHashCode() => throw new NotSupportedException();
    }

    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static Vector2Int zero => default;
        public static Vector2Int one => default;
        public static Vector2Int Min(Vector2Int lhs, Vector2Int rhs) => throw new NotSupportedException();
        public static Vector2Int Max(Vector2Int lhs, Vector2Int rhs) => throw new NotSupportedException();
        public static bool operator ==(Vector2Int lhs, Vector2Int rhs) => lhs.x == rhs.x && lhs.y == rhs.y;
        public static bool operator !=(Vector2Int lhs, Vector2Int rhs) => !(lhs == rhs);
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y);
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new Vector2Int(a.x - b.x, a.y - b.y);
        public bool Equals(Vector2Int other) => x == other.x && y == other.y;
        public override bool Equals(object other) => other is Vector2Int v && Equals(v);
        public override int GetHashCode() => (x, y).GetHashCode();
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public float this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public float magnitude => throw new NotSupportedException();
        public float sqrMagnitude => throw new NotSupportedException();
        public Vector3 normalized => throw new NotSupportedException();
        public static Vector3 zero => default;
        public static Vector3 one => default;
        public static Vector3 up => default;
        public static Vector3 right => default;
        public static Vector3 forward => default;
        public static float Dot(Vector3 lhs, Vector3 rhs) => throw new NotSupportedException();
        public static Vector3 Cross(Vector3 lhs, Vector3 rhs) => throw new NotSupportedException();
        public static Vector3 Min(Vector3 lhs, Vector3 rhs) => throw new NotSupportedException();
        public static Vector3 Max(Vector3 lhs, Vector3 rhs) => throw new NotSupportedException();
        public static float Distance(Vector3 a, Vector3 b) => throw new NotSupportedException();
        public static Vector3 Scale(Vector3 a, Vector3 b) => throw new NotSupportedException();
        public void Scale(Vector3 scale) => throw new NotSupportedException();
        public static Vector3 operator +(Vector3 a, Vector3 b) => throw new NotSupportedException();
        public static Vector3 operator -(Vector3 a, Vector3 b) => throw new NotSupportedException();
        public static Vector3 operator -(Vector3 a) => throw new NotSupportedException();
        public static Vector3 operator *(Vector3 a, float d) => throw new NotSupportedException();
        public static Vector3 operator *(float d, Vector3 a) => throw new NotSupportedException();
        public static Vector3 operator /(Vector3 a, float d) => throw new NotSupportedException();
        public static bool operator ==(Vector3 lhs, Vector3 rhs) => throw new NotSupportedException();
        public static bool operator !=(Vector3 lhs, Vector3 rhs) => throw new NotSupportedException();
        public override bool Equals(object other) => throw new NotSupportedException();
        public override int GetHashCode() => throw new NotSupportedException();
        public string ToString(string format) => throw new NotSupportedException();
    }

    public struct Vector3Int : IEquatable<Vector3Int>
    {
        public int x, y, z;
        public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3Int RoundToInt(Vector3 v) => throw new NotSupportedException();
        public bool Equals(Vector3Int other) => x == other.x && y == other.y && z == other.z;
        public override bool Equals(object other) => other is Vector3Int v && Equals(v);
        public override int GetHashCode() => (x, y, z).GetHashCode();
    }

    public struct Vector4 : IEquatable<Vector4>
    {
        public float x, y, z, w;
        public float this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public float sqrMagnitude => throw new NotSupportedException();
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public Vector4(float x, float y) { this.x = x; this.y = y; z = w = 0; }
        public static Vector4 zero => default;
        public static Vector4 one => default;
        public static Vector4 Scale(Vector4 a, Vector4 b) => throw new NotSupportedException();
        public static Vector4 operator +(Vector4 a, Vector4 b) => throw new NotSupportedException();
        public static Vector4 operator -(Vector4 a, Vector4 b) => throw new NotSupportedException();
        public static Vector4 operator *(Vector4 a, float d) => throw new NotSupportedException();
        public static bool operator ==(Vector4 lhs, Vector4 rhs) => throw new NotSupportedException();
        public static bool operator !=(Vector4 lhs, Vector4 rhs) => throw new NotSupportedException();
        public static implicit operator Vector4(Vector2 v) => throw new NotSupportedException();
        public static implicit operator Vector4(Vector3 v) => throw new NotSupportedException();
        public static implicit operator Vector2(Vector4 v) => throw new NotSupportedException();
        public static implicit operator Vector3(Vector4 v) => throw new NotSupportedException();
        public static implicit operator Vector4(Color c) => throw new NotSupportedException();
        public bool Equals(Vector4 other) => x == other.x && y == other.y && z == other.z && w == other.w;
        public override bool Equals(object other) => other is Vector4 v && Equals(v);
        public override int GetHashCode() => (x, y, z, w).GetHashCode();
        public string ToString(string format) => throw new NotSupportedException();
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity => default;
        public static Quaternion Euler(float x, float y, float z) => throw new NotSupportedException();
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards) => throw new NotSupportedException();
        public static Quaternion Inverse(Quaternion rotation) => throw new NotSupportedException();
        public static Quaternion operator *(Quaternion lhs, Quaternion rhs) => throw new NotSupportedException();
        public static Vector3 operator *(Quaternion rotation, Vector3 point) => throw new NotSupportedException();
        public static bool operator ==(Quaternion lhs, Quaternion rhs) => throw new NotSupportedException();
        public static bool operator !=(Quaternion lhs, Quaternion rhs) => throw new NotSupportedException();
        public override bool Equals(object other) => throw new NotSupportedException();
        public override int GetHashCode() => throw new NotSupportedException();
    }

    public struct Matrix4x4
    {
        public float m00, m10, m20, m30, m01, m11, m21, m31, m02, m12, m22, m32, m03, m13, m23, m33;
        public float this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public float this[int row, int column] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public float determinant => throw new NotSupportedException();
        public Matrix4x4 inverse => throw new NotSupportedException();
        public Matrix4x4 transpose => throw new NotSupportedException();
        public Vector3 lossyScale => throw new NotSupportedException();
        public Quaternion rotation => throw new NotSupportedException();
        public Vector4 GetColumn(int index) => throw new NotSupportedException();
        public static Matrix4x4 identity => default;
        public static Matrix4x4 Scale(Vector3 vector) => throw new NotSupportedException();
        public static Matrix4x4 TRS(Vector3 pos, Quaternion q, Vector3 s) => throw new NotSupportedException();
        public void SetColumn(int index, Vector4 column) => throw new NotSupportedException();
        public Vector3 MultiplyPoint3x4(Vector3 point) => throw new NotSupportedException();
        public Vector3 MultiplyVector(Vector3 vector) => throw new NotSupportedException();
        public static Matrix4x4 operator *(Matrix4x4 lhs, Matrix4x4 rhs) => throw new NotSupportedException();
    }

    public struct Color
    {
        public float r, g, b, a;
        public float this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => default;
        public static Color black => default;
        public static Color clear => default;
        public static Color gray => default;
        public Color linear => throw new NotSupportedException();
        public Color gamma => throw new NotSupportedException();
        public float maxColorComponent => throw new NotSupportedException();
        public static Color Lerp(Color a, Color b, float t) => throw new NotSupportedException();
        public static Color operator *(Color a, Color b) => throw new NotSupportedException();
        public static implicit operator Color(Color32 c) => throw new NotSupportedException();
        public static implicit operator Color32(Color c) => throw new NotSupportedException();
        public static bool operator ==(Color lhs, Color rhs) => throw new NotSupportedException();
        public static bool operator !=(Color lhs, Color rhs) => throw new NotSupportedException();
        public override bool Equals(object other) => throw new NotSupportedException();
        public override int GetHashCode() => throw new NotSupportedException();
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public float xMin => x;
        public float xMax => x + width;
        public float yMin => y;
        public float yMax => y + height;
        public Vector2 position { get => default; set { } }
        public Vector2 center => default;
        public bool Contains(Vector2 point) => throw new NotSupportedException();
        public static Rect zero => default;
    }

    public struct Bounds
    {
        public Vector3 center, size;
        public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; }
        public Vector3 min => default;
        public Vector3 max => default;
        public Vector3 extents => default;
        public void Encapsulate(Vector3 point) => throw new NotSupportedException();
        public void Encapsulate(Bounds bounds) => throw new NotSupportedException();
    }

    public struct Hash128 : IEquatable<Hash128>
    {
        public bool isValid => throw new NotSupportedException();
        public void Append(string data) => throw new NotSupportedException();
        public void Append(int val) => throw new NotSupportedException();
        public void Append<T>(T[] data) where T : struct => throw new NotSupportedException();
        public static Hash128 Compute(string data) => throw new NotSupportedException();
        public bool Equals(Hash128 other) => throw new NotSupportedException();
        public override bool Equals(object obj) => obj is Hash128 h && Equals(h);
        public override int GetHashCode() => throw new NotSupportedException();
        public override string ToString() => throw new NotSupportedException();
    }

    public struct BoneWeight
    {
        public float weight0, weight1, weight2, weight3;
        public int boneIndex0, boneIndex1, boneIndex2, boneIndex3;
    }

    public struct BoneWeight1 { public float weight; public int boneIndex; }

    public struct Keyframe
    {
        public float time, value, inTangent, outTangent, inWeight, outWeight;
        public WeightedMode weightedMode;
        public Keyframe(float time, float value) { this.time = time; this.value = value; inTangent = outTangent = inWeight = outWeight = 0; weightedMode = WeightedMode.None; }
        public Keyframe(float time, float value, float inTangent, float outTangent) { this.time = time; this.value = value; this.inTangent = inTangent; this.outTangent = outTangent; inWeight = outWeight = 0; weightedMode = WeightedMode.None; }
    }

    public class AnimationCurve
    {
        public AnimationCurve() { }
        public AnimationCurve(params Keyframe[] keys) { }
        public Keyframe[] keys { get; set; }
        public int length => throw new NotSupportedException();
        public WrapMode preWrapMode { get; set; }
        public WrapMode postWrapMode { get; set; }
        public float Evaluate(float time) => throw new NotSupportedException();
    }

    public static class Mathf
    {
        public const float Deg2Rad = 0.0174532924f;
        public const float Rad2Deg = 57.29578f;
        public const float PI = 3.14159274f;
        public static float Abs(float f) => throw new NotSupportedException();
        public static int Abs(int v) => throw new NotSupportedException();
        public static float Min(float a, float b) => throw new NotSupportedException();
        public static int Min(int a, int b) => throw new NotSupportedException();
        public static float Max(float a, float b) => throw new NotSupportedException();
        public static int Max(int a, int b) => throw new NotSupportedException();
        public static float Clamp(float value, float min, float max) => throw new NotSupportedException();
        public static int Clamp(int value, int min, int max) => throw new NotSupportedException();
        public static float Clamp01(float value) => throw new NotSupportedException();
        public static float Sqrt(float f) => throw new NotSupportedException();
        public static float Pow(float f, float p) => throw new NotSupportedException();
        public static float Log(float f, float p) => throw new NotSupportedException();
        public static float Log(float f) => throw new NotSupportedException();
        public static float Tan(float f) => throw new NotSupportedException();
        public static float Sin(float f) => throw new NotSupportedException();
        public static float Cos(float f) => throw new NotSupportedException();
        public static float Floor(float f) => throw new NotSupportedException();
        public static float Ceil(float f) => throw new NotSupportedException();
        public static float Round(float f) => throw new NotSupportedException();
        public static int FloorToInt(float f) => throw new NotSupportedException();
        public static int CeilToInt(float f) => throw new NotSupportedException();
        public static int RoundToInt(float f) => throw new NotSupportedException();
        public static float Lerp(float a, float b, float t) => throw new NotSupportedException();
        public static float GammaToLinearSpace(float value) => throw new NotSupportedException();
        public static float LinearToGammaSpace(float value) => throw new NotSupportedException();
        public static bool Approximately(float a, float b) => throw new NotSupportedException();
    }

    public class Texture : Object
    {
        public virtual int width { get; set; }
        public virtual int height { get; set; }
        public GraphicsFormat graphicsFormat => throw new NotSupportedException();
        public int mipmapCount => throw new NotSupportedException();
        public Hash128 imageContentsHash => throw new NotSupportedException();
        public TextureWrapMode wrapMode { get; set; }
        public TextureWrapMode wrapModeU { get; set; }
        public TextureWrapMode wrapModeV { get; set; }
        public FilterMode filterMode { get; set; }
        public int anisoLevel { get; set; }
        public float mipMapBias { get; set; }
        public IntPtr GetNativeTexturePtr() => throw new NotSupportedException();
    }

    public sealed class Texture2D : Texture
    {
        public Texture2D(int width, int height) { }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain) { }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain, bool linear) { }
        public Texture2D(int width, int height, GraphicsFormat format, TextureCreationFlags flags) { }
        public TextureFormat format => throw new NotSupportedException();
        public bool streamingMipmaps => throw new NotSupportedException();
        public int requestedMipmapLevel { get; set; }
        public bool IsRequestedMipmapLevelLoaded() => throw new NotSupportedException();
        public void ClearRequestedMipmapLevel() => throw new NotSupportedException();
        public static Texture2D whiteTexture => throw new NotSupportedException();
        public static Texture2D CreateExternalTexture(int width, int height, TextureFormat format, bool mipChain, bool linear, IntPtr nativeTex) => throw new NotSupportedException();
        public Unity.Collections.NativeArray<T> GetRawTextureData<T>() where T : struct => throw new NotSupportedException();
        public void ReadPixels(Rect source, int destX, int destY, bool recalculateMipMaps = true) => throw new NotSupportedException();
        public void SetPixels32(Color32[] colors, int miplevel = 0) => throw new NotSupportedException();
        public Color32[] GetPixels32(int miplevel = 0) => throw new NotSupportedException();
        public void SetPixelData<T>(Unity.Collections.NativeArray<T> data, int mipLevel, int sourceDataStartIndex = 0) where T : struct => throw new NotSupportedException();
        public void SetPixelData<T>(T[] data, int mipLevel, int sourceDataStartIndex = 0) => throw new NotSupportedException();
        public bool Reinitialize(int width, int height) => throw new NotSupportedException();
        public void Apply(bool updateMipmaps = true, bool makeNoLongerReadable = false) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class ImageConversion
    {
        public static bool LoadImage(this Texture2D tex, byte[] data, bool markNonReadable = false) => throw new NotSupportedException();
        public static byte[] EncodeToPNG(this Texture2D tex) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public sealed class RenderTexture : Texture
    {
        public RenderTexture(int width, int height, int depth) { }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format) { }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format, RenderTextureReadWrite readWrite) { }
        public RenderTexture(int width, int height, int depth, GraphicsFormat format) { }
        public RenderTextureFormat format => throw new NotSupportedException();
        public bool sRGB => throw new NotSupportedException();
        public bool useMipMap { get; set; }
        public int antiAliasing { get; set; }
        public static RenderTexture active { get; set; }
        public bool Create() => throw new NotSupportedException();
        public void Release() => throw new NotSupportedException();
    }
#endif

    public sealed class Texture2DArray : Texture { public int depth => throw new NotSupportedException(); }
    public sealed class Texture3D : Texture { public int depth => throw new NotSupportedException(); }
    public sealed class Cubemap : Texture { }

#if !POKO_FUNCTIONAL
    public sealed class Shader : Object
    {
        public bool isSupported => throw new NotSupportedException();
        public static Shader Find(string name) => throw new NotSupportedException();
        public int GetPropertyCount() => throw new NotSupportedException();
        public int FindPropertyIndex(string propertyName) => throw new NotSupportedException();
        public string GetPropertyName(int propertyIndex) => throw new NotSupportedException();
        public string GetPropertyDescription(int propertyIndex) => throw new NotSupportedException();
        public ShaderPropertyType GetPropertyType(int propertyIndex) => throw new NotSupportedException();
        public ShaderPropertyFlags GetPropertyFlags(int propertyIndex) => throw new NotSupportedException();
        public string[] GetPropertyAttributes(int propertyIndex) => throw new NotSupportedException();
        public string GetPropertyTextureDefaultName(int propertyIndex) => throw new NotSupportedException();
        public ShaderTagId FindPassTagValue(int passIndex, ShaderTagId tagName) => throw new NotSupportedException();
    }

    public sealed class Material : Object
    {
        public Material(Shader shader) { }
        public Material(Material source) { }
        public Shader shader { get; set; }
        public Color color { get; set; }
        public int renderQueue { get; set; }
        public bool enableInstancing { get; set; }
        public bool doubleSidedGI { get; set; }
        public MaterialGlobalIlluminationFlags globalIlluminationFlags { get; set; }
        public string[] shaderKeywords { get; set; }
        public string[] GetTexturePropertyNames() => throw new NotSupportedException();
        public int[] GetTexturePropertyNameIDs() => throw new NotSupportedException();
        public bool HasProperty(string name) => throw new NotSupportedException();
        public bool HasProperty(int nameID) => throw new NotSupportedException();
        public bool HasFloat(string name) => throw new NotSupportedException();
        public bool HasInteger(string name) => throw new NotSupportedException();
        public Texture GetTexture(string name) => throw new NotSupportedException();
        public Texture GetTexture(int nameID) => throw new NotSupportedException();
        public void SetTexture(string name, Texture value) => throw new NotSupportedException();
        public Vector2 GetTextureScale(string name) => throw new NotSupportedException();
        public Vector2 GetTextureOffset(string name) => throw new NotSupportedException();
        public void SetTextureScale(string name, Vector2 value) => throw new NotSupportedException();
        public void SetTextureOffset(string name, Vector2 value) => throw new NotSupportedException();
        public float GetFloat(string name) => throw new NotSupportedException();
        public void SetFloat(string name, float value) => throw new NotSupportedException();
        public int GetInt(string name) => throw new NotSupportedException();
        public int GetInteger(string name) => throw new NotSupportedException();
        public void SetInteger(string name, int value) => throw new NotSupportedException();
        public Color GetColor(string name) => throw new NotSupportedException();
        public void SetColor(string name, Color value) => throw new NotSupportedException();
        public Vector4 GetVector(string name) => throw new NotSupportedException();
        public void SetVector(string name, Vector4 value) => throw new NotSupportedException();
        public void SetVectorArray(string name, Vector4[] values) => throw new NotSupportedException();
        public string GetTag(string tag, bool searchFallbacks, string defaultValue = "") => throw new NotSupportedException();
        public bool GetShaderPassEnabled(string passName) => throw new NotSupportedException();
        public bool IsKeywordEnabled(string keyword) => throw new NotSupportedException();
        public void EnableKeyword(string keyword) => throw new NotSupportedException();
        public void DisableKeyword(string keyword) => throw new NotSupportedException();
        public bool SetPass(int pass) => throw new NotSupportedException();
        public int passCount => throw new NotSupportedException();
    }
#endif

    public enum MaterialGlobalIlluminationFlags { None = 0, RealtimeEmissive = 1, BakedEmissive = 2, AnyEmissive = 3, EmissiveIsBlack = 4 }

#if !POKO_FUNCTIONAL
    public sealed class Mesh : Object
    {
        public bool isReadable => throw new NotSupportedException();
        public int vertexCount => throw new NotSupportedException();
        public int subMeshCount { get; set; }
        public int blendShapeCount => throw new NotSupportedException();
        public int vertexBufferCount => throw new NotSupportedException();
        public IndexFormat indexFormat { get; set; }
        public Bounds bounds { get; set; }
        public Vector3[] vertices { get; set; }
        public Vector3[] normals { get; set; }
        public Vector4[] tangents { get; set; }
        public Vector2[] uv { get; set; }
        public Color[] colors { get; set; }
        public Color32[] colors32 { get; set; }
        public Matrix4x4[] bindposes { get; set; }
        public int bindposeCount => throw new NotSupportedException();
        public BoneWeight[] boneWeights { get; set; }
        public MeshTopology GetTopology(int submesh) => throw new NotSupportedException();
        public int[] GetIndices(int submesh) => throw new NotSupportedException();
        public int[] GetTriangles(int submesh) => throw new NotSupportedException();
        public void SetTriangles(int[] triangles, int submesh, bool calculateBounds = true) => throw new NotSupportedException();
        public uint GetIndexCount(int submesh) => throw new NotSupportedException();
        public int GetVertexBufferStride(int index) => throw new NotSupportedException();
        public bool HasVertexAttribute(VertexAttribute attr) => throw new NotSupportedException();
        public VertexAttributeFormat GetVertexAttributeFormat(VertexAttribute attr) => throw new NotSupportedException();
        public int GetVertexAttributeDimension(VertexAttribute attr) => throw new NotSupportedException();
        public Unity.Collections.NativeArray<byte> GetBonesPerVertex() => throw new NotSupportedException();
        public Unity.Collections.NativeArray<BoneWeight1> GetAllBoneWeights() => throw new NotSupportedException();
        public string GetBlendShapeName(int shapeIndex) => throw new NotSupportedException();
        public int GetBlendShapeIndex(string blendShapeName) => throw new NotSupportedException();
        public int GetBlendShapeFrameCount(int shapeIndex) => throw new NotSupportedException();
        public float GetBlendShapeFrameWeight(int shapeIndex, int frameIndex) => throw new NotSupportedException();
        public void GetBlendShapeFrameVertices(int shapeIndex, int frameIndex, Vector3[] deltaVertices, Vector3[] deltaNormals, Vector3[] deltaTangents) => throw new NotSupportedException();
        public void AddBlendShapeFrame(string shapeName, float frameWeight, Vector3[] deltaVertices, Vector3[] deltaNormals, Vector3[] deltaTangents) => throw new NotSupportedException();
        public void SetVertices(List<Vector3> inVertices) => throw new NotSupportedException();
        public void SetNormals(List<Vector3> inNormals) => throw new NotSupportedException();
        public void SetTangents(List<Vector4> inTangents) => throw new NotSupportedException();
        public void SetColors(List<Color32> inColors) => throw new NotSupportedException();
        public void SetColors(List<Color> inColors) => throw new NotSupportedException();
        public void SetUVs(int channel, List<Vector2> uvs) => throw new NotSupportedException();
        public void SetUVs(int channel, List<Vector3> uvs) => throw new NotSupportedException();
        public void SetUVs(int channel, List<Vector4> uvs) => throw new NotSupportedException();
        public void GetUVs(int channel, List<Vector4> uvs) => throw new NotSupportedException();
        public void SetIndices(int[] indices, MeshTopology topology, int submesh, bool calculateBounds = true, int baseVertex = 0) => throw new NotSupportedException();
        public void SetIndices(List<int> indices, MeshTopology topology, int submesh, bool calculateBounds = true, int baseVertex = 0) => throw new NotSupportedException();
        public void SetBoneWeights(Unity.Collections.NativeArray<byte> bonesPerVertex, Unity.Collections.NativeArray<BoneWeight1> weights) => throw new NotSupportedException();
        public void RecalculateBounds() => throw new NotSupportedException();
        public void RecalculateUVDistributionMetrics() => throw new NotSupportedException();
    }

    public class Renderer : Component
    {
        public bool enabled { get; set; }
        public Material[] sharedMaterials { get; set; }
        public Material sharedMaterial { get; set; }
        public Transform probeAnchor { get; set; }
        public ShadowCastingMode shadowCastingMode { get; set; }
        public bool receiveShadows { get; set; }
        public LightProbeUsage lightProbeUsage { get; set; }
        public ReflectionProbeUsage reflectionProbeUsage { get; set; }
        public bool allowOcclusionWhenDynamic { get; set; }
        public uint renderingLayerMask { get; set; }
        public int sortingLayerID { get; set; }
        public int sortingOrder { get; set; }
        public Bounds bounds => throw new NotSupportedException();
        public Bounds localBounds { get; set; }
    }

    public sealed class MeshRenderer : Renderer { }
    public sealed class MeshFilter : Component { public Mesh sharedMesh { get; set; } }
    public sealed class SkinnedMeshRenderer : Renderer
    {
        public Mesh sharedMesh { get; set; }
        public Transform[] bones { get; set; }
        public Transform rootBone { get; set; }
        public SkinQuality quality { get; set; }
        public bool skinnedMotionVectors { get; set; }
        public bool updateWhenOffscreen { get; set; }
        public bool forceMatrixRecalculationPerRender { get; set; }
        public float GetBlendShapeWeight(int index) => throw new NotSupportedException();
        public void SetBlendShapeWeight(int index, float value) => throw new NotSupportedException();
        public void BakeMesh(Mesh mesh, bool useScale = false) => throw new NotSupportedException();
    }

    public class Motion : Object { }
    public sealed class AnimationClip : Motion
    {
        public float length => throw new NotSupportedException();
        public float frameRate { get; set; }
        public bool isLooping => throw new NotSupportedException();
    }
    public class RuntimeAnimatorController : Object { public AnimationClip[] animationClips => throw new NotSupportedException(); }
    public struct HumanBone { public string boneName, humanName; }
    public struct HumanDescription { public HumanBone[] human; }
    public sealed class Avatar : Object
    {
        public bool isHuman => throw new NotSupportedException();
        public HumanDescription humanDescription => throw new NotSupportedException();
    }
    public sealed class Animator : Behaviour
    {
        public Avatar avatar { get; set; }
        public RuntimeAnimatorController runtimeAnimatorController { get; set; }
        public AnimatorUpdateMode updateMode { get; set; }
        public AnimatorCullingMode cullingMode { get; set; }
        public bool applyRootMotion { get; set; }
        public bool isHuman => throw new NotSupportedException();
        public bool isInitialized => throw new NotSupportedException();
        public AnimatorControllerParameter[] parameters => throw new NotSupportedException();
        public Transform GetBoneTransform(HumanBodyBones humanBoneId) => throw new NotSupportedException();
        public bool IsParameterControlledByCurve(string name) => throw new NotSupportedException();
        public bool IsParameterControlledByCurve(int id) => throw new NotSupportedException();
        public void SetBool(string name, bool value) => throw new NotSupportedException();
        public void SetBool(int id, bool value) => throw new NotSupportedException();
        public void SetFloat(string name, float value) => throw new NotSupportedException();
        public void SetFloat(int id, float value) => throw new NotSupportedException();
        public void SetInteger(string name, int value) => throw new NotSupportedException();
        public void SetInteger(int id, int value) => throw new NotSupportedException();
        public void Rebind() => throw new NotSupportedException();
        public void Update(float deltaTime) => throw new NotSupportedException();
    }
    public sealed class AnimatorControllerParameter
    {
        public string name { get; set; }
        public int nameHash => throw new NotSupportedException();
        public AnimatorControllerParameterType type { get; set; }
        public float defaultFloat { get; set; }
        public int defaultInt { get; set; }
        public bool defaultBool { get; set; }
    }
    public class StateMachineBehaviour : ScriptableObject { }
#endif

#if !POKO_FUNCTIONAL
    public sealed class Camera : Behaviour
    {
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public float fieldOfView { get; set; }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public bool allowHDR { get; set; }
        public bool allowMSAA { get; set; }
        public CameraType cameraType { get; set; }
        public RenderingPath renderingPath { get; set; }
        public UnityEngine.SceneManagement.Scene scene { get; set; }
        public RenderTexture targetTexture { get; set; }
        public int cullingMask { get; set; }
        public void Render() => throw new NotSupportedException();
        public static Camera main => throw new NotSupportedException();
    }
#endif

    public sealed class Light : Behaviour { public LightType type { get; set; } public float intensity { get; set; } public LightShadows shadows { get; set; } }
    public sealed class Cloth : Component { }
    public sealed class AudioSource : Behaviour { }
    public sealed class Rigidbody : Component { }
    public class Joint : Component { }
    public sealed class CharacterJoint : Joint { }
    public sealed class SpringJoint : Joint { }
    public class Collider : Component { }
    public sealed class ParticleSystem : Component { }
    public sealed class ParticleSystemRenderer : Renderer { }
    public sealed class TrailRenderer : Renderer { }
    public sealed class LineRenderer : Renderer { }
    public sealed class Font : Object { }

#if !POKO_FUNCTIONAL
    public static class Debug
    {
        public static void Log(object message) => throw new NotSupportedException();
        public static void Log(object message, Object context) => throw new NotSupportedException();
        public static void LogWarning(object message) => throw new NotSupportedException();
        public static void LogWarning(object message, Object context) => throw new NotSupportedException();
        public static void LogError(object message) => throw new NotSupportedException();
        public static void LogException(Exception exception) => throw new NotSupportedException();
    }

    public static class Application
    {
        public static bool isBatchMode => throw new NotSupportedException();
        public static bool isPlaying => throw new NotSupportedException();
        public static string dataPath => throw new NotSupportedException();
        public static string unityVersion => throw new NotSupportedException();
        public static SystemLanguage systemLanguage => throw new NotSupportedException();
        public static void OpenURL(string url) => throw new NotSupportedException();
    }

    public static class SystemInfo
    {
        public static int systemMemorySize => throw new NotSupportedException();
        public static int graphicsMemorySize => throw new NotSupportedException();
        public static string graphicsDeviceName => throw new NotSupportedException();
        public static GraphicsDeviceType graphicsDeviceType => throw new NotSupportedException();
        public static bool supportsAsyncGPUReadback => throw new NotSupportedException();
        public static bool supportsGpuRecorder => throw new NotSupportedException();
        public static bool SupportsTextureFormat(TextureFormat format) => throw new NotSupportedException();
        public static bool SupportsRenderTextureFormat(RenderTextureFormat format) => throw new NotSupportedException();
    }
#endif

    public static class QualitySettings
    {
        public static int globalTextureMipmapLimit { get; set; }
        public static bool streamingMipmapsActive { get; set; }
    }

#if !POKO_FUNCTIONAL
    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class Graphics
    {
        public static void Blit(Texture source, RenderTexture dest) => throw new NotSupportedException();
        public static void Blit(Texture source, RenderTexture dest, Material mat, int pass = -1) => throw new NotSupportedException();
        public static void CopyTexture(Texture src, int srcElement, int srcMip, int srcX, int srcY, int srcWidth, int srcHeight, Texture dst, int dstElement, int dstMip, int dstX, int dstY) => throw new NotSupportedException();
        public static void CopyTexture(Texture src, int srcElement, int srcMip, Texture dst, int dstElement, int dstMip) => throw new NotSupportedException();
        public static void ExecuteCommandBuffer(CommandBuffer buffer) => throw new NotSupportedException();
        public static void SetRenderTarget(RenderTexture rt) => throw new NotSupportedException();
        public static void DrawMeshNow(Mesh mesh, Matrix4x4 matrix) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class GL
    {
        public static void Flush() => throw new NotSupportedException();
        public static void Clear(bool clearDepth, bool clearColor, Color backgroundColor) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class JsonUtility
    {
        public static string ToJson(object obj) => throw new NotSupportedException();
        public static string ToJson(object obj, bool prettyPrint) => throw new NotSupportedException();
        public static T FromJson<T>(string json) => throw new NotSupportedException();
        public static void FromJsonOverwrite(string json, object objectToOverwrite) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public class GUIContent
    {
        public string text { get; set; }
        public string tooltip { get; set; }
        public Texture image { get; set; }
        public static GUIContent none => throw new NotSupportedException();
        public GUIContent() { }
        public GUIContent(string text) { }
        public GUIContent(string text, string tooltip) { }
        public GUIContent(string text, Texture image) { }
        public GUIContent(Texture image) { }
        public GUIContent(string text, Texture image, string tooltip) { }
    }

    public class GUIStyleState { public Color textColor { get; set; } public Texture2D background { get; set; } }
    public class RectOffset { public RectOffset() { } public RectOffset(int left, int right, int top, int bottom) { } public int left, right, top, bottom; }

    public class GUIStyle
    {
        public static GUIStyle none => throw new NotSupportedException();
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
        public Font font { get; set; }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public bool wordWrap { get; set; }
        public bool richText { get; set; }
        public TextClipping clipping { get; set; }
        public float lineHeight => throw new NotSupportedException();
        public RectOffset padding { get; set; }
        public RectOffset margin { get; set; }
        public RectOffset border { get; set; }
        public GUIStyleState normal { get; }
        public GUIStyleState hover { get; }
        public GUIStyleState active { get; }
        public GUIStyleState focused { get; }
        public GUIStyleState onNormal { get; }
        public GUIStyleState onHover { get; }
        public GUIStyleState onActive { get; }
        public GUIStyleState onFocused { get; }
        public float fixedHeight { get; set; }
        public float fixedWidth { get; set; }
        public Vector2 CalcSize(GUIContent content) => throw new NotSupportedException();
        public float CalcHeight(GUIContent content, float width) => throw new NotSupportedException();
        public Vector2 GetCursorPixelPosition(Rect position, GUIContent content, int cursorStringIndex) => throw new NotSupportedException();
        public void Draw(Rect position, GUIContent content, bool isHover, bool isActive, bool on, bool hasKeyboardFocus) => throw new NotSupportedException();
        public void Draw(Rect position, GUIContent content, int controlID) => throw new NotSupportedException();
    }

    public sealed class GUISkin : ScriptableObject { public GUIStyle label, button, box, textField, verticalScrollbar; }
    public class GUILayoutOption { }

    public static class GUI
    {
        public static Color color { get; set; }
        public static Color contentColor { get; set; }
        public static Color backgroundColor { get; set; }
        public static bool enabled { get; set; }
        public static bool changed { get; set; }
        public static GUISkin skin { get; set; }
        public static void DrawTexture(Rect position, Texture image) => throw new NotSupportedException();
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode) => throw new NotSupportedException();
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend) => throw new NotSupportedException();
        public static void DrawTexture(Rect position, Texture image, ScaleMode scaleMode, bool alphaBlend, float imageAspect, Color color, float borderWidth, float borderRadius) => throw new NotSupportedException();
        public static void DrawTextureWithTexCoords(Rect position, Texture image, Rect texCoords, bool alphaBlend = true) => throw new NotSupportedException();
        public static void Label(Rect position, string text, GUIStyle style) => throw new NotSupportedException();
        public static void Label(Rect position, GUIContent content, GUIStyle style) => throw new NotSupportedException();
        public static bool Button(Rect position, GUIContent content, GUIStyle style) => throw new NotSupportedException();
        public static int GetControlID(FocusType focus, Rect position) => throw new NotSupportedException();
        public static void BeginClip(Rect position) => throw new NotSupportedException();
        public static void EndClip() => throw new NotSupportedException();
        public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void EndScrollView() => throw new NotSupportedException();
        public static void SetNextControlName(string name) => throw new NotSupportedException();
        public static string tooltip { get; set; }
    }

    public static class GUILayout
    {
        public static GUILayoutOption Width(float width) => throw new NotSupportedException();
        public static GUILayoutOption Height(float height) => throw new NotSupportedException();
        public static GUILayoutOption MinWidth(float minWidth) => throw new NotSupportedException();
        public static GUILayoutOption MinHeight(float minHeight) => throw new NotSupportedException();
        public static GUILayoutOption MaxWidth(float maxWidth) => throw new NotSupportedException();
        public static GUILayoutOption ExpandWidth(bool expand) => throw new NotSupportedException();
        public static GUILayoutOption ExpandHeight(bool expand) => throw new NotSupportedException();
        public static void Space(float pixels) => throw new NotSupportedException();
        public static void FlexibleSpace() => throw new NotSupportedException();
        public static void BeginHorizontal(params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void BeginHorizontal(GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void EndHorizontal() => throw new NotSupportedException();
        public static void BeginVertical(params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void BeginVertical(GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void EndVertical() => throw new NotSupportedException();
        public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void EndScrollView() => throw new NotSupportedException();
        public static bool Button(string text, GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static bool Button(GUIContent content, GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void Label(GUIContent content, GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static string TextField(string text, GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
    }

    public static class GUILayoutUtility
    {
        public static Rect GetRect(float width, float height, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static Rect GetRect(GUIContent content, GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static Rect GetLastRect() => throw new NotSupportedException();
    }

    public sealed class Event
    {
        public static Event current { get; set; }
        public EventType type { get; set; }
        public Vector2 mousePosition { get; set; }
        public int button { get; set; }
        public KeyCode keyCode { get; set; }
        public EventType GetTypeForControl(int controlID) => throw new NotSupportedException();
        public void Use() => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public class AsyncOperation
    {
        public event Action<AsyncOperation> completed;
    }
#endif

#if !POKO_FUNCTIONAL
    public static class GUIUtility
    {
        public static string systemCopyBuffer { get; set; }
        public static int hotControl { get; set; }
        public static int keyboardControl { get; set; }
        public static int GetControlID(FocusType focus) => throw new NotSupportedException();
        public static int GetControlID(int hint, FocusType focus, Rect rect) => throw new NotSupportedException();
        public static Rect GUIToScreenRect(Rect guiRect) => throw new NotSupportedException();
        public static Rect ScreenToGUIRect(Rect screenRect) => throw new NotSupportedException();
        public static void ExitGUI() => throw new NotSupportedException();
    }
#endif
}

namespace UnityEngine.Animations { public interface IConstraint { } }
namespace UnityEngine.Profiling
{
#if !POKO_FUNCTIONAL
    public static class Profiler { public static long GetTotalAllocatedMemoryLong() => throw new NotSupportedException(); }
#endif
#if !POKO_FUNCTIONAL
    public sealed class CustomSampler
    {
        public static CustomSampler Create(string name, bool collectGpuData = false) => throw new NotSupportedException();
        public void Begin() => throw new NotSupportedException();
        public void End() => throw new NotSupportedException();
        public Recorder GetRecorder() => throw new NotSupportedException();
    }
#endif
#if !POKO_FUNCTIONAL
    public sealed class Recorder
    {
        public static Recorder Get(string samplerName) => throw new NotSupportedException();
        public bool enabled { get; set; }
        public long elapsedNanoseconds => throw new NotSupportedException();
        public long gpuElapsedNanoseconds => throw new NotSupportedException();
        public bool isValid => throw new NotSupportedException();
        public int sampleBlockCount => throw new NotSupportedException();
    }
#endif
}

namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16 = 0, UInt32 = 1 }
    public enum ShadowCastingMode { Off = 0, On = 1, TwoSided = 2, ShadowsOnly = 3 }
    public enum VertexAttribute { Position = 0, Normal = 1, Tangent = 2, Color = 3, TexCoord0 = 4, TexCoord1 = 5, TexCoord2 = 6, TexCoord3 = 7, TexCoord4 = 8, TexCoord5 = 9, TexCoord6 = 10, TexCoord7 = 11 }
    public enum VertexAttributeFormat { Float32 = 0, Float16 = 1, UNorm8 = 2 }
    public enum LightProbeUsage { Off = 0, BlendProbes = 1, UseProxyVolume = 2, CustomProvided = 4 }
    public enum ReflectionProbeUsage { Off = 0, BlendProbes = 1, BlendProbesAndSkybox = 2, Simple = 3 }
    public enum GraphicsDeviceType { Direct3D11 = 2, Metal = 16, OpenGLCore = 17, Direct3D12 = 18, Vulkan = 21 }
    public enum ShaderPropertyType { Color = 0, Vector = 1, Float = 2, Range = 3, Texture = 4, Int = 5 }
    [Flags] public enum ShaderPropertyFlags { None = 0, HideInInspector = 1, PerRendererData = 2, NoScaleOffset = 4, Normal = 8, HDR = 16, Gamma = 32, NonModifiableTextureData = 64, MainTexture = 128, MainColor = 256 }
#if !POKO_FUNCTIONAL
    public struct ShaderTagId { public static readonly ShaderTagId none = default; public string name => throw new NotSupportedException(); public ShaderTagId(string name) { } public static bool operator ==(ShaderTagId a, ShaderTagId b) => throw new NotSupportedException(); public static bool operator !=(ShaderTagId a, ShaderTagId b) => throw new NotSupportedException(); public override bool Equals(object o) => throw new NotSupportedException(); public override int GetHashCode() => throw new NotSupportedException(); }
#endif
    public struct AsyncGPUReadbackRequest { public void WaitForCompletion() => throw new NotSupportedException(); }
    public static class AsyncGPUReadback
    {
        public static AsyncGPUReadbackRequest Request(Texture src, int mipIndex, int x, int width, int y, int height, int z, int depth) => throw new NotSupportedException();
    }
#if !POKO_FUNCTIONAL
    public sealed class CommandBuffer : IDisposable
    {
        public string name { get; set; }
        public void Clear() => throw new NotSupportedException();
        public void BeginSample(UnityEngine.Profiling.CustomSampler sampler) => throw new NotSupportedException();
        public void EndSample(UnityEngine.Profiling.CustomSampler sampler) => throw new NotSupportedException();
        public void Dispose() => throw new NotSupportedException();
    }
#endif
}

namespace UnityEngine.Experimental.Rendering
{
    [Flags] public enum TextureCreationFlags { None = 0, MipChain = 1, DontInitializePixels = 4, DontUploadUponCreate = 64 }
#if !POKO_FUNCTIONAL
    public enum GraphicsFormat { None = 0, R8_UNorm = 1, R8G8B8A8_SRGB = 37, R8G8B8A8_UNorm = 39, R32G32_SFloat = 53, R32G32B32A32_SFloat = 59, RGBA_DXT1_SRGB = 96, RGBA_DXT1_UNorm = 97, RGBA_DXT5_SRGB = 100, RGBA_DXT5_UNorm = 101, R_BC4_UNorm = 102, RG_BC5_UNorm = 104, RGBA_BC7_SRGB = 109, RGBA_BC7_UNorm = 110 }
    public static class GraphicsFormatUtility
    {
        public static bool IsSRGBFormat(GraphicsFormat format) => throw new NotSupportedException();
        public static bool IsUNormFormat(GraphicsFormat format) => throw new NotSupportedException();
        public static bool IsCompressedFormat(GraphicsFormat format) => throw new NotSupportedException();
        public static bool IsCrunchFormat(TextureFormat format) => throw new NotSupportedException();
        public static bool IsASTCFormat(GraphicsFormat format) => throw new NotSupportedException();
        public static GraphicsFormat GetGraphicsFormat(TextureFormat format, bool isSRGB) => throw new NotSupportedException();
        public static uint GetBlockSize(GraphicsFormat format) => throw new NotSupportedException();
        public static uint GetBlockWidth(GraphicsFormat format) => throw new NotSupportedException();
        public static uint GetBlockHeight(GraphicsFormat format) => throw new NotSupportedException();
    }
#endif
}

namespace UnityEngine.Networking
{
#if !POKO_FUNCTIONAL
    public sealed class DownloadHandler { public string text => throw new NotSupportedException(); }
    public sealed class UnityWebRequestAsyncOperation : AsyncOperation { }
#endif
#if !POKO_FUNCTIONAL
    public sealed class UnityWebRequest : IDisposable
    {
        public enum Result { InProgress = 0, Success = 1, ConnectionError = 2, ProtocolError = 3, DataProcessingError = 4 }
        public int timeout { get; set; }
        public Result result => throw new NotSupportedException();
        public DownloadHandler downloadHandler => throw new NotSupportedException();
        public static UnityWebRequest Get(string uri) => throw new NotSupportedException();
        public UnityWebRequestAsyncOperation SendWebRequest() => throw new NotSupportedException();
        public void Dispose() => throw new NotSupportedException();
    }
#endif
}

#if !POKO_FUNCTIONAL
namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public string path => throw new NotSupportedException();
        public string name => throw new NotSupportedException();
        public bool isLoaded => throw new NotSupportedException();
        public bool IsValid() => throw new NotSupportedException();
        public GameObject[] GetRootGameObjects() => throw new NotSupportedException();
        public static bool operator ==(Scene lhs, Scene rhs) => throw new NotSupportedException();
        public static bool operator !=(Scene lhs, Scene rhs) => throw new NotSupportedException();
        public override bool Equals(object other) => throw new NotSupportedException();
        public override int GetHashCode() => throw new NotSupportedException();
    }

    public static class SceneManager
    {
        public static int sceneCount => throw new NotSupportedException();
        public static Scene GetSceneAt(int index) => throw new NotSupportedException();
        public static void MoveGameObjectToScene(GameObject go, Scene scene) => throw new NotSupportedException();
    }
}
#endif
