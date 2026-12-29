using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Goes on the avatar root. It only stores the settings: the avatar in the scene is never changed.
    /// VRChat removes this component from the uploaded avatar.
    /// </summary>
    [AddComponentMenu("Poko Optimized Tool/Poko Optimized Tool")]
    [DisallowMultipleComponent]
    public sealed class PokoOptimizedAvatar : MonoBehaviour, VRC.SDKBase.IEditorOnly
    {
        public PokoSettings Settings = new PokoSettings();

        // only used on an optimized clone
        [HideInInspector] public bool IsClone;
        [HideInInspector] public GameObject Source;
        [HideInInspector] public string Folder = "";
    }
}
