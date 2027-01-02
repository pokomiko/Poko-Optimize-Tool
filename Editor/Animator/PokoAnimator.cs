using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>
    /// The finished FX animator during an upload. Works on its own copy of the controller, so animator files in the project are never changed.
    /// </summary>
    internal sealed class PokoAnimator
    {
        const string One = "Poko/One";
        /// <summary>A layer that needs more parameters or combinations than this stays as it is.</summary>
        const int MaxParameters = 3, MaxResults = 64;
        readonly PokoOptimizer _o;
        readonly VRCAvatarDescriptor _avatar;
        readonly HashSet<AnimatorController> _own = new HashSet<AnimatorController>();
        /// <summary>Controllers that were too much to copy. The next step would only wait for the same thing again.</summary>
        readonly HashSet<AnimatorController> _tooBig = new HashSet<AnimatorController>();
        PokoLimit _limit = new PokoLimit();
        public PokoAnimator(PokoOptimizer o) { _o = o; _avatar = o.Root.GetComponent<VRCAvatarDescriptor>(); }

        /// <summary>Runs one step. When it runs away, the avatar gets back the animator it had and the step is left out. False when that happened.</summary>
        public bool Run(Action step)
        {
            if (!_avatar) return true;
            var own = _own.ToArray();
            var layers = _avatar.baseAnimationLayers?.ToArray();
            var special = _avatar.specialAnimationLayers?.ToArray();
            _limit = new PokoLimit();
            try { step(); return true; }
            catch (PokoTooMuch e)
            {
                _avatar.baseAnimationLayers = layers;
                _avatar.specialAnimationLayers = special;
                _own.Clear();
                _own.UnionWith(own);
                _o.Report.Keep(PokoZone.Animator, "FX", "why.tooMuch");
                _o.Report.Debug("[limit] " + e.Message);
                return false;
            }
        }

        /// <summary>The same for a step that says whether it changed something. False also when it was left out.</summary>
        public bool Change(Func<bool> step) { var changed = false; return Run(() => changed = step()) && changed; }

        AnimatorController Fx => _avatar && _avatar.baseAnimationLayers != null
            ? _avatar.baseAnimationLayers.Where(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX && !l.isDefault).Select(l => l.animatorController as AnimatorController).FirstOrDefault(c => c) : null;

        IEnumerable<AnimatorController> Controllers() => (_avatar.baseAnimationLayers ?? new VRCAvatarDescriptor.CustomAnimLayer[0]).Concat(_avatar.specialAnimationLayers ?? new VRCAvatarDescriptor.CustomAnimLayer[0])
            .Where(l => !l.isDefault).Select(l => l.animatorController as AnimatorController).Where(c => c).Distinct().ToArray();

        // ---------------------------------------------------------------- own copy

        static bool IsPart(Object o) => o is AnimatorController || o is AnimatorStateMachine || o is AnimatorState || o is AnimatorTransitionBase || o is BlendTree || o is StateMachineBehaviour;

        /// <summary>A complete copy of a controller, used by the avatar from now on. Clips are shared until one has to change.</summary>
        AnimatorController Own(AnimatorController source)
        {
            if (_own.Contains(source)) return source;
            if (_tooBig.Contains(source)) throw new PokoTooMuch(source.name + " was too much to copy before");
            var map = new Dictionary<Object, Object>();
            var todo = new Queue<Object>();
            Object Take(Object o)
            {
                if (!o || !IsPart(o) || o is AnimatorController && o != source) return o;
                if (map.TryGetValue(o, out var copy)) return copy;
                _limit.Check();
                if (o is StateMachineBehaviour) copy = Object.Instantiate(o);
                else { copy = (Object)Activator.CreateInstance(o.GetType()); EditorUtility.CopySerialized(o, copy); }
                copy.name = o.name;
                copy.hideFlags = HideFlags.HideInHierarchy;
                map[o] = copy;
                // a controller names itself in its layers and parameters, so a copy must never be copied again
                map[copy] = copy;
                todo.Enqueue(copy);
                return _o.Store.AddPart(copy);
            }
            // Unity builds a controller again whenever something in it changes. So the parts are finished first and the controller, which is
            // the first in the queue, gets them at the very end. The other way round, every single part takes longer the more there are.
            var changed = new Stack<SerializedObject>();
            AnimatorController result;
            try
            {
                result = (AnimatorController)Take(source);
                result.hideFlags = HideFlags.None;
                while (todo.Count > 0)
                {
                    var so = new SerializedObject(todo.Dequeue());
                    changed.Push(so);
                    var it = so.GetIterator();
                    var enter = true;
                    while (it.Next(enter))
                    {
                        enter = it.propertyType == SerializedPropertyType.Generic;
                        if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                        var now = it.objectReferenceValue;
                        var next = Take(now);
                        if (next != now) it.objectReferenceValue = next;
                    }
                }
                while (changed.Count > 0) using (var so = changed.Pop()) so.ApplyModifiedPropertiesWithoutUndo();
            }
            catch (PokoTooMuch) { _tooBig.Add(source); throw; }
            finally { foreach (var so in changed) so.Dispose(); }
            VRCAvatarDescriptor.CustomAnimLayer[] Swap(VRCAvatarDescriptor.CustomAnimLayer[] layers)
            {
                for (var i = 0; layers != null && i < layers.Length; i++) if (layers[i].animatorController == source) layers[i].animatorController = result;
                return layers;
            }
            _avatar.baseAnimationLayers = Swap(_avatar.baseAnimationLayers);
            _avatar.specialAnimationLayers = Swap(_avatar.specialAnimationLayers);
            _own.Add(result);
            return result;
        }

        /// <summary>Changes many parts of an own controller at once. Without its layers, Unity does not build it again after each of them.</summary>
        static void Apart(AnimatorController own, Action<AnimatorControllerLayer[]> change)
        {
            var layers = own.layers;
            // a synced layer keeps its motions with the states of another layer, so it stays where it is
            var apart = layers.All(l => l.syncedLayerIndex < 0);
            if (apart) own.layers = new AnimatorControllerLayer[0];
            try { change(layers); }
            finally { if (apart) own.layers = layers; }
        }

        // ---------------------------------------------------------------- reading

        static IEnumerable<AnimatorStateMachine> Machines(AnimatorStateMachine m) => m ? new[] { m }.Concat(m.stateMachines.SelectMany(c => Machines(c.stateMachine))) : Enumerable.Empty<AnimatorStateMachine>();
        static IEnumerable<AnimatorState> States(AnimatorStateMachine m) => Machines(m).SelectMany(x => x.states).Select(s => s.state).Where(s => s);
        static IEnumerable<StateMachineBehaviour> Behaviours(AnimatorStateMachine m) => Machines(m).SelectMany(x => x.behaviours).Concat(States(m).SelectMany(s => s.behaviours)).Where(b => b);
        static IEnumerable<AnimatorTransitionBase> Transitions(AnimatorStateMachine m) => Machines(m).SelectMany(x => x.anyStateTransitions.Cast<AnimatorTransitionBase>().Concat(x.entryTransitions).Concat(x.stateMachines.SelectMany(c => x.GetStateMachineTransitions(c.stateMachine))))
            .Concat(States(m).SelectMany(s => s.transitions));

        static IEnumerable<AnimationClip> Clips(Motion m) => m is AnimationClip c ? new[] { c } : m is BlendTree t ? t.children.SelectMany(x => Clips(x.motion)) : Enumerable.Empty<AnimationClip>();
        static IEnumerable<BlendTree> Trees(Motion m) => m is BlendTree t ? new[] { t }.Concat(t.children.SelectMany(x => Trees(x.motion))) : Enumerable.Empty<BlendTree>();

        // Some shader tools animate every setting of every material, which gives clips with thousands of curves. Bindings are compared
        // by number, because comparing them directly builds a new text every time.
        readonly Dictionary<(string path, Type type, string property, bool reference), int> _numbers = new Dictionary<(string, Type, string, bool), int>();
        readonly List<EditorCurveBinding> _curves = new List<EditorCurveBinding>();
        readonly List<bool> _exists = new List<bool>();
        readonly Dictionary<int, float?> _values = new Dictionary<int, float?>();
        readonly Dictionary<AnimationClip, int[]> _live = new Dictionary<AnimationClip, int[]>();
        readonly Dictionary<AnimationClip, bool> _constant = new Dictionary<AnimationClip, bool>();

        int Number(EditorCurveBinding b)
        {
            var key = (b.path, b.type, b.propertyName, b.isPPtrCurve);
            if (_numbers.TryGetValue(key, out var n)) return n;
            _numbers[key] = n = _curves.Count;
            _curves.Add(b);
            _exists.Add(AnimationUtility.GetAnimatedObject(_o.Root, b) && !IsUnread(b));
            return n;
        }

        /// <summary>
        /// True for a parameter that a clip writes and nothing ever reads. Modular Avatar notes in such a parameter whether an object is on, and only
        /// needs it when something else depends on that object.
        /// </summary>
        bool IsUnread(EditorCurveBinding b)
        {
            if (b.type != typeof(Animator) || b.path.Length > 0) return false;
            if (_unread == null)
            {
                _unread = new HashSet<string>(Controllers().SelectMany(c => c.parameters).Select(p => p.name));
                _unread.ExceptWith(ReadIn(Controllers()));
                _unread.RemoveWhere(n => _o.Usage.IsNamedInComponent(n));
                if (_avatar.expressionParameters && _avatar.expressionParameters.parameters != null) _unread.ExceptWith(_avatar.expressionParameters.parameters.Select(p => p.name));
            }
            return _unread.Contains(b.propertyName);
        }
        HashSet<string> _unread;

        /// <summary>Parameters that the layers of these controllers use, and everything that a state behaviour names.</summary>
        HashSet<string> ReadIn(IEnumerable<AnimatorController> controllers)
        {
            var read = new HashSet<string> { One };
            foreach (var c in Controllers()) foreach (var b in c.layers.SelectMany(l => Behaviours(l.stateMachine))) read.UnionWith(Strings(b));
            foreach (var m in controllers.SelectMany(c => c.layers).Select(l => l.stateMachine))
            {
                read.UnionWith(Transitions(m).SelectMany(t => t.conditions).Select(c => c.parameter));
                foreach (var s in States(m))
                {
                    if (s.speedParameterActive) read.Add(s.speedParameter);
                    if (s.timeParameterActive) read.Add(s.timeParameter);
                    if (s.mirrorParameterActive) read.Add(s.mirrorParameter);
                    if (s.cycleOffsetParameterActive) read.Add(s.cycleOffsetParameter);
                    foreach (var t in Trees(s.motion))
                    {
                        if (t.blendType != BlendTreeType.Direct) { read.Add(t.blendParameter); if (t.blendType != BlendTreeType.Simple1D) read.Add(t.blendParameterY); }
                        else foreach (var x in t.children) read.Add(x.directBlendParameter);
                    }
                }
            }
            return read;
        }

        /// <summary>What a clip changes on this avatar. Curves for objects that do not exist, and for parameters that nothing reads, have no effect.</summary>
        int[] Live(AnimationClip c)
        {
            if (!_live.TryGetValue(c, out var l)) _live[c] = l = _o.CurvesOf(c).Concat(AnimationUtility.GetObjectReferenceCurveBindings(c)).Select(Number).Where(n => _exists[n]).ToArray();
            return l;
        }

        HashSet<int> Live(AnimatorStateMachine m) => new HashSet<int>(States(m).SelectMany(s => Clips(s.motion)).Distinct().SelectMany(Live));

        /// <summary>The value a property has on the avatar itself, which is what write defaults give back.</summary>
        float? Value(int n)
        {
            if (!_values.TryGetValue(n, out var v)) _values[n] = v = AnimationUtility.GetFloatValue(_o.Root, _curves[n], out var f) ? f : (float?)null;
            return v;
        }

        bool IsConstant(AnimationClip c)
        {
            if (_constant.TryGetValue(c, out var known)) return known;
            return _constant[c] = AnimationUtility.GetObjectReferenceCurveBindings(c).Length == 0 && _o.CurvesOf(c).All(b => Constant(c, b) != null);
        }

        /// <summary>The value of a curve that never changes.</summary>
        static float? Constant(AnimationClip c, EditorCurveBinding b)
        {
            var k = AnimationUtility.GetEditorCurve(c, b).keys;
            return k.Length > 0 && k.All(x => x.value == k[0].value && (k.Length == 1 || Flat(x))) ? k[0].value : (float?)null;
        }
        static bool Flat(Keyframe k) => (k.inTangent == 0 || float.IsInfinity(k.inTangent)) && (k.outTangent == 0 || float.IsInfinity(k.outTangent));

        // ---------------------------------------------------------------- layers

        /// <summary>A parameter that a layer depends on, with the values it can have.</summary>
        sealed class Choice { public string Name; public float[] Values; }
        /// <summary>A layer that only depends on the present values of its parameters. One result for every combination of them.</summary>
        sealed class Toggle { public int Layer; public Choice[] Choices; public AnimatorState[] Results; public HashSet<int> Bindings; }

        /// <summary>This and the other steps return false when they changed nothing.</summary>
        public bool Layers()
        {
            var fx = Fx;
            if (!fx) return false;
            // the layer controls and drivers in an override controller can not be seen here
            if ((_avatar.baseAnimationLayers ?? new VRCAvatarDescriptor.CustomAnimLayer[0]).Concat(_avatar.specialAnimationLayers ?? new VRCAvatarDescriptor.CustomAnimLayer[0]).Any(l => !l.isDefault && l.animatorController && !(l.animatorController is AnimatorController))) return false;
            var layers = fx.layers;
            if (layers.Any(l => l.syncedLayerIndex >= 0)) return false;
            var controls = Controllers().SelectMany(c => c.layers).SelectMany(l => Behaviours(l.stateMachine)).OfType<VRCAnimatorLayerControl>().Where(c => c.playable == VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.FX).ToArray();
            var faded = new HashSet<int>(controls.Select(c => c.layer));
            var first = _o.Settings.KeepMmd ? 3 : 1;
            var live = layers.Select(l => Live(l.stateMachine)).ToArray();

            _defaults = layers.SelectMany(l => States(l.stateMachine)).All(s => s.writeDefaultValues);

            var remove = new HashSet<int>();
            if (_o.Options.RemoveUselessLayers)
                for (var i = first; i < layers.Length; i++)
                    // a control that fades an empty layer would fade the next one when it is gone
                    if (!Behaviours(layers[i].stateMachine).Any() && !faded.Contains(i) && (live[i].Count == 0 || layers[i].defaultWeight == 0)) remove.Add(i);
            // With an additive layer even empty layers, below and above it, decide when Unity gives a bone its own pose back. Hardly any avatar has one, so they all stay there.
            if (layers.Any(l => l.blendingMode == AnimatorLayerBlendingMode.Additive)) remove.Clear();
            // Unity takes over a setting of a material as soon as any layer has a curve for it, whatever the weight of that layer is
            var elsewhere = new HashSet<int>(Enumerable.Range(0, layers.Length).Where(i => !remove.Contains(i)).SelectMany(i => live[i]));
            remove.RemoveWhere(i => live[i].Any(n => _curves[n].propertyName.StartsWith("material.", StringComparison.Ordinal) && !elsewhere.Contains(n)));
            var useless = remove.Count;

            var toggles = new List<Toggle>();
            var known = _o.Options.MergeToggleLayers ? Choices(fx) : null;
            var idle = remove.ToArray();
            for (var again = true; again;)
            {
                if (_o.Options.MergeToggleLayers)
                {
                    _base = Base(fx, layers, faded, live);
                    var users = new int[_curves.Count];
                    for (var i = 0; i < layers.Length; i++) if (!remove.Contains(i)) foreach (var id in live[i]) users[id]++;
                    // the merged layer is the last one, and an additive layer changes what the layers before it do to things that are on or off
                    var last = Array.FindLastIndex(layers, l => l.blendingMode == AnimatorLayerBlendingMode.Additive);
                    for (var i = Mathf.Max(first, last + 1); i < layers.Length; i++)
                    {
                        if (remove.Contains(i) || faded.Contains(i)) continue;
                        var why = Read(layers[i], i, live, users, known, out var t);
                        if (why == null) toggles.Add(t);
                        else _o.Report.Debug($"[layer] {layers[i].name}: kept, {why}");
                    }
                    if (toggles.Count < 2) toggles.Clear();
                }
                if (!_defaults)
                {
                    // Write defaults work differently as soon as one state is without them. When the last such state would go, another layer could
                    // start to give values back that it kept before, so those layers stay as they are.
                    bool Keeps(int i) => States(layers[i].stateMachine).Any(s => !s.writeDefaultValues);
                    var stay = Enumerable.Range(0, layers.Length).Where(i => !remove.Contains(i) && toggles.All(t => t.Layer != i)).ToArray();
                    if (!stay.Any(Keeps) && stay.Any(i => live[i].Count > 0 && !IsComplete(layers[i].stateMachine, live[i])))
                    {
                        toggles.RemoveAll(t => Keeps(t.Layer));
                        if (toggles.Count < 2) toggles.Clear();
                        remove.RemoveWhere(Keeps);
                        useless = remove.Count;
                    }
                }
                // "not equal" would need two transitions once the number has decimals, so a number that a remaining layer compares like that stays whole.
                // Every layer that needs it remains then as well, and can hold on to the next number
                var whole = new HashSet<string>(Enumerable.Range(0, layers.Length).Where(i => !remove.Contains(i) && toggles.All(t => t.Layer != i)).SelectMany(i => Transitions(layers[i].stateMachine))
                    .SelectMany(t => t.conditions).Where(c => c.mode == AnimatorConditionMode.NotEqual).Select(c => c.parameter));
                whole.IntersectWith(toggles.SelectMany(t => t.Choices).Select(c => c.Name));
                again = whole.Count > 0;
                if (!again) continue;
                foreach (var name in whole) known.Remove(name);
                toggles.Clear();
                remove.UnionWith(idle);
                useless = remove.Count;
            }
            if (remove.Count + toggles.Count == 0) return false;

            fx = Own(fx);
            // the copy has its own states, so read the same layers again
            layers = fx.layers;
            var copies = new List<Toggle>();
            foreach (var t in toggles)
            {
                var states = layers[t.Layer].stateMachine.states;
                var old = OldStates(t);
                copies.Add(new Toggle { Layer = t.Layer, Choices = t.Choices, Bindings = t.Bindings, Results = t.Results.Select(s => states[Array.IndexOf(old, s)].state).ToArray() });
                remove.Add(t.Layer);
            }
            if (copies.Count > 0)
            {
                ToFloat(fx, new HashSet<string>(copies.SelectMany(t => t.Choices).Select(c => c.Name)));
                var tree = Part(new BlendTree { name = "Toggles", blendType = BlendTreeType.Direct, useAutomaticThresholds = false });
                tree.children = copies.Select(t => new ChildMotion { motion = Branch(t, 0, 0, 1, layers[t.Layer].name), directBlendParameter = One, timeScale = 1 }).ToArray();
                var state = Part(new AnimatorState { name = "Toggles", motion = tree, writeDefaultValues = true });
                var machine = Part(new AnimatorStateMachine { name = PokoInfo.Title });
                machine.states = new[] { new ChildAnimatorState { state = state, position = new Vector3(260, 120) } };
                machine.defaultState = state;
                layers = layers.Append(new AnimatorControllerLayer { name = PokoInfo.Title, stateMachine = machine, defaultWeight = 1, blendingMode = AnimatorLayerBlendingMode.Override }).ToArray();
            }

            // Layer Controls of all playable layers point at FX layers by number
            var index = new int[layers.Length]; var n = 0;
            for (var i = 0; i < layers.Length; i++) index[i] = remove.Contains(i) ? -1 : n++;
            if (controls.Any(c => c.layer >= 0 && c.layer < index.Length && index[c.layer] != c.layer))
                foreach (var c in Controllers())
                {
                    if (!c.layers.SelectMany(l => Behaviours(l.stateMachine)).OfType<VRCAnimatorLayerControl>().Any()) continue;
                    foreach (var b in Own(c).layers.SelectMany(l => Behaviours(l.stateMachine)).OfType<VRCAnimatorLayerControl>())
                        if (b.playable == VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.FX && b.layer >= 0 && b.layer < index.Length && index[b.layer] >= 0) b.layer = index[b.layer];
                }
            fx.layers = layers.Where((l, i) => !remove.Contains(i)).ToArray();
            if (useless > 0) _o.Report.Done(PokoZone.Animator, "log.uselessLayers", useless);
            if (copies.Count > 0) _o.Report.Done(PokoZone.Animator, "log.toggleLayers", copies.Count);
            return true;
        }

        /// <summary>True when every state writes everything the layer changes, so that nothing depends on write defaults.</summary>
        bool IsComplete(AnimatorStateMachine m, HashSet<int> bindings) => States(m).All(s => bindings.SetEquals(Clips(s.motion).SelectMany(Live)));

        /// <summary>True when every state writes defaults. As soon as one does not, Unity no longer gives back the default values reliably.</summary>
        bool _defaults;

        AnimatorState[] OldStates(Toggle t) => _statesOf[t];
        readonly Dictionary<Toggle, AnimatorState[]> _statesOf = new Dictionary<Toggle, AnimatorState[]>();

        /// <summary>Parameters with decimals that only ever get whole numbers.</summary>
        readonly HashSet<string> _whole = new HashSet<string>();
        /// <summary>For every number: zero and the values that a menu or a driver sets. Anything else can only come from outside, for example over OSC.</summary>
        readonly Dictionary<string, HashSet<float>> _set = new Dictionary<string, HashSet<float>>();
        /// <summary>Whole numbers that are compared with "not equal", "greater" or "less" somewhere. Such a layer has an answer for every number, also for one that nothing on the avatar sets, so no number may be left to chance.</summary>
        readonly HashSet<string> _exact = new HashSet<string>();
        /// <summary>Those of them that are compared with "not equal".</summary>
        readonly HashSet<string> _unequal = new HashSet<string>();

        T Part<T>(T o) where T : Object { o.hideFlags = HideFlags.HideInHierarchy; return _o.Store.AddPart(o); }

        /// <summary>
        /// Parameters with only a few possible values, and these values: switches, and numbers that the menu picks. Nothing may use such
        /// a parameter in a way that depends on its type, because a blend tree needs a number with decimals.
        /// </summary>
        Dictionary<string, HashSet<float>> Choices(AnimatorController fx)
        {
            var known = new Dictionary<string, HashSet<float>>();
            var numbers = new HashSet<string>();
            _whole.Clear(); _set.Clear(); _exact.Clear(); _unequal.Clear();
            var synced = new Dictionary<string, VRCExpressionParameters.Parameter>();
            if (_avatar.expressionParameters && _avatar.expressionParameters.parameters != null)
                foreach (var p in _avatar.expressionParameters.parameters) if (!string.IsNullOrEmpty(p.name)) synced[p.name] = p;
            foreach (var p in fx.parameters)
            {
                synced.TryGetValue(p.name, out var s);
                if (p.type == AnimatorControllerParameterType.Bool || p.type == AnimatorControllerParameterType.Float && s?.valueType == VRCExpressionParameters.ValueType.Bool) known[p.name] = new HashSet<float> { 0, 1 };
                else if (p.type == AnimatorControllerParameterType.Int && s?.valueType == VRCExpressionParameters.ValueType.Int && numbers.Add(p.name)) known[p.name] = new HashSet<float> { 0 };
                // a whole number that the animator gets as one with decimals, as Modular Avatar does it
                else if (p.type == AnimatorControllerParameterType.Float && s?.valueType == VRCExpressionParameters.ValueType.Int && numbers.Add(p.name)) { known[p.name] = new HashSet<float> { 0 }; _whole.Add(p.name); }
            }
            foreach (var n in new[] { "Seated", "AFK", "InStation", "Earmuffs", "MuteSelf", "Grounded", "IsOnFriendsList", "IsAnimatorEnabled", "VRCEmote", "Viseme", "GestureLeft", "GestureRight", "TrackingType", "VRMode", "AvatarVersion", "PreviewMode" })
                // VRChat writes its own switches into numbers as 0 and 1
                if (!known.ContainsKey(n) || fx.parameters.Any(p => p.name == n && p.type != AnimatorControllerParameterType.Bool)) known.Remove(n);

            var menus = new HashSet<VRCExpressionsMenu>();
            void Menu(VRCExpressionsMenu m)
            {
                if (!m || !menus.Add(m) || m.controls == null) return;
                foreach (var c in m.controls)
                {
                    if (c.parameter?.name != null && numbers.Contains(c.parameter.name) && known.TryGetValue(c.parameter.name, out var set)) set.Add(c.value);
                    // a puppet can set any value in between
                    if (c.type == VRCExpressionsMenu.Control.ControlType.TwoAxisPuppet || c.type == VRCExpressionsMenu.Control.ControlType.FourAxisPuppet || c.type == VRCExpressionsMenu.Control.ControlType.RadialPuppet)
                        foreach (var s in c.subParameters ?? new VRCExpressionsMenu.Control.Parameter[0]) if (s?.name != null) known.Remove(s.name);
                    Menu(c.subMenu);
                }
            }
            Menu(_avatar.expressionsMenu);

            // PhysBones, contacts and other components that write a parameter
            foreach (var c in _o.Root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!c || c is VRCAvatarDescriptor) continue;
                if (c is VRCPhysBoneBase pb)
                {
                    // being grabbed or posed is a plain switch, the others are numbers in between
                    if (!string.IsNullOrEmpty(pb.parameter)) foreach (var end in new[] { "_Angle", "_Stretch", "_Squish" }) known.Remove(pb.parameter + end);
                    continue;
                }
                if (c is ContactReceiver r && r.receiverType != ContactReceiver.ReceiverType.Proximity && !string.IsNullOrEmpty(r.parameter) && !numbers.Contains(r.parameter)) continue;
                foreach (var text in Strings(c)) known.Remove(text);
            }

            var seen = new HashSet<AnimationClip>();
            var copied = new List<(string to, string from)>();
            foreach (var c in Controllers())
                foreach (var l in c.layers)
                {
                    foreach (var s in States(l.stateMachine))
                    {
                        if (s.mirrorParameter != null) known.Remove(s.mirrorParameter);
                        if (s.cycleOffsetParameterActive) known.Remove(s.cycleOffsetParameter);
                        if (s.speedParameterActive) known.Remove(s.speedParameter);
                        foreach (var clip in Clips(s.motion)) if (seen.Add(clip)) foreach (var b in _o.CurvesOf(clip)) if (b.type == typeof(Animator)) known.Remove(b.propertyName);
                    }
                    foreach (var b in Behaviours(l.stateMachine))
                    {
                        if (!(b is VRCAvatarParameterDriver d)) { foreach (var text in Strings(b)) known.Remove(text); continue; }
                        foreach (var p in d.parameters)
                        {
                            var fixedValue = p.type == VRC.SDKBase.VRC_AvatarParameterDriver.ChangeType.Set;
                            if (fixedValue && p.name != null && numbers.Contains(p.name)) { if (known.TryGetValue(p.name, out var set)) set.Add(p.value); }
                            else if (p.type == VRC.SDKBase.VRC_AvatarParameterDriver.ChangeType.Copy && !p.convertRange) { if (p.name != null) copied.Add((p.name, p.source ?? "")); }
                            else if (!fixedValue || p.value != 0 && p.value != 1) { known.Remove(p.name ?? ""); known.Remove(p.source ?? ""); }
                        }
                    }
                }
            // only whole numbers can be compared with "not equal"
            var whole = new HashSet<string>(fx.parameters.Where(p => p.type == AnimatorControllerParameterType.Int).Select(p => p.name));
            foreach (var c in fx.layers.SelectMany(l => Transitions(l.stateMachine)).SelectMany(t => t.conditions))
                if (c.mode != AnimatorConditionMode.Equals && whole.Contains(c.parameter)) { _exact.Add(c.parameter); if (c.mode == AnimatorConditionMode.NotEqual) _unequal.Add(c.parameter); }
                else if (c.mode == AnimatorConditionMode.NotEqual) known.Remove(c.parameter);
            // a copy of a switch is a switch, a copy of anything else can be any number
            for (var again = true; again;)
            {
                again = false;
                foreach (var (to, from) in copied) if (known.ContainsKey(to) && (numbers.Contains(to) || numbers.Contains(from) || !known.ContainsKey(from))) again |= known.Remove(to);
            }
            foreach (var p in fx.parameters)
            {
                if (!numbers.Contains(p.name) || !known.TryGetValue(p.name, out var all)) continue;
                _set[p.name] = new HashSet<float>(all);
                all.Add(p.type == AnimatorControllerParameterType.Int ? p.defaultInt : p.defaultFloat); all.Add(synced[p.name].defaultValue);
            }
            return known;
        }

        static IEnumerable<string> Strings(Object o)
        {
            using (var so = new SerializedObject(o))
            {
                var it = so.GetIterator();
                for (var enter = true; it.Next(enter);)
                {
                    enter = it.propertyType == SerializedPropertyType.Generic;
                    if (it.propertyType == SerializedPropertyType.String && !string.IsNullOrEmpty(it.stringValue)) yield return it.stringValue;
                }
            }
        }

        /// <summary>
        /// Checks that a layer only depends on the current value of a few parameters: from every state it has to reach the same one, at once.
        /// Such a layer can become a part of a blend tree. Returns the reason when it can not.
        /// </summary>
        string Read(AnimatorControllerLayer layer, int number, HashSet<int>[] live, int[] users, Dictionary<string, HashSet<float>> known, out Toggle toggle)
        {
            _limit.Check();
            toggle = null;
            var m = layer.stateMachine;
            if (!m || m.states.Length == 0 || m.stateMachines.Length > 0) return "sub state machines";
            if (layer.defaultWeight != 1 || layer.blendingMode != AnimatorLayerBlendingMode.Override || layer.avatarMask || layer.iKPass) return "weight, mask or additive";
            if (Behaviours(m).Any()) return "state behaviours";
            var states = m.states.Select(s => s.state).ToArray();
            if (states.Any(s => !s) || !m.defaultState) return "missing state";
            var bindings = live[number];
            if (bindings.Select(n => _curves[n]).Any(b => b.type == typeof(Animator) || b.type == typeof(Transform) || b.isPPtrCurve)) return "animates bones, parameters or materials";
            if (bindings.Any(n => users[n] > 1 && !(users[n] == 2 && Below(n, number).HasValue))) return "shares a property with another layer";
            var transitions = Transitions(m).ToArray();
            if (transitions.Any(t => t.mute || t.solo)) return "muted transition";
            var switchesOnly = bindings.All(n => _curves[n].propertyName == "m_IsActive" || _curves[n].propertyName == "m_Enabled");
            // something that is only on or off does not fade, whatever the length of the transition says
            foreach (var t in transitions.OfType<AnimatorStateTransition>())
                if (t.hasExitTime && t.exitTime != 0 || t.duration != 0 && !(switchesOnly && t.duration <= .3f)) return "timed transition";
            var conditions = transitions.SelectMany(t => t.conditions).ToArray();
            var names = conditions.Select(c => c.parameter).Distinct().ToArray();
            if (names.Length > MaxParameters) return "too many parameters";
            foreach (var n in names) if (!known.ContainsKey(n)) return "parameter " + n;
            // a layer that only waits for certain numbers has no answer for the others, and a limit in another layer changes nothing about that
            bool Exact(string n) => _unequal.Contains(n) || _exact.Contains(n) && conditions.Any(c => c.parameter == n && c.mode != AnimatorConditionMode.Equals);
            var choices = names.Select(n => new Choice { Name = n, Values = known[n].Concat(conditions.Where(c => c.parameter == n && c.mode == AnimatorConditionMode.Equals).Select(c => c.threshold)).Concat(_whole.Contains(n) ? conditions.Where(c => c.parameter == n).Select(Nearest) : new float[0]).Concat(Exact(n) ? conditions.Where(c => c.parameter == n).SelectMany(Around) : new float[0]).Distinct().OrderBy(v => v).ToArray() }).ToArray();
            foreach (var c in conditions) if (!Exact(c.parameter) && _set.TryGetValue(c.parameter, out var set) && !Covers(set, choices.First(x => x.Name == c.parameter).Values, c)) return "parameter " + c.parameter + " gets its numbers from outside";
            var count = choices.Aggregate(1, (a, c) => a * c.Values.Length);
            if (count > MaxResults) return "too many values";
            foreach (var s in states)
            {
                if (s.motion is AnimationClip c ? !IsConstant(c) || s.timeParameterActive : s.motion && Clips(s.motion).Any(x => !IsConstant(x))) return "moving animation";
                if (s.motion is BlendTree tree && Trees(tree).Any(x => x.blendType == BlendTreeType.Direct) && !s.writeDefaultValues) return "direct blend tree without write defaults";
            }

            var results = new AnimatorState[count];
            for (var at = 0; at < count; at++)
            {
                var values = new Dictionary<string, float>();
                var rest = at;
                foreach (var c in choices) { values[c.Name] = c.Values[rest % c.Values.Length]; rest /= c.Values.Length; }
                foreach (var from in states)
                {
                    var end = Settle(m, from, values);
                    if (!end || results[at] && results[at] != end) return "depends on earlier states";
                    results[at] = end;
                }
            }
            // a state that does not write a property relies on write defaults, or on whatever was there before
            var ends = results.Distinct().ToArray();
            foreach (var s in ends)
            {
                var clips = Clips(s.motion).ToArray();
                var complete = s.motion is BlendTree
                    // without write defaults, a tree with gaps gets closer to its other motions in every frame
                    ? ends.Length == 1 && s.writeDefaultValues || Trees(s.motion).All(x => x.children.All(c => c.motion)) && clips.All(c => bindings.SetEquals(Live(c)))
                    : bindings.Except(clips.SelectMany(Live)).All(n => Below(n, number) != null || _defaults && Value(n) != null);
                if (!complete) return "not every state writes every property";
            }
            toggle = new Toggle { Layer = number, Choices = choices, Results = results, Bindings = bindings };
            _statesOf[toggle] = states;
            return null;
        }

        /// <summary>
        /// A tree blends between the numbers it knows. So both numbers beside the limit of a comparison have to be among them,
        /// or the avatar itself has to set the numbers on both sides, because then there are no others in between.
        /// For the first and the last number of a menu there is nothing on the other side, so there it is enough that the menu sets the one at the limit.
        /// </summary>
        static bool Covers(HashSet<float> set, float[] values, AnimatorCondition c)
        {
            if (c.mode == AnimatorConditionMode.Equals) return set.Count > 1;
            var over = c.mode == AnimatorConditionMode.Less ? Mathf.Ceil(c.threshold) : Mathf.Floor(c.threshold) + 1;
            return values.Contains(over - 1) && values.Contains(over) || set.Any(v => v < over) && set.Any(v => v >= over)
                || set.Count > 1 && (set.Contains(over - 1) || set.Contains(over));
        }

        /// <summary>
        /// The whole numbers on both sides of every place where a comparison changes. With all of them in a tree, the numbers it blends between
        /// lead to the same state, and so does everything beyond the last one.
        /// </summary>
        static IEnumerable<float> Around(AnimatorCondition c)
        {
            var at = c.mode == AnimatorConditionMode.Less ? Mathf.Ceil(c.threshold) : Mathf.Floor(c.threshold);
            return new[] { c.mode == AnimatorConditionMode.Greater ? at : at - 1, at, c.mode == AnimatorConditionMode.Less ? at : at + 1 }.Where(v => v >= 0);
        }

        /// <summary>The next whole number for which a comparison with a number in between holds.</summary>
        static float Nearest(AnimatorCondition c) => c.mode == AnimatorConditionMode.Less ? Mathf.Ceil(c.threshold) - 1 : c.mode == AnimatorConditionMode.Greater ? Mathf.Floor(c.threshold) + 1 : c.threshold;

        /// <summary>
        /// Values that a layer without any switch writes all the time, with the number of that layer. Modular Avatar keeps the normal value of everything it
        /// switches in such a layer, and the layers above it only cover this value. The merged layer lies above it as well.
        /// </summary>
        Dictionary<int, (int layer, float value)> _base = new Dictionary<int, (int, float)>();
        float? Below(int n, int layer) => _base.TryGetValue(n, out var b) && b.layer < layer ? b.value : (float?)null;

        Dictionary<int, (int layer, float value)> Base(AnimatorController fx, AnimatorControllerLayer[] layers, HashSet<int> faded, HashSet<int>[] live)
        {
            var found = new Dictionary<int, (int, float)>();
            for (var i = 0; i < layers.Length; i++)
            {
                var l = layers[i];
                if (live[i].Count == 0 || i > 0 && l.defaultWeight != 1 || l.blendingMode != AnimatorLayerBlendingMode.Override || l.avatarMask || l.iKPass || faded.Contains(i)) continue;
                var states = States(l.stateMachine).ToArray();
                if (states.Length != 1 || Transitions(l.stateMachine).Any()) continue;
                AnimationClip[] always;
                if (states[0].motion is AnimationClip only) always = new[] { only };
                else if (states[0].motion is BlendTree tree && tree.blendType == BlendTreeType.Direct && states[0].writeDefaultValues && !Normalized(tree))
                    always = tree.children.Where(c => c.motion is AnimationClip && IsOne(fx, c.directBlendParameter)).Select(c => (AnimationClip)c.motion).ToArray();
                else continue;
                // motions of a direct tree are added up, so only what a single one of them writes is a plain value
                var writers = Clips(states[0].motion).SelectMany(Live).GroupBy(n => n).ToDictionary(g => g.Key, g => g.Count());
                // one clip can hold the normal materials as well, which are not numbers
                foreach (var clip in always)
                    foreach (var n in Live(clip))
                        if (writers[n] == 1 && !_curves[n].isPPtrCurve && Constant(clip, _curves[n]) is float value) found[n] = (i, value);
            }
            return found;
        }

        static bool Normalized(BlendTree tree) { using (var so = new SerializedObject(tree)) return so.FindProperty("m_NormalizedBlendValues")?.boolValue ?? false; }

        /// <summary>Numbers that VRChat writes by itself.</summary>
        static readonly HashSet<string> Given = new HashSet<string> { "ScaleFactor", "ScaleFactorInverse", "EyeHeightAsMeters", "EyeHeightAsPercent", "Upright", "GestureLeftWeight", "GestureRightWeight", "Voice", "VelocityX", "VelocityY", "VelocityZ", "VelocityMagnitude", "AngularY" };

        /// <summary>True for a parameter that is one and that nothing ever changes.</summary>
        bool IsOne(AnimatorController fx, string name)
        {
            if (string.IsNullOrEmpty(name) || Given.Contains(name) || !fx.parameters.Any(p => p.name == name && p.type == AnimatorControllerParameterType.Float && p.defaultFloat == 1)) return false;
            if (_avatar.expressionParameters && _avatar.expressionParameters.parameters != null && _avatar.expressionParameters.parameters.Any(p => p.name == name)) return false;
            if (_o.Usage.IsNamedInComponent(name) || _o.Root.GetComponentsInChildren<VRCPhysBoneBase>(true).Any(p => !string.IsNullOrEmpty(p.parameter) && name.StartsWith(p.parameter, StringComparison.Ordinal))) return false;
            if (_writtenParameters == null)
            {
                _writtenParameters = new HashSet<string>();
                foreach (var c in Controllers())
                {
                    foreach (var b in c.layers.SelectMany(l => Behaviours(l.stateMachine))) _writtenParameters.UnionWith(Strings(b));
                    foreach (var clip in c.animationClips.Where(x => x).Distinct()) foreach (var b in _o.CurvesOf(clip)) if (b.type == typeof(Animator)) _writtenParameters.Add(b.propertyName);
                }
            }
            return !_writtenParameters.Contains(name);
        }
        HashSet<string> _writtenParameters;

        /// <summary>The state a layer ends up in while the parameters stay the same. Null when it never stops changing.</summary>
        static AnimatorState Settle(AnimatorStateMachine m, AnimatorState s, Dictionary<string, float> values)
        {
            bool Holds(AnimatorTransitionBase t) => t.conditions.All(c =>
            {
                var v = values[c.parameter];
                switch (c.mode)
                {
                    case AnimatorConditionMode.If: return v > .5f;
                    case AnimatorConditionMode.IfNot: return v < .5f;
                    case AnimatorConditionMode.Greater: return v > c.threshold;
                    case AnimatorConditionMode.Less: return v < c.threshold;
                    case AnimatorConditionMode.Equals: return v == c.threshold;
                    default: return v != c.threshold;
                }
            });
            for (var step = 0; step < 32; step++)
            {
                AnimatorTransitionBase next = null;
                foreach (var t in m.anyStateTransitions)
                {
                    if (t.conditions.Length == 0 || !Holds(t)) continue;
                    if (t.destinationState == s) { if (t.canTransitionToSelf) return s; continue; }
                    next = t;
                    break;
                }
                // a transition without condition and exit time never starts
                if (!next) next = s.transitions.FirstOrDefault(t => (t.conditions.Length > 0 || t.hasExitTime) && Holds(t));
                if (!next) return s;
                if (next.isExit)
                {
                    var entry = m.entryTransitions.FirstOrDefault(Holds);
                    s = entry ? entry.destinationState : m.defaultState;
                }
                else
                {
                    if (next.destinationState == s) return s;
                    s = next.destinationState;
                }
                if (!s) return null;
            }
            return null;
        }

        /// <summary>One parameter after the other: a small tree with one motion for every value it can have.</summary>
        Motion Branch(Toggle t, int depth, int at, int stride, string name)
        {
            if (depth == t.Choices.Length) return Complete(t.Results[at], t);
            var values = t.Choices[depth].Values;
            var motions = values.Select((v, i) => Branch(t, depth + 1, at + i * stride, stride * values.Length, name)).ToArray();
            if (motions.All(m => m == motions[0])) return motions[0];
            var tree = Part(new BlendTree { name = name, blendType = BlendTreeType.Simple1D, blendParameter = t.Choices[depth].Name, useAutomaticThresholds = false });
            var children = new List<ChildMotion>();
            void Add(float at, Motion m) => children.Add(new ChildMotion { motion = m, threshold = at, timeScale = 1, directBlendParameter = One });
            for (var i = 0; i < values.Length; i++)
            {
                Add(values[i], motions[i]);
                // Nothing on the avatar sets a number in between, but OSC can, or one that was saved with an earlier version. The tree would show a mix of both there
                if (i + 1 < values.Length && motions[i] != motions[i + 1] && values[i + 1] - 1 > values[i]) Add(values[i + 1] - 1, motions[i]);
            }
            tree.children = children.ToArray();
            return tree;
        }

        readonly Dictionary<AnimatorState, Motion> _complete = new Dictionary<AnimatorState, Motion>();

        /// <summary>The motion of a state, with the values that came from a layer below it or from write defaults.</summary>
        Motion Complete(AnimatorState s, Toggle t)
        {
            if (s.motion is BlendTree) return s.motion;
            if (_complete.TryGetValue(s, out var done)) return done;
            _limit.Check();
            var clip = s.motion as AnimationClip;
            var has = new HashSet<int>(clip ? Live(clip) : new int[0]);
            var missing = t.Bindings.Where(n => !has.Contains(n)).ToArray();
            if (missing.Length == 0) return _complete[s] = clip;
            var full = clip ? Object.Instantiate(clip) : new AnimationClip();
            _o.Store.Add(full, clip ? clip.name : s.name);
            // all at once: the clip is built again after every call
            AnimationUtility.SetEditorCurves(full, missing.Select(n => _curves[n]).ToArray(), missing.Select(n => { var v = Below(n, t.Layer) ?? Value(n) ?? 0; return new AnimationCurve(new Keyframe(0, v, 0, 0), new Keyframe(1f / 60, v, 0, 0)); }).ToArray());
            return _complete[s] = full;
        }

        /// <summary>Blend trees need numbers with decimals, so switches become 0 and 1. VRChat converts the synced values by itself.</summary>
        static void ToFloat(AnimatorController fx, HashSet<string> names)
        {
            var parameters = fx.parameters;
            foreach (var p in parameters)
            {
                if (!names.Contains(p.name) || p.type == AnimatorControllerParameterType.Float) continue;
                p.defaultFloat = p.type == AnimatorControllerParameterType.Int ? p.defaultInt : p.defaultBool ? 1 : 0;
                p.type = AnimatorControllerParameterType.Float;
            }
            if (parameters.All(p => p.name != One)) parameters = parameters.Append(new AnimatorControllerParameter { name = One, type = AnimatorControllerParameterType.Float, defaultFloat = 1 }).ToArray();
            fx.parameters = parameters;
            Apart(fx, layers =>
            {
                foreach (var t in layers.SelectMany(l => Transitions(l.stateMachine)).Distinct().ToArray())
                {
                    if (!t.conditions.Any(c => names.Contains(c.parameter) && (c.mode == AnimatorConditionMode.If || c.mode == AnimatorConditionMode.IfNot || c.mode == AnimatorConditionMode.Equals))) continue;
                    var now = new List<AnimatorCondition>();
                    foreach (var c in t.conditions)
                    {
                        void Add(AnimatorConditionMode mode, float threshold) => now.Add(new AnimatorCondition { parameter = c.parameter, mode = mode, threshold = threshold });
                        if (!names.Contains(c.parameter)) now.Add(c);
                        else if (c.mode == AnimatorConditionMode.If) Add(AnimatorConditionMode.Greater, .5f);
                        else if (c.mode == AnimatorConditionMode.IfNot) Add(AnimatorConditionMode.Less, .5f);
                        else if (c.mode == AnimatorConditionMode.Equals) { Add(AnimatorConditionMode.Greater, c.threshold - .5f); Add(AnimatorConditionMode.Less, c.threshold + .5f); }
                        else now.Add(c);
                    }
                    t.conditions = now.ToArray();
                }
            });
        }

        /// <summary>
        /// True when a layer that always counts writes this property in every state. Then nobody ever sees the value it has on the avatar itself.
        /// </summary>
        public bool IsAlwaysWritten(string path, string property)
        {
            var fx = Fx;
            if (!fx) return false;
            bool Writes(Motion m)
            {
                if (m is AnimationClip clip)
                {
                    if (!_written.TryGetValue(clip, out var all)) _written[clip] = all = new HashSet<(string, string)>(_o.CurvesOf(clip).Select(b => (b.path, b.propertyName)));
                    return all.Contains((path, property));
                }
                if (!(m is BlendTree tree) || tree.children.Length == 0) return false;
                return tree.blendType == BlendTreeType.Direct ? tree.children.Any(c => c.directBlendParameter == One && Writes(c.motion)) : tree.children.All(c => Writes(c.motion));
            }
            if (_alwaysOf == fx) return _always.Any(l => l.All(Writes));
            _alwaysOf = fx;
            var layers = fx.layers;
            var faded = new HashSet<int>(Controllers().SelectMany(c => c.layers).SelectMany(l => Behaviours(l.stateMachine)).OfType<VRCAnimatorLayerControl>().Where(c => c.playable == VRC.SDKBase.VRC_AnimatorLayerControl.BlendableLayer.FX).Select(c => c.layer));
            // worlds that play MMD dances switch off the layers 1 and 2
            _always = Enumerable.Range(0, layers.Length).Where(i => !(_o.Settings.KeepMmd && (i == 1 || i == 2)) && (i == 0 || layers[i].defaultWeight == 1) && !faded.Contains(i) && layers[i].blendingMode == AnimatorLayerBlendingMode.Override && !layers[i].avatarMask && layers[i].syncedLayerIndex < 0)
                .Select(i => States(layers[i].stateMachine).Select(s => s.motion).ToArray()).Where(l => l.Length > 0).ToList();
            return _always.Any(l => l.All(Writes));
        }

        /// <summary>The motions of every layer that always counts, for the controller they were read from. <see cref="Rename"/> changes them.</summary>
        List<Motion[]> _always;
        AnimatorController _alwaysOf;

        readonly Dictionary<AnimationClip, HashSet<(string, string)>> _written = new Dictionary<AnimationClip, HashSet<(string, string)>>();

        // ---------------------------------------------------------------- changed names and leftovers

        /// <summary>Every clip in the controllers of the avatar, always in the same order.</summary>
        public AnimationClip[] AllClips() => Controllers().SelectMany(c => c.animationClips).Where(c => c).Distinct().ToArray();

        /// <summary>
        /// Makes the own copies of all controllers that animate one of these objects, so that <see cref="Rename"/> can not fail later on,
        /// when the meshes have changed already. False when that is too much, then the names have to stay as they are.
        /// </summary>
        public bool CanRename(HashSet<string> paths) => Run(() =>
        {
            foreach (var c in Controllers()) if (c.animationClips.Where(x => x).Distinct().SelectMany(_o.CurvesOf).Any(b => b.type != typeof(GameObject) && paths.Contains(b.path))) Own(c);
        });

        /// <summary>Gives blendshape curves a new path and name, or takes them away (null). Only after <see cref="CanRename"/>.</summary>
        public void Rename(Dictionary<(string path, string property), (string path, string property)?> map)
        {
            // the meshes have their new names, so there is no way back from here
            _limit = PokoLimit.None;
            _alwaysOf = null;
            foreach (var c in Controllers()) Edit(c, b => map.TryGetValue((b.path, b.propertyName), out var to) && b.type != typeof(GameObject)
                ? to == null ? (EditorCurveBinding?)null : EditorCurveBinding.FloatCurve(to.Value.path, b.type, to.Value.property) : b);
        }

        /// <summary>Makes the own copies of all controllers that put one of these materials on, so that <see cref="Swap"/> can not fail later on. False when that is too much.</summary>
        public bool CanSwap(HashSet<Material> materials) => Run(() =>
        {
            foreach (var c in Controllers()) if (c.animationClips.Where(x => x).Distinct().Any(x => AnimationUtility.GetObjectReferenceCurveBindings(x).Any(b => AnimationUtility.GetObjectReferenceCurve(x, b).Any(k => k.value is Material m && materials.Contains(m))))) Own(c);
        });

        /// <summary>Puts on other materials instead of these, in copies of the clips. Only after <see cref="CanSwap"/>.</summary>
        public void Swap(Dictionary<Material, Material> map)
        {
            _limit = PokoLimit.None;
            _alwaysOf = null;
            var copies = new Dictionary<AnimationClip, AnimationClip>();
            foreach (var clip in AllClips())
                foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    var keys = AnimationUtility.GetObjectReferenceCurve(clip, b);
                    if (!keys.Any(k => k.value is Material m && map.ContainsKey(m))) continue;
                    if (!copies.TryGetValue(clip, out var copy)) copies[clip] = copy = _o.Store.Add(Object.Instantiate(clip), clip.name);
                    for (var i = 0; i < keys.Length; i++) if (keys[i].value is Material m && map.TryGetValue(m, out var now)) keys[i].value = now;
                    AnimationUtility.SetObjectReferenceCurve(copy, b, keys);
                }
            foreach (var c in Controllers()) if (c.animationClips.Any(x => x && copies.ContainsKey(x))) Replace(Own(c), copies);
        }

        /// <summary>Changes the curves of a controller in copies of its clips. Returns the number of curves that were taken away.</summary>
        int Edit(AnimatorController controller, Func<EditorCurveBinding, EditorCurveBinding?> change)
        {
            var copies = new Dictionary<AnimationClip, AnimationClip>();
            var gone = 0;
            foreach (var clip in controller.animationClips.Where(c => c).Distinct())
            {
                var targets = new List<EditorCurveBinding>(); var curves = new List<AnimationCurve>();
                var added = new List<EditorCurveBinding>(); var moved = new List<AnimationCurve>();
                foreach (var b in _o.CurvesOf(clip))
                {
                    var to = change(b);
                    if (to.HasValue && to.Value.path == b.path && to.Value.propertyName == b.propertyName) continue;
                    targets.Add(b); curves.Add(null);
                    if (to.HasValue) { added.Add(to.Value); moved.Add(AnimationUtility.GetEditorCurve(clip, b)); } else gone++;
                }
                var swaps = AnimationUtility.GetObjectReferenceCurveBindings(clip).Where(b => !change(b).HasValue).ToArray();
                if (targets.Count + swaps.Length == 0) continue;
                _limit.Check();
                var copy = copies[clip] = _o.Store.Add(Object.Instantiate(clip), clip.name);
                if (targets.Count > 0) AnimationUtility.SetEditorCurves(copy, targets.Concat(added).ToArray(), curves.Concat(moved).ToArray());
                foreach (var b in swaps) { AnimationUtility.SetObjectReferenceCurve(copy, b, null); gone++; }
                // transitions with an exit time count in lengths of the clip, and one without any curve lasts a whole second
                if (Mathf.Abs(copy.length - clip.length) > 1e-5f)
                    AnimationUtility.SetEditorCurve(copy, EditorCurveBinding.FloatCurve("Poko/Length", typeof(GameObject), "m_IsActive"), clip.length > 0 ? new AnimationCurve(new Keyframe(0, 1, 0, 0), new Keyframe(clip.length, 1, 0, 0)) : new AnimationCurve(new Keyframe(0, 1, 0, 0)));
            }
            if (copies.Count > 0) Replace(Own(controller), copies);
            return gone;
        }

        static void Replace(AnimatorController own, Dictionary<AnimationClip, AnimationClip> copies)
        {
            var done = new HashSet<BlendTree>();
            Motion Swap(Motion m)
            {
                if (m is BlendTree tree)
                {
                    if (!done.Add(tree)) return tree;
                    var children = tree.children;
                    for (var i = 0; i < children.Length; i++) children[i].motion = Swap(children[i].motion);
                    tree.children = children;
                    return tree;
                }
                return m is AnimationClip clip && copies.TryGetValue(clip, out var copy) ? copy : m;
            }
            Apart(own, layers => { foreach (var s in layers.SelectMany(l => States(l.stateMachine)).Distinct().ToArray()) s.motion = Swap(s.motion); });
            // a synced layer has the states of another one and plays its own clips in them
            var all = own.layers; var changed = false;
            foreach (var l in all.Where(l => l.syncedLayerIndex >= 0 && l.syncedLayerIndex < all.Length))
                foreach (var s in States(all[l.syncedLayerIndex].stateMachine).Distinct().ToArray())
                {
                    var old = l.GetOverrideMotion(s);
                    if (!old) continue;
                    var now = Swap(old);
                    if (now == old) continue;
                    l.SetOverrideMotion(s, now); changed = true;
                }
            if (changed) own.layers = all;
        }

        /// <summary>Takes away curves for things the avatar does not have, and parameters that nothing in the controller reads.</summary>
        public bool Leftovers()
        {
            var fx = Fx;
            if (!fx || fx.layers.Any(l => l.syncedLayerIndex >= 0)) return false;
            var objects = new Dictionary<string, List<Transform>>();
            foreach (var t in _o.Root.GetComponentsInChildren<Transform>(true))
            {
                var path = _o.Usage.Path(t);
                if (!objects.TryGetValue(path, out var l)) objects[path] = l = new List<Transform>();
                l.Add(t);
            }
            var known = new Dictionary<(string, Type, string), bool>();
            bool Exists(EditorCurveBinding b)
            {
                if (b.path.Length == 0 || b.type == null || b.type == typeof(Animator)) return true;
                var shape = b.propertyName.StartsWith("blendShape.", StringComparison.Ordinal);
                var key = (b.path, b.type, shape ? b.propertyName : "");
                if (known.TryGetValue(key, out var yes)) return yes;
                return known[key] = objects.TryGetValue(b.path, out var l) && l.Any(t =>
                    b.type == typeof(GameObject) || t.TryGetComponent(b.type, out var c) && (!shape || !(c is SkinnedMeshRenderer s) || s.sharedMesh && s.sharedMesh.GetBlendShapeIndex(b.propertyName.Substring(11)) >= 0));
            }
            var curves = Edit(fx, b => Exists(b) ? b : (EditorCurveBinding?)null);
            if (curves > 0) _o.Report.Done(PokoZone.Animator, "log.deadCurves", curves);

            fx = Fx;
            var read = ReadIn(new[] { fx });
            foreach (var clip in fx.animationClips.Where(x => x).Distinct()) foreach (var b in _o.CurvesOf(clip)) if (b.type == typeof(Animator)) read.Add(b.propertyName);
            // face tracking and other components send values to parameters they know by name, and tools check at the end that these still exist
            read.UnionWith(fx.parameters.Select(p => p.name).Where(n => _o.Usage.IsNamedInComponent(n)));
            var spare = fx.parameters.Count(p => !read.Contains(p.name));
            if (spare == 0) return curves > 0;
            fx = Own(fx);
            fx.parameters = fx.parameters.Where(p => read.Contains(p.name)).ToArray();
            _o.Report.Done(PokoZone.Animator, "log.parameters", spare);
            return true;
        }

        // ---------------------------------------------------------------- PhysBones of hidden clothes

        /// <summary>Lets the animation that hides a piece of clothing also stop the PhysBones that only move this piece.</summary>
        public bool StopHiddenPhysBones()
        {
            var fx = Fx;
            if (!fx) return false;
            var root = _o.Root.transform;
            HashSet<string> Switched(IEnumerable<AnimationClip> clips) => new HashSet<string>(clips.Distinct().SelectMany(_o.CurvesOf).Where(b => b.type == typeof(GameObject) && b.propertyName == "m_IsActive").Select(b => b.path));
            var switched = Switched(fx.animationClips);
            switched.ExceptWith(Switched(Controllers().Where(c => c != fx).SelectMany(c => c.animationClips)));
            if (switched.Count == 0) return false;

            var movedBy = new Dictionary<Transform, List<SkinnedMeshRenderer>>();
            foreach (var r in _o.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!r.sharedMesh) continue;
                var bones = r.bones; var hit = new bool[bones.Length];
                foreach (var w in r.sharedMesh.GetAllBoneWeights()) if (w.weight > 0 && w.boneIndex < hit.Length) hit[w.boneIndex] = true;
                for (var i = 0; i < bones.Length; i++)
                {
                    if (!hit[i] || !bones[i]) continue;
                    if (!movedBy.TryGetValue(bones[i], out var l)) movedBy[bones[i]] = l = new List<SkinnedMeshRenderer>();
                    if (!l.Contains(r)) l.Add(r);
                }
            }
            List<Transform> Owners(Transform t) { var l = new List<Transform>(); for (; t && t != root; t = t.parent) if (switched.Contains(_o.Usage.Path(t)) && _o.Usage.IsReachedByPath(t)) l.Add(t); return l; }

            var stop = new Dictionary<string, List<EditorCurveBinding>>();
            var enable = new List<(VRCPhysBoneBase PhysBone, bool On)>();
            foreach (var p in _o.Root.GetComponentsInChildren<VRCPhysBoneBase>(true))
            {
                var t = p.transform;
                if (!p.enabled || !string.IsNullOrEmpty(p.parameter) || _o.IsExcluded(t) || _o.Usage.IsComponentReferenced(p) || _o.Usage.AnimatedProperties(t).Any(n => n != "m_IsActive")
                    // the new curve would find the other object with the same path, and this one would never be switched on again
                    || !_o.Usage.IsReachedByPath(t) || t.GetComponents<VRCPhysBoneBase>().Length > 1) continue;
                var family = p.GetRootTransform().GetComponentsInChildren<Transform>(true);
                var renderers = family.SelectMany(x => movedBy.TryGetValue(x, out var l) ? l : new List<SkinnedMeshRenderer>()).Distinct().ToArray();
                // a mesh that moves with these bones may use one as its root bone or probe anchor as well, because it is hidden whenever they stop
                if (family.Any(x => _o.Usage.IsHumanoid(x) || x.GetComponents<Component>().Any(c => !(c is Transform || c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase)) || _o.Usage.ReferencesTo(x).Any(c => !(c is VRCPhysBoneBase || c is VRCPhysBoneColliderBase || c is SkinnedMeshRenderer s && renderers.Contains(s))))) continue;
                if (renderers.Length == 0) continue;
                var common = Owners(renderers[0].transform);
                foreach (var r in renderers.Skip(1)) { var o = Owners(r.transform); common.RemoveAll(x => !o.Contains(x)); }
                // the outermost switch is the one of a whole outfit, which is what hides most of the PhysBones
                var owner = common.LastOrDefault();
                if (!owner || t.IsChildOf(owner)) continue;
                var path = _o.Usage.Path(owner);
                if (!stop.TryGetValue(path, out var list)) stop[path] = list = new List<EditorCurveBinding>();
                list.Add(EditorCurveBinding.FloatCurve(_o.Usage.Path(t), p.GetType(), "m_Enabled"));
                enable.Add((p, owner.gameObject.activeSelf));
            }
            if (enable.Count == 0) return false;

            var copies = new Dictionary<AnimationClip, AnimationClip>();
            foreach (var clip in fx.animationClips.Where(c => c).Distinct())
            {
                var curves = _o.CurvesOf(clip).Where(b => b.type == typeof(GameObject) && b.propertyName == "m_IsActive" && stop.ContainsKey(b.path)).ToArray();
                if (curves.Length == 0) continue;
                _limit.Check();
                var add = curves.SelectMany(b => { var curve = AnimationUtility.GetEditorCurve(clip, b); return stop[b.path].Select(target => (target, curve)); }).ToArray();
                var copy = copies[clip] = _o.Store.Add(Object.Instantiate(clip), clip.name);
                AnimationUtility.SetEditorCurves(copy, add.Select(a => a.target).ToArray(), add.Select(a => a.curve).ToArray());
            }
            Replace(Own(fx), copies);
            foreach (var e in enable) e.PhysBone.enabled = e.On;
            _o.Report.Done(PokoZone.PhysBone, "log.pbHidden", enable.Count);
            return true;
        }
    }
}
