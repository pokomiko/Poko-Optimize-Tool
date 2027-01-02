// Real value types of Unity (vectors, matrices, colors, hashes, curves, native arrays, texture formats).
// Shared by Tests~/Offline and Tests~/Functional, so both calculate with the same numbers.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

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
        public static Vector2 Scale(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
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
        public static Vector2Int Min(Vector2Int a, Vector2Int b) => new Vector2Int(Math.Min(a.x, b.x), Math.Min(a.y, b.y));
        public static Vector2Int Max(Vector2Int a, Vector2Int b) => new Vector2Int(Math.Max(a.x, b.x), Math.Max(a.y, b.y));
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y);
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new Vector2Int(a.x - b.x, a.y - b.y);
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
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(float d, Vector3 a) => a * d;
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
        public string ToString(string format) => "(" + string.Join(", ", new[] { x, y, z }.Select(v => v.ToString(format, CultureInfo.InvariantCulture))) + ")";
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
        public Vector4(float x, float y) { this.x = x; this.y = y; z = w = 0; }
        public float this[int i]
        {
            get => i == 0 ? x : i == 1 ? y : i == 2 ? z : i == 3 ? w : throw new IndexOutOfRangeException();
            set { if (i == 0) x = value; else if (i == 1) y = value; else if (i == 2) z = value; else if (i == 3) w = value; else throw new IndexOutOfRangeException(); }
        }
        public static Vector4 Scale(Vector4 a, Vector4 b) => new Vector4(a.x * b.x, a.y * b.y, a.z * b.z, a.w * b.w);
        public static implicit operator Vector4(Vector2 v) => new Vector4(v.x, v.y, 0, 0);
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
        public string ToString(string format) => "(" + string.Join(", ", new[] { x, y, z, w }.Select(v => v.ToString(format, CultureInfo.InvariantCulture))) + ")";
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion LookRotation(Vector3 forward, Vector3 upwards)
        {
            // first up or down, then around the upright axis, which is the same as long as that one is given
            if (upwards != Vector3.up) throw new NotSupportedException();
            var f = forward.normalized;
            return Euler((float)(-Math.Asin(f.y) * 180 / Math.PI), (float)(Math.Atan2(f.x, f.z) * 180 / Math.PI), 0);
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 p) => Matrix4x4.TRS(Vector3.zero, q, Vector3.one).MultiplyVector(p);
        public static bool operator ==(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w > .999999f;
        public static bool operator !=(Quaternion a, Quaternion b) => !(a == b);
        public override bool Equals(object o) => o is Quaternion q && x == q.x && y == q.y && z == q.z && w == q.w;
        public override int GetHashCode() => (x, y, z, w).GetHashCode();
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
        public Vector4 GetColumn(int i) => new Vector4(this[0, i], this[1, i], this[2, i], this[3, i]);
        public float this[int index] { get => this[index % 4, index / 4]; set => this[index % 4, index / 4] = value; }
        /// <summary>A mirrored matrix gets a negative width, like in Unity.</summary>
        public Vector3 lossyScale => new Vector3(((Vector3)GetColumn(0)).magnitude * (determinant < 0 ? -1 : 1), ((Vector3)GetColumn(1)).magnitude, ((Vector3)GetColumn(2)).magnitude);
        public Quaternion rotation
        {
            get
            {
                var s = lossyScale; double a = m00 / s.x, b = m11 / s.y, c = m22 / s.z;
                double x = Math.Sqrt(Math.Max(0, 1 + a - b - c)) / 2, y = Math.Sqrt(Math.Max(0, 1 - a + b - c)) / 2, z = Math.Sqrt(Math.Max(0, 1 - a - b + c)) / 2, w = Math.Sqrt(Math.Max(0, 1 + a + b + c)) / 2;
                double yz = m21 / s.y, zy = m12 / s.z, xz = m02 / s.z, zx = m20 / s.x, yx = m10 / s.x, xy = m01 / s.y;
                if (w < .001) throw new NotSupportedException("half a turn");
                return new Quaternion((float)(yz < zy ? -x : x), (float)(xz < zx ? -y : y), (float)(yx < xy ? -z : z), (float)w);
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
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color gray => new Color(.5f, .5f, .5f, 1);
        public Color gamma => new Color(Mathf.LinearToGammaSpace(r), Mathf.LinearToGammaSpace(g), Mathf.LinearToGammaSpace(b), a);
        public static bool operator ==(Color a, Color b) => (Vector4)a == (Vector4)b;
        public static bool operator !=(Color a, Color b) => !(a == b);
        public override bool Equals(object o) => o is Color c && r == c.r && g == c.g && b == c.b && a == c.a;
        public override int GetHashCode() => (r, g, b, a).GetHashCode();
        public static implicit operator Color32(Color c) => new Color32(Byte(c.r), Byte(c.g), Byte(c.b), Byte(c.a));
        static byte Byte(float v) => (byte)Mathf.Round(Mathf.Clamp01(v) * 255);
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

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public static Rect zero => default;
        public float xMin => x;
        public float xMax => x + width;
        public float yMin => y;
        public float yMax => y + height;
        public Vector2 position { get => new Vector2(x, y); set { x = value.x; y = value.y; } }
        public Vector2 center => new Vector2(x + width / 2, y + height / 2);
        public bool Contains(Vector2 p) => p.x >= xMin && p.x < xMax && p.y >= yMin && p.y < yMax;
    }
    public struct Bounds
    {
        public Vector3 center, size;
        public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; }
        public Vector3 extents => size / 2;
        public Vector3 min => center - extents;
        public Vector3 max => center + extents;
        public void Encapsulate(Vector3 p) { Vector3 a = Vector3.Min(min, p), b = Vector3.Max(max, p); center = (a + b) / 2; size = b - a; }
        public void Encapsulate(Bounds b) { Encapsulate(b.min); Encapsulate(b.max); }
    }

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
        public Keyframe(float time, float value, float inTangent, float outTangent) : this(time, value) { this.inTangent = inTangent; this.outTangent = outTangent; }
    }

    public class AnimationCurve
    {
        public Keyframe[] keys { get; set; } = Array.Empty<Keyframe>();
        public int length => keys?.Length ?? 0;
        public AnimationCurve() { }
        public AnimationCurve(params Keyframe[] keys) { this.keys = keys ?? Array.Empty<Keyframe>(); }
        public WrapMode preWrapMode { get; set; } = WrapMode.ClampForever;
        public WrapMode postWrapMode { get; set; } = WrapMode.ClampForever;
        /// <summary>The cubic between two keys. Weighted tangents and repeating curves are not needed here.</summary>
        public float Evaluate(float time)
        {
            if (length == 0) return 0;
            if (keys.Any(k => k.weightedMode != WeightedMode.None) || preWrapMode != WrapMode.ClampForever || postWrapMode != WrapMode.ClampForever) throw new NotSupportedException();
            if (time <= keys[0].time) return keys[0].value;
            var i = Array.FindIndex(keys, k => k.time > time);
            if (i < 0) return keys[length - 1].value;
            Keyframe a = keys[i - 1], b = keys[i];
            if (float.IsInfinity(a.outTangent) || float.IsInfinity(b.inTangent)) return a.value;
            float d = b.time - a.time, t = (time - a.time) / d, t2 = t * t, t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * a.value + (t3 - 2 * t2 + t) * d * a.outTangent + (3 * t2 - 2 * t3) * b.value + (t3 - t2) * d * b.inTangent;
        }
    }

    public static class Mathf
    {
        public const float Deg2Rad = 0.0174532924f;
        public const float PI = 3.14159274f;
        public const float Rad2Deg = 57.29578f;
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
        public static float Tan(float f) => (float)Math.Tan(f);
        public static bool Approximately(float a, float b) => Math.Abs(b - a) < Math.Max(1E-06f * Math.Max(Math.Abs(a), Math.Abs(b)), 1.17549435E-38f * 8);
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
}

