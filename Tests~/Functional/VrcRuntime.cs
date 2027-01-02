// The parts of the VRChat SDK that calculate something. Plain data comes from Tools~/ApiCheck/Stubs. See UnityRuntime.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VRC.Dynamics
{
    /// <summary>
    /// Which bones a PhysBone moves, and the value every setting has on them. Written after the public documentation: along a chain a curve runs
    /// from its first to its last bone. The SDK itself is closed, so a test may rely on the values being a function of the place in the chain, not on exact numbers.
    /// </summary>
    public class VRCPhysBoneBase : MonoBehaviour
    {
        public enum AdvancedBool { False = 0, True = 1, Other = 2 }
        public enum MultiChildType { Ignore = 0, First = 1, Average = 2 }
        public enum LimitType { None = 0, Angle = 1, Hinge = 2, Polar = 3 }
        public enum IntegrationType { Simplified = 0, Advanced = 1 }

        public struct Bone { public Transform transform; public int parentIndex, childCount, boneChainIndex; }

        public Transform rootTransform;
        public List<Transform> ignoreTransforms = new List<Transform>();
        public List<VRCPhysBoneColliderBase> colliders = new List<VRCPhysBoneColliderBase>();
        [NonSerialized] public List<Bone> bones = new List<Bone>();
        public Vector3 endpointPosition;
        public MultiChildType multiChildType;
        public LimitType limitType;
        public IntegrationType integrationType;
        public AdvancedBool allowGrabbing = AdvancedBool.True;
        public bool ignoreOtherPhysBones = true;
        public string parameter = "";
        public float pull = .2f, spring = .2f, stiffness = .2f, immobile, gravity, gravityFalloff, maxAngleX = 45, maxAngleZ = 45, radius, maxStretch, maxSquish, stretchMotion;
        public AnimationCurve pullCurve = new AnimationCurve(), springCurve = new AnimationCurve(), radiusCurve = new AnimationCurve();
        public Vector3 limitRotation;

        public Transform GetRootTransform() => rootTransform ? rootTransform : transform;

        public void InitTransforms(bool reset = false)
        {
            bones = new List<Bone>();
            void Add(Transform t, int parent, int depth)
            {
                var children = t.Cast<Transform>().Where(c => !ignoreTransforms.Contains(c) && !(ignoreOtherPhysBones && Others(c))).ToArray();
                var index = bones.Count;
                bones.Add(new Bone { transform = t, parentIndex = parent, childCount = children.Length, boneChainIndex = depth });
                foreach (var c in children) Add(c, index, depth + 1);
            }
            Add(GetRootTransform(), -1, 0);
        }
        bool Others(Transform t) => t.root.GetComponentsInChildren<VRCPhysBoneBase>(true).Any(p => p != this && p.GetRootTransform() == t);

        float Last => Math.Max(1, bones.Max(b => b.boneChainIndex) + (endpointPosition != Vector3.zero ? 1 : 0));
        public float CalcTransformRatio(int index) => index / Last;
        public float CalcBoneRatio(int index) => index / Math.Max(1, Last - 1);
        static float Along(float value, AnimationCurve curve, float t) => curve.length == 0 ? value : value * curve.Evaluate(t);
        public float CalcPull(float t) => Along(pull, pullCurve, t);
        public float CalcSpring(float t) => Along(spring, springCurve, t);
        public float CalcStiffness(float t) => stiffness;
        public float CalcImmobile(float t) => immobile;
        public float CalcGravity(float t) => gravity;
        public float CalcGravityFalloff(float t) => gravityFalloff;
        public Vector2 CalcMaxAngle(float t) => new Vector2(maxAngleX, maxAngleZ);
        public Vector3 CalcLimitRotation(float t) => limitRotation;
        public float CalcMaxStretch(float t) => maxStretch;
        public float CalcMaxSquish(float t) => maxSquish;
        public float CalcStretchMotion(float t) => stretchMotion;
        public float CalcRadius(float t) => Along(radius, radiusCurve, t);
    }
}

namespace VRC.SDK3.Avatars.ScriptableObjects
{
    public sealed class VRCExpressionParameters : ScriptableObject
    {
        public const int MAX_PARAMETER_COST = 256;
        public enum ValueType { Int = 0, Float = 1, Bool = 2 }
        public sealed class Parameter { public string name; public ValueType valueType; public float defaultValue; }
        public Parameter[] parameters;
        public int CalcTotalCost() => parameters.Sum(p => p.valueType == ValueType.Bool ? 1 : 8);
    }
}

namespace VRC.SDKBase.Validation.Performance
{
    /// <summary>Only counts PhysBones and their colliders, without what is removed on upload and what another tool asks to leave out.</summary>
    public static class AvatarPerformance
    {
        public static Func<Component, bool> ShouldIgnoreComponent;
        public static void CalculatePerformanceStats(string avatarName, GameObject avatarObject, Stats.AvatarPerformanceStats stats, bool isMobile)
        {
            bool Counts(Component c) { for (var t = c.transform; t; t = t.parent) if (t.CompareTag("EditorOnly")) return false; return ShouldIgnoreComponent?.Invoke(c) != true; }
            var shown = avatarObject.GetComponentsInChildren<Renderer>(true).Where(Counts).ToArray();
            Mesh Of(Renderer r) => r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
            stats.polyCount = shown.Select(Of).Where(m => m).Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(i => m.GetIndices(i).Length / 3));
            stats.skinnedMeshCount = shown.Count(r => r is SkinnedMeshRenderer); stats.materialCount = shown.Sum(r => r.sharedMaterials.Length); stats.contactCount = 0;
            stats.physBone = new Stats.AvatarPerformanceStatsLevelPhysBone
            {
                componentCount = avatarObject.GetComponentsInChildren<VRC.Dynamics.VRCPhysBoneBase>(true).Count(Counts),
                colliderCount = avatarObject.GetComponentsInChildren<VRC.Dynamics.VRCPhysBoneColliderBase>(true).Count(Counts)
            };
        }
    }
}

