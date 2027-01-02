// A small Unity that keeps its objects in memory: enough of the scene, mesh, material and animation API to run the real
// optimizer code without an editor or a graphics card. Everything else comes from Tools~/ApiCheck/Stubs and throws
// NotSupportedException, so a step that suddenly needs more than this fails loudly instead of passing by accident.
//
// Fields that Unity stores are public or start with m_. PokoFields reads those, which is what SerializedObject, CopySerialized,
// Instantiate and CollectDependencies work with. Everything else in these classes is only for this runtime.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public sealed class MissingReferenceException : Exception { public MissingReferenceException(string message) : base(message) { } }

    /// <summary>The stored fields of a class, those of its base class first.</summary>
    internal static class PokoFields
    {
        static readonly Dictionary<Type, FieldInfo[]> Known = new Dictionary<Type, FieldInfo[]>();

        public static FieldInfo[] Of(Type t)
        {
            lock (Known)
            {
                if (Known.TryGetValue(t, out var fields)) return fields;
                var own = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(f => !f.IsInitOnly && !f.IsDefined(typeof(NonSerializedAttribute)) && (f.IsPublic || f.Name.StartsWith("m_") || f.IsDefined(typeof(SerializeField))) && !typeof(Delegate).IsAssignableFrom(f.FieldType));
                return Known[t] = (t.BaseType == null || t.BaseType == typeof(object) || t.BaseType == typeof(ValueType) ? Enumerable.Empty<FieldInfo>() : Of(t.BaseType)).Concat(own).ToArray();
            }
        }

        static bool IsPlain(Type t) => t.IsPrimitive || t.IsEnum || t == typeof(string) || typeof(Type).IsAssignableFrom(t);

        /// <summary>A copy that shares nothing with the original but the objects it points at, which <paramref name="swap"/> can replace.</summary>
        public static object Copy(object o, Func<Object, Object> swap = null)
        {
            if (o == null || IsPlain(o.GetType())) return o;
            if (o is Object u) return swap == null ? u : swap(u);
            if (o is AnimationCurve c) return new AnimationCurve((Keyframe[])c.keys.Clone()) { preWrapMode = c.preWrapMode, postWrapMode = c.postWrapMode };
            if (o is Array a)
            {
                var all = Array.CreateInstance(a.GetType().GetElementType(), a.Length);
                if (IsPlain(a.GetType().GetElementType())) Array.Copy(a, all, a.Length);
                else for (var i = 0; i < a.Length; i++) all.SetValue(Copy(a.GetValue(i), swap), i);
                return all;
            }
            if (o is IList list)
            {
                var all = (IList)Activator.CreateInstance(o.GetType());
                foreach (var x in list) all.Add(Copy(x, swap));
                return all;
            }
            var copy = Activator.CreateInstance(o.GetType());
            foreach (var f in Of(o.GetType())) f.SetValue(copy, Copy(f.GetValue(o), swap));
            return copy;
        }

        public static void CopyAll(Object from, Object to, Func<Object, Object> swap = null)
        {
            foreach (var f in Of(from.GetType())) if (f.DeclaringType.IsInstanceOfType(to) && f.Name != "m_GameObject") f.SetValue(to, Copy(f.GetValue(from), swap));
        }

        /// <summary>Every object that this one points at.</summary>
        public static IEnumerable<Object> References(object o)
        {
            if (o == null || IsPlain(o.GetType())) yield break;
            if (o is IList list)
            {
                var kind = o.GetType().IsArray ? o.GetType().GetElementType() : o.GetType().GetGenericArguments()[0];
                if (IsPlain(kind)) yield break;
                foreach (var x in list) if (x is Object u) yield return u; else foreach (var y in References(x)) yield return y;
                yield break;
            }
            foreach (var f in Of(o.GetType()))
                if (f.GetValue(o) is Object u) yield return u; else foreach (var y in References(f.GetValue(o))) yield return y;
        }

        /// <summary>Everything stored in an object as text, so a test can tell whether it was changed.</summary>
        public static string Text(object o)
        {
            if (o == null) return "-";
            if (IsPlain(o.GetType())) return Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture);
            if (o is AnimationCurve c) return Text(c.keys);
            if (o is IList list) return "[" + string.Join(",", list.Cast<object>().Select(x => x is Object u ? "#" + u.GetInstanceID() : Text(x))) + "]";
            return "{" + string.Join(",", Of(o.GetType()).Select(f => f.Name + "=" + (f.GetValue(o) is Object u ? "#" + u.GetInstanceID() : Text(f.GetValue(o))))) + "}";
        }
    }

    public class Object
    {
        static int _last = 1000;
        [NonSerialized] int _id;
        [NonSerialized] internal bool Dead;
        /// <summary>Set for objects that are stored in a file. The optimizer must never change or destroy those.</summary>
        [NonSerialized] internal bool Stored;
        internal HideFlags m_ObjectHideFlags;
        internal string m_Name = "";

        public virtual string name { get => m_Name; set => m_Name = value ?? ""; }
        public HideFlags hideFlags { get => m_ObjectHideFlags; set => m_ObjectHideFlags = value; }
        public int GetInstanceID() => _id != 0 ? _id : _id = System.Threading.Interlocked.Increment(ref _last);
        internal static bool IsAlive(Object o) => !(o is null) && !o.Dead;
        public static implicit operator bool(Object o) => IsAlive(o);
        public static bool operator ==(Object x, Object y) => ReferenceEquals(x, y) || (x is null ? !IsAlive(y) : y is null && !IsAlive(x));
        public static bool operator !=(Object x, Object y) => !(x == y);
        public override bool Equals(object o) => o is Object u ? this == u : o is null && Dead;
        public override int GetHashCode() => GetInstanceID();
        public override string ToString() => (Dead ? "null" : name) + " (" + GetType().Name + ")";

        public static T Instantiate<T>(T original) where T : Object => Instantiate(original, null, false);
        public static T Instantiate<T>(T original, Transform parent) where T : Object => Instantiate(original, parent, false);
        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object
        {
            if (!original) throw new ArgumentException("The Object you want to instantiate is null.");
            if (original is Component) throw new NotSupportedException();
            if (!(original is GameObject source))
            {
                var copy = (Object)Activator.CreateInstance(original.GetType(), true);
                PokoFields.CopyAll(original, copy);
                copy.name = original.name + "(Clone)";
                return (T)copy;
            }
            var map = new Dictionary<Object, Object>();
            var made = Twin(source, map);
            foreach (var kv in map) if (kv.Key is Component) PokoFields.CopyAll(kv.Key, kv.Value, o => !(o is null) && map.TryGetValue(o, out var now) ? now : o);
            made.name += "(Clone)";
            made.transform.SetParent(parent, worldPositionStays);
            return (T)(Object)made;
        }

        static GameObject Twin(GameObject g, Dictionary<Object, Object> map)
        {
            var copy = new GameObject(g.name) { layer = g.layer, tag = g.tag };
            copy.SetActive(g.activeSelf);
            map[g] = copy;
            foreach (var c in g.Parts) map[c] = c is Transform ? copy.transform : copy.AddComponent(c.GetType());
            foreach (var child in g.transform.Children) Twin(child.gameObject, map).transform.SetParent(copy.transform, false);
            return copy;
        }

        public static void DestroyImmediate(Object o) => DestroyImmediate(o, false);
        public static void DestroyImmediate(Object o, bool allowDestroyingAssets)
        {
            if (!o) return;
            if (o.Stored && !allowDestroyingAssets) throw new InvalidOperationException("Destroying assets is not permitted to avoid data loss: " + o);
            if (o is Transform) throw new InvalidOperationException("Can't destroy Transform component of '" + o.name + "'.");
            if (o is GameObject g)
            {
                foreach (var child in g.transform.Children.ToArray()) DestroyImmediate(child.gameObject, allowDestroyingAssets);
                g.transform.Leave();
                foreach (var c in g.Parts) c.Dead = true;
            }
            else if (o is Component c) c.gameObject.Parts.Remove(c);
            o.Dead = true;
        }

        public static T[] FindObjectsByType<T>(FindObjectsInactive inactive, FindObjectsSortMode sort) where T : Object =>
            SceneManager.Roots.Where(g => g).SelectMany(g => g.GetComponentsInChildren(typeof(T), inactive == FindObjectsInactive.Include)).Cast<T>().ToArray();
        public static T[] FindObjectsOfType<T>(bool includeInactive) where T : Object => FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    }

    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject => Activator.CreateInstance<T>(); }

    public class Component : Object
    {
        internal GameObject m_GameObject;
        public GameObject gameObject => Dead ? throw new MissingReferenceException("The object of type '" + GetType().Name + "' has been destroyed but you are still trying to access it.") : m_GameObject;
        public override string name { get => gameObject.name; set => gameObject.name = value; }
        public Transform transform => gameObject.transform;
        public string tag { get => gameObject.tag; set => gameObject.tag = value; }
        public bool CompareTag(string tag) => gameObject.CompareTag(tag);
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public Component GetComponent(Type type) => gameObject.Find(type);
        public bool TryGetComponent<T>(out T component) => gameObject.TryGetComponent(out component);
        public bool TryGetComponent(Type type, out Component component) => component = gameObject.Find(type);
        public T GetComponentInParent<T>(bool includeInactive = false) => gameObject.GetComponentInParent<T>(includeInactive);
        public T GetComponentInChildren<T>(bool includeInactive = false) => gameObject.GetComponentInChildren<T>(includeInactive);
        public Component[] GetComponents(Type type) => gameObject.Parts.Where(type.IsInstanceOfType).ToArray();
        public T[] GetComponents<T>() => gameObject.GetComponents<T>();
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => gameObject.GetComponentsInChildren<T>(includeInactive);
        public T[] GetComponentsInParent<T>(bool includeInactive = false)
        {
            var found = new List<T>();
            for (var t = transform; t; t = t.parent) if (includeInactive || t.gameObject.activeInHierarchy) found.AddRange(t.GetComponents<T>());
            return found.ToArray();
        }
    }

    public class Behaviour : Component
    {
        internal bool m_Enabled = true;
        public bool enabled { get => m_Enabled; set => m_Enabled = value; }
    }
    public class MonoBehaviour : Behaviour { }

    public sealed class GameObject : Object
    {
        [NonSerialized] internal readonly List<Component> Parts = new List<Component>();
        internal int m_Layer;
        internal string m_TagString = "Untagged";
        internal bool m_IsActive = true;
        [NonSerialized] internal Scene Place;

        public GameObject() : this("New Game Object") { }
        public GameObject(string name)
        {
            m_Name = name;
            Place = SceneManager.Main;
            Parts.Add(new Transform { m_GameObject = this });
            SceneManager.Roots.Add(this);
        }

        public Transform transform => Dead ? throw new MissingReferenceException("The object of type 'GameObject' has been destroyed but you are still trying to access it.") : (Transform)Parts[0];
        public int layer { get => m_Layer; set => m_Layer = value; }
        public string tag { get => m_TagString; set => m_TagString = value; }
        public bool activeSelf => m_IsActive;
        public bool activeInHierarchy { get { for (var t = transform; t; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } }
        public Scene scene => transform.root.gameObject.Place;
        public void SetActive(bool value) => m_IsActive = value;
        public bool CompareTag(string tag) => m_TagString == tag;
        public T AddComponent<T>() where T : Component => (T)AddComponent(typeof(T));
        public Component AddComponent(Type type)
        {
            // Unity answers a second renderer on the same object with null and a message
            if (typeof(Renderer).IsAssignableFrom(type) && Parts.Any(p => p is Renderer)) throw new InvalidOperationException("Can't add component '" + type.Name + "' to " + name + " because such a component is already added to the game object!");
            var c = (Component)Activator.CreateInstance(type);
            c.m_GameObject = this;
            Parts.Add(c);
            return c;
        }
        internal Component Find(Type type) { transform.GetHashCode(); return Parts.FirstOrDefault(type.IsInstanceOfType); }
        static T Cast<T>(Component c) => c is null ? default : (T)(object)c;
        public T GetComponent<T>() => Cast<T>(Find(typeof(T)));
        public bool TryGetComponent<T>(out T component) { var c = Find(typeof(T)); component = Cast<T>(c); return c; }
        public T[] GetComponents<T>() { transform.GetHashCode(); return Parts.OfType<T>().ToArray(); }
        public T GetComponentInParent<T>(bool includeInactive = false)
        {
            for (var t = transform; t; t = t.parent) if ((includeInactive || t.gameObject.activeInHierarchy) && t.TryGetComponent<T>(out var found)) return found;
            return default;
        }
        public T GetComponentInChildren<T>(bool includeInactive = false) => GetComponentsInChildren<T>(includeInactive).FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => GetComponentsInChildren(typeof(T), includeInactive).Select(Cast<T>).ToArray();
        internal List<Component> GetComponentsInChildren(Type type, bool includeInactive)
        {
            var found = new List<Component>();
            void Visit(GameObject g)
            {
                if (!includeInactive && !g.activeSelf) return;
                found.AddRange(g.Parts.Where(type.IsInstanceOfType));
                foreach (var t in g.transform.Children) Visit(t.gameObject);
            }
            if (includeInactive || activeInHierarchy) Visit(this);
            return found;
        }
    }

    public class Transform : Component, IEnumerable
    {
        [NonSerialized] internal readonly List<Transform> Children = new List<Transform>();
        [NonSerialized] Transform _father;
        internal Vector3 m_LocalPosition, m_LocalScale = Vector3.one;
        internal Quaternion m_LocalRotation = Quaternion.identity;

        public Transform parent { get { gameObject.GetHashCode(); return _father; } set => SetParent(value, true); }
        public Transform root { get { var t = this; while (t.parent) t = t.parent; return t; } }
        public Vector3 localPosition { get => m_LocalPosition; set => m_LocalPosition = value; }
        public Quaternion localRotation { get => m_LocalRotation; set => m_LocalRotation = value; }
        public Vector3 localScale { get => m_LocalScale; set => m_LocalScale = value; }
        public Vector3 position { get => localToWorldMatrix.MultiplyPoint3x4(Vector3.zero); set => m_LocalPosition = parent ? parent.InverseTransformPoint(value) : value; }
        public Quaternion rotation { get => parent ? parent.rotation * m_LocalRotation : m_LocalRotation; set => m_LocalRotation = parent ? Quaternion.Inverse(parent.rotation) * value : value; }
        public Vector3 lossyScale { get { var s = m_LocalScale; for (var t = parent; t; t = t.parent) s.Scale(t.m_LocalScale); return s; } }
        public Vector3 forward { get => rotation * Vector3.forward; set => throw new NotSupportedException(); }
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(m_LocalPosition, m_LocalRotation, m_LocalScale); return parent ? parent.localToWorldMatrix * m : m; } }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
        public int childCount { get { gameObject.GetHashCode(); return Children.Count; } }
        public Transform GetChild(int index) => Children[index];
        List<Transform> Row => _father ? _father.Children : SceneManager.Roots.Select(g => g.transform).ToList();
        public int GetSiblingIndex() => Row.IndexOf(this);
        public void SetSiblingIndex(int index)
        {
            if (!parent) return;
            _father.Children.Remove(this);
            _father.Children.Insert(Math.Min(index, _father.Children.Count), this);
        }
        internal void Leave() { if (_father is null) SceneManager.Roots.Remove(gameObject); else _father.Children.Remove(this); }
        public void SetParent(Transform p, bool worldPositionStays)
        {
            if (p == parent) return;
            if (p && p.IsChildOf(this)) throw new InvalidOperationException("A Transform can not become a child of itself: " + name);
            Vector3 at = position; var turn = rotation; var size = lossyScale;
            if (_father) gameObject.Place = gameObject.scene;
            Leave();
            _father = p ? p : null;
            if (_father is null) SceneManager.Roots.Add(gameObject); else _father.Children.Add(this);
            if (!worldPositionStays) return;
            position = at; rotation = turn;
            var s = p ? p.lossyScale : Vector3.one;
            m_LocalScale = new Vector3(size.x / s.x, size.y / s.y, size.z / s.z);
        }
        public void SetPositionAndRotation(Vector3 position, Quaternion rotation) { this.position = position; this.rotation = rotation; }
        public bool IsChildOf(Transform parent) { for (var t = this; t; t = t.parent) if (t == parent) return true; return false; }
        public Vector3 InverseTransformPoint(Vector3 p) => worldToLocalMatrix.MultiplyPoint3x4(p);
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 TransformVector(Vector3 v) => localToWorldMatrix.MultiplyVector(v);
        public void LookAt(Vector3 p) => throw new NotSupportedException();
        public IEnumerator GetEnumerator() { for (var i = 0; i < Children.Count; i++) yield return Children[i]; }
    }

    // ---------------------------------------------------------------- textures and materials

    public class Texture : Object
    {
        internal GraphicsFormat m_Format;
        internal int m_Width, m_Height, m_MipCount = 1, m_Aniso = 1;
        internal float m_MipBias;
        internal TextureWrapMode m_WrapU, m_WrapV;
        internal FilterMode m_FilterMode = FilterMode.Bilinear;
        public virtual int width { get => m_Width; set => m_Width = value; }
        public virtual int height { get => m_Height; set => m_Height = value; }
        public GraphicsFormat graphicsFormat => m_Format;
        public int mipmapCount => m_MipCount;
        /// <summary>Equal for equal pictures. The tests say which ones are.</summary>
        public Hash128 imageContentsHash { get; internal set; }
        public TextureWrapMode wrapMode { get => m_WrapU; set => m_WrapU = m_WrapV = value; }
        public TextureWrapMode wrapModeU { get => m_WrapU; set => m_WrapU = value; }
        public TextureWrapMode wrapModeV { get => m_WrapV; set => m_WrapV = value; }
        public FilterMode filterMode { get => m_FilterMode; set => m_FilterMode = value; }
        public int anisoLevel { get => m_Aniso; set => m_Aniso = value; }
        public float mipMapBias { get => m_MipBias; set => m_MipBias = value; }
        public IntPtr GetNativeTexturePtr() => this is Texture2D t ? Texture2D.Share(t) : throw new NotSupportedException();
    }

    /// <summary>A shader is its name and its list of properties, and the tests write both.</summary>
    public sealed class Shader : Object
    {
        internal sealed class Property { public string Name; public ShaderPropertyType Type; public float Number; public Vector4 Value; public string[] Attributes = new string[0]; public string Description, Default = "white"; }
        [NonSerialized] internal readonly List<Property> Properties = new List<Property>();
        [NonSerialized] internal readonly List<string> Passes = new List<string> { "ForwardBase", "ShadowCaster" };
        [NonSerialized] internal int Queue = 2000;

        // what Unity has read from the code: what is blended and compared, with the name of a setting where the material decides
        internal struct Fixed { public string name; public float val; }
        internal struct Blend { public Fixed destBlend; }
        internal struct Stencil { public Fixed comp; }
        internal struct TagList { public List<Material.Tag> tags; }
        internal sealed class State { public Blend rtBlend0; public Stencil stencilOp = Always, stencilOpFront = Always, stencilOpBack = Always; public TagList m_Tags = new TagList { tags = new List<Material.Tag>() }; static readonly Stencil Always = new Stencil { comp = new Fixed { val = 8 } }; }
        internal sealed class Pass { public string m_UseName = ""; public State m_State = new State(); }
        internal sealed class SubShader { public List<Pass> m_Passes = new List<Pass>(); }
        internal sealed class Parsed { public List<SubShader> m_SubShaders = new List<SubShader>(); }
        internal Parsed m_ParsedForm = new Parsed();

        internal Shader With(string property, ShaderPropertyType type, float number = 0, Vector4 value = default) { Properties.Add(new Property { Name = property, Type = type, Number = number, Value = value }); return this; }
        internal Property Of(string name) => Properties.Find(p => p.Name == name);

        static readonly List<string> Ids = new List<string>();
        public static int PropertyToID(string name) { var i = Ids.IndexOf(name); if (i < 0) { i = Ids.Count; Ids.Add(name); } return i; }
        internal static string NameOf(int id) => Ids[id];

        public bool isSupported => true;
        /// <summary>Without a graphics card the shaders of the tool are not there either.</summary>
        public static Shader Find(string name) => !GraphicsCard.On ? null : name == GraphicsCard.Tool ? GraphicsCard.Work : name == GraphicsCard.Plain.name ? GraphicsCard.Plain : null;
        public int GetPropertyCount() => Properties.Count;
        public int FindPropertyIndex(string name) => Properties.FindIndex(p => p.Name == name);
        public string GetPropertyName(int i) => Properties[i].Name;
        public string GetPropertyDescription(int i) => Properties[i].Description ?? Properties[i].Name;
        public ShaderPropertyType GetPropertyType(int i) => Properties[i].Type;
        public ShaderPropertyFlags GetPropertyFlags(int i) => ShaderPropertyFlags.None;
        public string[] GetPropertyAttributes(int i) => Properties[i].Attributes;
        public string GetPropertyTextureDefaultName(int i) => Properties[i].Default;
        public ShaderTagId FindPassTagValue(int pass, ShaderTagId tag) => tag.name == "LightMode" ? new ShaderTagId(Passes[pass]) : default;
    }

    public sealed class Material : Object
    {
        internal struct Env { public Texture m_Texture; public Vector2 m_Scale, m_Offset; }
        internal struct Slot { public string first; public Env second; }
        internal sealed class Saved { public List<Slot> m_TexEnvs = new List<Slot>(); }
        internal struct Number { public string first; public float second; }
        internal struct Tag { public string first, second; }
        internal struct Tint { public string first; public Vector4 second; }
        internal Shader m_Shader;
        internal Saved m_SavedProperties = new Saved();
        List<Slot> m_TexEnvs => m_SavedProperties.m_TexEnvs;
        internal List<Number> m_Floats = new List<Number>();
        internal List<Tint> m_Colors = new List<Tint>();
        [SerializeField] internal List<Tag> stringTagMap = new List<Tag>();
        internal List<string> m_ValidKeywords = new List<string>(), m_DisabledPasses = new List<string>();
        internal int m_CustomRenderQueue = -1;
        internal bool m_EnableInstancingVariants, m_DoubleSidedGI;
        internal MaterialGlobalIlluminationFlags m_LightmapFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;

        internal Material() { }
        public Material(Shader shader) { m_Shader = shader; }
        public Material(Material source) { PokoFields.CopyAll(source, this); }
        public Shader shader { get => m_Shader; set => m_Shader = value; }
        public Color color { get => GetColor("_Color"); set => SetColor("_Color", value); }
        public int renderQueue { get => m_CustomRenderQueue < 0 ? m_Shader.Queue : m_CustomRenderQueue; set => m_CustomRenderQueue = value; }
        public bool enableInstancing { get => m_EnableInstancingVariants; set => m_EnableInstancingVariants = value; }
        public bool doubleSidedGI { get => m_DoubleSidedGI; set => m_DoubleSidedGI = value; }
        public MaterialGlobalIlluminationFlags globalIlluminationFlags { get => m_LightmapFlags; set => m_LightmapFlags = value; }
        public string[] shaderKeywords { get => m_ValidKeywords.ToArray(); set => m_ValidKeywords = value.ToList(); }
        public string[] GetTexturePropertyNames() => m_Shader.Properties.Where(p => p.Type == ShaderPropertyType.Texture).Select(p => p.Name).ToArray();
        public int[] GetTexturePropertyNameIDs() => GetTexturePropertyNames().Select(Shader.PropertyToID).ToArray();
        ShaderPropertyType? Kind(string name) => m_Shader.Of(name)?.Type;
        public bool HasProperty(string name) => Kind(name) != null;
        public bool HasProperty(int nameID) => HasProperty(Shader.NameOf(nameID));
        public bool HasFloat(string name) => Kind(name) == ShaderPropertyType.Float || Kind(name) == ShaderPropertyType.Range;
        public bool HasInteger(string name) => Kind(name) == ShaderPropertyType.Int;
        static void Put<T>(List<T> list, Predicate<T> same, T value) { var i = list.FindIndex(same); if (i < 0) list.Add(value); else list[i] = value; }
        Slot At(string name) { var i = m_TexEnvs.FindIndex(t => t.first == name); return i < 0 ? new Slot { first = name, second = new Env { m_Scale = Vector2.one } } : m_TexEnvs[i]; }
        void Set(Slot s) => Put(m_TexEnvs, t => t.first == s.first, s);
        public Texture GetTexture(string name) => At(name).second.m_Texture;
        public Texture GetTexture(int nameID) => GetTexture(Shader.NameOf(nameID));
        public void SetTexture(string name, Texture value) { var s = At(name); s.second.m_Texture = value; Set(s); }
        public Vector2 GetTextureScale(string name) => At(name).second.m_Scale;
        public Vector2 GetTextureOffset(string name) => At(name).second.m_Offset;
        public void SetTextureScale(string name, Vector2 value) { var s = At(name); s.second.m_Scale = value; Set(s); }
        public void SetTextureOffset(string name, Vector2 value) { var s = At(name); s.second.m_Offset = value; Set(s); }
        public float GetFloat(string name) { var i = m_Floats.FindIndex(f => f.first == name); return i < 0 ? m_Shader.Of(name)?.Number ?? 0 : m_Floats[i].second; }
        public void SetFloat(string name, float value) => Put(m_Floats, f => f.first == name, new Number { first = name, second = value });
        public int GetInt(string name) => (int)GetFloat(name);
        public int GetInteger(string name) => (int)GetFloat(name);
        public void SetInteger(string name, int value) => SetFloat(name, value);
        public Vector4 GetVector(string name) { var i = m_Colors.FindIndex(c => c.first == name); return i < 0 ? m_Shader.Of(name)?.Value ?? default : m_Colors[i].second; }
        public void SetVector(string name, Vector4 value) => Put(m_Colors, c => c.first == name, new Tint { first = name, second = value });
        public Color GetColor(string name) { var v = GetVector(name); return new Color(v.x, v.y, v.z, v.w); }
        public void SetColor(string name, Color value) => SetVector(name, value);
        [NonSerialized] internal readonly Dictionary<string, Vector4[]> Arrays = new Dictionary<string, Vector4[]>();
        public void SetVectorArray(string name, Vector4[] values) => Arrays[name] = values;
        public string GetTag(string tag, bool searchFallbacks, string defaultValue = "") => stringTagMap.Find(t => t.first == tag).second ?? defaultValue;
        public void SetOverrideTag(string tag, string val) => Put(stringTagMap, t => t.first == tag, new Tag { first = tag, second = val });
        public bool GetShaderPassEnabled(string passName) => !m_DisabledPasses.Contains(passName);
        public bool IsKeywordEnabled(string keyword) => m_ValidKeywords.Contains(keyword);
        public void EnableKeyword(string keyword) { if (!IsKeywordEnabled(keyword)) m_ValidKeywords.Add(keyword); }
        public void DisableKeyword(string keyword) => m_ValidKeywords.Remove(keyword);
        public bool SetPass(int pass) => GraphicsCard.Use(this, pass);
        public int passCount => m_Shader.Passes.Count;
    }

    // ---------------------------------------------------------------- meshes

    public sealed class Mesh : Object
    {
        internal sealed class Frame { public float Weight; public Vector3[] Vertices, Normals, Tangents; }
        internal sealed class Shape { public string Name; public List<Frame> Frames = new List<Frame>(); }
        internal sealed class Part { public int[] Indices = new int[0]; public MeshTopology Topology; }
        internal sealed class Channel { public int Dimension; public Vector4[] Values = new Vector4[0]; }

        /// <summary>How many frames of blendshapes were written to any mesh. That takes most of the time in Unity.</summary>
        internal static int FramesWritten;
        internal Vector3[] m_Vertices = new Vector3[0], m_Normals = new Vector3[0];
        internal Vector4[] m_Tangents = new Vector4[0];
        internal Color[] m_Colors = new Color[0];
        internal bool m_SmallColors;
        internal List<Channel> m_Uvs = Enumerable.Range(0, 8).Select(_ => new Channel()).ToList();
        internal List<Part> m_SubMeshes = new List<Part> { new Part() };
        internal List<Shape> m_Shapes = new List<Shape>();
        internal Matrix4x4[] m_BindPose = new Matrix4x4[0];
        internal byte[] m_BonesPerVertex = new byte[0];
        internal BoneWeight1[] m_Weights = new BoneWeight1[0];
        internal IndexFormat m_IndexFormat;
        internal Bounds m_Bounds;
        internal bool m_IsReadable = true;

        public bool isReadable => m_IsReadable;
        public int vertexCount => m_Vertices.Length;
        public int subMeshCount { get => m_SubMeshes.Count; set { while (m_SubMeshes.Count > value) m_SubMeshes.RemoveAt(value); while (m_SubMeshes.Count < value) m_SubMeshes.Add(new Part()); } }
        public int vertexBufferCount => 1;
        public IndexFormat indexFormat { get => m_IndexFormat; set => m_IndexFormat = value; }
        public Bounds bounds { get => m_Bounds; set => m_Bounds = value; }
        T[] PerVertex<T>(T[] values) => values == null || values.Length == 0 ? new T[0] : m_Vertices.Length == values.Length ? (T[])values.Clone() : throw new ArgumentException("The list has " + values.Length + " values for " + m_Vertices.Length + " vertices.");
        public Vector3[] vertices { get => (Vector3[])m_Vertices.Clone(); set => m_Vertices = (Vector3[])value.Clone(); }
        public Vector3[] normals { get => (Vector3[])m_Normals.Clone(); set => m_Normals = PerVertex(value); }
        public Vector4[] tangents { get => (Vector4[])m_Tangents.Clone(); set => m_Tangents = PerVertex(value); }
        public Vector2[] uv { get => m_Uvs[0].Values.Select(v => (Vector2)v).ToArray(); set => SetUVs(0, value.ToList()); }
        public Color[] colors { get => (Color[])m_Colors.Clone(); set { m_Colors = PerVertex(value); m_SmallColors = false; } }
        public Color32[] colors32 { get => m_Colors.Select(c => (Color32)c).ToArray(); set { m_Colors = PerVertex(value.Select(c => (Color)c).ToArray()); m_SmallColors = true; } }
        public Matrix4x4[] bindposes { get => (Matrix4x4[])m_BindPose.Clone(); set => m_BindPose = (Matrix4x4[])value.Clone(); }
        public int bindposeCount => m_BindPose.Length;
        /// <summary>The four bones with the most weight of every vertex.</summary>
        public BoneWeight[] boneWeights
        {
            get
            {
                var at = 0;
                return m_BonesPerVertex.Select(n =>
                {
                    var w = m_Weights.Skip(at).Take(n).OrderByDescending(x => x.weight).Concat(new BoneWeight1[4]).Take(4).ToArray(); at += n;
                    return new BoneWeight { boneIndex0 = w[0].boneIndex, weight0 = w[0].weight, boneIndex1 = w[1].boneIndex, weight1 = w[1].weight, boneIndex2 = w[2].boneIndex, weight2 = w[2].weight, boneIndex3 = w[3].boneIndex, weight3 = w[3].weight };
                }).ToArray();
            }
            set
            {
                m_BonesPerVertex = Enumerable.Repeat((byte)4, value.Length).ToArray();
                m_Weights = value.SelectMany(w => new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) }).Select(x => new BoneWeight1 { boneIndex = x.Item1, weight = x.Item2 }).ToArray();
            }
        }
        public MeshTopology GetTopology(int submesh) => m_SubMeshes[submesh].Topology;
        public int[] GetIndices(int submesh) => (int[])m_SubMeshes[submesh].Indices.Clone();
        public int[] GetTriangles(int submesh) => GetIndices(submesh);
        public uint GetIndexCount(int submesh) => (uint)m_SubMeshes[submesh].Indices.Length;
        public void SetTriangles(int[] triangles, int submesh, bool calculateBounds = true) => SetIndices(triangles, MeshTopology.Triangles, submesh, calculateBounds);
        public void SetIndices(List<int> indices, MeshTopology topology, int submesh, bool calculateBounds = true, int baseVertex = 0) => SetIndices(indices.ToArray(), topology, submesh, calculateBounds, baseVertex);
        public void SetIndices(int[] indices, MeshTopology topology, int submesh, bool calculateBounds = true, int baseVertex = 0)
        {
            if (indices.Any(i => i < 0 || i >= m_Vertices.Length)) throw new ArgumentException("Failed setting triangles. Some indices are referencing out of bounds vertices.");
            if (baseVertex != 0) throw new NotSupportedException();
            m_SubMeshes[submesh] = new Part { Indices = (int[])indices.Clone(), Topology = topology };
            if (calculateBounds) RecalculateBounds();
        }
        public int GetVertexBufferStride(int index) => 12 + (m_Normals.Length > 0 ? 12 : 0) + (m_Tangents.Length > 0 ? 16 : 0) + (m_Colors.Length > 0 ? m_SmallColors ? 4 : 16 : 0) + m_Uvs.Sum(u => u.Values.Length > 0 ? u.Dimension * 4 : 0);
        Channel Uv(VertexAttribute a) => m_Uvs[a - VertexAttribute.TexCoord0];
        public bool HasVertexAttribute(VertexAttribute a) => a == VertexAttribute.Position ? m_Vertices.Length > 0 : a == VertexAttribute.Normal ? m_Normals.Length > 0 : a == VertexAttribute.Tangent ? m_Tangents.Length > 0 : a == VertexAttribute.Color ? m_Colors.Length > 0 : Uv(a).Values.Length > 0;
        public VertexAttributeFormat GetVertexAttributeFormat(VertexAttribute a) => a == VertexAttribute.Color && m_SmallColors ? VertexAttributeFormat.UNorm8 : VertexAttributeFormat.Float32;
        public int GetVertexAttributeDimension(VertexAttribute a) => !HasVertexAttribute(a) ? 0 : a < VertexAttribute.Tangent ? 3 : a < VertexAttribute.TexCoord0 ? 4 : Uv(a).Dimension;
        public NativeArray<byte> GetBonesPerVertex() => new NativeArray<byte>(m_BonesPerVertex, Allocator.Temp);
        public NativeArray<BoneWeight1> GetAllBoneWeights() => new NativeArray<BoneWeight1>(m_Weights, Allocator.Temp);
        public void SetBoneWeights(NativeArray<byte> bonesPerVertex, NativeArray<BoneWeight1> weights)
        {
            if (bonesPerVertex.Sum(b => b) != weights.Length) throw new ArgumentException("bonesPerVertex does not fit to the number of weights.");
            m_BonesPerVertex = PerVertex(bonesPerVertex.ToArray()); m_Weights = weights.ToArray();
        }
        public int blendShapeCount => m_Shapes.Count;
        public string GetBlendShapeName(int shapeIndex) => m_Shapes[shapeIndex].Name;
        public int GetBlendShapeIndex(string blendShapeName) => m_Shapes.FindIndex(s => s.Name == blendShapeName);
        public int GetBlendShapeFrameCount(int shapeIndex) => m_Shapes[shapeIndex].Frames.Count;
        public float GetBlendShapeFrameWeight(int shapeIndex, int frameIndex) => m_Shapes[shapeIndex].Frames[frameIndex].Weight;
        public void GetBlendShapeFrameVertices(int shapeIndex, int frameIndex, Vector3[] deltaVertices, Vector3[] deltaNormals, Vector3[] deltaTangents)
        {
            var f = m_Shapes[shapeIndex].Frames[frameIndex];
            if (deltaVertices != null) f.Vertices.CopyTo(deltaVertices, 0);
            if (deltaNormals != null) f.Normals.CopyTo(deltaNormals, 0);
            if (deltaTangents != null) f.Tangents.CopyTo(deltaTangents, 0);
        }
        public void AddBlendShapeFrame(string shapeName, float frameWeight, Vector3[] deltaVertices, Vector3[] deltaNormals, Vector3[] deltaTangents)
        {
            FramesWritten++;
            var none = new Vector3[m_Vertices.Length];
            var shape = m_Shapes.LastOrDefault();
            if (shape?.Name != shapeName)
            {
                if (m_Shapes.Any(s => s.Name == shapeName)) throw new ArgumentException("Blend shape name '" + shapeName + "' already exists.");
                m_Shapes.Add(shape = new Shape { Name = shapeName });
            }
            else if (shape.Frames.Last().Weight >= frameWeight) throw new ArgumentException("Blend shape frame weight must be greater than previous frame weight.");
            shape.Frames.Add(new Frame { Weight = frameWeight, Vertices = PerVertex(deltaVertices), Normals = PerVertex(deltaNormals ?? none), Tangents = PerVertex(deltaTangents ?? none) });
        }
        public void SetVertices(List<Vector3> v) => vertices = v.ToArray();
        public void SetNormals(List<Vector3> v) => normals = v.ToArray();
        public void SetTangents(List<Vector4> v) => tangents = v.ToArray();
        public void SetColors(List<Color32> v) => colors32 = v.ToArray();
        public void SetColors(List<Color> v) => colors = v.ToArray();
        void Put(int channel, int dimension, IEnumerable<Vector4> values) => m_Uvs[channel] = new Channel { Dimension = dimension, Values = PerVertex(values.ToArray()) };
        public void SetUVs(int channel, List<Vector2> uvs) => Put(channel, 2, uvs.Select(v => new Vector4(v.x, v.y, 0, 0)));
        public void SetUVs(int channel, List<Vector3> uvs) => Put(channel, 3, uvs.Select(v => (Vector4)v));
        public void SetUVs(int channel, List<Vector4> uvs) => Put(channel, 4, uvs);
        public void GetUVs(int channel, List<Vector4> uvs) { uvs.Clear(); uvs.AddRange(m_Uvs[channel].Values); }
        public void RecalculateBounds()
        {
            if (m_Vertices.Length == 0) { m_Bounds = default; return; }
            var b = new Bounds(m_Vertices[0], Vector3.zero);
            foreach (var v in m_Vertices) b.Encapsulate(v);
            m_Bounds = b;
        }
        public void RecalculateUVDistributionMetrics() { }
    }

    public class Renderer : Component
    {
        internal bool m_Enabled = true;
        internal Material[] m_Materials = new Material[0];
        internal Transform m_ProbeAnchor;
        internal ShadowCastingMode m_CastShadows = ShadowCastingMode.On;
        internal bool m_ReceiveShadows = true, m_DynamicOccludee = true;
        internal LightProbeUsage m_LightProbeUsage = LightProbeUsage.BlendProbes;
        internal ReflectionProbeUsage m_ReflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        internal uint m_RenderingLayerMask = 1;
        internal int m_SortingLayerID, m_SortingOrder;
        internal Bounds m_AABB;
        public bool enabled { get => m_Enabled; set => m_Enabled = value; }
        public Material[] sharedMaterials { get => (Material[])m_Materials.Clone(); set => m_Materials = (Material[])value.Clone(); }
        public Material sharedMaterial { get => m_Materials.FirstOrDefault(); set => m_Materials = new[] { value }; }
        public Transform probeAnchor { get => m_ProbeAnchor; set => m_ProbeAnchor = value; }
        public ShadowCastingMode shadowCastingMode { get => m_CastShadows; set => m_CastShadows = value; }
        public bool receiveShadows { get => m_ReceiveShadows; set => m_ReceiveShadows = value; }
        public LightProbeUsage lightProbeUsage { get => m_LightProbeUsage; set => m_LightProbeUsage = value; }
        public ReflectionProbeUsage reflectionProbeUsage { get => m_ReflectionProbeUsage; set => m_ReflectionProbeUsage = value; }
        public bool allowOcclusionWhenDynamic { get => m_DynamicOccludee; set => m_DynamicOccludee = value; }
        public uint renderingLayerMask { get => m_RenderingLayerMask; set => m_RenderingLayerMask = value; }
        public int sortingLayerID { get => m_SortingLayerID; set => m_SortingLayerID = value; }
        public int sortingOrder { get => m_SortingOrder; set => m_SortingOrder = value; }
        public Bounds bounds
        {
            get
            {
                var s = this as SkinnedMeshRenderer; var at = s && s.rootBone ? s.rootBone : transform; var b = s ? s.localBounds : GetComponent<MeshFilter>().sharedMesh.bounds;
                Vector3 Corner(int i) => at.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1)));
                var all = new Bounds(Corner(0), Vector3.zero); for (var i = 1; i < 8; i++) all.Encapsulate(Corner(i));
                return all;
            }
        }
        public Bounds localBounds { get => this is MeshRenderer ? GetComponent<MeshFilter>()?.sharedMesh?.bounds ?? default : m_AABB; set => m_AABB = value; }
    }

    public sealed class MeshRenderer : Renderer { }
    public sealed class MeshFilter : Component { internal Mesh m_Mesh; public Mesh sharedMesh { get => m_Mesh; set => m_Mesh = value; } }
    public sealed class SkinnedMeshRenderer : Renderer
    {
        internal Mesh m_Mesh;
        internal Transform[] m_Bones = new Transform[0];
        internal Transform m_RootBone;
        internal float[] m_BlendShapeWeights = new float[0];
        internal SkinQuality m_Quality;
        internal bool m_SkinnedMotionVectors = true, m_UpdateWhenOffscreen;
        public Mesh sharedMesh { get => m_Mesh; set => m_Mesh = value; }
        public Transform[] bones { get => (Transform[])m_Bones.Clone(); set => m_Bones = (Transform[])value.Clone(); }
        public Transform rootBone { get => m_RootBone; set => m_RootBone = value; }
        public SkinQuality quality { get => m_Quality; set => m_Quality = value; }
        public bool skinnedMotionVectors { get => m_SkinnedMotionVectors; set => m_SkinnedMotionVectors = value; }
        public bool updateWhenOffscreen { get => m_UpdateWhenOffscreen; set => m_UpdateWhenOffscreen = value; }
        public bool forceMatrixRecalculationPerRender { get; set; }
        void Check(int index) { if (!m_Mesh || index < 0 || index >= m_Mesh.blendShapeCount) throw new ArgumentOutOfRangeException(nameof(index), "Array index (" + index + ") is out of bounds (size=" + (m_Mesh ? m_Mesh.blendShapeCount : 0) + ")"); }
        public float GetBlendShapeWeight(int index) { Check(index); return index < m_BlendShapeWeights.Length ? m_BlendShapeWeights[index] : 0; }
        public void SetBlendShapeWeight(int index, float value) { Check(index); if (index >= m_BlendShapeWeights.Length) Array.Resize(ref m_BlendShapeWeights, index + 1); m_BlendShapeWeights[index] = value; }
        /// <summary>The bones place the vertices. The result is relative to the position and rotation of the object, and with <paramref name="useScale"/> also to its scale.</summary>
        public void BakeMesh(Mesh mesh, bool useScale = false)
        {
            if (m_Mesh.m_Shapes.Any(s => s.Frames.Count > 1)) throw new NotSupportedException();
            PokoFields.CopyAll(m_Mesh, mesh);
            mesh.m_Shapes = new List<Mesh.Shape>(); mesh.m_BindPose = new Matrix4x4[0]; mesh.m_BonesPerVertex = new byte[0]; mesh.m_Weights = new BoneWeight1[0];
            var vertices = m_Mesh.vertices;
            for (var i = 0; i < m_Mesh.blendShapeCount; i++)
                for (var v = 0; v < vertices.Length; v++) vertices[v] += m_Mesh.m_Shapes[i].Frames[0].Vertices[v] * (GetBlendShapeWeight(i) / m_Mesh.m_Shapes[i].Frames[0].Weight);
            var back = Matrix4x4.TRS(transform.position, transform.rotation, useScale ? transform.lossyScale : Vector3.one).inverse;
            var place = m_Bones.Select((b, i) => i < m_Mesh.m_BindPose.Length ? back * b.localToWorldMatrix * m_Mesh.m_BindPose[i] : back).ToArray();
            for (int v = 0, at = 0; v < vertices.Length; v++)
            {
                var sum = Vector3.zero;
                for (var k = 0; k < m_Mesh.m_BonesPerVertex[v]; k++, at++) sum += place[m_Mesh.m_Weights[at].boneIndex].MultiplyPoint3x4(vertices[v]) * m_Mesh.m_Weights[at].weight;
                vertices[v] = sum;
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }
    }

    // ---------------------------------------------------------------- animation

    public class Motion : Object { }
    public sealed class AnimationClip : Motion
    {
        internal sealed class Curve { public string path, attribute; public Type Kind; public AnimationCurve curve; }
        internal sealed class Swap { public string path, attribute; public Type Kind; public List<UnityEditor.ObjectReferenceKeyframe> keys; }
        internal List<Curve> m_FloatCurves = new List<Curve>();
        internal List<Swap> m_PPtrCurves = new List<Swap>();
        internal float m_SampleRate = 60;
        internal bool m_LoopTime;
        // without any curve Unity says one second
        public float length => m_FloatCurves.Count + m_PPtrCurves.Count == 0 ? 1 : m_FloatCurves.SelectMany(c => c.curve.keys).Select(k => k.time).Concat(m_PPtrCurves.SelectMany(c => c.keys).Select(k => k.time)).DefaultIfEmpty(0).Max();
        public float frameRate { get => m_SampleRate; set => m_SampleRate = value; }
        public bool isLooping => m_LoopTime;
    }

    public class RuntimeAnimatorController : Object { public virtual AnimationClip[] animationClips => new AnimationClip[0]; }
    public sealed class AnimatorOverrideController : RuntimeAnimatorController
    {
        internal RuntimeAnimatorController m_Controller;
        public RuntimeAnimatorController runtimeAnimatorController { get => m_Controller; set => m_Controller = value; }
        public override AnimationClip[] animationClips => m_Controller ? m_Controller.animationClips : new AnimationClip[0];
    }
    public struct HumanBone { public string boneName, humanName; }
    public struct HumanDescription { public HumanBone[] human; }
    public sealed class Avatar : Object
    {
        internal HumanDescription m_HumanDescription;
        public bool isHuman => m_HumanDescription.human != null;
        public HumanDescription humanDescription => m_HumanDescription;
    }

    public sealed class Animator : Behaviour
    {
        internal Avatar m_Avatar;
        internal RuntimeAnimatorController m_Controller;
        internal AnimatorUpdateMode m_UpdateMode;
        internal AnimatorCullingMode m_CullingMode;
        internal bool m_ApplyRootMotion;
        public Avatar avatar { get => m_Avatar; set => m_Avatar = value; }
        public RuntimeAnimatorController runtimeAnimatorController { get => m_Controller; set => m_Controller = value; }
        public AnimatorUpdateMode updateMode { get => m_UpdateMode; set => m_UpdateMode = value; }
        public AnimatorCullingMode cullingMode { get => m_CullingMode; set => m_CullingMode = value; }
        public bool applyRootMotion { get => m_ApplyRootMotion; set => m_ApplyRootMotion = value; }
        public bool isHuman => m_Avatar && m_Avatar.isHuman;
        public bool isInitialized => true;
        // it plays nothing. What an animator shows is worked out by TestAvatar
        public AnimatorControllerParameter[] parameters => m_Controller is UnityEditor.Animations.AnimatorController c ? c.parameters : new AnimatorControllerParameter[0];
        public Transform GetBoneTransform(HumanBodyBones bone) => m_Avatar.m_HumanDescription.human.Where(h => h.humanName == bone.ToString()).Select(h => GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == h.boneName)).FirstOrDefault();
        public bool IsParameterControlledByCurve(string name) => false;
        public bool IsParameterControlledByCurve(int id) => false;
        public void SetBool(string name, bool value) { }
        /// <summary>What the tool has set, by number.</summary>
        internal static readonly Dictionary<int, float> Set = new Dictionary<int, float>();
        public void SetBool(int id, bool value) => Set[id] = value ? 1 : 0;
        public void SetFloat(string name, float value) { }
        public void SetFloat(int id, float value) => Set[id] = value;
        public void SetInteger(string name, int value) { }
        public void SetInteger(int id, int value) => Set[id] = value;
        public void Rebind() { }
        public void Update(float deltaTime) => Camera.Moment();
    }

    public sealed class AnimatorControllerParameter
    {
        internal string m_Name = "";
        internal AnimatorControllerParameterType m_Type = AnimatorControllerParameterType.Float;
        internal float m_DefaultFloat;
        internal int m_DefaultInt;
        internal bool m_DefaultBool;
        public string name { get => m_Name; set => m_Name = value; }
        public int nameHash => m_Name.GetHashCode();
        public AnimatorControllerParameterType type { get => m_Type; set => m_Type = value; }
        public float defaultFloat { get => m_DefaultFloat; set => m_DefaultFloat = value; }
        public int defaultInt { get => m_DefaultInt; set => m_DefaultInt = value; }
        public bool defaultBool { get => m_DefaultBool; set => m_DefaultBool = value; }
    }

    public class StateMachineBehaviour : ScriptableObject { }

    // ---------------------------------------------------------------- the rest

    public static class Debug
    {
        public static void Log(object message) { }
        public static void Log(object message, Object context) { }
        public static void LogWarning(object message) { }
        public static void LogWarning(object message, Object context) { }
        public static void LogError(object message) => throw new InvalidOperationException("LogError: " + message);
        /// <summary>Errors that a test expects are collected here. Without it every one of them fails the test.</summary>
        internal static List<Exception> Expected;
        public static void LogException(Exception exception) { if (Expected == null) throw new InvalidOperationException("LogException: " + exception, exception); Expected.Add(exception); }
    }

    public static class Application
    {
        /// <summary>A computer that only builds is never asked for updates.</summary>
        internal static bool Batch = true;
        public static bool isBatchMode => Batch;
        public static bool isPlaying => false;
        public static string dataPath => System.IO.Path.GetFullPath("Assets").Replace('\\', '/');
        public static string unityVersion => "2022.3.22f1";
        public static SystemLanguage systemLanguage => SystemLanguage.English;
        public static void OpenURL(string url) => throw new NotSupportedException();
    }

    public static class SystemInfo
    {
        public static int systemMemorySize => 16384;
        public static int graphicsMemorySize => GraphicsCard.On ? 4096 : 0;
        public static string graphicsDeviceName => "Null Device";
        public static GraphicsDeviceType graphicsDeviceType => GraphicsDeviceType.Direct3D11;
        public static bool supportsAsyncGPUReadback => false;
        public static bool supportsGpuRecorder => GraphicsCard.On;
        public static bool SupportsTextureFormat(TextureFormat format) => GraphicsCard.On;
        public static bool SupportsRenderTextureFormat(RenderTextureFormat format) => GraphicsCard.On;
    }

    public static class JsonUtility
    {
        public static string ToJson(object obj) => ToJson(obj, false);
        // the text only has to be different for different values, so what was written is found again by it
        static readonly Dictionary<string, object> Written = new Dictionary<string, object>();
        public static string ToJson(object obj, bool prettyPrint) { var text = obj.GetType().Name + " " + PokoFields.Text(obj); Written[text] = PokoFields.Copy(obj); return text; }
        public static T FromJson<T>(string json) => Written.TryGetValue(json, out var o) && o is T ? (T)PokoFields.Copy(o) : throw new ArgumentException("JSON parse error");
        public static void FromJsonOverwrite(string json, object objectToOverwrite) => throw new NotSupportedException();
    }
}