namespace UnityEngine.Experimental.Rendering
{
    public enum GraphicsFormat
    {
        None = 0, R8_UNorm = 1, R8G8B8A8_SRGB = 37, R8G8B8A8_UNorm = 39,
        R32_SFloat = 49, R32G32_SFloat = 53, R16G16B16A16_SFloat = 57, R32G32B32A32_SFloat = 59,
        RGBA_DXT1_SRGB = 96, RGBA_DXT1_UNorm = 97,
        RGBA_DXT5_SRGB = 100, RGBA_DXT5_UNorm = 101,
        R_BC4_UNorm = 102, RG_BC5_UNorm = 104,
        RGB_BC6H_UFloat = 107,
        RGBA_BC7_SRGB = 109, RGBA_BC7_UNorm = 110,
        RGB_ETC_UNorm = 111, RGB_ETC2_SRGB = 112, RGBA_ETC2_SRGB = 113, RGBA_ETC2_UNorm = 114,
        RGBA_ASTC4X4_SRGB = 115, RGBA_ASTC4X4_UNorm = 116,
        RGBA_ASTC5X5_SRGB = 117, RGBA_ASTC5X5_UNorm = 118,
        RGBA_ASTC6X6_SRGB = 119, RGBA_ASTC6X6_UNorm = 120,
        RGBA_ASTC8X8_SRGB = 121, RGBA_ASTC8X8_UNorm = 122,
        RGBA_ASTC10X10_SRGB = 123, RGBA_ASTC10X10_UNorm = 124,
        RGBA_ASTC12X12_SRGB = 125, RGBA_ASTC12X12_UNorm = 126,
    }

