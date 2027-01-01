using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using PokoOptimizedTool.OfflineTests;
using UnityEditor;
using UnityEngine;

namespace PokoOptimizedTool.FunctionalTests
{
    /// <summary>What the panel decides before it draws.</summary>
    [TestGroup("Panel")]
    public sealed class PanelTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static object Call(string method, PokoPanel on, params object[] args) => typeof(PokoPanel).GetMethod(method, Hidden).Invoke(on, args);

        [Test("The PhysBone limit is judged by the number the upload leaves, when it is known")]
        public void GaugeUsesForecast()
        {
            PokoFill Fill(int? left) => PokoGauge.Of(new PokoStats { PhysBones = 300 }, false, left).Single(g => g.Name == "physbones").Fill;
            Assert.AreEqual(PokoFill.Over, Fill(null), "no forecast");
            Assert.AreEqual(PokoFill.Fine, Fill(100), "the upload fits");
            Assert.AreEqual(PokoFill.Over, Fill(280), "still too many");
        }

        [Test("The inspector of a prefab file says that it is one")]
        public void NamesPrefabFiles()
        {
            var panel = (PokoPanel)RuntimeHelpers.GetUninitializedObject(typeof(PokoPanel));
            panel.Avatar = new TestAvatar().Root;
            Assert.IsNull(Call("Problem", panel), "in the scene");
            panel.Avatar.Stored = true;
            Assert.AreEqual("ui.prefabFile", Call("Problem", panel), "the file");
            panel.Avatar = new GameObject("Child") { Stored = true };
            Assert.AreEqual("ui.notRoot", Call("Problem", panel), "not an avatar");
        }

        [Test("Debug shows an upload that failed after the clone was made")]
        public void DebugShowsFailedUploads()
        {
            PokoReport At(string time, string error = "") => new PokoReport { Date = "2026-01-01 " + time, Error = error };
            PokoReport clone = At("12:00"), good = At("13:00"), failed = At("12:00", "x"), old = At("11:00", "x"), last = At("10:00", "x");
            object Shown(PokoReport run, PokoReport upload, PokoReport own, bool pill = false) => Call("ForDebug", null, run, upload, own, pill);
            Assert.AreEqual(failed, Shown(clone, failed, clone), "failed in the same minute");
            Assert.AreEqual(clone, Shown(clone, old, clone), "failed before");
            Assert.AreEqual(clone, Shown(null, good, clone), "nothing went wrong");
            Assert.AreEqual(good, Shown(null, good, clone, true), "chosen by the user");
            Assert.AreEqual(good, Shown(null, good, null), "no clone");
            Assert.AreEqual(clone, Shown(null, null, clone, true), "no upload");
            Assert.AreEqual(last, Shown(last, good, clone), "the clone failed");
        }

        [Test("The avatar ID only counts as a changed setting for a clone")]
        public void ComparesAvatarId()
        {
            PokoSettings a = new PokoSettings(), b = new PokoSettings { KeepAvatarId = !new PokoSettings().KeepAvatarId };
            Assert.AreEqual(false, Call("SameChoices", null, a, b, true), "clone");
            Assert.AreEqual(true, Call("SameChoices", null, a, b, false), "upload");
            Assert.AreEqual(true, Call("SameChoices", null, a, a.Copy(), true), "the same");
        }

        [Test("The forecast of the PhysBones notices when a renderer is switched on or off")]
        public void ForecastSeesRenderers()
        {
            var a = new TestAvatar();
            a.Skinned("Shirt", TestAvatar.Material("Red"));
            string Key() => (string)typeof(PokoUploadCount).GetMethod("Key", Hidden).Invoke(null, new object[] { a.Root, a.Settings });
            var before = Key();
            Assert.AreEqual(before, Key(), "nothing changed");
            a.Only.enabled = false;
            Assert.IsTrue(before != Key(), "switched off");
        }

        [Test("A name that starts with @ stays whole in the report, a text key is translated")]
        public void KeepsNamesWithAt()
        {
            Assert.IsTrue(PokoText.Format("log.shapes", new[] { "@Eyes", "3" }).Contains("@Eyes"), "a name");
            Assert.IsTrue(PokoText.Format("log.keep", new[] { "Shirt", "@why.referenced" }).Contains(PokoText.Get("why.referenced")), "a key");
        }

        [Test("Names that Windows keeps for devices get another file name")]
        public void AvoidsDeviceNames()
        {
            foreach (var n in new[] { "Nul", "CON", "aux.v2", "COM1", "lpt9" }) Assert.AreEqual("_" + n, PokoPreview.Safe(n), n);
            foreach (var n in new[] { "Connie", "Null", "COM", "COM12", "My Nul" }) Assert.AreEqual(n, PokoPreview.Safe(n), n);
        }

        [Test("The search for leftover folders is not repeated after the scripts were loaded again")]
        public void RemembersLeftovers()
        {
            var back = Directory.GetCurrentDirectory();
            var at = Path.Combine(Path.GetTempPath(), "poko-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(at);
            Directory.SetCurrentDirectory(at);
            FieldInfo Field(string name) => typeof(PokoPanel).GetField(name, Hidden);
            void Reload() { Field("_unusedOf").SetValue(null, null); Field("_unused").SetValue(null, new string[0]); Field("_unusedSize").SetValue(null, 0L); }
            string Found() { Call("RefreshLeftovers", null); return string.Join("|", (string[])Field("_unused").GetValue(null)) + " " + Field("_unusedSize").GetValue(null); }
            try
            {
                new TestAvatar();
                string a = PokoInfo.Generated + "/A_20260101_120000", b = PokoInfo.Generated + "/B_20260101_120000";
                AssetDatabase.Links = new Dictionary<string, string[]>();
                Directory.CreateDirectory(a); File.WriteAllText(a + "/Mesh.asset", "12345");
                Reload();
                Assert.AreEqual(a + " 5", Found(), "first search");
                // another search would see that the folder is used now
                File.WriteAllText("Assets/Scene.unity", ""); AssetDatabase.Links["Assets/Scene.unity"] = new[] { a + "/Mesh.asset" };
                Reload();
                Assert.AreEqual(a + " 5", Found(), "the same folders: no new search");
                Call("WatchSaves", null);
                UnityEditor.SceneManagement.EditorSceneManager.Save();
                EditorApplication.delayCall(); EditorApplication.delayCall = null;
                Assert.AreEqual(" 0", Found(), "after a save: one more search");
                Directory.CreateDirectory(b);
                Reload();
                Assert.AreEqual(b + " 0", Found(), "another folder: a new search");
            }
            finally
            {
                Reload();
                SessionState.SetString("PokoOptimizedTool.Unused", "");
                AssetDatabase.Links = null;
                Directory.SetCurrentDirectory(back);
                Directory.Delete(at, true);
            }
        }
    }
}
