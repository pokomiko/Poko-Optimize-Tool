using System;
using System.Linq;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace PokoOptimizedTool
{
    /// <summary>How many bits of synced parameters the avatar uses. VRChat allows 256, and the SDK does not build an avatar with more.</summary>
    internal static class PokoParameters
    {
        public static int Most => VRCExpressionParameters.MAX_PARAMETER_COST;

        /// <summary>Set when NDMF is installed: also counts what Modular Avatar and other tools add during the upload.</summary>
        public static Func<GameObject, int> WithTools;

        /// <summary>Synced bits, or -1 when this is no avatar.</summary>
        public static int Count(GameObject avatar)
        {
            if (!avatar.TryGetComponent<VRCAvatarDescriptor>(out var d)) return -1;
            var own = d.customExpressions && d.expressionParameters && d.expressionParameters.parameters != null ? d.expressionParameters.CalcTotalCost() : 0;
            if (WithTools == null) return own;
            try { return Math.Max(own, WithTools(avatar)); }
            catch (Exception e)
            {
                // a tool on the avatar that can not tell its parameters
                Debug.LogWarning($"[{PokoInfo.Title}] The parameters of other tools could not be counted: {(e.InnerException ?? e).Message}");
                return own;
            }
        }

        /// <summary>VRCFury adds its parameters during the upload and tells nobody how many there will be.</summary>
        public static bool HasFury(GameObject avatar) => avatar && avatar.GetComponentsInChildren<MonoBehaviour>(true).Any(c => c && c.GetType().FullName == "VF.Model.VRCFury");
    }
}