    public static class GraphicsFormatUtility
    {
        /// <summary>Bytes and side of one block of every compressed format.</summary>
        static (uint bytes, uint side) Block(GraphicsFormat f)
        {
            if (f == GraphicsFormat.RGBA_DXT1_SRGB || f == GraphicsFormat.RGBA_DXT1_UNorm || f == GraphicsFormat.R_BC4_UNorm || f == GraphicsFormat.RGB_ETC_UNorm || f == GraphicsFormat.RGB_ETC2_SRGB) return (8, 4);
            if (f >= GraphicsFormat.RGBA_ASTC12X12_SRGB) return (16, 12);
            if (f >= GraphicsFormat.RGBA_ASTC10X10_SRGB) return (16, 10);
            if (f >= GraphicsFormat.RGBA_ASTC8X8_SRGB) return (16, 8);
            if (f >= GraphicsFormat.RGBA_ASTC6X6_SRGB) return (16, 6);
            if (f >= GraphicsFormat.RGBA_ASTC5X5_SRGB) return (16, 5);
            return f >= GraphicsFormat.RGBA_DXT5_SRGB ? (16u, 4u) : (0u, 1u);
        }

        public static bool IsSRGBFormat(GraphicsFormat f) => f.ToString().EndsWith("_SRGB", StringComparison.Ordinal);
        public static bool IsUNormFormat(GraphicsFormat f) => f.ToString().EndsWith("_UNorm", StringComparison.Ordinal);
        public static bool IsCompressedFormat(GraphicsFormat f) => Block(f).bytes > 0;
        public static bool IsASTCFormat(GraphicsFormat f) => f >= GraphicsFormat.RGBA_ASTC4X4_SRGB;

        public static bool IsCrunchFormat(TextureFormat f) =>
            f == TextureFormat.DXT1Crunched || f == TextureFormat.DXT5Crunched ||
            f == TextureFormat.ETC_RGB4Crunched || f == TextureFormat.ETC2_RGBA8Crunched;

        public static GraphicsFormat GetGraphicsFormat(TextureFormat f, bool isSRGB) => f switch
        {
            TextureFormat.DXT1 or TextureFormat.DXT1Crunched => isSRGB ? GraphicsFormat.RGBA_DXT1_SRGB : GraphicsFormat.RGBA_DXT1_UNorm,
            TextureFormat.DXT5 or TextureFormat.DXT5Crunched => isSRGB ? GraphicsFormat.RGBA_DXT5_SRGB : GraphicsFormat.RGBA_DXT5_UNorm,
            TextureFormat.BC4 => GraphicsFormat.R_BC4_UNorm,
            TextureFormat.BC5 => GraphicsFormat.RG_BC5_UNorm,
            TextureFormat.BC6H => GraphicsFormat.RGB_BC6H_UFloat,
            TextureFormat.BC7 => isSRGB ? GraphicsFormat.RGBA_BC7_SRGB : GraphicsFormat.RGBA_BC7_UNorm,
            TextureFormat.ETC_RGB4 or TextureFormat.ETC_RGB4Crunched => isSRGB ? GraphicsFormat.RGB_ETC2_SRGB : GraphicsFormat.RGB_ETC_UNorm,
            TextureFormat.ETC2_RGBA8 or TextureFormat.ETC2_RGBA8Crunched => isSRGB ? GraphicsFormat.RGBA_ETC2_SRGB : GraphicsFormat.RGBA_ETC2_UNorm,
            TextureFormat.ASTC_4x4 => isSRGB ? GraphicsFormat.RGBA_ASTC4X4_SRGB : GraphicsFormat.RGBA_ASTC4X4_UNorm,
            TextureFormat.ASTC_5x5 => isSRGB ? GraphicsFormat.RGBA_ASTC5X5_SRGB : GraphicsFormat.RGBA_ASTC5X5_UNorm,
            TextureFormat.ASTC_6x6 => isSRGB ? GraphicsFormat.RGBA_ASTC6X6_SRGB : GraphicsFormat.RGBA_ASTC6X6_UNorm,
            TextureFormat.ASTC_8x8 => isSRGB ? GraphicsFormat.RGBA_ASTC8X8_SRGB : GraphicsFormat.RGBA_ASTC8X8_UNorm,
            TextureFormat.ASTC_10x10 => isSRGB ? GraphicsFormat.RGBA_ASTC10X10_SRGB : GraphicsFormat.RGBA_ASTC10X10_UNorm,
            TextureFormat.ASTC_12x12 => isSRGB ? GraphicsFormat.RGBA_ASTC12X12_SRGB : GraphicsFormat.RGBA_ASTC12X12_UNorm,
            TextureFormat.RFloat => GraphicsFormat.R32_SFloat,
            TextureFormat.RGFloat => GraphicsFormat.R32G32_SFloat,
            TextureFormat.RGBAFloat => GraphicsFormat.R32G32B32A32_SFloat,
            _ => isSRGB ? GraphicsFormat.R8G8B8A8_SRGB : GraphicsFormat.R8G8B8A8_UNorm,
        };

        public static uint GetBlockSize(GraphicsFormat f)
        {
            var b = Block(f).bytes;
            return b > 0 ? b : f == GraphicsFormat.R8_UNorm ? 1 : f == GraphicsFormat.R32G32_SFloat || f == GraphicsFormat.R16G16B16A16_SFloat ? 8 : f == GraphicsFormat.R32G32B32A32_SFloat ? 16u : 4u;
        }
        public static uint GetBlockWidth(GraphicsFormat f) => Block(f).side;
        public static uint GetBlockHeight(GraphicsFormat f) => Block(f).side;
    }
}
