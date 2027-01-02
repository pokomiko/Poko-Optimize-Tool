using System.Collections.Generic;
using UnityEngine;

namespace PokoOptimizedTool.OfflineTests
{
    [TestGroup("Settings")]
    public static class SettingsAndPresetsTests
    {
        [Test("default settings use ApplyOnUpload, Medium preset, and safety protections enabled")]
        public static void DefaultSettingsMatchDocumentedContract()
        {
            var s = new PokoSettings();
            Assert.AreEqual(PokoMode.ApplyOnUpload, s.Mode, "default mode");
            Assert.AreEqual(PokoPreset.Medium, s.Preset, "default preset");
            Assert.IsTrue(s.CheckLook, "CheckLook defaults on");
            Assert.IsTrue(s.KeepMmd, "KeepMmd defaults on");
            Assert.IsFalse(s.KeepAvatarId, "KeepAvatarId defaults off");
            Assert.IsFalse(s.InPlayMode, "InPlayMode defaults off");
            Assert.IsFalse(s.ReplaceOthers, "ReplaceOthers defaults off");
            Assert.IsNotNull(s.Excluded, "Excluded list initialized");
            Assert.IsNotNull(s.KeptTextures, "KeptTextures list initialized");
            Assert.AreEqual(0, s.Excluded.Count, "Excluded starts empty");
            Assert.AreEqual(0, s.KeptTextures.Count, "KeptTextures starts empty");
        }

        [Test("Low preset enables cleanup only and leaves merges, packing, and shrinking off")]
        public static void LowPresetMatrix()
        {
            var o = PokoOptions.For(PokoPreset.Low);
            Assert.IsTrue(o.MergeSlots, "MergeSlots");
            Assert.IsTrue(o.RemoveUnusedTextures, "RemoveUnusedTextures");
            Assert.IsTrue(o.CompactFormats, "CompactFormats");
            Assert.IsTrue(o.RemoveBones, "RemoveBones");
            Assert.IsTrue(o.RemoveEndBones, "RemoveEndBones");
            Assert.IsTrue(o.RemoveUnusedPhysBones, "RemoveUnusedPhysBones");
            Assert.IsTrue(o.RemoveUselessLayers, "RemoveUselessLayers");
            Assert.IsTrue(o.RemoveUnusedObjects, "RemoveUnusedObjects");

            Assert.IsFalse(o.MergeMeshes, "MergeMeshes off in Low");
            Assert.IsFalse(o.MergeStaticMeshes, "MergeStaticMeshes off in Low");
            Assert.IsFalse(o.RemoveBlendShapes, "RemoveBlendShapes off in Low");
            Assert.IsFalse(o.MergeSameShapes, "MergeSameShapes off in Low");
            Assert.IsFalse(o.MergeMaterials, "MergeMaterials off in Low");
            Assert.IsFalse(o.PackTextures, "PackTextures off in Low");
            Assert.IsFalse(o.FitTextures, "FitTextures off in Low");
            Assert.IsFalse(o.ShrinkTextures, "ShrinkTextures off in Low");
            Assert.IsFalse(o.MergePhysBones, "MergePhysBones off in Low");
            Assert.IsFalse(o.MergeGrabbable, "MergeGrabbable off in Low");
            Assert.IsFalse(o.StopHiddenPhysBones, "StopHiddenPhysBones off in Low");
            Assert.IsFalse(o.MergeToggleLayers, "MergeToggleLayers off in Low");
        }

        [Test("Medium preset adds safe merges, atlas packing, High Quality fitting, and toggle merging")]
        public static void MediumPresetMatrix()
        {
            var o = PokoOptions.For(PokoPreset.Medium);
            Assert.IsTrue(o.MergeMeshes, "MergeMeshes");
            Assert.IsTrue(o.RemoveBlendShapes, "RemoveBlendShapes");
            Assert.IsTrue(o.MergeSameShapes, "MergeSameShapes");
            Assert.IsTrue(o.MergeMaterials, "MergeMaterials");
            Assert.IsTrue(o.PackTextures, "PackTextures");
            Assert.IsTrue(o.FitTextures, "FitTextures");
            Assert.IsTrue(o.MergePhysBones, "MergePhysBones");
            Assert.IsTrue(o.StopHiddenPhysBones, "StopHiddenPhysBones");
            Assert.IsTrue(o.MergeToggleLayers, "MergeToggleLayers");

            Assert.IsFalse(o.MergeStaticMeshes, "MergeStaticMeshes off in Medium");
            Assert.IsFalse(o.MergeGrabbable, "MergeGrabbable off in Medium");
            Assert.IsFalse(o.ShrinkTextures, "ShrinkTextures (Compact) off in Medium");
        }

