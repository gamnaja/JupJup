using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace JupJup.Tests {
    public static class ErrorLogTests {
        private static string TempDir() { return Path.Combine(Path.GetTempPath(), "jupjup-log-" + Guid.NewGuid().ToString("N")); }

        [MethodImpl(MethodImplOptions.NoInlining)]   // the release build would otherwise fold it into the caller
        private static void ThrowFromNamedPlace() { object o = null; o.ToString(); }

        private static Exception Caught() {
            try { ThrowFromNamedPlace(); } catch (Exception ex) { return ex; }
            throw new InvalidOperationException("did not throw");
        }

        public static void ErrorLog_Dir_UnderLocalAppData() {
            string expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JupJup");
            Check.Equal(expected, ErrorLog.Dir, "dir");
        }

        public static void ErrorLog_Write_KeepsWholeExceptionAndAppends() {
            string dir = TempDir();
            try {
                string path = ErrorLog.Write(dir, Caught());
                ErrorLog.Write(dir, new InvalidOperationException("second one"));
                Check.Equal(Path.Combine(dir, "error.log"), path, "path");
                string text = File.ReadAllText(path);
                Check.True(text.Contains("NullReferenceException"), "type");
                Check.True(text.Contains("ThrowFromNamedPlace"), "stack trace");
                Check.True(text.Contains("second one"), "appended");
            } finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        public static void ErrorLog_Write_NeverThrows() {
            string file = Path.GetTempFileName();
            try { Check.Equal<string>(null, ErrorLog.Write(file, Caught()), "a file where the folder should be"); }
            finally { File.Delete(file); }
        }

        public static void ErrorLog_Where_IsTheFirstFrame() {
            Check.True(ErrorLog.Where(Caught()).Contains("ThrowFromNamedPlace"), "names the method");
            Check.Equal("", ErrorLog.Where(new InvalidOperationException("never thrown")), "no stack");
        }

        public static void Strings_Crashed_HasMessagePlaceAndLog() {
            foreach (bool ko in new[] { true, false })
                Lang.With(ko, () => {
                    string s = Strings.Crashed("Boom", "at A.B()", "X:\\log\\error.log");
                    Check.True(s.Contains("Boom") && s.Contains("at A.B()") && s.Contains("X:\\log\\error.log"), "all parts, ko=" + ko);
                });
        }
    }
}
