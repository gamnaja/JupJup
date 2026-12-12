using System;
using System.Collections.Generic;
using System.IO;

namespace JupJup {
    /// <summary>Whether the preview can play inside the window. WPF plays video through Windows Media Player;
    /// without it (Windows N editions, PCs where the optional feature was removed) opening any media
    /// throws inside WPF and can take the app down, so the preview opens in the user's own player instead.</summary>
    internal static class MediaSupport {
        public static bool InWindow() { return InWindow(Environment.SystemDirectory); }

        internal static bool InWindow(string systemDir) { return File.Exists(Path.Combine(systemDir, "wmp.dll")); }

        /// <summary>Inside the window long parts play as head and tail; outside, the player gets the whole part as one file.</summary>
        public static List<SectionRange> ClipParts(SectionRange r, bool inWindow) {
            if (inWindow) return Section.PreviewParts(r);
            return new List<SectionRange> { new SectionRange { Start = r.Start, End = r.End } };
        }
    }
}