        [Test("High preset adds static mesh and grabbable PhysBone merging while keeping Compact shrink off")]
        public static void HighPresetMatrix()
        {
            var o = PokoOptions.For(PokoPreset.High);
            Assert.IsTrue(o.MergeStaticMeshes, "MergeStaticMeshes on in High");
            Assert.IsTrue(o.MergeGrabbable, "MergeGrabbable on in High");
            Assert.IsTrue(o.MergeMeshes, "MergeMeshes on in High");
            Assert.IsTrue(o.FitTextures, "FitTextures on in High");
            Assert.IsFalse(o.ShrinkTextures, "ShrinkTextures (Compact) stays off in High");
            Assert.IsFalse(o.RemoveHiddenPolygons, "RemoveHiddenPolygons stays off in High");
        }

        [Test("Renew resets stale options for named presets but preserves Custom options")]
        public static void RenewPresetTransitions()
        {
            var s = new PokoSettings { Preset = PokoPreset.Low };
            s.Options = new PokoOptions { ShrinkTextures = true, MergeGrabbable = true };
            s.Renew();
            Assert.IsFalse(s.Options.ShrinkTextures, "Low preset resets ShrinkTextures");
            Assert.IsFalse(s.Options.MergeGrabbable, "Low preset resets MergeGrabbable");
            Assert.IsTrue(s.Options.CompactFormats, "Low preset restores CompactFormats");

            s.Preset = PokoPreset.Custom;
            s.Options = new PokoOptions { ShrinkTextures = true, PackTextures = false };
            s.Renew();
            Assert.IsTrue(s.Options.ShrinkTextures, "Custom preserves ShrinkTextures");
            Assert.IsFalse(s.Options.PackTextures, "Custom preserves PackTextures=false");
        }

        [Test("Copy creates independent deep clones of Options, Excluded, and KeptTextures")]
        public static void CopyCreatesIndependentCollections()
        {
            var goA = new GameObject("Hat");
            var goB = new GameObject("Cape");
            var texA = new Texture2D(16, 16);
            var texB = new Texture2D(16, 16);

            var orig = new PokoSettings
            {
                Mode = PokoMode.CreateClone,
                Preset = PokoPreset.Custom,
                CheckLook = false,
                KeepMmd = false,
                KeepAvatarId = true,
                InPlayMode = true,
                Options = new PokoOptions { MergeMeshes = true, ShrinkTextures = true },
                Excluded = new List<GameObject> { goA },
                KeptTextures = new List<Texture2D> { texA }
            };

            var copy = orig.Copy();
            copy.Options.MergeMeshes = false;
            copy.Options.ShrinkTextures = false;
            copy.Excluded.Add(goB);
            copy.KeptTextures.Clear();
            copy.KeptTextures.Add(texB);
            copy.CheckLook = true;

            Assert.IsTrue(orig.Options.MergeMeshes, "original Options.MergeMeshes unchanged");
            Assert.IsTrue(orig.Options.ShrinkTextures, "original Options.ShrinkTextures unchanged");
            Assert.AreEqual(1, orig.Excluded.Count, "original Excluded length unchanged");
            Assert.AreEqual(goA, orig.Excluded[0], "original Excluded item unchanged");
            Assert.AreEqual(1, orig.KeptTextures.Count, "original KeptTextures length unchanged");
            Assert.AreEqual(texA, orig.KeptTextures[0], "original KeptTextures item unchanged");
            Assert.IsFalse(orig.CheckLook, "original scalar CheckLook unchanged");
            Assert.IsTrue(orig.KeepAvatarId, "original KeepAvatarId unchanged");
            Assert.AreEqual(PokoMode.CreateClone, orig.Mode, "copy kept Mode");
            Assert.IsTrue(copy.KeepAvatarId, "copy kept KeepAvatarId");
        }
    }
}
