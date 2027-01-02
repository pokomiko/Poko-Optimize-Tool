// Minimal signature-only VRChat SDK Avatars 3.7+ API stubs for offline compilation checks.
using System;
using System.Collections.Generic;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VRC
{
    public enum ContentType { Avatar = 0, World = 1 }
#if !POKO_FUNCTIONAL
    public static class ValidationHelpers
    {
        public static long GetAssetBundleSizeLimit(ContentType contentType, bool isMobile, bool isCompressed) => throw new NotSupportedException();
    }
#endif
}

namespace VRC.SDKBase
{
    public class VRC_AvatarDescriptor : MonoBehaviour { }
    public class VRC_AnimatorLayerControl : StateMachineBehaviour
    {
        public enum BlendableLayer { Action = 0, FX = 1, Gesture = 2, Additive = 3 }
        public BlendableLayer playable;
        public int layer;
    }
    public class VRC_AvatarParameterDriver : StateMachineBehaviour
    {
        public enum ChangeType { Set = 0, Add = 1, Random = 2, Copy = 3 }
        public class Parameter { public ChangeType type; public string name; public string source; public float value; public bool convertRange; }
        public List<Parameter> parameters = new List<Parameter>();
    }
}

namespace VRC.Dynamics
{
    public class ContactBase : MonoBehaviour { }
    public class ContactReceiver : ContactBase
    {
        public enum ReceiverType { Constant = 0, OnEnter = 1, Proximity = 2 }
        public ReceiverType receiverType;
        public string parameter;
    }
    public class VRCPhysBoneColliderBase : MonoBehaviour { }
#if !POKO_FUNCTIONAL
    public class VRCPhysBoneBase : MonoBehaviour
    {
        public enum AdvancedBool { False = 0, True = 1, Other = 2 }
        public enum MultiChildType { Ignore = 0, First = 1, Average = 2 }
        public enum LimitType { None = 0, Angle = 1, Hinge = 2, Polar = 3 }
        public enum IntegrationType { Simplified = 0, Advanced = 1 }

        public struct Bone
        {
            public Transform transform;
            public int parentIndex;
            public int childCount;
            public int boneChainIndex;
        }

        public Transform rootTransform;
        public List<Transform> ignoreTransforms = new List<Transform>();
        public List<VRCPhysBoneColliderBase> colliders = new List<VRCPhysBoneColliderBase>();
        public List<Bone> bones = new List<Bone>();
        public Vector3 endpointPosition;
        public MultiChildType multiChildType;
        public LimitType limitType;
        public IntegrationType integrationType;
        public AdvancedBool allowGrabbing;
        public float gravity;
        public float maxStretch;
        public float maxSquish;
        public string parameter;

        public Transform GetRootTransform() => throw new NotSupportedException();
        public void InitTransforms(bool reset = false) => throw new NotSupportedException();
        public float CalcBoneRatio(int index) => throw new NotSupportedException();
        public float CalcTransformRatio(int index) => throw new NotSupportedException();
        public float CalcPull(float t) => throw new NotSupportedException();
        public float CalcSpring(float t) => throw new NotSupportedException();
        public float CalcStiffness(float t) => throw new NotSupportedException();
        public float CalcImmobile(float t) => throw new NotSupportedException();
        public float CalcGravity(float t) => throw new NotSupportedException();
        public float CalcGravityFalloff(float t) => throw new NotSupportedException();
        public Vector2 CalcMaxAngle(float t) => throw new NotSupportedException();
        public Vector3 CalcLimitRotation(float t) => throw new NotSupportedException();
        public float CalcMaxStretch(float t) => throw new NotSupportedException();
        public float CalcMaxSquish(float t) => throw new NotSupportedException();
        public float CalcStretchMotion(float t) => throw new NotSupportedException();
        public float CalcRadius(float t) => throw new NotSupportedException();
    }
#endif
}

namespace VRC.SDK3.Dynamics.PhysBone.Components
{
    public class VRCPhysBone : VRC.Dynamics.VRCPhysBoneBase { }
    public class VRCPhysBoneCollider : VRC.Dynamics.VRCPhysBoneColliderBase { }
}

namespace VRC.SDK3.Avatars.ScriptableObjects
{
#if !POKO_FUNCTIONAL
    public sealed class VRCExpressionParameters : ScriptableObject
    {
        public const int MAX_PARAMETER_COST = 256;
        public enum ValueType { Int = 0, Float = 1, Bool = 2 }
        public sealed class Parameter { public string name; public ValueType valueType; public float defaultValue; }
        public Parameter[] parameters;
        public int CalcTotalCost() => throw new NotSupportedException();
    }
#endif

    public sealed class VRCExpressionsMenu : ScriptableObject
    {
        public sealed class Control
        {
            public enum ControlType { Button = 101, Toggle = 102, SubMenu = 103, TwoAxisPuppet = 201, FourAxisPuppet = 202, RadialPuppet = 203 }
            public sealed class Parameter { public string name; }
            public sealed class Label { public Texture2D icon; }
            public ControlType type;
            public Texture2D icon;
            public Parameter parameter;
            public float value;
            public Parameter[] subParameters;
            public Label[] labels;
            public VRCExpressionsMenu subMenu;
        }
        public List<Control> controls;
    }
}

