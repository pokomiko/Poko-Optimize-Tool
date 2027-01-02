// The editor side of the in-memory Unity: serialized objects, animation curves and controllers, and files that only exist as a flag.
// See UnityRuntime.cs.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UnityEditor
{
    // ---------------------------------------------------------------- serialized objects

    /// <summary>One value of a serialized object. Like in Unity these are copies, so nothing changes before they are applied.</summary>
    internal sealed class PokoNode
    {
        public string Name = "";
        public Type Type;
        public object Value;
        public FieldInfo Field;
        /// <summary>A [SerializeReference] field that holds nothing, or a type that is not there any more.</summary>
        public bool Nothing;
        public PokoNode Parent;
        public int Index;
        public List<PokoNode> Kids = new List<PokoNode>();

        public bool IsList => Type.IsArray || Type.IsGenericType && Type.GetGenericTypeDefinition() == typeof(List<>);
        public Type Item => Type.IsArray ? Type.GetElementType() : Type.GetGenericArguments()[0];
        public bool IsSize => Parent != null && Parent.IsList && Index == 0;
        public string Path => Parent == null ? "" : Join(Parent.Path, IsSize ? "Array.size" : Parent.IsList ? "Array.data[" + (Index - 1) + "]" : Name);
        static string Join(string a, string b) => a.Length == 0 ? b : a + "." + b;

        static readonly Type[] Leaves = { typeof(bool), typeof(int), typeof(uint), typeof(byte), typeof(long), typeof(float), typeof(string), typeof(Vector2), typeof(Vector3), typeof(Vector4), typeof(Color), typeof(Quaternion), typeof(AnimationCurve), typeof(Bounds) };
        static bool IsLeaf(Type t) => t.IsEnum || Leaves.Contains(t) || typeof(Object).IsAssignableFrom(t);
        static bool IsStored(Type t) => IsLeaf(t) || t.IsArray || t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>) || !t.IsGenericType && !typeof(Type).IsAssignableFrom(t) && (t.IsClass || t.IsValueType);

        public void Set(object value)
        {
            Kids.Clear();
            Value = null;
            // such a field can hold any class that fits
            if (Type.IsDefined(typeof(ManagedAttribute), false))
            {
                Nothing = value == null;
                if (Nothing) return;
                Type = value.GetType();
            }
            if (typeof(Object).IsAssignableFrom(Type)) Value = value;
            else if (IsLeaf(Type)) Value = value ?? (Type == typeof(string) ? "" : Type == typeof(AnimationCurve) ? new AnimationCurve() : Activator.CreateInstance(Type));
            else if (IsList)
            {
                var all = value as IList;
                Add(new PokoNode { Name = "size", Type = typeof(int), Value = all?.Count ?? 0 });
                if (all != null) foreach (var x in all) Add(new PokoNode { Name = "data", Type = Item }).Set(x);
            }
            else
                foreach (var f in PokoFields.Of(Type))
                    // a component has the name of its object
                    if (IsStored(f.FieldType) && !(f.Name == "m_Name" && typeof(Component).IsAssignableFrom(Type))) Add(new PokoNode { Name = f.Name, Type = f.FieldType, Field = f }).Set(value == null ? null : f.GetValue(value));
        }

        /// <summary>The fields of the object itself, which is not a value but what <see cref="Write"/> goes to.</summary>
        public static PokoNode Of(Object o)
        {
            var root = new PokoNode { Type = o.GetType() };
            foreach (var f in PokoFields.Of(root.Type))
                if (IsStored(f.FieldType) && !(f.Name == "m_Name" && o is Component)) root.Add(new PokoNode { Name = f.Name, Type = f.FieldType, Field = f }).Set(PokoFields.Copy(f.GetValue(o)));
            return root;
        }

        PokoNode Add(PokoNode n) { n.Parent = this; n.Index = Kids.Count; Kids.Add(n); return n; }

        public object Get()
        {
            if (Nothing) return null;
            if (IsLeaf(Type)) return Value;
            if (IsList)
            {
                var all = Type.IsArray ? (IList)Array.CreateInstance(Item, Kids.Count - 1) : (IList)Activator.CreateInstance(Type);
                for (var i = 1; i < Kids.Count; i++) if (Type.IsArray) all[i - 1] = Kids[i].Get(); else all.Add(Kids[i].Get());
                return all;
            }
            var o = Activator.CreateInstance(Type);
            Write(o);
            return o;
        }

        public void Write(object target) { foreach (var k in Kids) k.Field.SetValue(target, k.Get()); }

        public void Resize(int size)
        {
            while (Kids.Count - 1 > size) Kids.RemoveAt(Kids.Count - 1);
            // Unity repeats the last one
            while (Kids.Count - 1 < size) Add(new PokoNode { Name = "data", Type = Item }).Set(Kids.Count > 1 ? PokoFields.Copy(Kids[Kids.Count - 1].Get()) : null);
            Kids[0].Value = size;
        }

        public void RemoveAt(int i)
        {
            Kids.RemoveAt(i + 1);
            for (var k = i + 1; k < Kids.Count; k++) Kids[k].Index = k;
            Kids[0].Value = Kids.Count - 1;
        }

        public PokoNode Find(string path)
        {
            var at = this;
            foreach (var part in path.Split('.'))
            {
                if (part == "Array" && at.IsList) continue;
                at = at.IsList && part.StartsWith("data[") ? at.Kids.ElementAtOrDefault(1 + int.Parse(part.Substring(5, part.Length - 6))) : at.Kids.Find(k => k.Name == part);
                if (at == null) return null;
            }
            return at;
        }
    }

    public sealed class SerializedObject : IDisposable
    {
        readonly Object _target;
        readonly PokoNode _root;
        internal bool Changed;
        public SerializedObject(Object obj) { if (!obj) throw new ArgumentException("Object at index 0 is null"); _target = obj; _root = PokoNode.Of(obj); }
        public SerializedProperty GetIterator() => new SerializedProperty(this, _root);
        public SerializedProperty FindProperty(string propertyPath) => _root.Find(propertyPath) is PokoNode n ? new SerializedProperty(this, n) : null;
        public bool ApplyModifiedProperties() => ApplyModifiedPropertiesWithoutUndo();
        public bool ApplyModifiedPropertiesWithoutUndo()
        {
            if (!Changed) return false;
            if (_target.Stored) throw new InvalidOperationException("A file of the project was changed: " + _target);
            _root.Write(_target);
            Changed = false;
            return true;
        }
        public void Update() => throw new NotSupportedException();
        public void Dispose() { }
    }

    /// <summary>Marks a class that a field holds with [SerializeReference] in the real component.</summary>
    public sealed class ManagedAttribute : Attribute { }

    public sealed class SerializedProperty : IDisposable
    {
        readonly SerializedObject _of;
        PokoNode _n;
        internal SerializedProperty(SerializedObject of, PokoNode n) { _of = of; _n = n; }

        public string name => _n.Name;
        public string propertyPath => _n.Path;
        public bool isArray => _n.IsList || _n.Type == typeof(string);
        public string arrayElementType => _n.IsList ? typeof(Object).IsAssignableFrom(_n.Item) ? "PPtr<$" + _n.Item.Name + ">" : _n.Item.Name : "char";
        public string managedReferenceFullTypename => _n.Nothing ? "" : "Assembly " + _n.Type.FullName;
        public SerializedPropertyType propertyType =>
            _n.IsSize ? SerializedPropertyType.ArraySize : _n.Type.IsDefined(typeof(ManagedAttribute), false) ? SerializedPropertyType.ManagedReference : typeof(Object).IsAssignableFrom(_n.Type) ? SerializedPropertyType.ObjectReference : _n.Type.IsEnum ? SerializedPropertyType.Enum : _n.Type == typeof(bool) ? SerializedPropertyType.Boolean
            : _n.Type == typeof(float) ? SerializedPropertyType.Float : _n.Type == typeof(string) ? SerializedPropertyType.String : _n.Type == typeof(AnimationCurve) ? SerializedPropertyType.AnimationCurve : _n.Type == typeof(Color) ? SerializedPropertyType.Color
            : _n.Type == typeof(Vector2) ? SerializedPropertyType.Vector2 : _n.Type == typeof(Vector3) ? SerializedPropertyType.Vector3 : _n.Type == typeof(Vector4) ? SerializedPropertyType.Vector4 : _n.Type == typeof(Quaternion) ? SerializedPropertyType.Quaternion
            : _n.Type == typeof(Bounds) ? SerializedPropertyType.Bounds : _n.Type.IsPrimitive ? SerializedPropertyType.Integer : SerializedPropertyType.Generic;

        T Get<T>() => _n.Value is T v ? v : throw new InvalidOperationException("type is not a supported value: " + propertyPath);
        void Set(object v) { Get<object>(); _n.Value = _n.Type.IsEnum ? Enum.ToObject(_n.Type, v) : Convert.ChangeType(v, _n.Type); _of.Changed = true; }
        void Need(bool ok) { if (!ok) throw new InvalidOperationException("type is not a supported value: " + propertyPath); }
        public int arraySize { get { Need(_n.IsList); return _n.Kids.Count - 1; } set { Need(_n.IsList); _n.Resize(value); _of.Changed = true; } }
        public bool boolValue { get => Get<bool>(); set => Set(value); }
        public int intValue { get => Convert.ToInt32(Get<object>()); set => Set(value); }
        public float floatValue { get => Get<float>(); set => Set(value); }
        public string stringValue { get => Get<string>(); set => Set(value); }
        public Vector3 vector3Value { get => Get<Vector3>(); set => Set(value); }
        public AnimationCurve animationCurveValue { get => (AnimationCurve)PokoFields.Copy(Get<AnimationCurve>()); set { Get<AnimationCurve>(); _n.Value = PokoFields.Copy(value); _of.Changed = true; } }
        public Object objectReferenceValue
        {
            get { Need(propertyType == SerializedPropertyType.ObjectReference); return _n.Value as Object; }
            // something of the wrong type becomes nothing, like in Unity
            set { Need(propertyType == SerializedPropertyType.ObjectReference); _n.Value = _n.Type.IsInstanceOfType(value) ? value : null; _of.Changed = true; }
        }
        public int objectReferenceInstanceIDValue => objectReferenceValue is Object o ? o.GetInstanceID() : 0;
        public object boxedValue { get => PokoFields.Copy(_n.Get()); set { _n.Set(PokoFields.Copy(value)); _of.Changed = true; } }

        public bool Next(bool enterChildren)
        {
            if (enterChildren && _n.Kids.Count > 0) { _n = _n.Kids[0]; return true; }
            for (var n = _n; n.Parent != null; n = n.Parent)
                if (n.Index + 1 < n.Parent.Kids.Count) { _n = n.Parent.Kids[n.Index + 1]; return true; }
            return false;
        }
        SerializedProperty At(PokoNode n) => n == null ? null : new SerializedProperty(_of, n);
        public SerializedProperty FindPropertyRelative(string relativePropertyPath) => At(_n.Find(relativePropertyPath));
        public SerializedProperty GetArrayElementAtIndex(int index) { Need(_n.IsList && index >= 0 && index < arraySize); return At(_n.Kids[index + 1]); }
        public void DeleteArrayElementAtIndex(int index) { Need(_n.IsList && index >= 0 && index < arraySize); _n.RemoveAt(index); _of.Changed = true; }
        public void Dispose() { }
    }

    // ---------------------------------------------------------------- animation curves

    public struct EditorCurveBinding
    {
        public string path;
        public Type type;
        public string propertyName;
        public bool isPPtrCurve;
        public static EditorCurveBinding FloatCurve(string inPath, Type inType, string inPropertyName) => new EditorCurveBinding { path = inPath, type = inType, propertyName = inPropertyName };
    }
    public struct ObjectReferenceKeyframe { public float time; public Object value; }

    public static class AnimationUtility
    {
        public enum TangentMode { Free = 0, Auto = 1, Linear = 2, Constant = 3, ClampedAuto = 4 }

        public static string CalculateTransformPath(Transform t, Transform root)
        {
            var path = "";
            for (; t && t != root; t = t.parent) path = path.Length == 0 ? t.name : t.name + "/" + path;
            return path;
        }

        static void Writable(AnimationClip clip) { if (clip.Stored) throw new InvalidOperationException("A file of the project was changed: " + clip); }
        static bool Is(AnimationClip.Curve c, EditorCurveBinding b) => c.path == b.path && c.attribute == b.propertyName && c.Kind == b.type;
        static bool Is(AnimationClip.Swap c, EditorCurveBinding b) => c.path == b.path && c.attribute == b.propertyName && c.Kind == b.type;
        public static EditorCurveBinding[] GetCurveBindings(AnimationClip clip) => clip.m_FloatCurves.Select(c => EditorCurveBinding.FloatCurve(c.path, c.Kind, c.attribute)).ToArray();
        public static AnimationCurve GetEditorCurve(AnimationClip clip, EditorCurveBinding binding) => (AnimationCurve)PokoFields.Copy(clip.m_FloatCurves.Find(c => Is(c, binding))?.curve);
        public static void SetEditorCurve(AnimationClip clip, EditorCurveBinding binding, AnimationCurve curve)
        {
            Writable(clip);
            clip.m_FloatCurves.RemoveAll(c => Is(c, binding));
            if (curve != null) clip.m_FloatCurves.Add(new AnimationClip.Curve { path = binding.path, attribute = binding.propertyName, Kind = binding.type, curve = (AnimationCurve)PokoFields.Copy(curve) });
        }
        public static void SetEditorCurves(AnimationClip clip, EditorCurveBinding[] bindings, AnimationCurve[] curves)
        {
            if (bindings.Length != curves.Length) throw new ArgumentException("bindings and curves array sizes do not match");
            for (var i = 0; i < bindings.Length; i++) SetEditorCurve(clip, bindings[i], curves[i]);
        }
        public static EditorCurveBinding[] GetObjectReferenceCurveBindings(AnimationClip clip) => clip.m_PPtrCurves.Select(c => new EditorCurveBinding { path = c.path, type = c.Kind, propertyName = c.attribute, isPPtrCurve = true }).ToArray();
        public static ObjectReferenceKeyframe[] GetObjectReferenceCurve(AnimationClip clip, EditorCurveBinding binding) => clip.m_PPtrCurves.Find(c => Is(c, binding))?.keys.ToArray();
        public static void SetObjectReferenceCurve(AnimationClip clip, EditorCurveBinding binding, ObjectReferenceKeyframe[] keyframes)
        {
            Writable(clip);
            clip.m_PPtrCurves.RemoveAll(c => Is(c, binding));
            if (keyframes != null) clip.m_PPtrCurves.Add(new AnimationClip.Swap { path = binding.path, attribute = binding.propertyName, Kind = binding.type, keys = keyframes.ToList() });
        }

        /// <summary>The first object with this whole path. When the first of two objects with one name has no such child, the second one is looked at as well (tried in Unity 2022.3.22f1).</summary>
        static Transform At(GameObject root, string path)
        {
            Transform Below(Transform t, string[] way, int at) => at == way.Length ? t : t.Cast<Transform>().Where(c => c.name == way[at]).Select(c => Below(c, way, at + 1)).FirstOrDefault(x => x);
            return Below(root.transform, path.Split('/').Where(p => p.Length > 0).ToArray(), 0);
        }
        public static Object GetAnimatedObject(GameObject root, EditorCurveBinding b) => !(At(root, b.path) is Transform t) ? null : b.type == typeof(GameObject) ? t.gameObject : (Object)t.GetComponent(b.type);

        public static bool GetFloatValue(GameObject root, EditorCurveBinding b, out float data)
        {
            data = 0;
            var o = GetAnimatedObject(root, b);
            if (!o) return false;
            var p = b.propertyName;
            if (p.StartsWith("blendShape."))
            {
                var s = o as SkinnedMeshRenderer;
                var i = s && s.sharedMesh ? s.sharedMesh.GetBlendShapeIndex(p.Substring(11)) : -1;
                if (i >= 0) data = s.GetBlendShapeWeight(i);
                return i >= 0;
            }
            if (p.StartsWith("material."))
            {
                // the whole mesh gets the value of its first material that has this setting
                var name = p.Substring(9); var part = name.Length > 2 && name[name.Length - 2] == '.' ? "rgbaxyzw".IndexOf(name[name.Length - 1]) % 4 : -1; if (part >= 0) name = name.Substring(0, name.Length - 2);
                var m = (o as Renderer)?.sharedMaterials.FirstOrDefault(x => x && x.HasProperty(name));
                if (m) data = part >= 0 ? m.GetVector(name)[part] : m.GetFloat(name);
                return m;
            }
            var axis = p.Length > 2 && p[p.Length - 2] == '.' ? "xyzw".IndexOf(p[p.Length - 1]) : -1;
            var n = PokoNode.Of(o).Find(axis < 0 ? p : p.Substring(0, p.Length - 2));
            if (n == null) return false;
            if (axis >= 0) { if (!(n.Value is Vector3 v)) return false; data = v[axis]; return true; }
            if (n.Value is bool on) data = on ? 1 : 0; else if (n.Value is float f) data = f; else return false;
            return true;
        }

        static void Slope(AnimationCurve curve, int i, TangentMode mode, int other, Action<Keyframe[], float> set)
        {
            if (mode != TangentMode.Linear) throw new NotSupportedException();
            var keys = curve.keys;
            if (other < 0 || other >= keys.Length) return;
            set(keys, (keys[other].value - keys[i].value) / (keys[other].time - keys[i].time));
            curve.keys = keys;
        }
        public static void SetKeyLeftTangentMode(AnimationCurve curve, int index, TangentMode mode) => Slope(curve, index, mode, index - 1, (k, s) => k[index].inTangent = s);
        public static void SetKeyRightTangentMode(AnimationCurve curve, int index, TangentMode mode) => Slope(curve, index, mode, index + 1, (k, s) => k[index].outTangent = s);
    }

    // ---------------------------------------------------------------- files and the editor itself

    public static class EditorUtility
    {
        public static bool IsPersistent(Object o) => o && o.Stored;
        public static void CopySerialized(Object source, Object dest)
        {
            if (source.GetType() != dest.GetType()) throw new ArgumentException("Source and Destination Types do not match");
            PokoFields.CopyAll(source, dest);
        }
        /// <summary>Everything that can be reached from these objects, with the children of game objects.</summary>
        public static Object[] CollectDependencies(Object[] roots)
        {
            var found = new HashSet<Object>();
            var todo = new Stack<Object>(roots);
            while (todo.Count > 0)
            {
                var o = todo.Pop();
                if (!o || !found.Add(o)) continue;
                if (o is GameObject g) { foreach (var c in g.Parts) todo.Push(c); foreach (Transform t in g.transform) todo.Push(t.gameObject); }
                else foreach (var r in PokoFields.References(o)) todo.Push(r);
            }
            return found.ToArray();
        }
        public static GameObject CreateGameObjectWithHideFlags(string name, HideFlags flags, params Type[] components)
        {
            var g = new GameObject(name) { hideFlags = flags };
            foreach (var c in components) g.AddComponent(c);
            return g;
        }
        public static void CompressTexture(Texture2D texture, TextureFormat format, TextureCompressionQuality quality) => texture.Compress(format);
        public static void DisplayProgressBar(string title, string info, float progress) { }
        public static void ClearProgressBar() { }
        /// <summary>What the user answers to every question, and the questions. Without an answer a question is an error.</summary>
        internal static bool? Answer;
        internal static readonly List<string> Asked = new List<string>();
        public static bool DisplayDialog(string title, string message, string ok, string cancel = null) { Asked.Add(message); return cancel == null || (Answer ?? throw new NotSupportedException("asks: " + message)); }
        public static int DisplayDialogComplex(string title, string message, string ok, string cancel, string alt) { Asked.Add(message); return (Answer ?? throw new NotSupportedException("asks: " + message)) ? 0 : 1; }
        /// <summary>Only finds what is in the scene.</summary>
        public static Object InstanceIDToObject(int instanceID) => UnityEngine.SceneManagement.SceneManager.Roots.Where(r => r).SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).FirstOrDefault(g => g.GetInstanceID() == instanceID);
        static readonly Dictionary<Object, int> Changes = new Dictionary<Object, int>();
        public static int GetDirtyCount(Object target) => Changes.TryGetValue(target, out var n) ? n : 0;
        public static void SetDirty(Object target) => Changes[target] = GetDirtyCount(target) + 1;
    }

    /// <summary>There are no files. Objects made for a test count as stored when <see cref="Object.Stored"/> is set.</summary>
    public static class AssetDatabase
    {
        public static string GetAssetPath(Object o) => !o || !o.Stored ? "" : Places.TryGetValue(o, out var file) ? file : "Assets/Test/" + o.GetInstanceID() + "_" + o.name + ".asset";
        /// <summary>The files of objects that were stored by <see cref="CreateAsset"/>.</summary>
        static readonly Dictionary<Object, string> Places = new Dictionary<Object, string>();
        internal static void Place(Object o, string path) { o.Stored = true; Places[o] = path; }
        public static string GUIDToAssetPath(string guid) => "";
        public static T LoadAssetAtPath<T>(string assetPath) where T : Object => null;
        public static Object LoadMainAssetAtPath(string assetPath) => null;
        /// <summary>What every file of the project uses. Without it the functions for files and folders throw; with it they work in the current folder.</summary>
        internal static Dictionary<string, string[]> Links;
        internal static readonly List<string> Deleted = new List<string>(), Trash = new List<string>();
        static T Files<T>(Func<T> f) => Links == null ? throw new NotSupportedException() : f();
        static bool Drop(string path, List<string> to)
        {
            if (!System.IO.Directory.Exists(path)) return false;
            System.IO.Directory.Delete(path, true); to.Add(path);
            // objects go together with their file
            foreach (var o in Places.Where(p => p.Value.StartsWith(path + "/")).Select(p => p.Key).ToArray()) { Places.Remove(o); Object.DestroyImmediate(o, true); }
            return true;
        }
        public static bool IsValidFolder(string path) => Files(() => System.IO.Directory.Exists(path));
        public static string[] GetSubFolders(string path) => Files(() => System.IO.Directory.GetDirectories(path).Select(d => d.Replace('\\', '/')).ToArray());
        public static string CreateFolder(string parentFolder, string newFolderName) => Files(() => { System.IO.Directory.CreateDirectory(parentFolder + "/" + newFolderName); return ""; });
        public static void CreateAsset(Object asset, string path) => Files(() => { System.IO.File.WriteAllText(path, ""); Place(asset, path); return true; });
        public static void AddObjectToAsset(Object objectToAdd, Object assetObject) => Place(objectToAdd, GetAssetPath(assetObject));
        /// <summary>The files that were written because something asked for it.</summary>
        internal static readonly List<Object> Saved = new List<Object>();
        public static void SaveAssetIfDirty(Object obj) => Saved.Add(obj);
        public static string GenerateUniqueAssetPath(string path)
        {
            var end = path.LastIndexOf('.');
            if (end < path.LastIndexOf('/')) end = path.Length;
            var free = path;
            for (var i = 1; Links != null && (System.IO.File.Exists(free) || System.IO.Directory.Exists(free)); i++) free = path.Substring(0, end) + " " + i + path.Substring(end);
            return free;
        }
        public static bool DeleteAsset(string path) => Files(() => Drop(path, Deleted));
        public static bool MoveAssetToTrash(string path) => Files(() => Drop(path, Trash));
        public static void ImportAsset(string path) { }
        public static string[] GetDependencies(string pathName, bool recursive) => Files(() => Links.TryGetValue(pathName, out var d) ? d : new string[0]);
        public static void StartAssetEditing() { }
        public static void StopAssetEditing() { }
        public static string[] FindAssets(string filter, string[] searchInFolders = null) => new string[0];
        public static void Refresh() { }
        public static Hash128 GetAssetDependencyHash(string path) => default;
        public static Texture GetCachedIcon(string path) => EditorGUIUtility.whiteTexture;
        public static bool TryGetGUIDAndLocalFileIdentifier(Object obj, out string guid, out long localId) { guid = ""; localId = 0; return false; }
    }

    public class AssetImporter : Object
    {
        /// <summary>The import settings that a test wrote, by path.</summary>
        internal static readonly Dictionary<string, AssetImporter> Written = new Dictionary<string, AssetImporter>();
        public static AssetImporter GetAtPath(string path) => Written.TryGetValue(path, out var i) ? i : null;
    }
    public sealed class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType { get; set; }
        public TextureImporterAlphaSource alphaSource { get; set; }
        public bool alphaIsTransparency { get; set; }
        public bool convertToNormalmap { get; set; }
        public bool mipMapsPreserveCoverage { get; set; }
        public bool fadeout { get; set; }
        /// <summary>Size of the image file.</summary>
        internal int Width, Height;
        public void GetSourceTextureWidthAndHeight(out int width, out int height) { width = Width; height = Height; }
    }

    public struct GlobalObjectId
    {
        /// <summary>Objects have no number before their scene is saved. And how often someone has asked.</summary>
        internal static bool Saved;
        internal static int Asked;
        public ulong targetObjectId { get; private set; }
        public static GlobalObjectId GetGlobalObjectIdSlow(Object targetObject) { Asked++; return new GlobalObjectId { targetObjectId = Saved ? (ulong)targetObject.GetInstanceID() : 0 }; }
        public static bool TryParse(string stringValue, out GlobalObjectId id) { var good = ulong.TryParse(stringValue, out var n); id = new GlobalObjectId { targetObjectId = n }; return good; }
        public override string ToString() => targetObjectId == 0 ? "" : targetObjectId.ToString();
    }

    public static class EditorApplication
    {
        public static bool isPlaying => false;
        public static bool isPlayingOrWillChangePlaymode { get; internal set; }
        /// <summary>Time that a test lets pass.</summary>
        internal static double Later;
        public static double timeSinceStartup => Environment.TickCount64 / 1000.0 + Later;
#pragma warning disable 67
        public static event Action update, hierarchyChanged, projectChanged, quitting;
        public static event Action<PlayModeStateChange> playModeStateChanged;
#pragma warning restore 67
        /// <summary>One update of the editor.</summary>
        internal static void Tick() => update?.Invoke();
        internal static void Change(PlayModeStateChange to) => playModeStateChanged?.Invoke(to);
        public static void QueuePlayerLoopUpdate() { }
        public static Action delayCall;
    }

    public static class EditorUserBuildSettings { public static BuildTarget activeBuildTarget { get; set; } = BuildTarget.StandaloneWindows64; }

    public static class EditorPrefs
    {
        public static bool HasKey(string key) => Kept.ContainsKey(key);
        public static int GetInt(string key, int defaultValue = 0) => Kept.TryGetValue(key, out var v) ? int.Parse(v) : defaultValue;
        public static void SetInt(string key, int value) => Kept[key] = value.ToString();
        internal static readonly Dictionary<string, string> Kept = new Dictionary<string, string>();
        public static string GetString(string key, string defaultValue = "") => Kept.TryGetValue(key, out var v) ? v : defaultValue;
        public static void SetString(string key, string value) => Kept[key] = value;
        public static bool GetBool(string key, bool defaultValue = false) => Kept.TryGetValue(key, out var v) ? v == "1" : defaultValue;
        public static void SetBool(string key, bool value) => Kept[key] = value ? "1" : "0";
    }

    public static class SessionState
    {
        static readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
        public static string GetString(string key, string defaultValue) => Texts.TryGetValue(key, out var v) ? v : defaultValue;
        public static void SetString(string key, string value) => Texts[key] = value;
        public static int GetInt(string key, int defaultValue) => Texts.TryGetValue(key, out var v) ? int.Parse(v) : defaultValue;
        public static void SetInt(string key, int value) => Texts[key] = value.ToString();
        public static void EraseInt(string key) => Texts.Remove(key);
        internal static void Clear() => Texts.Clear();
        public static bool GetBool(string key, bool defaultValue) => Texts.TryGetValue(key, out var v) ? v == "1" : defaultValue;
        public static void SetBool(string key, bool value) => Texts[key] = value ? "1" : "0";
    }
}

