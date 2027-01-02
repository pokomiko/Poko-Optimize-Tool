using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using VRC.SDKBase.Editor;
using VRC.SDKBase.Editor.BuildPipeline;

namespace PokoOptimizedTool
{
    /// <summary>
    /// The size of the avatar file. VRChat does not take one that is too large, and that is only noticed at the end of an upload.
    /// The real numbers come from the file of the last build, before the first one there is only an estimate.
    /// </summary>
    [Serializable]
    internal sealed class PokoSize
    {
        /// <summary>The object it was built from, because two avatars can have the same name.</summary>
        public string Id;
        public string Date;
        /// <summary>In bytes. Unpacked is 0 when it could not be read.</summary>
        public long Download, Unpacked;

        static string PathOf(string avatar, bool mobile) => PokoInfo.Library + "/" + PokoPreview.Safe(avatar) + (mobile ? ".quest" : ".pc") + ".size.json";
        internal static string IdOf(GameObject avatar) => GlobalObjectId.GetGlobalObjectIdSlow(avatar).ToString();

        /// <summary>False when something was stored for another avatar. One that was not saved in its scene yet has no number, and then only the name counts.</summary>
        internal static bool IsOf(string id, GameObject avatar)
        {
            bool Known(GlobalObjectId x) => x.targetObjectId != 0;
            if (string.IsNullOrEmpty(id) || !GlobalObjectId.TryParse(id, out var stored) || !Known(stored)) return true;
            var own = GlobalObjectId.GetGlobalObjectIdSlow(avatar);
            return !Known(own) || own.Equals(stored);
        }

        /// <summary>The last build of this avatar for this platform, or null.</summary>
        public static PokoSize Of(GameObject avatar, bool mobile)
        {
            var file = PathOf(avatar.name, mobile);
            if (!File.Exists(file)) return null;
            try
            {
                var size = JsonUtility.FromJson<PokoSize>(File.ReadAllText(file));
                return size != null && size.Download > 0 && size.Id == IdOf(avatar) ? size : null;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException) { return null; }
        }

        public static void Remember(GameObject avatar, string bundle, bool mobile)
        {
            if (!avatar || string.IsNullOrEmpty(bundle) || !File.Exists(bundle)) return;
            var size = new PokoSize { Id = IdOf(avatar), Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Download = new FileInfo(bundle).Length, Unpacked = PokoBundle.Unpacked(bundle) };
            Directory.CreateDirectory(PokoInfo.Library);
            File.WriteAllText(PathOf(avatar.name, mobile), JsonUtility.ToJson(size, true), new UTF8Encoding(false));
        }

        /// <summary>The most that VRChat takes, in bytes. The numbers come from the installed SDK.</summary>
        public static long Most(bool mobile, bool unpacked)
        {
            try { return Limit(mobile, unpacked); }
            catch (Exception e) when (e is MissingMemberException || e is TypeLoadException) { return (mobile ? unpacked ? 40L : 10L : unpacked ? 500L : 200L) << 20; }
        }

        // on its own, so that an SDK without this method can be caught above
        static long Limit(bool mobile, bool unpacked) => VRC.ValidationHelpers.GetAssetBundleSizeLimit(VRC.ContentType.Avatar, mobile, !unpacked);

        // ---------------------------------------------------------------- estimate, see PokoParts

        static Func<Texture, long> _stored;

        /// <summary>What a texture needs in a file. With Crunch that is much less than on the graphics card.</summary>
        public static long Stored(Texture t)
        {
            if (_stored == null)
            {
                var m = typeof(Editor).Assembly.GetType("UnityEditor.TextureUtil")?.GetMethod("GetStorageMemorySizeLong", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(Texture) }, null);
                _stored = m != null && m.ReturnType == typeof(long) ? (Func<Texture, long>)Delegate.CreateDelegate(typeof(Func<Texture, long>), m) : PokoPixels.Bytes;
            }
            return _stored(t);
        }

        /// <summary>
        /// What is left of a mesh or texture in the download. Measured with real avatar files and with textures in every format.
        /// It depends on the picture, so one texture can be far off, but together they come close.
        /// </summary>
        public static long Packed(UnityEngine.Object o, long stored)
        {
            var part = .33;
            if (o is Texture)
            {
                part = .36;
                var format = o is Texture2D t ? t.format : TextureFormat.DXT5;
                // Crunch is already packed, so there is nothing left to save. Formats with few bits per pixel leave less than others
                if (GraphicsFormatUtility.IsCrunchFormat(format)) part = .95;
                else if (GraphicsFormatUtility.GetGraphicsFormat(format, true) is var g && GraphicsFormatUtility.IsASTCFormat(g)) part = GraphicsFormatUtility.GetBlockWidth(g) > 4 ? .6 : .38;
            }
            return (long)(stored * part);
        }

        public static long Stored(Mesh m)
        {
            long bytes = m.bindposes.Length * 68L;
            for (var i = 0; i < m.vertexBufferCount; i++) bytes += (long)m.vertexCount * m.GetVertexBufferStride(i);
            for (var i = 0; i < m.subMeshCount; i++) bytes += (long)m.GetIndexCount(i) * (m.indexFormat == IndexFormat.UInt16 ? 2 : 4);
            return bytes + MovedVertices(m) * 40L;
        }

