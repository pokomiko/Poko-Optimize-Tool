using System;
using System.Diagnostics;
using UnityEngine.Profiling;

namespace PokoOptimizedTool
{
    /// <summary>A step needed far more time or memory than it ever should.</summary>
    internal sealed class PokoTooMuch : Exception { public PokoTooMuch(string message) : base(message) { } }

    /// <summary>
    /// A safety belt for work that depends on what other tools left in the animator. A step that runs away ends here, and the avatar
    /// keeps what it had before, instead of Unity filling up the memory of the computer.
    /// </summary>
    internal sealed class PokoLimit
    {
        public static double Seconds = 90;
        public static long Megabytes = 3072;

        /// <summary>For work that has to be finished once it was started.</summary>
        public static PokoLimit None => new PokoLimit { _off = true };

        bool _off;
        readonly Stopwatch _time = Stopwatch.StartNew();
        readonly long _start = Used();
        int _calls;

        static long Used() => Profiler.GetTotalAllocatedMemoryLong() + GC.GetTotalMemory(false);

        public string State => $"{_time.Elapsed.TotalSeconds:0.0} s, {(Used() - _start) / 1048576f:0} MB, {_calls} checks";

        public void Check()
        {
            if ((++_calls & 7) != 0 || _off) return;
            if (_time.Elapsed.TotalSeconds > Seconds || Used() - _start > Megabytes << 20) throw new PokoTooMuch("stopped after " + State);
        }
    }
}
