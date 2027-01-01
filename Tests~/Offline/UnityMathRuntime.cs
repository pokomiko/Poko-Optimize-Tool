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

namespace Unity.Collections
{
    public enum Allocator { Invalid = 0, None = 1, Temp = 2, TempJob = 3, Persistent = 4 }
    public enum NativeArrayOptions { UninitializedMemory = 0, ClearMemory = 1 }

    /// <summary>Tracks NativeArray allocations and disposals so buffer-leak bugs fail offline tests.</summary>
    public static class NativeArrayTracker
    {
        public static int LiveAllocations;
        public static void Reset() => LiveAllocations = 0;
    }

    public struct NativeArray<T> : IDisposable, IEnumerable<T> where T : struct
    {
        internal T[] _data;
        private bool _disposed;
        private bool _tracked;

        public NativeArray(int length, Allocator allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory)
        {
            _data = new T[length];
            _disposed = false;
            _tracked = allocator == Allocator.Persistent;
            if (_tracked) NativeArrayTracker.LiveAllocations++;
        }

        public NativeArray(T[] array, Allocator allocator)
        {
            _data = (T[])array.Clone();
            _disposed = false;
            _tracked = allocator == Allocator.Persistent;
            if (_tracked) NativeArrayTracker.LiveAllocations++;
        }

