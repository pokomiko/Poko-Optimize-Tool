using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using nadena.dev.ndmf.localization;
using nadena.dev.ndmf.ui;
using UnityEditor;
using UnityEngine;

[assembly: ExportsPlugin(typeof(PokoOptimizedTool.PokoNdmfPlugin))]

namespace PokoOptimizedTool
{
    /// <summary>
    /// Fits the two stages into an NDMF build: the outfits first, while Modular Avatar has not merged anything yet,
    /// and the animator after Modular Avatar but before other optimizers. This is the same for an upload, for "Manual Bake Avatar"
    /// and for play mode.
    /// </summary>
    internal sealed class PokoNdmfPlugin : Plugin<PokoNdmfPlugin>
    {
        public override string QualifiedName => "poko.optimized-tool";
        public override string DisplayName => PokoInfo.Title + " v" + PokoInfo.Version;
        public override Color? ThemeColor => new Color(.55f, .8f, .98f);

        [InitializeOnLoadMethod]
        static void Announce()
        {
            PokoUpload.HandledByNdmf = true;
            PokoBench.Finish = Finish;
            PokoParameters.WithTools = Parameters();
        }

        /// <summary>NDMF knows the parameters that Modular Avatar and others will add. Which assembly this is in depends on its version, so it is looked up.</summary>
        static Func<GameObject, int> Parameters()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("nadena.dev.ndmf.ParameterInfo")).FirstOrDefault(t => t != null);
            var info = type?.GetField("ForUI", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
            var all = type?.GetMethods().FirstOrDefault(m => m.Name == "GetParametersForObject" && m.GetParameters().Length > 0 && m.GetParameters()[0].ParameterType == typeof(GameObject));
            var bits = type?.Assembly.GetType("nadena.dev.ndmf.ProvidedParameter")?.GetProperty("BitUsage");
            if (info == null || all == null || bits == null) return null;
            // whatever else it can be told has a default
            var more = new object[all.GetParameters().Length - 1];
            return g => ((System.Collections.IEnumerable)all.Invoke(info, new object[] { g }.Concat(more).ToArray())).Cast<object>().Sum(p => (int)bits.GetValue(p));
        }

        /// <summary>The same as "Manual Bake Avatar", but on this object and not on a copy in the scene.</summary>
        static bool Finish(GameObject avatar)
        {
            // NDMF opens its window for every note, also for ones that change nothing. Here it only opens for an error
            var quiet = typeof(ErrorReportWindow).GetField("DISABLE_WINDOW", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var was = quiet?.GetValue(null);
            _watch = true; _container = null; _context = null;
            try
            {
                quiet?.SetValue(null, true);
                AvatarProcessor.ProcessAvatar(avatar);
                quiet?.SetValue(null, was);
                var good = _context != null && _context.Successful;
                // without the switch, in another version of NDMF, the window has opened already
                if (!good && quiet != null) ErrorReportWindow.ShowErrorReportWindow();
                return good;
            }
            finally
            {
                quiet?.SetValue(null, was);
                _watch = false;
                // .../Name of the avatar/_assets/file
                var parts = (_container ? AssetDatabase.GetAssetPath(_container) : "").Split('/');
                if (parts.Length > 3 && parts[parts.Length - 3].StartsWith("PokoBenchmark", StringComparison.Ordinal)) PokoBench.Folders.Add(string.Join("/", parts, 0, parts.Length - 2));
                _container = null; _context = null;
            }
        }

        static bool _watch;
        static UnityEngine.Object _container;
        static BuildContext _context;

        protected override void Configure()
        {
            InPhase(BuildPhase.FirstChance)
                .BeforePlugin("nharuka.pcss4vrc").BeforePlugin("nadena.dev.modular-avatar").BeforePlugin("com.anatawa12.avatar-optimizer")
                .Run("Optimize outfits", c => Work(c, PokoUpload.Outfit));
            InPhase(BuildPhase.Optimizing)
                .AfterPlugin("nadena.dev.modular-avatar").BeforePlugin("com.anatawa12.avatar-optimizer").BeforePlugin("dev.limitex.avatar-compressor.texture")
                .Run("Optimize animator", c => Work(c, PokoUpload.Baked));
        }

        static void Work(BuildContext c, Action<GameObject, PokoStore> stage)
        {
            if (_watch) { _context = c; if (!_container) _container = c.AssetSaver.CurrentContainer; }
            try { stage(c.AvatarRootObject, PokoStore.InBuild(c.AssetSaver.SaveAsset, c.AssetSaver.CurrentContainer)); }
            catch (PokoUpload.Stopped e)
            {
                // an error in the NDMF Console also stops the upload
                Debug.LogException(e);
                ErrorReport.ReportError(new Problem(e.Avatar, e.Reason));
            }
        }

        /// <summary>Shown in the NDMF Console, in the language that is chosen in this tool.</summary>
        sealed class Problem : SimpleError
        {
            static readonly Localizer Texts = new Localizer("en-US", () => new List<(string, Func<string, string>)> { ("en-US", PokoText.Get) });
            readonly string _avatar, _reason;
            public Problem(string avatar, string reason) { _avatar = avatar; _reason = reason; }
            public override Localizer Localizer => Texts;
            public override string TitleKey => "ui.stopped";
            public override string[] TitleSubst => new[] { _avatar };
            public override string FormatDetails() => _reason;
            public override ErrorSeverity Severity => ErrorSeverity.Error;
        }
    }
}
