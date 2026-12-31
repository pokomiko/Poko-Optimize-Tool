using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;

namespace PokoOptimizedTool
{
    /// <summary>The numbers that decide how heavy an avatar is.</summary>
    [Serializable]
    internal sealed class PokoStats
    {
        public int Meshes, Slots, Materials, Triangles, Transforms, BlendShapes, PhysBones, PhysBoneTransforms, Colliders, Textures, Layers;
        public long TextureBytes;
        /// <summary>Bits of synced parameters, or -1 when they are not known.</summary>
        public int Parameters = -1;

        internal readonly struct Row
        {
            public readonly string Name; public readonly PokoZone Zone; public readonly Func<PokoStats, double> Get; public readonly bool Main;
            public Row(string name, PokoZone zone, bool main, Func<PokoStats, double> get) { Name = name; Zone = zone; Main = main; Get = get; }
        }

        public static readonly Row[] Rows =
        {
            new Row("meshes", PokoZone.Mesh, true, s => s.Meshes),
            new Row("slots", PokoZone.Material, true, s => s.Slots),
            new Row("textures", PokoZone.Texture, true, s => s.TextureBytes / 1048576.0),
            new Row("transforms", PokoZone.Bone, true, s => s.Transforms),
            new Row("physbones", PokoZone.PhysBone, true, s => s.PhysBones),
            new Row("layers", PokoZone.Animator, true, s => s.Layers),
            new Row("triangles", PokoZone.Mesh, false, s => s.Triangles),
            new Row("shapes", PokoZone.Mesh, false, s => s.BlendShapes),
            new Row("materials", PokoZone.Material, false, s => s.Materials),
            new Row("texturecount", PokoZone.Texture, false, s => s.Textures),
            new Row("pbtransforms", PokoZone.PhysBone, false, s => s.PhysBoneTransforms),
            new Row("colliders", PokoZone.PhysBone, false, s => s.Colliders)
        };

        /// <summary>Objects that VRChat removes on upload (tag EditorOnly) do not count.</summary>
        public static PokoStats Measure(GameObject root)
        {
            var s = new PokoStats();
            var renderers = Live<Renderer>(root);
            foreach (var r in renderers)
            {
                if (!(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;
                s.Meshes++;
                s.Slots += r.sharedMaterials.Length;
                var mesh = r is SkinnedMeshRenderer k ? k.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                if (!mesh) continue;
                if (r is SkinnedMeshRenderer) s.BlendShapes += mesh.blendShapeCount;
                for (var i = 0; i < mesh.subMeshCount; i++) if (mesh.GetTopology(i) == MeshTopology.Triangles) s.Triangles += (int)(mesh.GetIndexCount(i) / 3);
            }
            s.Transforms = Live<Transform>(root).Length;
            foreach (var p in Live<VRCPhysBoneBase>(root))
            {
                s.PhysBones++;
                p.InitTransforms(true);
                s.PhysBoneTransforms += p.bones.Count;
            }
            s.Colliders = Live<VRCPhysBoneColliderBase>(root).Length;
            var materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToArray();
            s.Materials = materials.Length;
            var textures = new HashSet<Texture>();
            foreach (var m in materials)
                foreach (var n in m.GetTexturePropertyNames())
                    if (m.HasProperty(n) && m.GetTexture(n) is Texture t && t && !(t is RenderTexture)) textures.Add(t);
            s.Textures = textures.Count;
            s.TextureBytes = textures.Sum(PokoPixels.Bytes);
            s.Layers = CountLayers(root);
            s.Parameters = PokoParameters.Count(root);
            return s;
        }

        static T[] Live<T>(GameObject root) where T : Component =>
            root.GetComponentsInChildren<T>(true).Where(c => !EditorOnly(c.transform, root.transform)).ToArray();

        public static bool EditorOnly(Transform t, Transform root)
        {
            for (; t && t != root; t = t.parent) if (t.CompareTag("EditorOnly")) return true;
            return false;
        }

        public static int CountLayers(GameObject root)
        {
            if (!root.TryGetComponent<VRCAvatarDescriptor>(out var d) || d.baseAnimationLayers == null) return 0;
            foreach (var l in d.baseAnimationLayers)
                if (l.type == VRCAvatarDescriptor.AnimLayerType.FX && l.animatorController is AnimatorController c) return c.layers.Length;
            return 0;
        }
    }
}
