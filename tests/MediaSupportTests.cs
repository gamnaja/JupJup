using System;
using System.IO;

namespace JupJup.Tests {
    public static class MediaSupportTests {
        public static void MediaSupport_NeedsWindowsMediaPlayer() {
            string dir = Path.Combine(Path.GetTempPath(), "jupjup-sys-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try {
                Check.True(!MediaSupport.InWindow(dir), "no wmp.dll: no playback inside the window");
                File.WriteAllText(Path.Combine(dir, "wmp.dll"), "");
                Check.True(MediaSupport.InWindow(dir), "wmp.dll present");
            } finally { Directory.Delete(dir, true); }
        }

        public static void MediaSupport_OutsidePlaysTheWholePartAsOneClip() {
            var r = new SectionRange { Start = 10, End = 300 };
            var parts = MediaSupport.ClipParts(r, false);
            Check.Equal(1, parts.Count, "one clip");
            Check.Equal(10.0, parts[0].Start, "start"); Check.Equal(300.0, parts[0].End, "end");
            Check.Equal(Section.PreviewParts(r).Count, MediaSupport.ClipParts(r, true).Count, "inside: head and tail as before");
        }
    }
}
