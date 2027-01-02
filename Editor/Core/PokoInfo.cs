using System;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEditor.Compilation;

[assembly: InternalsVisibleTo("PokoOptimizedTool.Ndmf")]

namespace PokoOptimizedTool
{
    internal static class PokoInfo
    {
        public const string Title = "Poko Optimized Tool";
        /// <summary>Has to be the same as in package.json. Small changes and fixes raise the last number, new functions the one in the middle. See CHANGELOG.md.</summary>
        public const string Version = "1.2.5";
        const string Usual = "Assets/pokomiko/Poko Optimized Tool";
        /// <summary>Where the tool was up to 1.2.1. A package from there is updated in its old place, and clones can still have their files there.</summary>
        const string Older = "Assets/Poko Optimized Tool";
        static string _home;
        static string[] _places;

        /// <summary>The folder of this tool below Assets. With VCC the scripts are in Packages, and only the files of the clones are here.</summary>
        static string Home
        {
            get
            {
                if (_home != null) return _home;
                var own = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(typeof(PokoInfo).Assembly.GetName().Name)?.Replace('\\', '/');
                const string end = "/Editor/PokoOptimizedTool.Editor.asmdef";
                return _home = own != null && own.StartsWith("Assets/", StringComparison.Ordinal) && own.EndsWith(end, StringComparison.Ordinal) ? own.Substring(0, own.Length - end.Length) : Usual;
            }
        }

        /// <summary>New clones get their files here.</summary>
        public static string Generated => Home + "/Generated";
        /// <summary>Every folder that can have files of clones.</summary>
        public static string[] Places => _places ?? (_places = new[] { Generated, Usual + "/Generated", Older + "/Generated" }.Distinct().ToArray());
        /// <summary>The one of <see cref="Places"/> this file or folder is in, or null.</summary>
        public static string PlaceOf(string path) => string.IsNullOrEmpty(path) ? null : Places.FirstOrDefault(p => path.Length > p.Length && path[p.Length] == '/' && path.StartsWith(p, StringComparison.Ordinal));

        public const string CloneSuffix = " (Optimized)";
        public const string Library = "Library/PokoOptimizedTool";
    }
}