namespace UnityEditor
{
    public static class Undo
    {
        public delegate void UndoRedoCallback();
        public static UndoRedoCallback undoRedoPerformed;
        /// <summary>What one Undo would take away again.</summary>
        internal static readonly List<Object> Created = new List<Object>();
        public static void ClearUndo(Object identifier) => Created.Remove(identifier);
        public static void RegisterCreatedObjectUndo(Object objectToUndo, string name) => Created.Add(objectToUndo);
        public static void RecordObject(Object objectToUndo, string name) { }
        public static T AddComponent<T>(GameObject gameObject) where T : Component { var c = gameObject.AddComponent<T>(); Created.Add(c); return c; }
        public static void DestroyObjectImmediate(Object objectToUndo) => Object.DestroyImmediate(objectToUndo);
    }

    public sealed class SceneVisibilityManager
    {
        public static readonly SceneVisibilityManager instance = new SceneVisibilityManager();
        readonly HashSet<GameObject> _hidden = new HashSet<GameObject>();
        void Set(GameObject g, bool children, bool hide) { foreach (var t in children ? g.GetComponentsInChildren<Transform>(true) : new[] { g.transform }) if (hide) _hidden.Add(t.gameObject); else _hidden.Remove(t.gameObject); }
        public void Show(GameObject gameObject, bool includeDescendants) => Set(gameObject, includeDescendants, false);
        public void Hide(GameObject gameObject, bool includeDescendants) => Set(gameObject, includeDescendants, true);
        public bool IsHidden(GameObject gameObject, bool includeDescendants = false) => _hidden.Contains(gameObject);
    }