namespace UnityEngine.Rendering
{
    public struct ShaderTagId
    {
        public static readonly ShaderTagId none = default;
        readonly string _name;
        public string name => _name ?? "";
        public ShaderTagId(string name) { _name = name; }
        public static bool operator ==(ShaderTagId a, ShaderTagId b) => a.name == b.name;
        public static bool operator !=(ShaderTagId a, ShaderTagId b) => !(a == b);
        public override bool Equals(object o) => o is ShaderTagId t && t == this;
        public override int GetHashCode() => name.GetHashCode();
    }
}

namespace UnityEngine.Profiling
{
    public static class Profiler { public static long GetTotalAllocatedMemoryLong() => 0; }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        internal int Number;
        public string path => "Assets/Scene" + Number + ".unity";
        public string name => "Scene" + Number;
        public bool isLoaded => IsValid();
        public bool IsValid() => Number > 0;
        public GameObject[] GetRootGameObjects() { var n = Number; return SceneManager.Roots.Where(g => g.Place.Number == n).ToArray(); }
        public static bool operator ==(Scene a, Scene b) => a.Number == b.Number;
        public static bool operator !=(Scene a, Scene b) => a.Number != b.Number;
        public override bool Equals(object o) => o is Scene s && s == this;
        public override int GetHashCode() => Number;
    }

    public static class SceneManager
    {
        internal static readonly Scene Main = new Scene { Number = 1 };
        internal static readonly List<GameObject> Roots = new List<GameObject>();
        public static int sceneCount => 1;
        public static Scene GetSceneAt(int index) => Main;
        public static void MoveGameObjectToScene(GameObject go, Scene scene) => go.Place = scene;
    }
}

