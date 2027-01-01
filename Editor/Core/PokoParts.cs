using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace PokoOptimizedTool
{
    /// <summary>One outfit, or one mesh that belongs to none, and how much of the avatar it is.</summary>
    internal sealed class PokoPart
    {
        public GameObject Object;
        public string Name, Path;
        /// <summary>It can be chosen in the Outfit card.</summary>
        public bool Outfit;
        public int Meshes, Triangles;
        /// <summary>Textures that no other part uses. Only these are saved when the part alone is taken off the avatar.</summary>
        public long TextureBytes;
    }

    /// <summary>What the avatar consists of, and what it would need without some of it. Only reads: nothing on the avatar is changed.</summary>
    internal sealed class PokoParts
    {
        /// <summary>What some parts need together, or what would be left without them.</summary>
        internal struct Sum { public int Triangles, PhysBones; public long TextureBytes, FileBytes; }

        /// <summary>In the order of the hierarchy. What VRChat removes on upload is not in it, like in <see cref="PokoStats"/>.</summary>
        public readonly List<PokoPart> All = new List<PokoPart>();

        /// <summary>Also particles and menu entries that belong to no outfit. They are not listed, but can lie below a part and go with it.</summary>
        readonly List<PokoPart> _every = new List<PokoPart>();
        /// <summary>Stands for the menu of the avatar, which always stays.</summary>
        readonly PokoPart _rest = new PokoPart { Name = "" };
        readonly Dictionary<Texture, HashSet<PokoPart>> _textures = new Dictionary<Texture, HashSet<PokoPart>>();
        /// <summary>The textures and also the icons of the menus, which only make the file larger.</summary>
        readonly Dictionary<Texture, HashSet<PokoPart>> _pictures = new Dictionary<Texture, HashSet<PokoPart>>();
        readonly Dictionary<Mesh, HashSet<PokoPart>> _meshes = new Dictionary<Mesh, HashSet<PokoPart>>();
        readonly Dictionary<UnityEngine.Object, long> _stored = new Dictionary<UnityEngine.Object, long>();
        readonly Transform[] _physBones;

        public PokoParts(GameObject avatar)
        {
            var root = avatar.transform;
            var outfits = new HashSet<Transform>(PokoOutfits.Of(avatar));
            var copies = new HashSet<Transform>(avatar.GetComponentsInChildren<PokoOptimizedOutfit>(true).Select(c => c.transform));
            var parts = new Dictionary<Transform, PokoPart>();

            // an outfit can lie inside of another object, the outermost one counts
            Transform OutfitOf(Transform of)
            {
                Transform top = null;
                for (var t = of; t && t != root; t = t.parent) if (outfits.Contains(t) || copies.Contains(t)) top = t;
                return top;
            }
            PokoPart PartOf(Transform top)
            {
                if (parts.TryGetValue(top, out var part)) return part;
                parts[top] = part = new PokoPart { Object = top.gameObject, Name = top.name, Path = AnimationUtility.CalculateTransformPath(top, root), Outfit = outfits.Contains(top) };
                _every.Add(part);
                return part;
            }

            foreach (var r in avatar.GetComponentsInChildren<Renderer>(true))
            {
                if (PokoStats.EditorOnly(r.transform, root)) continue;
                var part = PartOf(OutfitOf(r.transform) ?? r.transform); var solid = r is SkinnedMeshRenderer || r is MeshRenderer;
                if (solid)
                {
                    part.Meshes++;
                    var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                    if (mesh)
                    {
                        Use(_meshes, mesh, part);
                        for (var i = 0; i < mesh.subMeshCount; i++) if (mesh.GetTopology(i) == MeshTopology.Triangles) part.Triangles += (int)(mesh.GetIndexCount(i) / 3);
                    }
                }
                foreach (var m in r.sharedMaterials.Where(m => m).Distinct())
                    foreach (var n in m.GetTexturePropertyNames())
                        if (m.HasProperty(n) && m.GetTexture(n) is Texture t && t && !(t is RenderTexture)) { Use(_textures, t, part); Use(_pictures, t, part); }
            }
            foreach (var u in _textures) if (u.Value.Count == 1) u.Value.First().TextureBytes += PokoPixels.Bytes(u.Key);
            foreach (var (icon, from) in Icons(avatar)) Use(_pictures, icon, from ? PartOf(OutfitOf(from) ?? from) : _rest);
            All.AddRange(_every.Where(p => p.Meshes > 0 || p.TextureBytes > 0 && OutfitOf(p.Object.transform)));
            _physBones = avatar.GetComponentsInChildren<VRCPhysBoneBase>(true).Select(p => p.transform).Where(t => !PokoStats.EditorOnly(t, root)).ToArray();
        }

        static void Use<T>(Dictionary<T, HashSet<PokoPart>> users, T what, PokoPart part)
        {
            if (!users.TryGetValue(what, out var who)) users[what] = who = new HashSet<PokoPart>();
            who.Add(part);
        }

        /// <summary>The icons of the menu of the avatar and of the menus that Modular Avatar adds, with the object they come from.</summary>
        static IEnumerable<(Texture icon, Transform from)> Icons(GameObject avatar)
        {
            var found = new List<(Texture, Transform)>();
            var seen = new HashSet<(VRCExpressionsMenu, Transform)>();
            void Control(VRCExpressionsMenu.Control c, Transform from)
            {
                if (c == null) return;
                if (c.icon) found.Add((c.icon, from));
                if (c.labels != null) foreach (var l in c.labels) if (l.icon) found.Add((l.icon, from));
                Menu(c.subMenu, from);
            }
            void Menu(VRCExpressionsMenu menu, Transform from)
            {
                // menus can lead back to themselves
                if (!menu || menu.controls == null || !seen.Add((menu, from))) return;
                foreach (var c in menu.controls) Control(c, from);
            }
            if (avatar.TryGetComponent<VRCAvatarDescriptor>(out var d) && d.customExpressions) Menu(d.expressionsMenu, null);
            foreach (var c in avatar.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!c) continue;
                var item = PokoUsage.IsType(c, "ModularAvatarMenuItem");
                if (!item && !PokoUsage.IsType(c, "ModularAvatarMenuInstaller") || PokoStats.EditorOnly(c.transform, avatar.transform)) continue;
                var value = c.GetType().GetField(item ? "Control" : "menuToAppend")?.GetValue(c);
                if (value is VRCExpressionsMenu.Control control) Control(control, c.transform);
                else Menu(value as VRCExpressionsMenu, c.transform);
            }
            return found;
        }

        long Stored(UnityEngine.Object o)
        {
            if (!o) return 0;
            if (!_stored.TryGetValue(o, out var bytes)) _stored[o] = bytes = o is Mesh m ? PokoSize.Stored(m) : PokoSize.Stored((Texture)o);
            return bytes;
        }

        /// <summary>The size of the unpacked file as the avatar is now, see <see cref="PokoSize"/>. Textures and meshes were 97 % of the files that were looked into.</summary>
        public long FileBytes => _meshes.Keys.Sum(Stored) + _pictures.Keys.Sum(Stored);

        /// <summary>The same for the download, which is packed.</summary>
        public long PackedBytes => _meshes.Keys.Sum(m => PokoSize.Packed(m, Stored(m))) + _pictures.Keys.Sum(t => PokoSize.Packed(t, Stored(t)));

        /// <summary>What is saved when all of these objects are deleted. What a part that stays uses as well is not saved.</summary>
        public Sum Of(ICollection<GameObject> objects)
        {
            bool Gone(Transform t) { for (; t; t = t.parent) if (objects.Contains(t.gameObject)) return true; return false; }
            // a mesh can hang below another one
            var gone = new HashSet<PokoPart>(_every.Where(p => p.Object && Gone(p.Object.transform)));
            return new Sum
            {
                Triangles = gone.Sum(p => p.Triangles),
                PhysBones = _physBones.Count(t => t && Gone(t)),
                TextureBytes = _textures.Where(u => u.Key && u.Value.IsSubsetOf(gone)).Sum(u => PokoPixels.Bytes(u.Key)),
                FileBytes = _meshes.Where(u => u.Value.IsSubsetOf(gone)).Sum(u => Stored(u.Key)) + _pictures.Where(u => u.Value.IsSubsetOf(gone)).Sum(u => Stored(u.Key))
            };
        }
    }
}
