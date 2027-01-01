// Minimal signature-only NDMF >= 1.8.0 API stubs for offline compilation checks.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace nadena.dev.ndmf.localization
{
    public sealed class Localizer
    {
        public Localizer(string defaultLocale, Func<List<(string, Func<string, string>)>> loader) { }
    }
}

namespace nadena.dev.ndmf.ui
{
    public static class ErrorReportWindow
    {
        public static void ShowErrorReportWindow() => throw new NotSupportedException();
    }
}

namespace nadena.dev.ndmf
{
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public sealed class ExportsPlugin : Attribute { public ExportsPlugin(Type pluginType) { } }

    public enum BuildPhase { Resolving = 0, Generating = 1, Transforming = 2, Optimizing = 3, FirstChance = -1 }
    public enum ErrorSeverity { Information = 0, NonFatal = 1, Error = 2 }

    public interface IAssetSaver
    {
        UnityEngine.Object CurrentContainer { get; }
        void SaveAsset(UnityEngine.Object obj);
    }

    public sealed class BuildContext
    {
        public GameObject AvatarRootObject => throw new NotSupportedException();
        public IAssetSaver AssetSaver => throw new NotSupportedException();
        public bool Successful => throw new NotSupportedException();
    }

    public abstract class SimpleError
    {
        public abstract localization.Localizer Localizer { get; }
        public abstract string TitleKey { get; }
        public virtual string[] TitleSubst => Array.Empty<string>();
        public virtual string FormatDetails() => "";
        public virtual ErrorSeverity Severity => ErrorSeverity.Error;
    }

    public static class ErrorReport
    {
        public static void ReportError(SimpleError error) => throw new NotSupportedException();
    }

    public static class AvatarProcessor
    {
        public static void ProcessAvatar(GameObject avatar) => throw new NotSupportedException();
    }

    public sealed class Sequence
    {
        public Sequence BeforePlugin(string qualifiedName) => throw new NotSupportedException();
        public Sequence AfterPlugin(string qualifiedName) => throw new NotSupportedException();
        public Sequence Run(string displayName, Action<BuildContext> action) => throw new NotSupportedException();
    }

    public abstract class Plugin<T> where T : Plugin<T>, new()
    {
        public abstract string QualifiedName { get; }
        public abstract string DisplayName { get; }
        public virtual Color? ThemeColor => null;
        protected Sequence InPhase(BuildPhase phase) => throw new NotSupportedException();
        protected abstract void Configure();
    }
}