    /// <summary>No object of the tests is an instance of a prefab.</summary>
    public static class PrefabUtility
    {
        public static bool IsAnyPrefabInstanceRoot(GameObject instance) => false;
        public static bool IsPartOfAnyPrefab(Object componentOrGameObject) => false;
        public static void RecordPrefabInstancePropertyModifications(Object targetObject) { }
    }
}

namespace UnityEditor.Compilation
{
    public static class CompilationPipeline { public static string GetAssemblyDefinitionFilePathFromAssemblyName(string assemblyName) => null; }
}

namespace UnityEditor.SceneManagement
{
    public sealed class PrefabStage : ScriptableObject { public GameObject prefabContentsRoot { get; internal set; } public string assetPath => "Assets/Test.prefab"; }

    public static class PrefabStageUtility
    {
        /// <summary>The prefab that is open in Prefab Mode.</summary>
        internal static PrefabStage Current;
        public static PrefabStage GetCurrentPrefabStage() => Current;
    }

    public static class EditorSceneManager
    {
        static int _last = 1;
        public static Scene NewPreviewScene() => new Scene { Number = ++_last };
        public static void ClosePreviewScene(Scene scene) { foreach (var g in scene.GetRootGameObjects()) Object.DestroyImmediate(g); }
        public static bool MarkSceneDirty(Scene scene) => true;
        public static event Action<Scene> sceneSaved;
        internal static void Save() => sceneSaved?.Invoke(SceneManager.GetSceneAt(0));
    }
}

