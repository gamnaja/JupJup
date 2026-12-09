using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace JupJup.Tests {
    internal sealed class SkipException : Exception { public SkipException(string m) : base(m) { } }
    internal sealed class CheckFailed : Exception { public CheckFailed(string m) : base(m) { } }

    internal static class Check {
        public static void Equal<T>(T expected, T actual, string what) {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new CheckFailed(what + ": expected <" + expected + "> but was <" + actual + ">");
        }
        public static void True(bool condition, string what) {
            if (!condition) throw new CheckFailed(what);
        }
        public static void Throws<TEx>(Action action, string what) where TEx : Exception {
            try { action(); }
            catch (TEx) { return; }
            catch (Exception ex) { throw new CheckFailed(what + ": threw " + ex.GetType().Name + " " + ex.Message); }
            throw new CheckFailed(what + ": did not throw " + typeof(TEx).Name);
        }
        public static void RequireOnline() {
            if (Environment.GetEnvironmentVariable("JUPJUP_ONLINE") != "1") throw new SkipException("online test");
        }

        [STAThread]
        private static int Main(string[] args) {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);
            string filter = args.Length > 0 ? args[0] : "";
            var tests = Assembly.GetExecutingAssembly().GetTypes()
                .Where(t => t.Name.EndsWith("Tests", StringComparison.Ordinal))
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                .Where(m => m.ReturnType == typeof(void) && m.GetParameters().Length == 0 && m.Name.Contains("_"))
                .Where(m => filter.Length == 0 || (m.DeclaringType.Name + "." + m.Name).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(m => m.DeclaringType.Name).ThenBy(m => m.Name).ToList();
            int passed = 0, failed = 0, skipped = 0;
            foreach (var m in tests) {
                string name = m.DeclaringType.Name + "." + m.Name;
                try { m.Invoke(null, null); passed++; Console.WriteLine("PASS " + name); }
                catch (TargetInvocationException tie) {
                    var ex = tie.InnerException;
                    if (ex is SkipException) { skipped++; Console.WriteLine("SKIP " + name); }
                    else { failed++; Console.WriteLine("FAIL " + name + "\n     " + ex.GetType().Name + ": " + ex.Message.Replace("\n", "\n     ")); }
                }
            }
            Console.WriteLine(passed + " passed, " + failed + " failed, " + skipped + " skipped");
            return failed;
        }
    }
}
