using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool
{
    /// <summary>One measured thing before and after.</summary>
    [Serializable]
    internal sealed class PokoMeasured
    {
        public double Before, After;
        /// <summary>A smaller difference than this (0.03 = 3 %) can be chance.</summary>
        public double Noise;
        public bool Valid;

        public double Change => !Valid || Before <= 0 ? 0 : After / Before - 1;
        /// <summary>-1 needs less than before, 1 needs more, 0 is the same.</summary>
        public int Direction => Valid && Before <= 0 ? Math.Sign(After) : Math.Abs(Change) <= Noise ? 0 : Math.Sign(Change);
    }

    [Serializable]
    internal sealed class PokoBenchResult
    {
        public string Version = PokoInfo.Version, Date = "", Of = "", Device = "", Error = "";
        public PokoMeasured Cpu = new PokoMeasured(), Animator = new PokoMeasured(), Render = new PokoMeasured(), Gpu = new PokoMeasured(), Texture = new PokoMeasured();
        public int Rounds;
        public float Seconds;
        /// <summary>Modular Avatar and the other NDMF tools have finished both avatars, as they do for an upload.</summary>
        public bool Baked;
        /// <summary>Another tool makes textures smaller during the build, so the numbers differ from the ones of the avatar in the scene.</summary>
        public bool Compressor;
        /// <summary>The names of both avatars. No second name means that the first one was optimized just for the benchmark.</summary>
        public string First = "", Second = "";
        /// <summary>Avatars with an optimizer that only runs in a real upload, so it is missing here.</summary>
        public string Late = "";
        /// <summary>NDMF could not finish one of the avatars without errors.</summary>
        public bool Problem;
        public PokoStats FirstStats = new PokoStats(), SecondStats = new PokoStats();
        /// <summary>Results of older versions have no counts.</summary>
        public bool Counted => FirstStats.Transforms > 0 && SecondStats.Transforms > 0;

        public string ToText()
        {
            if (!string.IsNullOrEmpty(Error)) return "  ERROR " + Error;
            string Line(string name, PokoMeasured m, string unit) => "  " + name + ": " + (m.Valid ? string.Format(CultureInfo.InvariantCulture, "{0:0.000} -> {1:0.000} {2} ({3:+0.0;-0.0;0.0} %, noise {4:0.0} %)", m.Before, m.After, unit, m.Change * 100, m.Noise * 100) : "not available");
            return string.Join("\n", (First.Length > 0 ? "  " + First + " -> " + (Second.Length > 0 ? Second : "(optimized for the benchmark)") + "\n" : "") + "  " + Date + ", " + Rounds + " rounds, " + Seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s, " + Device + (Baked ? ", finished by NDMF" : ""),
                Line("CPU", Cpu, "ms"), Line("  animator", Animator, "ms"), Line("  drawing", Render, "ms"), Line("GPU", Gpu, "ms"), Line("texture", Texture, "MB"))
                + (Counted ? "\n  " + string.Join(", ", PokoStats.Rows.Select(r => r.Name + " " + r.Get(FirstStats).ToString("0.#", CultureInfo.InvariantCulture) + " -> " + r.Get(SecondStats).ToString("0.#", CultureInfo.InvariantCulture))) : "")
                + (Late.Length > 0 ? "\n  only in a real upload: d4rkAvatarOptimizer on " + Late : "") + (Problem ? "\n  NDMF reported errors" : "");
        }
    }

    /// <summary>
    /// Measures what an avatar costs before and after. Both are copies in scenes of their own that nobody sees, finished the way an upload does it.
    /// They take turns, so that anything else the computer does hits both of them. Afterwards nothing is left behind.
    /// </summary>
    internal static class PokoBench
    {
        const int Least = 24, Enough = 60, Updates = 12, Turns = 5, Pixels = 1024;

        /// <summary>Set by the NDMF plugin: finishes an avatar like an upload does. False when that went wrong somewhere.</summary>
        public static Func<GameObject, bool> Finish;
        /// <summary>Files that the build of a copy made. They are removed after measuring.</summary>
        public static readonly HashSet<string> Folders = new HashSet<string>();

        static readonly Dictionary<string, PokoBenchResult> Known = new Dictionary<string, PokoBenchResult>();
        static IEnumerator<float> _work;
        static readonly List<Side> Sides = new List<Side>();

        public static bool Running => _work != null;
        public static GameObject Avatar { get; private set; }
        public static float Progress { get; private set; }

        // ---------------------------------------------------------------- results

        static string PathOf(string avatar) => PokoInfo.Library + "/" + PokoPreview.Safe(avatar) + ".bench.json";

        public static PokoBenchResult Of(GameObject avatar)
        {
            if (!avatar) return null;
            var path = PathOf(avatar.name);
            if (Known.TryGetValue(path, out var r)) return r;
            try { r = File.Exists(path) ? JsonUtility.FromJson<PokoBenchResult>(File.ReadAllText(path)) : null; }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException) { r = null; }
            return Known[path] = r;
        }

        static void Remember(GameObject avatar, PokoBenchResult r)
        {
            if (!avatar) return;
            var path = PathOf(avatar.name);
            Known[path] = r;
            if (r.Error.Length > 0) return;
            try { Directory.CreateDirectory(PokoInfo.Library); File.WriteAllText(path, JsonUtility.ToJson(r, true)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("[" + PokoInfo.Title + "] " + e.Message); }
        }

        /// <summary>Says with which avatar or which settings a result was made.</summary>
        public static string Mark(PokoSettings s, GameObject after)
        {
            if (!after) return JsonUtility.ToJson(s.Options) + s.CheckLook + s.KeepMmd + s.Excluded.Count(g => g) + "," + s.KeptTextures.Count(t => t);
            if (after.TryGetComponent<PokoOptimizedAvatar>(out var c) && c.IsClone) return c.Folder;
            var way = after.name;
            for (var t = after.transform.parent; t; t = t.parent) way = t.name + "/" + way;
            return "avatar " + (after.scene.IsValid() ? after.scene.path : AssetDatabase.GetAssetPath(after)) + "/" + way + (c ? Mark(c.Settings, null) : "");
        }

        // ---------------------------------------------------------------- run

        /// <param name="after">The avatar to compare with. Without it the first one is optimized once just for the benchmark.</param>
        public static void Start(GameObject avatar, PokoSettings settings, GameObject after)
        {
            Stop();
            var result = new PokoBenchResult { Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Of = Mark(settings, after), Device = SystemInfo.graphicsDeviceName, First = avatar.name, Second = after ? after.name : "" };
            Avatar = avatar; Progress = 0;
            EditorApplication.update += Tick;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.playModeStateChanged += OnPlay;
            EditorApplication.quitting += Stop;
            _work = Run(avatar, settings.Copy(), after, result).GetEnumerator();
        }

        static void OnPlay(PlayModeStateChange change) => Stop();

        static void Tick()
        {
            try
            {
                if (_work.MoveNext()) { Progress = _work.Current; return; }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Remember(Avatar, new PokoBenchResult { Error = e.Message });
            }
            Stop();
        }

        /// <summary>Also called when scripts are compiled or play mode starts: the hidden scenes would not survive that.</summary>
        public static void Stop()
        {
            if (_work == null) return;
            _work = null;
            EditorApplication.update -= Tick;
            AssemblyReloadEvents.beforeAssemblyReload -= Stop;
            EditorApplication.playModeStateChanged -= OnPlay;
            EditorApplication.quitting -= Stop;
            Clean();
            Avatar = null;
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        static void Clean()
        {
            EditorUtility.ClearProgressBar();
            PokoUpload.Benchmark = null;
            foreach (var s in Sides) s.Dispose();
            Sides.Clear();
            var parents = Folders.Select(f => Path.GetDirectoryName(f).Replace('\\', '/')).Distinct().ToArray();
            foreach (var f in Folders) if (AssetDatabase.IsValidFolder(f)) AssetDatabase.DeleteAsset(f);
            Folders.Clear();
            // only a folder that is empty now, never one with files of a real build
            foreach (var p in parents) if (Directory.Exists(p) && !Directory.EnumerateFileSystemEntries(p).Any()) AssetDatabase.DeleteAsset(p);
        }

        /// <summary>Does with a copy what an upload would do with the avatar.</summary>
        static void Build(GameObject root, PokoBenchResult result)
        {
            bool Has(string type) => root.GetComponentsInChildren<MonoBehaviour>(true).Any(m => PokoUsage.IsType(m, type));
            result.Compressor |= Has("TextureCompressor");
            // a component for "Create Clone" does nothing during an upload
            var optimizes = root.TryGetComponent<PokoOptimizedAvatar>(out var c) && (c.IsClone || c.Settings.Mode == PokoMode.ApplyOnUpload);
            var report = PokoUpload.Benchmark = new PokoReport();
            if (Finish != null) result.Problem |= !Finish(root);
            else
            {
                var store = PokoStore.InBuild(o => { }, null);
                PokoUpload.Outfit(root, store);
                PokoUpload.Baked(root, store);
            }
            PokoUpload.Benchmark = null;
            if (!string.IsNullOrEmpty(report.Error)) throw new Exception(report.Error);
            // NDMF notes an error in its own list and goes on. Two avatars without any difference would look like a result
            if (optimizes && report.After == null) throw new Exception(PokoText.Get("ui.bench.skipped"));
        }

        static bool RunsLate(GameObject avatar) => avatar.GetComponentsInChildren<MonoBehaviour>(true).Any(m => PokoUsage.IsType(m, "d4rkAvatarOptimizer"));

        static IEnumerable<float> Run(GameObject avatar, PokoSettings settings, GameObject other, PokoBenchResult result)
        {
            var time = Stopwatch.StartNew();
            result.Baked = Finish != null;
            // the first picture of the progress has to be drawn before the long part starts
            yield return .01f;
            Bar(.05f);
            var before = new Side("PokoBenchmark Before", avatar);
            Sides.Add(before);
            result.Late = string.Join(", ", new[] { avatar, other }.Where(g => g && RunsLate(g)).Select(g => g.name).Distinct());
            // "before" is the avatar without this tool. A finished clone can be compared too, and that one still needs its last steps
            if (before.Root.TryGetComponent<PokoOptimizedAvatar>(out var c) && !c.IsClone) Object.DestroyImmediate(c);
            Build(before.Root, result);
            before.Ready();
            result.FirstStats = before.Stats;
            yield return .2f;

            Bar(.25f);
            if (result.Second.Length > 0 && !other) throw new Exception(PokoText.Get("ui.bench.gone"));
            var after = new Side("PokoBenchmark After", other ? other : avatar);
            Sides.Add(after);
            if (!other)
            {
                if (after.Root.TryGetComponent(out c)) Object.DestroyImmediate(c);
                c = after.Root.AddComponent<PokoOptimizedAvatar>();
                c.Settings = settings;
                c.Settings.Mode = PokoMode.ApplyOnUpload;
                c.Settings.Excluded = settings.Excluded.Select(g => PokoPreview.Twin(g, avatar.transform, after.Root.transform)).Where(g => g).ToList();
            }
            Build(after.Root, result);
            after.Ready();
            result.SecondStats = after.Stats;
            EditorUtility.ClearProgressBar();
            yield return .5f;

            var empty = new Side("PokoBenchmark Empty", null);
            Sides.Add(empty);
            result.Texture = Compare(before.Megabytes, after.Megabytes);

            var all = new[] { before, after, empty };
            var gpu = SystemInfo.supportsGpuRecorder;
            // shaders and buffers of the first pictures are still being prepared
            for (var i = 0; i < 3; i++) { foreach (var s in all) { s.Animate(); s.Draw(-1); } EditorApplication.QueuePlayerLoopUpdate(); yield return .5f; }
            for (var round = 0; round < Enough; round++)
            {
                // the second one in a row has warm caches, so the order changes
                for (var i = 0; i < 3; i++) all[(round + i) % 3].Animate();
                // a graphics card slows down when it has nothing to do. So it first gets something to do, and then the avatars follow each other closely
                before.Draw(-1); after.Draw(-1);
                for (var turn = 0; turn < Turns; turn++) for (var i = 0; i < 3; i++) all[(round + turn + i) % 3].Draw(turn);
                for (var wait = 0; wait < 8; wait++)
                {
                    // the time of the graphics card comes some frames later and is only there for one frame, so every frame has to be drawn and looked at
                    EditorApplication.QueuePlayerLoopUpdate();
                    yield return .5f + .5f * round / Enough;
                    if (!gpu || all.Count(s => s.ReadGpu()) == all.Length) break;
                }
                foreach (var s in all) s.Next();
                result.Rounds = round + 1;
                if (round + 1 < Least || (round & 3) != 3) continue;
                Judge(result, before, after, empty);
                if (result.Cpu.Noise <= .03 && (!result.Gpu.Valid || result.Gpu.Noise <= .03)) break;
            }
            Judge(result, before, after, empty);
            result.Seconds = (float)time.Elapsed.TotalSeconds;
            Remember(avatar, result);
            Debug.Log("[" + PokoInfo.Title + " v" + PokoInfo.Version + "] Benchmark " + result.First + "\n" + result.ToText());
        }

        static void Bar(float part) => EditorUtility.DisplayProgressBar(PokoInfo.Title, PokoText.Get("step.bench"), part);

        static void Judge(PokoBenchResult r, Side before, Side after, Side empty)
        {
            r.Animator = Compare(before.Animator, after.Animator, null);
            r.Render = Compare(before.Render, after.Render, empty.Render);
            r.Cpu = Compare(Sum(before), Sum(after), empty.Render);
            r.Gpu = Compare(before.Gpu, after.Gpu, empty.Gpu);
        }

        static List<double> Sum(Side s) => s.Render.Select((x, i) => x + s.Animator[i]).ToList();

        static PokoMeasured Compare(double before, double after) => new PokoMeasured { Before = before, After = after, Noise = .005, Valid = true };

        /// <summary>
        /// Something else that the computer does can only make a time longer, and a graphics card runs at half speed whenever it likes to save power.
        /// So the quick quarter of the times is what an avatar really needs. Parts of the measurement are compared with each other to see how sure that is.
        /// </summary>
        internal static PokoMeasured Compare(List<double> before, List<double> after, List<double> empty)
        {
            const int parts = 8;
            List<double> Good(List<double> all) => (all ?? new List<double>()).Where(x => !double.IsNaN(x)).ToList();
            var b = Good(before); var a = Good(after); var e = Good(empty);
            if (b.Count < Least / 2 || a.Count < Least / 2) return new PokoMeasured();
            var nothing = e.Count == 0 ? 0 : Quick(e);
            double x = Quick(b) - nothing, y = Quick(a) - nothing;
            if (b.All(v => v == 0) && a.All(v => v == 0)) return new PokoMeasured();
            x = Math.Max(x, .0001); y = Math.Max(y, .0001);
            var ratios = Enumerable.Range(0, parts).Select(p =>
            {
                List<double> Part(List<double> all) => all.Where((_, i) => i * parts / all.Count == p).ToList();
                double u = Quick(Part(b)) - nothing, v = Quick(Part(a)) - nothing;
                return u > 0 && v > 0 ? v / u : 0;
            }).ToList();
            // the usual distance from the middle, so that one disturbed part does not decide
            var middle = Median(ratios);
            var spread = Median(ratios.Select(r => Math.Abs(r - middle)).ToList()) * 1.4826;
            // three standard errors, and never less than what a computer can repeat. A hundredth of a millisecond is nothing on any computer
            return new PokoMeasured { Before = x, After = y, Noise = Math.Max(Math.Max(.03, .01 / x), 3 * 1.2533 * spread / Math.Sqrt(parts)), Valid = true };
        }

        /// <summary>A quarter of the values is smaller than this.</summary>
        static double Quick(List<double> values)
        {
            var s = values.OrderBy(v => v).ToArray();
            return s.Length == 0 ? 0 : s[(s.Length - 1) / 4];
        }

        static double Median(List<double> values)
        {
            var s = values.OrderBy(x => x).ToArray();
            return s.Length == 0 ? 0 : s.Length % 2 == 1 ? s[s.Length / 2] : (s[s.Length / 2 - 1] + s[s.Length / 2]) / 2;
        }

        // ---------------------------------------------------------------- one avatar

        /// <summary>A hidden scene with a camera, a light and one avatar.</summary>
        sealed class Side : IDisposable
        {
            public readonly GameObject Root;
            public readonly List<double> Animator = new List<double>(), Render = new List<double>(), Gpu = new List<double>();
            public PokoStats Stats;
            public double Megabytes => Stats.TextureBytes / 1048576.0;

            readonly Scene _scene;
            readonly string _name;
            readonly Stopwatch _watch = new Stopwatch();
            Camera _camera;
            RenderTexture _target;
            Animator _animator;
            // one for every turn: the first picture after a break takes much longer than the others and must not hide in a sum
            readonly Recorder[] _recorders = new Recorder[Turns];
            readonly CommandBuffer[] _begin = new CommandBuffer[Turns], _end = new CommandBuffer[Turns];
            /// <summary>Where the feet and the eyes are. The origin of an avatar can also be at its hips.</summary>
            float _feet, _eyes = 1.4f;
            readonly List<double> _draws = new List<double>(), _times = new List<double>();
            double _lastAnimator;
            bool _read;

            public Side(string name, GameObject avatar)
            {
                _name = name;
                _scene = EditorSceneManager.NewPreviewScene();
                if (!avatar) { Stage(); return; }
                // a copy is made in the scene of its parent, so the scene of the user is never touched
                var parent = new GameObject("parent");
                SceneManager.MoveGameObjectToScene(parent, _scene);
                Root = Object.Instantiate(avatar, parent.transform);
                Root.transform.SetParent(null, false);
                Object.DestroyImmediate(parent);
                Root.name = name;
                // NDMF refuses such an avatar and opens a window, but it can be measured like any other
                if (Root.CompareTag("EditorOnly")) Root.tag = "Untagged";
                Root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Root.SetActive(true);
            }

            /// <summary>Called when the avatar is finished: puts it into the state in which others first see it.</summary>
            public void Ready()
            {
                Stats = PokoStats.Measure(Root);
                if (Root.TryGetComponent<VRCAvatarDescriptor>(out var d))
                {

                    if (Root.TryGetComponent(out _animator) && d.baseAnimationLayers != null)
                    {
                        // VRChat plays the controller of the descriptor, not the one that may be left in the Animator
                        _animator.runtimeAnimatorController = d.baseAnimationLayers.Where(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX && !l.isDefault).Select(l => l.animatorController).FirstOrDefault();
                        _animator.applyRootMotion = false;
                        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        _animator.enabled = true;
                        if (!_animator.runtimeAnimatorController) _animator = null;
                        else { _animator.Rebind(); Defaults(d); for (var i = 0; i < 30; i++) _animator.Update(.1f); }
                    }
                }
                Find();
                // without this Unity moves the vertices only once for all pictures of a frame
                foreach (var r in Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.forceMatrixRecalculationPerRender = true;
                Stage();
            }

            void Find()
            {
                var body = Root.GetComponent<Animator>();
                Transform Bone(HumanBodyBones b) => body && body.isHuman ? body.GetBoneTransform(b) : null;
                Transform head = Bone(HumanBodyBones.Head), left = Bone(HumanBodyBones.LeftFoot), right = Bone(HumanBodyBones.RightFoot);
                if (head && left && right)
                {
                    // the ankle is a little above the floor and the eyes a little above the neck
                    float low = Mathf.Min(left.position.y, right.position.y), size = head.position.y - low;
                    if (size > .01f) { _feet = low - size * .06f; _eyes = head.position.y + size * .06f; return; }
                }
                var seen = Root.GetComponentsInChildren<Renderer>().Where(r => r.enabled && (r is SkinnedMeshRenderer || r is MeshRenderer) && r.bounds.size.y > 0).Select(r => r.bounds).ToArray();
                if (seen.Length == 0) return;
                _feet = seen.Min(b => b.min.y); _eyes = Mathf.Max(_feet + .01f, Mathf.Lerp(_feet, seen.Max(b => b.max.y), .92f));
            }

            /// <summary>The menus start with the values of the avatar, and VRChat sets a few of its own.</summary>
            void Defaults(VRCAvatarDescriptor d)
            {
                var values = new Dictionary<string, float> { ["IsLocal"] = 1, ["Grounded"] = 1, ["Upright"] = 1, ["TrackingType"] = 3 };
                if (d.expressionParameters && d.expressionParameters.parameters != null)
                    foreach (var p in d.expressionParameters.parameters) if (p != null && !string.IsNullOrEmpty(p.name)) values[p.name] = p.defaultValue;
                foreach (var p in _animator.parameters)
                {
                    if (!values.TryGetValue(p.name, out var v) || _animator.IsParameterControlledByCurve(p.nameHash)) continue;
                    if (p.type == AnimatorControllerParameterType.Float) _animator.SetFloat(p.nameHash, v);
                    else if (p.type == AnimatorControllerParameterType.Int) _animator.SetInteger(p.nameHash, Mathf.RoundToInt(v));
                    else if (p.type == AnimatorControllerParameterType.Bool) _animator.SetBool(p.nameHash, v != 0);
                }
            }

            void Stage()
            {
                GameObject New(string name) { var g = new GameObject(name); SceneManager.MoveGameObjectToScene(g, _scene); return g; }
                var light = New("light").AddComponent<Light>();
                light.type = LightType.Directional; light.shadows = LightShadows.Soft;
                light.transform.rotation = Quaternion.Euler(40, 160, 0);
                _camera = New("camera").AddComponent<Camera>();
                _camera.enabled = false;
                _camera.scene = _scene;
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.fieldOfView = 50; _camera.nearClipPlane = .02f; _camera.farClipPlane = 100;
                _target = new RenderTexture(Pixels, Pixels, 24) { antiAliasing = 4, hideFlags = HideFlags.HideAndDontSave };
                _camera.targetTexture = _target;
                for (var i = 0; i < Turns; i++)
                {
                    var sampler = CustomSampler.Create(_name + " " + i, true);
                    _recorders[i] = sampler.GetRecorder();
                    _recorders[i].enabled = true;
                    _begin[i] = new CommandBuffer(); _begin[i].BeginSample(sampler);
                    _end[i] = new CommandBuffer(); _end[i].EndSample(sampler);
                }
            }

            public void Animate()
            {
                _lastAnimator = 0;
                if (!_animator) return;
                _animator.Update(.011f);
                _watch.Restart();
                for (var i = 0; i < Updates; i++) _animator.Update(.011f);
                _lastAnimator = _watch.Elapsed.TotalMilliseconds / Updates;
            }

            void Place(int view)
            {
                var size = _eyes - _feet;
                var look = Quaternion.Euler(0, view == 1 ? 20 : 200, 0);
                _camera.transform.SetPositionAndRotation(new Vector3(0, _feet + size * (view == 2 ? 1 : .55f), 0) - look * Vector3.forward * size * (view == 2 ? .5f : 1.5f), look);
            }

            /// <summary>Pictures from the front, from behind and of the face.</summary>
            /// <param name="turn">Which turn of the round this is, or -1 to draw without measuring.</param>
            public void Draw(int turn)
            {
                Wait();
                double cpu = 0;
                if (turn >= 0) Graphics.ExecuteCommandBuffer(_begin[turn]);
                for (var view = 0; view < 3; view++)
                {
                    Place(view);
                    _watch.Restart();
                    _camera.Render();
                    cpu += _watch.Elapsed.TotalMilliseconds;
                }
                if (turn < 0) return;
                Graphics.ExecuteCommandBuffer(_end[turn]);
                _draws.Add(cpu / 3);
            }

            /// <summary>The time of the graphics card arrives some frames later.</summary>
            public bool ReadGpu()
            {
                if (_read) return true;
                var times = _recorders.Select(r => r.gpuElapsedNanoseconds / 3e6).ToList();
                if (times.Any(t => t <= 0)) return false;
                _times.AddRange(times);
                _read = true;
                return true;
            }

            public void Next()
            {
                Animator.Add(_lastAnimator); Render.Add(Median(_draws)); Gpu.AddRange(_times);
                _draws.Clear(); _times.Clear();
                _read = false;
            }

            /// <summary>Lets the graphics card finish, so that the work of one avatar never counts for the other.</summary>
            void Wait()
            {
                if (SystemInfo.supportsAsyncGPUReadback) AsyncGPUReadback.Request(_target, 0, 0, 1, 0, 1, 0, 1).WaitForCompletion();
            }

            public void Dispose()
            {
                foreach (var r in _recorders) if (r != null) r.enabled = false;
                foreach (var b in _begin.Concat(_end)) b?.Dispose();
                if (_camera) _camera.targetTexture = null;
                if (_target) { _target.Release(); Object.DestroyImmediate(_target); }
                if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            }
        }
    }
}
