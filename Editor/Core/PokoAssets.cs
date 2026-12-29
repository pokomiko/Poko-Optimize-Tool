using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>Holds generated meshes or textures. Always stored in binary form, which is much smaller and faster than text.</summary>
    [PreferBinarySerialization]
    internal sealed class PokoAssets : ScriptableObject { }
}
