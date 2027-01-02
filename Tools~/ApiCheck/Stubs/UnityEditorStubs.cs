// Minimal signature-only Unity 2022.3 LTS UnityEditor API stubs for offline compilation checks.
// Do NOT add members that do not exist in Unity 2022.3 LTS.
using System;
using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Method)] public sealed class InitializeOnLoadMethodAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public sealed class MenuItem : Attribute { public MenuItem(string itemName) { } }
    [AttributeUsage(AttributeTargets.Class)] public sealed class CustomEditor : Attribute { public CustomEditor(Type inspectedType) { } }

    public enum BuildTarget { StandaloneWindows64 = 19, Android = 13, iOS = 9 }
    public enum TextureCompressionQuality { Fast = 0, Normal = 50, Best = 100 }
    public enum TextureImporterType { Default = 0, NormalMap = 1 }
    public enum TextureImporterAlphaSource { None = 0, FromInput = 1, FromGrayScale = 2 }
    public enum SerializedPropertyType { Generic = 0, Integer = 1, Boolean = 2, Float = 3, String = 4, Color = 5, ObjectReference = 6, LayerMask = 7, Enum = 8, Vector2 = 9, Vector3 = 10, Vector4 = 11, Rect = 12, ArraySize = 13, Character = 14, AnimationCurve = 15, Bounds = 16, Gradient = 17, Quaternion = 18, ExposedReference = 19, FixedBufferSize = 20, Vector2Int = 21, Vector3Int = 22, RectInt = 23, BoundsInt = 24, ManagedReference = 25, Hash128 = 26 }
    public enum MouseCursor { Arrow = 0, ResizeHorizontal = 3, Link = 4 }
    public enum DragAndDropVisualMode { None = 0, Copy = 1, Link = 2, Generic = 4, Move = 16, Rejected = 32 }
    public enum MessageType { None = 0, Info = 1, Warning = 2, Error = 3 }
    public enum PlayModeStateChange { EnteredEditMode = 0, ExitingEditMode = 1, EnteredPlayMode = 2, ExitingPlayMode = 3 }

