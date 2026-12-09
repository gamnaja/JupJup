using System;

namespace JupJup.Tests {
    /// <summary>Runs a block with the UI language forced, then puts it back.</summary>
    internal static class Lang {
        public static void With(bool korean, Action a) {
            bool old = Strings.Korean;
            Strings.Korean = korean;
            try { a(); } finally { Strings.Korean = old; }
        }
    }
}