namespace UnityEngine
{
    public class AsyncOperation { public event Action<AsyncOperation> completed; internal void Complete() => completed?.Invoke(this); }
}

namespace UnityEngine.Networking
{
    public sealed class DownloadHandler { public string text { get; internal set; } }
    public sealed class UnityWebRequestAsyncOperation : AsyncOperation { }
    /// <summary>Never goes anywhere. A test decides what comes back, and when.</summary>
    public sealed class UnityWebRequest : IDisposable
    {
        public enum Result { InProgress = 0, Success = 1, ConnectionError = 2, ProtocolError = 3, DataProcessingError = 4 }
        internal static readonly List<UnityWebRequest> Sent = new List<UnityWebRequest>();
        readonly UnityWebRequestAsyncOperation _work = new UnityWebRequestAsyncOperation();
        internal string Url;
        internal bool Disposed;
        public int timeout { get; set; }
        public Result result { get; private set; }
        public DownloadHandler downloadHandler { get; } = new DownloadHandler();
        public static UnityWebRequest Get(string uri) => new UnityWebRequest { Url = uri };
        public UnityWebRequestAsyncOperation SendWebRequest() { Sent.Add(this); return _work; }
        /// <summary>Null stands for a computer without a connection.</summary>
        internal void Answer(string text) { result = text != null ? Result.Success : Result.ConnectionError; downloadHandler.text = text; _work.Complete(); }
        public void Dispose() => Disposed = true;
    }
}