namespace VRC.SDKBase.Validation
{
    /// <summary>The shaders that VRChat allows on phones. A few of them are enough.</summary>
    public static class AvatarValidation { public static readonly string[] ShaderWhiteList = { "VRChat/Mobile/Toon Lit", "VRChat/Mobile/Toon Standard", "VRChat/Mobile/Standard Lite" }; }
}

namespace VRC.SDKBase.Validation.Performance.Stats
{
    public class AvatarPerformanceStatsLevel : ScriptableObject
    {
        public int polyCount, skinnedMeshCount, materialCount, contactCount;
        public float textureMegabytes;
        public AvatarPerformanceStatsLevelPhysBone physBone;
    }

    /// <summary>The numbers of an avatar and the public limits of VRChat for the ranks from Excellent to Poor.</summary>
    public class AvatarPerformanceStats
    {
        public int? polyCount, skinnedMeshCount, materialCount, contactCount;
        public AvatarPerformanceStatsLevelPhysBone physBone;
        readonly bool _mobile;
        public AvatarPerformanceStats(bool isMobile) { _mobile = isMobile; }

        static AvatarPerformanceStatsLevel Level(int polygons, int skinned, int materials, float textures, int bones) => new AvatarPerformanceStatsLevel { polyCount = polygons, skinnedMeshCount = skinned, materialCount = materials, textureMegabytes = textures, contactCount = bones * 2, physBone = new AvatarPerformanceStatsLevelPhysBone { componentCount = bones, transformCount = bones * 16, colliderCount = bones, collisionCheckCount = bones * 32 } };
        static readonly AvatarPerformanceStatsLevel[] Pc = { Level(32000, 1, 4, 40, 4), Level(70000, 2, 8, 75, 8), Level(70000, 8, 16, 110, 16), Level(70000, 16, 32, 150, 32) }, Phone = { Level(7500, 1, 1, 10, 0), Level(10000, 1, 1, 18, 4), Level(15000, 2, 2, 25, 6), Level(20000, 2, 4, 40, 8) };
        /// <summary>For a test: a version of the SDK that can not tell its limits.</summary>
        internal static bool Silent;
        public static AvatarPerformanceStatsLevel GetStatLevelForRating(PerformanceRating rating, bool isMobile) => Silent || rating < PerformanceRating.Excellent || rating > PerformanceRating.Poor ? null : (isMobile ? Phone : Pc)[(int)rating - 1];

        public PerformanceRating GetPerformanceRatingForCategory(AvatarPerformanceCategory category)
        {
            if (category == AvatarPerformanceCategory.Overall) return ((AvatarPerformanceCategory[])Enum.GetValues(typeof(AvatarPerformanceCategory))).Where(c => c != category).Max(GetPerformanceRatingForCategory);
            int? Of(Func<AvatarPerformanceStatsLevel, int> most, int? value) => value == null ? 0 : Enumerable.Range(1, 4).Cast<int?>().FirstOrDefault(r => value <= most(GetStatLevelForRating((PerformanceRating)r.Value, _mobile))) ?? 5;
            switch (category)
            {
                case AvatarPerformanceCategory.PolyCount: return (PerformanceRating)Of(l => l.polyCount, polyCount);
                case AvatarPerformanceCategory.SkinnedMeshCount: return (PerformanceRating)Of(l => l.skinnedMeshCount, skinnedMeshCount);
                case AvatarPerformanceCategory.MaterialCount: return (PerformanceRating)Of(l => l.materialCount, materialCount);
                case AvatarPerformanceCategory.PhysBoneComponentCount: return (PerformanceRating)Of(l => l.physBone.componentCount, physBone?.componentCount);
                case AvatarPerformanceCategory.PhysBoneColliderCount: return (PerformanceRating)Of(l => l.physBone.colliderCount, physBone?.colliderCount);
                default: return PerformanceRating.None;
            }
        }
        public static string GetPerformanceCategoryDisplayName(AvatarPerformanceCategory category) => category == AvatarPerformanceCategory.PolyCount ? "Polygons" : category == AvatarPerformanceCategory.SkinnedMeshCount ? "Skinned Meshes" : category == AvatarPerformanceCategory.MaterialCount ? "Material Slots" : throw new KeyNotFoundException();
    }
}

namespace VRC
{
    /// <summary>The public limits: 200 MB for the PC and 10 MB for phones, and more for the unpacked file.</summary>
    public static class ValidationHelpers { public static long GetAssetBundleSizeLimit(ContentType contentType, bool isMobile, bool isCompressed) => (isMobile ? isCompressed ? 10L : 40L : isCompressed ? 200L : 500L) << 20; }
}

namespace VRC.SDKBase.Editor
{
    /// <summary>The window of the SDK. It is closed unless a test opens it with a builder.</summary>
    public class VRCSdkControlPanel
    {
        internal static UnityEngine.Object Open;
        internal static object Builder;
        public static UnityEngine.Object window => Open;
        public static bool TryGetBuilder<T>(out T builder) where T : class { builder = Builder as T; return builder != null; }
    }
}
