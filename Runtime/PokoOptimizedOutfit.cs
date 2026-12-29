using System.Collections.Generic;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Marks the optimized copy of one outfit. It only remembers where the copy came from and which files belong to it.
    /// VRChat removes this component from the uploaded avatar.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class PokoOptimizedOutfit : MonoBehaviour, VRC.SDKBase.IEditorOnly
    {
        /// <summary>The outfit in the scene, or the prefab file it was made from.</summary>
        public GameObject Source;
        public string Folder = "";
        /// <summary>Textures whose size is decided already. Later steps leave them alone.</summary>
        public List<Texture2D> Textures = new List<Texture2D>();
    }
}
