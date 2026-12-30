using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("PokoOptimizedTool.Ndmf")]

namespace PokoOptimizedTool
{
    internal static class PokoInfo
    {
        public const string Title = "Poko Optimized Tool";
        /// <summary>Has to be the same as in package.json. Small changes and fixes raise the last number, new functions the one in the middle. See CHANGELOG.md.</summary>
        public const string Version = "1.6.13";
        public const string Home = "Assets/Poko Optimized Tool";
        public const string Generated = Home + "/Generated";
        public const string CloneSuffix = " (Optimized)";
        public const string Library = "Library/PokoOptimizedTool";
    }
}