namespace UnityEditor.Animations
{
    public enum AnimatorLayerBlendingMode { Override = 0, Additive = 1 }
    public enum BlendTreeType { Simple1D = 0, SimpleDirectional2D = 1, FreeformDirectional2D = 2, FreeformCartesian2D = 3, Direct = 4 }
    public enum AnimatorConditionMode { If = 1, IfNot = 2, Greater = 3, Less = 4, Equals = 6, NotEqual = 7 }

    public struct AnimatorCondition { public AnimatorConditionMode mode; public string parameter; public float threshold; }
    public struct ChildMotion { public Motion motion; public float threshold; public float timeScale; public string directBlendParameter; }
    public struct ChildAnimatorState { public AnimatorState state; public Vector3 position; }
    public struct ChildAnimatorStateMachine { public AnimatorStateMachine stateMachine; public Vector3 position; }

    // the lists of an animator are copies in Unity: changing one does nothing until it is set again

    public class AnimatorTransitionBase : Object
    {
        internal AnimatorState m_DstState;
        internal bool m_IsExit, m_Mute, m_Solo;
        internal AnimatorCondition[] m_Conditions = new AnimatorCondition[0];
        public AnimatorState destinationState { get => m_DstState; set => m_DstState = value; }
        public bool isExit { get => m_IsExit; set => m_IsExit = value; }
        public bool mute { get => m_Mute; set => m_Mute = value; }
        public bool solo { get => m_Solo; set => m_Solo = value; }
        public AnimatorCondition[] conditions { get => m_Conditions.ToArray(); set => m_Conditions = value.ToArray(); }
    }