namespace VRC.SDK3.Avatars.Components
{
    public sealed class VRCAnimatorLayerControl : VRC.SDKBase.VRC_AnimatorLayerControl { }
    public sealed class VRCAvatarParameterDriver : VRC.SDKBase.VRC_AvatarParameterDriver { }

    public sealed class VRCAvatarDescriptor : VRC.SDKBase.VRC_AvatarDescriptor
    {
        public enum AnimLayerType { Base = 0, Additive = 2, Gesture = 3, Action = 4, FX = 5 }
        public struct CustomAnimLayer { public bool isDefault; public AnimLayerType type; public RuntimeAnimatorController animatorController; }
        public struct CustomEyeLookSettings { public SkinnedMeshRenderer eyelidsSkinnedMesh; public int[] eyelidsBlendshapes; }
        public bool customizeAnimationLayers;
        public CustomAnimLayer[] baseAnimationLayers;
        public CustomAnimLayer[] specialAnimationLayers;
        public bool customExpressions;
        public VRCExpressionsMenu expressionsMenu;
        public VRCExpressionParameters expressionParameters;
        public SkinnedMeshRenderer VisemeSkinnedMesh;
        public CustomEyeLookSettings customEyeLookSettings;
    }
}

namespace VRC.SDKBase.Validation
{
#if !POKO_FUNCTIONAL
    public static class AvatarValidation
    {
        public static readonly string[] ShaderWhiteList = Array.Empty<string>();
    }
#endif
}

namespace VRC.SDKBase.Validation.Performance
{
    public enum PerformanceRating { None = 0, Excellent = 1, Good = 2, Medium = 3, Poor = 4, VeryPoor = 5 }
    public enum AvatarPerformanceCategory { None = 0, Overall = 1, PolyCount = 2, AABB = 3, SkinnedMeshCount = 4, MeshCount = 5, MaterialCount = 6, DynamicBoneSimulatedBoneCount = 7, DynamicBoneColliderCount = 8, DynamicBoneCollisionCheckCount = 9, AnimatorCount = 10, BoneCount = 11, LightCount = 12, ParticleSystemCount = 13, ParticleTotalCount = 14, ParticleMaxMeshPolyCount = 15, ParticleTrailsEnabled = 16, ParticleCollisionEnabled = 17, TrailRendererCount = 18, LineRendererCount = 19, ClothCount = 20, ClothMaxVertices = 21, PhysicsColliderCount = 22, PhysicsRigidbodyCount = 23, AudioSourceCount = 24, TextureMegabytes = 25, PhysBoneComponentCount = 26, PhysBoneTransformCount = 27, PhysBoneColliderCount = 28, PhysBoneCollisionCheckCount = 29, ContactCount = 30, AvatarPerformanceCategoryCount = 31 }

#if !POKO_FUNCTIONAL
    public static class AvatarPerformance
    {
        public static Func<Component, bool> ShouldIgnoreComponent;
        public static void CalculatePerformanceStats(string avatarName, GameObject avatarObject, VRC.SDKBase.Validation.Performance.Stats.AvatarPerformanceStats stats, bool isMobile) => throw new NotSupportedException();
    }
#endif
}

namespace VRC.SDKBase.Validation.Performance.Stats
{
    public class AvatarPerformanceStatsLevelPhysBone { public int componentCount, transformCount, colliderCount, collisionCheckCount; }
#if !POKO_FUNCTIONAL
    public class AvatarPerformanceStatsLevel : ScriptableObject
    {
        public int polyCount;
        public float textureMegabytes;
        public AvatarPerformanceStatsLevelPhysBone physBone;
    }
    public class AvatarPerformanceStats
    {
        public AvatarPerformanceStatsLevelPhysBone physBone;
        public AvatarPerformanceStats(bool isMobile) { }
        public VRC.SDKBase.Validation.Performance.PerformanceRating GetPerformanceRatingForCategory(VRC.SDKBase.Validation.Performance.AvatarPerformanceCategory category) => throw new NotSupportedException();
        public static AvatarPerformanceStatsLevel GetStatLevelForRating(VRC.SDKBase.Validation.Performance.PerformanceRating rating, bool isMobile) => null;
        public static string GetPerformanceCategoryDisplayName(VRC.SDKBase.Validation.Performance.AvatarPerformanceCategory category) => throw new NotSupportedException();
    }
#endif
}

namespace VRC.SDKBase.Editor
{
    public interface IVRCSdkBuilderApi
    {
        event EventHandler<object> OnSdkBuildStart;
        event EventHandler<string> OnSdkBuildSuccess;
    }

#if !POKO_FUNCTIONAL
    public class VRCSdkControlPanel
    {
        public static UnityEngine.Object window => throw new NotSupportedException();
        public static bool TryGetBuilder<T>(out T builder) where T : class => throw new NotSupportedException();
    }
#endif
}

namespace VRC.SDKBase.Editor.BuildPipeline
{
    public enum VRCSDKRequestedBuildType { Scene = 0, Avatar = 1 }
    public interface IVRCSDKBuildRequestedCallback
    {
        int callbackOrder { get; }
        bool OnBuildRequested(VRCSDKRequestedBuildType requestedBuildType);
    }
    public interface IVRCSDKPreprocessAvatarCallback
    {
        int callbackOrder { get; }
        bool OnPreprocessAvatar(GameObject avatarGameObject);
    }
    public interface IVRCSDKPostprocessAvatarCallback
    {
        int callbackOrder { get; }
        void OnPostprocessAvatar();
    }
}