        public int Length => _data?.Length ?? 0;
        public bool IsCreated => _data != null && !_disposed;
        public T this[int index] { get => _data[index]; set => _data[index] = value; }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_tracked) NativeArrayTracker.LiveAllocations--;
            _data = null;
        }

        public T[] ToArray()
        {
            if (_data == null) return Array.Empty<T>();
            var copy = new T[_data.Length];
            Array.Copy(_data, copy, _data.Length);
            return copy;
        }

        public void CopyFrom(T[] array) => Array.Copy(array, _data, array.Length);

        public static void Copy(T[] src, int srcIndex, NativeArray<T> dst, int dstIndex, int length) =>
            Array.Copy(src, srcIndex, dst._data, dstIndex, length);

        public static void Copy(NativeArray<T> src, int srcIndex, NativeArray<T> dst, int dstIndex, int length) =>
            Array.Copy(src._data, srcIndex, dst._data, dstIndex, length);

        public static void Copy(NativeArray<T> src, int srcIndex, T[] dst, int dstIndex, int length) =>
            Array.Copy(src._data, srcIndex, dst, dstIndex, length);

        public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)(_data ?? Array.Empty<T>())).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Class)] public sealed class AddComponentMenu : Attribute { public AddComponentMenu(string menuName) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HideInInspector : Attribute { }

    [Flags] public enum HideFlags { None = 0, HideInHierarchy = 1, HideInInspector = 2, DontSaveInEditor = 4, NotEditable = 8, DontSaveInBuild = 16, DontUnloadUnusedAsset = 32, DontSave = 52, HideAndDontSave = 61 }
    public enum TextureFormat { Alpha8 = 1, ARGB4444 = 2, RGB24 = 3, RGBA32 = 4, ARGB32 = 5, RGB565 = 7, R16 = 9, DXT1 = 10, DXT5 = 12, RFloat = 20, RGFloat = 19, BC4 = 26, BC5 = 27, BC6H = 24, BC7 = 25, DXT1Crunched = 28, DXT5Crunched = 29, PVRTC_RGB2 = 30, PVRTC_RGBA2 = 31, PVRTC_RGB4 = 32, PVRTC_RGBA4 = 33, ETC_RGB4 = 34, ETC2_RGB = 45, ETC2_RGBA8 = 47, ASTC_4x4 = 48, ASTC_5x5 = 49, ASTC_6x6 = 50, ASTC_8x8 = 51, ASTC_10x10 = 52, ASTC_12x12 = 53, ETC_RGB4Crunched = 64, ETC2_RGBA8Crunched = 65 }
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

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector2 normalized { get { var m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 right => new Vector2(1, 0);
        public static Vector2 up => new Vector2(0, 1);
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 Min(Vector2 a, Vector2 b) => new Vector2(Math.Min(a.x, b.x), Math.Min(a.y, b.y));
        public static Vector2 Max(Vector2 a, Vector2 b) => new Vector2(Math.Max(a.x, b.x), Math.Max(a.y, b.y));
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float d) => new Vector2(a.x * d, a.y * d);
        public static Vector2 operator /(Vector2 a, float d) => new Vector2(a.x / d, a.y / d);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 9.99999944E-11f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public override bool Equals(object o) => o is Vector2 v && x == v.x && y == v.y;
        public override int GetHashCode() => (x, y).GetHashCode();
        public override string ToString() => $"({x}, {y})";
    }

    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static Vector2Int zero => new Vector2Int(0, 0);
        public static Vector2Int one => new Vector2Int(1, 1);
        public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);
        public bool Equals(Vector2Int other) => x == other.x && y == other.y;
        public override bool Equals(object o) => o is Vector2Int v && Equals(v);
        public override int GetHashCode() => (x, y).GetHashCode();
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public Vector3(float x, float y) { this.x = x; this.y = y; z = 0; }
        public float this[int index]
        {
            get => index == 0 ? x : index == 1 ? y : index == 2 ? z : throw new IndexOutOfRangeException();
            set { if (index == 0) x = value; else if (index == 1) y = value; else if (index == 2) z = value; else throw new IndexOutOfRangeException(); }
        }
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { var m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
        public void Scale(Vector3 s) { x *= s.x; y *= s.y; z *= s.z; }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 9.99999944E-11f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 v && x == v.x && y == v.y && z == v.z;
        public override int GetHashCode() => (x, y, z).GetHashCode();
        public override string ToString() => $"({x}, {y}, {z})";
    }

    public struct Vector3Int : IEquatable<Vector3Int>
    {
        public int x, y, z;
        public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3Int RoundToInt(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.y), Mathf.RoundToInt(v.z));
        public bool Equals(Vector3Int other) => x == other.x && y == other.y && z == other.z;
        public override bool Equals(object o) => o is Vector3Int v && Equals(v);
        public override int GetHashCode() => (x, y, z).GetHashCode();
    }

    public struct Vector4 : IEquatable<Vector4>
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public float sqrMagnitude => x * x + y * y + z * z + w * w;
        public static Vector4 zero => new Vector4(0, 0, 0, 0);
        public static Vector4 one => new Vector4(1, 1, 1, 1);
        public static Vector4 operator +(Vector4 a, Vector4 b) => new Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        public static Vector4 operator -(Vector4 a, Vector4 b) => new Vector4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);
        public static Vector4 operator *(Vector4 a, float d) => new Vector4(a.x * d, a.y * d, a.z * d, a.w * d);
        public static bool operator ==(Vector4 a, Vector4 b) => (a - b).sqrMagnitude < 9.99999944E-11f;
        public static bool operator !=(Vector4 a, Vector4 b) => !(a == b);
        public static implicit operator Vector2(Vector4 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z);
        public static implicit operator Vector4(Vector3 v) => new Vector4(v.x, v.y, v.z, 0);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public bool Equals(Vector4 other) => x == other.x && y == other.y && z == other.z && w == other.w;
        public override bool Equals(object o) => o is Vector4 v && Equals(v);
        public override int GetHashCode() => (x, y, z, w).GetHashCode();
        public override string ToString() => $"({x}, {y}, {z}, {w})";
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion Euler(float x, float y, float z)
        {
            double rx = x * Mathf.Deg2Rad * 0.5, ry = y * Mathf.Deg2Rad * 0.5, rz = z * Mathf.Deg2Rad * 0.5;
            double cx = Math.Cos(rx), sx = Math.Sin(rx), cy = Math.Cos(ry), sy = Math.Sin(ry), cz = Math.Cos(rz), sz = Math.Sin(rz);
            return new Quaternion(
                (float)(sx * cy * cz + cx * sy * sz),
                (float)(cx * sy * cz - sx * cy * sz),
                (float)(cx * cy * sz - sx * sy * cz),
                (float)(cx * cy * cz + sx * sy * sz));
        }
    }

    public struct Matrix4x4
    {
        public float m00, m10, m20, m30, m01, m11, m21, m31, m02, m12, m22, m32, m03, m13, m23, m33;
        public float this[int row, int col]
        {
            get => (row, col) switch
            {
                (0, 0) => m00, (1, 0) => m10, (2, 0) => m20, (3, 0) => m30,
                (0, 1) => m01, (1, 1) => m11, (2, 1) => m21, (3, 1) => m31,
                (0, 2) => m02, (1, 2) => m12, (2, 2) => m22, (3, 2) => m32,
                (0, 3) => m03, (1, 3) => m13, (2, 3) => m23, (3, 3) => m33,
                _ => throw new IndexOutOfRangeException()
            };
            set
            {
                switch (row, col)
                {
                    case (0, 0): m00 = value; break; case (1, 0): m10 = value; break; case (2, 0): m20 = value; break; case (3, 0): m30 = value; break;
                    case (0, 1): m01 = value; break; case (1, 1): m11 = value; break; case (2, 1): m21 = value; break; case (3, 1): m31 = value; break;
                    case (0, 2): m02 = value; break; case (1, 2): m12 = value; break; case (2, 2): m22 = value; break; case (3, 2): m32 = value; break;
                    case (0, 3): m03 = value; break; case (1, 3): m13 = value; break; case (2, 3): m23 = value; break; case (3, 3): m33 = value; break;
                    default: throw new IndexOutOfRangeException();
                }
            }
        }
        public static Matrix4x4 identity => new Matrix4x4 { m00 = 1, m11 = 1, m22 = 1, m33 = 1 };
        public static Matrix4x4 Scale(Vector3 v) => new Matrix4x4 { m00 = v.x, m11 = v.y, m22 = v.z, m33 = 1 };
        public static Matrix4x4 TRS(Vector3 pos, Quaternion q, Vector3 s)
        {
            float xx = q.x * q.x, yy = q.y * q.y, zz = q.z * q.z;
            float xy = q.x * q.y, xz = q.x * q.z, yz = q.y * q.z;
            float wx = q.w * q.x, wy = q.w * q.y, wz = q.w * q.z;
            return new Matrix4x4
            {
                m00 = (1 - 2 * (yy + zz)) * s.x, m10 = (2 * (xy + wz)) * s.x, m20 = (2 * (xz - wy)) * s.x,
                m01 = (2 * (xy - wz)) * s.y, m11 = (1 - 2 * (xx + zz)) * s.y, m21 = (2 * (yz + wx)) * s.y,
                m02 = (2 * (xz + wy)) * s.z, m12 = (2 * (yz - wx)) * s.z, m22 = (1 - 2 * (xx + yy)) * s.z,
                m03 = pos.x, m13 = pos.y, m23 = pos.z, m33 = 1
            };
        }
        public float determinant =>
            m00 * (m11 * (m22 * m33 - m23 * m32) - m12 * (m21 * m33 - m23 * m31) + m13 * (m21 * m32 - m22 * m31)) -
            m01 * (m10 * (m22 * m33 - m23 * m32) - m12 * (m20 * m33 - m23 * m30) + m13 * (m20 * m32 - m22 * m30)) +
            m02 * (m10 * (m21 * m33 - m23 * m31) - m11 * (m20 * m33 - m23 * m30) + m13 * (m20 * m31 - m21 * m30)) -
            m03 * (m10 * (m21 * m32 - m22 * m31) - m11 * (m20 * m32 - m22 * m30) + m12 * (m20 * m31 - m21 * m30));
        public Matrix4x4 inverse
        {
            get
            {
                // Affine inverse for 3x4 transforms (sufficient and exact for Transform matrices).
                var det3 = m00 * (m11 * m22 - m12 * m21) - m01 * (m10 * m22 - m12 * m20) + m02 * (m10 * m21 - m11 * m20);
                if (Math.Abs(det3) < 1e-20f) return default;
                var inv = 1f / det3;
                var r = identity;
                r.m00 = (m11 * m22 - m12 * m21) * inv; r.m01 = (m02 * m21 - m01 * m22) * inv; r.m02 = (m01 * m12 - m02 * m11) * inv;
                r.m10 = (m12 * m20 - m10 * m22) * inv; r.m11 = (m00 * m22 - m02 * m20) * inv; r.m12 = (m02 * m10 - m00 * m12) * inv;
                r.m20 = (m10 * m21 - m11 * m20) * inv; r.m21 = (m01 * m20 - m00 * m21) * inv; r.m22 = (m00 * m11 - m01 * m10) * inv;
                r.m03 = -(r.m00 * m03 + r.m01 * m13 + r.m02 * m23);
                r.m13 = -(r.m10 * m03 + r.m11 * m13 + r.m12 * m23);
                r.m23 = -(r.m20 * m03 + r.m21 * m13 + r.m22 * m23);
                return r;
            }
        }
        public Matrix4x4 transpose
        {
            get
            {
                var r = new Matrix4x4();
                for (var i = 0; i < 4; i++) for (var j = 0; j < 4; j++) r[i, j] = this[j, i];
                return r;
            }
        }
        public void SetColumn(int index, Vector4 column)
        {
            this[0, index] = column.x; this[1, index] = column.y; this[2, index] = column.z; this[3, index] = column.w;
        }
        public Vector3 MultiplyPoint3x4(Vector3 p) => new Vector3(
            m00 * p.x + m01 * p.y + m02 * p.z + m03,
            m10 * p.x + m11 * p.y + m12 * p.z + m13,
            m20 * p.x + m21 * p.y + m22 * p.z + m23);
        public Vector3 MultiplyVector(Vector3 v) => new Vector3(
            m00 * v.x + m01 * v.y + m02 * v.z,
            m10 * v.x + m11 * v.y + m12 * v.z,
            m20 * v.x + m21 * v.y + m22 * v.z);
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b)
        {
            var r = new Matrix4x4();
            for (var i = 0; i < 4; i++)
                for (var j = 0; j < 4; j++)
                    r[i, j] = a[i, 0] * b[0, j] + a[i, 1] * b[1, j] + a[i, 2] * b[2, j] + a[i, 3] * b[3, j];
            return r;
        }
    }

    public struct Color
    {
        public float r, g, b, a;
        public float this[int i]
        {
            get => i == 0 ? r : i == 1 ? g : i == 2 ? b : i == 3 ? a : throw new IndexOutOfRangeException();
            set { if (i == 0) r = value; else if (i == 1) g = value; else if (i == 2) b = value; else if (i == 3) a = value; else throw new IndexOutOfRangeException(); }
        }
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1, 1);
        public static Color black => new Color(0, 0, 0, 1);
        public Color linear => new Color(Mathf.GammaToLinearSpace(r), Mathf.GammaToLinearSpace(g), Mathf.GammaToLinearSpace(b), a);
        public float maxColorComponent => Math.Max(r, Math.Max(g, b));
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
    }

    public struct Rect { public float x, y, width, height; public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; } }
    public struct Bounds { public Vector3 center, size; }

    public struct Hash128 : IEquatable<Hash128>
    {
        private ulong _lo, _hi;
        public bool isValid => _lo != 0 || _hi != 0;

        public void Append(string data) => Mix(Encoding.UTF8.GetBytes(data ?? ""));
        public void Append(int val) => Mix(BitConverter.GetBytes(val));
        public void Append<T>(T[] data) where T : struct
        {
            if (data == null || data.Length == 0) return;
            var size = System.Runtime.InteropServices.Marshal.SizeOf<T>() * data.Length;
            var bytes = new byte[size];
            var handle = System.Runtime.InteropServices.GCHandle.Alloc(data, System.Runtime.InteropServices.GCHandleType.Pinned);
            try { System.Runtime.InteropServices.Marshal.Copy(handle.AddrOfPinnedObject(), bytes, 0, size); }
            finally { handle.Free(); }
            Mix(bytes);
        }

        private void Mix(byte[] bytes)
        {
            using (var sha = SHA256.Create())
            {
                var input = new byte[16 + bytes.Length];
                BitConverter.GetBytes(_lo).CopyTo(input, 0);
                BitConverter.GetBytes(_hi).CopyTo(input, 8);
                Buffer.BlockCopy(bytes, 0, input, 16, bytes.Length);
                var digest = sha.ComputeHash(input);
                _lo = BitConverter.ToUInt64(digest, 0);
                _hi = BitConverter.ToUInt64(digest, 8);
            }
        }

        public bool Equals(Hash128 other) => _lo == other._lo && _hi == other._hi;
        public override bool Equals(object obj) => obj is Hash128 h && Equals(h);
        public override int GetHashCode() => (_lo, _hi).GetHashCode();
        public override string ToString() => $"{_lo:x16}{_hi:x16}";
    }

    public struct BoneWeight { public float weight0, weight1, weight2, weight3; public int boneIndex0, boneIndex1, boneIndex2, boneIndex3; }
    public struct BoneWeight1 { public float weight; public int boneIndex; }
    public struct Keyframe
    {
        public float time, value, inTangent, outTangent, inWeight, outWeight;
        public WeightedMode weightedMode;
        public Keyframe(float time, float value) { this.time = time; this.value = value; inTangent = outTangent = inWeight = outWeight = 0; weightedMode = WeightedMode.None; }
    }

    public class AnimationCurve
    {
        public Keyframe[] keys { get; set; } = Array.Empty<Keyframe>();
        public int length => keys?.Length ?? 0;
        public AnimationCurve() { }
        public AnimationCurve(params Keyframe[] keys) { this.keys = keys ?? Array.Empty<Keyframe>(); }
    }

    public static class Mathf
    {
        public const float Deg2Rad = 0.0174532924f;
        public const float PI = 3.14159274f;
        public static float Abs(float f) => Math.Abs(f);
        public static int Abs(int v) => Math.Abs(v);
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
        public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
        public static float Clamp01(float value) => Clamp(value, 0f, 1f);
        public static float Sqrt(float f) => (float)Math.Sqrt(f);
        public static float Pow(float f, float p) => (float)Math.Pow(f, p);
        public static float Log(float f, float p) => (float)Math.Log(f, p);
        public static float Log(float f) => (float)Math.Log(f);
        public static float Sin(float f) => (float)Math.Sin(f);
        public static float Cos(float f) => (float)Math.Cos(f);
        public static float Floor(float f) => (float)Math.Floor(f);
        public static float Ceil(float f) => (float)Math.Ceiling(f);
        public static float Round(float f) => (float)Math.Round(f, MidpointRounding.ToEven);
        public static int FloorToInt(float f) => (int)Math.Floor(f);
        public static int CeilToInt(float f) => (int)Math.Ceiling(f);
        public static int RoundToInt(float f) => (int)Math.Round(f, MidpointRounding.ToEven);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        // IEC 61966-2-1 sRGB transfer functions matching UnityEngine.Mathf.
        public static float GammaToLinearSpace(float v) =>
            v <= 0.04045f ? v / 12.92f : (float)Math.Pow((v + 0.055) / 1.055, 2.4);
        public static float LinearToGammaSpace(float v) =>
            v <= 0.0f ? 0.0f : v <= 0.0031308f ? 12.92f * v : (float)(1.055 * Math.Pow(v, 1.0 / 2.4) - 0.055);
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
    public enum GraphicsFormat
    {
        None = 0, R8G8B8A8_SRGB = 37, R8G8B8A8_UNorm = 39,
        R32G32_SFloat = 53, R32G32B32A32_SFloat = 59,
        RGBA_DXT1_SRGB = 96, RGBA_DXT1_UNorm = 97,
        RGBA_DXT5_SRGB = 100, RGBA_DXT5_UNorm = 101,
        R_BC4_UNorm = 102, RG_BC5_UNorm = 104,
        RGB_BC6H_UFloat = 107,
        RGBA_BC7_SRGB = 109, RGBA_BC7_UNorm = 110,
        RGBA_ASTC4X4_SRGB = 115, RGBA_ASTC4X4_UNorm = 116,
        RGBA_ASTC5X5_SRGB = 117, RGBA_ASTC5X5_UNorm = 118,
    }

    public static class GraphicsFormatUtility
    {
        public static bool IsSRGBFormat(GraphicsFormat f) =>
            f == GraphicsFormat.R8G8B8A8_SRGB || f == GraphicsFormat.RGBA_DXT1_SRGB ||
            f == GraphicsFormat.RGBA_DXT5_SRGB || f == GraphicsFormat.RGBA_BC7_SRGB ||
            f == GraphicsFormat.RGBA_ASTC4X4_SRGB || f == GraphicsFormat.RGBA_ASTC5X5_SRGB;

        public static bool IsUNormFormat(GraphicsFormat f) =>
            f == GraphicsFormat.R8G8B8A8_UNorm || f == GraphicsFormat.RGBA_DXT1_UNorm ||
            f == GraphicsFormat.RGBA_DXT5_UNorm || f == GraphicsFormat.R_BC4_UNorm ||
            f == GraphicsFormat.RG_BC5_UNorm || f == GraphicsFormat.RGBA_BC7_UNorm ||
            f == GraphicsFormat.RGBA_ASTC4X4_UNorm || f == GraphicsFormat.RGBA_ASTC5X5_UNorm;

        public static bool IsCompressedFormat(GraphicsFormat f) =>
            f == GraphicsFormat.RGBA_DXT1_SRGB || f == GraphicsFormat.RGBA_DXT1_UNorm ||
            f == GraphicsFormat.RGBA_DXT5_SRGB || f == GraphicsFormat.RGBA_DXT5_UNorm ||
            f == GraphicsFormat.R_BC4_UNorm || f == GraphicsFormat.RG_BC5_UNorm ||
            f == GraphicsFormat.RGB_BC6H_UFloat || f == GraphicsFormat.RGBA_BC7_SRGB ||
            f == GraphicsFormat.RGBA_BC7_UNorm || f == GraphicsFormat.RGBA_ASTC4X4_SRGB ||
            f == GraphicsFormat.RGBA_ASTC4X4_UNorm || f == GraphicsFormat.RGBA_ASTC5X5_SRGB ||
            f == GraphicsFormat.RGBA_ASTC5X5_UNorm;

        public static bool IsCrunchFormat(TextureFormat f) =>
            f == TextureFormat.DXT1Crunched || f == TextureFormat.DXT5Crunched ||
            f == TextureFormat.ETC_RGB4Crunched || f == TextureFormat.ETC2_RGBA8Crunched;

        public static bool IsASTCFormat(GraphicsFormat f) =>
            f == GraphicsFormat.RGBA_ASTC4X4_SRGB || f == GraphicsFormat.RGBA_ASTC4X4_UNorm ||
            f == GraphicsFormat.RGBA_ASTC5X5_SRGB || f == GraphicsFormat.RGBA_ASTC5X5_UNorm;

        public static GraphicsFormat GetGraphicsFormat(TextureFormat f, bool isSRGB) => f switch
        {
            TextureFormat.DXT1 or TextureFormat.DXT1Crunched => isSRGB ? GraphicsFormat.RGBA_DXT1_SRGB : GraphicsFormat.RGBA_DXT1_UNorm,
            TextureFormat.DXT5 or TextureFormat.DXT5Crunched => isSRGB ? GraphicsFormat.RGBA_DXT5_SRGB : GraphicsFormat.RGBA_DXT5_UNorm,
            TextureFormat.BC4 => GraphicsFormat.R_BC4_UNorm,
            TextureFormat.BC5 => GraphicsFormat.RG_BC5_UNorm,
            TextureFormat.BC6H => GraphicsFormat.RGB_BC6H_UFloat,
            TextureFormat.BC7 => isSRGB ? GraphicsFormat.RGBA_BC7_SRGB : GraphicsFormat.RGBA_BC7_UNorm,
            TextureFormat.ASTC_4x4 => isSRGB ? GraphicsFormat.RGBA_ASTC4X4_SRGB : GraphicsFormat.RGBA_ASTC4X4_UNorm,
            TextureFormat.ASTC_5x5 => isSRGB ? GraphicsFormat.RGBA_ASTC5X5_SRGB : GraphicsFormat.RGBA_ASTC5X5_UNorm,
            _ => isSRGB ? GraphicsFormat.R8G8B8A8_SRGB : GraphicsFormat.R8G8B8A8_UNorm,
        };

        public static uint GetBlockSize(GraphicsFormat f) => f switch
        {
            GraphicsFormat.RGBA_DXT1_SRGB or GraphicsFormat.RGBA_DXT1_UNorm or GraphicsFormat.R_BC4_UNorm => 8,
            GraphicsFormat.RGBA_DXT5_SRGB or GraphicsFormat.RGBA_DXT5_UNorm or GraphicsFormat.RG_BC5_UNorm or
            GraphicsFormat.RGB_BC6H_UFloat or GraphicsFormat.RGBA_BC7_SRGB or GraphicsFormat.RGBA_BC7_UNorm or
            GraphicsFormat.RGBA_ASTC4X4_SRGB or GraphicsFormat.RGBA_ASTC4X4_UNorm or
            GraphicsFormat.RGBA_ASTC5X5_SRGB or GraphicsFormat.RGBA_ASTC5X5_UNorm => 16,
            _ => 4,
        };

        public static uint GetBlockWidth(GraphicsFormat f) => f switch
        {
            GraphicsFormat.RGBA_ASTC5X5_SRGB or GraphicsFormat.RGBA_ASTC5X5_UNorm => 5,
            _ => IsCompressedFormat(f) ? 4u : 1u,
        };

        public static uint GetBlockHeight(GraphicsFormat f) => GetBlockWidth(f);
    }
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