    public sealed class AnimatorStateTransition : AnimatorTransitionBase
    {
        internal bool m_HasExitTime, m_CanTransitionToSelf = true;
        internal float m_ExitTime, m_TransitionDuration;
        public bool hasExitTime { get => m_HasExitTime; set => m_HasExitTime = value; }
        public float exitTime { get => m_ExitTime; set => m_ExitTime = value; }
        public float duration { get => m_TransitionDuration; set => m_TransitionDuration = value; }
        public bool canTransitionToSelf { get => m_CanTransitionToSelf; set => m_CanTransitionToSelf = value; }
    }

    public sealed class AnimatorTransition : AnimatorTransitionBase { }

    public sealed class BlendTree : Motion
    {
        internal BlendTreeType m_BlendType;
        internal string m_BlendParameter = "", m_BlendParameterY = "";
        internal bool m_UseAutomaticThresholds = true, m_NormalizedBlendValues;
        internal ChildMotion[] m_Childs = new ChildMotion[0];
        public BlendTreeType blendType { get => m_BlendType; set => m_BlendType = value; }
        public string blendParameter { get => m_BlendParameter; set => m_BlendParameter = value; }
        public string blendParameterY { get => m_BlendParameterY; set => m_BlendParameterY = value; }
        public bool useAutomaticThresholds { get => m_UseAutomaticThresholds; set => m_UseAutomaticThresholds = value; }
        public ChildMotion[] children { get => m_Childs.ToArray(); set => m_Childs = value.ToArray(); }
    }

