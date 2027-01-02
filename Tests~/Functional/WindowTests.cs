using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>The whole window: every view in every language, and every button. Any error while it is drawn fails the test, and so do frames that Unity would complain about.</summary>
    [TestGroup("Window")]
    public sealed class WindowTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly PokoLanguage[] Languages = (PokoLanguage[])Enum.GetValues(typeof(PokoLanguage));

        static PokoWindow Open(GameObject avatar)
        {
            Selection.activeGameObject = avatar; typeof(PokoWindow).GetMethod("Open", Hidden).Invoke(null, null); return (PokoWindow)EditorWindow.Last;
        }
        static Action Draw(PokoWindow w) { var on = (Action)Delegate.CreateDelegate(typeof(Action), w, typeof(PokoWindow).GetMethod("OnGUI", Hidden)); return on; }
        static void Simple(bool on) => EditorPrefs.SetBool("PokoOptimizedTool.Simple", on);
        /// <summary>What a click has put off until the frame is over.</summary>
        static void Finish() { for (var i = 0; i < 9 && EditorApplication.delayCall != null; i++) { var d = EditorApplication.delayCall; EditorApplication.delayCall = null; d(); } }

        static TestAvatar Dressed()
        {
            var a = new TestAvatar(); GraphicsCard.On = true; a.Skinned("Shirt", TestAvatar.Material("Red", TestAvatar.Texture("red"))); a.Skinned("Coat", TestAvatar.Material("Blue", TestAvatar.Texture("blue"), TestAvatar.LilToon)); a.ToggleObject("Coat", "Coat"); var dress = TestAvatar.Bone("Dress", a.Root.transform); a.Skinned("Long", dress, new[] { a.Hips }, TestAvatar.Material("Green"));
            a.Descriptor.customizeAnimationLayers = true; TestAvatar.PhysBone(TestAvatar.Bone("PB", a.Chest)); foreach (var o in EditorUtility.CollectDependencies(new Object[] { a.Root }).Where(o => !(o is GameObject || o is Component))) o.Stored = true; return a;
        }

        [Test("Every view can be drawn in every language and both skins: nothing chosen, an avatar, one with the component, and a clone")]
        public void DrawsEverything() => SafetyTests.Project(new string[0], links =>
        {
            var a = Dressed(); var clone = PokoPreview.Create(a.Root, new PokoSettings { Preset = PokoPreset.Low, Options = PokoOptions.For(PokoPreset.Low) }, out _); var with = Object.Instantiate(a.Root); with.name = "With"; with.AddComponent<PokoOptimizedAvatar>();
            foreach (var language in Languages)
                foreach (var simple in new[] { true, false })
                    foreach (var (name, avatar) in new[] { ("nothing", null), ("avatar", a.Root), ("component", with), ("clone", clone.gameObject) })
                    {
                        PokoText.Language = language; Simple(simple); EditorGUIUtility.isProSkin = simple;
                        View.Show(Draw(Open(avatar))); var what = $"{name}, {language}, simple {simple}";
                        Assert.IsTrue(View.Texts.Count > 5, what + ": " + View.All); Assert.DoesNotContain("ui.", View.All, what + ": texts, not keys"); Assert.DoesNotContain("{0}", View.All, what + ": everything is filled in");
                        if (avatar) Assert.Contains(avatar.name.Split(' ')[0], View.All, what + ": its name");
                    }
            PokoText.Language = PokoLanguage.English;
        });

        static string All(GameObject root) => string.Join("\n", EditorUtility.CollectDependencies(new Object[] { root }).Where(o => !(o is Shader)).Select(o => o.GetType().Name + " " + o.name + " " + PokoFields.Text(o)).OrderBy(x => x, StringComparer.Ordinal));

        /// <summary>Clicks every button of a view, each in a window of its own, answers every question in the same way and lets the work run to its end. Returns how many there were.</summary>
        static int ClickAll(Func<GameObject> make, bool simple, bool answer, Action<string> check, Func<GameObject> outfit = null)
        {
            var count = 1;
            for (var i = 0; i < count; i++)
            {
                Clean(); Simple(simple); EditorUtility.Answer = answer; var avatar = make(); var w = Open(avatar); var draw = Draw(w); View.Show(draw); if (outfit != null) { Panel(w).Outfit = outfit(); View.Show(draw); } count = View.Buttons.Count; var at = View.Buttons[i]; var near = string.Join(" | ", View.Texts.Take(3));
                var what = $"button {i} of {count} at {at.x:0},{at.y:0} of {(avatar ? avatar.name : "nothing")}, simple {simple}, answer {answer}";
                try
                {
                    Assert.IsTrue(View.Click(at, draw), "takes the click"); foreach (var m in GenericMenu.Shown.ToArray()) { GenericMenu.Shown.Clear(); m.work?.Invoke(); } Finish(); View.Show(draw); check(what);
                }
                catch (Exception e) when (!(e is AssertionException)) { throw new AssertionException(what + ": " + e); }
            }
            return count;
        }
        static PokoPanel Panel(PokoWindow w) => (PokoPanel)typeof(PokoWindow).GetField("_panel", Hidden).GetValue(w);
        static void Clean() { EditorApplication.delayCall = null; EditorUtility.Asked.Clear(); GenericMenu.Shown.Clear(); EditorPrefs.Kept.Clear(); SceneManager.Roots.Clear(); PokoText.Language = PokoLanguage.English; }

        [Test("Every button of every view does its work without an error, and none of them changes the original avatar")]
        public void ClicksEverything() => SafetyTests.Project(new string[0], links =>
        {
            try
            {
                var buttons = 0;
                foreach (var simple in new[] { true, false })
                    foreach (var answer in new[] { true, false })
                    {
                        string was = null; TestAvatar a = null;
                        GameObject Plain() { a = Dressed(); was = All(a.Root); return a.Root; }
                        GameObject Clone() { Plain(); return PokoPreview.Create(a.Root, new PokoSettings { Preset = PokoPreset.Low, Options = PokoOptions.For(PokoPreset.Low) }, out _).gameObject; }
                        void Same(string what) => Assert.AreEqual(was, All(a.Root).Replace(Own(a.Root), ""), what + ": the original avatar");
                        buttons += ClickAll(Plain, simple, answer, Same); if (answer || simple) buttons += ClickAll(Clone, simple, answer, Same); buttons += ClickAll(() => { new TestAvatar(); SceneManager.Roots.Clear(); return null; }, simple, answer, _ => { });
                    }
                Assert.IsGreater(100, buttons, "buttons");
            }
            finally { Clean(); EditorUtility.Answer = null; }
        });
        /// <summary>The component of this tool, which some buttons put on the avatar when the user asks for it.</summary>
        static string Own(GameObject root) { var c = root.GetComponent<PokoOptimizedAvatar>(); return c ? c.GetType().Name + " " + c.name + " " + PokoFields.Text(c) + "\n" : "\0"; }

        [Test("A single outfit in the window: every button with and without its copy, and the avatar stays as it is until the copy is asked for")]
        public void ClicksOutfits() => SafetyTests.Project(new string[0], links =>
        {
            try
            {
                var settings = new PokoSettings { Preset = PokoPreset.Low, Options = PokoOptions.For(PokoPreset.Low) };
                foreach (var (answer, copied) in new[] { (true, false), (true, true), (false, true) })
                {
                    TestAvatar a = null; var made = 0; var count = ClickAll(() => { a = Dressed(); return a.Root; }, false, answer, what => { made += a.Root.GetComponentsInChildren<PokoOptimizedOutfit>(true).Length; Assert.IsTrue((bool)a.Find("Dress") && (bool)a.Find("Long"), what + ": the outfit itself"); },
                        () => { var dress = a.Find("Dress").gameObject; if (copied) Assert.IsTrue((bool)PokoOutfits.Create(dress, null, settings, out _), "a copy"); return dress; });
                    Assert.IsGreater(15, count, "buttons"); Assert.IsTrue(copied ? made >= count - 3 && (answer ? made < count + 2 : made >= count) : made >= 1, $"copies {made} of {count}, answer {answer}, copied {copied}");
                }
                Clean(); var b = Dressed(); Simple(false); var copy = PokoOutfits.Create(b.Find("Dress").gameObject, null, settings, out _); var w = Open(b.Root); View.Show(Draw(w)); Panel(w).Outfit = copy.gameObject; View.Show(Draw(w)); Assert.AreEqual(b.Find("Dress").gameObject, Panel(w).Outfit, "the copy stands for its outfit");
                copy.Source = null; Panel(w).Outfit = copy.gameObject; View.Show(Draw(w)); Assert.Contains(PokoText.Get("ui.outfit.lost"), View.All, "an outfit that is gone");
            }
            finally { Clean(); EditorUtility.Answer = null; }
        });

        [Test("The explanation appears when the mouse rests on something, stays inside of the window, and goes with the mouse")]
        public void ShowsTips()
        {
            try
            {
                var w = ScriptableObject.CreateInstance<PokoWindow>(); EditorApplication.Later = 0; string tip = "Title\n\nSome words"; Action draw = () => { PokoTip.Area(new Rect(0, 0, 300, 300), "the large one"); PokoTip.Area(new Rect(0, 0, 50, 20), tip); PokoTip.Draw(400); }; void Frame(float x) { View.Pass(EventType.Layout, draw, new Vector2(x, 10)); View.Pass(EventType.Repaint, draw, new Vector2(x, 10)); }
                Frame(10); Assert.AreEqual("", View.All, "the mouse is over another window"); EditorWindow.Hovered = w; Frame(10); Assert.IsTrue(PokoTip.Waiting, "waits"); Assert.AreEqual("", View.All, "not at once"); EditorApplication.Later += 1; Frame(10); Assert.AreEqual("Title\nSome words", View.All, "the smallest area counts"); Assert.IsFalse(PokoTip.Waiting, "there");
                Frame(100); Assert.IsTrue(PokoTip.Waiting, "another one waits again"); EditorApplication.Later += 1; Frame(100); Assert.AreEqual("the large one", View.All, "without a title"); Frame(390); Assert.AreEqual("", View.All, "gone"); Assert.IsFalse(PokoTip.Waiting, "nothing to wait for");
                // the window draws itself again while a tip waits, and when the scene changes
                foreach (var n in new[] { "OnInspectorUpdate", "OnHierarchyChange" }) typeof(PokoWindow).GetMethod(n, Hidden).Invoke(w, null);
            }
            finally { EditorWindow.Hovered = null; EditorApplication.Later = 0; }
        }

        [Test("The lists of a result show merged materials and every texture, and the benchmark takes other avatars into its two fields")]
        public void ShowsLists() => SafetyTests.Project(new string[0], links =>
        {
            try
            {
                Clean(); Simple(false); var s = new Studio(); var part = new Rect(.05f, .05f, .4f, .4f); Material M(string n, int seed) => Studio.Lil(n, Studio.Picture(n, 256, Studio.Soft(256, 60 + seed * 40, 120, 160), TextureFormat.DXT5)); s.Cloth("Dress", 0, .2f, (M("A", 0), part), (M("B", 1), part)); for (var i = 2; i < 11; i++) s.Cloth("Cloth" + i, i * .3f, .05f, M("M" + i, i % 4));
                foreach (var o in EditorUtility.CollectDependencies(new Object[] { s.A.Root }).Where(o => !(o is GameObject || o is Component))) o.Stored = true; var settings = new PokoSettings { Preset = PokoPreset.Custom, Options = new PokoOptions { PackTextures = true, CompactFormats = true, MergeSlots = true, MergeMaterials = true } }; var clone = PokoPreview.Create(s.A.Root, settings, out var report); Assert.AreEqual("", report.Error, "error");
                Assert.IsGreater(0, report.Merged.Count, "merged materials"); Assert.IsGreater(8, report.Textures.Count, "textures"); var w = Open(clone.gameObject); View.Show(Draw(w)); foreach (var open in new[] { "merged", "textures" }) typeof(PokoPanel).GetMethod("SetOpen", Hidden).Invoke(Panel(w), new object[] { open, true }); View.Show(Draw(w)); Assert.Contains("\u2192", View.All, "the arrow between old and new");
                var more = PokoText.Format("ui.more", report.Textures.Count - 8); Assert.Contains(more, View.All, "the rest"); foreach (var b in View.Buttons.ToArray()) { if (View.All.Contains(PokoText.Get("ui.closeAll"))) break; if (b.width == 110 && b.height == 16) View.Click(b, Draw(w)); View.Show(Draw(w)); } Assert.Contains(PokoText.Get("ui.closeAll"), View.All, "all of them");
                // materials that several slots share say how many
                s.Cloth("Twice", 9, .1f, M("Shared", 2), Studio.Lil("Plain")); var twice = s.A.Find("Twice").GetComponent<Renderer>(); twice.sharedMaterials = new[] { twice.sharedMaterials[0], twice.sharedMaterials[0] }; w = Open(s.A.Root); View.Show(Draw(w)); typeof(PokoPanel).GetMethod("SetOpen", Hidden).Invoke(Panel(w), new object[] { "materials", true }); View.Show(Draw(w)); Assert.Contains("\u00d72", View.All, "two slots");
                // another avatar for the benchmark: it can also be an object below it, but not a thing that is none
                Object.DestroyImmediate(clone.gameObject); w = Open(s.A.Root); var draw = Draw(w); View.Show(draw); var other = Object.Instantiate(s.A.Root); other.name = "Second"; SessionState.EraseInt("PokoOptimizedTool.Bench.Of");
                void Put(string key, Object o) { var m = typeof(PokoPanel).GetMethod("PairField", Hidden); EditorGUI.Put = o; View.Pass(EventType.Layout, draw); View.Pass(EventType.DragPerform, () => { try { m.Invoke(Panel(w), new object[] { key, null, "ui.bench.second", Color.white }); } catch (TargetInvocationException e) when (e.InnerException is ExitGUIException) { GUIUtility.ExitGUI(); } }); EditorGUI.Put = null; View.Show(draw); }
                Put("PokoOptimizedTool.Bench.Second", other.transform.GetChild(0).gameObject); Assert.Contains("Second", View.All, "the second avatar"); Put("PokoOptimizedTool.Bench.Second", new GameObject("Chair")); Assert.DoesNotContain("Chair", View.All, "no avatar"); Assert.Contains(PokoText.Get("ui.bench.notAvatar"), View.All, "says so"); Assert.Contains("Second", View.All, "the one from before stays");
            }
            finally { Clean(); EditorGUI.Put = null; }
        });

        // ---------------------------------------------------------------- more than clicks

        static PokoSettings Chosen(PokoWindow w) => (PokoSettings)typeof(PokoWindow).GetField("_settings", Hidden).GetValue(w);

        [Test("Objects and textures can be dragged into the lists, searched for and taken out again, and only what belongs to the avatar is taken")]
        public void KeepsLists() => SafetyTests.Project(new string[0], links =>
        {
            try
            {
                Clean(); var a = Dressed(); Simple(false); var w = Open(a.Root); var draw = Draw(w); View.Show(draw); var s = Chosen(w); var coat = a.Find("Coat").gameObject; var t = (Texture2D)coat.GetComponent<Renderer>().sharedMaterial.GetTexture("_MainTex");
                void Drop(Object o) { DragAndDrop.objectReferences = new[] { o }; for (var y = 10f; y < View.Y && s.Excluded.Count + s.KeptTextures.Count < 9; y += 15) foreach (var e in new[] { EventType.DragUpdated, EventType.DragPerform }) { View.Pass(EventType.Layout, draw, new Vector2(30, y)); View.Pass(e, draw, new Vector2(30, y)); } DragAndDrop.objectReferences = new Object[0]; View.Show(draw); }
                Drop(coat); Assert.AreEqual(coat, s.Excluded.Single(), "the object, once"); Drop(t); Assert.AreEqual(t, s.KeptTextures.Single(), "the texture, once"); Drop(new GameObject("Other")); Drop(a.Root); Assert.AreEqual(1, s.Excluded.Count, "nothing else");
                Assert.Contains("Coat", View.All, "the list"); View.Show(draw);
                // search: the button, a word, and then the plus beside the first result
                typeof(PokoPanel).GetMethod("Search", Hidden).Invoke(typeof(PokoWindow).GetField("_panel", Hidden).GetValue(w), new object[] { "ui.drop" }); View.Show(draw);
                foreach (var key in new[] { "ui.dropObjects", "ui.dropTextures", "ui.drop", "ui.excluded.drop" }) { typeof(PokoPanel).GetField("_searchIn", Hidden).SetValue(typeof(PokoWindow).GetField("_panel", Hidden).GetValue(w), key); View.Show(draw); }
                Assert.AreEqual("Long,Dress", string.Join(",", PokoPanel.Matches(new[] { a.Find("Dress").gameObject, a.Find("Long").gameObject, a.Find("Shirt").gameObject }, "long").Concat(PokoPanel.Matches(new[] { a.Find("Dress").gameObject, null }, " DR ess")).Select(g => g.name)), "names with all of the words"); Assert.AreEqual(0, PokoPanel.Matches(new[] { coat }, "coat shirt").Length, "every word has to be there");
            }
            finally { Clean(); }
        });

        [Test("The inspector of the component draws the same panel, also for a clone and a prefab file, and the tips appear")]
        public void DrawsInspector() => SafetyTests.Project(new string[0], links =>
        {
            try
            {
                Clean(); var a = Dressed(); a.Root.AddComponent<PokoOptimizedAvatar>(); var e = new PokoComponentEditor { target = a.Root.GetComponent<PokoOptimizedAvatar>() }; Assert.IsFalse(e.UseDefaultMargins(), "margins"); e.RequiresConstantRepaint(); View.Show(e.OnInspectorGUI); var normal = View.Texts.Count; Assert.IsGreater(20, normal, "texts");
                foreach (var b in View.Buttons.Take(12).ToArray()) { View.Pass(EventType.Layout, e.OnInspectorGUI, b.center); View.Pass(EventType.Repaint, e.OnInspectorGUI, b.center); EditorApplication.Later += 2; View.Pass(EventType.Layout, e.OnInspectorGUI, b.center); View.Pass(EventType.Repaint, e.OnInspectorGUI, b.center); View.Pass(EventType.MouseMove, e.OnInspectorGUI, b.center); }
                a.Root.Stored = true; View.Show(e.OnInspectorGUI); Assert.Contains(PokoText.Get("ui.prefabFile"), View.All, "a prefab file says so"); a.Root.Stored = false; PrefabStageUtilityOpen(a.Root); View.Show(e.OnInspectorGUI); PrefabStageUtilityOpen(null);
            }
            finally { Clean(); EditorApplication.Later = 0; PrefabStageUtilityOpen(null); }
        });
        static void PrefabStageUtilityOpen(GameObject g) => UnityEditor.SceneManagement.PrefabStageUtility.Current = g ? new UnityEditor.SceneManagement.PrefabStage { prefabContentsRoot = g } : null;

        [Test("The line between the pictures before and after follows the mouse")]
        public void ComparesPictures()
        {
            new TestAvatar(); var t = EditorGUIUtility.whiteTexture; var draw = (Action)(() => typeof(PokoPanel).GetMethods(Hidden).Single(m => m.Name == "Compare" && m.GetParameters().Length == 3 && m.GetParameters()[0].ParameterType == typeof(Rect)).Invoke(null, new object[] { new Rect(0, 0, 200, 200), t, t })); float Split() => (float)typeof(PokoPanel).GetField("_split", Hidden).GetValue(null);
            foreach (var (type, x, want) in new[] { (EventType.MouseDown, 50f, .25f), (EventType.MouseDrag, 150f, .75f), (EventType.MouseDrag, 900f, 1f), (EventType.MouseUp, 900f, 1f), (EventType.MouseDrag, 10f, 1f) }) { View.Pass(EventType.Layout, draw); View.Pass(type, draw, new Vector2(x, 20)); Assert.AreClose(want, Split(), .001, type + " at " + x); View.Pass(EventType.Layout, draw); View.Pass(EventType.Repaint, draw); }
        }

        [Test("Every view of the pictures has a tab, and a clone of an earlier version offers to take the view that it does not have")]
        public void OffersMissingViews() => SafetyTests.Project(new string[0], links =>
        {
            var home = PokoPictures.Home; PokoPictures.Home = "Library/pictures"; var chosen = typeof(PokoPanel).GetField("_pictureView", Hidden);
            try
            {
                Clean(); Simple(true); var a = Dressed(); var clone = PokoPreview.Create(a.Root, new PokoSettings { Preset = PokoPreset.Low, Options = PokoOptions.For(PokoPreset.Low) }, out _); Assert.IsTrue(PokoPictures.Take(a.Root, clone), "taken");
                var body = Array.IndexOf(PokoPictures.Views, "torso"); foreach (var f in Directory.GetFiles(PokoPictures.Home, "torso.*", SearchOption.AllDirectories)) File.Delete(f); PokoPictures.Forget();
                var w = Open(clone.gameObject); var draw = Draw(w); string take = PokoText.Get("ui.pictures.take"), drag = PokoText.Get("ui.pictures.drag");
                for (var i = 0; i < PokoPictures.Views.Length; i++)
                {
                    chosen.SetValue(null, i); View.Show(draw); foreach (var v in PokoPictures.Views) Assert.Contains(PokoText.Get("ui.pictures." + v), View.All, "the tab of " + v);
                    Assert.AreEqual(i == body, View.Texts.Contains(take), PokoPictures.Views[i] + " is offered"); Assert.AreEqual(i != body, View.Texts.Contains(drag), PokoPictures.Views[i] + " is shown");
                }
                Assert.IsTrue(PokoPictures.Take(a.Root, clone), "again"); chosen.SetValue(null, body); View.Show(draw); Assert.IsFalse(View.Texts.Contains(take), "nothing is missing any more"); Assert.IsTrue(View.Texts.Contains(drag), "and it is shown");
            }
            finally { chosen.SetValue(null, 0); PokoPictures.Forget(); PokoPictures.Home = home; }
        });

        // ---------------------------------------------------------------- the benchmark

        [Test("The benchmark compares an avatar with its clone and with itself, leaves nothing behind, and says when something went wrong")]
        public void RunsTheBenchmark() => SafetyTests.Project(new string[0], links =>
        {
            try
            {
                Clean(); Camera.Asleep = true; GlobalObjectId.Saved = true; var a = Dressed(); Camera.Asleep = true; var was = All(a.Root); var roots = SceneManager.Roots.Count; var settings = new PokoSettings { Preset = PokoPreset.Low, Options = PokoOptions.For(PokoPreset.Low) };
                PokoBenchResult Run(GameObject after) { PokoBench.Start(a.Root, settings, after); Assert.IsTrue(PokoBench.Running, "runs"); for (var i = 0; i < 5000 && PokoBench.Running; i++) EditorApplication.Tick(); Assert.IsFalse(PokoBench.Running, "comes to an end"); return PokoBench.Of(a.Root); }
                var r = Run(null); Assert.AreEqual("", r.Error, "error"); Assert.IsTrue(r.Counted && r.Rounds >= 24 && r.Cpu.Valid, "rounds " + r.Rounds); Assert.IsTrue(r.SecondStats.Transforms <= r.FirstStats.Transforms, "numbers of both"); Assert.AreEqual("True 1 1 0", $"{r.Gpu.Valid} {r.Gpu.Before} {r.Gpu.After} {r.Gpu.Direction}", "the graphics card needs the same for both, and its time is not zero"); Assert.Contains("rounds", r.ToText(), "text");
                foreach (var direction in new[] { -1, 0, 1 }) { r.Cpu = new PokoMeasured { Before = 2, After = 2 + direction, Noise = .03, Valid = true }; EditorPrefs.SetBool("PokoOptimizedTool.Open.benchNumbers", true); foreach (var simple in new[] { false, true }) { Simple(simple); var w = Open(a.Root); View.Show(Draw(w)); if (!simple) { Assert.Contains(PokoText.Get("bench.cpu"), View.All, "the result is in the window"); Assert.Contains(direction < 0 ? "\u221250%" : direction > 0 ? "+50%" : PokoText.Get("ui.same"), View.All, "the change"); } } }
                Assert.AreEqual(was, All(a.Root), "the avatar"); Assert.AreEqual(roots, SceneManager.Roots.Count, "objects that are left"); var clone = PokoPreview.Create(a.Root, settings, out _); Assert.AreEqual(clone.name, Run(clone.gameObject).Second, "with the clone");
                PokoBench.Start(a.Root, settings, null); EditorApplication.Tick(); PokoBench.Stop(); Assert.AreEqual(roots + 1, SceneManager.Roots.Count, "after it was stopped only the clone is left"); PokoBench.Stop();
                Debug.Expected = new List<Exception>(); PokoOptimizer.Failing = _ => throw new InvalidOperationException("no step works"); try { PokoBench.Start(a.Root, settings, null); for (var i = 0; i < 99 && PokoBench.Running; i++) EditorApplication.Tick(); } finally { PokoOptimizer.Failing = null; } Assert.Contains("no step works", PokoBench.Of(a.Root).ToText(), "what went wrong");
            }
            finally { GlobalObjectId.Saved = false; PokoBench.Stop(); Clean(); }
        });

        [Test("The benchmark is in the window before an avatar is chosen, and measures the avatars in its own fields")]
        public void ShowsTheBenchmarkWithoutAnAvatar() => SafetyTests.Project(new string[0], links =>
        {
            void Forget() { foreach (var k in new[] { "Of", "First", "Second" }) SessionState.EraseInt("PokoOptimizedTool.Bench." + k); }
            try
            {
                Clean(); Forget(); Simple(false); var a = Dressed(); a.Root.name = "Mine"; var w = Open(null); var draw = Draw(w); string empty = PokoText.Get("ui.bench.noAvatar"), start = PokoText.Get("ui.bench.start"); View.Show(draw);
                Assert.IsTrue(View.Texts.Contains("Benchmark"), "its card"); Assert.Contains(empty, View.All, "what to do"); Assert.Contains(start, View.All, "its button"); Assert.IsNull(Panel(w).Avatar, "nothing chosen"); var without = View.Buttons.Count;
                void Put(string key, Object o) { var m = typeof(PokoPanel).GetMethod("PairField", Hidden); EditorGUI.Put = o; View.Pass(EventType.Layout, draw); View.Pass(EventType.DragPerform, () => { try { m.Invoke(Panel(w), new object[] { key, null, "ui.bench.first", Color.white }); } catch (TargetInvocationException e) when (e.InnerException is ExitGUIException) { GUIUtility.ExitGUI(); } }); EditorGUI.Put = null; View.Show(draw); }
                Put("PokoOptimizedTool.Bench.First", a.Root); Assert.DoesNotContain(empty, View.All, "there is one now"); Assert.Contains(PokoText.Get("ui.bench.none"), View.All, "not measured"); Assert.AreEqual(without + 1, View.Buttons.Count, "only now it can be started"); Assert.IsNull(Panel(w).Avatar, "the window itself stays empty");
                // from the bottom, because a click on a head above would fold the card and move everything below
                var ran = false; foreach (var at in View.Buttons.ToArray().Reverse()) { View.Click(at, draw); Finish(); if (ran = PokoBench.Running) break; View.Show(draw); } Assert.IsTrue(ran, "a click starts it"); Assert.AreEqual(a.Root, PokoBench.Avatar, "with the avatar of the field"); View.Show(draw); PokoBench.Stop();
                // another avatar at the top brings its own
                EditorPrefs.Kept.Clear(); Simple(false); w = Open(a.Root); draw = Draw(w); View.Show(draw); Assert.DoesNotContain(empty, View.All, "with an avatar"); EditorApplication.isPlayingOrWillChangePlaymode = true; View.Show(draw); Assert.DoesNotContain(start, View.All, "not in play mode");
            }
            finally { EditorApplication.isPlayingOrWillChangePlaymode = false; PokoBench.Stop(); Forget(); Clean(); }
        });

        [Test("The benchmark only calls a difference real when it is larger than the noise")]
        public void JudgesTimes()
        {
            List<double> Times(double ms, double noise) { var r = new System.Random(5); return Enumerable.Range(0, 48).Select(_ => ms * (1 + r.NextDouble() * noise)).ToList(); }
            Assert.AreEqual(-1, PokoBench.Compare(Times(2, .02), Times(1.5, .02), null).Direction, "a quarter less"); Assert.AreEqual(1, PokoBench.Compare(Times(1, .02), Times(1.3, .02), null).Direction, "more"); Assert.AreEqual(0, PokoBench.Compare(Times(2, .02), Times(1.99, .02), null).Direction, "the same"); Assert.AreEqual(0, PokoBench.Compare(Times(2, 1.5), Times(1.95, 1.5), null).Direction, "only noise");
            var m = PokoBench.Compare(Times(2, 0), Times(1.5, 0), Times(1, 0)); Assert.AreClose(1, m.Before, .001, "without the empty scene"); Assert.AreClose(-.5, m.Change, .001, "change"); Assert.IsFalse(PokoBench.Compare(Times(1, 0).Take(3).ToList(), Times(1, 0), null).Valid, "too few times"); Assert.IsFalse(PokoBench.Compare(Times(0, 0), Times(0, 0), null).Valid, "a graphics card that tells nothing");
        }
    }
}
