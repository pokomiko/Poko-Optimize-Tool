using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace PokoOptimizedTool
{
    /// <summary>Tools > Poko Optimized Tool. Works with every avatar in the open scenes, also without the component.</summary>
    internal sealed class PokoWindow : EditorWindow
    {
        const string Pref = "PokoOptimizedTool.Settings";

        [SerializeField] GameObject _avatar, _outfit;
        [SerializeField] PokoSettings _settings = new PokoSettings { Mode = PokoMode.CreateClone };
        [SerializeField] bool _loaded;
        [SerializeField] Vector2 _scroll;
        PokoPanel _panel;

        /// <summary>Settings were changed in this window before, in any project.</summary>
        internal static bool WasUsed => EditorPrefs.HasKey(Pref);

        [MenuItem("Tools/Poko Optimized Tool")]
        static void Open()
        {
            var w = GetWindow<PokoWindow>();
            w.minSize = new Vector2(380, 420);
        }

        void OnEnable()
        {
            titleContent = new GUIContent(PokoInfo.Title, PokoStyle.Logo);
            wantsMouseMove = true;
            wantsMouseEnterLeaveWindow = true;
            // the last settings are only read for a new window; an open one keeps its own
            if (!_loaded)
            {
                _loaded = true;
                var saved = EditorPrefs.GetString(Pref, "");
                if (saved.Length > 0) JsonUtility.FromJsonOverwrite(saved, _settings);
                _settings.Mode = PokoMode.CreateClone;
                _settings.Excluded.Clear(); _settings.KeptTextures.Clear();
            }
            if (!_avatar) _avatar = FromSelection();
            _panel = null;
        }

        static GameObject FromSelection()
        {
            var g = Selection.activeGameObject;
            var d = g ? g.GetComponentInParent<VRCAvatarDescriptor>(true) : null;
            return d && d.gameObject.scene.IsValid() ? d.gameObject : null;
        }

        void Save()
        {
            // references to objects can not be stored in the settings of the editor
            var s = _settings.Copy();
            s.Excluded.Clear(); s.KeptTextures.Clear();
            EditorPrefs.SetString(Pref, JsonUtility.ToJson(s));
        }

        void OnInspectorUpdate() { if (_panel != null && (_panel.Loading || PokoTip.Waiting)) Repaint(); }
        void OnHierarchyChange() => Repaint();

        void OnGUI()
        {
            if (Event.current.type == EventType.MouseMove || Event.current.type == EventType.MouseLeaveWindow) Repaint();
            if (_panel == null) _panel = new PokoPanel(true, Repaint, _settings, Save) { Avatar = _avatar, Outfit = _outfit };
            using (var scroll = new EditorGUILayout.ScrollViewScope(_scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUIStyle.none))
            {
                _scroll = scroll.scrollPosition;
                try { _panel.Draw(); }
                finally { _avatar = _panel.Avatar; _outfit = _panel.Outfit; }
            }
        }
    }
}