    public sealed class AnimatorState : Object
    {
        internal Motion m_Motion;
        internal bool m_WriteDefaultValues = true, m_MirrorParameterActive, m_CycleOffsetParameterActive, m_SpeedParameterActive, m_TimeParameterActive;
        internal string m_MirrorParameter = "", m_CycleOffsetParameter = "", m_SpeedParameter = "", m_TimeParameter = "";
        internal AnimatorStateTransition[] m_Transitions = new AnimatorStateTransition[0];
        internal StateMachineBehaviour[] m_StateMachineBehaviours = new StateMachineBehaviour[0];
        public Motion motion { get => m_Motion; set => m_Motion = value; }
        public bool writeDefaultValues { get => m_WriteDefaultValues; set => m_WriteDefaultValues = value; }
        public string mirrorParameter { get => m_MirrorParameter; set => m_MirrorParameter = value; }
        public bool mirrorParameterActive { get => m_MirrorParameterActive; set => m_MirrorParameterActive = value; }
        public bool cycleOffsetParameterActive { get => m_CycleOffsetParameterActive; set => m_CycleOffsetParameterActive = value; }
        public string cycleOffsetParameter { get => m_CycleOffsetParameter; set => m_CycleOffsetParameter = value; }
        public bool speedParameterActive { get => m_SpeedParameterActive; set => m_SpeedParameterActive = value; }
        public string speedParameter { get => m_SpeedParameter; set => m_SpeedParameter = value; }
        public bool timeParameterActive { get => m_TimeParameterActive; set => m_TimeParameterActive = value; }
        public string timeParameter { get => m_TimeParameter; set => m_TimeParameter = value; }
        public AnimatorStateTransition[] transitions { get => m_Transitions.ToArray(); set => m_Transitions = value.ToArray(); }
        public StateMachineBehaviour[] behaviours { get => m_StateMachineBehaviours.ToArray(); set => m_StateMachineBehaviours = value.ToArray(); }
    }

