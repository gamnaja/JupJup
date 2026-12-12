using System;
using System.IO;
using System.Threading;

namespace JupJup.Tests {
    public static class PreviewTests {
        public static void Preview_DirUnderLocalAppData() {
            string expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JupJup", "preview");
            Check.Equal(expected, Preview.Dir, "dir");
        }

        // Tests use their own folder, so a running JupJup keeps its clips.
        private static string TempRoot() { return Path.Combine(Path.GetTempPath(), "jupjup-preview-" + Guid.NewGuid().ToString("N")); }

        public static void Preview_NewClipDir_IsFreshAndInsideDir() {
            string root = TempRoot();
            string a = Preview.NewClipDir(root), b = Preview.NewClipDir(root);
            try {
                Check.True(a != b, "fresh each time");
                Check.True(a.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal), "inside preview dir");
                Check.True(Directory.Exists(a), "created");
            } finally { Preview.Cleanup(root); }
            Check.True(!Directory.Exists(a) && !Directory.Exists(b), "cleanup removes clips");
            Directory.Delete(root);
        }

        public static void Preview_Cleanup_NoDirIsFine() {
            string root = TempRoot();
            Preview.Cleanup(root);
            Preview.Cleanup(root);
        }

        public static void ErrorDetail_IsTheErrorLineWithoutSaveWording() {
            var errors = new System.Collections.Generic.List<string> { "WARNING: x", "ERROR: [youtube] abc: Some problem" };
            Check.Equal("ERROR: [youtube] abc: Some problem", Downloader.ErrorDetail(errors, 1), "raw line");
            Check.Equal(Strings.SaveFailed("ERROR: [youtube] abc: Some problem"), Downloader.FailureMessage(errors, 1), "save message unchanged");
        }

        public static void Preview_FetchClip_NoToolsGivesFriendlyError() {
            if (Tools.Find("yt-dlp") != null) throw new SkipException("yt-dlp installed");
            var info = new LinkInfo { Url = "https://www.youtube.com/watch?v=SAMPLE00001", DurationSec = 60 };
            Check.Throws<InvalidOperationException>(() => Preview.FetchClip(info, new SectionRange { Start = 1, End = 5 }, CancellationToken.None), "missing tools");
        }
    }
}
