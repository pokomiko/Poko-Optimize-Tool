using UnityEditor;

namespace PokoOptimizedTool
{
    /// <summary>The same panel as in the window, for the avatar the component is on.</summary>
    [CustomEditor(typeof(PokoOptimizedAvatar))]
    internal sealed class PokoComponentEditor : Editor
    {
        PokoPanel _panel;

        public override bool UseDefaultMargins() => false;
        public override bool RequiresConstantRepaint() => _panel != null && (_panel.Loading || PokoTip.Hovered);

        public override void OnInspectorGUI()
        {
            var c = (PokoOptimizedAvatar)target;
            if (_panel == null) _panel = new PokoPanel(false, Repaint);
            _panel.Avatar = c.gameObject;
            _panel.Draw();
        }
    }
}