    public sealed class AnimatorStateMachine : Object
    {
        internal ChildAnimatorState[] m_ChildStates = new ChildAnimatorState[0];
        internal ChildAnimatorStateMachine[] m_ChildStateMachines = new ChildAnimatorStateMachine[0];
        internal AnimatorState m_DefaultState;
        internal AnimatorStateTransition[] m_AnyStateTransitions = new AnimatorStateTransition[0];
        internal AnimatorTransition[] m_EntryTransitions = new AnimatorTransition[0];
        internal StateMachineBehaviour[] m_StateMachineBehaviours = new StateMachineBehaviour[0];
        public ChildAnimatorState[] states { get => m_ChildStates.ToArray(); set => m_ChildStates = value.ToArray(); }
        public ChildAnimatorStateMachine[] stateMachines { get => m_ChildStateMachines.ToArray(); set => m_ChildStateMachines = value.ToArray(); }
        public AnimatorState defaultState { get => m_DefaultState; set => m_DefaultState = value; }
        public AnimatorStateTransition[] anyStateTransitions { get => m_AnyStateTransitions.ToArray(); set => m_AnyStateTransitions = value.ToArray(); }
        public AnimatorTransition[] entryTransitions { get => m_EntryTransitions.ToArray(); set => m_EntryTransitions = value.ToArray(); }
        public StateMachineBehaviour[] behaviours { get => m_StateMachineBehaviours.ToArray(); set => m_StateMachineBehaviours = value.ToArray(); }
        public AnimatorTransition[] GetStateMachineTransitions(AnimatorStateMachine source) => new AnimatorTransition[0];
    }

