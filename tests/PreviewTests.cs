using System;
using System.IO;
using System.Threading;

namespace JupJup.Tests {
    public static class PreviewTests {
        public static void Preview_DirUnderLocalAppData() {
            string expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JupJup", "preview");
            Check.Equal(expected, Preview.Dir, "dir");
        }

        public static void Preview_NewClipDir_IsFreshAndInsideDir() {
            string a = Preview.NewClipDir(), b = Preview.NewClipDir();
            try {
                Check.True(a != b, "fresh each time");
                Check.True(a.StartsWith(Preview.Dir + Path.DirectorySeparatorChar, StringComparison.Ordinal), "inside preview dir");
                Check.True(Directory.Exists(a), "created");
            } finally { Preview.Cleanup(); }
            Check.True(!Directory.Exists(a) && !Directory.Exists(b), "cleanup removes clips");
        }

        public static void Preview_Cleanup_NoDirIsFine() {
            Preview.Cleanup();
            Preview.Cleanup();
        }

        public static void Preview_FetchClip_NoToolsGivesFriendlyError() {
            if (Tools.Find("yt-dlp") != null) throw new SkipException("yt-dlp installed");
            var info = new LinkInfo { Url = "https://www.youtube.com/watch?v=SAMPLE00001", DurationSec = 60 };
            Check.Throws<InvalidOperationException>(() => Preview.FetchClip(info, new SectionRange { Start = 1, End = 5 }, CancellationToken.None), "missing tools");
        }
    }
}
