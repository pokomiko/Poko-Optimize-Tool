using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// Meshes of the finished avatar during an upload. All menus and toggles are part of the animator by now, so it can be seen for certain
    /// which blendshapes ever move, which of them always move together, and which meshes are always shown together.
    /// </summary>
    internal sealed class PokoFinish
    {
        readonly PokoOptimizer _o;
        readonly PokoAnimator _animator;
        readonly VRCAvatarDescriptor _avatar;
        PokoUsage Usage => _o.Usage;
        PokoOptions Options => _o.Options;

        /// <summary>Curves of the avatar's own controllers, for renderers and for everything that shows or hides them.</summary>
        readonly Dictionary<(string path, string property), List<(int clip, AnimationCurve curve)>> _curves = new Dictionary<(string, string), List<(int, AnimationCurve)>>();
        /// <summary>Curves that swap objects, like materials.</summary>
        readonly HashSet<string> _swaps = new HashSet<string>();
        /// <summary>The materials that any clip puts on a renderer, with the path in that clip.</summary>
        (string path, Material m)[] _worn;
        /// <summary>Clips that are not part of these controllers. They can not be rewritten, so what they animate keeps its name.</summary>
        PokoClips _foreign;
        readonly Dictionary<(string path, string property), (string path, string property)?> _map = new Dictionary<(string, string), (string, string)?>();
        Transform[] _order;

        public PokoFinish(PokoOptimizer o, PokoAnimator animator) { _o = o; _animator = animator; _avatar = o.Root.GetComponent<VRCAvatarDescriptor>(); }

        public void Run()
        {
            if (!_avatar) return;
            _order = _o.Root.GetComponentsInChildren<Transform>(true);
            _worn = _o.Clips.Read.SelectMany(c => AnimationUtility.GetObjectReferenceCurveBindings(c).SelectMany(b => AnimationUtility.GetObjectReferenceCurve(c, b).Select(k => (b.path, m: k.value as Material)))).Where(x => x.m).Distinct().ToArray();
            var all = _o.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(IsFree).ToList();
            if (all.Count == 0) return;
            // one without bones is only looked at when it can join one that has them
            var loose = Options.MergeMeshes && Options.MergeStaticMeshes ? _o.Root.GetComponentsInChildren<MeshRenderer>(true).Where(IsLoose).ToList() : new List<MeshRenderer>();
            Read(all.Concat<Renderer>(loose));
            if (!_animator.CanRename(new HashSet<string>(all.Select(r => Usage.Path(r.transform))))) return;
            var merged = false;
            foreach (var set in Sets(all, loose)) merged |= Join(set);
            if (_map.Count > 0) _animator.Rename(_map);
            if (merged) _o.Refresh();
        }

        /// <summary>Joins a set, or as much of it as looks the same. False when all of them stay apart.</summary>
        bool Join(List<Renderer> set)
        {
            var alone = set.Where(r => r is SkinnedMeshRenderer).ToList();
            // see-through meshes are sorted by distance as long as they are separate, so joining them needs a look
            var merged = JoinParts(set, (part, keep) => (_o.Look != null || PokoMeshes.Quiet(part)) && Build(part, keep), alone);
            foreach (var r in alone) Build(new List<Renderer> { r });
            return merged;
        }

        /// <summary>Joins all of them. When that looks different it finds the one that does not fit, so that one mesh does not keep all the others apart.</summary>
        /// <param name="build">Joins these, or only tries it when the second value is false. False when they have to stay as they are.</param>
        /// <param name="alone">Those that became a part of something are taken out of this list.</param>
        internal static bool JoinParts(List<Renderer> set, Func<List<Renderer>, bool, bool> build, List<Renderer> alone)
        {
            // the first one has to be a mesh with bones, because only such a mesh can take in others
            var rest = set.OrderBy(r => r is SkinnedMeshRenderer ? 0 : 1).ToList();
            if (rest.Count < 2 || !(rest[0] is SkinnedMeshRenderer)) return false;
            bool Joined() { if (!build(rest, true)) return false; alone.RemoveAll(rest.Contains); return true; }
            if (Joined()) return true;
            var merged = false;
            var parts = PokoMeshes.Apart(set);
            if (parts.Count > 1) { foreach (var part in parts) merged |= JoinParts(part, build, alone); return merged; }
            var misfits = new List<Renderer>();
            do
            {
                // the first so many fit together, and with the next one they do not
                int fit = 1, wrong = rest.Count;
                while (wrong - fit > 1) { var half = (fit + wrong) / 2; if (build(rest.Take(half).ToList(), false)) fit = half; else wrong = half; }
                // two that do not fit together: when the others fit without the first one, it is that one
                if (fit == 1 && rest.Count > 2 && rest[1] is SkinnedMeshRenderer)
                {
                    var first = rest[0];
                    rest.RemoveAt(0);
                    if (merged = Joined()) { misfits.Add(first); break; }
                    rest.Insert(0, first);
                }
                misfits.Add(rest[fit]);
                rest.RemoveAt(fit);
                // ponytail: every one of them costs several pictures, so after a few the rest stays apart. Raise it if avatars show up where that loses merges
            } while (rest.Count > 1 && !(merged = Joined()) && misfits.Count < 8);
            return merged | JoinParts(misfits, build, alone);
        }

        /// <summary>True for a mesh without bones that can become a part of a skinned one. Its object stays as a bone, so it may move and have a name that others know.</summary>
        bool IsLoose(MeshRenderer r) => r.transform != _o.Root.transform && PokoMeshes.WhySlotsFixed(_o, r) == null && !r.GetComponents<Component>().Any(Usage.IsComponentReferenced) && !r.sharedMaterials.Any(m => m && PokoMeshes.SpecialShader(m)) && !PokoMeshes.UsesPlace(_o, r);

        bool IsFree(SkinnedMeshRenderer r)
        {
            if (!r.sharedMesh || PokoStats.EditorOnly(r.transform, _o.Root.transform)) return false;
            var why = PokoMeshes.WhySlotsFixed(_o, r);
            // a shader that knows the vertices by their numbers can also come with a material that a menu puts on
            return why == null || why == "why.slotsFixed" && !Worn(r).Any(PokoMeshes.NeedsNumbers);
        }

        /// <summary>Materials that an animation puts on this renderer. A clip can be relative to an object below the avatar, like in <see cref="PokoClips.Properties"/>.</summary>
        IEnumerable<Material> Worn(Renderer r)
        {
            var path = "/" + Usage.Path(r.transform);
            return _worn.Where(x => path.EndsWith("/" + x.path, StringComparison.Ordinal)).Select(x => x.m);
        }

        // ---------------------------------------------------------------- reading the animator

        void Read(IEnumerable<Renderer> all)
        {
            var paths = new HashSet<string>();
            foreach (var r in all) for (var t = r.transform; t && t != _o.Root.transform; t = t.parent) paths.Add(Usage.Path(t));
            var clips = _animator.AllClips();
            for (var i = 0; i < clips.Length; i++)
            {
                foreach (var b in AnimationUtility.GetCurveBindings(clips[i]))
                {
                    if (!paths.Contains(b.path) || b.type == typeof(Transform)) continue;
                    // the switch of a PhysBone on the same object does not hide the mesh
                    if (b.propertyName == "m_Enabled" && !typeof(Renderer).IsAssignableFrom(b.type)) continue;
                    if (!_curves.TryGetValue((b.path, b.propertyName), out var l)) _curves[(b.path, b.propertyName)] = l = new List<(int, AnimationCurve)>();
                    l.Add((i, AnimationUtility.GetEditorCurve(clips[i], b)));
                }
                foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clips[i])) if (paths.Contains(b.path)) _swaps.Add(b.path);
            }
            var others = _o.Clips.Read.Except(clips).ToArray();
            _foreign = new PokoClips(others);
            if (others.Length > 0) _o.Report.Debug("[clips] not in the avatar's controllers: " + string.Join(", ", others.Take(20).Select(c => c.name)));
        }

        static string Text(float v, bool exact) => float.IsInfinity(v) ? "i" : v.ToString(exact ? "R" : "0.0000", CultureInfo.InvariantCulture);

        /// <summary>
        /// How a value moves in all clips together. Two values with the same text always move the same way. Without <paramref name="exact"/>
        /// they may differ by a factor, which is returned as <paramref name="scale"/>. A value that is always zero gives an empty text.
        /// </summary>
        string Movement((string, string) key, float value, bool exact, out float scale)
        {
            scale = 1;
            _curves.TryGetValue(key, out var curves);
            var keys = curves?.Select(c => c.curve.keys).ToArray() ?? new Keyframe[0][];
            var most = keys.SelectMany(k => k).Select(k => k.value).Append(value).OrderByDescending(Mathf.Abs).First();
            if (most == 0 && keys.SelectMany(k => k).All(k => (k.inTangent == 0 || float.IsInfinity(k.inTangent)) && (k.outTangent == 0 || float.IsInfinity(k.outTangent)))) return "";
            if (!exact) { if (most == 0) return null; scale = most; }
            var sb = new StringBuilder(Text(value / scale, exact));
            for (var i = 0; i < keys.Length; i++)
            {
                sb.Append('|').Append(curves[i].clip).Append(':').Append((int)curves[i].curve.preWrapMode).Append((int)curves[i].curve.postWrapMode);
                foreach (var k in keys[i])
                    sb.Append(';').Append(Text(k.time, true)).Append(',').Append(Text(k.value / scale, exact)).Append(',').Append(Text(k.inTangent / scale, exact)).Append(',').Append(Text(k.outTangent / scale, exact))
                        .Append(',').Append((int)k.weightedMode).Append(k.weightedMode == WeightedMode.None ? "" : Text(k.inWeight, true) + "/" + Text(k.outWeight, true));
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- meshes that are always shown together

        IEnumerable<List<Renderer>> Sets(List<SkinnedMeshRenderer> all, List<MeshRenderer> loose)
        {
            if (!Options.MergeMeshes) return all.Select(r => new List<Renderer> { r });
            var result = new List<(string key, List<SkinnedMeshRenderer> set)>();
            foreach (var r in all)
            {
                var key = Together(r);
                // when the bounds are measured again in every frame, the bone that carries them does not matter
                var home = key == null ? null : result.Where(x => x.key == key && Skin(x.set[0]) == Skin(r) && (r.rootBone && x.set.All(s => s.rootBone == r.rootBone) || !PokoMeshes.UsesPlace(_o, r) && !x.set.Any(s => PokoMeshes.UsesPlace(_o, s))) && !(IsFixed(r) && x.set.Any(IsFixed)) && !x.set.Any(s => FixedNames(s).Overlaps(FixedNames(r)) || Disturbs(s, r) || Disturbs(r, s))
                    && (Follows(r) == Follows(x.set[0]) || r.probeAnchor && (r.updateWhenOffscreen || x.set.Any(s => s.updateWhenOffscreen)))).Select(x => x.set).FirstOrDefault();
                if (home != null) home.Add(r); else result.Add((key, new List<SkinnedMeshRenderer> { r }));
            }
            var sets = result.Select(x => (x.key, set: x.set.ToList<Renderer>())).ToList();
            foreach (var r in loose)
            {
                var key = Together(r);
                if (key != null) sets.Where(x => x.key == key && !x.set.Any(s => Disturbs(s, r) || Disturbs(r, s))).Select(x => x.set).FirstOrDefault()?.Add(r);
            }
            return sets.Select(x => x.set);
        }

        /// <summary>What has to be equal as well, but only between two meshes with bones.</summary>
        static string Skin(SkinnedMeshRenderer r) => string.Join("|", r.quality, r.skinnedMotionVectors, r.probeAnchor ? r.probeAnchor.GetInstanceID() : 0);

        /// <summary>Other parts of the avatar know this object, so it has to be the one that stays.</summary>
        bool IsFixed(SkinnedMeshRenderer r) =>
            r.transform.childCount > 0 || r.GetComponents<Component>().Length > 2 || Usage.IsComponentReferenced(r) || Usage.ReferencesTo(r.transform).Any(c => c.transform != r.transform) || IsDanceFace(r)
            || Usage.IsNamedInComponent(r.name) || AllBones().Contains(r.transform)
            // the animations of this one would move the other one when it is gone
            || Usage.HasTwin(r.transform);

        /// <summary>True when an animation changes a setting that the materials of <paramref name="a"/> do not have, but those of <paramref name="b"/> do.</summary>
        bool Disturbs(Renderer a, Renderer b) => _idle.TryGetValue(a, out var names) && names.Any(n => b.sharedMaterials.Any(m => m && m.HasProperty(n)));
        readonly Dictionary<Renderer, HashSet<string>> _idle = new Dictionary<Renderer, HashSet<string>>();

        HashSet<Transform> _bones;
        HashSet<Transform> AllBones() => _bones ??= new HashSet<Transform>(_o.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(r => r.bones).Where(b => b));

        /// <summary>Everything that has to be equal before two meshes can become one. Null when a mesh has to stay alone.</summary>
        string Together(Renderer r)
        {
            var path = Usage.Path(r.transform);
            // animations only find the first of two objects with the same name, so what this one does can not be read from them
            if (!Usage.IsReachedByPath(r.transform) || r.sharedMaterials.Any(m => m && PokoMeshes.SpecialShader(m))) return null;
            if (_swaps.Contains(path) || _foreign.Properties(path).Count > 0 || r is SkinnedMeshRenderer && Usage.AnimatedProperties(r.transform).Any(p => p.StartsWith("m_Local") || p.StartsWith("localEuler"))) return null;
            var shown = new SortedSet<string>(StringComparer.Ordinal);
            for (var t = r.transform; t && t != _o.Root.transform; t = t.parent)
            {
                var key = (Usage.Path(t), "m_IsActive");
                if (_foreign.Properties(key.Item1).Contains("m_IsActive")) return null;
                // an animation with this path only switches the first object that has it
                if (_curves.ContainsKey(key) && Usage.IsReachedByPath(t))
                {
                    var on = Movement(key, t.gameObject.activeSelf ? 1 : 0, true, out _);
                    // off in every clip: nothing ever shows it, so it must not get into a mesh that is always there
                    if (on == "") return null;
                    shown.Add(on);
                }
                else if (!t.gameObject.activeSelf) return null;
            }
            if (_curves.ContainsKey((path, "m_Enabled")))
            {
                var on = Movement((path, "m_Enabled"), r.enabled ? 1 : 0, true, out _);
                if (on == "") return null;
                shown.Add("e" + on);
            }
            else if (!r.enabled) return null;

            // an animation of a material changes all slots of a mesh, so the others need the same animation
            var moving = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var k in _curves.Keys.Where(k => k.path == path))
            {
                if (k.property.StartsWith("blendShape.") || k.property == "m_IsActive" || k.property == "m_Enabled") continue;
                var name = k.property.StartsWith("material.") ? k.property.Substring(9).Split('.')[0] : null;
                if (name != null && !r.sharedMaterials.Any(m => m && m.HasProperty(name)))
                {
                    if (!_idle.TryGetValue(r, out var idle)) _idle[r] = idle = new HashSet<string>();
                    idle.Add(name);
                    continue;
                }
                // while no animation writes it, Unity gives back the value of the first material of the mesh to all of its slots
                var rest = 0f;
                if (!_animator.IsAlwaysWritten(k.path, k.property)) AnimationUtility.GetFloatValue(_o.Root, EditorCurveBinding.FloatCurve(k.path, r.GetType(), k.property), out rest);
                moving.Add(k.property + "=" + Movement(k, rest, true, out _));
            }
            var mesh = PokoMeshBuilder.Part.Of(r).Mesh;
            return string.Join("\n", r.gameObject.layer, r.tag, r.shadowCastingMode, r.receiveShadows, r.lightProbeUsage, r.reflectionProbeUsage, r.allowOcclusionWhenDynamic, r.renderingLayerMask, r.sortingLayerID, r.sortingOrder,
                mesh.normals.Length > 0, mesh.tangents.Length > 0,
                string.Join("\n", shown), "#", string.Join("\n", moving));
        }

        /// <summary>The bone that carries the bounds. Empty bones below it do not move by themselves, so they are the same place.</summary>
        int Follows(SkinnedMeshRenderer r)
        {

            if (!r.probeAnchor || !r.rootBone) return r.rootBone ? r.rootBone.GetInstanceID() : 0;
            var t = r.rootBone;
            while (t.parent && t != _o.Root.transform && t.parent != _o.Root.transform && t.GetComponents<Component>().Length == 1 && !Weighted().Contains(t) && !Usage.IsHumanoid(t) && !Usage.IsAnimated(t) && !Usage.ReferencesTo(t).Any(c => !(c is SkinnedMeshRenderer))) t = t.parent;
            return t.GetInstanceID();
        }

        HashSet<Transform> _weighted;
        HashSet<Transform> Weighted()
        {
            if (_weighted != null) return _weighted;
            _weighted = PokoUsage.WeightedBones(_o.Root);
            foreach (var p in _o.Root.GetComponentsInChildren<VRC.Dynamics.VRCPhysBoneBase>(true)) { p.InitTransforms(true); _weighted.UnionWith(p.bones.Select(b => b.transform).Where(b => b)); }
            return _weighted;
        }

        // ---------------------------------------------------------------- blendshapes

        /// <summary>Worlds that play MMD dances move these shapes of the object "Body" by name.</summary>
        static readonly HashSet<string> Dance = new HashSet<string>((
            "a|Ah|あ|i|Ch|い|u|U|う|e|E|え|o|Oh|お|Niyari|Grin|にやり|Mouse_2|∧|Wa|ワ|Omega|ω|Mouse_1|▲|MouseUP|Mouth Horn Raise|口角上げ|MouseDW|Mouth Horn Lower|口角下げ|MouseWD|Mouth Side Widen|口横広げ|n|ん|" +
            "Niyari2|にやり２|a 2|あ２|□|ω□|Smile|にっこり|Pero|ぺろっ|Bero-tehe|てへぺろ|Bero-tehe2|てへぺろ２|Blink|まばたき|Blink Happy|笑い|> <|Close><|はぅ|EyeSmall|Pupil|瞳小|Wink-c|Wink 2 Right|ｳｨﾝｸ２右|" +
            "Wink-b|Wink 2|ウィンク２|Wink|ウィンク|Wink-a|Wink Right|ウィンク右|Howawa|Calm|なごみ|Jito-eye|Stare|じと目|Ha!!!|Surprised|びっくり|Kiri-eye|Slant|ｷﾘｯ|EyeHeart|Heart|はぁと|EyeStar|Star Eye|星目|" +
            "EyeFunky|恐ろしい子！|O O|はちゅ目|EyeSmall-v|瞳縦潰れ|EyeUnderli|光下|EyHi-Off|ハイライト消|EyeRef-off|映り込み消|Smily|Cheerful|にこり|Up|Upper|上|Down|Lower|下|Serious|真面目|Trouble|Sadness|困る|" +
            "Get angry|Anger|怒り|Front|前|Joy|喜び|Wao!?|わぉ!?|Howawa ω|なごみω|Wail|悲しむ|Hostility|敵意|Blush|照れ|ToothAnon|歯無し下|ToothBnon|歯無し上|涙|しいたけ|なぬ！|はんっ！|えー|睨み|睨む|白目|瞳大|頬染め|青ざめ").Split('|'));

        bool IsDanceFace(SkinnedMeshRenderer r) => IsDanceFace(_o, r);
        static bool IsDanceFace(PokoOptimizer o, SkinnedMeshRenderer r) => o.Settings.KeepMmd && r.name == "Body" && r.transform.parent == o.Root.transform;
        /// <summary>True for the face that MMD dances look for, when it has shapes for them.</summary>
        public static bool Dances(PokoOptimizer o, SkinnedMeshRenderer r) => IsDanceFace(o, r) && Enumerable.Range(0, r.sharedMesh.blendShapeCount).Any(i => Dance.Contains(r.sharedMesh.GetBlendShapeName(i)));

        /// <summary>Shapes that something else than the avatar's animator looks for by name or by number.</summary>
        HashSet<int> FixedShapes(SkinnedMeshRenderer r)
        {
            var mesh = r.sharedMesh;
            var set = new HashSet<int>();
            var look = _avatar.customEyeLookSettings;
            if (look.eyelidsSkinnedMesh == r && look.eyelidsBlendshapes != null) set.UnionWith(look.eyelidsBlendshapes.Where(i => i >= 0 && i < mesh.blendShapeCount));
            var ofAvatar = Usage.ReferencesTo(r.transform).Contains(_avatar);
            var foreign = _foreign.Properties(Usage.Path(r.transform));
            var dance = IsDanceFace(r);
            for (var i = 0; i < mesh.blendShapeCount; i++)
            {
                var n = mesh.GetBlendShapeName(i);
                if (Usage.IsNamedInComponent(n, ofAvatar) || foreign.Contains("blendShape." + n) || dance && Dance.Contains(n)) set.Add(i);
            }
            return set;
        }

        readonly Dictionary<SkinnedMeshRenderer, HashSet<string>> _fixedNames = new Dictionary<SkinnedMeshRenderer, HashSet<string>>();
        /// <summary>One mesh can not have two shapes with the same name, and these names must not change.</summary>
        HashSet<string> FixedNames(SkinnedMeshRenderer r) =>
            _fixedNames.TryGetValue(r, out var names) ? names : _fixedNames[r] = new HashSet<string>(FixedShapes(r).Select(r.sharedMesh.GetBlendShapeName));

        sealed class Mover { public int Part, Index; public string Name; public float Scale = 1, Frame; public bool Fixed; }

        /// <summary>Builds one mesh out of these, with only the shapes and bones that do something. False when nothing changed or when it would look different.</summary>
        /// <param name="keep">False to only find out whether several of them can be joined.</param>
        bool Build(List<Renderer> set, bool keep = true)
        {
            var skinned = set.OfType<SkinnedMeshRenderer>().ToList();
            var host = skinned.FirstOrDefault(IsFixed) ?? skinned[0];
            if (set.Count > 1) set = set.OrderBy(r => Array.IndexOf(_order, r.transform)).ToList();
            var parts = new List<PokoMeshBuilder.Part>();
            var materials = new List<Material>();
            var groups = new Dictionary<string, List<Mover>>();
            var order = new List<string>();
            var map = new Dictionary<(string, string), (string, string)?>();
            int removed = 0, joined = 0, bones = 0;
            foreach (var one in set)
            {
                var part = PokoMeshBuilder.Part.Of(one);
                part.OutSlot = Enumerable.Range(materials.Count, part.Mesh.subMeshCount).ToArray();
                part.Flip = PokoMeshBuilder.Mirrored(one) != PokoMeshBuilder.Mirrored(host);
                // such a mesh is never joined with others, so all of its vertices can keep their numbers
                if (Worn(one).Any(PokoShader.UsesVertexNumbers)) part.Numbered = part.OutSlot.Select(_ => true).ToArray();
                materials.AddRange(one.sharedMaterials);
                var p = parts.Count;
                parts.Add(part);
                if (!(one is SkinnedMeshRenderer r)) { part.Rigid = one.transform; continue; }
                bones += SpareBones(r);
                var path = Usage.Path(r.transform);
                var reached = Usage.IsReachedByPath(r.transform);
                var stay = part.Mesh.blendShapeCount > 0 ? FixedShapes(r) : null;
                for (var i = 0; i < part.Mesh.blendShapeCount; i++)
                {
                    var n = part.Mesh.GetBlendShapeName(i);
                    var curve = (path, "blendShape." + n);
                    var moves = reached && _curves.ContainsKey(curve);
                    var single = part.Mesh.GetBlendShapeFrameCount(i) == 1 && part.Mesh.GetBlendShapeFrameWeight(i, 0) > 0;
                    var frame = part.Mesh.GetBlendShapeFrameWeight(i, 0);
                    var mover = new Mover { Part = p, Index = i, Name = n, Frame = frame, Fixed = stay.Contains(i) };
                    var key = p + "/" + i;
                    if (!mover.Fixed && Options.RemoveBlendShapes)
                    {
                        if (part.Weights[i] == 0 && (!moves || Movement(curve, 0, true, out _) == "")) { removed++; if (moves) map[curve] = null; continue; }
                        if (!moves && single) { part.Bake.Add(i); removed++; continue; }
                    }
                    if (!mover.Fixed && Options.MergeSameShapes && moves && single && _curves[curve].SelectMany(c => c.curve.keys).All(k => k.value >= 0 && k.value <= frame) && part.Weights[i] >= 0 && part.Weights[i] <= frame)
                        key = Movement(curve, part.Weights[i], false, out mover.Scale) ?? key;
                    if (!groups.TryGetValue(key, out var l)) { groups[key] = l = new List<Mover>(); order.Add(key); }
                    else joined++;
                    l.Add(mover);
                }
            }
            if (set.Count == 1 && removed + joined == 0 && (bones == 0 || !Options.RemoveBones)) return false;

            // the shapes that something looks for by name choose their names first
            var home = Usage.Path(host.transform);
            var names = new HashSet<string>(order.SelectMany(k => groups[k]).Where(m => m.Fixed).Select(m => m.Name));
            // a shape of another mesh must not become one that the dances look for
            if (IsDanceFace(host)) names.UnionWith(Dance);
            var shapes = new List<PokoMeshBuilder.Shape>();
            foreach (var l in order.Select(k => groups[k]))
            {
                var first = l.OrderByDescending(m => m.Scale).First();
                var name = first.Name;
                if (!first.Fixed) for (var k = 2; !names.Add(name); k++) name = first.Name + "_" + k;
                var shape = new PokoMeshBuilder.Shape { Name = name, Weight = parts[first.Part].Weights[first.Index] };
                foreach (var m in l.OrderByDescending(m => m == first))
                {
                    shape.Sources.Add((m.Part, m.Index));
                    // what the other shape adds at the moment when the first one is fully out
                    shape.Scales.Add(m == first ? 1 : m.Scale / first.Scale * first.Frame / m.Frame);
                    var curve = (Usage.Path(set[m.Part].transform), "blendShape." + m.Name);
                    if (!_curves.ContainsKey(curve) || !Usage.IsReachedByPath(set[m.Part].transform)) continue;
                    if (m != first) map[curve] = null;
                    else if (curve.Item1 != home || name != m.Name) map[curve] = (home, "blendShape." + name);
                }
                shapes.Add(shape);
            }

            // curves for shapes that the host did not have must not find the ones that it gets now
            if (set.Count > 1)
                foreach (var k in _curves.Keys.Where(k => k.path == home && k.property.StartsWith("blendShape.", StringComparison.Ordinal) && host.sharedMesh.GetBlendShapeIndex(k.property.Substring(11)) < 0)) map[k] = null;

            // A mesh for a picture is built without the shapes that have no weight, because they can not be seen and take most of the time. It still has the skin that was
            // shrunk away: the clothes over it are not in the picture, so what is left of it could be seen there and would keep the meshes apart
            var pictures = set.Count > 1 && _o.Look != null;
            PokoMeshBuilder built = null;
            List<PokoMeshBuilder.Shape> used = null;
            void Make(bool last)
            {
                used = last ? shapes : shapes.Where(s => s.Weight != 0).ToList();
                foreach (var p in parts) p.DropShrunk = last && Options.RemoveHiddenPolygons;
                built = PokoMeshBuilder.Build(Usage, host.sharedMesh.name, parts, materials.Count, used);
                _o.Store.Add(built.Mesh, host.name);
            }
            Make(keep && !pictures);
            var always = skinned.All(r => r.updateWhenOffscreen);
            var bounds = set.Count == 1 ? host.localBounds : PokoMeshes.MergeBounds(set, host.rootBone ? host.rootBone : host.transform);
            PokoMeshes.MakeRoom(ref bounds, set, host.rootBone ? host.rootBone : host.transform, Usage);
            // these had no reliable bounds of their own, so make room for them in every direction they can swing to
            if (!always) foreach (var r in skinned) if (r.updateWhenOffscreen) bounds.Encapsulate(new Bounds(Vector3.zero, Vector3.one * (Reach(r, host.rootBone ? host.rootBone : host.transform) * 2.5f)));
            void Fill(SkinnedMeshRenderer r)
            {
                r.sharedMesh = built.Mesh;
                r.bones = built.Bones;
                r.sharedMaterials = materials.ToArray();
                r.localBounds = bounds;
                r.updateWhenOffscreen = always;
                for (var i = 0; i < used.Count; i++) r.SetBlendShapeWeight(i, used[i].Weight);
            }
            if (pictures)
            {
                var trial = new GameObject(host.name) { hideFlags = HideFlags.HideAndDontSave };
                try
                {
                    trial.transform.SetParent(host.transform.parent, false);
                    trial.transform.localPosition = host.transform.localPosition; trial.transform.localRotation = host.transform.localRotation; trial.transform.localScale = host.transform.localScale;
                    var t = trial.AddComponent<SkinnedMeshRenderer>();
                    EditorUtility.CopySerialized(host, t);
                    Fill(t);
                    var before = _o.Look.Take(set);
                    if (!_o.Look.Judge(_o.Report, host.name, _o.Look.Compare(before, _o.Look.Take(new[] { t }, before)))) { Object.DestroyImmediate(trial); trial = null; _o.Store.Drop(built.Mesh); return false; }
                }
                finally { if (trial) Object.DestroyImmediate(trial); }
            }
            if (!keep) { _o.Store.Drop(built.Mesh); return true; }
            if (pictures) { _o.Store.Drop(built.Mesh); Make(true); }
            MoveEyelids(set, shapes);
            Fill(host);
            foreach (var kv in map) _map[kv.Key] = kv.Value;
            if (set.Count > 1)
            {
                _o.Report.Done(PokoZone.Mesh, "log.merged", host.name, set.Count, string.Join(", ", set.Select(r => r.name)));
                foreach (var r in set)
                {
                    if (r == host) continue;
                    if (r is SkinnedMeshRenderer) { Object.DestroyImmediate(r.gameObject); continue; }
                    var filter = r.GetComponent<MeshFilter>();
                    Object.DestroyImmediate(r); Object.DestroyImmediate(filter);
                }
            }
            if (removed > 0) _o.Report.Done(PokoZone.Mesh, "log.shapes", host.name, removed);
            if (joined > 0) _o.Report.Done(PokoZone.Mesh, "log.sameShapes", host.name, joined);
            if (bones > 0) _o.Report.Done(PokoZone.Bone, "log.boneSlots", host.name, bones);
            var dropped = parts.Sum(x => x.Dropped);
            if (dropped > 0) _o.Report.Done(PokoZone.Mesh, "log.hiddenPolygons", host.name, dropped);
            return true;
        }

        /// <summary>How far the farthest vertex is away from a bone.</summary>
        static float Reach(SkinnedMeshRenderer r, Transform from)
        {
            var baked = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            PokoLook.Bake(r, baked);
            var m = from.worldToLocalMatrix * r.transform.localToWorldMatrix;
            var most = 0f;
            foreach (var v in baked.vertices) most = Mathf.Max(most, m.MultiplyPoint3x4(v).sqrMagnitude);
            Object.DestroyImmediate(baked);
            return Mathf.Sqrt(most);
        }

        /// <summary>Entries in the bone list of a mesh that no vertex uses. The graphics card still gets a matrix for each of them.</summary>
        static int SpareBones(SkinnedMeshRenderer r)
        {
            var hit = new bool[r.bones.Length];
            foreach (var w in r.sharedMesh.GetAllBoneWeights()) if (w.weight > 0 && w.boneIndex < hit.Length) hit[w.boneIndex] = true;
            return hit.Count(h => !h);
        }

        /// <summary>The avatar knows its eyelid shapes by number.</summary>
        void MoveEyelids(List<Renderer> set, List<PokoMeshBuilder.Shape> shapes)
        {
            var look = _avatar.customEyeLookSettings;
            var part = set.FindIndex(r => r == look.eyelidsSkinnedMesh);
            if (part < 0 || look.eyelidsBlendshapes == null) return;
            look.eyelidsBlendshapes = look.eyelidsBlendshapes.Select(i => i < 0 ? i : shapes.FindIndex(s => s.Sources.Contains((part, i)))).ToArray();
            _avatar.customEyeLookSettings = look;
        }
    }
}