        /// <summary>
        /// Only the vertices that a shape moves are stored, each with position, normal, tangent and number.
        /// The list could be read faster with a SerializedObject, but for some meshes that alone makes Unity think the file was changed.
        /// </summary>
        internal static long MovedVertices(Mesh m)
        {
            if (m.blendShapeCount == 0) return 0;
            var key = (m.GetInstanceID(), m.vertexCount, m.blendShapeCount, EditorUtility.GetDirtyCount(m));
            if (Moved.TryGetValue(key, out var known)) return known;
            Vector3[] p = new Vector3[m.vertexCount], n = new Vector3[m.vertexCount], t = new Vector3[m.vertexCount];
            long moved = 0;
            for (var s = 0; s < m.blendShapeCount; s++)
                for (var f = 0; f < m.GetBlendShapeFrameCount(s); f++)
                {
                    m.GetBlendShapeFrameVertices(s, f, p, n, t);
                    Parallel.For(0, (p.Length + Pack - 1) / Pack, k =>
                    {
                        var some = 0;
                        for (int i = k * Pack, end = Math.Min(p.Length, i + Pack); i < end; i++) if (Moves(p[i]) || Moves(n[i]) || Moves(t[i])) some++;
                        Interlocked.Add(ref moved, some);
                    });
                }
            return Moved[key] = moved;
        }
        /// <summary>Kept until Unity loads the scripts again, because the panel counts anew whenever anything on the avatar changes.</summary>
        static readonly Dictionary<(int mesh, int vertices, int shapes, int changes), long> Moved = new Dictionary<(int, int, int, int), long>();

        const int Pack = 8192;
        static bool Moves(Vector3 v) => v.x != 0 || v.y != 0 || v.z != 0;
    }

    /// <summary>Reads how large an asset bundle is without its compression. That stands in its list of blocks, so nothing has to be unpacked.</summary>
    internal static class PokoBundle
    {
        /// <summary>0 when the file has a form that is not known here.</summary>
        public static long Unpacked(string file)
        {
            try
            {
                using (var stream = File.OpenRead(file))
                using (var reader = new BinaryReader(stream))
                {
                    if (Word(reader) != "UnityFS") return 0;
                    var version = (int)Big(reader, 4);
                    Word(reader); Word(reader);
                    var size = Big(reader, 8);
                    int packed = (int)Big(reader, 4), plain = (int)Big(reader, 4), flags = (int)Big(reader, 4);
                    if (packed <= 0 || plain <= 0 || packed > stream.Length || plain > 1 << 26) return 0;
                    if ((flags & 0x80) != 0) stream.Position = size - packed;
                    else if (version >= 7) stream.Position = (stream.Position + 15) / 16 * 16;
                    var list = reader.ReadBytes(packed);
                    var kind = flags & 63;
                    if (kind == 2 || kind == 3) list = Lz4(list, plain); else if (kind != 0) return 0;
                    using (var blocks = new BinaryReader(new MemoryStream(list)))
                    {
                        blocks.BaseStream.Position = 16;
                        long total = 0;
                        for (var n = Big(blocks, 4); n > 0; n--) { total += Big(blocks, 4); blocks.BaseStream.Position += 6; }
                        return total;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is IndexOutOfRangeException || e is ArgumentException || e is UnauthorizedAccessException) { return 0; }
        }

        static string Word(BinaryReader r)
        {
            var s = new StringBuilder();
            for (var b = r.ReadByte(); b != 0 && s.Length < 64; b = r.ReadByte()) s.Append((char)b);
            return s.ToString();
        }

        static long Big(BinaryReader r, int bytes)
        {
            long v = 0;
            for (var i = 0; i < bytes; i++) v = v << 8 | r.ReadByte();
            return v;
        }

        static byte[] Lz4(byte[] from, int size)
        {
            var to = new byte[size];
            int i = 0, o = 0;
            int Length(int l) { if (l == 15) { byte b; do { b = from[i++]; l += b; } while (b == 255); } return l; }
            while (i < from.Length)
            {
                var token = from[i++];
                var plain = Length(token >> 4);
                Buffer.BlockCopy(from, i, to, o, plain);
                i += plain; o += plain;
                if (i >= from.Length) break;
                var back = from[i] | from[i + 1] << 8;
                i += 2;
                for (var n = Length(token & 15) + 4; n > 0; n--, o++) to[o] = to[o - back];
            }
            return to;
        }
    }

    /// <summary>Notes the size of every avatar the VRChat SDK builds, with and without optimizing. Nothing in here may ever stop a build.</summary>
    internal sealed class PokoSizeWatch : IVRCSDKBuildRequestedCallback
    {
        static GameObject _avatar;

        public int callbackOrder => 0;

        public bool OnBuildRequested(VRCSDKRequestedBuildType type)
        {
            _avatar = null;
            if (type != VRCSDKRequestedBuildType.Avatar || !VRCSdkControlPanel.window) return true;
            try
            {
                // looked up for every build, because the SDK makes a new builder whenever its window is opened
                if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkBuilderApi>(out var builder)) return true;
                builder.OnSdkBuildStart -= Started; builder.OnSdkBuildStart += Started;
                builder.OnSdkBuildSuccess -= Built; builder.OnSdkBuildSuccess += Built;
            }
            catch (Exception e) { Debug.LogWarning($"[{PokoInfo.Title}] {e.Message}"); }
            return true;
        }

        static void Started(object sender, object avatar) => _avatar = avatar as GameObject;

        static void Built(object sender, string bundle)
        {
            try { PokoSize.Remember(_avatar, bundle, PokoGauge.Mobile); }
            catch (Exception e) { Debug.LogWarning($"[{PokoInfo.Title}] {e.Message}"); }
            _avatar = null;
        }
    }
}
