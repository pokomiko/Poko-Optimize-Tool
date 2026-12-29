using System;

namespace PokoOptimizedTool
{
    /// <summary>
    /// The sizes a texture can get: 1, 3/4, 1/2, 3/8, 1/4 and so on of its width or height, numbered from zero.
    /// Two steps after each other are the sum of their numbers; for two uneven ones that is a little smaller than the exact size, never larger.
    /// </summary>
    internal static class PokoStep
    {
        public const int Count = 14;

        public static float Of(int step) => ((step & 1) == 0 ? 1f : .75f) / (1 << (step >> 1));

        /// <summary>The size after a step. Zero when it is not a whole number.</summary>
        public static int Size(int size, int step)
        {
            var parts = (step & 1) == 0 ? 1 << (step >> 1) : 4 << (step >> 1);
            return size % parts != 0 ? 0 : (step & 1) == 0 ? size / parts : size / parts * 3;
        }

        /// <summary>The first step that is not larger than this part of the original size.</summary>
        public static int For(float part)
        {
            var step = 0;
            while (step < Count && Of(step) > part * 1.0001f) step++;
            return step;
        }

        /// <summary>A texture is not squeezed to less than half in one direction only.</summary>
        public static bool Even(int x, int y) => Math.Abs(x - y) <= 2;

        public static string Name(int step) => step == 0 ? "1" : (step & 1) == 0 ? "1/" + (1 << (step >> 1)) : "3/" + (4 << (step >> 1));
    }
}
