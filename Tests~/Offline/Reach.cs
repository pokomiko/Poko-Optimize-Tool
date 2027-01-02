using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;

namespace PokoOptimizedTool.OfflineTests
{
    /// <summary>
    /// Tells which functions of the tool no test has called. .NET compiles a function when it is called for the first time, so one that still has to be compiled
    /// after all tests was never called. Needs no package and costs nothing while the tests run. The projects are built without optimization for this, because short functions
    /// would otherwise become a part of their callers.
    /// </summary>
    public static class Reach
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        /// <summary>Every function of the tool with "1" when it was called and "0" when not. One with a type parameter can not be asked and gets a "?".</summary>
        public static string[] Read()
        {
            var lines = new List<string>();
            foreach (var type in Assembly.GetExecutingAssembly().GetTypes().Where(IsOfTool))
                foreach (var m in type.GetMethods(All).Cast<MethodBase>().Concat(type.GetConstructors(All)))
                {
                    // functions that the compiler has written: lambdas belong to the one they stand in, and the rest has nothing to test
                    if (m.IsAbstract || m.GetMethodBody() == null || m.Name.Contains('<') && !m.Name.Contains("g__") || m is ConstructorInfo && (m.IsStatic || m.GetParameters().Length == 0) || m.IsDefined(typeof(CompilerGeneratedAttribute), false) && !m.Name.Contains("g__")) continue;
                    lines.Add((m.ContainsGenericParameters ? "?" : WasCalled(m) ? "1" : "0") + " " + Name(type, m));
                }
            return lines.Distinct().OrderBy(l => l.Substring(2), StringComparer.Ordinal).ToArray();
        }

        static bool IsOfTool(Type t)
        {
            for (; t.DeclaringType != null; t = t.DeclaringType) { }
            return t.Namespace == "PokoOptimizedTool";
        }

        static bool WasCalled(MethodBase m)
        {
            var before = JitInfo.GetCompiledMethodCount(true);
            RuntimeHelpers.PrepareMethod(m.MethodHandle);
            return JitInfo.GetCompiledMethodCount(true) == before;
        }

        static string Name(Type type, MethodBase m)
        {
            var at = type.FullName.Substring("PokoOptimizedTool.".Length).Replace('+', '.');
            var name = m.Name;
            // a local function: <Outer>g__Inner|3_0
            var local = name.IndexOf("g__", StringComparison.Ordinal);
            if (local >= 0) name = name.Substring(1, name.IndexOf('>') - 1) + "/" + name.Substring(local + 3).Split('|')[0];
            return at.Replace(".<>c", "").Split(new[] { "__DisplayClass" }, StringSplitOptions.None)[0] + "." + name + "(" + string.Join(",", m.GetParameters().Where(p => !p.ParameterType.Name.Contains("DisplayClass")).Select(p => p.ParameterType.Name)) + ")";
        }

        public static void Write(string path)
        {
            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            File.WriteAllLines(path, Read());
        }
    }
}