    public sealed class AnimatorControllerLayer
    {
        internal string m_Name = "";
        internal AnimatorStateMachine m_StateMachine;
        internal Object m_Mask;
        internal AnimatorLayerBlendingMode m_BlendingMode;
        internal int m_SyncedLayerIndex = -1;
        internal bool m_IKPass;
        internal float m_DefaultWeight;
        public string name { get => m_Name; set => m_Name = value; }
        public AnimatorStateMachine stateMachine { get => m_StateMachine; set => m_StateMachine = value; }
        public float defaultWeight { get => m_DefaultWeight; set => m_DefaultWeight = value; }
        public AnimatorLayerBlendingMode blendingMode { get => m_BlendingMode; set => m_BlendingMode = value; }
        public Object avatarMask { get => m_Mask; set => m_Mask = value; }
        public bool iKPass { get => m_IKPass; set => m_IKPass = value; }
        public int syncedLayerIndex { get => m_SyncedLayerIndex; set => m_SyncedLayerIndex = value; }
        public Motion GetOverrideMotion(AnimatorState state) => throw new NotSupportedException();
        public void SetOverrideMotion(AnimatorState state, Motion motion) => throw new NotSupportedException();
    }

    public sealed class AnimatorController : RuntimeAnimatorController
    {
        internal AnimatorControllerLayer[] m_AnimatorLayers = new AnimatorControllerLayer[0];
        internal AnimatorControllerParameter[] m_AnimatorParameters = new AnimatorControllerParameter[0];
        public AnimatorControllerLayer[] layers { get => (AnimatorControllerLayer[])PokoFields.Copy(m_AnimatorLayers); set => m_AnimatorLayers = (AnimatorControllerLayer[])PokoFields.Copy(value); }
        public AnimatorControllerParameter[] parameters { get => (AnimatorControllerParameter[])PokoFields.Copy(m_AnimatorParameters); set => m_AnimatorParameters = (AnimatorControllerParameter[])PokoFields.Copy(value); }
        public override AnimationClip[] animationClips
        {
            get
            {
                IEnumerable<AnimationClip> In(Motion m) => m is AnimationClip c ? new[] { c } : m is BlendTree t ? t.m_Childs.SelectMany(x => In(x.motion)) : new AnimationClip[0];
                IEnumerable<AnimatorState> States(AnimatorStateMachine m) => m.m_ChildStates.Select(s => s.state).Concat(m.m_ChildStateMachines.SelectMany(s => States(s.stateMachine)));
                return m_AnimatorLayers.Where(l => l.m_StateMachine).SelectMany(l => States(l.m_StateMachine)).SelectMany(s => In(s.m_Motion)).ToArray();
            }
        }
    }
}

namespace UnityEditor.PackageManager
{
    public sealed class PackageInfo
    {
        /// <summary>The packages of the project, by name.</summary>
        internal static readonly Dictionary<string, string> Installed = new Dictionary<string, string> { ["com.vrchat.avatars"] = "3.10.1", ["jp.lilxyzw.liltoon"] = "2.4.1" };
        public string name { get; private set; }
        public string version { get; private set; }
        static PackageInfo Of(string n) => Installed.TryGetValue(n, out var v) ? new PackageInfo { name = n, version = v } : null;
        public static PackageInfo FindForAssetPath(string assetPath) => Of(assetPath.Split('/')[1]);
        public static PackageInfo FindForAssembly(System.Reflection.Assembly assembly) => null;
        public static PackageInfo[] GetAllRegisteredPackages() => Installed.Keys.Select(Of).ToArray();
    }
}