#if !POKO_FUNCTIONAL
    public class Editor : ScriptableObject
    {
        public Object target => throw new NotSupportedException();
        public virtual void OnInspectorGUI() { }
        public virtual bool UseDefaultMargins() => true;
        public virtual bool RequiresConstantRepaint() => false;
        public void Repaint() => throw new NotSupportedException();
    }

    public class EditorWindow : ScriptableObject
    {
        public static EditorWindow mouseOverWindow => throw new NotSupportedException();
        public GUIContent titleContent { get; set; }
        public Vector2 minSize { get; set; }
        public Vector2 maxSize { get; set; }
        public Rect position { get; set; }
        public bool wantsMouseMove { get; set; }
        public bool wantsMouseEnterLeaveWindow { get; set; }
        public static T GetWindow<T>(string title = null, bool focus = true) where T : EditorWindow => throw new NotSupportedException();
        public void Show() => throw new NotSupportedException();
        public void Repaint() => throw new NotSupportedException();
        public void Focus() => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class EditorApplication
    {
        public static bool isPlaying => throw new NotSupportedException();
        public static bool isPlayingOrWillChangePlaymode => throw new NotSupportedException();
        public static double timeSinceStartup => throw new NotSupportedException();
        public static event Action update;
        public static event Action hierarchyChanged;
        public static event Action projectChanged;
        public static event Action quitting;
        public static event Action<PlayModeStateChange> playModeStateChanged;
        public static void QueuePlayerLoopUpdate() => throw new NotSupportedException();
        public static Action delayCall;
    }
#endif

    public static class AssemblyReloadEvents
    {
        public static event Action beforeAssemblyReload;
        public static event Action afterAssemblyReload;
    }

#if !POKO_FUNCTIONAL
    public static class PlayerSettings { public static ColorSpace colorSpace => throw new NotSupportedException(); }

    public sealed class SceneView : EditorWindow
    {
        public static SceneView lastActiveSceneView => throw new NotSupportedException();
        public void FrameSelected() => throw new NotSupportedException();
    }
#endif
#if !POKO_FUNCTIONAL
    public static class AssetPreview
    {
        public static void SetPreviewTextureCacheSize(int size) => throw new NotSupportedException();
        public static Texture2D GetAssetPreview(Object asset) => throw new NotSupportedException();
        public static Texture2D GetMiniThumbnail(Object obj) => throw new NotSupportedException();
        public static bool IsLoadingAssetPreview(int instanceID) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public sealed class GenericMenu
    {
        public delegate void MenuFunction();
        public void AddItem(GUIContent content, bool on, MenuFunction func) => throw new NotSupportedException();
        public void AddDisabledItem(GUIContent content) => throw new NotSupportedException();
        public void AddSeparator(string path) => throw new NotSupportedException();
        public void ShowAsContext() => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class EditorUserBuildSettings { public static BuildTarget activeBuildTarget => throw new NotSupportedException(); }
    public static class EditorPrefs
    {
        public static bool HasKey(string key) => throw new NotSupportedException();
        public static int GetInt(string key, int defaultValue = 0) => throw new NotSupportedException();
        public static void SetInt(string key, int value) => throw new NotSupportedException();
        public static string GetString(string key, string defaultValue = "") => throw new NotSupportedException();
        public static void SetString(string key, string value) => throw new NotSupportedException();
        public static bool GetBool(string key, bool defaultValue = false) => throw new NotSupportedException();
        public static void SetBool(string key, bool value) => throw new NotSupportedException();
    }
    public static class SessionState
    {
        public static string GetString(string key, string defaultValue) => throw new NotSupportedException();
        public static void SetString(string key, string value) => throw new NotSupportedException();
        public static int GetInt(string key, int defaultValue) => throw new NotSupportedException();
        public static void SetInt(string key, int value) => throw new NotSupportedException();
        public static void EraseInt(string key) => throw new NotSupportedException();
        public static bool GetBool(string key, bool defaultValue) => throw new NotSupportedException();
        public static void SetBool(string key, bool value) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public struct EditorCurveBinding
    {
        public string path;
        public Type type;
        public string propertyName;
        public bool isPPtrCurve;
        public static EditorCurveBinding FloatCurve(string inPath, Type inType, string inPropertyName) => throw new NotSupportedException();
    }
    public struct ObjectReferenceKeyframe { public float time; public Object value; }

    public static class AnimationUtility
    {
        public enum TangentMode { Free = 0, Auto = 1, Linear = 2, Constant = 3, ClampedAuto = 4 }
        public static string CalculateTransformPath(Transform targetTransform, Transform root) => throw new NotSupportedException();
        public static EditorCurveBinding[] GetCurveBindings(AnimationClip clip) => throw new NotSupportedException();
        public static EditorCurveBinding[] GetObjectReferenceCurveBindings(AnimationClip clip) => throw new NotSupportedException();
        public static AnimationCurve GetEditorCurve(AnimationClip clip, EditorCurveBinding binding) => throw new NotSupportedException();
        public static void SetEditorCurve(AnimationClip clip, EditorCurveBinding binding, AnimationCurve curve) => throw new NotSupportedException();
        public static void SetEditorCurves(AnimationClip clip, EditorCurveBinding[] bindings, AnimationCurve[] curves) => throw new NotSupportedException();
        public static ObjectReferenceKeyframe[] GetObjectReferenceCurve(AnimationClip clip, EditorCurveBinding binding) => throw new NotSupportedException();
        public static void SetObjectReferenceCurve(AnimationClip clip, EditorCurveBinding binding, ObjectReferenceKeyframe[] keyframes) => throw new NotSupportedException();
        public static Object GetAnimatedObject(GameObject root, EditorCurveBinding binding) => throw new NotSupportedException();
        public static void SetKeyLeftTangentMode(AnimationCurve curve, int index, TangentMode tangentMode) => throw new NotSupportedException();
        public static void SetKeyRightTangentMode(AnimationCurve curve, int index, TangentMode tangentMode) => throw new NotSupportedException();
        public static bool GetFloatValue(GameObject rootObject, EditorCurveBinding binding, out float data) => throw new NotSupportedException();
    }

    public static class AssetDatabase
    {
        public static string GetAssetPath(Object assetObject) => throw new NotSupportedException();
        public static string GUIDToAssetPath(string guid) => throw new NotSupportedException();
        public static T LoadAssetAtPath<T>(string assetPath) where T : Object => throw new NotSupportedException();
        public static Object LoadMainAssetAtPath(string assetPath) => throw new NotSupportedException();
        public static bool IsValidFolder(string path) => throw new NotSupportedException();
        public static string[] GetSubFolders(string path) => throw new NotSupportedException();
        public static string CreateFolder(string parentFolder, string newFolderName) => throw new NotSupportedException();
        public static void CreateAsset(Object asset, string path) => throw new NotSupportedException();
        public static void AddObjectToAsset(Object objectToAdd, Object assetObject) => throw new NotSupportedException();
        public static void SaveAssetIfDirty(Object obj) => throw new NotSupportedException();
        public static string GenerateUniqueAssetPath(string path) => throw new NotSupportedException();
        public static bool DeleteAsset(string path) => throw new NotSupportedException();
        public static bool MoveAssetToTrash(string path) => throw new NotSupportedException();
        public static void ImportAsset(string path) => throw new NotSupportedException();
        public static string[] GetDependencies(string pathName, bool recursive) => throw new NotSupportedException();
        public static void StartAssetEditing() => throw new NotSupportedException();
        public static void StopAssetEditing() => throw new NotSupportedException();
        public static string[] FindAssets(string filter, string[] searchInFolders = null) => throw new NotSupportedException();
        public static void Refresh() => throw new NotSupportedException();
        public static Hash128 GetAssetDependencyHash(string path) => throw new NotSupportedException();
        public static Texture GetCachedIcon(string path) => throw new NotSupportedException();
        public static bool TryGetGUIDAndLocalFileIdentifier(Object obj, out string guid, out long localId) => throw new NotSupportedException();
    }

    public class AssetImporter : Object
    {
        public static AssetImporter GetAtPath(string path) => throw new NotSupportedException();
    }

    public sealed class TextureImporter : AssetImporter
    {
        public TextureImporterType textureType { get; set; }
        public TextureImporterAlphaSource alphaSource { get; set; }
        public bool alphaIsTransparency { get; set; }
        public bool convertToNormalmap { get; set; }
        public bool mipMapsPreserveCoverage { get; set; }
        public bool fadeout { get; set; }
        public void GetSourceTextureWidthAndHeight(out int width, out int height) => throw new NotSupportedException();
    }

    public struct GlobalObjectId
    {
        public ulong targetObjectId => throw new NotSupportedException();
        public static GlobalObjectId GetGlobalObjectIdSlow(Object targetObject) => throw new NotSupportedException();
        public static bool TryParse(string stringValue, out GlobalObjectId id) => throw new NotSupportedException();
        public override string ToString() => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public sealed class SerializedProperty : IDisposable
    {
        public string name => throw new NotSupportedException();
        public string propertyPath => throw new NotSupportedException();
        public SerializedPropertyType propertyType => throw new NotSupportedException();
        public string arrayElementType => throw new NotSupportedException();
        public string managedReferenceFullTypename => throw new NotSupportedException();
        public bool isArray => throw new NotSupportedException();
        public int arraySize { get; set; }
        public bool boolValue { get; set; }
        public int intValue { get; set; }
        public float floatValue { get; set; }
        public string stringValue { get; set; }
        public Vector3 vector3Value { get; set; }
        public AnimationCurve animationCurveValue { get; set; }
        public Object objectReferenceValue { get; set; }
        public object boxedValue { get; set; }
        public int objectReferenceInstanceIDValue => throw new NotSupportedException();
        public bool Next(bool enterChildren) => throw new NotSupportedException();
        public SerializedProperty FindPropertyRelative(string relativePropertyPath) => throw new NotSupportedException();
        public SerializedProperty GetArrayElementAtIndex(int index) => throw new NotSupportedException();
        public void DeleteArrayElementAtIndex(int index) => throw new NotSupportedException();
        public void Dispose() => throw new NotSupportedException();
    }

    public sealed class SerializedObject : IDisposable
    {
        public SerializedObject(Object obj) { }
        public SerializedProperty GetIterator() => throw new NotSupportedException();
        public SerializedProperty FindProperty(string propertyPath) => throw new NotSupportedException();
        public bool ApplyModifiedProperties() => throw new NotSupportedException();
        public bool ApplyModifiedPropertiesWithoutUndo() => throw new NotSupportedException();
        public void Update() => throw new NotSupportedException();
        public void Dispose() => throw new NotSupportedException();
    }

    public static class EditorUtility
    {
        public static bool IsPersistent(Object target) => throw new NotSupportedException();
        public static void CopySerialized(Object source, Object dest) => throw new NotSupportedException();
        public static Object[] CollectDependencies(Object[] roots) => throw new NotSupportedException();
        public static GameObject CreateGameObjectWithHideFlags(string name, HideFlags flags, params Type[] components) => throw new NotSupportedException();
        public static void CompressTexture(Texture2D texture, TextureFormat format, TextureCompressionQuality quality) => throw new NotSupportedException();
        public static void DisplayProgressBar(string title, string info, float progress) => throw new NotSupportedException();
        public static void ClearProgressBar() => throw new NotSupportedException();
        public static bool DisplayDialog(string title, string message, string ok, string cancel = null) => throw new NotSupportedException();
        public static int DisplayDialogComplex(string title, string message, string ok, string cancel, string alt) => throw new NotSupportedException();
        public static Object InstanceIDToObject(int instanceID) => throw new NotSupportedException();
        public static int GetDirtyCount(Object target) => throw new NotSupportedException();
        public static void SetDirty(Object target) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class Undo
    {
        public delegate void UndoRedoCallback();
        public static UndoRedoCallback undoRedoPerformed;
        public static void ClearUndo(Object identifier) => throw new NotSupportedException();
        public static void RegisterCreatedObjectUndo(Object objectToUndo, string name) => throw new NotSupportedException();
        public static void RecordObject(Object objectToUndo, string name) => throw new NotSupportedException();
        public static T AddComponent<T>(GameObject gameObject) where T : Component => throw new NotSupportedException();
        public static void DestroyObjectImmediate(Object objectToUndo) => throw new NotSupportedException();
    }

    public static class PrefabUtility
    {
        public static bool IsAnyPrefabInstanceRoot(GameObject instance) => throw new NotSupportedException();
        public static bool IsPartOfAnyPrefab(Object componentOrGameObject) => throw new NotSupportedException();
        public static void RecordPrefabInstancePropertyModifications(Object targetObject) => throw new NotSupportedException();
    }
#endif

    public static class Selection
    {
        public static Object activeObject { get; set; }
        public static GameObject activeGameObject { get; set; }
        public static Object[] objects { get; set; }
    }

#if !POKO_FUNCTIONAL
    public static class DragAndDrop
    {
        public static Object[] objectReferences { get; set; }
        public static DragAndDropVisualMode visualMode { get; set; }
        public static void AcceptDrag() => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public sealed class SceneVisibilityManager
    {
        public static SceneVisibilityManager instance => throw new NotSupportedException();
        public void Show(GameObject gameObject, bool includeDescendants) => throw new NotSupportedException();
        public void Hide(GameObject gameObject, bool includeDescendants) => throw new NotSupportedException();
        public bool IsHidden(GameObject gameObject, bool includeDescendants) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class EditorGUI
    {
        public sealed class DisabledScope : IDisposable { public DisabledScope(bool disabled) { } public void Dispose() { } }
        public static void DrawRect(Rect rect, Color color) => throw new NotSupportedException();
        public static void AddCursorRect(Rect position, MouseCursor mouse) => throw new NotSupportedException();
        public static Object ObjectField(Rect position, Object obj, Type objType, bool allowSceneObjects) => throw new NotSupportedException();
        public static string TextField(Rect position, string text, GUIStyle style) => throw new NotSupportedException();
        public static void FocusTextInControl(string name) => throw new NotSupportedException();
        public static void BeginChangeCheck() => throw new NotSupportedException();
        public static bool EndChangeCheck() => throw new NotSupportedException();
    }
#endif

    public static class ShaderUtil
    {
        public static bool allowAsyncCompilation { get; set; }
    }

#if !POKO_FUNCTIONAL
    public static class EditorGUILayout
    {
        public sealed class ScrollViewScope : IDisposable
        {
            public Vector2 scrollPosition;
            public ScrollViewScope(Vector2 scrollPosition, params GUILayoutOption[] options) { }
            public ScrollViewScope(Vector2 scrollPosition, bool alwaysShowHorizontal, bool alwaysShowVertical, GUIStyle horizontalScrollbar, GUIStyle verticalScrollbar, GUIStyle background, params GUILayoutOption[] options) { }
            public void Dispose() { }
        }
        public static Rect BeginHorizontal(GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static Rect BeginHorizontal(params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void EndHorizontal() => throw new NotSupportedException();
        public static Rect BeginVertical(GUIStyle style, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static Rect BeginVertical(params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void EndVertical() => throw new NotSupportedException();
        public static void HelpBox(string message, MessageType type) => throw new NotSupportedException();
        public static Object ObjectField(Object obj, Type objType, bool allowSceneObjects, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static Object ObjectField(string label, Object obj, Type objType, bool allowSceneObjects, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static bool Toggle(bool value, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static int Popup(int selectedIndex, string[] displayedOptions, params GUILayoutOption[] options) => throw new NotSupportedException();
        public static void BeginChangeCheck() => throw new NotSupportedException();
        public static bool EndChangeCheck() => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class EditorGUIUtility
    {
        public static bool isProSkin => throw new NotSupportedException();
        public static Texture2D whiteTexture => throw new NotSupportedException();
        public static string systemCopyBuffer { get; set; }
        public static void PingObject(Object obj) => throw new NotSupportedException();
        public static void AddCursorRect(Rect position, MouseCursor mouse) => throw new NotSupportedException();
        public static float singleLineHeight => throw new NotSupportedException();
        public static GUIContent IconContent(string name) => throw new NotSupportedException();
        public static GUIContent ObjectContent(Object obj, Type type) => throw new NotSupportedException();
        public static Texture2D FindTexture(string name) => throw new NotSupportedException();
    }
#endif

#if !POKO_FUNCTIONAL
    public static class EditorStyles
    {
        public static GUIStyle label => throw new NotSupportedException();
        public static GUIStyle boldLabel => throw new NotSupportedException();
        public static GUIStyle miniLabel => throw new NotSupportedException();
        public static GUIStyle wordWrappedLabel => throw new NotSupportedException();
        public static GUIStyle textField => throw new NotSupportedException();
        public static GUIStyle foldout => throw new NotSupportedException();
        public static GUIStyle toolbarSearchField => throw new NotSupportedException();
    }
#endif
}

#if !POKO_FUNCTIONAL
namespace UnityEditor.Compilation
{
    public static class CompilationPipeline
    {
        public static string GetAssemblyDefinitionFilePathFromAssemblyName(string assemblyName) => throw new NotSupportedException();
    }
}
#endif

namespace UnityEditor.SceneManagement
{
#if !POKO_FUNCTIONAL
    public sealed class PrefabStage : ScriptableObject
    {
        public GameObject prefabContentsRoot => throw new NotSupportedException();
        public string assetPath => throw new NotSupportedException();
    }

    public static class PrefabStageUtility
    {
        public static PrefabStage GetCurrentPrefabStage() => throw new NotSupportedException();
    }

    public static class EditorSceneManager
    {
        public static Scene NewPreviewScene() => throw new NotSupportedException();
        public static void ClosePreviewScene(Scene scene) => throw new NotSupportedException();
        public static bool MarkSceneDirty(Scene scene) => throw new NotSupportedException();
        public delegate void SceneSavedCallback(Scene scene);
        public static event SceneSavedCallback sceneSaved;
    }
#endif
}

namespace UnityEditor.PackageManager
{
#if !POKO_FUNCTIONAL
    public sealed class PackageInfo
    {
        public string version { get; }
        public string name { get; }
        public static PackageInfo FindForAssetPath(string assetPath) => throw new NotSupportedException();
        public static PackageInfo FindForAssembly(System.Reflection.Assembly assembly) => throw new NotSupportedException();
        public static PackageInfo[] GetAllRegisteredPackages() => throw new NotSupportedException();
    }
#endif
}

namespace UnityEditorInternal
{
#if !POKO_FUNCTIONAL
    public static class InternalEditorUtility
    {
        public static void RepaintAllViews() => throw new NotSupportedException();
    }
#endif
}

#if !POKO_FUNCTIONAL
namespace UnityEditor.Animations
{
    public enum AnimatorLayerBlendingMode { Override = 0, Additive = 1 }
    public enum BlendTreeType { Simple1D = 0, SimpleDirectional2D = 1, FreeformDirectional2D = 2, FreeformCartesian2D = 3, Direct = 4 }
    public enum AnimatorConditionMode { If = 1, IfNot = 2, Greater = 3, Less = 4, Equals = 6, NotEqual = 7 }

    public struct AnimatorCondition { public AnimatorConditionMode mode; public string parameter; public float threshold; }
    public struct ChildMotion { public Motion motion; public float threshold; public float timeScale; public string directBlendParameter; }
    public struct ChildAnimatorState { public AnimatorState state; public Vector3 position; }
    public struct ChildAnimatorStateMachine { public AnimatorStateMachine stateMachine; public Vector3 position; }

    public class AnimatorTransitionBase : Object
    {
        public AnimatorState destinationState { get; set; }
        public bool isExit { get; set; }
        public bool mute { get; set; }
        public bool solo { get; set; }
        public AnimatorCondition[] conditions { get; set; }
    }

    public sealed class AnimatorStateTransition : AnimatorTransitionBase
    {
        public bool hasExitTime { get; set; }
        public float exitTime { get; set; }
        public float duration { get; set; }
        public bool canTransitionToSelf { get; set; }
    }

    public sealed class AnimatorTransition : AnimatorTransitionBase { }

    public sealed class BlendTree : Motion
    {
        public BlendTreeType blendType { get; set; }
        public string blendParameter { get; set; }
        public string blendParameterY { get; set; }
        public bool useAutomaticThresholds { get; set; }
        public ChildMotion[] children { get; set; }
    }

    public sealed class AnimatorState : Object
    {
        public Motion motion { get; set; }
        public bool writeDefaultValues { get; set; }
        public string mirrorParameter { get; set; }
        public bool mirrorParameterActive { get; set; }
        public bool cycleOffsetParameterActive { get; set; }
        public string cycleOffsetParameter { get; set; }
        public bool speedParameterActive { get; set; }
        public string speedParameter { get; set; }
        public bool timeParameterActive { get; set; }
        public string timeParameter { get; set; }
        public AnimatorStateTransition[] transitions { get; set; }
        public StateMachineBehaviour[] behaviours { get; set; }
    }

    public sealed class AnimatorStateMachine : Object
    {
        public ChildAnimatorState[] states { get; set; }
        public ChildAnimatorStateMachine[] stateMachines { get; set; }
        public AnimatorState defaultState { get; set; }
        public AnimatorStateTransition[] anyStateTransitions { get; set; }
        public AnimatorTransition[] entryTransitions { get; set; }
        public StateMachineBehaviour[] behaviours { get; set; }
        public AnimatorTransition[] GetStateMachineTransitions(AnimatorStateMachine sourceStateMachine) => throw new NotSupportedException();
    }

    public sealed class AnimatorControllerLayer
    {
        public string name { get; set; }
        public AnimatorStateMachine stateMachine { get; set; }
        public float defaultWeight { get; set; }
        public AnimatorLayerBlendingMode blendingMode { get; set; }
        public Object avatarMask { get; set; }
        public bool iKPass { get; set; }
        public int syncedLayerIndex { get; set; }
        public Motion GetOverrideMotion(AnimatorState state) => throw new NotSupportedException();
        public void SetOverrideMotion(AnimatorState state, Motion motion) => throw new NotSupportedException();
    }

    public sealed class AnimatorController : RuntimeAnimatorController
    {
        public AnimatorControllerLayer[] layers { get; set; }
        public AnimatorControllerParameter[] parameters { get; set; }
    }
}
#endif
