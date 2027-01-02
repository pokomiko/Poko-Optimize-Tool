using System;
using System.Collections.Generic;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>How the result is made: a copy beside the original, or nothing in the scene and the work is done while uploading.</summary>
    public enum PokoMode { CreateClone, ApplyOnUpload }

    public enum PokoPreset { Low, Medium, High, Custom }

    /// <summary>What to optimize. The names are also the text keys of the user interface.</summary>
    [Serializable]
    public sealed class PokoOptions
    {
        // mesh
        public bool MergeMeshes;
        public bool MergeStaticMeshes;
        public bool RemoveBlendShapes;
        public bool MergeSameShapes;
        /// <summary>Not part of any preset: this is the only step that removes polygons.</summary>
        public bool RemoveHiddenPolygons;
        // material
        public bool MergeSlots;
        public bool MergeMaterials;
        // texture
        public bool RemoveUnusedTextures;
        public bool PackTextures;
        public bool CompactFormats;
        public bool FitTextures;
        public bool ShrinkTextures;
        // bone
        public bool RemoveBones;
        public bool RemoveEndBones;
        // physbone
        public bool RemoveUnusedPhysBones;
        public bool MergePhysBones;
        public bool MergeGrabbable;
        public bool StopHiddenPhysBones;
        // animator
        public bool MergeToggleLayers;
        public bool RemoveUselessLayers;
        // avatar
        public bool RemoveUnusedObjects;

        public static PokoOptions For(PokoPreset preset)
        {
            var o = new PokoOptions
            {
                MergeSlots = true, RemoveUnusedTextures = true, CompactFormats = true, RemoveBones = true, RemoveEndBones = true,
                RemoveUnusedPhysBones = true, RemoveUselessLayers = true, RemoveUnusedObjects = true
            };
            if (preset == PokoPreset.Low) return o;
            o.MergeMeshes = o.RemoveBlendShapes = o.MergeSameShapes = o.MergeMaterials = o.PackTextures = o.FitTextures = o.MergePhysBones = o.StopHiddenPhysBones = o.MergeToggleLayers = true;
            if (preset == PokoPreset.Medium) return o;
            o.MergeStaticMeshes = o.MergeGrabbable = true;
            return o;
        }

        public PokoOptions Copy() => (PokoOptions)MemberwiseClone();
    }

    [Serializable]
    public sealed class PokoSettings
    {
        public PokoMode Mode = PokoMode.ApplyOnUpload;
        public PokoPreset Preset = PokoPreset.Medium;
        public PokoOptions Options = PokoOptions.For(PokoPreset.Medium);
        /// <summary>These objects and everything below them are left exactly as they are.</summary>
        public List<GameObject> Excluded = new List<GameObject>();
        /// <summary>Only these objects themselves, not what is below them. Other optimizers can exclude like this; it is read from them for every run and never stored.</summary>
        [NonSerialized] public List<GameObject> ExcludedAlone = new List<GameObject>();
        /// <summary>These textures keep their size, their format and their place.</summary>
        public List<Texture2D> KeptTextures = new List<Texture2D>();
        /// <summary>Compares pictures before and after every risky merge and takes the merge back when they differ.</summary>
        public bool CheckLook = true;
        /// <summary>Keeps the first FX layers in place for worlds that play MMD dances.</summary>
        public bool KeepMmd = true;
        public bool KeepAvatarId;
        /// <summary>With "Apply on Upload" the avatar is also optimized when play mode starts. Off, because play mode then starts later.</summary>
        public bool InPlayMode;
        /// <summary>Does the steps of other optimizers on the avatar as well, instead of leaving them to those. Only on the copy that is uploaded.</summary>
        public bool ReplaceOthers;

        /// <summary>A preset means the same for everyone. Settings that were stored by an older version get what it stands for now.</summary>
        public void Renew()
        {
            if (Preset != PokoPreset.Custom) Options = PokoOptions.For(Preset);
        }

        public PokoSettings Copy()
        {
            var s = (PokoSettings)MemberwiseClone();
            s.Options = Options.Copy();
            s.Renew();
            s.Excluded = new List<GameObject>(Excluded);
            s.ExcludedAlone = new List<GameObject>(ExcludedAlone ?? new List<GameObject>());
            s.KeptTextures = new List<Texture2D>(KeptTextures);
            return s;
        }
    }
}
