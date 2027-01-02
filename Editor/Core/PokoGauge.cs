using System;
using System.Collections.Generic;
using UnityEditor;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;

namespace PokoOptimizedTool
{
    /// <summary>How full a limit is: far from it, nearly there, or over it.</summary>
    internal enum PokoFill { Fine, Near, Over }

    /// <summary>
    /// One number of the avatar next to the most that VRChat allows. For textures and polygons that is the end of the rank "Poor",
    /// because VRChat has no other limit for them. More than 256 PhysBones or 256 bits of synced parameters can not be uploaded at all.
    /// </summary>
    internal sealed class PokoGauge
    {
        /// <summary>From here on a limit counts as nearly full.</summary>
        public const double Near = .9;

        public readonly string Name; public readonly PokoZone Zone; public readonly double Value, Most;
        public double Part => Value / Most;
        public PokoFill Fill => FillOf(Value, Most);

        PokoGauge(string name, PokoZone zone, double value, double most) { Name = name; Zone = zone; Value = value; Most = most; }

        public static PokoFill FillOf(double value, double most) => value > most ? PokoFill.Over : value > most * Near ? PokoFill.Near : PokoFill.Fine;

        /// <summary>Phones and Quest have much smaller limits than a PC.</summary>
        public static bool Mobile => EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android || EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS;

        /// <param name="physBones">The PhysBones that VRChat will count, when that is known to be another number.</param>
        public static PokoGauge[] Of(PokoStats s, bool mobile, int? physBones = null)
        {
            Limits(mobile, out var texture, out var polygons, out var bones);
            var gauges = new List<PokoGauge>
            {
                new PokoGauge("textures", PokoZone.Texture, s.TextureBytes / 1048576.0, texture),
                new PokoGauge("physbones", PokoZone.PhysBone, physBones ?? s.PhysBones, bones),
                new PokoGauge("triangles", PokoZone.Mesh, s.Triangles, polygons)
            };
            if (s.Parameters >= 0) gauges.Add(new PokoGauge("parameters", PokoZone.Animator, s.Parameters, PokoParameters.Most));
            return gauges.ToArray();
        }

        /// <summary>The numbers come from the installed VRChat SDK, so they stay right when VRChat changes them.</summary>
        static void Limits(bool mobile, out double texture, out double polygons, out double bones)
        {
            texture = mobile ? 40 : 150; polygons = mobile ? 20000 : 70000; bones = mobile ? 8 : PokoUploadCount.Most;
            try
            {
                var poor = AvatarPerformanceStats.GetStatLevelForRating(PerformanceRating.Poor, mobile);
                if (!poor) return;
                if (poor.textureMegabytes > 0) texture = poor.textureMegabytes;
                if (poor.polyCount > 0) polygons = poor.polyCount;
                // a phone removes every PhysBone of an avatar that has more than this
                if (mobile && poor.physBone.componentCount > 0) bones = poor.physBone.componentCount;
            }
            catch (Exception e) when (e is NullReferenceException || e is MissingMemberException || e is TypeLoadException) { }
        }
    }
}
